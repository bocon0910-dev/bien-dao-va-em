using System;
using UnityEngine;
using UnityEngine.Audio;

namespace Beach
{
    /// <summary>
    /// THƯ VIỆN ÂM THANH (Assets/Data/Audio/AudioLibrary.asset) – mọi thông số âm thanh chỉnh ở đây, không cần sửa code:
    ///  - Nhạc nền: danh sách bài, độ to, mức nhỏ lại khi kéo cá, thời gian nối chéo.
    ///  - Hiệu ứng: mỗi Sfx một mục – các biến thể (file + độ to riêng từng file), độ to chung, cao độ, độ lệch cao độ ngẫu nhiên.
    ///    Thêm biến thể = kéo thêm file vào "Clips". Đổi tiếng = kéo file khác vào.
    ///  - Tiếng nền lặp (sóng bờ, biển khơi, gió băng, máy thuyền) + luật trộn môi trường (hải âu, mái chèo, trong thủy cung…).
    /// Độ to từng file đã được đo sẵn (K-weighting) để mọi tiếng cùng nhóm nghe đều nhau – chỉnh tai nghe thấy lệch thì sửa "Volume".
    /// Tạo / bổ sung mục còn thiếu: menu BienDao/Đưa vào scene/Âm thanh (thư viện + prefab).
    /// </summary>
    [CreateAssetMenu(fileName = "AudioLibrary", menuName = "BienDao/Thư viện âm thanh")]
    public class AudioLibrary : ScriptableObject
    {
        public const string ResourcePath = "Audio/AudioLibrary";

        /// Nhánh của bàn trộn mà một hiệu ứng đi vào.
        public enum Bus { Sfx, UI }

        [Header("Bàn trộn (Audio Mixer)")]
        [Tooltip("File bàn trộn (Assets/Data/Audio/GameMixer.mixer). Thanh âm lượng trong Cài đặt điều khiển các tham số MusicVol / SfxVol / AmbVol / UiVol của nó.")]
        public AudioMixer mixer;
        [Tooltip("Nhóm UI của bàn trộn – các hiệu ứng có Bus = UI được đưa vào đây (nguồn phát hiệu ứng mặc định đi vào nhóm Sfx, đặt ở ô Output của nguồn trong prefab GameAudio).")]
        public AudioMixerGroup uiGroup;
        [Tooltip("Nhóm Sfx của bàn trộn – hiệu ứng thường (Bus = Sfx).")]
        public AudioMixerGroup sfxGroup;
        [Tooltip("Snapshot bình thường (ngoài trời) – snapshot có dấu sao ★ trong cửa sổ Audio Mixer.")]
        public AudioMixerSnapshot normalSnapshot;
        [Tooltip("Snapshot trong nhà (thủy cung): tiếng ngoài trời bị bít (Lowpass) và nhỏ lại – chỉnh trong cửa sổ Audio Mixer.")]
        public AudioMixerSnapshot indoorSnapshot;
        [Tooltip("Giây chuyển từ snapshot này sang snapshot kia.")]
        [Min(0f)] public float snapshotFade = 0.6f;

        [Header("Nhạc nền")]
        [Tooltip("Các bài phát luân phiên (file đã chuẩn hoá -18 LUFS).")]
        public AudioClip[] tracks;
        [Tooltip("Độ to nhạc ở mức cài đặt mặc định. 0.5 ≈ -6 dB → nhạc ≈ -24 LUFS, nhỏ hơn hiệu ứng 6–8 dB (kiểu Stardew / Animal Crossing).")]
        [Range(0f, 1f)] public float musicVolume = 0.5f;
        [Tooltip("Hệ số nhạc khi đang kéo cá / cá cắn câu (0.5 = -6 dB) để nghe rõ tiếng dây.")]
        [Range(0f, 1f)] public float duckVolume = 0.5f;
        [Tooltip("Giây nối chéo khi hết bài / chuyển bài.")]
        [Min(0f)] public float trackCrossfade = 3f;

