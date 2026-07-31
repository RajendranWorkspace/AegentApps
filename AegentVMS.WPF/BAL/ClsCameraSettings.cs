using AegentDataLibrary.DataModels;
using Azure.Core;
using LibVLCSharp.Shared;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace AegentVMS.BAL
{
    public class ClsCameraSettings
    {
        public ClsCameraSettings() { }

        public bool Configuresettings(CameraSettings camerasettingsobj, ref string strResult, ref int StatusCode)
        {
            bool isSuccess = false;
            try
            {
                string Args = GenerateSettingArgument(camerasettingsobj);
                isSuccess = ProcessCameraSettings(Args, ref strResult, ref StatusCode);
            }
            catch (Exception ex)
            {
                throw ex;
            }
            return isSuccess;
        }

        private bool ProcessCameraSettings(string args, ref string strResult, ref int outStatusCode)
        {
           bool IsSuccess = false;

            try
            {
                 
                    // Create process start info with curl command
                    var processInfo = new ProcessStartInfo
                    {
                        FileName = "curl",
                        Arguments = args,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };

                using (var process = new Process { StartInfo = processInfo })
                {
                    // Start the process
                    process.Start();

                    // Read the output asynchronously
                    string output = process.StandardOutput.ReadToEnd();
                    string error = process.StandardError.ReadToEnd();

                    //// Wait for the process to exit
                    //await process.WaitForExit();

                    if (process.ExitCode == 0)
                    {
                        // Split output by new lines
                        string[] lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                        int statusCode = -1;
                        string jsonPart = lines.Length > 0 ? lines[0] : null;
                        string statusCodeLine = lines.Length > 1 ? lines[1] : null;

                        if (!string.IsNullOrEmpty(statusCodeLine) && statusCodeLine.StartsWith("StatusCode:", StringComparison.OrdinalIgnoreCase))
                        {
                            string codePart = statusCodeLine.Substring("StatusCode:".Length).Trim();
                            if (!int.TryParse(codePart, out statusCode))
                            {
                                statusCode = -1; // fallback if parsing fails
                            }
                            if (statusCode == 200)
                            {
                                IsSuccess = true;
                            }

                            outStatusCode = statusCode;
                        }

                        // Parse the JSON response
                        if (!string.IsNullOrEmpty(jsonPart))
                        {
                            // Parse the JSON response
                            if (IsValidJsonObject(jsonPart))
                            {
                                // Clean up the response (remove escape characters)
                                string cleanJson = jsonPart.Replace("\\\"", "\"").Trim();

                                // Remove any leading/trailing quotes if present
                                if (cleanJson.StartsWith("\"") && cleanJson.EndsWith("\""))
                                {
                                    cleanJson = cleanJson.Substring(1, cleanJson.Length - 2);
                                }
                                // Parse using System.Text.Json (for .NET Core/5+)
                                using (JsonDocument document = JsonDocument.Parse(cleanJson))
                                {
                                    var root = document.RootElement;
                                    //strResult = ListAllElementsAsString(root, "");
                                    // Check if it has a "result" property
                                    if (root.TryGetProperty("result", out JsonElement resultElement))
                                    {
                                        // Extract model information
                                        if (resultElement.TryGetProperty("model", out JsonElement modelElement))
                                        {
                                            strResult = modelElement.GetString();
                                        }

                                        // Extract timezone information
                                        if (resultElement.TryGetProperty("timezone", out JsonElement timezoneElement))
                                        {
                                            strResult = timezoneElement.GetString();
                                        }

                                        // Extract timezone information
                                        if (resultElement.TryGetProperty("error", out JsonElement errorElement))
                                        {
                                            strResult = errorElement.GetString();
                                        }

                                        // Extract enabled information
                                        if (resultElement.TryGetProperty("enabled", out JsonElement recordElement))
                                        {
                                            strResult = recordElement.ToString();
                                        }
                                    }

                                    if (root.TryGetProperty("msg", out JsonElement msgresultElement))
                                    {
                                        strResult = msgresultElement.GetString();
                                    }

                                }
                                //strResult = "";
                            }
                            else
                            {
                                strResult = jsonPart;
                            }
                        }

                    }
                }
                return IsSuccess;
            }
            catch (Exception)
            {

                throw;
            }
        }

        public bool IsValidJsonObject(string jsonString)
        {
            if (string.IsNullOrWhiteSpace(jsonString))
                return false;
            try
            {
                using (JsonDocument doc = JsonDocument.Parse(jsonString))
                {
                    return doc.RootElement.ValueKind == JsonValueKind.Object;
                }

            }
            catch (JsonException)
            {
                // Parsing failed, not valid JSON
                return false;
            }
        }

        private string GenerateSettingArgument(CameraSettings camerasettingsobj)
        {
            string OutputArgs = string.Empty;
            int timeoutSeconds = 5;
            try
            {
                switch (camerasettingsobj.SettingType)
                {
                    case "info":
                        // Create the full payload object
                        var payload = new
                        {
                            accessToken = camerasettingsobj.AccessToken
                        };
                        // Serialize payload to JSON string
                        string jsonPayload = JsonSerializer.Serialize(payload);
                        timeoutSeconds = 2;
                        // Escape double quotes for Windows CMD curl command
                        string escapedJson = jsonPayload.Replace("\"", "\\\"");
                        OutputArgs = $"-d \"{escapedJson}\" -H \"Content-Type: application/json\" -X POST -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/info";
                        break;
                    case "rtsp-get":
                        var rtspgetpayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken
                        };
                        string jsonrtspgetpayload = JsonSerializer.Serialize(rtspgetpayload);
                        string escapedrtspgetJson = jsonrtspgetpayload.Replace("\"", "\\\"");
                        OutputArgs = $"-d  \"{escapedrtspgetJson}\" -H \"Content-Type: application/json\" -X POST -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/action/rtsp/get";
                        break;
                    case "RTSP":
                        // Create the full payload object
                        var RTSPpayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken,
                            enable = camerasettingsobj.Enable
                        };
                        // Serialize payload to JSON string
                        string jsonRTSPPayload = JsonSerializer.Serialize(RTSPpayload);
                        timeoutSeconds = 10;
                        // Escape double quotes for Windows CMD curl command
                        string escapedRTSPJson = jsonRTSPPayload.Replace("\"", "\\\"");
                        //OutputArgs = $"-d  \"{escapedRTSPJson}\" -H \"Content-Type: application/json\" -X POST -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/action/rtsp/set";
                        OutputArgs = $"-d  \"{escapedRTSPJson}\" -H \"Content-Type: application/json\" -X POST -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/action/rtsp/set";
                        break;

                    case "admin-get":
                        // Create the full payload object
                        var AdminGetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken,
                            enable = camerasettingsobj.Enable
                        };
                        // Serialize payload to JSON string
                        string jsonAdminGetPayload = JsonSerializer.Serialize(AdminGetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedAdminGetJson = jsonAdminGetPayload.Replace("\"", "\\\"");
                        OutputArgs = $"-d  \"{escapedAdminGetJson}\" -H \"Content-Type: application/json\" -X POST -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/mode/admin/get";
                        break;

                    case "admin-set":
                        // Create the full payload object
                        var AdminSetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken,
                            enable = camerasettingsobj.Enable 
                        };
                        // Serialize payload to JSON string
                        string jsonAdminSetPayload = JsonSerializer.Serialize(AdminSetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedAdminSetJson = jsonAdminSetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d  \"{escapedAdminSetJson}\" -H \"Content-Type: application/json\" -X POST -w \"\\nStatusCode: %{{http_code}}\\n\"  --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/mode/admin/set";

                        break;
                    case "resolution-get":
                        // Create the full payload object
                        var AdminResGetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken
                        };
                        // Serialize payload to JSON string
                        string jsonResGetPayload = JsonSerializer.Serialize(AdminResGetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedResGetJson = jsonResGetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d  \"{escapedResGetJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/video/resolution/get";
                        break;
                    case "resolution-set":
                        // Create the full payload object
                        var AdminResSetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken,
                            width = camerasettingsobj.width,
                            height = camerasettingsobj.height
                        };
                        // Serialize payload to JSON string
                        string jsonResSetPayload = JsonSerializer.Serialize(AdminResSetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedResSetJson = jsonResSetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d \"{escapedResSetJson}\"  -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/video/resolution/set";
                        break;
                    case "fps-get":
                        // Create the full payload object
                        var fpsgetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken,
                            width = camerasettingsobj.width,
                            height = camerasettingsobj.height
                        };
                        // Serialize payload to JSON string
                        string jsonfpsgetPayload = JsonSerializer.Serialize(fpsgetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedfpsgetJson = jsonfpsgetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d \"{escapedfpsgetJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/video/fps/get";

                        break;
                    case "fps-set":
                        // Create the full payload object
                        var fpssetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken,
                            fps = camerasettingsobj.fps
                        };
                        // Serialize payload to JSON string
                        string jsonfpssetPayload = JsonSerializer.Serialize(fpssetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedfpssetJson = jsonfpssetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d  \"{escapedfpssetJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/video/fps/set";

                        break;
                    case "bps-get":
                        // Create the full payload object
                        var bpsgetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken
                        };
                        // Serialize payload to JSON string
                        string jsonbpsgetPayload = JsonSerializer.Serialize(bpsgetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedbpsgetJson = jsonbpsgetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d \"{escapedbpsgetJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/video/bps/get";

                        break;
                    case "bps-set":
                        // Create the full payload object
                        var bpssetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken,
                            bps = camerasettingsobj.bps
                        };
                        // Serialize payload to JSON string
                        string jsonbpssetPayload = JsonSerializer.Serialize(bpssetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedbpssetJson = jsonbpssetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d  \"{escapedbpssetJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/video/bps/set";

                        break;
                    case "mode-get":
                        // Create the full payload object
                        var modegetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken
                        };
                        // Serialize payload to JSON string
                        string jsonmodegetPayload = JsonSerializer.Serialize(modegetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedmodegetJson = jsonmodegetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d  \"{escapedmodegetJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/camera/mode/get";

                        break;
                    case "mode-set":
                        // Create the full payload object
                        var modesetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken,
                            mode = camerasettingsobj.Mode
                        };
                        // Serialize payload to JSON string
                        string jsonmodesetPayload = JsonSerializer.Serialize(modesetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedmodesetJson = jsonmodesetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d  \"{escapedmodesetJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/camera/mode/set";

                        break;
                    case "volume-set":
                        // Create the full payload object
                        var volumesetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken,
                            volume = camerasettingsobj.Volume
                        };
                        // Serialize payload to JSON string
                        string jsonvolumesetPayload = JsonSerializer.Serialize(volumesetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedvolumesetJson = jsonvolumesetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d  \"{escapedvolumesetJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/volume/set";

                        break;
                    case "interval-get":

                        // Create the full payload object
                        var intvlgetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken
                        };
                        // Serialize payload to JSON string
                        string jsonintvlgetPayload = JsonSerializer.Serialize(intvlgetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedintvlgetJson = jsonintvlgetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d \"{escapedintvlgetJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/record/interval/get";

                        break;
                    case "interval-set":
                        // Create the full payload object
                        var intvlsetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken,
                            interval = camerasettingsobj.interval
                        };
                        // Serialize payload to JSON string
                        string jsonintvlsetPayload = JsonSerializer.Serialize(intvlsetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedintvlsetJson = jsonintvlsetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d  \"{escapedintvlsetJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/record/interval/set";

                        break;
                    case "loop-get":
                        // Create the full payload object
                        var loopgetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken
                        };
                        // Serialize payload to JSON string
                        string jsonloopgetPayload = JsonSerializer.Serialize(loopgetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedloopgetJson = jsonloopgetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d \"{escapedloopgetJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/record/loop/get";

                        break;
                    case "loop-set":
                        // Create the full payload object
                        var loopsetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken,
                            enable = camerasettingsobj.Enable
                        };
                        // Serialize payload to JSON string
                        string jsonloopsetPayload = JsonSerializer.Serialize(loopsetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedloopsetJson = jsonloopsetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d  \"{escapedloopsetJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/record/loop/set";

                        break;
                    case "mute-get":
                        // Create the full payload object
                        var mutegetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken
                        };
                        // Serialize payload to JSON string
                        string jsonmutegetPayload = JsonSerializer.Serialize(mutegetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedmutegetJson = jsonmutegetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d \"{escapedmutegetJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/record/mute/get";

                        break;
                    case "mute-set":
                        // Create the full payload object
                        var mutesetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken,
                            enable = camerasettingsobj.Enable
                        };
                        // Serialize payload to JSON string
                        string jsonmutesetPayload = JsonSerializer.Serialize(mutesetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedmutesetJson = jsonmutesetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d  \"{escapedmutesetJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/record/mute/set";

                        break;
                    case "voice-get":
                        // Create the full payload object
                        var voicegetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken
                        };
                        // Serialize payload to JSON string
                        string jsonvoicegetPayload = JsonSerializer.Serialize(voicegetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedvoicegetJson = jsonvoicegetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d \"{escapedvoicegetJson}\"  -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/record/voice/get";

                        break;
                    case "voice-set":
                        // Create the full payload object
                        var voicesetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken,
                            enable = camerasettingsobj.Enable
                        };
                        // Serialize payload to JSON string
                        string jsonvoicesetPayload = JsonSerializer.Serialize(voicesetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedvoicesetJson = jsonvoicesetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d  \"{escapedvoicesetJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/record/voice/set";

                        break;
                    case "prerecord-get":
                        // Create the full payload object
                        var prerecordgetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken
                        };
                        // Serialize payload to JSON string
                        string jsonprerecordgetPayload = JsonSerializer.Serialize(prerecordgetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedprerecordgetJson = jsonprerecordgetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d \"{escapedprerecordgetJson}\"  -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/record/pre/duration/get";

                        break;
                    case "prerecord-set":
                        // Create the full payload object
                        var prerecordsetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken,
                            enable = camerasettingsobj.Enable
                        };
                        // Serialize payload to JSON string
                        string jsonprerecordsetPayload = JsonSerializer.Serialize(prerecordsetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedprerecordsetJson = jsonprerecordsetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d  \"{escapedprerecordsetJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/record/prerecord/set";

                        break;
                    case "prerecordduration-get":
                        // Create the full payload object
                        var prerecorddurationgetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken
                        };
                        // Serialize payload to JSON string
                        string jsonprerecorddurationgetPayload = JsonSerializer.Serialize(prerecorddurationgetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedprerecorddurgetJson = jsonprerecorddurationgetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d \"{escapedprerecorddurgetJson}\"  -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/record/pre/duration/get";

                        break;
                    case "prerecordduration-set":
                        // Create the full payload object
                        var prerecorddursetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken,
                            duration = camerasettingsobj.prerecord
                        };
                        // Serialize payload to JSON string
                        string jsonprerecorddursetPayload = JsonSerializer.Serialize(prerecorddursetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedprerecorddursetJson = jsonprerecorddursetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d  \"{escapedprerecorddursetJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/record/pre/duration/set";

                        break;
                    case "shock-get":
                        // Create the full payload object
                        var shockgetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken
                        };
                        // Serialize payload to JSON string
                        string jsonshockgetPayload = JsonSerializer.Serialize(shockgetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedshockgetJson = jsonshockgetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d \"{escapedshockgetJson}\"  -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/event/shock/get";

                        break;
                    case "shock-set":
                        // Create the full payload object
                        var shocksetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken,
                            enable = camerasettingsobj.Enable
                        };
                        // Serialize payload to JSON string
                        string jsonshocksetPayload = JsonSerializer.Serialize(shocksetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedshocksetJson = jsonshocksetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d  \"{escapedshocksetJson}\" -H \"Content-Type: application/json\" -X POST -w \"\\nStatusCode: %{{http_code}}\\n\"  --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/event/shock/set";

                        break;
                    case "language-get":
                        // Create the full payload object
                        var languagegetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken
                        };
                        // Serialize payload to JSON string
                        string jsonlanguagegetPayload = JsonSerializer.Serialize(languagegetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedlanguagegetJson = jsonlanguagegetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d \"{escapedlanguagegetJson}\"  -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/etc/language/get";

                        break;
                    case "language-set":
                        // Create the full payload object
                        var languagesetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken,
                            language = camerasettingsobj.language
                        };
                        // Serialize payload to JSON string
                        string jsonlanguagesetPayload = JsonSerializer.Serialize(languagesetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedlanguagesetJson = jsonlanguagesetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d  \"{escapedlanguagesetJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/etc/language/set";

                        break;
                    case "timezone-get":
                        // Create the full payload object
                        var timezonegetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken
                        };
                        // Serialize payload to JSON string
                        string jsontimezonegetPayload = JsonSerializer.Serialize(timezonegetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedtimezonegetJson = jsontimezonegetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d \"{escapedtimezonegetJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/etc/timezone/get";

                        break;
                    case "timezone-set":
                        // Create the full payload object
                        var timezonesetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken,
                            timezone = camerasettingsobj.timezone
                        };
                        // Serialize payload to JSON string
                        string jsontimezonesetPayload = JsonSerializer.Serialize(timezonesetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedtimezonesetJson = jsontimezonesetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d  \"{escapedtimezonesetJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/etc/timezone/set";

                        break;
                    case "autoqr-get":
                        // Create the full payload object
                        var autoqrgetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken
                        };
                        // Serialize payload to JSON string
                        string jsonautoqrgetPayload = JsonSerializer.Serialize(autoqrgetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedautoqrgetJson = jsonautoqrgetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d \"{escapedautoqrgetJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/etc/autoqr/get";

                        break;
                    case "autoqr-set":
                        // Create the full payload object
                        var autoqrsetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken,
                            enable = camerasettingsobj.Enable
                        };
                        // Serialize payload to JSON string
                        string jsonautoqrsetPayload = JsonSerializer.Serialize(autoqrsetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedautoqrsetJson = jsonautoqrsetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d  \"{escapedautoqrsetJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/etc/autoqr/set";

                        break;
                    case "qrcode-set":
                        // Create the full payload object
                        var qrcodesetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken,
                            name = camerasettingsobj.name,
                            url = camerasettingsobj.url,
                            id = camerasettingsobj.id,
                            password = camerasettingsobj.password
                        };
                        // Serialize payload to JSON string
                        string jsonqrcodesetPayload = JsonSerializer.Serialize(qrcodesetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedqrcodesetJson = jsonqrcodesetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d  \"{escapedqrcodesetJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/etc/qrcode";

                        break;
                    case "silent-get":
                        // Create the full payload object
                        var silentgetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken
                        };
                        // Serialize payload to JSON string
                        string jsonsilentgetPayload = JsonSerializer.Serialize(silentgetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedsilentgetJson = jsonsilentgetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d \"{escapedsilentgetJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/etc/silent/get";

                        break;
                    case "silent-set":
                        // Create the full payload object
                        var silentsetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken,
                            enable = camerasettingsobj.Enable
                        };
                        // Serialize payload to JSON string
                        string jsonsilentsetPayload = JsonSerializer.Serialize(silentsetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedsilentsetJson = jsonsilentsetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d  \"{escapedsilentsetJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/etc/silent/set";

                        break;
                    case "wifi-get":
                        // Create the full payload object
                        var wifigetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken
                        };
                        // Serialize payload to JSON string
                        string jsonwifigetPayload = JsonSerializer.Serialize(wifigetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedwifigetJson = jsonwifigetPayload.Replace("\"", "\\\"");
                        OutputArgs = $"-d \"{escapedwifigetJson}\"  -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/network/wifi/get";
                        break;
                    case "wifi-set":
                        // Create the full payload object
                        var wifisetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken,
                            ssid = camerasettingsobj.ssid,
                            password = camerasettingsobj.password
                        };
                        // Serialize payload to JSON string
                        string jsonwifisetPayload = JsonSerializer.Serialize(wifisetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedwifisetJson = jsonwifisetPayload.Replace("\"", "\\\"");
                        OutputArgs = $"-d \"{escapedwifisetJson}\"  -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/network/wifi/set";

                        break;
                    case "wifi-setstatic":
                        // Create the full payload object
                        var wifistaticPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken,
                            ssid = camerasettingsobj.ssid,
                            password = camerasettingsobj.password,
                            ip = camerasettingsobj.ip,
                            gateway = camerasettingsobj.gateway,
                            dns = camerasettingsobj.dns,
                        };
                        // Serialize payload to JSON string
                        string jsonwifistaticPayload = JsonSerializer.Serialize(wifistaticPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedwifistaticJson = jsonwifistaticPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d  \"{escapedwifistaticJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/network/wifi/static";

                        break;

                    case "record-get":
                        // Create the full payload object
                        var recordgetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken
                        };
                        // Serialize payload to JSON string
                        string jsonrecordgetPayload = JsonSerializer.Serialize(recordgetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedrecordgetJson = jsonrecordgetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d \"{escapedrecordgetJson}\"  -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/action/record/get";

                        break;
                    case "record-set":
                        // Create the full payload object
                        var recordsetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken,
                            enable = camerasettingsobj.Enable
                        };
                        // Serialize payload to JSON string
                        string jsonrecordsetPayload = JsonSerializer.Serialize(recordsetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedrecordsetJson = jsonrecordsetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d  \"{escapedrecordsetJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/action/record/set";

                        break;
                    case "flash-get":
                        // Create the full payload object
                        var flashgetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken
                        };
                        // Serialize payload to JSON string
                        string jsonflashgetPayload = JsonSerializer.Serialize(flashgetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedflashgetJson = jsonflashgetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d \"{escapedflashgetJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/action/flash/get";

                        break;
                    case "flash-set":
                        // Create the full payload object
                        var flashsetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken,
                            enable = camerasettingsobj.Enable
                        };
                        // Serialize payload to JSON string
                        string jsonflashsetPayload = JsonSerializer.Serialize(flashsetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedflashsetJson = jsonflashsetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d  \"{escapedflashsetJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/action/flash/set";

                        break;
                    case "record-start":
                        // Create the full payload object
                        var AdminRecordPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken,
                            enable = camerasettingsobj.Enable
                        };
                        // Serialize payload to JSON string
                        string jsonRecordPayload = JsonSerializer.Serialize(AdminRecordPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedRecordJson = jsonRecordPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d  \"{escapedRecordJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/action/record/set";

                        break;
                    case "list-files":
                        // Create the full payload object
                        var listPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken,
                            skip = "0",
                            take = "100000"
                        };
                        // Serialize payload to JSON string
                        string jsondownlistPayload = JsonSerializer.Serialize(listPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedlistJson = jsondownlistPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d  \"{escapedlistJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/media/list/{camerasettingsobj.MediaType}/{camerasettingsobj.MediaSort}";
                        break;
                    case "download-files":
                        // Create the full payload object
                        var downloadPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken
                        };
                        // Serialize payload to JSON string
                        string jsondownloadPayload = JsonSerializer.Serialize(downloadPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapeddownloadJson = jsondownloadPayload.Replace("\"", "\\\"");
                        OutputArgs = $"-d \"{escapeddownloadJson}\"  -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/media/download/{camerasettingsobj.id} --output {camerasettingsobj.FileName}";
                        break;
                    case "delete-files":
                        // Create the full payload object
                        var deletePayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken,
                            fileIds = camerasettingsobj.fileIds
                        };
                        // Serialize payload to JSON string
                        string jsondowndeletePayload = JsonSerializer.Serialize(deletePayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapeddelJson = jsondowndeletePayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d \"{escapeddelJson}\"  -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/media/delete";
                        break;
                    case "record-stop":
                        // Create the full payload object
                        var AdminRecordStopPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken,
                            enable = camerasettingsobj.Enable
                        };
                        // Serialize payload to JSON string
                        string jsonRecordStopPayload = JsonSerializer.Serialize(AdminRecordStopPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedRecordStopJson = jsonRecordStopPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d  \"{escapedRecordStopJson}\"  -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/action/record/set";
                        break;
                    case "blesync-get":
                        // Create the full payload object
                        var blesyncgetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken
                        };
                        // Serialize payload to JSON string
                        string jsonblesyncgetPayload = JsonSerializer.Serialize(blesyncgetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedblesyncgetJson = jsonblesyncgetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d \"{escapedblesyncgetJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/record/blesync/get";

                        break;
                    case "blesync-set":
                        // Create the full payload object
                        var blesyncsetPayload = new
                        {
                            accessToken = camerasettingsobj.AccessToken,
                            enable = camerasettingsobj.Enable
                        };
                        // Serialize payload to JSON string
                        string jsonblesyncsetPayload = JsonSerializer.Serialize(blesyncsetPayload);
                        // Escape double quotes for Windows CMD curl command
                        string escapedblesyncsetJson = jsonblesyncsetPayload.Replace("\"", "\\\"");

                        OutputArgs = $"-d  \"{escapedblesyncsetJson}\" -H \"Content-Type: application/json\" -X POST  -w \"\\nStatusCode: %{{http_code}}\\n\" --connect-timeout {timeoutSeconds} http://{camerasettingsobj.IPAddress}:8080/settings/record/blesync/set";

                        break;

                }

            }
            catch (Exception)
            {

                throw;
            }

            return OutputArgs;
        }
    }
}
