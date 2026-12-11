# Building Circuit Cube for Android

All builds run on the PC in the open Unity Editor, from **Tools > Circuit Cube > Build**.

| Menu | What you get | Use it for |
|---|---|---|
| Android Dev APK | Development build, debug key, Google's test ads | Quick tests over USB |
| Android Release APK (phone test) | Release build, upload key, real ads | Checking the real build on a phone before upload |
| Android Release AAB | Release bundle, upload key, real ads | Play Console |
| Open Builds Folder | Opens the folder of the last AAB | |

Each menu opens a Save dialog. The suggested name is `CircuitCube-<version>-vc<code>-dev.apk`, `-release.apk` or `-release.aab`. You can change the name and the folder; the folder is remembered per build type (first time: `Builds/Android`). Cancel = no build. When the build ends, a dialog shows the path, version, size and whether the ads are real or test ads.

## Before a release build

1. Bump the version: Player Settings > Other Settings > **Version** (e.g. 1.6.1) and **Bundle Version Code** (higher than every upload so far, drafts included).
2. Player Settings > Publishing Settings: the keystore and alias are already set. Type **both passwords** (Unity forgets them when the Editor closes), or set the environment variables `CC_KEYSTORE_PASS` and `CC_KEY_PASS` before opening Unity.
3. `Resources/AdsConfig.asset`: **Use Test Ads** off for real ads. The dev build always uses test ads.
4. Run the EditMode tests (Window > General > Test Runner).

## Installing on the phone

- Dev APKs and the agent's test APKs are signed with the debug key, a release APK with the upload key, and the Play version with Google's app signing key. Android only installs over an app with the same key, so switching between them means uninstalling first (local progress is lost; cloud save comes back after sign-in).
- USB: `adb install -r <file>.apk`.

## Headless (agent or script)

```
Unity.exe -batchmode -quit -projectPath D:\Projects\Own_Project\Puzzle_Robot -buildTarget Android ^
  -executeMethod CircuitCube.EditorTools.AndroidBuild.ReleaseAabBatch -outputPath <file.aab> -logFile <log>
```

Also `DevApkBatch` and `ReleaseApkBatch`. Without `-outputPath` the file goes to `Builds/Android` with the suggested name. Release builds need the two environment variables here, because nobody can type the passwords.

## Common errors

| Message | Fix |
|---|---|
| The keystore passwords are empty | Type both passwords in Publishing Settings, or set the environment variables |
| Upload keystore not found | The keystore path in Publishing Settings points to a file that is not on this PC |
| Play Games web client id is empty | Window > Google Play Games > Setup > Android setup (see docs/console-setup) |
| Play Console: version code already used | Raise Bundle Version Code and build again |
| Play Console: signed with the wrong key | You uploaded a dev build; use Android Release AAB |
