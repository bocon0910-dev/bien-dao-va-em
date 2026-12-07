using System.Globalization;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Beach
{
    /// <summary>
    /// Nơi lưu tiến trình người chơi (thay cho PlayerPrefs trực tiếp).
    ///
    /// Vì sao: trên WebGL, Unity lưu PlayerPrefs vào IndexedDB theo ĐƯỜNG DẪN trang (/idbfs/&lt;hash url&gt;). Mỗi lần up bản build
    /// mới lên itch.io, đường dẫn đổi → người chơi mất sạch tiến trình. SaveStore ghi vào localStorage của trình duyệt bằng khóa
    /// cố định "BienDaoEm/…" (không phụ thuộc đường dẫn bản build) – ghi ngay, không chờ đồng bộ – và vẫn ghi kèm PlayerPrefs
    /// làm bản dự phòng. Đọc: localStorage trước; chưa có thì lấy từ PlayerPrefs (save của bản cũ) rồi chép sang.
    /// Editor / app: dùng PlayerPrefs như cũ.
    /// </summary>
    public static class SaveStore
    {
        const string Prefix = "BienDaoEm/";

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern string BienDaoStoreGet(string key);
        [DllImport("__Internal")] static extern int BienDaoStoreSet(string key, string value);
        [DllImport("__Internal")] static extern void BienDaoStoreDelete(string key);
        [DllImport("__Internal")] static extern void BienDaoStorePersist();
        static bool persistAsked;

        static string WebGet(string key)
        {
            if (!persistAsked) { persistAsked = true; BienDaoStorePersist(); }      // xin trình duyệt đừng tự dọn dữ liệu
            return BienDaoStoreGet(Prefix + key);
        }
#endif

        public static bool HasKey(string key)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (WebGet(key) != null) return true;
#endif
            return PlayerPrefs.HasKey(key);
        }

        public static string GetString(string key, string def = "")
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            string v = WebGet(key);
            if (v != null) return v;
            if (PlayerPrefs.HasKey(key))                                   // save của bản build cũ: chép sang localStorage
            {
                v = PlayerPrefs.GetString(key, def);
                BienDaoStoreSet(Prefix + key, v);
                return v;
            }
            return def;
#else
            return PlayerPrefs.GetString(key, def);
#endif
        }

        public static void SetString(string key, string value)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            BienDaoStoreSet(Prefix + key, value);
#endif
            PlayerPrefs.SetString(key, value);
        }

        public static int GetInt(string key, int def = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            string v = WebGet(key);
            if (v != null && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)) return n;
            if (PlayerPrefs.HasKey(key))
            {
                n = PlayerPrefs.GetInt(key, def);
                BienDaoStoreSet(Prefix + key, n.ToString(CultureInfo.InvariantCulture));
                return n;
            }
            return def;
#else
            return PlayerPrefs.GetInt(key, def);
#endif
        }

        public static void SetInt(string key, int value)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            BienDaoStoreSet(Prefix + key, value.ToString(CultureInfo.InvariantCulture));
#endif
            PlayerPrefs.SetInt(key, value);
        }

        public static void DeleteKey(string key)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            BienDaoStoreDelete(Prefix + key);
#endif
            PlayerPrefs.DeleteKey(key);
        }

        /// Ghi xuống đĩa (PlayerPrefs). localStorage đã ghi ngay từ lúc Set.
        public static void Flush() => PlayerPrefs.Save();
    }
}
