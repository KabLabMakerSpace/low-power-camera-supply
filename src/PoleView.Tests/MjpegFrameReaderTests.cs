using System.Text;
using PoleView.Web.Models;
using PoleView.Web.Services;

namespace PoleView.Tests;

public sealed class MjpegFrameReaderTests
{
    [Fact]
    public async Task ReadFramesAsync_ExtractsMultipleJpegsFromMultipartStream()
    {
        byte[] frame1 = [0xFF, 0xD8, 0x01, 0x02, 0x03, 0xFF, 0xD9];
        byte[] frame2 = [0xFF, 0xD8, 0xAA, 0xBB, 0xCC, 0xDD, 0xFF, 0xD9];

        using var ms = new MemoryStream();
        ms.Write(Encoding.ASCII.GetBytes("--boundary\r\nContent-Type: image/jpeg\r\n\r\n"));
        ms.Write(frame1);
        ms.Write(Encoding.ASCII.GetBytes("\r\n--boundary\r\nContent-Type: image/jpeg\r\n\r\n"));
        ms.Write(frame2);
        ms.Write(Encoding.ASCII.GetBytes("\r\n--boundary--\r\n"));
        ms.Position = 0;

        var extracted = new List<byte[]>();
        await foreach (byte[] frame in MjpegFrameReader.ReadFramesAsync(ms))
        {
            extracted.Add(frame);
        }

        Assert.Equal(2, extracted.Count);
        Assert.Equal(frame1, extracted[0]);
        Assert.Equal(frame2, extracted[1]);
    }

    [Theory]
    [InlineData("sim://north", CameraSourceType.Auto, CameraSourceType.Simulated)]
    [InlineData("rtsp://192.168.1.50/live", CameraSourceType.Auto, CameraSourceType.Ffmpeg)]
    [InlineData("https://cam.local/stream.m3u8", CameraSourceType.Auto, CameraSourceType.Ffmpeg)]
    [InlineData("http://cam.local/video.mjpg", CameraSourceType.Auto, CameraSourceType.Mjpeg)]
    [InlineData("http://cam.local/snapshot.jpg", CameraSourceType.Auto, CameraSourceType.Snapshot)]
    [InlineData("http://cam.local/feed", CameraSourceType.Ffmpeg, CameraSourceType.Ffmpeg)]
    public void ResolveSourceType_SelectsExpectedReader(string url, CameraSourceType configured, CameraSourceType expected)
    {
        var cam = new CameraConfig { StreamUrl = url, SourceType = configured };
        Assert.Equal(expected, CameraStreamWorker.ResolveSourceType(cam));
    }
}
