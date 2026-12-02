using System.Drawing;
using System.Text.Json;
using System.Text.Json.Serialization;
using WinDND.Core.Models;
using WinDND.Hardware;
using WinDND.Infrastructure;

namespace WinDND.Audio.Tests;

[TestClass]
public sealed class HardwareIndicatorTests
{
    [TestMethod]
    [DataRow(true, true, "#FF0000", "#FF0000")]
    [DataRow(true, false, "#FF0000", "#00FF00")]
    [DataRow(false, true, "#0000FF", "#FF0000")]
    [DataRow(false, false, "#0000FF", "#00FF00")]
    public void IndicatorsFollowTheirOwnAudioStates(bool microphoneMuted, bool outputMuted, string microphone, string output)
    {
        HardwareControllerSettings settings = new();

        Assert.AreEqual(SayoO2Controller.ParseColor(microphone),
            SayoO2Controller.ResolveColor(settings.LeftIndicator, microphoneMuted, outputMuted, settings));
        Assert.AreEqual(SayoO2Controller.ParseColor(output),
            SayoO2Controller.ResolveColor(settings.RightIndicator, microphoneMuted, outputMuted, settings));
    }

    [TestMethod]
    public void IndicatorsUseConfiguredColors()
    {
        HardwareControllerSettings settings = new()
        {
            MutedColor = "#123456",
            UnmutedColor = "#234567",
            OutputMutedColor = "#345678",
            OutputUnmutedColor = "#456789"
        };

        Assert.AreEqual(SayoO2Controller.ParseColor("#123456"), SayoO2Controller.ResolveColor(HardwareIndicator.Microphone, true, false, settings));
        Assert.AreEqual(SayoO2Controller.ParseColor("#234567"), SayoO2Controller.ResolveColor(HardwareIndicator.Microphone, false, true, settings));
        Assert.AreEqual(SayoO2Controller.ParseColor("#345678"), SayoO2Controller.ResolveColor(HardwareIndicator.Output, false, true, settings));
        Assert.AreEqual(SayoO2Controller.ParseColor("#456789"), SayoO2Controller.ResolveColor(HardwareIndicator.Output, true, false, settings));
        Assert.AreEqual(Color.Black, SayoO2Controller.ResolveColor(HardwareIndicator.None, true, true, settings));
        Assert.AreEqual(settings.OutputUnmutedColor, settings.Clone().OutputUnmutedColor);
    }

    [TestMethod]
    public void LegacyDefaultIndicatorsAreMigratedAndMicrophoneColorsPreserved()
    {
        const string json = """
            { "Hardware": { "LeftButtonAction": "ToggleMicrophone", "RightButtonAction": "ToggleOutput",
                "LeftIndicator": "Microphone", "RightIndicator": "Microphone",
                "MutedColor": "#112233", "UnmutedColor": "#445566" } }
            """;

        HardwareControllerSettings settings = SettingsStore.DeserializeSettings(json).Hardware;

        Assert.AreEqual(HardwareIndicator.Microphone, settings.LeftIndicator);
        Assert.AreEqual(HardwareIndicator.Output, settings.RightIndicator);
        Assert.AreEqual("#112233", settings.MutedColor);
        Assert.AreEqual("#445566", settings.UnmutedColor);
        Assert.AreEqual("#FF0000", settings.OutputMutedColor);
        Assert.AreEqual("#00FF00", settings.OutputUnmutedColor);
    }

    [TestMethod]
    public void CustomizedAndNewIndicatorMappingsArePreserved()
    {
        const string customized = """
            { "hardware": { "leftButtonAction": "ToggleOutput", "rightButtonAction": "ToggleMicrophone",
                "leftIndicator": "Microphone", "rightIndicator": "Microphone" } }
            """;
        const string current = """
            { "hardware": { "leftIndicator": "Microphone", "rightIndicator": "Microphone",
                "outputUnmutedColor": "#ABCDEF" } }
            """;

        Assert.AreEqual(HardwareIndicator.Microphone, SettingsStore.DeserializeSettings(customized).Hardware.RightIndicator);
        HardwareControllerSettings settings = SettingsStore.DeserializeSettings(current).Hardware;
        Assert.AreEqual(HardwareIndicator.Microphone, settings.RightIndicator);
        Assert.AreEqual("#ABCDEF", settings.OutputUnmutedColor);
    }

    [TestMethod]
    public void ColorsAndIndicatorMappingsSurviveSerialization()
    {
        AppSettings original = new()
        {
            Hardware = new HardwareControllerSettings
            {
                RightIndicator = HardwareIndicator.Microphone,
                MutedColor = "#112233",
                UnmutedColor = "#445566",
                OutputMutedColor = "#778899",
                OutputUnmutedColor = "#AABBCC"
            }
        };
        JsonSerializerOptions options = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        HardwareControllerSettings settings = SettingsStore.DeserializeSettings(JsonSerializer.Serialize(original, options)).Hardware;

        Assert.AreEqual(original.Hardware.RightIndicator, settings.RightIndicator);
        Assert.AreEqual(original.Hardware.MutedColor, settings.MutedColor);
        Assert.AreEqual(original.Hardware.UnmutedColor, settings.UnmutedColor);
        Assert.AreEqual(original.Hardware.OutputMutedColor, settings.OutputMutedColor);
        Assert.AreEqual(original.Hardware.OutputUnmutedColor, settings.OutputUnmutedColor);
    }
}
