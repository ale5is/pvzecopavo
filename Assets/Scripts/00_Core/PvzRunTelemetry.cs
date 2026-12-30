using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

/// <summary>
/// Lightweight per-launch diagnostics for low-memory Android devices.
/// Samples once per second, flushes each CSV row, and never changes game timing.
/// </summary>
public static class PvzRunTelemetry
{
    internal static PvzRunTelemetryRunner runner;
    internal static string displayMetrics = "CPU -- | RAM --";

    public static string DisplayMetrics => displayMetrics;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (runner != null)
            return;

        GameObject host = new GameObject("PavoRunTelemetry");
        UnityEngine.Object.DontDestroyOnLoad(host);
        runner = host.AddComponent<PvzRunTelemetryRunner>();
    }
}

public sealed class PvzRunTelemetryRunner : MonoBehaviour
{
        private const float SampleInterval = 1f;
        private StreamWriter writer;
        private float sampleElapsed;
        private int sampleFrames;
        private long previousCpuTicks;
        private float previousCpuTime;
        private bool hasCpuBaseline;
        private bool closed;

        private void Awake()
        {
            Application.lowMemory += OnLowMemory;
            Application.logMessageReceived += OnLogMessage;
            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
            OpenRunLog();
        }

        private void Update()
        {
            sampleElapsed += Time.unscaledDeltaTime;
            sampleFrames++;
            if (sampleElapsed < SampleInterval)
                return;

            float elapsed = sampleElapsed;
            float fps = elapsed > 0f ? sampleFrames / elapsed : 0f;
            sampleElapsed = 0f;
            sampleFrames = 0;

            float cpu = ReadCpuPercent();
            long processRamKb = ReadProcessResidentKb();
            long availableRamKb = ReadSystemAvailableKb();
            long allocated = Profiler.GetTotalAllocatedMemoryLong();
            long reserved = Profiler.GetTotalReservedMemoryLong();
            PvzRunTelemetry.displayMetrics = string.Format(
                CultureInfo.InvariantCulture,
                "CPU {0} | RAM {1} MB",
                cpu >= 0f ? cpu.ToString("F0", CultureInfo.InvariantCulture) + "%" : "--",
                processRamKb >= 0 ? (processRamKb / 1024f).ToString("F0", CultureInfo.InvariantCulture) : "--");

            WriteRow(
                "sample", fps, cpu, processRamKb, allocated, reserved,
                availableRamKb, SystemInfo.systemMemorySize);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                WriteEvent("pause");
            else
            {
                sampleElapsed = 0f;
                sampleFrames = 0;
                hasCpuBaseline = false;
                WriteEvent("resume");
            }
        }

        private void OnApplicationQuit()
        {
            CloseRunLog("quit");
        }

        private void OnDestroy()
        {
            Application.lowMemory -= OnLowMemory;
            Application.logMessageReceived -= OnLogMessage;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            CloseRunLog("destroy");
            if (PvzRunTelemetry.runner == this)
                PvzRunTelemetry.runner = null;
        }

        private void OnLowMemory()
        {
            WriteEvent("low_memory");
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            WriteEvent("scene_loaded:" + scene.name + ":" + mode);
        }

        private void OnSceneUnloaded(Scene scene)
        {
            WriteEvent("scene_unloaded:" + scene.name);
        }

