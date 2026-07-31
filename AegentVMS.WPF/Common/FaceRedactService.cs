using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using OpenCvSharp;
using OcvSize = OpenCvSharp.Size;
using OcvRect = OpenCvSharp.Rect;

namespace AegentVMS.WPF.Common
{
    /// <summary>
    /// Shared face-detection and blur-redaction helpers used by LiveDetails and PlayVideo.
    ///
    /// Detection:  YuNet ONNX (primary, 4-rotation passes) → Haar cascade fallback
    /// Redaction:  Gaussian blur applied to each detected face ROI on a GDI+ Bitmap
    /// </summary>
    internal static class FaceRedactService
    {
        // ── YuNet landscape instance (0° and 180° passes) ─────────────────────
        private static FaceDetectorYN _yunet;
        private static bool _yunetReady;
        private static OcvSize _yunetLastSize;
        private static float _yunetLastThresh;
        private static string _yunetModelPath = "";
        private static readonly object _yunetLock = new object();

        // ── YuNet portrait instance (90° and 270° passes) ─────────────────────
        // 90°/270° rotations swap W and H — a dedicated instance avoids the
        // expensive ONNX model re-init that would happen if the landscape
        // instance were reused with a different input size each pass.
        private static FaceDetectorYN _yunetPortrait;
        private static OcvSize _yunetPortraitLastSize;
        private static float _yunetPortraitLastThresh;

        // ── Detection constants ────────────────────────────────────────────────
        private const float YuNetScoreThresh = 0.60f;
        private const float YuNetNmsThresh = 0.30f;
        private const int YuNetTopK = 5000;
        private const double TargetDetectWidth = 640.0;

        // Non-0° passes rotate arms/hands into face-like orientations.
        // Requiring higher confidence suppresses that class of false positive
        // while still catching genuinely tilted/inverted faces (which score well
        // when run through the matching rotation).
        private const float RotatedPassScoreBoost = 0.12f;

        // Cross-orientation NMS threshold. Tighter than YuNetNmsThresh because
        // rotation-mapped boxes for the same face land at slightly different
        // positions (IoU ~0.15–0.25 rather than 0.5+).
        private const float CrossOrientationNmsThresh = 0.15f;

        // All 5 YuNet landmarks must fall within this margin (fraction of the
        // box's longer side) of the bounding box. Hands/background blobs whose
        // landmarks scatter outside fail this test.
        private const float LandmarkMarginFactor = 0.30f;

        // Face bounding boxes are roughly square. Tighter than a naive 0.25–4.0
        // range because the landmark filter already rejects non-face elongated blobs.
        private const float MinFaceAspect = 0.40f;
        private const float MaxFaceAspect = 2.50f;

        // Boxes wider/taller than this fraction of the frame are mapping
        // artefacts or background blobs, not real faces.
        private const float MaxFaceFrameFraction = 0.90f;

        private const float MinFaceSidePx = 20f;

        private static string YuNetCachePath =>
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "FaceRedactor", "face_detection_yunet_2023mar.onnx");

        private static readonly string[] YuNetUrls =
        {
            "https://github.com/opencv/opencv_zoo/raw/main/models/face_detection_yunet/face_detection_yunet_2023mar.onnx",
            "https://raw.githubusercontent.com/opencv/opencv_zoo/main/models/face_detection_yunet/face_detection_yunet_2023mar.onnx",
            "https://huggingface.co/opencv/yunet/resolve/main/face_detection_yunet_2023mar.onnx",
        };

        // ── Haar cascades (fallback) ──────────────────────────────────────────
        private static CascadeClassifier _cascadeFrontal;
        private static CascadeClassifier _cascadeAlt2;
        private static CascadeClassifier _cascadeProfile;
        private static readonly object _cascadeLock = new object();

        public static bool IsReady =>
            _yunetReady || (_cascadeFrontal != null && !_cascadeFrontal.Empty());

        public static bool IsUsingYuNet => _yunetReady;

        // ── Init ──────────────────────────────────────────────────────────────

