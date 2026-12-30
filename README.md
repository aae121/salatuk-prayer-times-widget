<div align="center">

<img src="src/PrayerWidget/Assets/Icon.png" width="72" alt="">

# Salatuk · صلاتك

**Prayer times for the Windows 11 Widgets board (Win + W): the five daily prayers for wherever your PC is.**

It works offline, matches your Windows theme and accent colour, and speaks English and Arabic.

![Windows 11](https://img.shields.io/badge/Windows%2011-22H2%2B-0078D4?logo=windows11&logoColor=white)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![Windows App SDK](https://img.shields.io/badge/Windows%20App%20SDK-2.7-0067C0)
![Adaptive Cards](https://img.shields.io/badge/Adaptive%20Cards-1.6-5C2D91)
![License: MIT](https://img.shields.io/badge/License-MIT-green)

<br>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/aae121/prayer-times-widget/main/docs/images/sizes-dark.png">
  <img src="https://raw.githubusercontent.com/aae121/prayer-times-widget/main/docs/images/sizes-light.png" alt="The widget in small, medium and large sizes" width="900">
</picture>

<sub>The screenshots follow your GitHub theme. Switch between light and dark to see both.</sub>

</div>

---

<table>
<tr>
<td width="33%" valign="top">

### 🕌 Every prayer, anywhere
Fajr, Sunrise, Dhuhr, Asr, Maghrib and Isha for your current location, plus **Midnight** and **the last third of the night**.

</td>
<td width="33%" valign="top">

### 🎨 Fits your Windows
Follows light or dark mode and **your accent colour**. Change the accent in Settings and the widget updates on its own.

</td>
<td width="33%" valign="top">

### 📴 Fully offline
Prayer times are calculated on your PC. City names come from a built-in list, so no account and no internet connection are needed.

</td>
</tr>
</table>

## Contents

- [See it](#see-it)
- [Features](#features)
- [Install](#install)
- [How the times are calculated](#how-the-times-are-calculated)
- [How it works](#how-it-works)
- [Develop](#develop)
- [FAQ](#faq)
- [Credits](#credits)
- [License](#license)

## See it

<details open>
<summary><b>Your accent colour, or none</b></summary>
<br>

The bar, the marker beside the next prayer and its icon take your Windows accent colour. Pick **Neutral** in the settings for no colour at all (last card).

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/aae121/prayer-times-widget/main/docs/images/colours-dark.png">
  <img src="https://raw.githubusercontent.com/aae121/prayer-times-widget/main/docs/images/colours-light.png" alt="The medium widget in blue, green, orange and purple accents, and in Neutral">
</picture>

</details>

<details>
<summary><b>العربية: full Arabic, right to left</b></summary>
<br>

Arabic prayer names, Arabic-Indic digits, Arabic city and country names, and a right-to-left layout. By default the widget uses your Windows display language.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/aae121/prayer-times-widget/main/docs/images/arabic-dark.png">
  <img src="https://raw.githubusercontent.com/aae121/prayer-times-widget/main/docs/images/arabic-light.png" alt="The widget in Arabic, in small, medium and large sizes">
</picture>

</details>

<details>
<summary><b>Settings inside the widget</b></summary>
<br>

Open them from the widget's **⋯ → Customize** menu, or by tapping the method line at the bottom of the large widget. Search for a city by name and pick it from the list.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/aae121/prayer-times-widget/main/docs/images/settings-dark.png">
  <img src="https://raw.githubusercontent.com/aae121/prayer-times-widget/main/docs/images/settings-light.png" alt="The settings page, the location page and city search results">
</picture>

</details>

## Features

<details>
<summary><b>Three sizes, each designed on its own</b></summary>

| Size | What it shows |
| --- | --- |
| **Small** | The next prayer, its time, a countdown, a bar for the time since the last prayer, and the prayer after it |
| **Medium** | The next prayer large, the bar, all six times in two columns, Midnight and the last third |
| **Large** | All of the above, the full date, Tomorrow's Fajr, and the calculation method |

</details>

<details>
<summary><b>Location</b></summary>

- **Automatic** uses Windows location services and checks again every 30 minutes while the widget is on screen, so it follows you when you travel.
- **A fixed city** is any of about 32,000 cities, searchable in English or Arabic (for example *Makkah*, *مكة*, *Dubai*).
- The refresh button (↻) looks up your location again right away.
- If location is off, the widget says so and offers to open Windows location settings or to set a city instead.

### Notifications

A Windows notification 20 minutes before each prayer ("Asr in 20 minutes"), and another when the time begins ("It's time for Asr"). The lead time (5 to 30 minutes, or off) is in Customize, and the **Notifications** page there sets each prayer separately: the reminder and the at-time alert can each be **On**, **Silent** (shown without a sound) or **Off**. The last third of the night can be notified too; it is off by default because it falls in the middle of the night. Notifications are scheduled with Windows a few days ahead, so they arrive even when the Widgets board is closed, follow Do Not Disturb, and open the board when selected. Sunrise has none, as it is not a prayer. If Windows has notifications turned off, the Notifications page says so and links to the setting.

</details>

<details>
<summary><b>Settings</b></summary>

| Setting | Choices |
| --- | --- |
| Location | Automatic (this device), or a city you searched for |
| Calculation method | Automatic (the official method for the area), or any method listed [below](#how-the-times-are-calculated) |
| Asr time | Standard (Shafi'i, Maliki, Hanbali) or Hanafi |
| Clock | 12-hour or 24-hour |
| Language | Automatic (Windows language), English or العربية |
| Colour | Windows accent, Neutral, Green, Amber or Red. Text, the progress bar, the marker and the next prayer's icon all take the same colour |
| Notify before prayer | Off, 5, 10, 15, 20 (default) or 30 minutes |
| Notifications | For each of Fajr, Dhuhr, Asr, Maghrib, Isha and the last third: the reminder before it and the alert at its time, each On, Silent or Off |

</details>

<details>
<summary><b>Dates</b></summary>

Both the Gregorian and the Hijri (Umm al-Qura) date, for example *Friday, 15 January 2027 · 7 Shaban 1448*.

</details>

## Install

> [!NOTE]
> The widget isn't in the Microsoft Store yet, so you build and install it from source. It takes about two minutes.

**You need:** Windows 11 22H2 or later, and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

<details open>
<summary><b>Steps</b></summary>
<br>

1. **Create a signing certificate.** You only do this once per PC.

   ```powershell
   powershell -File scripts\new-cert.ps1
   ```

2. **Build the package.**

   ```powershell
   .\scripts\build-package.ps1
   ```

   If `dotnet` isn't in `%USERPROFILE%\.dotnet`, pass its path with `-Dotnet "C:\Program Files\dotnet\dotnet.exe"`.

3. **Install it.** Windows asks for administrator permission once, to trust the certificate.

   ```powershell
   .\scripts\install.ps1
   ```

4. **Add the widget.** Press **Win + W**, choose **+ (Add widgets)**, and pick **Salatuk**.

</details>

<details>
<summary><b>Uninstall</b></summary>

```powershell
.\scripts\uninstall.ps1
```

To remove the certificate as well, open `certlm.msc` and delete it from **Trusted People**.

</details>

## How the times are calculated

The sun's position is computed for your coordinates and date. Each prayer is the moment the sun reaches a set angle, using the angles of the method in use.

<details>
<summary><b>Which method "Automatic" picks</b></summary>
<br>

| Where you are | Method | Fajr | Isha |
| --- | --- | --- | --- |
| Egypt | Egyptian General Authority | 19.5° | 17.5° |
| Saudi Arabia, Yemen | Umm al-Qura (Makkah) | 18.5° | 90 min after Maghrib (120 in Ramadan) |
| UAE, Oman | Dubai | 18.2° | 18.2° |
| Kuwait | Kuwait | 18° | 17.5° |
| Qatar, Bahrain | Qatar | 18° | 90 min after Maghrib |
| Pakistan, India, Bangladesh, Afghanistan | University of Karachi | 18° | 18° |
| Singapore, Malaysia, Indonesia, Brunei | Singapore / Indonesia | 20° | 18° |
| Türkiye | Diyanet (Turkey) | 18° | 17° |
| The Americas | ISNA (North America) | 15° | 15° |
| Everywhere else | Muslim World League | 18° | 17° |

You can always pick a different method in the settings.

</details>

<details>
<summary><b>Midnight and the last third of the night</b></summary>
<br>

The night runs from **Isha to the next day's Fajr**.

- **Midnight** is halfway through that night.
- **The last third** begins two thirds of the way through: `Isha + ⅔ × (Fajr − Isha)`.

Before Fajr, both are taken from the night that started the previous evening.

</details>

<details>
<summary><b>High latitudes</b></summary>
<br>

In summer far from the equator, the sun may never go low enough for Fajr or Isha. The widget then uses the angle-based night-portion rule, so you always get a time. It also handles an Isha that falls after midnight.

</details>

## How it works

```mermaid
flowchart LR
    A["Windows location<br>or a chosen city"] --> B["Prayer time engine<br>(PrayerCore)"]
    C["Settings<br>method · Asr · language · colour"] --> B
    B --> D["Card data (JSON)"]
    E["Adaptive Card templates<br>small · medium · large"] --> F
    D --> F["Widget provider<br>(COM server, MSIX)"]
    G["Windows accent colour"] --> F
    F --> H["Widgets Board<br>Win + W"]
```

<details>
<summary><b>Project layout</b></summary>

```
src/
  PrayerCore/        Prayer engine, card data, templates, settings pages, city search (no Windows APIs)
    Templates/       Adaptive Card JSON for each size and settings page
    Data/            Offline city list (GeoNames)
    Icons/           Prayer icons
  PrayerWidget/      The widget provider: COM server, packaging, Windows location and accent colour
tests/
  PrayerCore.Tests/  Unit tests for the engine, cards, settings and languages
tools/
  AssetGen/          Draws the icons
  PreviewData/       Writes sample cards for the browser preview
preview/             Renders the real templates in a browser, without installing anything
scripts/             Certificate, build, install, uninstall, and data generation
```

</details>

<details>
<summary><b>Built with</b></summary>

- [Windows App SDK](https://learn.microsoft.com/windows/apps/windows-app-sdk/) widget provider APIs (`IWidgetProvider`, `IWidgetProvider2`)
- [Adaptive Cards](https://adaptivecards.io/) 1.6 with templating
- .NET 10, packaged as MSIX
- Icons, the progress bar and the accent marker are small PNGs drawn by the provider itself, so they can use any accent colour

</details>

## Develop

<details>
<summary><b>Run the tests</b></summary>

```powershell
dotnet test tests\PrayerCore.Tests
```

</details>

<details>
<summary><b>Preview the cards in a browser</b></summary>
<br>

You can see every size, language and settings page without installing the widget:

```powershell
dotnet run --project tools\PreviewData
cd preview
npm install
node build.js
node serve.js
```

Then open <http://127.0.0.1:5173/preview/preview.html>.

</details>

<details>
<summary><b>Regenerate the city list or icons</b></summary>

- **Cities:** download `cities15000.zip` from [GeoNames](https://download.geonames.org/export/dump/), extract it, and run `scripts\make-cities.ps1 -Source <path to cities15000.txt>`.
- **Icons:** `dotnet run --project tools\AssetGen`. For the widget picker images, run `powershell -File scripts\make-assets.ps1`.

</details>

## FAQ

<details>
<summary><b>The widget isn't in the "Add widgets" list</b></summary>

Close the board and open it again with Win + W. If it's still missing, restart the Widgets processes:

```powershell
Get-Process Widgets, WidgetService -ErrorAction SilentlyContinue | Stop-Process -Force
```

</details>

<details>
<summary><b>It says location is off</b></summary>

Turn on **Settings → Privacy & security → Location**, or choose **Set a city instead** in the widget.

</details>

<details>
<summary><b>The times differ a minute or two from my local mosque</b></summary>

Mosques often round times or add a few minutes of caution. If the difference is bigger than that, check that the calculation method and Asr setting match what your community uses.

</details>

<details>
<summary><b>Does it send my location anywhere?</b></summary>

No. Your location is read from Windows and used only on your PC. City names come from the built-in list, and the widget itself makes no network requests.

</details>

## Credits

- City names: [GeoNames](https://www.geonames.org/), licensed under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). See [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

## License

[MIT](LICENSE). The city list keeps its own licence (CC BY 4.0, see above).
