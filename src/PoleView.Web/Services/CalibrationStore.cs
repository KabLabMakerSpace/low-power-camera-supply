using System.Text.Json;
using System.Text.Json.Serialization;
using PoleView.Web.Models;

namespace PoleView.Web.Services;

/// <summary>
/// Thread-safe store for <see cref="BirdsEyeConfig"/> that loads defaults from appsettings.json,
/// overlays persisted calibration edits from App_Data/calibration.json, and notifies subscribers on changes.
/// </summary>
public sealed class CalibrationStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly object _sync = new();
    private readonly string _storagePath;
    private readonly BirdsEyeConfig _defaultConfig;
    private readonly ILogger<CalibrationStore> _logger;
    private BirdsEyeConfig _current;

    public event Action<BirdsEyeConfig>? ConfigurationChanged;

    public CalibrationStore(
        IConfiguration configuration,
        IWebHostEnvironment environment,
        ILogger<CalibrationStore> logger)
    {
        _logger = logger;
        _storagePath = Path.Combine(environment.ContentRootPath, "App_Data", "calibration.json");

        var configured = BirdsEyeConfig.CreateDefault();
        var section = configuration.GetSection(BirdsEyeConfig.SectionName);
        if (section.Exists())
        {
            var bound = new BirdsEyeConfig();
            section.Bind(bound);
            if (bound.Cameras.Count > 0)
            {
                configured = bound;
            }
            else
            {
                // Keep default 4 cameras if only top-level settings were overridden in appsettings.json.
                bound.Cameras = configured.Cameras;
                configured = bound;
            }
        }

        configured.Normalize();
        _defaultConfig = configured.Clone();
        _current = LoadPersistedOrDefault(_defaultConfig);
    }

    public BirdsEyeConfig GetCurrent()
    {
        lock (_sync)
        {
            return _current.Clone();
        }
    }

    public BirdsEyeConfig Update(BirdsEyeConfig updated)
    {
        var normalized = updated.Clone();
        normalized.Normalize();

        lock (_sync)
        {
            _current = normalized;
            SaveToDisk(normalized);
        }

        ConfigurationChanged?.Invoke(normalized.Clone());
        return normalized.Clone();
    }

    public BirdsEyeConfig ResetToDefaults()
    {
        BirdsEyeConfig reset;
        lock (_sync)
        {
            reset = _defaultConfig.Clone();
            _current = reset;
            try
            {
                if (File.Exists(_storagePath))
                {
                    File.Delete(_storagePath);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not delete persisted calibration file at {Path}", _storagePath);
            }
        }

        ConfigurationChanged?.Invoke(reset.Clone());
        return reset.Clone();
    }

    private BirdsEyeConfig LoadPersistedOrDefault(BirdsEyeConfig fallback)
    {
        try
        {
            if (File.Exists(_storagePath))
            {
                string json = File.ReadAllText(_storagePath);
                var loaded = JsonSerializer.Deserialize<BirdsEyeConfig>(json, JsonOptions);
                if (loaded is not null)
                {
                    loaded.Normalize();
                    _logger.LogInformation("Loaded persisted PoleView calibration from {Path}", _storagePath);
                    return loaded;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load persisted calibration from {Path}; using defaults", _storagePath);
        }

        return fallback.Clone();
    }

    private void SaveToDisk(BirdsEyeConfig config)
    {
        try
        {
            string? dir = Path.GetDirectoryName(_storagePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string json = JsonSerializer.Serialize(config, JsonOptions);
            File.WriteAllText(_storagePath, json);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to persist calibration to {Path}", _storagePath);
        }
    }
}
