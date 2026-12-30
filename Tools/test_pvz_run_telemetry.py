from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]


class PvzRunTelemetryTests(unittest.TestCase):
    def test_run_logger_bootstraps_before_first_scene_and_persists(self):
        source = (ROOT / "Assets/Scripts/00_Core/PvzRunTelemetry.cs").read_text(encoding="utf-8")
        self.assertIn("RuntimeInitializeLoadType.BeforeSceneLoad", source)
        self.assertIn("DontDestroyOnLoad(host)", source)
        self.assertIn('Path.Combine(Application.persistentDataPath, "RunLogs")', source)
        self.assertIn('getExternalStoragePublicDirectory', source)
        self.assertIn('"Download"', source)
        self.assertIn('Path.Combine(downloadsPath, "PAVOPVZ", "RunLogs")', source)
        self.assertIn('Downloads export unavailable; using private app storage', source)
        self.assertIn('"PAVOPVZ-run-"', source)
        self.assertIn("writer.Flush()", source)
        build_ci = (ROOT / "Assets/Editor/BuildCI.cs").read_text(encoding="utf-8")
        self.assertIn("PlayerSettings.Android.forceSDCardPermission = true", build_ci)

    def test_samples_fps_cpu_and_memory_once_per_second(self):
        source = (ROOT / "Assets/Scripts/00_Core/PvzRunTelemetry.cs").read_text(encoding="utf-8")
        self.assertIn("private const float SampleInterval = 1f", source)
        self.assertIn("sampleFrames / elapsed", source)
        self.assertIn("ReadCpuPercent()", source)
        self.assertIn("/proc/self/stat", source)
        self.assertIn("/proc/self/status", source)
        self.assertIn("/proc/meminfo", source)
        self.assertIn("Profiler.GetTotalAllocatedMemoryLong()", source)
        self.assertIn("Profiler.GetTotalReservedMemoryLong()", source)

    def test_run_log_records_lifecycle_and_unity_failures(self):
        source = (ROOT / "Assets/Scripts/00_Core/PvzRunTelemetry.cs").read_text(encoding="utf-8")
        for event in ("start", "pause", "resume", "quit", "low_memory", "unity_"):
            self.assertIn(event, source)
        self.assertIn("Application.logMessageReceived", source)
        self.assertIn('condition + "\\n" + stackTrace', source)
        self.assertIn("type != LogType.Warning", source)
        self.assertIn("SceneManager.sceneLoaded += OnSceneLoaded", source)
        self.assertIn("SceneManager.sceneUnloaded += OnSceneUnloaded", source)
        self.assertIn('WriteEvent("scene_loaded:" + scene.name', source)
        self.assertIn('WriteEvent("scene_unloaded:" + scene.name', source)
        self.assertIn("SceneManager.sceneLoaded -= OnSceneLoaded", source)
        self.assertIn("SceneManager.sceneUnloaded -= OnSceneUnloaded", source)

    def test_existing_fps_counter_displays_telemetry_without_replacing_owner(self):
        source = (ROOT / "Assets/Scripts/05_UI/FpsDisplay.cs").read_text(encoding="utf-8")
        self.assertIn("currentView.SetText(fpsFormat + \"\\n\" + PvzRunTelemetry.DisplayMetrics)", source)
        self.assertIn("Time.timeScale / Time.deltaTime", source)


if __name__ == "__main__":
    unittest.main()
