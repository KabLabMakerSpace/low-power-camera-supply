# Pole Surround v1

A concept .NET 10 MVC app that captures video from the four Wyze Cam v3 cameras on the 4-way T-post collar and stitches them into one new feed. Its main output is a **bird's-eye view**: the ground around the pole seen from straight above, with the pole in the middle and the stud face at the top. It also has a **360 surround** strip around the pole, compass angle left to right.

It runs without any cameras in **Simulated** mode, which renders a test yard (gridded grass, distance rings, a painted fence ring every 10°, and a red ball circling the pole). Bad stitching shows up there as broken lines. Switch to **Ffmpeg** mode to use real cameras over RTSP, or recorded video files.

This is a v1 concept build. The geometry and blending are real, but the lens model has not been calibrated against an actual Wyze Cam v3 yet. See [What to fill in](#what-to-fill-in) and [Limits of v1](#limits-of-v1).

![Simulated bird's-eye view of the ground around the pole](docs/simulated-topdown.jpg)

The bird's-eye view above comes from the simulated yard. The rings are 1 m apart, the red line runs out from the stud face, and the striped square in the middle is the ground right under the cameras that none of them can see. The red ball is a test object circling the pole. It looks stretched because it stands up off the ground (see [Limits of v1](#limits-of-v1)).

The 360 surround strip from the same cameras:

![Simulated 360 surround strip](docs/simulated-surround.jpg)

## Run it (Windows)

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). For real cameras you also need `ffmpeg` on your PATH, or its full path in `PoleRig:FfmpegPath`.

```powershell
cd C:\_git\low-power-camera-supply\software\PoleSurroundV1
dotnet run --project src\PoleSurroundV1.Web
```

Open http://localhost:5180. It starts in Simulated mode and shows the bird's-eye view first.

Run the tests:

```powershell
dotnet test PoleSurroundV1.slnx
```

## Pages and feeds

| URL | What it is |
| --- | --- |
| `/` | Live page: the bird's-eye view (or the 360 surround strip, from the tab) plus the four camera tiles |
| `/Cameras` | Each camera's source, aim, state, frame rate and last error, plus stitch coverage |
| `/Calibrate` | Adjust each camera's yaw, tilt, roll, field of view and lens terms while watching the stitched view, then save |
| `/stream/stitched/surround` | Stitched 360 feed as MJPEG |
| `/stream/stitched/topdown` | Stitched bird's-eye feed as MJPEG |
| `/stream/camera/{id}` | One camera as MJPEG (`front`, `right`, `back`, `left`) |
| `/snapshot/stitched/{mode}.jpg`, `/snapshot/camera/{id}.jpg` | Single JPEG frames |
| `/api/status` | JSON health of the cameras and the stitcher |

The MJPEG feeds play in a browser `<img>` tag and in VLC (Media → Open Network Stream → `http://localhost:5180/stream/stitched/surround`). A stitched view is only rendered while someone is watching it.

## Getting video off a Wyze Cam v3

Out of the box the Wyze Cam v3 only streams to the Wyze app. The app needs a stream that ffmpeg can open. Three options people use:

| Option | What you do | URL the app reads |
| --- | --- | --- |
| **[docker-wyze-bridge](https://github.com/mrlt8/docker-wyze-bridge)** (what the default settings expect) | Run the bridge in Docker (Docker Desktop on Windows) and sign it in to your Wyze account. Cameras keep the stock firmware. | `rtsp://<bridge-host>:8554/<camera-name>`. The bridge's web page shows each camera's exact stream URL. |
| **Wyze RTSP firmware for the v3** | Install Wyze's RTSP firmware on each camera, then turn on RTSP in the camera's Advanced Settings in the Wyze app. It is a separate beta firmware line. | The URL the Wyze app shows after you set a user name and password |
| **Open camera firmware** ([Thingino](https://thingino.com), which the older [wz_mini_hacks](https://github.com/gtxaspec/wz_mini_hacks) project now points to) | Replace the Wyze firmware so the camera serves RTSP itself, with no Wyze account. The camera then stops working with the Wyze app. Most hands-on of the three; check that your camera's hardware version is supported first. | The RTSP URL from the firmware's own settings page |

The defaults in `appsettings.json` assume docker-wyze-bridge on the same PC, with the four cameras named **pole-front**, **pole-right**, **pole-back** and **pole-left** in the Wyze app:

```
rtsp://localhost:8554/pole-front
rtsp://localhost:8554/pole-right
rtsp://localhost:8554/pole-back
rtsp://localhost:8554/pole-left
```

If the bridge asks for a stream user name and password, put them in the URL (`rtsp://user:pass@localhost:8554/pole-front`). Wyze firmware and cloud changes have broken third-party access before, so check the current notes for whichever option you pick. The app itself only needs a URL or file that ffmpeg can read, so it doesn't care which one you use.

To switch to real cameras, set `"Mode": "Ffmpeg"` in `src/PoleSurroundV1.Web/appsettings.json` and put each camera's URL in its `Source`. Keep URLs with passwords out of the file with user secrets:

```powershell
cd src\PoleSurroundV1.Web
dotnet user-secrets set "PoleRig:Mode" "Ffmpeg"
dotnet user-secrets set "PoleRig:Cameras:0:Source" "rtsp://user:pass@192.168.1.50/live"
```

A local video file also works as a `Source` (for example `C:\clips\front.mp4`). Files are played at real speed on a loop, so you can record each camera once and work on stitching at your desk.

## How the cameras are placed

Positions come from the 4-way collar in [`scad/tpost_wyze_v3_quad_collar.scad`](../../scad/tpost_wyze_v3_quad_collar.scad) and the shelf in [`scad/tpost_wyze_v3_shelf.scad`](../../scad/tpost_wyze_v3_shelf.scad).

The app uses the same axes as the OpenSCAD files:

- Origin on the T-post centreline at ground level.
- **+Y** points out of the stud face. That is "front", yaw 0.
- **+X** is to your right when you stand behind the post facing front.
- **+Z** is up. Units are metres.
- **Yaw** turns clockwise seen from above: front 0°, right 90°, back 180°, left 270°.

From the default SCAD values (4 mm `tpost_clearance`, 8 mm `camera_standoff`, 52 mm shelf), the lens front sits about 107 mm from the collar centre on the front and back cameras, and about 103 mm on the side cameras. The config uses 0.100 m and 0.097 m, a few millimetres behind the lens front where the optical centre is.

## What to fill in

These values depend on how the rig is installed. The defaults are placeholders:

| Setting | Default | What to put |
| --- | --- | --- |
| `Cameras[].HeightM` | 1.5 | Ground to lens centre, in metres. Matters most for the bird's-eye view: a wrong height makes the ground look too big or too small. |
| `Cameras[].TiltDeg` | -30 | How far each camera is tipped down on its magnetic base. A phone level app on the camera front works. See [Aiming for the bird's-eye view](#aiming-for-the-birds-eye-view). |
| `RigHeadingDeg` | 0 | Compass heading the stud face points to (0 = north, 90 = east). Used for the N/E/S/W labels and `NorthUp`. |
| `Cameras[].Source` | bridge URLs | Your four RTSP URLs. |
| `Cameras[].HfovDeg` | 114 | An estimate. Wyze lists the v3 at 130°, and an equidistant lens with 114° across gives about 130° on the diagonal. Fine-tune on the Calibrate page. |
| `Cameras[].K1`, `K2` | 0 | Extra lens distortion terms. Leave at 0 unless straight lines still bend after the HFOV is right. |
| `Cameras[].MountRadiusM` | 0.100 / 0.097 | Only change this if you print the collar with a different `camera_standoff`. |

Other settings:

| Setting | Default | Notes |
| --- | --- | --- |
| `CaptureWidth` × `CaptureHeight` | 640 × 360 | Every camera is scaled to this before stitching. |
| `CaptureFps`, `OutputFps` | 10, 10 | Higher costs CPU. |
| `Panorama.SceneDistanceM` | 8 | Distance where the camera views line up best. Set it near where the interesting things usually are. |
| `Panorama.MinElevationDeg`, `MaxElevationDeg` | -60, 2 | Vertical range of the strip. Match it to the camera tilt. |
| `TopDown.SizePx` | 800 | Size of the square bird's-eye image. |
| `TopDown.RangeM` | 5 | Metres from the pole to the edge of the bird's-eye square. |
| `NorthUp` (both views) | false | Turns the view so north is at the top or centre instead of the stud face. |
| `FeatherFraction` | 0.12 | How wide the blend zone at each image edge is. |
| `CalibrationFile` | `App_Data/calibration.json` | Where the Calibrate page saves. These values override `appsettings.json`. |

## Aiming for the bird's-eye view

The bird's-eye view is built from the ground each camera sees. Tipping the cameras further down shrinks the blind patch under the pole, but each camera then sees less far out. With the default 1.5 m lens height and the 114° lens estimate:

| Camera tilt | Blind patch around the pole | Ground seen out to |
| --- | --- | --- |
| 15° down | about 1.4 m | the horizon |
| 30° down (default) | about 0.8 m | just above the horizon |
| 45° down | about 0.35 m | about 6.5 m |

Mounting the cameras higher spreads the view further out at the same tilt. Keep all four at the same tilt so the seams line up easily.

## Calibrating

1. Open `/Calibrate`. The stitched view is at the top, with one card per camera below.
2. Get the **tilt** and **height** right first. Then use the **bird's-eye** view: ground lines and edges should run straight through the blend zones between cameras.
3. Nudge **yaw** to line up things at about `SceneDistanceM` in the 360 view. Use **roll** to level the horizon and **HFOV** to match the scale across a seam.
4. Press **Save calibration**. The values go to `App_Data/calibration.json` and load on the next start.

## How the stitching works

For each output pixel, the app works out which point in the world it shows. It assumes flat ground at height 0 and, for anything above the horizon, a vertical cylinder `SceneDistanceM` from the pole. It then asks each camera where it sees that point, using that camera's position, aim and lens model. Up to two cameras are blended. Each camera fades out toward its image edges, so seams are soft.

All of that is worked out once and stored in a lookup table. Each new frame is then a fast gather and blend: about 25 ms for the 1440 × 240 strip when tested on a cloud Linux machine. The table is rebuilt only when calibration changes.

Code layout:

```
src/PoleSurroundV1.Core/     no web dependencies
  Configuration/              PoleRigOptions (appsettings), validator, calibration file
  Geometry/CameraModel.cs     camera position, aim, lens (equidistant or rectilinear + k1/k2)
  Stitching/                  scene model, lookup-table builder, stitcher
  Simulation/                 test yard and per-camera renderer
  Capture/                    ffmpeg command line, raw frame reader
src/PoleSurroundV1.Web/      MVC app
  Services/                   capture and stitch background services, feeds, JPEG encoding (SkiaSharp)
  Controllers/                Live, Cameras, Calibrate, MJPEG/snapshot streams, status API
tests/PoleSurroundV1.Tests/  xUnit: lens math, stitch accuracy on the test yard, config, ffmpeg, web endpoints
```

## Limits of v1

- **Parallax.** The four lenses are about 20 cm apart across the pole. Things near `SceneDistanceM`, or flat on the ground, line up. Things much closer (a person 1 m from the pole) show a seam or a double edge.
- **Things that stand up smear outward.** The bird's-eye view treats everything as if it were painted on flat ground. A person, a post or a parked car gets stretched away from the pole, and it can look doubled where two cameras blend. Every bird's-eye camera system has this; flat things like paths, grass and markings look right.
- **Blind patch.** At the default 1.5 m height and 30° tilt, the cameras can't see the ground within about 0.8 m of the pole. The bird's-eye view draws that patch with stripes.
- **No exposure matching.** If one camera faces the sun, its part of the image will look brighter or darker than its neighbours.
- **Lens model.** The equidistant model with 114° is an estimate of the Wyze Cam v3 lens. A proper checkerboard calibration would make seams tighter.
- **Night mode.** In IR mode the cameras send grey images. The stitch should work the same way, but this hasn't been tried.
- **CPU.** Everything runs on the CPU. Four simulated 640 × 360 streams at 10 fps ran comfortably in testing. Full 1080p would need more work, such as GPU stitching.

Ideas for a v2: checkerboard lens calibration, exposure and colour matching between cameras, publishing the stitched feed as RTSP (for example through MediaMTX) so NVR software can record it, and recording clips.

## Licences

The app uses [SkiaSharp](https://github.com/mono/SkiaSharp) (MIT) to encode JPEGs. ffmpeg is a separate program that you install yourself, and the app runs it as an external process.