        private void OnLogMessage(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Warning && type != LogType.Error && type != LogType.Exception && type != LogType.Assert)
                return;
            WriteEvent("unity_" + type.ToString().ToLowerInvariant() + ": " + condition + "\n" + stackTrace);
        }

        private void OpenRunLog()
        {
            try
            {
                string directory = ResolveRunLogDirectory();
                string fileName = "PAVOPVZ-run-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture) + ".csv";
                string path = Path.Combine(directory, fileName);
                writer = new StreamWriter(new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read), new UTF8Encoding(false));
                writer.WriteLine("utc,event,scene,fps,cpu_percent,process_rss_mb,unity_allocated_mb,unity_reserved_mb,system_available_mb,system_total_mb,device,gpu,graphics_api");
                WriteRow("start", -1f, -1f, -1, -1, -1, ReadSystemAvailableKb(), SystemInfo.systemMemorySize);
                Debug.Log("[PavoRunTelemetry] Run log: " + path);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[PavoRunTelemetry] Run log could not be opened: " + exception.Message);
                CloseRunLog("open_failed");
            }
        }

        private static string ResolveRunLogDirectory()
        {
            string privateDirectory = Path.Combine(Application.persistentDataPath, "RunLogs");
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (AndroidJavaClass environment = new AndroidJavaClass("android.os.Environment"))
                using (AndroidJavaObject downloads = environment.CallStatic<AndroidJavaObject>("getExternalStoragePublicDirectory", "Download"))
                {
                    string downloadsPath = downloads.Call<string>("getAbsolutePath");
                    string publicDirectory = Path.Combine(downloadsPath, "PAVOPVZ", "RunLogs");
                    Directory.CreateDirectory(publicDirectory);
                    string probePath = Path.Combine(publicDirectory, ".write-test-" + Guid.NewGuid().ToString("N"));
                    using (FileStream probe = new FileStream(probePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                        probe.WriteByte(0);
                    File.Delete(probePath);
                    return publicDirectory;
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[PavoRunTelemetry] Downloads export unavailable; using private app storage: " + exception.Message);
            }
#endif
            Directory.CreateDirectory(privateDirectory);
            return privateDirectory;
        }

        private float ReadCpuPercent()
        {
            try
            {
                string stat = File.ReadAllText("/proc/self/stat");
                int closingName = stat.LastIndexOf(')');
                if (closingName < 0)
                    return -1f;
                string[] fields = stat.Substring(closingName + 1).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (fields.Length <= 12 || !long.TryParse(fields[11], NumberStyles.Integer, CultureInfo.InvariantCulture, out long userTicks) ||
                    !long.TryParse(fields[12], NumberStyles.Integer, CultureInfo.InvariantCulture, out long systemTicks))
                    return -1f;

                long ticks = userTicks + systemTicks;
                float now = Time.realtimeSinceStartup;
                if (!hasCpuBaseline)
                {
                    previousCpuTicks = ticks;
                    previousCpuTime = now;
                    hasCpuBaseline = true;
                    return -1f;
                }

                float deltaTime = now - previousCpuTime;
                long deltaTicks = ticks - previousCpuTicks;
                previousCpuTicks = ticks;
                previousCpuTime = now;
                if (deltaTime <= 0f || deltaTicks < 0)
                    return -1f;

                const float ClockTicksPerSecond = 100f;
                return Mathf.Clamp((deltaTicks / ClockTicksPerSecond) / deltaTime / Mathf.Max(1, SystemInfo.processorCount) * 100f, 0f, 100f);
            }
            catch
            {
                return -1f;
            }
        }

        private static long ReadProcessResidentKb()
        {
            try
            {
                string[] lines = File.ReadAllLines("/proc/self/status");
                for (int i = 0; i < lines.Length; i++)
                {
                    if (!lines[i].StartsWith("VmRSS:", StringComparison.Ordinal))
                        continue;
                    string[] parts = lines[i].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 2 && long.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out long value))
                        return value;
                }
            }
            catch { }
            return -1;
        }

        private static long ReadSystemAvailableKb()
        {
            try
            {
                string[] lines = File.ReadAllLines("/proc/meminfo");
                for (int i = 0; i < lines.Length; i++)
                {
                    if (!lines[i].StartsWith("MemAvailable:", StringComparison.Ordinal))
                        continue;
                    string[] parts = lines[i].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 2 && long.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out long value))
                        return value;
                }
            }
            catch { }
            return -1;
        }

        private void WriteEvent(string eventName)
        {
            WriteRow(eventName, -1f, -1f, ReadProcessResidentKb(),
                Profiler.GetTotalAllocatedMemoryLong(), Profiler.GetTotalReservedMemoryLong(),
                ReadSystemAvailableKb(), SystemInfo.systemMemorySize);
        }

        private void WriteRow(string eventName, float fps, float cpu, long processRamKb,
            long allocatedBytes, long reservedBytes, long availableRamKb, int totalRamMb)
        {
            if (writer == null || closed)
                return;

            try
            {
                writer.Write(Escape(DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)) + ",");
                writer.Write(Escape(eventName) + ",");
                writer.Write(Escape(SceneManager.GetActiveScene().name) + ",");
                writer.Write(Number(fps) + "," + Number(cpu) + ",");
                writer.Write(Megabytes(processRamKb * 1024L) + ",");
                writer.Write(Megabytes(allocatedBytes) + "," + Megabytes(reservedBytes) + ",");
                writer.Write(Megabytes(availableRamKb * 1024L) + "," + totalRamMb.ToString(CultureInfo.InvariantCulture) + ",");
                writer.Write(Escape(SystemInfo.deviceModel) + "," + Escape(SystemInfo.graphicsDeviceName) + "," + Escape(SystemInfo.graphicsDeviceType.ToString()));
                writer.WriteLine();
                writer.Flush();
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[PavoRunTelemetry] Run log write failed: " + exception.Message);
                CloseRunLog("write_failed");
            }
        }

        private void CloseRunLog(string reason)
        {
            if (closed)
                return;
            closed = true;
            if (writer == null)
                return;
            try
            {
                writer.WriteLine(Escape(DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)) + "," + Escape(reason) + "," + Escape(SceneManager.GetActiveScene().name) + ",,,,,,,,,,");
                writer.Flush();
                writer.Dispose();
            }
            catch { }
            writer = null;
        }

        private static string Number(float value)
        {
            return value >= 0f && !float.IsNaN(value) && !float.IsInfinity(value)
                ? value.ToString("F2", CultureInfo.InvariantCulture)
                : string.Empty;
        }

        private static string Megabytes(long bytes)
        {
            return bytes >= 0 ? (bytes / 1048576f).ToString("F2", CultureInfo.InvariantCulture) : string.Empty;
        }

        private static string Escape(string value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;
            return "\"" + value.Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ") + "\"";
        }
}
