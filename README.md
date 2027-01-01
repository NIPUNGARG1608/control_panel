# ControlPad for Windows

Turn your phone into a control pad for the app or browser tab in front of you. In a Canva design, swipe to move a selected element. Switch to a YouTube video and the phone becomes a playback controller.

**Windows beta · 0.3**  
[Try the interactive preview](https://control-panel.gargnipun1606.workers.dev/) · [Download ControlPad.exe](https://github.com/NIPUNGARG1608/control_panel/raw/refs/heads/main/downloads/ControlPad.exe) · [Setup and troubleshooting](README.txt)

Upgrading from an earlier release? Close the previous app and phone tab, open the new executable, then scan a fresh QR code. No browser extension is required.

## First connection

1. Put the laptop and phone on the same trusted private Wi-Fi, or connect one to the other’s personal hotspot.
2. Run the standalone executable on Windows and choose the matching network adapter. Press **Start pairing**.
3. Scan the QR code with your phone. Match the six digits on both screens and choose **Allow this phone** on Windows.
4. Click **Practice controls** on the laptop. Keep that window in front. On the phone tap **Top** and drag the spacing slider. Switch to **Text** on the laptop and change the font size from the phone.

No phone app or cloud account is needed for pairing. Use **Disconnect** or close ControlPad when finished.

## What to try

| Mode | Controls |
| --- | --- |
| Canva design editor | Swipe or tap arrows to move a selected object. Use fine or large steps, duplicate, group, add text and insert shapes. |
| Google Slides, Docs and Sheets editors | Object nudging, text formatting or spreadsheet navigation, depending on the active tab |
| YouTube watch page | Seek in ten-second steps, play, pause and toggle captions |
| Practice | Sample shapes and text with live changes and restore |
| Desktop PowerPoint · experimental | Select 2–24 unrotated shapes on the slide for equal gaps and alignment. Highlight uniformly styled text for size, bold and italic. |
| Excel, Word, PowerPoint, Illustrator, Resolve, Notepad and browsers | Foreground app shortcuts, a dial and saved button layouts |
| Figma desktop and design pages | Nudge, group, duplicate, zoom to selection and auto layout |
| Notion desktop and supported notion.so pages | Format text, inline code and find |
| GitHub code pages | Repository search, file finder and permalink shortcut |
| Spotify desktop and web | Playback and library views |
| VS Code, Acrobat, Photoshop and VLC | Editor navigation, PDF pages, brush size or playback |
| Other apps and sites | Choose Read, Edit, Present, Navigate or Media and customize each layout |

## Scroll and customize

Keep the PC pointer over the foreground window you want to scroll. Tap an arrow, hold for repeated wheel steps (up to ten seconds), or swipe on the **Scroll** strip. Release modifier keys first. Some apps interpret wheel events as zoom or use their own scroll rules. For page-sized jumps choose **Read**.

Use the phone's **Auto · App controls** menu to change layouts. **Customize** lets you give the current app or site a label, rearrange buttons and combine two allowed actions. Return to Auto to restore the built-in tools. Layouts are kept by the phone browser for this laptop address and port. With address detection available, otherwise unrecognized sites get separate layouts per origin. Unknown desktop programs use their process name as a local grouping key. Some terminal and security windows are limited to media controls. Practice uses its own controls.

**New PowerPoint sample** opens an unsaved slide in desktop PowerPoint. Use that or a disposable copy for testing. Keep the intended app in front. Regular shortcut buttons send input to Windows and cannot verify the result. The selection controls read back the updated properties.

## Browser detection

Leave **Detect web apps from address bar** enabled. In a normal Chrome or Edge window, open a Canva design in edit mode and click the canvas. Select an element before using the move pad. Leave text editing before using shape commands. The dashboard and view-only links keep browser controls. For YouTube, click the video player before using its shortcuts.

ControlPad reads the active address locally through Windows accessibility while connected. It sends the profile name and allowed controls to the paired phone. For custom layouts it also sends an opaque identifier derived locally from the site origin or process name. The random key is stored in `%LOCALAPPDATA%\ControlPad\layouts.key`. If it cannot be saved, the identifier lasts for this app session. Addresses stay on the PC. You can turn off detection in the Windows window. If the browser hides the address bar or does not expose it to Windows, the app falls back to browser controls. Shortcuts depend on focus and the website. ControlPad cannot inspect the selected Canva object or verify the effect of web shortcuts.

## Limits and safety

This is an unsigned prototype. The host listens on one selected private IPv4 address after pairing starts. Only approve your own phone. Traffic uses unencrypted local HTTP and WebSockets. Avoid public and shared networks, never forward the port, and stop sharing before changing networks. Some hotspots block communication between devices.

Automated loopback tests use the embedded phone script, a simulated screen and the practice model. Web profile tests use simulated addresses and keyboard focus. Live Chrome editing, Office integration and device compatibility still need hands-on validation. Bluetooth is outside this build.

## Build and test

On Windows with the .NET Framework 4.x compiler, run the following from the repository root in PowerShell.

```powershell
.\source\build.ps1
.\source\build.ps1 -Test
```

The first command generates `ControlPad.exe` in the repository root. The test also needs Node 24 and the npm-bundled undici and qrcode-terminal modules. See [README.txt](README.txt) for browser testing and network troubleshooting.

## Download verification

SHA-256 of the standalone Windows beta in `downloads/`

`779961b400dfb1b4243f9d9e54634237f70f82f881044f2f45dead3e7a030571`

## Public website

Run `node build-site.cjs` from the repo root with Node 22 or newer. It checks the published executable against the checksum above and stages the public files in `dist/`. Cloudflare Workers runs this step through `npx wrangler deploy` using the root Wrangler configuration. Leave the dashboard build command empty. The browser demo runs entirely on the page. The phone controller is served only by the Windows application.
