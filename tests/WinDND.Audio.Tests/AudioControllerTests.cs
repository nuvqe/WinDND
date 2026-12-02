using WinDND.Audio;
using WinDND.Core.Models;

namespace WinDND.Audio.Tests;

[TestClass]
public sealed class AudioControllerTests
{
    [TestMethod]
    public void OutputIsSilentWhenEveryEndpointIsMutedOrAtZeroVolume()
    {
        Assert.IsFalse(AudioController.AreAllOutputsSilent([]));
        Assert.IsTrue(AudioController.AreAllOutputsSilent(
            [new("muted", true, 0.5f), new("zero", false, 0f)]));
        Assert.IsFalse(AudioController.AreAllOutputsSilent(
            [new("muted", true, 0.5f), new("audible", false, 0.5f)]));
    }

    [TestMethod]
    public void ToggleMicrophone_RestoresMuteStatesAndSetsUnmutedLevels()
    {
        FakeEndpointVolume active = new(muted: false, level: 0.2f);
        FakeEndpointVolume alreadyMuted = new(muted: true, level: 0.4f);
        Dictionary<string, FakeEndpointVolume> devices = new()
        {
            ["active"] = active,
            ["muted"] = alreadyMuted
        };
        AudioController controller = CreateController(devices);

        Assert.IsTrue(controller.ToggleManualMicrophoneMute(MicrophoneScope.AllActive));
        Assert.IsTrue(active.Muted);
        Assert.AreEqual(0.2f, active.Level);
        Assert.IsTrue(alreadyMuted.Muted);
        Assert.AreEqual(0.4f, alreadyMuted.Level);

        Assert.IsFalse(controller.ToggleManualMicrophoneMute(MicrophoneScope.AllActive));
        Assert.IsFalse(active.Muted);
        Assert.AreEqual(0.9f, active.Level);
        CollectionAssert.AreEqual(new[] { "level", "unmute" }, active.Changes.TakeLast(2).ToArray());
        Assert.IsTrue(alreadyMuted.Muted);
        Assert.AreEqual(0.4f, alreadyMuted.Level);
    }

    [TestMethod]
    public void ToggleMicrophone_WithoutSnapshotSetsLevelBeforeUnmuting()
    {
        FakeEndpointVolume device = new(muted: true, level: 0f);
        AudioController controller = CreateController(new() { ["device"] = device });

        Assert.IsFalse(controller.ToggleManualMicrophoneMute(MicrophoneScope.DefaultCommunications));

        Assert.IsFalse(device.Muted);
        Assert.AreEqual(0.9f, device.Level);
        CollectionAssert.AreEqual(new[] { "level", "unmute" }, device.Changes);
    }

    [TestMethod]
    public void ToggleMicrophone_NewDeviceIsUnmutedAtNinetyPercent()
    {
        FakeEndpointVolume original = new(muted: false, level: 0.3f);
        Dictionary<string, FakeEndpointVolume> devices = new() { ["original"] = original };
        AudioController controller = CreateController(devices);
        controller.ToggleManualMicrophoneMute(MicrophoneScope.AllActive);
        FakeEndpointVolume added = new(muted: true, level: 0.1f);
        devices.Add("added", added);

        Assert.IsFalse(controller.ToggleManualMicrophoneMute(MicrophoneScope.AllActive));

        Assert.IsFalse(added.Muted);
        Assert.AreEqual(0.9f, added.Level);
    }

    private static AudioController CreateController(Dictionary<string, FakeEndpointVolume> devices) =>
        new((_, action) =>
        {
            foreach ((string id, FakeEndpointVolume volume) in devices)
            {
                action(id, volume);
            }
        });

    private sealed class FakeEndpointVolume(bool muted, float level) : IAudioEndpointVolume
    {
        public bool Muted { get; private set; } = muted;
        public float Level { get; private set; } = level;
        public List<string> Changes { get; } = [];

        public void SetMasterVolumeLevelScalar(float value, ref Guid eventContext)
        {
            Level = value;
            Changes.Add("level");
        }

        public void SetMute(bool value, ref Guid eventContext)
        {
            Muted = value;
            Changes.Add(value ? "mute" : "unmute");
        }

        public void GetMasterVolumeLevelScalar(out float value) => value = Level;
        public void GetMute(out bool value) => value = Muted;
        public void RegisterControlChangeNotify(IntPtr notify) => throw new NotSupportedException();
        public void UnregisterControlChangeNotify(IntPtr notify) => throw new NotSupportedException();
        public void GetChannelCount(out uint channelCount) => throw new NotSupportedException();
        public void SetMasterVolumeLevel(float levelDb, ref Guid eventContext) => throw new NotSupportedException();
        public void GetMasterVolumeLevel(out float levelDb) => throw new NotSupportedException();
        public void SetChannelVolumeLevel(uint channel, float levelDb, ref Guid eventContext) => throw new NotSupportedException();
        public void SetChannelVolumeLevelScalar(uint channel, float value, ref Guid eventContext) => throw new NotSupportedException();
        public void GetChannelVolumeLevel(uint channel, out float levelDb) => throw new NotSupportedException();
        public void GetChannelVolumeLevelScalar(uint channel, out float value) => throw new NotSupportedException();
        public void GetVolumeStepInfo(out uint step, out uint stepCount) => throw new NotSupportedException();
        public void VolumeStepUp(ref Guid eventContext) => throw new NotSupportedException();
        public void VolumeStepDown(ref Guid eventContext) => throw new NotSupportedException();
        public void QueryHardwareSupport(out uint hardwareSupportMask) => throw new NotSupportedException();
        public void GetVolumeRange(out float minDb, out float maxDb, out float incrementDb) => throw new NotSupportedException();
    }
}
