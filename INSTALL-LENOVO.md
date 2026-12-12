# Set up Bedside Clock on the Lenovo

These instructions are for the Windows 11 Lenovo used as the bedside clock. They also serve as the handoff for Claude on that laptop. Install and configure the app under the Windows account that will stay signed in at the bedside.

## Install the release

1. Sign in to GitHub with an account that can open [Cipher212/bedside-clock](https://github.com/Cipher212/bedside-clock). Open the [latest release](https://github.com/Cipher212/bedside-clock/releases/latest) and download `BedsideClock-Windows.zip`. Verify its SHA-256 hash against `SHA256SUMS.txt` from the same release. In PowerShell, use `Get-FileHash -Algorithm SHA256 -LiteralPath <path-to-the-downloaded-zip>`.
2. Extract to a permanent location such as `%LOCALAPPDATA%\Programs\BedsideClock`. Keep `BedsideClock.exe` and the `data` folder next to each other. For an upgrade, close the clock with **Ctrl+Shift+Q**, then replace the release files in the existing install folder. Settings and locally imported files are stored separately.
3. Copy the **edited `adhan.mp3`** from the main laptop to the Lenovo. It is in the personal test package and was also delivered separately in the original chat. Put it next to `BedsideClock.exe`, or use **Ctrl+Shift+S → Prayers → Choose adhan MP3**. The GitHub ZIP contains the executable and timetable. The edited audio is transferred separately.
4. Run `BedsideClock.exe`. Press **Ctrl+Shift+S → Windows**, check **Start when I sign in to Windows**, then choose **Save and return**. Saving the startup setting records the executable's path for the current Windows account. If you move it later, open the clock from the new path and save the setting again.

## Keep the laptop awake overnight

1. Connect AC power, leave the lid open, and leave the Windows account signed in.
2. Open **Settings → System → Power & battery → Screen, sleep, & hibernate timeouts**. Set the **plugged-in** screen-off, sleep, and hibernate timeouts to **Never** where available. [Microsoft power settings](https://support.microsoft.com/en-us/windows/experience/power-battery/power-settings-in-windows-11)
3. Open **Settings → Personalization → Lock screen → Screen saver** and choose **(None)**. If the Lenovo offers presence sensing and turns the display off when nobody is nearby, turn off **Automatically turn off my screen when I leave** for this bedside setup. [Microsoft screen saver settings](https://support.microsoft.com/en-us/windows/experience/configure-a-screen-saver-in-windows) · [Microsoft presence sensing settings](https://support.microsoft.com/en-us/windows/privacy/managing-presence-sensing-settings-in-windows-11)
4. Under **Settings → Time & language → Date & time**, check that the Windows clock is correct and automatic time sync is enabled. The app uses Atlanta local time for the clock and reminders.

Claude can use these commands for the active Windows power plan. The commands set only the three plugged-in timeouts. Use a Windows session with permission to change power settings, or use the Settings screens above.

```powershell
powercfg /getactivescheme
powercfg /change monitor-timeout-ac 0
powercfg /change standby-timeout-ac 0
powercfg /change hibernate-timeout-ac 0
powercfg /query SCHEME_CURRENT SUB_VIDEO
powercfg /query SCHEME_CURRENT SUB_SLEEP
```

Check for `0x00000000` in the **Current AC Power Setting Index** for the display-off, sleep, and hibernate timers that the Lenovo supports. The app also requests that Windows keep the display and system awake while the clock is running. [Microsoft PowerCfg command reference](https://learn.microsoft.com/en-us/windows-hardware/design/device-experiences/powercfg-command-line-options)

## Verify before handing it over

- Press **Ctrl+Shift+T → Run full cycle**. Check the four day-part displays and the three prayer labels. Play **Fajr** individually and set the speaker volume while standing beside the bed.
- Check the clock's nighttime readability. Under **Ctrl+Shift+S → Display**, choose the night palette, text intensity, and sizes. Press **Space** to check the spoken time.
- Open **Ctrl+Shift+S → Prayers** and verify the timetable source and today's three times. Import an updated Atlanta Jaffari annual CSV here when available.
- Verify startup by signing out and back in or by restarting when convenient. After Windows restarts, **someone must sign in** before the clock appears. Automatic Windows sign-in is outside this setup.
- Leave the clock on screen over an idle period and confirm that the display stays visible. Return to the normal clock with **Ctrl+Shift+T** if Test Mode is still open.
