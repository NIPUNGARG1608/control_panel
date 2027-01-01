ControlPad  /  Windows prototype

Run the standalone ControlPad.exe on your Windows laptop. The phone uses its browser. No account, internet service or installation on the phone is needed. This test build is unsigned.

PAIR
1. Connect both devices to the same trusted private Wi-Fi. For a phone hotspot, join it from Windows and select Wi-Fi. For a Windows hotspot, enable Mobile hotspot in Windows Settings, join from the phone and select the hotspot adapter after clicking Refresh.
2. Click Start pairing. If Windows asks, allow this app only on private networks you trust. The app does not change your firewall settings.
3. Scan the QR code with your phone camera. Compare the six digits and click Allow this phone on the laptop only if they match.
4. Leave the browser tab open. Use Stop or Disconnect on the laptop to end access. Stop before switching networks, then refresh and pair again.

ADAPTIVE CONTROLS  /  0.3 beta
- Position the laptop cursor over the active window. On the phone, tap or hold the scroll arrows, or swipe the Scroll strip. Holding repeats for up to ten seconds. Release modifier keys first. A wheel gesture can zoom in some apps.
- The Auto menu also offers Read, Edit, Present, Navigate and Media. Try a layout and use Customize to name it or change buttons. To restore app-specific shortcuts, choose Auto.
- New profiles include Figma, Notion, Spotify, GitHub repository pages, Photoshop, Acrobat, VS Code and VLC. Shortcuts rely on the current app, keyboard layout and selection. Test on a copy.
- Unrecognized apps and sites get separate layout IDs when detection is available. A random key in %LOCALAPPDATA%\ControlPad\layouts.key produces these IDs. Names you enter stay in the phone browser. With address detection off or unavailable, sites share browser controls. Some sensitive windows only get media controls.

WEB APPS
After updating, close the old Windows app and phone tab. Start the new executable and scan a fresh QR code. Keep Detect web apps from address bar switched on.
- Open a Canva design in Chrome or Edge, click an element in the editor and use the phone's arrows or swipe pad. Choose Large for Shift + arrow. Exit text editing before inserting shapes. The dashboard and view-only links keep browser controls.
- Edit a Google Slides presentation to move selected objects. Google Docs and Sheets editors have formatting and navigation buttons. On a YouTube watch page, click the player first and use the seek dial.
- The Windows app checks the active browser address locally through Windows accessibility while connected. It sends the profile name, controls and an opaque layout ID to the paired phone. It does not send or log the address, tab title, design text or browsing history. Use the checkbox to turn detection off for this session.
- Keep the address bar visible and click the page. If the profile stays on Browser, try a standard, non-full-screen Chrome or Edge window. Unknown sites get normal browser controls. If the site or browser does not expose enough information to identify focus, web shortcuts may be blocked. Keyboard shortcuts can vary by app, keyboard, language and current focus. Test on a copy first. This version cannot inspect selected Canva objects or verify that a website applied a shortcut.

PRACTICE
Choose Practice controls on the laptop. Keep the sample window in front. On your phone tap Top, then move the horizontal spacing slider. Tap Restore to reverse your most recent adjustment. In the laptop sample click Text. Try changing size, Bold and Italic on the phone. Reset starts over. Nothing is saved to disk by the practice canvas.

POWERPOINT  /  EXPERIMENTAL
Click New PowerPoint sample on the laptop to open an unsaved sample with three selected shapes in installed desktop PowerPoint. This button creates a new presentation only when you click it. Close it without saving when finished. If it fails, try opening a blank local slide manually. Avoid important files until you have tested the controls on a copy.
- Select 2 to 24 unrotated, on-slide objects. Start with simple rectangles. Set an equal horizontal or vertical edge gap in points. The leftmost or topmost object stays put. Alignment uses the selection's bounding box. Aligning across the wrong axis can overlap objects.
- Highlight uniformly styled text in one text box to adjust type size (6 to 144 points), bold and italic. Mixed styles, rotated shapes, unsupported views and protected files may show only shortcuts.
- Restore reverses the last verified adjustment for the current selection. A quick series of slider changes is grouped. After a selection change or another edit, use PowerPoint Undo if needed. If verification fails, inspect the slide. Some changes may have applied.
- The app reads selection properties through the Windows Office object model. It sends the phone control values and a temporary identifier, not document text or images.
- Outside practice, keep your target app in front. Shortcut behaviour depends on the app, keyboard layout and editing mode. The regular shortcut buttons send Windows input without confirming the result. Customize saves buttons locally in the phone browser for this laptop address and port.

PRIVACY AND LIMITS
Use only your own trusted network. Local HTTP and WebSocket traffic is unencrypted. Anyone able to intercept traffic may see or interfere with commands. Do not expose the port to the internet. The server listens on the selected private IPv4 address only after Start pairing. Pairing supports one controller. Invitations expire after three minutes. Confirm requests within one minute. A disconnected session can resume from the same address and browser tab for two minutes. Closing the window ends hosting.
If the phone cannot load the page, check the network and private firewall access. Some guest networks and hotspots isolate devices. Try the other hotspot direction. Scan a new code after a network change. Bluetooth is not included.

SOURCE
The executable embeds the entire mobile interface. The source folder is optional for regular use. Build on Windows with .NET Framework 4.x and Windows PowerShell or PowerShell 7. From source run .\build.ps1 with ControlPad closed. Run .\build.ps1 -Test for the loopback test with Node 24 and the npm-bundled undici and qrcode-terminal modules. The test uses a simulated DOM and foreground profiles with real socket traffic, selection logic and practice state. The optional -Test -Browser uses a dedicated headless browser. Neither test verifies live Office or a physical phone.
