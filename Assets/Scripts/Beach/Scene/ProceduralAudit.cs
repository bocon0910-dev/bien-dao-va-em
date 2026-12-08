using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Beach
{
    /// <summary>
    /// KIỂM TRA KHUNG (chỉ trong Editor, lúc Play; bản build bỏ hẳn nhờ [Conditional]).
    /// Mỗi khi game còn TẠO OBJECT hay VẼ HÌNH bằng code lúc chạy (UiKit.NewSr / Surface, PixelCanvas.ToSprite…),
    /// ghi một dòng "[Audit] …" vào Console (và Logs/biendao_console.txt) – mỗi chỗ gọi chỉ ghi 1 lần.
    /// Mục tiêu khi hoàn thiện: chơi hết một vòng mà không còn dòng [Audit] nào.
    /// Tắt: bỏ tick "Kiểm tra vật dựng bằng code" trong menu BienDao/Công cụ.
    /// </summary>
    public static class ProceduralAudit
    {
        public const string PrefKey = "BienDao.ProceduralAudit";
        static readonly HashSet<string> seen = new HashSet<string>();
#pragma warning disable 0414   // chỉ đọc trong Editor (#if UNITY_EDITOR) → bản build báo "không dùng" là bình thường
        static int frame = -1, tracesThisFrame;
#pragma warning restore 0414
        const int MaxTracesPerFrame = 40;          // chặn giật khi code cũ vẽ lại liên tục mỗi khung hình

        // các lớp "công cụ vẽ" – bỏ qua để tìm ra HỆ THỐNG thật sự đã gọi
        static bool IsHelper(string type) =>
            type == nameof(ProceduralAudit) || type == "UiKit" || type == "Surface" || type == "PixelCanvas" || type == "PixelFont"
            || type == "SpriteAtlas" || type.StartsWith("BeachArt") || type.EndsWith("Art");

        [Conditional("UNITY_EDITOR")]
        public static void Note(string what)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying || !UnityEditor.EditorPrefs.GetBool(PrefKey, true)) return;
            if (Time.frameCount != frame) { frame = Time.frameCount; tracesThisFrame = 0; }
            if (++tracesThisFrame > MaxTracesPerFrame) return;
            string caller = Caller();
            if (!seen.Add(caller + "|" + what)) return;
            Debug.Log("[Audit] dựng bằng code lúc chạy: " + caller + " → " + what);
#endif
        }

        static string Caller()
        {
            var st = new StackTrace(2, false);
            for (int i = 0; i < st.FrameCount; i++)
            {
                var m = st.GetFrame(i).GetMethod();
                if (m == null || m.DeclaringType == null) continue;
                var t = m.DeclaringType;
                string method = m.Name;
                // lambda / coroutine: "<BuildSkeleton>d__5" lồng trong SeaWonders → SeaWonders.BuildSkeleton
                while (t.Name.StartsWith("<") && t.DeclaringType != null)
                {
                    int close = t.Name.IndexOf('>');
                    if (close > 1) method = t.Name.Substring(1, close - 1);
                    t = t.DeclaringType;
                }
                if (method.StartsWith("<")) { int c = method.IndexOf('>'); if (c > 1) method = method.Substring(1, c - 1); }
                if (IsHelper(t.Name)) continue;
                return t.Name + "." + method;
            }
            return "?";
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { seen.Clear(); frame = -1; }
    }
}
