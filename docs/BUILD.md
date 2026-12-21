# Building Circuit Cube for Android

How to build the game from the Unity Editor or from the command line. Placeholders such as `<KEYSTORE_PATH>` are
yours to fill in. Never put real passwords, keystore paths or aliases in this repo.

## Build menus

Unity menu: **Tools > Circuit Cube > Build**. Code: `Assets/CircuitCube/Editor/AndroidBuild.cs` and
`Assets/CircuitCube/Editor/BuildOutput.cs`.

| Menu item | Result |
|---|---|
| Android Dev APK | Development build, debug signing, Google's test ads. For quick device tests. |
| Android Release APK (phone test) | Release game as an `.apk`, signed with the upload key, no dev overlay. |
| Android Release AAB | The bundle for Play Console. The owner uploads it; building is not uploading. |

The tooling is the same as in KraftForm and Koi Path. Tests: `Assets/CircuitCube/Tests/Editor/BuildMenuTests.cs`.

## Save dialog

Every menu first opens a Save dialog.

- Suggested names (version 1.6.0, code 11):
  - `Circuit_Cube-1.6.0-vc11-dev.apk`
  - `Circuit_Cube-1.6.0-vc11-release.apk`
  - `Circuit_Cube-1.6.0-vc11-release.aab`
- You can change the name and the folder.
- The folder is remembered per build type (AAB, dev APK, release APK) in EditorPrefs on this PC. The first time it is
  `Builds/Android` under the project (gitignored).
- Cancel builds nothing and changes no setting.
- After a successful build, the two folders Unity writes beside it (`*_BackUpThisFolder_ButDontShipItWithYourGame` and
  `*_BurstDebugInformation_DoNotShip`) are deleted. The `*.symbols.zip` beside the build stays.
- A failed build shows a dialog. The Console has the first red error.

## Scenes

The build uses the enabled scenes in **File > Build Profiles**. For Circuit Cube that is only
`Assets/CircuitCube/Scenes/CircuitCube.unity`. With none enabled, the build stops with an error.
A successful menu build opens the output folder.

## Version before a Play upload

**Project Settings > Player > Other Settings > Identification**:

- **Version** (versionName). The release on Play now is `1.5.0`; the next one is `1.6.0`.
- **Bundle Version Code**: must be higher than every code already uploaded to Play.

## Signing release builds (APK and AAB)

Use the upload key registered for Circuit Cube in Play Console (see "Check the upload key" below). The keystore file
and alias come from one of two places, checked in this order.

1. **Project Settings > Player > Android > Publishing Settings.** Custom Keystore on, the keystore file and the alias.
   The owner picks the keystore once on this PC.
2. **Otherwise, `signing.local.json`** at the project root (gitignored). Copy `signing.local.example.json` and fill
   keystore and alias:

   ```json
   { "keystore": "<KEYSTORE_PATH with forward slashes>", "alias": "<KEY_ALIAS>" }
   ```

Passwords: each password that is empty in Publishing Settings is taken from the environment variable
`GAME_KEYSTORE_PASS` (keystore password) or `GAME_KEY_PASS` (key password). Unity does not save the passwords to disk.
Type them in Publishing Settings for the Editor session, or set the variables before Unity starts.

If something is missing, the build does not start. A dialog says what, with a button that opens the Player settings.
Values the build filled in are put back afterwards, so no password or personal path reaches git.

The keystore path and alias are not stored in ProjectSettings in git (Custom Keystore is off in git), as in the two
other games. After the owner picks the keystore, `ProjectSettings/ProjectSettings.asset` shows as changed in git. Do
not commit that change.

Passwords are never written to any file.

### Check the upload key

Every Circuit Cube bundle up to 1.5.0 (code 10) was signed with the certificate SHA-1
`99:C8:E1:5D:E8:9A:15:28:85:86:5B:CB:CC:5F:D5:AE:9E:4E:EA:D7`.

The bundle must be signed with the key that Play Console shows under **App integrity > App signing > Upload key
certificate**. The newer studio upload certificate has the SHA-1
`4C:AD:01:4F:A2:E1:1E:EA:30:26:81:48:1E:37:DA:ED:A9:4A:9E:C9`. Play accepts it for Circuit Cube only after an upload
key reset requested in Play Console has taken effect.