        /// <summary>
        /// Initialises Haar cascades from <paramref name="primaryCascadePath"/>.
        /// Also attempts to load YuNet from the local cache automatically.
        /// </summary>
        public static bool Init(string primaryCascadePath)
        {
            lock (_cascadeLock)
            {
                if (_cascadeFrontal == null)
                {
                    if (!File.Exists(primaryCascadePath)) return false;
                    _cascadeFrontal = new CascadeClassifier(primaryCascadePath);
                    if (_cascadeFrontal.Empty()) { _cascadeFrontal = null; return false; }

                    string dir = Path.GetDirectoryName(primaryCascadePath) ?? "";
                    _cascadeAlt2 = TryLoadCascade(Path.Combine(dir, "haarcascade_frontalface_alt2.xml"));
                    _cascadeProfile = TryLoadCascade(Path.Combine(dir, "haarcascade_profileface.xml"));
                }
            }

            TryInitYuNetFromCache();
            return true;
        }

        private static void TryInitYuNetFromCache()
        {
            string path = YuNetCachePath;
            if (File.Exists(path))
                InitYuNet(path, new OcvSize(640, 480), YuNetScoreThresh);
        }

        private static void InitYuNet(string modelPath, OcvSize inputSize, float scoreThresh)
        {
            try
            {
                lock (_yunetLock)
                {
                    // Landscape instance (0° / 180°)
                    _yunet?.Dispose();
                    _yunet = FaceDetectorYN.Create(
                        modelPath, "", inputSize, scoreThresh, YuNetNmsThresh, YuNetTopK);
                    _yunetModelPath = modelPath;
                    _yunetLastSize = inputSize;
                    _yunetLastThresh = scoreThresh;

                    // Portrait instance (90° / 270°) — W and H swapped
                    float rotatedThresh = Math.Min(scoreThresh + RotatedPassScoreBoost, 0.95f);
                    var portraitSize = new OcvSize(inputSize.Height, inputSize.Width);
                    _yunetPortrait?.Dispose();
                    _yunetPortrait = FaceDetectorYN.Create(
                        modelPath, "", portraitSize, rotatedThresh, YuNetNmsThresh, YuNetTopK);
                    _yunetPortraitLastSize = portraitSize;
                    _yunetPortraitLastThresh = rotatedThresh;

                    _yunetReady = true;
                }
            }
            catch (Exception ex)
            {
                _yunetReady = false;
                System.Diagnostics.Debug.WriteLine("YuNet init failed: " + ex.Message);
            }
        }

