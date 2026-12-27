using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using PoleView.Web.Models;
using PoleView.Web.Services;

namespace PoleView.Tests;

public sealed class WebApplicationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public WebApplicationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task DashboardAndCalibrationPages_ReturnSuccessHtml()
    {
        using var client = _factory.CreateClient();

        var homeResp = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, homeResp.StatusCode);
        string homeHtml = await homeResp.Content.ReadAsStringAsync();
        Assert.Contains("/stream/birdseye.mjpg", homeHtml);
        Assert.Contains("/stream/camera/north.mjpg", homeHtml);

        var calResp = await client.GetAsync("/Calibration");
        Assert.Equal(HttpStatusCode.OK, calResp.StatusCode);
        string calHtml = await calResp.Content.ReadAsStringAsync();
        Assert.Contains("Bird's-Eye Calibration", calHtml);

        var healthResp = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, healthResp.StatusCode);
    }

    [Fact]
    public async Task StreamEndpoints_ProduceValidBirdsEyeAndCameraJpegs()
    {
        using var client = _factory.CreateClient();

        var birdsEyeResp = await client.GetAsync("/stream/birdseye.jpg");
        Assert.Equal(HttpStatusCode.OK, birdsEyeResp.StatusCode);
        Assert.Equal("image/jpeg", birdsEyeResp.Content.Headers.ContentType?.MediaType);

        byte[] jpegBytes = await birdsEyeResp.Content.ReadAsByteArrayAsync();
        var decoded = CameraFrame.FromJpegBytes(jpegBytes);
        Assert.True(decoded.Width >= 240);
        Assert.True(decoded.Height >= 240);

        var camResp = await client.GetAsync("/stream/camera/north.jpg");
        Assert.Equal(HttpStatusCode.OK, camResp.StatusCode);
        Assert.Equal("image/jpeg", camResp.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task MjpegEndpoint_StreamsMultipartJpegFrames()
    {
        using var client = _factory.CreateClient();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using var req = new HttpRequestMessage(HttpMethod.Get, "/stream/birdseye.mjpg");
        using var resp = await client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, cts.Token);

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.Equal("multipart/x-mixed-replace", resp.Content.Headers.ContentType?.MediaType);

        await using var stream = await resp.Content.ReadAsStreamAsync(cts.Token);
        await using var enumerator = PoleView.Web.Services.MjpegFrameReader.ReadFramesAsync(stream, cancellationToken: cts.Token)
            .GetAsyncEnumerator(cts.Token);

        Assert.True(await enumerator.MoveNextAsync());
        byte[] firstFrame = enumerator.Current;
        Assert.True(firstFrame.Length > 1000);
        Assert.Equal(0xFF, firstFrame[0]);
        Assert.Equal(0xD8, firstFrame[1]);
    }

    [Fact]
    public async Task StatusAndConfigApi_ReturnsTelemetryAndUpdatesOverlays()
    {
        using var client = _factory.CreateClient();

        // Ensure pipeline has stitched at least one frame.
        _ = await client.GetAsync("/stream/birdseye.jpg");

        var status = await client.GetFromJsonAsync<StitcherStatus>("/api/status");
        Assert.NotNull(status);
        Assert.Equal(4, status!.Cameras.Count);
        Assert.True(status.FrameCount >= 1);

        var config = await client.GetFromJsonAsync<BirdsEyeConfig>("/api/config");
        Assert.NotNull(config);
        Assert.Equal(4, config!.Cameras.Count);

        var toggleResp = await client.PostAsJsonAsync("/api/config/overlays", new { showSeamGuides = true });
        Assert.Equal(HttpStatusCode.OK, toggleResp.StatusCode);
        var updated = await toggleResp.Content.ReadFromJsonAsync<BirdsEyeConfig>();
        Assert.True(updated!.ShowSeamGuides);

        // Reset back to defaults so test does not leave modified calibration on disk.
        var resetResp = await client.PostAsync("/api/config/reset", content: null);
        Assert.Equal(HttpStatusCode.OK, resetResp.StatusCode);
    }
}
