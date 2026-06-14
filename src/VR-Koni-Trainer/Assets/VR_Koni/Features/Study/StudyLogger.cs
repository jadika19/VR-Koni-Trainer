using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace VR_Koni.Features.Study
{
    public enum StudyEventType
    {
        SessionStart,
        SessionEnd,
        NavigationEvent,
        OnboardingStep,
        UIInteraction
    }

    public static class StudyLogger
    {
        private static bool   _enabled;
        private static string _participantId;
        private static string _sessionId;
        private static long   _sessionStartMs;
        private static string _filePath;
        private static int    _seqNum;

        private static readonly object _lock = new object();

        public static bool IsEnabled => _enabled;

        public static void Enable(string participantId)
        {
#if UNITY_EDITOR
            if (!UnityEditor.EditorPrefs.GetBool("VRKoni.StudyLogger.Active", false)) return;
#else
            if (!System.Array.Exists(System.Environment.GetCommandLineArgs(), a => a == "--study-logging")) return;
#endif
            lock (_lock)
            {
                _enabled        = true;
                _participantId  = participantId;
                _sessionId      = Guid.NewGuid().ToString("N").Substring(0, 8);
                _sessionStartMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                _seqNum         = 0;

                string dir = Path.Combine(Application.persistentDataPath, "StudyLogs");
                Directory.CreateDirectory(dir);

                string ts = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
                _filePath = Path.Combine(dir, $"study_{participantId}_{ts}.csv");

                File.WriteAllText(_filePath,
                    "seq_num,activity,timestamp,participant_id,session_id,elapsed_ms,scene_name,details\n");
            }

            Application.quitting += OnApplicationQuitting;
            Log(StudyEventType.SessionStart, $"participant={participantId}");
            Debug.Log($"[StudyLogger] Logging started — participant={participantId}, file={_filePath}");
        }

        public static void Log(StudyEventType eventType, string details = "")
        {
            if (!_enabled) return;

            lock (_lock)
            {
                if (!_enabled) return;

                long   elapsed   = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - _sessionStartMs;
                string scene     = SceneManager.GetActiveScene().name;
                string timestamp = DateTime.UtcNow.ToString("o");

                string row = string.Format("{0},{1},{2},{3},{4},{5},{6},{7}\n",
                    _seqNum++,
                    eventType,
                    timestamp,
                    Escape(_participantId),
                    _sessionId,
                    elapsed,
                    Escape(scene),
                    Escape(details));

                File.AppendAllText(_filePath, row);
            }
        }

        public static void EndSession(string reason)
        {
            if (!_enabled) return;
            Log(StudyEventType.SessionEnd, $"reason={reason}");
            lock (_lock) { _enabled = false; }
            Application.quitting -= OnApplicationQuitting;
        }

        private static void OnApplicationQuitting() => EndSession("app_quit");

        private static string Escape(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            if (value.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0)
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            return value;
        }
    }
}
