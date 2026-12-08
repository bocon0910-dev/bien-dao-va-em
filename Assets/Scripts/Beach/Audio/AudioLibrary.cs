using System;
using UnityEngine;
using UnityEngine.Audio;

namespace Beach
{
    /// <summary>
    /// THƯ VIỆN ÂM THANH (Assets/Data/Audio/AudioLibrary.asset) – chỉ là bảng nối, KHÔNG chứa thông số trộn:
    ///  - Độ to / cao độ / biến thể / chống lặp của từng tiếng: trong Audio Random Container (Assets/Data/Audio/Containers).
    ///  - Mức nhóm, hạ nhạc khi kéo cá (Duck Volume + Send), tiếng nền theo nơi đứng: trong Audio Mixer (GameMixer) và các Snapshot.
    ///  - Tiếng nền (sóng, biển, gió) và hải âu: AudioSource đặt sẵn trong scene Beach / Ice.
    /// Ở đây còn: danh sách bài nhạc, tiếng nào → container nào → nhóm Mixer nào, Snapshot cho từng nơi,
    /// các mức của thanh âm lượng và thông số máy thuyền / mái chèo (đổi theo tốc độ thuyền – Mixer không tự biết).
    /// </summary>
    [CreateAssetMenu(fileName = "AudioLibrary", menuName = "BienDao/Thư viện âm thanh")]
    public class AudioLibrary : ScriptableObject
    {
        [Header("Bàn trộn (Audio Mixer)")]
        [Tooltip("File bàn trộn (Assets/Data/Audio/GameMixer.mixer). Thanh âm lượng trong Cài đặt điều khiển các tham số MusicVol / SfxVol / AmbVol / UiVol.")]
        public AudioMixer mixer;
        [Tooltip("Snapshot khi đứng trên bờ (ngoài trời).")]
        public AudioMixerSnapshot onShoreSnapshot;
        [Tooltip("Snapshot khi đang đi thuyền.")]
        public AudioMixerSnapshot atSeaSnapshot;
        [Tooltip("Snapshot khi ở trong thủy cung.")]
        public AudioMixerSnapshot indoorSnapshot;
        [Tooltip("Giây chuyển từ snapshot này sang snapshot kia (kiểu đường cong chỉnh trong cửa sổ Audio Mixer).")]
        [Min(0f)] public float snapshotFade = 1.5f;

        [Header("Nhạc nền (đi vào nhóm 'Bai nhac' – đặt ở Output của Music A / Music B trong prefab GameAudio)")]
        [Tooltip("Các bài phát luân phiên (file đã chuẩn hoá -18 LUFS).")]
        public AudioClip[] tracks;
        [Tooltip("Giây nối chéo khi hết bài / chuyển bài.")]
        [Min(0f)] public float trackCrossfade = 3f;

        [Header("Thanh âm lượng trong Cài đặt (mức 0 → 4, mức 3 là mặc định)")]
        [Tooltip("Hệ số cho từng mức: tắt · -14 dB · -7 dB · 0 dB · +4 dB.")]
        public float[] levelGains = { 0f, 0.2f, 0.447f, 1f, 1.585f };

        [Header("Hiệu ứng: tiếng → Audio Random Container → nhóm Mixer")]
        public SfxEntry[] effects;

        [Header("Máy thuyền và mái chèo (đổi theo tốc độ thuyền)")]
        public AudioClip motorClip;
        [Range(0f, 1f)] public float motorVolume = 0.52f;
        [Tooltip("Độ to máy thuyền lúc đứng yên (so với lúc chạy hết tốc).")]
        [Range(0f, 1f)] public float motorIdle = 0.45f;
        [Tooltip("Cao độ máy lúc đứng yên → lúc hết tốc.")]
        public Vector2 motorPitch = new Vector2(0.8f, 1.25f);
        [Tooltip("Giây để máy thuyền đổi độ to.")]
        [Min(0.01f)] public float motorFade = 0.4f;
        [Tooltip("Khoảng giây giữa 2 lần nhịp chèo: chèo chậm → chèo nhanh.")]
        public Vector2 oarInterval = new Vector2(1.5f, 0.85f);

        [Serializable]
        public class SfxEntry
        {
            [HideInInspector] public string name;            // nhãn hiện trong danh sách Inspector
            public Sfx id;
            [Tooltip("Audio Random Container của tiếng này (độ to, cao độ, biến thể chỉnh trong container).")]
            public AudioResource sound;
            [Tooltip("Nhóm Mixer: Sfx, UI, hoặc 'Cau ca' (tiếng trong trận kéo cá – làm nhạc tự hạ qua Duck Volume).")]
            public AudioMixerGroup output;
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
