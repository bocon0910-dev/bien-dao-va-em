using System;
using UnityEngine;
using Beach.UI;

namespace Beach
{
    public enum QuestKind { Welcome, Catch, Sell, RodUpgrade, CatchOnBoat, OwnBoat, Harpoon, Hunt, UnlockIce }

    /// <summary>
    /// Chuỗi nhiệm vụ (kiêm hướng dẫn chơi), làm lần lượt từng cái. DANH SÁCH nằm ở file Quest Database
    /// (Systems/Quests → Quest Database), mỗi nhiệm vụ một file trong Assets/Data/Quests. Ở đây chỉ là LUẬT: mỗi kiểu nhiệm vụ đếm gì.
    /// Nhiệm vụ kiểu "có thứ gì" (thuyền, lao, đảo, cấp cần) tự xong nếu đã có sẵn (bản lưu cũ);
    /// nhiệm vụ đếm (câu, bán, săn) đếm từ lúc nhận. Xong là tự nhận thưởng, nhiệm vụ mới hiện ngay.
    /// Lưu riêng (PlayerPrefs "BienDao.Quest.v1", ghi Mã nhiệm vụ đang làm); F9 xoá cả file lưu game lẫn nhiệm vụ.
    /// </summary>
    public static class Quests
    {
        /// Chuỗi nhiệm vụ đang dùng = danh sách trong Quest Database (Systems/Quests). Đọc lại mỗi lần Load().
        public static QuestDef[] All { get; private set; } = new QuestDef[0];
        /// Ô Quest Database trống → không lưu đè tiến độ của người chơi.
        static bool ready;

        /// Nhiệm vụ đang làm (All.Length = đã xong hết).
        public static int Index { get; private set; }
        /// Đếm của nhiệm vụ đang làm (câu / bán / săn được bao nhiêu kể từ lúc nhận).
        public static int Count { get; private set; }
        public static QuestDef Current => Index < All.Length ? All[Index] : null;
        public static bool AllDone => ready && Index >= All.Length;
        /// Tăng mỗi khi có gì đổi → thẻ nhiệm vụ vẽ lại.
        public static int Version { get; private set; }
        /// Đã nói lời kết (xong hết nhiệm vụ).
        public static bool FarewellSaid { get; private set; }

        /// Gọi khi một nhiệm vụ xong (thẻ nhiệm vụ hiện "Hoàn thành!" + thưởng).
        public static event Action<QuestDef> Completed;

        public static bool Is(QuestKind k) => Current != null && Current.Kind == k;

        /// Hướng dẫn con cá đầu tiên: cá nhỏ, kéo yếu và chậm.
        public static bool FirstFishTutorial => Is(QuestKind.Catch) && Count == 0 && GameSettings.Tutorial;

        // ---------------- tiến độ ----------------
        /// Tiến độ hiện tại / cần đạt của nhiệm vụ đang làm.
        public static int Have
        {
            get
            {
                var q = Current;
                if (q == null) return 0;
                switch (q.Kind)
                {
                    case QuestKind.RodUpgrade:
                        return Progress.OwnsPaidUpgradeRod ? 1 : 0;          // đã mua thêm ít nhất một cần
                    case QuestKind.OwnBoat: return Progress.OwnsBoat(q.Arg) ? 1 : 0;
                    case QuestKind.Harpoon: return Progress.HasHarpoon ? 1 : 0;
                    case QuestKind.UnlockIce: return Progress.IceUnlocked ? 1 : 0;
                    default: return Mathf.Min(q.Need, Count);
                }
            }
        }

        /// Giá phải trả cho nhiệm vụ mua (0 nếu không phải nhiệm vụ mua).
        public static int Cost
        {
            get
            {
                var q = Current;
                if (q == null) return 0;
                switch (q.Kind)
                {
                    case QuestKind.OwnBoat: return BoatTypes.All[q.Arg].Price;
                    case QuestKind.Harpoon: return Progress.HarpoonPrice;
                    case QuestKind.RodUpgrade: return Progress.Rods[1].Price;
                    case QuestKind.UnlockIce: return Progress.IceUnlockPrice;
                    default: return 0;
                }
            }
        }

