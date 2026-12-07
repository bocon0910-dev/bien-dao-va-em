using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Build WebGL màn dọc (điện thoại, iPhone 14 Pro Max) để đăng lên itch.io:
///   Menu  BienDao → Build WebGL cho itch.io (bản test)   – mở sẵn Đảo Băng + 100.000 xu (define BIENDAO_TEST)
///   Menu  BienDao → Build WebGL cho itch.io (bản thật)
///   Batch: Unity.exe -batchmode -quit -projectPath . -executeMethod ItchBuild.BuildTestBatch
/// Kết quả: Builds/WebGL-itch/ (thư mục) + Builds/BienDaoEm-itch-webgl.zip (index.html nằm ngay gốc zip – itch.io yêu cầu)
/// và Builds/last-build.txt ghi kết quả.
///
/// Bấm menu: bật / tắt define BIENDAO_TEST cho WebGL trước → Unity biên dịch lại script (đổi giữa bản test / bản thật:
/// mất khoảng 1 phút) → TỰ CHỜ biên dịch xong (kể cả qua lần nạp lại script – nhớ yêu cầu bằng SessionState) rồi mới build.
/// Suốt lúc chờ có thanh tiến trình (bấm Cancel để huỷ); xong hiện hộp thông báo kết quả.
/// </summary>
[InitializeOnLoad]
public static class ItchBuild
{
    const string OutDir = "Builds/WebGL-itch";
    const string ZipPath = "Builds/BienDaoEm-itch-webgl.zip";
    const string LogPath = "Builds/last-build.txt";
    const string TestDefine = "BIENDAO_TEST";
    const string PendingKey = "ItchBuild.Pending";       // "test" / "release": đang chờ biên dịch xong để build

    static ItchBuild()
    {
        // sau khi Unity nạp lại script (do đổi define), tiếp tục chờ rồi build
        if (!string.IsNullOrEmpty(SessionState.GetString(PendingKey, "")))
            EditorApplication.update += WaitThenBuild;
    }

    [MenuItem("BienDao/Build WebGL cho itch.io (bản test)", priority = 1)]
    public static void BuildTest() => Request(true);

    [MenuItem("BienDao/Build WebGL cho itch.io (bản thật)", priority = 2)]
    public static void BuildRelease() => Request(false);

    public static void BuildTestBatch() { SetTestDefine(true); Build(true); }
    public static void BuildReleaseBatch() { SetTestDefine(false); Build(false); }

    static string Label(bool test) => test ? "bản test" : "bản thật";

