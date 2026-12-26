# PoleView — 4-Camera Bird's-Eye View Stitcher (.NET 10 MVC)

ASP.NET Core 10 MVC web application that reads 4 camera streams mounted around a pole (such as the [4-way Wyze Cam v3 T-post mount](../README.md#4-way-wyze-cam-v3-mount) at 0°, 90°, 180°, and 270°) and stitches them in real time into a single top-down **bird's-eye view** video feed of the area surrounding the pole.

## Features

- **Real-Time Bird's-Eye Stitching (IPM)**: Projects each camera onto the ground plane (`Z = 0`) using a 3D pinhole pose model (azimuth, downward tilt, roll trim, mount height, radial collar offset, horizontal FOV, and Brown-Conrady radial lens distortion) or an optional manual 4-point ground homography.
- **Precomputed Bilinear Lookup Table**: Precomputes pixel sampling offsets, bilinear interpolation weights, and smooth raised-cosine angular + edge feathering so stitching runs at high frame rates in pure managed .NET with zero fragile native OpenCV dependencies.
- **Multi-Protocol Video Ingestion**:
  - `rtsp://`, `rtsps://`, `rtmp://`, HLS `.m3u8`, local `.mp4`/`.mkv` files, and `/dev/video*` via `ffmpeg` (auto-reconnecting with exponential backoff)
  - Direct HTTP `multipart/x-mixed-replace` MJPEG streams (pure .NET, no FFmpeg needed)
  - Periodic HTTP JPEG/PNG snapshot URLs
  - Built-in **3D Perspective Simulator** (`sim://north`, `sim://east`, `sim://south`, `sim://west`) so the app runs immediately without physical cameras attached
- **Live Video Output & Calibration UI**:
  - Live stitched MJPEG stream at `/stream/birdseye.mjpg` (ready for browsers, VLC, OBS, Frigate, and Home Assistant)
  - Single JPEG snapshots at `/stream/birdseye.jpg` and `/stream/camera/{id}.jpg`
  - Individual camera passthrough feeds at `/stream/camera/{id}.mjpg`
  - Interactive calibration page at `/Calibration` with live preview, exposure gain matching, and persisted `App_Data/calibration.json`

## Quick Start

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). For RTSP/H.264 cameras, install `ffmpeg` on your `PATH`.

```bash
dotnet run --project src/PoleView.Web
```

Open the printed local URL (for example `http://localhost:5000`) to see the live bird's-eye view and all 4 pole camera feeds running in simulated mode.

## Connecting 4 Wyze Cam v3 (or RTSP / MJPEG) Streams

Edit [`PoleView.Web/appsettings.json`](PoleView.Web/appsettings.json) or update stream URLs live on the **`/Calibration`** page:

```json
"Cameras": [
  { "Id": "north", "Name": "North (0°)",  "StreamUrl": "rtsp://user:pass@192.168.1.51/live", "AzimuthDegrees": 0,   "TiltDownDegrees": 38, "HorizontalFovDegrees": 110, "RadialDistortionK1": -0.10 },
  { "Id": "east",  "Name": "East (90°)",  "StreamUrl": "rtsp://user:pass@192.168.1.52/live", "AzimuthDegrees": 90,  "TiltDownDegrees": 38, "HorizontalFovDegrees": 110, "RadialDistortionK1": -0.10 },
  { "Id": "south", "Name": "South (180°)","StreamUrl": "rtsp://user:pass@192.168.1.53/live", "AzimuthDegrees": 180, "TiltDownDegrees": 38, "HorizontalFovDegrees": 110, "RadialDistortionK1": -0.10 },
  { "Id": "west",  "Name": "West (270°)", "StreamUrl": "rtsp://user:pass@192.168.1.54/live", "AzimuthDegrees": 270, "TiltDownDegrees": 38, "HorizontalFovDegrees": 110, "RadialDistortionK1": -0.10 }
]
```

> **Tip for Wyze Cam v3**: Expose RTSP feeds via [wyze-bridge](https://github.com/mrlt8/docker-wyze-bridge), Thingino, or Wyze RTSP firmware, or serve MJPEG via `go2rtc`.

## Endpoints

| Endpoint | Description |
| --- | --- |
| `GET /` | Live bird's-eye dashboard with all 4 source feeds, overlay toggles, and telemetry |
| `GET /Calibration` | Live camera URL, mount geometry, blend feather, and distortion calibration |
| `GET /stream/birdseye.mjpg` | Stitched bird's-eye view live MJPEG video stream |
| `GET /stream/birdseye.jpg` | Latest stitched bird's-eye JPEG snapshot |
| `GET /stream/camera/{id}.mjpg` | Raw MJPEG passthrough for camera `north`, `east`, `south`, `west` (or index `0..3`) |
| `GET /stream/camera/{id}.jpg` | Latest JPEG snapshot for an individual camera |
| `GET /api/status` | Live FPS, stitch latency, LUT build time, and per-camera connection status |
| `GET /api/config` / `PUT /api/config` | Read or update calibration configuration in real time |
| `POST /api/config/reset` | Restore default 4-way T-post calibration |
| `GET /health` | Health check endpoint |

## Build & Test

```bash
dotnet test src/PoleView.sln
```
