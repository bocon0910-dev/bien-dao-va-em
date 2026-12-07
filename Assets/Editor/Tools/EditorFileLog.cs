using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Chỉ trong Editor, ngoài Play: chép kết quả các menu BienDao + mọi lỗi / cảnh báo ra Logs/biendao_editor.txt
/// (giữ tối đa ~200 KB, cũ thì cắt bớt) để kiểm tra lại được ngoài Unity – ví dụ menu nào đã chạy, chạy có lỗi không.
/// Lúc Play thì Beach.ConsoleFileLog ghi riêng vào Logs/biendao_console.txt.
/// Chỉ ghi dòng [BienDao]/[Beach] và Warning/Error/Exception – không ghi log hệ thống khác.
/// </summary>
[InitializeOnLoad]
static class EditorFileLog
{
    const long MaxBytes = 200 * 1024;
    static readonly string Path = System.IO.Path.Combine(Directory.GetCurrentDirectory(), "Logs", "biendao_editor.txt");

    static EditorFileLog()
    {
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
        Trim();
        Write("=== Editor nạp lại script " + DateTime.Now.ToString("HH:mm:ss") + " ===");
    }

    static void OnLog(string msg, string stack, LogType type)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;          // lúc Play: ConsoleFileLog lo
        bool ours = msg.StartsWith("[BienDao]") || msg.StartsWith("[Beach]");
        if (type == LogType.Log && !ours) return;
        Write("[" + DateTime.Now.ToString("HH:mm:ss") + " " + type + "] " + msg + (type == LogType.Log || type == LogType.Warning ? "" : "\n" + stack));
    }

    static void Write(string line)
    {
        try { File.AppendAllText(Path, line + "\n"); } catch { }
    }

    static void Trim()
    {
        try
        {
            var fi = new FileInfo(Path);
            if (!fi.Exists || fi.Length <= MaxBytes) return;
            string all = File.ReadAllText(Path);
            File.WriteAllText(Path, all.Substring(all.Length - (int)(MaxBytes / 2)));
        }
        catch { }
    }
}
