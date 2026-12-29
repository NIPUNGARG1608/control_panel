# ControlPad for Windows

Use your phone as a control surface for the app in front of you. Select multiple shapes in PowerPoint to adjust their spacing, then highlight text to switch to font controls. Try the same gestures on the built-in practice canvas first.

**Windows beta · v0.1.0-beta.1**  
[Download ControlPad.exe](https://github.com/NIPUNGARG1608/control_panel/releases/download/v0.1.0-beta.1/ControlPad.exe) · [All releases](https://github.com/NIPUNGARG1608/control_panel/releases) · [Setup and troubleshooting](README.txt)

## First connection

1. Put the laptop and phone on the same trusted private Wi-Fi, or connect one to the other’s personal hotspot.
2. Run the standalone executable on Windows and choose the matching network adapter. Press **Start pairing**.
3. Scan the QR code with your phone. Match the six digits on both screens and choose **Allow this phone** on Windows.
4. Click **Practice controls** on the laptop. Keep that window in front. On the phone tap **Top** and drag the spacing slider. Switch to **Text** on the laptop and change the font size from the phone.

No phone app or cloud account is needed for pairing. Use **Disconnect** or close ControlPad when finished.

## What to try

| Mode | Controls |
| --- | --- |
| Practice | Sample shapes and text with live changes and restore |
| Desktop PowerPoint · experimental | Select 2–24 unrotated shapes on the slide for equal gaps and alignment. Highlight uniformly styled text for size, bold and italic. |
| Excel, Word, PowerPoint, Illustrator, Resolve, Notepad and browsers | Foreground app shortcuts, a dial and saved button layouts |
| Other windows | Media controls |

**New PowerPoint sample** opens an unsaved slide in desktop PowerPoint. Use that or a disposable copy for testing. Keep the intended app in front. Regular shortcut buttons send input to Windows and cannot verify the result. The selection controls read back the updated properties.

## Limits and safety

This is an unsigned prototype. The host listens on one selected private IPv4 address after pairing starts. Only approve your own phone. Traffic uses unencrypted local HTTP and WebSockets. Avoid public and shared networks, never forward the port, and stop sharing before changing networks. Some hotspots block communication between devices.

Automated loopback tests use the embedded phone script, a simulated screen and the practice model. Real phone connectivity, live Office integration and individual app shortcuts still need hands-on validation. Bluetooth is outside this build.

## Build and test

On Windows with the .NET Framework 4.x compiler, run the following from the repository root in PowerShell.

```powershell
.\source\build.ps1
.\source\build.ps1 -Test
```

The first command generates `ControlPad.exe` in the repository root. The test also needs Node 24 and the npm-bundled undici and qrcode-terminal modules. See [README.txt](README.txt) for browser testing and network troubleshooting.