    static void Request(bool test)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Build WebGL", "Đang ở Play mode – bấm Stop rồi build lại nhé.", "OK");
            return;
        }
        Directory.CreateDirectory("Builds");
        bool changed = SetTestDefine(test);
        File.WriteAllText(LogPath, "WAITING " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + (test ? " test" : " release")
                                   + (changed ? " (đổi define, chờ Unity biên dịch xong)" : "") + "\n");
        SessionState.SetString(PendingKey, test ? "test" : "release");
        EditorApplication.update -= WaitThenBuild;
        EditorApplication.update += WaitThenBuild;
        Debug.Log("[ItchBuild] " + (changed || EditorApplication.isCompiling
            ? "Đang chờ Unity biên dịch xong rồi tự build " + Label(test) + "…"
            : "Bắt đầu build " + Label(test) + "…"));
        if (changed)
            EditorUtility.DisplayProgressBar("Build WebGL – " + Label(test),
                "Bước 1/2: Unity biên dịch lại script (khoảng 1 phút)…", 0.05f);
    }

    static void WaitThenBuild()
    {
        string mode = SessionState.GetString(PendingKey, "");
        if (string.IsNullOrEmpty(mode))
        {
            EditorApplication.update -= WaitThenBuild;
            EditorUtility.ClearProgressBar();
            return;
        }
        bool test = mode == "test";
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            string step = EditorApplication.isPlayingOrWillChangePlaymode
                ? "Đang ở Play mode – bấm Stop để tiếp tục build…"
                : "Bước 1/2: Unity biên dịch lại script (khoảng 1 phút)…";
            if (EditorUtility.DisplayCancelableProgressBar("Build WebGL – " + Label(test), step, 0.15f))
            {
                // bấm Cancel: huỷ build đang chờ
                EditorApplication.update -= WaitThenBuild;
                SessionState.EraseString(PendingKey);
                EditorUtility.ClearProgressBar();
                File.WriteAllText(LogPath, "CANCELLED " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\n");
                Debug.Log("[ItchBuild] Đã huỷ build.");
            }
            return;
        }
        EditorApplication.update -= WaitThenBuild;
        SessionState.EraseString(PendingKey);
        EditorUtility.ClearProgressBar();
        Build(test);
    }

    /// Bật / tắt define bản test cho WebGL. Trả về true nếu có thay đổi (Unity sẽ biên dịch lại).
    static bool SetTestDefine(bool on)
    {
        var target = NamedBuildTarget.WebGL;
        PlayerSettings.GetScriptingDefineSymbols(target, out string[] defs);
        var list = defs.ToList();
        bool has = list.Contains(TestDefine);
        if (on == has) return false;
        if (on) list.Add(TestDefine); else list.Remove(TestDefine);
        PlayerSettings.SetScriptingDefineSymbols(target, list.ToArray());
        return true;
    }

    static void Build(bool test)
    {
        Directory.CreateDirectory("Builds");
        File.WriteAllText(LogPath, "BUILDING " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + (test ? " test" : " release") + "\n");

        // ---- cài đặt cho web điện thoại ----
        PlayerSettings.WebGL.template = "PROJECT:BienDaoMobile";
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;          // itch.io không gửi header Content-Encoding → tự giải nén trong trình duyệt
        PlayerSettings.WebGL.dataCaching = true;                    // lần mở sau không phải tải lại
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.HighPerformance;
        PlayerSettings.WebGL.nameFilesAsHashes = false;
        PlayerSettings.defaultWebScreenWidth = 430;                 // iPhone 14 Pro Max (điểm CSS) – khung nhúng gợi ý trên itch
        PlayerSettings.defaultWebScreenHeight = 932;
        PlayerSettings.runInBackground = false;
        // nhẹ hơn: lược bỏ code không dùng (các gói AI, Visual Scripting, Timeline… game không dùng tới) + tối ưu theo dung lượng
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Medium);
        PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSize);
        PlayerSettings.stripEngineCode = true;

        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0) scenes = new[] { "Assets/Scenes/Beach.unity" };
        if (Directory.Exists(OutDir)) Directory.Delete(OutDir, true);

        var opt = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = OutDir,
            target = BuildTarget.WebGL,
            targetGroup = BuildTargetGroup.WebGL,
            options = BuildOptions.None,
        };

        var report = BuildPipeline.BuildPlayer(opt);      // Unity tự hiện thanh tiến trình của bước build (bước 2/2)
        var sum = report.summary;
        if (sum.result != BuildResult.Succeeded)
        {
            string err = "FAILED " + sum.result + " errors=" + sum.totalErrors;
            foreach (var step in report.steps)
                foreach (var m in step.messages)
                    if (m.type == LogType.Error || m.type == LogType.Exception) err += "\n" + m.content;
            if (EditorApplication.isCompiling) err += "\n(Unity đang biên dịch script – đợi xong rồi bấm build lại)";
            File.WriteAllText(LogPath, err);
            Debug.LogError("[ItchBuild] " + err);
            if (Application.isBatchMode) { EditorApplication.Exit(1); return; }
            string shortErr = err.Length > 600 ? err.Substring(0, 600) + "…" : err;
            EditorUtility.DisplayDialog("Build WebGL thất bại", shortErr + "\n\nChi tiết trong Console và Builds/last-build.txt.", "OK");
            return;
        }

        if (File.Exists(ZipPath)) File.Delete(ZipPath);
        ZipFile.CreateFromDirectory(OutDir, ZipPath, System.IO.Compression.CompressionLevel.Optimal, false);
        long zipBytes = new FileInfo(ZipPath).Length;
        string mb = (zipBytes / 1048576f).ToString("0.0");
        string ok = "OK " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + (test ? " test" : " release")
                    + "\nzip=" + Path.GetFullPath(ZipPath) + "\nzipMB=" + mb
                    + "\nbuildSeconds=" + sum.totalTime.TotalSeconds.ToString("0");
        File.WriteAllText(LogPath, ok);
        Debug.Log("[ItchBuild] " + ok);
        if (Application.isBatchMode) return;
        EditorUtility.DisplayDialog("Build WebGL xong – " + Label(test),
            "File zip " + mb + " MB:\n" + Path.GetFullPath(ZipPath) + "\n\nTải file này lên itch.io (Upload files → This file will be played in the browser).",
            "Mở thư mục");
        EditorUtility.RevealInFinder(ZipPath);
    }
}