        [Header("Thanh âm lượng trong Cài đặt (mức 0 → 4, mức 3 là mặc định)")]
        [Tooltip("Hệ số cho từng mức: tắt · -14 dB · -7 dB · 0 dB · +4 dB.")]
        public float[] levelGains = { 0f, 0.2f, 0.447f, 1f, 1.585f };

        [Header("Hiệu ứng một phát")]
        [Tooltip("Số tiếng phát chồng cùng lúc tối đa (nguồn phát dùng xoay vòng).")]
        [Min(1)] public int voices = 12;
        public SfxEntry[] effects;

        [Header("Tiếng nền lặp (tự nối chéo cuối file – WebGL không lặp liền mạch file nén)")]
        public LoopSound shore = new LoopSound();
        public LoopSound sea = new LoopSound();
        public LoopSound wind = new LoopSound();
        public LoopSound motor = new LoopSound();
        [Tooltip("Giây để tiếng nền to / nhỏ dần khi đổi cảnh (lên thuyền, sang đảo…).")]
        [Min(0.01f)] public float ambienceFade = 2f;

        [Header("Trộn môi trường")]
        [Tooltip("Sóng vỗ bờ ở Đảo Băng (so với Đảo Dừa).")]
        [Range(0f, 1f)] public float shoreOnIce = 0.45f;
        [Tooltip("Tiếng biển khơi khi đi thuyền ở Đảo Băng.")]
        [Range(0f, 1f)] public float seaOnIce = 0.6f;
        [Tooltip("Độ to máy thuyền lúc đứng yên (lên tới 1 khi chạy hết tốc).")]
        [Range(0f, 1f)] public float motorIdle = 0.45f;
        [Tooltip("Cao độ máy lúc đứng yên → lúc hết tốc.")]
        public Vector2 motorPitch = new Vector2(0.8f, 1.25f);
        [Tooltip("Giây để máy thuyền đổi độ to.")]
        [Min(0.01f)] public float motorFade = 0.4f;
        [Tooltip("Khoảng giây giữa 2 lần nhịp chèo: chèo chậm → chèo nhanh.")]
        public Vector2 oarInterval = new Vector2(1.5f, 0.85f);
        [Tooltip("Hải âu kêu ngẫu nhiên mỗi (min, max) giây – chỉ Đảo Dừa, gần bờ.")]
        public Vector2 gullInterval = new Vector2(9f, 24f);

        [Serializable]
        public class SfxClip
        {
            public AudioClip clip;
            [Tooltip("Độ to riêng của file này (đã đo để nghe đều với các tiếng khác).")]
            [Range(0f, 1f)] public float volume = 0.5f;
        }

        [Serializable]
        public class SfxEntry
        {
            [HideInInspector] public string name;            // nhãn hiện trong danh sách Inspector
            public Sfx id;
            [Tooltip("Đi vào nhóm nào của bàn trộn: Sfx (tiếng trong game) hay UI (tiếng giao diện).")]
            public Bus bus = Bus.Sfx;
            [Tooltip("Các biến thể – mỗi lần phát chọn ngẫu nhiên, không lặp lại biến thể vừa phát.")]
            public SfxClip[] clips;
            [Tooltip("Hệ số độ to chung của cả mục (nhân với độ to riêng từng file).")]
            [Range(0f, 2f)] public float volume = 1f;
            [Tooltip("Cao độ cơ bản (1 = gốc).")]
            [Range(0.5f, 2f)] public float pitch = 1f;
            [Tooltip("Lệch cao độ ngẫu nhiên ± mỗi lần phát (0.05 = ±5%) – đỡ nghe 'máy móc' khi lặp lại.")]
            [Range(0f, 0.3f)] public float pitchVariation;
        }

        [Serializable]
        public class LoopSound
        {
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = 0.5f;
            [Tooltip("Giây nối chéo ở cuối file.")]
            [Min(0.05f)] public float crossfade = 3f;
        }

        public SfxEntry Find(Sfx id)
        {
            if (effects != null) foreach (var e in effects) if (e != null && e.id == id) return e;
            return null;
        }

        void OnValidate()
        {
            if (effects != null) foreach (var e in effects) if (e != null) e.name = e.id.ToString();
        }

    }
}
