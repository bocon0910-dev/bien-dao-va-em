using System;
using UnityEngine;

namespace Beach.Fishing
{
    /// Thông số trận kéo cá cho MỘT độ hiếm.
    [Serializable]
    public class RarityFight
    {
        [Tooltip("Chỉ để đặt tên dòng trong Inspector.")]
        public string name;

        [Header("Vùng xanh")]
        [Tooltip("Bề rộng vùng xanh (tỉ lệ thanh, 1 = cả thanh).")]
        [Range(0.05f, 0.6f)] public float greenWidth = 0.3f;
        [Tooltip("Tốc độ lượn tối đa của vùng xanh (thanh / giây).")]
        [Range(0f, 1f)] public float greenSpeed = 0.15f;
        [Tooltip("Cứ khoảng chừng này giây (±40%) vùng xanh chọn chỗ đến mới.")]
        [Range(0.2f, 5f)] public float greenRetarget = 2f;
        [Tooltip("Xác suất một lần đổi hướng là 'phóng vọt' (nhanh × Dart Mul).")]
        [Range(0f, 1f)] public float greenDart = 0f;

        [Header("Thời gian")]
        [Tooltip("Thời gian giữ trong vùng xanh để kéo được cá (giây, chơi khéo).")]
        [Range(1f, 20f)] public float holdSeconds = 6f;
        [Tooltip("Ở ngoài vùng xanh liền chừng này giây (tính từ giữa thanh thời gian) thì cá sổng.")]
        [Range(0.5f, 10f)] public float escapeSeconds = 4.5f;
        [Tooltip("Bật: ra ngoài vùng xanh thì thanh thời gian tụt đều, nhanh bằng tốc độ đầy lúc cá ngủ (thay cho Escape Seconds).")]
        public bool sleepRateDrain;
        [Tooltip("Lúc cá mệt: giữ trong vùng xanh thì thanh thời gian chạy nhanh gấp chừng này.")]
        [Range(1f, 3f)] public float tiredFill = 1f;

        [Header("Cú giật")]
        [Tooltip("Góc vạch trắng bị hất lùi mỗi cú (độ) – cần đúng vùng, cá cỡ trung bình.")]
        [Range(0f, 40f)] public float jerkDeg = 14f;
        [Tooltip("Số cú liền trong một lượt giằng: ít nhất.")]
        [Range(1, 4)] public int burstMin = 1;
        [Tooltip("Số cú liền trong một lượt giằng: nhiều nhất.")]
        [Range(1, 4)] public int burstMax = 1;
        [Tooltip("Xác suất lượt giằng ra số cú NHIỀU NHẤT (còn lại ra ít nhất).")]
        [Range(0f, 1f)] public float burstMaxChance = 0f;

        [Header("Cơn điên → mệt")]
        [Tooltip("Số lượt giằng của cơn điên ĐẦU TIÊN (ngẫu nhiên trong khoảng, tính cả hai đầu).")]
        public Vector2Int firstWaveBursts = new Vector2Int(2, 3);
        [Tooltip("Số lượt giằng của các cơn điên SAU (ngẫu nhiên trong khoảng, tính cả hai đầu).")]
        public Vector2Int laterWaveBursts = new Vector2Int(2, 3);
        [Tooltip("Hệ số độ mạnh cú giật ở cơn điên đầu.")]
        [Range(0f, 3f)] public float firstWaveMul = 1f;
        [Tooltip("Mỗi cơn điên sau, cú giật còn chừng này lần cơn trước (0,8 = yếu đi 20%).")]
        [Range(0f, 1f)] public float waveFade = 0.8f;
        [Tooltip("Nghỉ giữa hai lượt giằng trong cơn điên (giây): ít nhất / nhiều nhất.")]
        public Vector2 rageGap = new Vector2(0.8f, 1.4f);

        public int RollBurst() => UnityEngine.Random.value < burstMaxChance ? burstMax : burstMin;
        public int RollWaveBursts(int wave)
        {
            var r = wave == 0 ? firstWaveBursts : laterWaveBursts;
            return UnityEngine.Random.Range(r.x, r.y + 1);
        }
    }

