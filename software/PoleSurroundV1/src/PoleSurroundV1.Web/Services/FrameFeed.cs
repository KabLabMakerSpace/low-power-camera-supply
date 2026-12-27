using PoleSurroundV1.Core.Imaging;

namespace PoleSurroundV1.Web.Services;

/// <summary>
/// The newest frame of one feed (a camera or a stitched view). Readers wait for newer frames;
/// the JPEG for each frame is encoded once, on first request.
/// </summary>
public sealed class FrameFeed
{
    private readonly object _gate = new();
    private RgbFrame? _frame;
    private long _version;
    private TaskCompletionSource _next = NewSignal();
    private byte[]? _jpeg;
    private long _jpegVersion = -1;
    private long _lastDemandTicks;

    public string Name { get; }

    public FrameFeed(string name) => Name = name;

    public RgbFrame? Latest
    {
        get { lock (_gate) return _frame; }
    }

    public long Version
    {
        get { lock (_gate) return _version; }
    }

    /// <summary>When a viewer last asked for this feed (stitched feeds are only rendered while watched).</summary>
    public DateTimeOffset LastDemand => new(Interlocked.Read(ref _lastDemandTicks), TimeSpan.Zero);

    public void Touch() => Interlocked.Exchange(ref _lastDemandTicks, DateTimeOffset.UtcNow.UtcTicks);

    public bool WantedWithin(TimeSpan window) => DateTimeOffset.UtcNow - LastDemand < window;

    public void Publish(RgbFrame frame)
    {
        TaskCompletionSource signal;
        lock (_gate)
        {
            _frame = frame;
            _version++;
            frame.Sequence = _version;
            signal = _next;
            _next = NewSignal();
        }
        signal.TrySetResult();
    }

    /// <summary>Waits until a frame newer than <paramref name="seenVersion"/> exists or the timeout passes. Returns the current version.</summary>
    public async Task<long> WaitForNewerAsync(long seenVersion, TimeSpan timeout, CancellationToken cancellationToken)
    {
        Task wait;
        lock (_gate)
        {
            if (_version > seenVersion)
                return _version;
            wait = _next.Task;
        }
        try
        {
            await wait.WaitAsync(timeout, cancellationToken);
        }
        catch (TimeoutException)
        {
        }
        return Version;
    }

    public (byte[]? Jpeg, long Version) GetJpeg(JpegEncoder encoder)
    {
        RgbFrame? frame;
        long version;
        lock (_gate)
        {
            if (_jpeg is not null && _jpegVersion == _version)
                return (_jpeg, _version);
            frame = _frame;
            version = _version;
        }
        if (frame is null)
            return (null, 0);

        var jpeg = encoder.Encode(frame);
        lock (_gate)
        {
            if (version >= _jpegVersion)
            {
                _jpeg = jpeg;
                _jpegVersion = version;
            }
        }
        return (jpeg, version);
    }

    private static TaskCompletionSource NewSignal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
}

/// <summary>All feeds: one per configured camera, plus the stitched views.</summary>
public sealed class FeedHub
{
    public const string Surround = "surround";
    public const string TopDown = "topdown";
    public static readonly IReadOnlyList<string> StitchedModes = [Surround, TopDown];

    private readonly Dictionary<string, FrameFeed> _cameras;
    private readonly Dictionary<string, FrameFeed> _stitched;

    public FeedHub(RigState rig)
    {
        _cameras = rig.ConfiguredCameras.ToDictionary(c => c.Id, c => new FrameFeed(c.Id), StringComparer.OrdinalIgnoreCase);
        _stitched = StitchedModes.ToDictionary(m => m, m => new FrameFeed(m), StringComparer.OrdinalIgnoreCase);
    }

    public FrameFeed? Camera(string id) => _cameras.GetValueOrDefault(id);

    public FrameFeed? Stitched(string mode) => _stitched.GetValueOrDefault(mode);

    public static bool IsStitchedMode(string mode) =>
        StitchedModes.Contains(mode, StringComparer.OrdinalIgnoreCase);
}
