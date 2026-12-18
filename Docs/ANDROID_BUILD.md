# Environment and Android build

Inspected 2026-11-28 on Windows.

| Item | Observed |
|---|---|
| Workspace | `C:\Users\21624\OneDrive\Bureau\Info\Game` (initially empty) |
| Unity | `C:\Program Files\Unity\Hub\Editor\6000.3.6f1\Editor\Unity.exe` |
| Hub | `C:\Program Files\Unity Hub\Unity Hub.exe` |
| Editor modules | Windows Standalone and WebGL; **Android missing** |
| SDK | `C:\Users\21624\AppData\Local\Android\Sdk` |
| SDK platforms | 31, 34, 35, 36 |
| NDK installations | 27.0.12077973, 28.2.13676358 (Unity compatibility not verified) |
| Java | Android Studio `jbr` exists; compatible Unity JDK not verified |
| ADB | SDK platform-tools; `adb devices -l` returned no devices |
| Git | 2.52.0.windows.1; local repository initialized |
| C: free space | 387,441,631,232 bytes at inspection |
| Batch launch | Failed: exit 198, no valid Unity Editor license |

The batch editor log reports `Access token is unavailable`, missing `com.unity.editor.headless` entitlement, and `No valid Unity Editor license found. Please activate your license.` Original local evidence: `unity-create.log` (ignored by Git).

## Required external steps

Activate a valid Unity license using Unity Hub. No license was bypassed and no account action was attempted. In Hub, add Android Build Support with SDK/NDK and OpenJDK for this exact editor. That module installation writes outside this workspace and may require administrator authorization. No global configuration or installation was changed.

Prefer the module's compatible toolchain; external SDK/NDK/JDK installations were detected but are not proven compatible. Run setup, tests, and build with `Tools/Unity.ps1` after resolving these dependencies. Test Framework package resolution also needs a registry connection on the development machine; the built game has no internet dependency.

Configured by setup: package `com.tidebreak.seaandsky`, version 0.1.0, landscape, minimum API 26, installed automatic target API, IL2CPP ARM64, development APK. Output: `Builds/Android/Tidebreak.apk`. Debug signing is handled by Unity. No private signing keys are supplied.

Optional future AAB: enable Build App Bundle in Unity Build Profiles after validating the APK. No Google Play compliance claim is made.

Install with `adb install -r Builds/Android/Tidebreak.apk`; launch with `adb shell monkey -p com.tidebreak.seaandsky 1`. Collect `adb logcat -s Unity AndroidRuntime`. A connected authorized phone or emulator is required. Installation and runtime checks are currently not run.