    /// Toàn bộ thông số trận kéo cá – file dữ liệu chỉnh trong Inspector (Assets/Resources/Data/FightTuning.asset).
    /// Chỉnh cả lúc đang Play: game đọc lại mỗi khung hình.
    [CreateAssetMenu(fileName = "FightTuning", menuName = "BienDao/Fight Tuning")]
    public class FightTuning : ScriptableObject
    {
        [Header("Theo độ hiếm: Thường · Khá hiếm · Hiếm · Cực hiếm · Huyền thoại")]
        public RarityFight[] rarity = Defaults();

        [Header("Cung & cú giật")]
        [Tooltip("Cả cung của thanh kéo (độ).")]
        public float arcDeg = 84f;
        [Tooltip("Cú giật mạnh nhất (độ).")]
        [Range(0f, 84f)] public float maxJerkDeg = 35f;
        [Tooltip("Kiểu giữ tay: cú giật còn chừng này so với kiểu bấm cũ.")]
        [Range(0f, 2f)] public float holdJerkMul = 0.7f;
        [Tooltip("Cú giật tắt nhanh cỡ nào (lớn = giật phăng rồi dừng ngay).")]
        public float knockDamp = 25f;
        [Tooltip("Con cá hướng dẫn: mỗi cú giật (độ).")]
        public float tutorialJerkDeg = 6f;

        [Header("Sức cần so với cá")]
        [Tooltip("Sức cần đúng vùng = hệ số này × sức con Huyền thoại mạnh nhất vùng.")]
        public float zoneRodK = 2.8f;
        [Tooltip("Cần mạnh hơn: cú giật nhẹ đi, thấp nhất còn chừng này lần.")]
        public float minRodScale = 0.35f;
        [Tooltip("Cần yếu hơn: cú giật mạnh lên, cao nhất chừng này lần.")]
        public float maxRodScale = 2f;

        [Header("Lượt giằng mở màn (mọi con cá)")]
        [Range(1, 4)] public int openingJerks = 2;
        [Tooltip("Cú đầu của trận mạnh gấp chừng này (vẫn không quá Max Jerk Deg).")]
        public float openingKnockMul = 2.16f;
        [Tooltip("Cú thứ hai của lượt mở màn = tỉ lệ này × cú đầu.")]
        [Range(0f, 1f)] public float openingSecondShare = 0.8f;

        [Header("Cục đỏ (báo cú giật)")]
        [Tooltip("Tốc độ cục đỏ chạy tới vạch trắng (thanh / giây) – như nhau cả hai chiều.")]
        [Range(0.1f, 3f)] public float bulgeSpeed = 0.75f;
        [Tooltip("Khoảng cách giữa các cục nối đuôi (tính bằng giây chạy): ít nhất / nhiều nhất.")]
        public Vector2 bulgeGapSeconds = new Vector2(0.28f, 0.42f);

        [Header("Vùng xanh – tâm trạng cá")]
        [Tooltip("'Phóng vọt' nhanh gấp chừng này.")]
        public float dartMul = 2.5f;
        [Tooltip("Hệ số lượn lúc cá đang điên.")]
        public float rageSwim = 1f;
        [Tooltip("Hệ số lượn lúc cá mệt (trôi chậm về giữa thanh).")]
        public float tiredSwim = 0.35f;
        [Tooltip("Lúc cá mệt, vùng xanh đung đưa ± chừng này (tỉ lệ thanh).")]
        public float tiredWobble = 0.02f;
        [Tooltip("Tốc độ lượn theo số lần đã ngủ: [chưa ngủ, sau 1 lần, sau 2 lần trở đi].")]
        public float[] swimByWave = { 1f, 0.5f, 0.12f };
        [Tooltip("Phạm vi lượn quanh giữa thanh theo số lần đã ngủ (1 = cả thanh).")]
        public float[] rangeByWave = { 1f, 0.45f, 0.08f };
        [Tooltip("Cá mệt bao lâu (giây): ít nhất / nhiều nhất.")]
        public Vector2 tiredSeconds = new Vector2(3f, 4f);
        [Tooltip("Hết mệt bao lâu thì cơn điên mới bắt đầu (giây).")]
        public float wakeDelay = 0.6f;

