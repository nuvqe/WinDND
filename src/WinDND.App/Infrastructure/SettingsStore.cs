using System.Text.Json;
using System.Text.Json.Serialization;
using WinDND.Core.Models;

namespace WinDND.Infrastructure;

internal sealed class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly IAppLogger _logger;
    private readonly string _directory;
    private readonly string _path;

    public SettingsStore(IAppLogger logger)
    {
        _logger = logger;
        _directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WinDND");
        _path = Path.Combine(_directory, "settings.json");
    }

    public AppSettings Load()
    {
        if (!File.Exists(_path))
        {
            return new AppSettings();
        }

        try
        {
            string json = File.ReadAllText(_path);
            AppSettings settings = DeserializeSettings(json);
            settings.Rules ??= [];
            settings.Hardware ??= new HardwareControllerSettings();
            settings.Hardware.ProductIds ??= [0x0002, 0x0003, 0x000C];
            if (settings.Hardware.VendorId == 0x8089 &&
                settings.Hardware.ProductIds.SequenceEqual([0x0002, 0x0003]))
            {
                // Add the O2L RGB V2 PID only when the user still has the old defaults.
                // Custom allowlists remain untouched.
                settings.Hardware.ProductIds.Add(0x000C);
            }
            return settings;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _logger.Error($"Could not load settings from '{_path}'. Defaults will be used.", ex, 2100);
            return new AppSettings();
        }
    }

    internal static AppSettings DeserializeSettings(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;
        AppSettings settings = root.Deserialize<AppSettings>(JsonOptions) ?? new AppSettings();

        if (root.ValueKind == JsonValueKind.Object &&
            TryGetProperty(root, "hardware", out JsonElement hardware) &&
            hardware.ValueKind == JsonValueKind.Object &&
            !TryGetProperty(hardware, "outputUnmutedColor", out _) &&
            settings.Hardware is not null &&
            settings.Hardware.LeftButtonAction == HardwareButtonAction.ToggleMicrophone &&
            settings.Hardware.RightButtonAction == HardwareButtonAction.ToggleOutput &&
            settings.Hardware.LeftIndicator == HardwareIndicator.Microphone &&
            settings.Hardware.RightIndicator == HardwareIndicator.Microphone)
        {
            settings.Hardware.RightIndicator = HardwareIndicator.Output;
        }

        return settings;
    }

    private static bool TryGetProperty(JsonElement element, string name, out JsonElement value)
    {
        foreach (JsonProperty property in element.EnumerateObject())
        {
            if (property.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(_directory);
        string temporaryPath = _path + ".tmp";

        try
        {
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(settings, JsonOptions));
            File.Move(temporaryPath, _path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }
}
