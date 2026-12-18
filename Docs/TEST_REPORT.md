# Test report

Date: 2026-11-28.

| Check | Result | Evidence |
|---|---|---|
| Tool and workspace inspection | Completed | Unity 6000.3.6f1, Hub, SDK paths inspected |
| ADB enumeration | Completed, no devices | Empty `adb devices -l` list |
| Unity batch project creation | Failed / blocked | Exit 198; no valid Unity license |
| C# compilation | Not run | Editor cannot initialize |
| Asset/scene generation | Not run | Editor cannot initialize |
| EditMode tests | Not run | Test source supplied; editor blocked |
| PlayMode/manual mission | Not run | License blocker |
| Android build | Blocked | License and Android Build Support absent |
| Android install/launch/offline/save/touch | Not run | No APK or device |
| Performance profiling | Not run | No runtime measurements |
| Git whitespace check | Passed for tracked diff | `git diff --check`; new files are still untracked, so this does not validate their content |

Do not interpret source presence as a passed check. Expected behavior is specified in the tests and must be verified after compilation. Six-wave pacing and difficulty have not been playtested. No frame rate or memory claims are made.
