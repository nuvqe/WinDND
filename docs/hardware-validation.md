# Hardware validation checklist

SayoDevice O2/O2C-compatible controller support uses the vendor's published HID protocol. WinDND supports both legacy lighting and Lighting v2; O2L RGB V2 firmware 1.2.38 has been physically verified with working keys and RGB state indicators. Validate your complete audio setup before relying on its LED state during a call.

## Expected defaults

| Item | Default |
| --- | --- |
| USB vendor ID | `8089` |
| USB product IDs | `0002`, `0003`, `000C` |
| F13/F14 key routing | WinDND only |
| Left key | `F13`, toggle all active microphones |
| Right key | `F14`, toggle output sound |
| Left indicator | Microphone state, red (`#FF0000`) when muted and blue (`#0000FF`) when unmuted |
| Right indicator | Output state, red (`#FF0000`) when every output is muted or at zero volume and green (`#00FF00`) otherwise |

## First connection

1. If the vendor provides a configuration tool, save or photograph the keypad's original configuration first.
2. Connect the keypad directly to the PC for initial testing rather than through a dock or KVM.
3. Open **WinDND → Settings → Hardware controller**.
4. Confirm the displayed vendor and product IDs. Change the configured IDs only if Windows reports different values for the intended device.
5. Enable the controller and automatic key programming, then save.
6. Confirm that WinDND reports a connected compatible device.

This PowerShell command can help identify likely devices without changing them:

```powershell
Get-CimInstance Win32_PnPEntity |
    Where-Object PNPDeviceID -Match 'VID_8089' |
    Select-Object Name, PNPDeviceID, Status
```

## Functional tests

- Press the left button repeatedly and confirm every active input changes state exactly once per press.
- Confirm red means every selected microphone is muted.
- Unmute any selected microphone outside WinDND and confirm the left indicator changes to blue within a few seconds.
- Press the right button and confirm all active outputs mute and restore their previous levels, with the right indicator changing between red and green.
- Test built-in, USB, Bluetooth, dock, webcam, and virtual audio devices that you actually use.
- Test while Teams, Zoom, a browser call, or another conferencing application is running.
- With an RDP window focused, confirm the local action still runs in **WinDND only** and **WinDND and foreground application** modes, and does not run in **Foreground application only** mode.
- Test after sleep/resume, sign-out/sign-in, reboot, USB disconnect/reconnect, and audio-device hot-plug.
- Test through the USB hub, dock, or KVM used in normal operation.
- Confirm **Exit** stops button handling and turns off both RGB indicators.
- Start WinDND again and confirm both indicators immediately show the current configured audio state.

Do not treat the LED as a safety indicator until all relevant microphones have passed these tests. Conferencing applications can have their own software mute state; WinDND represents the Windows input endpoint state.

## What to collect when something fails

- Keypad make/model and a link to its product page.
- Hardware revision, if printed on the device.
- The full `VID_xxxx&PID_xxxx` identifier from Windows.
- WinDND and Windows versions.
- Whether automatic programming, key presses, left RGB, and right RGB work independently.
- Sanitized WinDND entries from Event Viewer.
- Results from `WinDND.exe --check-microphone`.

Open a [hardware compatibility report](https://github.com/nuvqe/WinDND/issues/new?template=hardware_compatibility.yml) with those results.

## Demonstration media

- [Animated hardware demonstration](assets/windnd-demo.gif)
- [Original MP4 demonstration](assets/windnd-demo.mp4)
- [O2L RGB V2 hardware photo](assets/windnd-hardware.png)
