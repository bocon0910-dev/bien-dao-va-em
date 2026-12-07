#if UNITY_EDITOR
namespace Beach
{
    /// Chỉ trong Editor: chép mọi lỗi / cảnh báo / log [BienDao] lúc Play ra Logs/biendao_console.txt (kèm stack trace)
    /// để đọc lại được ngoài Unity. Không có trong bản build.
    static class ConsoleFileLog
    {
        static string path;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init()
        {
            path = System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "Logs", "biendao_console.txt");
            try { System.IO.File.WriteAllText(path, "=== Play " + System.DateTime.Now + " ===\n"); } catch { }
            UnityEngine.Application.logMessageReceived -= OnLog;
            UnityEngine.Application.logMessageReceived += OnLog;
        }

        static void OnLog(string msg, string stack, UnityEngine.LogType type)
        {
            if (type == UnityEngine.LogType.Log && !msg.StartsWith("[BienDao]") && !msg.StartsWith("[Beach]") && !msg.StartsWith("[Audit]")) return;
            try { System.IO.File.AppendAllText(path, "[" + type + " f" + UnityEngine.Time.frameCount + "] " + msg + "\n" + (type == UnityEngine.LogType.Log ? "" : stack) + "\n"); } catch { }
        }
    }
}
#endif
