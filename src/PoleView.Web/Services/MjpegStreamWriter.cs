using System.Text;

namespace PoleView.Web.Services;

/// <summary>
/// Writes standard HTTP multipart/x-mixed-replace MJPEG frames to an ASP.NET Core HttpResponse.
/// </summary>
public static class MjpegStreamWriter
{
    private const string Boundary = "poleviewframe";
    private static readonly byte[] CrLf = "\r\n"u8.ToArray();

    public static void PrepareResponse(HttpResponse response)
    {
        response.StatusCode = StatusCodes.Status200OK;
        response.ContentType = $"multipart/x-mixed-replace; boundary={Boundary}";
        response.Headers.CacheControl = "no-store, no-cache, must-revalidate, pre-check=0, post-check=0, max-age=0";
        response.Headers.Pragma = "no-cache";
        response.Headers.Expires = "0";
    }

    public static async Task WriteFrameAsync(HttpResponse response, byte[] jpegBytes, CancellationToken ct)
    {
        string header = $"--{Boundary}\r\nContent-Type: image/jpeg\r\nContent-Length: {jpegBytes.Length}\r\n\r\n";
        byte[] headerBytes = Encoding.ASCII.GetBytes(header);

        await response.Body.WriteAsync(headerBytes, ct);
        await response.Body.WriteAsync(jpegBytes, ct);
        await response.Body.WriteAsync(CrLf, ct);
        await response.Body.FlushAsync(ct);
    }
}
