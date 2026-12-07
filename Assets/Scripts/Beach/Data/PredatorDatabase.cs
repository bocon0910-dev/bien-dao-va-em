using UnityEngine;

namespace Beach.Data
{
    /// <summary>
    /// Số liệu thú săn (cá mập, hải cẩu, Greenland, orca): máu, tốc độ, sát thương, số lượng, thời gian sinh.
    /// File mới tạo có sẵn đúng số cũ. Game đọc file này qua ô Systems/Sharks → Predator Database.
    /// Thứ tự loài: 0 Cá Mập Thường, 1 Đầu Búa, 2 Trắng Lớn, 3 Hải Cẩu Báo, 4 Greenland, 5 Cá Voi Sát Thủ.
    /// </summary>
    [CreateAssetMenu(fileName = "PredatorDatabase", menuName = "BienDao/Thú săn")]
    public class PredatorDatabase : ScriptableObject
    {
        [Header("Theo loài (6 ô: 0 Thường · 1 Đầu Búa · 2 Trắng Lớn · 3 Hải Cẩu · 4 Greenland · 5 Orca)")]
        [Tooltip("Số phát lao (chưa nâng cấp) để hạ từng loài. Máu = số phát × sát thương gốc.")]
        public int[] hitsToKill = { 8, 11, 14, 8, 14, 20 };
        [Tooltip("Sát thương gốc của một phát lao chưa nâng cấp (dùng tính máu).")]
        public float baseHarpoon = 12f;
        [Tooltip("Thú đang nghỉ (sau cú cắn) chịu sát thương gấp bấy nhiêu.")]
        public float restDamageMul = 2f;

        [Header("Biển băng – theo loài [hải cẩu, Greenland, orca]")]
        public float[] iceChase = { 66f, 48f, 70f };
        public float[] iceDash = { 110f, 0f, 135f };
        [Tooltip("Sát thương mỗi cú cắn.")]
        public float[] iceBite = { 40f, 60f, 120f };
        [Tooltip("Lực hất thuyền mỗi cú cắn.")]
        public float[] iceKnock = { 26f, 34f, 70f };
        [Tooltip("Theo vùng biển băng 0..2: số thú tối đa lúc yên ổn.")]
        public int[] iceCalm = { 1, 1, 1 };
        [Tooltip("Theo vùng biển băng 0..2: số thú tối đa lúc đang bị đuổi.")]
        public int[] icePack = { 2, 2, 2 };
        [Tooltip("Giây giữa hai lần sinh thú (min/max) và lần sinh đầu tiên khi vào vùng.")]
        public float iceSpawnMin = 38f, iceSpawnMax = 65f, iceFirstMin = 14f, iceFirstMax = 24f;
        [Tooltip("Đồng hồ sinh thêm chạy nhanh gấp bấy nhiêu khi đang bị đuổi.")]
        public float icePackRush = 1.4f;
        [Tooltip("Biển băng: cách bến bấy nhiêu mét trở ra mới có thú dữ.")]
        public float predatorFromPort = 480f;

        [Header("Đảo Dừa – theo vùng biển 0..3 (ô 0 = không có thú)")]
        [Tooltip("Số cá mập tối đa lượn quanh thuyền lúc yên ổn.")]
        public int[] maxCount = { 0, 1, 1, 2 };
        [Tooltip("Số cá mập tối đa khi đang bị đuổi.")]
        public int[] maxPack = { 0, 3, 4, 5 };
        public float[] chaseSpeed = { 0, 55, 64, 76 };
        [Tooltip("Sát thương mỗi cú cắn (thuyền chèo 2 phát, thuyền máy 5, tàu lớn 8).")]
        public float[] biteDamage = { 0, 50, 50, 50 };
        [Tooltip("Tốc độ cú lao – nhanh hơn mọi thuyền hiện có.")]
        public float[] dashSpeed = { 0, 100, 110, 120 };
        [Tooltip("Tỉ lệ loài theo vùng 0..3: x = Thường, y = Đầu Búa, z = Trắng Lớn (tổng ≈ 1).")]
        public Vector3[] kindOdds =
        {
            new Vector3(1f, 0f, 0f),
            new Vector3(0.85f, 0.15f, 0f),
            new Vector3(0.30f, 0.60f, 0.10f),
            new Vector3(0f, 0.35f, 0.65f),
        };

        [Header("Đảo Dừa – thời gian sinh (giây)")]
        public float spawnMin = 22f, spawnMax = 40f, firstSpawnMin = 5f, firstSpawnMax = 9f;
        [Tooltip("Đồng hồ sinh thêm chạy nhanh gấp bấy nhiêu khi đang bị đuổi / thuyền vừa bị cắn.")]
        public float packRush = 2.5f;
        [Tooltip("Giây yên ổn khi vừa ra vùng biển mới (không sinh thú).")]
        public float safeTime = 60f;

        [Header("Hành vi chung")]
        [Tooltip("Tốc độ lượn / bỏ đi / chỗ lượn trôi dần về phía thuyền.")]
        public float roamSpeed = 20f, leaveSpeed = 42f, curiousSpeed = 16f;
        [Tooltip("Cá mập Greenland lờ đờ: phải lướt sát qua mới bị để ý.")]
        public float greenlandNotice = 50f;

        // đọc qua ô Systems/Sharks → Predator Database (không tải ngầm theo đường dẫn)
        static readonly AssetLink.Slot<Sharks, PredatorDatabase> slot = new AssetLink.Slot<Sharks, PredatorDatabase>(
            o => o.PredatorDb, "Systems/Sharks → Predator Database", AssetLink.EditorFile<PredatorDatabase>("Assets/Data/PredatorDatabase.asset"));
        static PredatorDatabase empty;

        /// File đang gán ở Systems/Sharks → Predator Database. Ô trống → lỗi đỏ (một lần) + bộ số mặc định tạm để game không vỡ.
        public static PredatorDatabase Load()
        {
            var d = slot.Value;
            if (d != null) return d;
            return empty != null ? empty : empty = CreateInstance<PredatorDatabase>();
        }
    }
}
