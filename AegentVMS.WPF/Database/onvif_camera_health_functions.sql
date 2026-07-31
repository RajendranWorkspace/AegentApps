-- ═══════════════════════════════════════════════════════════════════════════
-- ONVIF camera health monitor — database functions
-- Called by OnvifCameraHealthService in AegentVMS.WPF every N minutes.
--
-- NOTE: device.deviceid is a VARCHAR business identifier ("CCTV-CAMERA1",
-- "LF0116", "102020175", …) — it must NOT be cast to INTEGER. All keying is
-- done on device.deviceitemid (integer), which also joins deviceimports.
-- ═══════════════════════════════════════════════════════════════════════════

-- Drop old versions first (return type / parameter names changed).
DROP FUNCTION IF EXISTS public.get_inactiveonvifcameras();
DROP FUNCTION IF EXISTS public.update_onvifcamera_details(INTEGER, TEXT, VARCHAR);
DROP FUNCTION IF EXISTS public.update_onvifcamera_details(INTEGER, INTEGER, TEXT);
DROP FUNCTION IF EXISTS public.update_device_status(INTEGER, VARCHAR);

-- ── Inactive live-feed cameras with their LiveDetails fields ────────────────
CREATE FUNCTION public.get_inactiveonvifcameras()
RETURNS TABLE (
    deviceitemid      INTEGER,
    deviceid          VARCHAR,
    fcol01            VARCHAR,
    devicename        VARCHAR,
    protocoltype      TEXT,
    rtspurl           TEXT,
    username          TEXT,
    password          TEXT,
    transportprotocol TEXT,
    uuid              TEXT,
    macaddress        TEXT,
    serialnumber      TEXT
)
LANGUAGE plpgsql
AS $$
BEGIN
    RETURN QUERY
    SELECT
        d.deviceitemid::INTEGER,
        d.deviceid::VARCHAR,
        d.fcol01::VARCHAR,
        d.devicename::VARCHAR,
        regexp_replace(
            ((xpath('/r/LiveDetails/ProtocolType/text()', ('<r>' || di.livedetails || '</r>')::xml))[1])::text,
            '^<text>|</text>$', '', 'g'
        ) AS protocoltype,
        regexp_replace(
            ((xpath('/r/LiveDetails/URL/text()', ('<r>' || di.livedetails || '</r>')::xml))[1])::text,
            '^<text>|</text>$', '', 'g'
        ) AS rtspurl,
        regexp_replace(
            ((xpath('/r/LiveDetails/Username/text()', ('<r>' || di.livedetails || '</r>')::xml))[1])::text,
            '^<text>|</text>$', '', 'g'
        ) AS username,
        regexp_replace(
            ((xpath('/r/LiveDetails/Password/text()', ('<r>' || di.livedetails || '</r>')::xml))[1])::text,
            '^<text>|</text>$', '', 'g'
        ) AS password,
        regexp_replace(
            ((xpath('/r/LiveDetails/TransportProtocol/text()', ('<r>' || di.livedetails || '</r>')::xml))[1])::text,
            '^<text>|</text>$', '', 'g'
        ) AS transportprotocol,
        regexp_replace(
            ((xpath('/r/LiveDetails/UUID/text()', ('<r>' || di.livedetails || '</r>')::xml))[1])::text,
            '^<text>|</text>$', '', 'g'
        ) AS uuid,
        regexp_replace(
            ((xpath('/r/LiveDetails/MACAddress/text()', ('<r>' || di.livedetails || '</r>')::xml))[1])::text,
            '^<text>|</text>$', '', 'g'
        ) AS macaddress,
        regexp_replace(
            ((xpath('/r/LiveDetails/SerialNumber/text()', ('<r>' || di.livedetails || '</r>')::xml))[1])::text,
            '^<text>|</text>$', '', 'g'
        ) AS serialnumber
    FROM device d
    INNER JOIN deviceimports di
        ON di.deviceitemid = d.deviceitemid
    WHERE d.fcol02 = 'Inactive'
      AND d.islivefeed = TRUE
    ORDER BY d.devicename;
END;
$$;

-- ── Rewrite LiveDetails (new RTSP URL after an IP change) + reactivate ──────
-- Called when the health monitor re-identifies a camera at a new address.
-- Scoped by customer for safety; the recovered camera is set back to 'Active'.
--
-- NOTE: the livedetails column may hold two sibling XML sections —
-- <LiveDetails>…</LiveDetails><DeviceDiscovery>…</DeviceDiscovery> (see
-- LiveDetailsXml in AegentVMS.WPF). p_livedetails carries only the rebuilt
-- <LiveDetails> section; an existing <DeviceDiscovery> section is preserved
-- by appending it back. The xpath reads above wrap the value in <r>…</r> so
-- both old single-root rows and new multi-section rows parse.
CREATE FUNCTION public.update_onvifcamera_details(
    p_customerid   INTEGER,
    p_deviceitemid INTEGER,
    p_livedetails  TEXT
)
RETURNS INTEGER
LANGUAGE plpgsql
AS $$
DECLARE
    rows_updated INTEGER := 0;
BEGIN
    UPDATE deviceimports di
       SET livedetails = p_livedetails ||
                         COALESCE(substring(di.livedetails
                                            FROM '<DeviceDiscovery>.*</DeviceDiscovery>'), '')
      FROM device d
     WHERE d.deviceitemid = p_deviceitemid
       AND d.customerid   = p_customerid
       AND di.deviceitemid = d.deviceitemid;
    GET DIAGNOSTICS rows_updated = ROW_COUNT;

    UPDATE device
       SET fcol02 = 'Active'
     WHERE deviceitemid = p_deviceitemid
       AND customerid   = p_customerid;

    RETURN rows_updated;
END;
$$;

-- ── Set only the device status (mark Offline) ───────────────────────────────
CREATE FUNCTION public.update_device_status(
    p_deviceitemid INTEGER,
    p_status       VARCHAR
)
RETURNS INTEGER
LANGUAGE plpgsql
AS $$
DECLARE
    rows_updated INTEGER := 0;
BEGIN
    UPDATE device
       SET fcol02 = p_status
     WHERE deviceitemid = p_deviceitemid;
    GET DIAGNOSTICS rows_updated = ROW_COUNT;

    RETURN rows_updated;
END;
$$;
