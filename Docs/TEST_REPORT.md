# Test report

Updated: 2026-12-19

| Check | Result | Evidence |
|---|---|---|
| Core source compile | Passed | Unity 6000.3.6f1 bundled Roslyn |
| Presentation source compile | Passed | Updated Tidebreak.Presentation assembly at 2026-12-19 15:21 |
| Editor source compile | Passed | Project tools and GUI verification compiled |
| EditMode test source compile | Passed | NUnit test assembly compiled |
| Headless Core harness | Passed | Parser, mitigation, sonar targeting, construction/refund, and campaign lane checks |
| Unity GUI EditMode tests | Passed | 17 passed, 0 failed, 0 skipped at 2026-12-19 15:21; latest run logged in Logs/EditorVerification.log |
| APK build | Passed | Latest Unity build completed at 2026-12-19 15:28; Builds/Android/Tidebreak-V2.apk, 29,042,095 bytes; AndroidManifest.xml and ARM64 IL2CPP library present; V1 preserved separately |
| Phone install and launch | Partial | The First Contact screen and site picker were opened on Samsung SM-S916N during the on-device review. The final APK update installed successfully at 15:28; the phone display had gone idle, so its final screen was not captured. |
| Touch, aspect ratio, audio, and save behavior on device | Partial | Landscape layout and a build-site tap were checked; pinch/pan, combat impacts, audio, save recovery, and performance remain unverified. |
| Performance and memory profiling | Pending | Not measured |

The Core harness does not load scenes or graphics and does not count as a Unity test-runner pass. The Unity GUI test run and APK build are complete. The final APK is installed on the phone; full combat and gesture playtesting is still outstanding.