To see the SHA-1 of a built AAB:

```
keytool -printcert -jarfile <file>.aab
```

`keytool` is in the Unity Editor folder: `Editor/Data/PlaybackEngines/AndroidPlayer/OpenJDK/bin`. Compare the SHA1 line
with the value in Play Console. If they differ, Play rejects the bundle.

## AdMob

There is no `ads.local.json` in this project.

- The real rewarded ad units (Hint, Undo, Next shape) are in `Assets/CircuitCube/Resources/AdsConfig.asset`, with
  UseTestAds off. Ad unit ids are not secret.
- Development builds and the Editor always use Google's test ads (`AdsConfig.UnitFor` checks `Debug.isDebugBuild`).
- Whether ads show at all is a live switch (`adsOn`) on the server. It is separate from the build.
- To test Google's EEA consent form on a phone with a Dev APK, see `docs/UMP-EEA-TEST.md`.

## Firebase config

`Assets/google-services.json` is gitignored and must be present on this PC. Analytics and Crashlytics count only in
release builds.

A release build stops before building, with a message, when the file is missing. A new git worktree needs a copy from
the main project folder. Or download it from Firebase console > Project settings > Your apps.

## Headless build (PowerShell)

Unity must be closed for this project. Example:

```powershell
$env:GAME_KEYSTORE_PASS = Read-Host "Keystore password"
$env:GAME_KEY_PASS = Read-Host "Key password"
& "C:\Program Files\Unity\Hub\Editor\6000.0.76f1\Editor\Unity.exe" -batchmode -projectPath <PROJECT_PATH> -buildTarget Android -executeMethod CircuitCube.EditorTools.AndroidBuild.ReleaseAabBatch -outputPath Builds/Android/Circuit_Cube-1.6.0-vc11-release.aab -logFile Logs/release.log
```

Other methods:

- `CircuitCube.EditorTools.AndroidBuild.ReleaseApkBatch`
- `CircuitCube.EditorTools.AndroidBuild.DevApkBatch`

Without `-outputPath`, the file goes to `Builds/Android` with the suggested name. Exit code 0 means success. Read the
log file for errors.

## Install on the test phone

Install a release APK with:

```
"C:\Program Files\Unity\Hub\Editor\6000.0.76f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe" install -r <file>.apk
```

- The release APK (upload key) updates a Play install fine.
- A dev APK is debug-signed, so it cannot update a Play install (`INSTALL_FAILED_UPDATE_INCOMPATIBLE`).
- Uninstalling first deletes the player's save. Only do it when the owner agrees.

## Upload

The owner builds the AAB with **Tools > Circuit Cube > Build > Android Release AAB** and uploads it by hand in Play
Console. Building is not uploading.

The API upload is retired since 2026-12-17: its service account key no longer exists. `Tools/PlayUpload/upload_play.py`
is not used any more.

## Common errors

| Message or symptom | Fix |
|---|---|
| "No upload keystore..." | Choose the keystore and alias in Publishing Settings, or fill `signing.local.json` (copy `signing.local.example.json`; forward slashes in the path). |
| "The keystore passwords are empty..." | Type the passwords in Publishing Settings, or set `GAME_KEYSTORE_PASS` and `GAME_KEY_PASS` before Unity starts. |
| "Assets/google-services.json is missing..." | Copy it from the main project folder, or download it from Firebase console > Project settings > Your apps. |
| A build fails | A dialog shows the result. Read the first red error in the Console. |
| "No enabled scene in File > Build Profiles" | Enable `Assets/CircuitCube/Scenes/CircuitCube.unity` in Build Profiles. |
| Headless build fails at once, project locked | Close the Unity Editor that has the project open. |
| Play rejects the upload: version code already used | Raise Bundle Version Code above every code uploaded to Play. |
| Play says the bundle is signed with the wrong key | Compare the SHA-1 of the AAB with Play Console (see "Check the upload key"). Use the upload keystore and alias registered for Circuit Cube. |
| `INSTALL_FAILED_UPDATE_INCOMPATIBLE` on the phone | The installed app was signed with another key (for example a dev APK on a Play install). Install a release APK instead. Uninstall only after the owner agrees, because it deletes the save. |
