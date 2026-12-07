using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Beach
{
    /// <summary>
    /// QUY TẮC CỦA DỰ ÁN: mọi file dữ liệu / bộ hình mà game dùng phải nằm trong một Ô INSPECTOR trên hệ thống phụ trách nó
    /// (vd. Systems/Fishing → Fish Database). Không tải file theo đường dẫn, không tự tạo bản mặc định âm thầm.
    ///
    /// Slot = "ô số X trên hệ thống Y": code chỗ khác (album, cửa hàng…) đọc file qua đây → luôn là đúng file đang gán trong ô.
    ///  - Lúc Play: lấy hệ thống Y từ ô nối trên BeachGame, đọc ô của nó. Ô trống → lỗi đỏ ghi rõ ô nào (một lần), trả null.
    ///  - Lúc không Play (công cụ Editor dựng hình / prefab): đọc file ở đường dẫn mặc định cho công cụ dùng.
    /// Gán ô: kéo file vào Inspector, hoặc menu BienDao/Công cụ/Nối file dữ liệu + hình vào hệ thống (chỉ điền ô trống).
    /// </summary>
    public static class AssetLink
    {
        static readonly List<Action> clears = new List<Action>();
        static readonly HashSet<string> warned = new HashSet<string>();

        // Play không nạp lại code (Enter Play Mode Options) → xoá các giá trị nhớ từ lần trước / từ lúc Edit
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetAll() { foreach (var c in clears) c(); warned.Clear(); }

        /// Ô trống: báo một lần, ghi rõ chỗ cần gán.
        public static void Missing(string where)
        {
            if (warned.Add(where))
                Debug.LogError("[Beach] Ô " + where + " đang trống – kéo file vào ô đó trong Inspector, hoặc chạy BienDao/Công cụ/Nối file dữ liệu + hình vào hệ thống.");
        }

        public sealed class Slot<TOwner, T> where TOwner : Object where T : class
        {
            readonly Func<TOwner, T> read;
            readonly Func<T> editorDefault;
            readonly string where;
            T value;

            /// <param name="read">ô nào trên hệ thống</param>
            /// <param name="where">tên hiện trong lỗi, vd. "Systems/Fishing → Fish Database"</param>
            /// <param name="editorDefault">chỉ cho công cụ Editor (không Play)</param>
            public Slot(Func<TOwner, T> read, string where, Func<T> editorDefault)
            {
                this.read = read; this.where = where; this.editorDefault = editorDefault;
                clears.Add(() => value = null);
            }

            public T Value
            {
                get
                {
                    if (value != null) return value;
                    if (Application.isPlaying)
                    {
                        // hệ thống lấy từ ô nối trên BeachGame (không tìm kiếm trong scene)
                        var game = BeachGame.Current;
                        var owner = game != null ? game.SystemOf<TOwner>() : null;
                        if (owner == null) { Missing(where + (game == null ? " (scene chưa có BeachGame)" : " (ô hệ thống này trên BeachGame đang trống)")); return null; }
                        value = read(owner);
                        if (value == null) Missing(where);
                        return value;
                    }
                    return value = editorDefault != null ? editorDefault() : null;
                }
            }

            /// Hệ thống vừa đổi ô (kéo file khác vào lúc Play) → đọc lại.
            public void Refresh() => value = null;
        }

        /// File ở đường dẫn – CHỈ dùng cho công cụ Editor (không Play). Bản build luôn trả null.
        public static Func<T> EditorFile<T>(string path) where T : Object
        {
#if UNITY_EDITOR
            return () => UnityEditor.AssetDatabase.LoadAssetAtPath<T>(path);
#else
            return null;
#endif
        }
    }
}