        [Header("Vạch trắng (tay người chơi)")]
        [Tooltip("Giữ tay: vạch tăng tốc sang phải (thanh / giây²).")]
        public float holdAccel = 1.4f;
        [Tooltip("Thả tay: vạch trôi về trái (thanh / giây²).")]
        public float releaseGravity = 1.4f;
        [Tooltip("Lực cản vạch (lớn = dừng nhanh).")]
        public float markerDrag = 2.2f;
        [Tooltip("Mỗi cú chạm đẩy vạch sang phải chừng này (tỉ lệ thanh).")]
        public float tapPush = 0.1f;

        [Header("Chuỗi giữ liền")]
        [Tooltip("Giữ liền trong vùng xanh: thanh thời gian nhanh thêm tối đa chừng này (0,5 = ×1,5).")]
        public float streakBonus = 0.5f;
        [Tooltip("Giữ liền bao nhiêu giây thì đạt tối đa.")]
        public float streakFull = 1f;

        static RarityFight[] Defaults() => new[]
        {
            new RarityFight { name = "Thường", greenWidth = 0.32f, greenSpeed = 0.13f, greenRetarget = 2.2f, greenDart = 0f,
                holdSeconds = 6f, escapeSeconds = 4.5f, jerkDeg = 14f, burstMin = 1, burstMax = 1, burstMaxChance = 0f,
                firstWaveBursts = new Vector2Int(2, 3), laterWaveBursts = new Vector2Int(2, 3), firstWaveMul = 1f, waveFade = 0.8f,
                rageGap = new Vector2(0.8f, 1.4f), sleepRateDrain = false, tiredFill = 1f },
            new RarityFight { name = "Khá hiếm", greenWidth = 0.28f, greenSpeed = 0.17f, greenRetarget = 1.9f, greenDart = 0.08f,
                holdSeconds = 7f, escapeSeconds = 4.2f, jerkDeg = 14f, burstMin = 1, burstMax = 1, burstMaxChance = 0f,
                firstWaveBursts = new Vector2Int(2, 3), laterWaveBursts = new Vector2Int(2, 3), firstWaveMul = 1f, waveFade = 0.8f,
                rageGap = new Vector2(0.8f, 1.4f), sleepRateDrain = false, tiredFill = 1f },
            new RarityFight { name = "Hiếm", greenWidth = 0.24f, greenSpeed = 0.22f, greenRetarget = 1.6f, greenDart = 0.12f,
                holdSeconds = 8f, escapeSeconds = 3.9f, jerkDeg = 14f, burstMin = 1, burstMax = 2, burstMaxChance = 0.6f,
                firstWaveBursts = new Vector2Int(3, 3), laterWaveBursts = new Vector2Int(3, 3), firstWaveMul = 1f, waveFade = 0.8f,
                rageGap = new Vector2(0.8f, 1.4f), sleepRateDrain = false, tiredFill = 1.5f },
            new RarityFight { name = "Cực hiếm", greenWidth = 0.19f, greenSpeed = 0.27f, greenRetarget = 1.3f, greenDart = 0.2f,
                holdSeconds = 7.5f, escapeSeconds = 3.5f, jerkDeg = 18f, burstMin = 2, burstMax = 3, burstMaxChance = 0.75f,
                firstWaveBursts = new Vector2Int(6, 7), laterWaveBursts = new Vector2Int(4, 5), firstWaveMul = 1f, waveFade = 0.6f,
                rageGap = new Vector2(0.5f, 0.9f), sleepRateDrain = true, tiredFill = 1.5f },
            new RarityFight { name = "Huyền thoại", greenWidth = 0.19f, greenSpeed = 0.34f, greenRetarget = 1.1f, greenDart = 0.28f,
                holdSeconds = 8.5f, escapeSeconds = 3.2f, jerkDeg = 22f, burstMin = 2, burstMax = 3, burstMaxChance = 0.4f,
                firstWaveBursts = new Vector2Int(6, 7), laterWaveBursts = new Vector2Int(4, 5), firstWaveMul = 1f, waveFade = 0.6f,
                rageGap = new Vector2(0.5f, 0.9f), sleepRateDrain = true, tiredFill = 1.5f },
        };

        public RarityFight For(Rarity r) => rarity[Mathf.Clamp((int)r, 0, rarity.Length - 1)];
        public RarityFight For(int r) => rarity[Mathf.Clamp(r, 0, rarity.Length - 1)];

        void OnValidate()
        {
            if (rarity == null || rarity.Length != 5) rarity = Defaults();
        }
    }
}
