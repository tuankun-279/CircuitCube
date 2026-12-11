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

## Save dialog

Every menu first opens a Save dialog.

- Suggested name: `Circuit_Cube-<version>-vc<versionCode>.aab`, or `...-dev.apk` / `...-release.apk`
  (example: `Circuit_Cube-1.6.0-vc11.aab`).
- You can change the name and the folder.
- The folder is remembered per build type (AAB, dev APK, release APK) in EditorPrefs on this PC. The first time it is
  `Builds/Android` under the project (gitignored).
- Cancel builds nothing and changes no setting.

## Scenes

The build uses the enabled scenes in **File > Build Profiles**. For Circuit Cube that is only
`Assets/CircuitCube/Scenes/CircuitCube.unity`. With none enabled, the build stops with an error.
A successful menu build opens the output folder.

## Version before a Play upload

**Project Settings > Player > Other Settings > Identification**:

- **Version** (versionName). The release on Play now is `1.5.0`; the next one is `1.6.0`.
- **Bundle Version Code**: must be higher than every code already uploaded to Play.

## Signing release builds (APK and AAB)

Use the upload key registered for Circuit Cube in Play Console. Two ways, checked in this order.

1. **In the open Editor.** **Project Settings > Player > Android > Publishing Settings**: turn Custom Keystore on,
   Browse to the keystore file, type the keystore password, pick the alias, type the key password. When all of them
   are filled, the build uses them and leaves them there. Unity does not save the passwords to disk; they last for
   that Editor session.
2. **Otherwise, `signing.local.json`** at the project root (gitignored):

   ```json
   { "keystore": "<KEYSTORE_PATH with forward slashes>", "alias": "<KEY_ALIAS>" }
   ```

   The passwords go in the environment variables `GAME_KEYSTORE_PASS` and `GAME_KEY_PASS`, set in the owner's own
   terminal. After the build, the passwords are cleared from Player Settings, and the previous keystore path, alias
   and Custom Keystore switch are put back, so nothing reaches git.

If neither is set, the build does not start. Unity shows a dialog that says what to fill in.

Passwords are never written to any file.

## AdMob

There is no `ads.local.json` in this project.

- The real rewarded ad units (Hint, Undo, Next shape) are in `Assets/CircuitCube/Resources/AdsConfig.asset`, with
  UseTestAds off. Ad unit ids are not secret.
- Development builds and the Editor always use Google's test ads (`AdsConfig.UnitFor` checks `Debug.isDebugBuild`).
- Whether ads show at all is a live switch (`adsOn`) on the server. It is separate from the build.

## Firebase config

`Assets/google-services.json` is gitignored and must be present on this PC. Analytics and Crashlytics count only in
release builds.

## Headless build (PowerShell)

Unity must be closed for this project. Example:

```powershell
$env:GAME_KEYSTORE_PASS = Read-Host "Keystore password"
$env:GAME_KEY_PASS = Read-Host "Key password"
& "C:\Program Files\Unity\Hub\Editor\6000.0.76f1\Editor\Unity.exe" -batchmode -projectPath <PROJECT_PATH> -buildTarget Android -executeMethod CircuitCube.EditorTools.AndroidBuild.ReleaseAabBatch -outputPath Builds/Android/Circuit_Cube-1.6.0-vc11.aab -logFile Logs/release.log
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

The owner uploads the AAB in Play Console himself. Building is not uploading.

## Common errors

| Message or symptom | Fix |
|---|---|
| "Fill the keystore in Project Settings..." or "Keystore not found" | Fill the keystore in Publishing Settings, or create `signing.local.json` with the right path (forward slashes). |
| "Set GAME_KEYSTORE_PASS and GAME_KEY_PASS" | Type the passwords in Publishing Settings, or set the two variables in the same terminal that runs Unity. |
| "No enabled scene in File > Build Profiles" | Enable `Assets/CircuitCube/Scenes/CircuitCube.unity` in Build Profiles. |
| Headless build fails at once, project locked | Close the Unity Editor that has the project open. |
| Build or Firebase error about `google-services.json` | Put `Assets/google-services.json` on this PC (it is gitignored). |
| Play rejects the upload: version code already used | Raise Bundle Version Code above every code uploaded to Play. |
| Play says the bundle is signed with the wrong key | Use the upload keystore and alias registered for Circuit Cube in Play Console. |
| `INSTALL_FAILED_UPDATE_INCOMPATIBLE` on the phone | The installed app was signed with another key (for example a dev APK on a Play install). Install a release APK instead. Uninstall only after the owner agrees, because it deletes the save. |
