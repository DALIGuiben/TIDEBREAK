# Android build and installation

## Project settings

The Unity project is configured for package ID com.tidebreak.seaandsky, landscape orientation, minimum Android API 26, IL2CPP, ARM64, and automatic target API. Android Build Support, its SDK/NDK, and OpenJDK are present under the installed Unity 6000.3.6f1 editor.

Unity batch mode reports that the headless editor entitlement is unavailable. Use the licensed GUI editor workflow rather than the batch script.

## Build

1. Open PowerShell in the project root.
2. Run ./Tools/Unity.ps1 Build.
3. Leave Unity open. The queued EditorVerification request runs the current EditMode tests, then builds the APK if they pass.
4. Review Logs/EditorVerification.log. The Version 2 APK path is Builds/Android/Tidebreak-V2.apk. The previous build is preserved as Builds/Android/Tidebreak-v1.apk.

For a test-only run, use ./Tools/Unity.ps1 Test. For setup only, use ./Tools/Unity.ps1 Setup. The project also exposes Tidebreak menu items for setup, validation, and APK build. If PowerShell blocks .ps1 files, leave the execution policy unchanged; queue the request with Set-Content -LiteralPath Tools\verify-in-editor.trigger -Value build -NoNewline -Encoding ascii, then choose Assets > Refresh in Unity.

The APK is a development build signed with Unity's debug key. No production signing key or Google Play release configuration is supplied.

## Install on a phone

### Copy and tap

Copy Tidebreak-V2.apk to the phone with USB file transfer or another method, open it in the phone's file manager, and allow app installation from that source when Android asks. Tap Install, then Open.

### ADB

Enable Developer options and USB debugging on the phone, connect it with a data-capable cable, and accept the RSA authorization prompt on the phone. Verify that adb devices lists the device as device rather than unauthorized. Then run adb install -r Builds/Android/Tidebreak-V2.apk and adb shell monkey -p com.tidebreak.seaandsky 1.

This build was installed successfully on a Samsung SM-S916N using ADB. On another phone, accept Android's RSA debugging prompt if `adb devices` reports `unauthorized`. APK transfer by file copy does not require USB debugging.

## Troubleshooting

If the build does not start, check the editor's Console and Logs/EditorVerification.log. Confirm the Test Framework package resolves and Android Build Support is installed for the exact Unity editor version. If the editor opens but the request does not run, close it, rerun Tools/Unity.ps1 Build, and reopen the project through that command.

The latest APK build and ADB installation are recorded in `Docs/TEST_REPORT.md`. The phone review covered the First Contact map and build-site picker; combat, pinch/pan, sound, and performance still need a complete playtest.