        // ---------------- sự kiện từ game ----------------
        public static void OnCatch(bool onBoat)
        {
            if (Is(QuestKind.Catch) || (Is(QuestKind.CatchOnBoat) && onBoat)) Bump();
        }

        public static void OnSell(int fish)
        {
            if (fish > 0 && Is(QuestKind.Sell)) Bump();
        }

        public static void OnHunt()
        {
            if (Is(QuestKind.Hunt)) Bump();
        }

        /// Lời chào của thuyền trưởng đã xong → nhận nhiệm vụ đầu.
        public static void WelcomeDone()
        {
            if (Is(QuestKind.Welcome)) Complete();
        }

        public static void SayFarewell()
        {
            FarewellSaid = true;
            Save();
        }

        static void Bump()
        {
            Count++;
            Version++;
            Save();
            Check();
        }

        /// Kiểm tra nhiệm vụ đang làm đã đạt chưa (gọi mỗi khung) – kiểu "có thứ gì" tự xong luôn.
        public static void Check()
        {
            for (int guard = 0; guard < All.Length; guard++)
            {
                var q = Current;
                if (q == null || q.Kind == QuestKind.Welcome) return;
                if (Have < q.Need) return;
                Complete();
            }
        }

        static void Complete()
        {
            var q = Current;
            if (q == null) return;
            Index++;
            Count = 0;
            Version++;
            if (q.Reward > 0) Progress.AddMoney(q.Reward, false);   // tự lưu Progress; tiếng nhiệm vụ thay cho tiếng xu
            GameAudio.Play(Sfx.Quest);
            Save();
            Completed?.Invoke(q);
        }

        // ---------------- lưu / tải ----------------
        const string Key = "BienDao.Quest.v1";

        /// key = Mã nhiệm vụ đang làm · done = đã xong hết · index = số thứ tự (bản cũ chỉ có ô này).
        [Serializable] class SaveData { public int index, count; public bool farewell; public string key; public bool done; }

        public static void Save()
        {
            if (!ready) return;
            var q = Current;
            var d = new SaveData { index = Index, count = Count, farewell = FarewellSaid, key = q != null ? q.key : "", done = q == null };
            SaveStore.SetString(Key, JsonUtility.ToJson(d));
            SaveStore.Flush();
        }

        public static void Load()
        {
            Index = 0; Count = 0; FarewellSaid = false;
            var db = QuestDatabase.Load();
            ready = db != null;
            All = db != null ? db.chain.FindAll(q => q != null).ToArray() : new QuestDef[0];
            try
            {
                string json = SaveStore.GetString(Key, "");
                if (!string.IsNullOrEmpty(json))
                {
                    var d = JsonUtility.FromJson<SaveData>(json);
                    Index = FindIndex(db, d);
                    Count = Mathf.Max(0, d.count);
                    FarewellSaid = d.farewell;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Beach] Không đọc được nhiệm vụ, làm lại từ đầu: " + e.Message);
            }
            Version++;
        }

        /// Nhiệm vụ đang làm trong file lưu → vị trí trong chuỗi hiện tại.
        static int FindIndex(QuestDatabase db, SaveData d)
        {
            if (d.done) return All.Length;
            if (!string.IsNullOrEmpty(d.key))
            {
                for (int i = 0; i < All.Length; i++) if (All[i].key == d.key) return i;
                Debug.LogWarning("[Beach] Nhiệm vụ \"" + d.key + "\" trong file lưu không còn trong Quest Database – tiếp tục theo số thứ tự.");
                return Mathf.Clamp(d.index, 0, All.Length);
            }
            // bản lưu cũ: số thứ tự theo danh sách cũ → nhiệm vụ → vị trí trong chuỗi mới
            var legacy = db != null ? db.legacyOrder : null;
            if (legacy == null || legacy.Count == 0) return Mathf.Clamp(d.index, 0, All.Length);
            if (d.index >= legacy.Count) return All.Length;
            int at = Array.IndexOf(All, legacy[Mathf.Max(0, d.index)]);
            return at >= 0 ? at : Mathf.Clamp(d.index, 0, All.Length);
        }

        public static void ResetAll()
        {
            SaveStore.DeleteKey(Key);
            Load();
        }
    }
}