        /// <summary>
        /// Downloads the YuNet ONNX model if not already cached.
        /// Call once from LiveDetails startup — runs on a background thread.
        /// Returns a status string for optional logging.
        /// </summary>
        public static async Task<string> EnsureYuNetAsync(
            Action<string> log = null, CancellationToken ct = default)
        {
            if (_yunetReady) return "YuNet already loaded.";

            string cachePath = YuNetCachePath;
            Directory.CreateDirectory(Path.GetDirectoryName(cachePath));

            using (var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) })
            {
                http.DefaultRequestHeaders.Add("User-Agent", "AegentVMS/1.0");

                foreach (string url in YuNetUrls)
                {
                    try
                    {
                        log?.Invoke("Downloading YuNet from " + new Uri(url).Host + "…");
                        byte[] bytes = await http.GetByteArrayAsync(url).ConfigureAwait(false);
                        if (bytes.Length < 100_000) { log?.Invoke("Too small — skipping."); continue; }

                        File.WriteAllBytes(cachePath, bytes);
                        InitYuNet(cachePath, new OcvSize(640, 480), YuNetScoreThresh);

                        return _yunetReady
                            ? "✓ YuNet loaded — deep learning detection active."
                            : "YuNet saved but failed to load — using Haar fallback.";
                    }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception ex) { log?.Invoke("Failed: " + ex.Message); }
                }
            }
            return "YuNet download failed — using Haar fallback.";
        }

        // ── Detection ─────────────────────────────────────────────────────────

        /// <summary>
        /// Detects faces in a raw BGRA pixel buffer (as produced by LibVLC callbacks).
        /// Uses YuNet with 4-rotation passes if available, Haar cascade as fallback.
        /// Returns face rectangles in buffer coordinates.
        /// </summary>
        public static IReadOnlyList<OcvRect> DetectFaces(byte[] bgraBuffer, int width, int height)
        {
            if (bgraBuffer == null || width <= 0 || height <= 0)
                return Array.Empty<OcvRect>();

            try
            {
                unsafe
                {
                    fixed (byte* p = bgraBuffer)
                    {
                        using (var bgra = Mat.FromPixelData(height, width, MatType.CV_8UC4, (IntPtr)p))
                        {
                            if (_yunetReady)
                                return DetectYuNet(bgra, width, height);

                            using (var gray = new Mat())
                            {
                                Cv2.CvtColor(bgra, gray, ColorConversionCodes.BGRA2GRAY);
                                return DetectHaar(gray, width, height);
                            }
                        }
                    }
                }
            }
            catch { return Array.Empty<OcvRect>(); }
        }

        // ── YuNet 4-pass rotation detection ───────────────────────────────────

        private static IReadOnlyList<OcvRect> DetectYuNet(Mat bgraFrame, int fw, int fh)
        {
            using (var bgr = new Mat())
            {
                Cv2.CvtColor(bgraFrame, bgr, ColorConversionCodes.BGRA2BGR);

                double scale = Math.Min(TargetDetectWidth / fw, 2.0);
                bool resize = Math.Abs(scale - 1.0) > 0.01;

                Mat input;
                if (resize)
                {
                    input = new Mat();
                    Cv2.Resize(bgr, input,
                        new OcvSize((int)(fw * scale), (int)(fh * scale)),
                        interpolation: scale < 1.0
                            ? InterpolationFlags.Area : InterpolationFlags.Linear);
                }
                else input = bgr;

                try
                {
                    int sw = input.Width;
                    int sh = input.Height;
                    double inv = resize ? 1.0 / scale : 1.0;

                    var landscapeSize = new OcvSize(sw, sh);
                    var portraitSize = new OcvSize(sh, sw);
                    float rotatedThresh = Math.Min(YuNetScoreThresh + RotatedPassScoreBoost, 0.95f);

                    lock (_yunetLock)
                    {
                        if (!_yunetReady) return Array.Empty<OcvRect>();

                        // Refresh landscape instance if size/threshold changed
                        if (landscapeSize != _yunetLastSize
                            || Math.Abs(YuNetScoreThresh - _yunetLastThresh) > 0.001f)
                        {
                            _yunet?.Dispose();
                            _yunet = FaceDetectorYN.Create(
                                _yunetModelPath, "", landscapeSize,
                                YuNetScoreThresh, YuNetNmsThresh, YuNetTopK);
                            _yunetLastSize = landscapeSize;
                            _yunetLastThresh = YuNetScoreThresh;
                        }

                        // Refresh portrait instance if size/threshold changed
                        if (portraitSize != _yunetPortraitLastSize
                            || Math.Abs(rotatedThresh - _yunetPortraitLastThresh) > 0.001f)
                        {
                            _yunetPortrait?.Dispose();
                            _yunetPortrait = FaceDetectorYN.Create(
                                _yunetModelPath, "", portraitSize,
                                rotatedThresh, YuNetNmsThresh, YuNetTopK);
                            _yunetPortraitLastSize = portraitSize;
                            _yunetPortraitLastThresh = rotatedThresh;
                        }

                        var allBoxes = new List<OcvRect>();
                        var allScores = new List<float>();

                        // ── 0° pass (base threshold) ──────────────────────────
                        CollectRotatedDetections(
                            _yunet, input, null,
                            sw, sh, inv, fw, fh,
                            YuNetScoreThresh, allBoxes, allScores);

                        // ── 90° CW pass (boosted threshold) ───────────────────
                        using (var rot90 = new Mat())
                        {
                            Cv2.Rotate(input, rot90, RotateFlags.Rotate90Clockwise);
                            CollectRotatedDetections(
                                _yunetPortrait, rot90, RotateFlags.Rotate90Clockwise,
                                sw, sh, inv, fw, fh,
                                rotatedThresh, allBoxes, allScores);
                        }

                        // ── 180° pass (boosted threshold) ─────────────────────
                        using (var rot180 = new Mat())
                        {
                            Cv2.Rotate(input, rot180, RotateFlags.Rotate180);
                            CollectRotatedDetections(
                                _yunet, rot180, RotateFlags.Rotate180,
                                sw, sh, inv, fw, fh,
                                rotatedThresh, allBoxes, allScores);
                        }

                        // ── 270° CW pass (boosted threshold) ──────────────────
                        using (var rot270 = new Mat())
                        {
                            Cv2.Rotate(input, rot270, RotateFlags.Rotate90Counterclockwise);
                            CollectRotatedDetections(
                                _yunetPortrait, rot270, RotateFlags.Rotate90Counterclockwise,
                                sw, sh, inv, fw, fh,
                                rotatedThresh, allBoxes, allScores);
                        }

                        return NmsCrossOrientation(allBoxes, allScores, fw, fh);
                    }
                }
                finally { if (resize) input.Dispose(); }
            }
        }

        /// <summary>
        /// Runs one YuNet inference pass on <paramref name="rotatedInput"/>,
        /// maps every detection box back to original (un-rotated, un-scaled)
        /// frame coordinates, applies the landmark containment filter and
        /// aspect-ratio/size gates, and appends surviving results to
        /// <paramref name="boxes"/> / <paramref name="scores"/>.
        /// </summary>
        /// <param name="detector">YuNet instance sized for this rotation.</param>
        /// <param name="rotatedInput">The (possibly rotated) BGR input image.</param>
        /// <param name="rotation">Rotation applied, or <c>null</c> for 0°.</param>
        /// <param name="sw">Width of the scaled (pre-rotation) input.</param>
        /// <param name="sh">Height of the scaled (pre-rotation) input.</param>
        /// <param name="inv">1/scale: converts scaled-input coords → frame pixels.</param>
        /// <param name="fw">Original frame width.</param>
        /// <param name="fh">Original frame height.</param>
        private static void CollectRotatedDetections(
            FaceDetectorYN detector,
            Mat rotatedInput,
            RotateFlags? rotation,
            int sw, int sh,
            double inv,
            int fw, int fh,
            float scoreThresh,
            List<OcvRect> boxes,
            List<float> scores)
        {
            using (var detections = new Mat())
            {
                detector.Detect(rotatedInput, detections);

                for (int i = 0; i < detections.Rows; i++)
                {
                    float rx = detections.At<float>(i, 0);
                    float ry = detections.At<float>(i, 1);
                    float rw = detections.At<float>(i, 2);
                    float rh = detections.At<float>(i, 3);
                    float score = detections.At<float>(i, 14);

                    if (rw <= 0 || rh <= 0 || score < scoreThresh) continue;

                    // ── Landmark containment filter ───────────────────────────
                    // YuNet cols 4-13 are 5 landmark (x,y) pairs: right-eye,
                    // left-eye, nose, right-mouth, left-mouth.  All 5 must land
                    // within a generous margin of the bounding box.  Scattered
                    // landmarks are the clearest sign of a hand or false positive.
                    float lmMargin = LandmarkMarginFactor * Math.Max(rw, rh);
                    bool landmarksOk = true;
                    for (int lm = 0; lm < 5; lm++)
                    {
                        float lx = detections.At<float>(i, 4 + lm * 2);
                        float ly = detections.At<float>(i, 5 + lm * 2);
                        if (lx < rx - lmMargin || lx > rx + rw + lmMargin ||
                            ly < ry - lmMargin || ly > ry + rh + lmMargin)
                        {
                            landmarksOk = false;
                            break;
                        }
                    }
                    if (!landmarksOk) continue;

                    // ── Map rotated-input coords → scaled-input coords ────────
                    //
                    // Rotation geometry (all CW):
                    //   0°  → identity
                    //   90° CW  → rotated pixel (col',row') = (H-1-row, col)
                    //             rotated size = (sh×sw), rotated.Width = sh
                    //             Inverse: ox = ry, oy = sh - rx - rw
                    //                      ow = rh, oh = rw
                    //   180°    → (W-1-col, H-1-row)
                    //             Inverse: ox = sw - rx - rw, oy = sh - ry - rh
                    //                      ow = rw, oh = rh
                    //   270° CW → (row, W-1-col)
                    //             rotated size = (sh×sw), rotated.Height = sw
                    //             Inverse: ox = sw - ry - rh, oy = rx
                    //                      ow = rh, oh = rw
                    float ox, oy, ow, oh;
                    switch (rotation)
                    {
                        case RotateFlags.Rotate90Clockwise:
                            ox = ry; oy = sh - rx - rw;
                            ow = rh; oh = rw;
                            break;
                        case RotateFlags.Rotate180:
                            ox = sw - rx - rw; oy = sh - ry - rh;
                            ow = rw; oh = rh;
                            break;
                        case RotateFlags.Rotate90Counterclockwise:
                            ox = sw - ry - rh; oy = rx;
                            ow = rh; oh = rw;
                            break;
                        default: // 0° — identity
                            ox = rx; oy = ry; ow = rw; oh = rh;
                            break;
                    }

                    // ── Scale back to original frame coords ───────────────────
                    float fx = (float)Math.Round(ox * inv);
                    float fy = (float)Math.Round(oy * inv);
                    float fw2 = (float)Math.Round(ow * inv);
                    float fh2 = (float)Math.Round(oh * inv);

                    // ── Size filters ──────────────────────────────────────────
                    if (fw2 > fw * MaxFaceFrameFraction || fh2 > fh * MaxFaceFrameFraction) continue;
                    if (fw2 < MinFaceSidePx || fh2 < MinFaceSidePx) continue;

                    // ── Aspect ratio filter ───────────────────────────────────
                    float aspect = fw2 / Math.Max(fh2, 1f);
                    if (aspect < MinFaceAspect || aspect > MaxFaceAspect) continue;

                    // ── Clamp to frame ────────────────────────────────────────
                    float cx = Math.Max(0f, fx);
                    float cy = Math.Max(0f, fy);
                    float cw = Math.Min(fw2, fw - cx);
                    float ch = Math.Min(fh2, fh - cy);

                    if (cw >= MinFaceSidePx && ch >= MinFaceSidePx)
                    {
                        boxes.Add(new OcvRect((int)cx, (int)cy, (int)cw, (int)ch));
                        scores.Add(score);
                    }
                }
            }
        }

        /// <summary>
        /// Greedy non-maximum suppression across detections from all rotation passes.
        /// Sorts by score descending, suppresses any later box whose IoU with a
        /// kept box exceeds <see cref="CrossOrientationNmsThresh"/>.
        /// Applies ExpandAndClamp to each kept box before returning.
        /// </summary>
        private static List<OcvRect> NmsCrossOrientation(
            List<OcvRect> boxes, List<float> scores, int fw, int fh)
        {
            var result = new List<OcvRect>();
            if (boxes.Count == 0) return result;

            // Sort indices by score descending
            var idx = Enumerable.Range(0, boxes.Count)
                .OrderByDescending(i => scores[i])
                .ToList();

            var suppressed = new bool[boxes.Count];

            foreach (int a in idx)
            {
                if (suppressed[a]) continue;
                result.Add(ExpandAndClamp(boxes[a], fw, fh));

                foreach (int b in idx)
                {
                    if (b == a || suppressed[b]) continue;
                    if (IoU(boxes[a], boxes[b]) > CrossOrientationNmsThresh)
                        suppressed[b] = true;
                }
            }
            return result;
        }

        private static float IoU(OcvRect a, OcvRect b)
        {
            int ix = Math.Max(0, Math.Min(a.Right, b.Right) - Math.Max(a.Left, b.Left));
            int iy = Math.Max(0, Math.Min(a.Bottom, b.Bottom) - Math.Max(a.Top, b.Top));
            float inter = ix * iy;
            if (inter <= 0f) return 0f;
            return inter / (a.Width * a.Height + b.Width * b.Height - inter);
        }

        // ── Haar fallback ─────────────────────────────────────────────────────

        private static IReadOnlyList<OcvRect> DetectHaar(Mat gray, int fw, int fh)
        {
            lock (_cascadeLock)
            {
                if (_cascadeFrontal == null) return Array.Empty<OcvRect>();

                Cv2.EqualizeHist(gray, gray);

                const double scaleFactor = 1.05;
                const int minN = 4;
                const int profileMinN = 6;
                var minSize = new OcvSize(30, 30);

                var bag = new List<OcvRect>();
                bag.AddRange(_cascadeFrontal.DetectMultiScale(
                    gray, scaleFactor, minN, HaarDetectionTypes.ScaleImage, minSize));

                if (_cascadeAlt2 != null)
                    bag.AddRange(_cascadeAlt2.DetectMultiScale(
                        gray, scaleFactor, minN, HaarDetectionTypes.ScaleImage, minSize));

                if (_cascadeProfile != null)
                {
                    bag.AddRange(_cascadeProfile.DetectMultiScale(
                        gray, scaleFactor, profileMinN, HaarDetectionTypes.ScaleImage, minSize));

                    using (var flipped = new Mat())
                    {
                        Cv2.Flip(gray, flipped, FlipMode.Y);
                        foreach (var r in _cascadeProfile.DetectMultiScale(
                            flipped, scaleFactor, profileMinN, HaarDetectionTypes.ScaleImage, minSize))
                        {
                            bag.Add(new OcvRect(fw - r.X - r.Width, r.Y, r.Width, r.Height));
                        }
                    }
                }

                int maxFaceW = (int)(fw * MaxFaceFrameFraction);
                int maxFaceH = (int)(fh * MaxFaceFrameFraction);

                var rects = bag.FindAll(r =>
                {
                    if (r.Width <= 0 || r.Height <= 0) return false;
                    if (r.Width > maxFaceW || r.Height > maxFaceH) return false;
                    double ratio = (double)r.Width / r.Height;
                    return ratio >= MinFaceAspect && ratio <= MaxFaceAspect;
                });

                for (int i = 0; i < rects.Count; i++)
                    rects[i] = ExpandAndClamp(rects[i], fw, fh);

                return rects.ToArray();
            }
        }

        private static OcvRect ExpandAndClamp(OcvRect r, int fw, int fh)
        {
            int padX = (int)(r.Width * 0.08);
            int padY = (int)(r.Height * 0.08);
            int nx = Math.Max(0, r.X - padX);
            int ny = Math.Max(0, r.Y - padY);
            return new OcvRect(
                nx, ny,
                Math.Min(fw - nx, r.Width + padX * 2),
                Math.Min(fh - ny, r.Height + padY * 2));
        }

        // ── Blur ─────────────────────────────────────────────────────────────

        public static void BlurFacesOnBitmap(Bitmap bmp, IReadOnlyList<Rectangle> faces)
        {
            if (bmp == null || faces == null || faces.Count == 0) return;
            var ocvRects = new OcvRect[faces.Count];
            for (int i = 0; i < faces.Count; i++)
                ocvRects[i] = new OcvRect(faces[i].X, faces[i].Y, faces[i].Width, faces[i].Height);
            BlurFacesOnBitmap(bmp, (IReadOnlyList<OcvRect>)ocvRects);
        }

        public static void BlurFacesOnBitmap(Bitmap bmp, IReadOnlyList<OcvRect> faces)
        {
            if (bmp == null || faces == null || faces.Count == 0) return;
            try
            {
                int bmpW = bmp.Width, bmpH = bmp.Height;
                BitmapData bmpData = bmp.LockBits(
                    new Rectangle(0, 0, bmpW, bmpH),
                    ImageLockMode.ReadWrite,
                    PixelFormat.Format32bppArgb);
                try
                {
                    using (var fullMat = Mat.FromPixelData(bmpH, bmpW, MatType.CV_8UC4,
                                                           bmpData.Scan0, bmpData.Stride))
                    {
                        foreach (var face in faces)
                        {
                            int fx = Math.Max(0, face.X);
                            int fy = Math.Max(0, face.Y);
                            int fw = Math.Min(face.Width, bmpW - fx);
                            int fh = Math.Min(face.Height, bmpH - fy);
                            if (fw <= 0 || fh <= 0) continue;

                            using (var roi = new Mat(fullMat, new OcvRect(fx, fy, fw, fh)))
                            {
                                int k = Math.Max(15, Math.Min(fw, fh) / 3);
                                if (k % 2 == 0) k++;
                                var kSize = new OcvSize(k, k);
                                for (int pass = 0; pass < 3; pass++)
                                    Cv2.GaussianBlur(roi, roi, kSize, 0);
                            }
                        }
                    }
                }
                finally { bmp.UnlockBits(bmpData); }
            }
            catch { /* never crash the render pipeline */ }
        }

        public static void DetectAndBlur(byte[] bgraBuffer, int width, int height, Bitmap targetBitmap)
        {
            var faces = DetectFaces(bgraBuffer, width, height);
            if (faces.Count > 0)
                BlurFacesOnBitmap(targetBitmap, faces);
        }

        // ── Helpers ──────────────────────────────────────────────────────────

        private static CascadeClassifier TryLoadCascade(string path)
        {
            if (!File.Exists(path)) return null;
            var cc = new CascadeClassifier(path);
            return cc.Empty() ? null : cc;
        }

        public static string DefaultCascadePath()
        {
            string exeDir = System.Windows.Forms.Application.StartupPath;
            string p1 = Path.Combine(exeDir, "haarcascade_frontalface_default.xml");
            if (File.Exists(p1)) return p1;
            string p2 = Path.Combine(exeDir, "haarcascades", "haarcascade_frontalface_default.xml");
            return File.Exists(p2) ? p2 : p1;
        }
    }
}
