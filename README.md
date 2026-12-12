# Bedside Clock

A full-screen Windows 11 clock for a bedside laptop. It shows the weekday, part of day, large 12-hour time, AM or PM, date, and a small Suwanee weather symbol. The clock and prayer reminders use Atlanta local time and work offline.

**Setting up the Lenovo?** Start with the [Lenovo installation and overnight setup guide](INSTALL-LENOVO.md). Download the ready-to-run [Windows ZIP from Releases](https://github.com/Cipher212/bedside-clock/releases/latest).

## Run the clock

1. Extract the Windows ZIP into a folder you plan to keep.
2. Open `BedsideClock.exe`. Keep the `data` folder beside the executable.
3. Press **Ctrl+Shift+T** and try **Run full cycle**. The cycle shows each part of day for two seconds and plays the first five seconds of each adhan. You can also try a single step and let the track play in full.
4. Press **Ctrl+Shift+S** to configure the clock. On the Lenovo, enable **Windows → Start when I sign in to Windows** after moving the app to its permanent folder.

The clock requests that Windows keep the screen and computer awake while it is open. Leave the laptop plugged in and open. After a restart, sign in to the Windows account that runs the clock. Windows sign-out and shutdown still work normally.

| Keys | Action |
| --- | --- |
| Space | Read the time, date and part of day aloud using Windows speech |
| Ctrl+Shift+S | Open caregiver settings |
| Ctrl+Shift+T | Open or close Test Mode |
| Ctrl+Shift+X | Stop the adhan |
| Ctrl+Shift+Q | Exit the clock |

The full-screen clock ignores ordinary window-close requests, including Alt+F4. Test Mode uses simulated times. A scheduled live reminder takes priority over a test. The default day-part changes are 6 AM, noon, 5 PM and 9 PM.

## Accessibility and weather

- **Display** has independently selectable day and night palettes, including high-contrast white, black, and yellow combinations, plus grayscale and blue-on-white palettes. The clock can follow Windows contrast themes. Set the font, digit weight, heading size, time size, AM/PM size, date size and format, seconds, and day-part boundaries. Use the day and night color previews or Test Mode to check legibility.
- **Speech** lets you choose an installed Windows voice, volume, speed, and whether Space reads the part of day, date, or weather. The test button lets you hear the current speech controls.
- **Weather** lets you select the small symbol, add temperature or forecast text, change the symbol size, use Celsius, or hide weather entirely.
- **Prayers** has individual adhan volume and enable controls, audio tests, and timetable import.

Weather uses the [National Weather Service hourly forecast for Suwanee](https://forecast.weather.gov/MapClick.php?lat=34.0512&lon=-84.0707). The symbol appears when the app has a current forecast from a recent update. Weather refreshes about every 30 minutes with an Internet connection. Hiding weather turns off new forecast requests.

## Prayer timetable

The bundled 2026 CSV uses the published [Jaffari Center of Atlanta calendar](https://jaffari.com/wp-content/uploads/2025/12/Jaffari-Calander-2026-02-ATL.pdf). It contains Fajr, combined Zuhr/Asr and combined Maghrib/Isha. The center's PDF calls them Fajar, Zuhr/Asr and Maghreban.

To add another year, open Settings and choose **Import yearly timetable CSV**. Supply every date of that year exactly once. Enter the center's local Eastern times in 24-hour format, including its daylight-saving changes. This is the format with an example row.

```csv
date,fajr,zuhr_asr,maghrib_isha
2026-12-11,06:12,12:30,17:46
```

Imported years take precedence over a bundled timetable for the same year. For a year with no loaded timetable, the app uses the [center's online calculation settings](https://jaffari.com/isite/lungo/twitteroauth/date.html) with the [U.S. Naval Observatory's solar-position formulas](https://aa.usno.navy.mil/faq/sun_approx). Settings shows which source is active. The daily calculation and the printed calendar can differ by a few minutes. Import the center's new timetable when published to use its printed times.

## Adhan recording

An `adhan.mp3` beside the executable is used automatically. **Choose adhan MP3** in Settings copies a replacement into the current user's local app data. You can test speaker volume in Settings even if a prayer reminder is disabled.

The personal test package uses the supplied [Shia Azan recording](https://www.youtube.com/watch?v=krHFI0kEh-k) from the YouTube uploader jawad813. The edit removes the first 6.53 seconds and uses FFmpeg's pitch-preserving 1.5× tempo filter. Keep the recording and the personal test package for household use. The source and developer build contain no recording.

## Build from source

On Windows 11, use the built-in .NET Framework C# compiler. Open PowerShell in this folder and run these commands.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Test
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

The app is written to `bin\BedsideClock.exe`. The Windows release includes the executable and timetable. Each household can add its own MP3.
