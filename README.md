# tUtils

**tUtils** is a cross-platform toolkit that puts a set of practical everyday utilities in your pocket. It is built as a single, lightweight app for Android, Windows, iOS, and MacCatalyst, with an interface available in Spanish and English and a fully local, offline-first data model.

## Preview

<p align="center">
  <img src="media/img_01.jpg" alt="tUtils tools screen" width="220" />
  <img src="media/img_02.jpg" alt="Random numbers tool" width="220" />
  <img src="media/img_03.jpg" alt="QR code generator tool" width="220" />
</p>

<p align="center">
  <a href="media/video_01.mp4">Watch the tUtils demo video (MP4)</a>
</p>

## Tech stack

- **Framework:** .NET 10 and .NET MAUI (C# and XAML)
- **UI:** XAML with `DynamicResource`-based Day, Night, and OLED themes, localized with `.resx` resources
- **Libraries:**
  - `CommunityToolkit.Maui` 13.0.0
  - `QRCoder` 1.10.0 for offline QR code generation
  - `sqlite-net-pcl` 1.11.285 for local persistence
  - `Microsoft.Extensions.Logging.Debug` 10.0.0
- **Platforms:** Android (package `com.ovatlh.tutils`), Windows, iOS, and MacCatalyst
- **Device features:** accelerometer, magnetometer, flashlight, screen orientation, file picker, and launcher integrations through MAUI

## Tools

- **Scrolling message:** Shows a full-screen message that scrolls across the screen so it can be read from a distance. Choose the font, colors, speed, and scroll direction.
- **Ruler:** Turns the screen into a ruler with on-screen guides and numeric input. Supports horizontal and vertical modes, guide locking, and calibration against a physical ruler.
- **Compass:** Displays a compass with a red arrow that points to magnetic north and shows the current heading.
- **Level:** Uses the device accelerometer as a bubble level. Choose between resting the back of the phone on a surface (with X and Y axis readings and total tilt) or resting the left side on a surface (rotated side view). Includes a target angle, per-mode calibration, and reset controls.
- **Unit converter:** Converts values across length, time, mass, electric current, temperature, amount of substance, intensity, and volume. Enter a value, choose the quantity and source unit, and add as many target conversions as you need.
- **Age calculator:** Calculates the age between two dates in years, months, days, and seconds. Save favorite dates to keep their age updated in real time, and edit or delete them later.
- **Area calculator:** Calculates the area of a catalog of flat and 3D figures (rectangle, triangle, trapezoid, circle, sector, ellipse, parallelogram, cube, cone, and sphere) with diagrams, matching parameter labels, and volume for supported 3D shapes.
- **Aspect ratio calculator:** Simplifies a width and height into an aspect ratio, or resizes a resolution while preserving a chosen aspect ratio.
- **Simple rule of three calculator:** Solves proportions live using `X = (B × C) ÷ A` with crosshair numeric inputs and a lock button.
- **Morse:** Converts text to Morse code and transmits it using the screen or the device flash, with adjustable speed and screen color.
- **Morse to text:** Decodes Morse code into text as you type. Includes quick insert buttons for dots, dashes, spaces, and deletion, plus a clear button with confirmation.
- **Emergency lights:** Full-screen emergency light patterns including police, ambulance, fire truck, and warning lights, with adjustable speed and support for custom lights.
- **Strobe:** Full-screen strobe patterns with adjustable speed, using the screen or the device flash, with built-in presets and custom strobes.
- **Custom lights:** Create and edit grid-based lights with multiple color steps, adjustable timing, and full-screen playback. Includes presets such as a traffic light, plus custom light management.
- **Random numbers:** Generates random numbers within an inclusive range, with a configurable count and optional repeated numbers. Keeps a memory-only generation history that can be cleared.
- **Team picker:** Shuffles a list of names and splits them into teams of a chosen size, with the last team possibly having fewer members.
- **QR code generator:** Generates static, offline QR codes from any text using UTF-8 encoding (with an ECC fallback for large payloads). Save the result as an image and see a localized error if the content exceeds QR capacity.

### Settings

- **Appearance:** Day, Night, and OLED themes.
- **Language:** Spanish and English.
- **Data and backup:** Export and import the local SQLite database, with warnings before overwriting data.
- **About:** App description, creator links, and an AI-use disclaimer.

## Scripts

The repository includes a script for generating an installable Android APK on your own computer:

- [`scripts/publish-android-apk.ps1`](scripts/publish-android-apk.ps1)

### Generate an Android APK

Requirements: PowerShell, the .NET 10 SDK, and the .NET MAUI Android workload.

From the repository root:

```powershell
./scripts/publish-android-apk.ps1
```

By default, the APK is copied to `artifacts/android` with a timestamped name:

```text
artifacts/android/tUtils-yyyyMMdd-HHmmss.apk
```

You can choose another output directory:

```powershell
./scripts/publish-android-apk.ps1 -OutputDirectory "C:\Users\me\Downloads"
```

Install it on a connected Android device with:

```powershell
adb install -r "artifacts/android/tUtils-yyyyMMdd-HHmmss.apk"
```

> **Signing note:** The script builds in **Release** configuration with `AndroidPackageFormat=apk` and `AndroidKeyStore=false`. The APK is therefore signed with the local debug keystore — a quick release-mode build suitable for local testing and sharing on your own device, not for publishing to Google Play. The script is provided so anyone can generate their own APK on their personal computer.

## Build from source

Restore and build for a target platform, for example Android or Windows:

```powershell
dotnet build app/app.csproj -f net10.0-android
dotnet build app/app.csproj -f net10.0-windows10.0.19041.0
```

## Contributing

Contributions are welcome — bug reports, fixes, new tools, documentation, translations, and other improvements. You are free to use AI as a helper, no problem at all. Just be respectful and keep changes clear.

When you open a pull request (or propose a change), please include a short description with this basic format:

```text
Summary: What does this change do?

Why: What problem or need does it solve?

Changes:
- ...
- ...

Testing: How did you test it? (platform, steps, screenshots if useful)

Notes: Anything reviewers should know.
```

Please keep contributions focused, follow the existing code style, and update both `app/Resources/Strings/Strings.resx` (Spanish) and `app/Resources/Strings/Strings.en-US.resx` (English) when adding strings. Be kind and constructive in issues and reviews.

## License

This project is licensed under the [MIT License](LICENSE). You are free to download the app, add new features, modify it, and use it as a base for other projects. The software is provided **"as is"**, without warranty of any kind; the developer/owner is not responsible for any problems or damages that may arise from its use.

---

Created by [@ovatlh](https://github.com/ovatlh) · [Website](https://ovatlh.github.io/) · [Repository](https://github.com/ovatlh/tUtils)
