using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using PoleSurroundV1.Core.Configuration;
using PoleSurroundV1.Web.Services;

namespace PoleSurroundV1.Tests;

/// <summary>Runs the real app in Simulated mode and checks the pages and feeds.</summary>
public class WebAppTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public WebAppTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Theory]
    [InlineData("/")]
    [InlineData("/?mode=topdown")]
    [InlineData("/Cameras")]
    [InlineData("/Calibrate")]
    public async Task Pages_load(string url)
    {
        var client = _factory.CreateClient();
        var html = await client.GetStringAsync(url);
        Assert.Contains("Pole Surround", html);
    }

    [Fact]
    public async Task Home_page_opens_on_the_birds_eye_view()
    {
        var html = await _factory.CreateClient().GetStringAsync("/");
        Assert.Contains("/stream/stitched/topdown", html);
        Assert.DoesNotContain("/stream/stitched/surround", html);
    }

    [Fact]
    public void Shipped_tilt_sees_the_ground_a_metre_from_the_pole_on_every_side()
    {
        var rig = _factory.Services.GetRequiredService<RigState>();
        var o = rig.Options;
        var lut = PoleSurroundV1.Core.Stitching.StitchLutBuilder.BuildTopDown(rig.Current.Models, o.TopDown, 0, o.FeatherFraction);
        double pxPerM = o.TopDown.SizePx / (2 * o.TopDown.RangeM);
        int c = o.TopDown.SizePx / 2, d = (int)(1.0 * pxPerM);
        foreach (var (x, y) in new[] { (c, c - d), (c + d, c), (c, c + d), (c - d, c) })
            Assert.True(lut.Cam0[y * lut.Width + x] >= 0, $"ground at ({x},{y}) not seen");
    }

    [Theory]
    [InlineData("/snapshot/stitched/surround.jpg")]
    [InlineData("/snapshot/stitched/topdown.jpg")]
    [InlineData("/snapshot/camera/front.jpg")]
    public async Task Snapshots_are_jpegs(string url)
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("image/jpeg", response.Content.Headers.ContentType?.MediaType);
        var bytes = await response.Content.ReadAsByteArrayAsync();
        Assert.True(bytes.Length > 1000);
        Assert.Equal(0xFF, bytes[0]);
        Assert.Equal(0xD8, bytes[1]);
    }

    [Fact]
    public async Task Unknown_feeds_are_not_found()
    {
        var client = _factory.CreateClient();
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/snapshot/camera/nope.jpg")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/snapshot/stitched/sideways.jpg")).StatusCode);
    }

    [Fact]
    public async Task Mjpeg_stream_sends_multipart_jpeg_frames()
    {
        var client = _factory.CreateClient();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        using var response = await client.GetAsync("/stream/stitched/surround", HttpCompletionOption.ResponseHeadersRead, cts.Token);
        Assert.Equal("multipart/x-mixed-replace", response.Content.Headers.ContentType?.MediaType);

        await using var body = await response.Content.ReadAsStreamAsync(cts.Token);
        var buffer = new byte[4096];
        int read = await body.ReadAtLeastAsync(buffer, 200, throwOnEndOfStream: false, cts.Token);
        var head = System.Text.Encoding.ASCII.GetString(buffer, 0, read);
        Assert.StartsWith("--frame", head);
        Assert.Contains("Content-Type: image/jpeg", head);
    }

    [Fact]
    public async Task Status_reports_all_four_cameras()
    {
        var client = _factory.CreateClient();
        await client.GetAsync("/snapshot/camera/front.jpg");
        var json = await client.GetStringAsync("/api/status");
        foreach (var id in new[] { "front", "right", "back", "left" })
            Assert.Contains($"\"id\":\"{id}\"", json);
        Assert.Contains("\"mode\":\"Simulated\"", json);
    }

    [Fact]
    public void Calibration_changes_bump_the_rig_version_and_bad_values_are_refused()
    {
        var rig = _factory.Services.GetRequiredService<RigState>();
        int before = rig.Current.Version;

        rig.Apply("right", new CameraCalibration { YawDeg = 91 });
        Assert.True(rig.Current.Version > before);
        Assert.Equal(91, rig.Effective("right")!.YawDeg);

        Assert.Throws<ArgumentException>(() => rig.Apply("right", new CameraCalibration { HfovDeg = 400 }));
        rig.ResetToConfigured();
        Assert.Equal(90, rig.Effective("right")!.YawDeg);
    }
}
