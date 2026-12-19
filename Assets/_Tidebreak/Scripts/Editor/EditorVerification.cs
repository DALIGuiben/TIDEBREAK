using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace Tidebreak.Editor
{
    /// <summary>Runs requested GUI-editor verification jobs without requiring batch-mode licensing.</summary>
    [InitializeOnLoad]
    public static class EditorVerification
    {
        const string Trigger = "Tools/verify-in-editor.trigger";
        static bool running;
        static EditorVerification()
        {
            EditorApplication.update += CheckRequest;
        }
        static void CheckRequest()
        {
            if (running || !File.Exists(Trigger)) return;
            running = true;
            Directory.CreateDirectory("Logs");
            string request;
            try { request = File.ReadAllText(Trigger).Trim().ToLowerInvariant(); File.Delete(Trigger); }
            catch (Exception e) { Write("Editor verification could not clear request: " + e); running = false; return; }
            if (string.IsNullOrEmpty(request)) request = "build";
            if (request == "setup")
            {
                try { ProjectTools.Setup(); Write("Setup: completed."); }
                catch (Exception e) { Write("Setup: failed: " + e); }
                running = false; return;
            }
            if (request != "test" && request != "build") { Write("Unknown editor request: " + request); running = false; return; }
            Write("Running EditMode tests in the licensed Unity GUI editor (request: " + request + ")...");
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.RegisterCallbacks(new Results(api, request == "build"));
            api.Execute(new ExecutionSettings(new Filter { testMode = TestMode.EditMode }));
        }
        static void Write(string text)
        {
            File.AppendAllText("Logs/EditorVerification.log", DateTime.Now.ToString("s") + " " + text + Environment.NewLine);
        }
        sealed class Results : ICallbacks
        {
            readonly TestRunnerApi api;
            readonly bool buildAfterTests;
            public Results(TestRunnerApi runner, bool build) { api = runner; buildAfterTests = build; }
            public void RunStarted(ITestAdaptor testsToRun) { Write("Test run started: " + testsToRun.TestCaseCount + " cases."); }
            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result) { }
            public void RunFinished(ITestResultAdaptor result)
            {
                var report = new StringBuilder();
                report.AppendLine("EditMode: " + result.ResultState + "; passed=" + result.PassCount + "; failed=" + result.FailCount + "; skipped=" + result.SkipCount);
                AppendFailures(result, report);
                Write(report.ToString().TrimEnd());
                if (buildAfterTests && result.FailCount == 0 && result.ResultState == "Passed")
                {
                    try { ProjectTools.BuildAndroid(); Write("Android build: completed."); }
                    catch (Exception e) { Write("Android build: failed: " + e); }
                }
                api.UnregisterCallbacks(this);
                UnityEngine.Object.DestroyImmediate(api);
                running = false;
            }
            static void AppendFailures(ITestResultAdaptor result, StringBuilder report)
            {
                if (result.TestStatus == TestStatus.Failed)
                    report.AppendLine(result.FullName + Environment.NewLine + result.Message + Environment.NewLine + result.StackTrace);
                if (result.Children == null) return;
                foreach (var child in result.Children) AppendFailures(child, report);
            }
        }
    }
}
