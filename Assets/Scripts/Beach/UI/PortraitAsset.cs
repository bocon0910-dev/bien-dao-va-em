using UnityEngine;

namespace Beach.UI
{
    /// Chân dung NPC trong hộp thoại (30×30, PNG đã bake): mỗi NPC có khung thường (idle) và khung đang nói (talking).
    /// Asset: Assets/Resources/UI/Portraits.asset – thêm NPC mới bằng cách thêm một dòng vào danh sách (id dùng trong QuestUI.Talk).
    public class PortraitAsset : ScriptableObject
    {
        [System.Serializable]
        public class Entry
        {
            [Tooltip("Mã NPC, vd. captain, khai.")] public string id;
            public Sprite idle;
            public Sprite talking;
        }

        public Entry[] entries = new Entry[0];

        static PortraitAsset inst;
        static bool tried;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { inst = null; tried = false; }

        /// Nạp lười (không gọi từ field initializer).
        public static PortraitAsset Instance
        {
            get
            {
                if (inst == null && !tried) { tried = true; inst = Resources.Load<PortraitAsset>("UI/Portraits"); }
                return inst;
            }
        }

        public Entry Find(string id)
        {
            if (entries == null) return null;
            foreach (var e in entries) if (e != null && e.id == id) return e;
            return null;
        }

        /// Chân dung của NPC `id` (null nếu chưa có asset / chưa có NPC đó).
        public static Sprite Get(string id, bool talking)
        {
            var a = Instance;
            var e = a != null ? a.Find(id) : null;
            if (e == null) return null;
            return talking && e.talking != null ? e.talking : e.idle;
        }
    }
}
