# Test the EEA consent form on your phone

## Why

Google's consent form (UMP, the GDPR message) is only shown to players in the EEA, the UK and Switzerland. The owner is
in Vietnam, so a normal build never shows it. A development build can ask UMP to act as if the phone were in the EEA
(debug geography EEA), so the form can be checked before real EEA players see it.

Code: `Assets/CircuitCube/Scripts/Game/Services/ConsentDebug.cs`, `RewardedAds.Init` in `RewardedAds.cs`.

## What you need

- A development build: menu **Tools > Circuit Cube > Build > Android Dev APK** (see `docs/BUILD.md`). Only development
  builds set the debug geography. The code is under `#if DEVELOPMENT_BUILD`, so Release APK and AAB never compile it.
- An Android phone with USB debugging, or an emulator (emulators count as test devices without an id).
- `adb` on this PC:
  `C:\Program Files\Unity\Hub\Editor\6000.0.76f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe`
- Package id: `com.zyerkun.circuitcube`.

## Steps

1. Build the Dev APK once. A dev APK is signed with the debug key, so it cannot install over the Play Store version.
   Uninstall the store version first (this deletes local progress that is not saved in the cloud), or use a second phone.
2. Install it: `adb install -r <apk>`.
3. Open the game once, then read the phone's hashed id. UMP prints it in logcat on the first run of a dev build:
   `adb logcat | findstr addTestDeviceHashedId` (Windows). The line looks like:
   `Use new ConsentDebugSettings.Builder().addTestDeviceHashedId("<HASHED_ID>") to set this as a debug device.`
   The game also logs `[Ads] consent debug: geography EEA, N test device id(s)`.
4. Create `Assets/CircuitCube/Resources/UmpTestDevices.txt` and put the id on its own line. `#` starts a comment.
   The file is gitignored and stays on this PC. Never commit it.
5. Build the Dev APK again and install it (`adb install -r <apk>`).
6. Reset the consent choice (see Reset), then open the game. The form shows at game start, because `RewardedAds.Init`
   runs at startup even while ads are switched off in the content manifest.
7. Optional, for the record: `adb exec-out screencap -p > ump_eea.png`.

The form's language follows the phone language only if the AdMob GDPR message has that language (AdMob > Privacy &
messaging > GDPR message > Languages); otherwise it falls back to the message's default language. (Assumption: this
is how AdMob describes it.)

## What to check

- The form appears on first launch.
- "Consent", "Do not consent" and "Manage options" each close the form and the game carries on.
- Hints still work: when no ad can be shown, the hint is given anyway.
- In the EEA path, Settings shows a "Privacy options" button. It reopens the form.
- After a reset (below), the form appears again.
- A Release APK on the same phone does not show the form in Vietnam.

## Reset

The consent choice is remembered. To see the form again:

```
adb shell pm clear com.zyerkun.circuitcube
```

This clears all app data of the game (progress included), then open the game.

## Release builds

Release APK and AAB never set the debug geography: the request uses the player's real location. Players in Vietnam see
no form. EEA, UK and Swiss players see Google's form from the real AdMob message.

## Troubleshooting

The form does not show:

- **Id missing or wrong.** The log line says `0 test device id(s)`, or the id has a typo. Copy it again from logcat into
  `UmpTestDevices.txt`, one id per line, then rebuild the Dev APK.
- **Not a dev build.** There is no `[Ads] consent debug` line in logcat. Build with **Android Dev APK**, not Release.
- **Consent already given.** Run `adb shell pm clear com.zyerkun.circuitcube` and open the game.
- **No network.** UMP needs to download the message. Connect the phone and try again.
