using UnityEngine;
using UnityEngine.Audio;
using Beach.UI;

namespace Beach
{
    /// Các hiệu ứng âm thanh một phát.
    public enum Sfx
    {
        Cast, Plop, Nibble, Bite, Reel, Jerk, SplashSmall, SplashBig, Catch, CatchRare, Escape,
        UiClick, UiOpen, UiClose, Coin, Purchase, Quest,
        Oar, HarpoonThrow, HarpoonHit, BoatHit,
        StepSand, StepWood, StepSnow, Gull,
        ChestOpen, Breath,
    }

    /// <summary>
    /// Bộ phát âm thanh của game (prefab Assets/Prefabs/Audio/GameAudio, sống xuyên các lần chuyển đảo).
    /// Phần TRỘN ÂM không nằm ở đây:
    ///  - Độ to / cao độ / biến thể từng tiếng: Audio Random Container (Assets/Data/Audio/Containers).
    ///  - Mức các nhóm, nhạc tự hạ khi kéo cá (Duck Volume), tiếng nền theo nơi đứng: Audio Mixer GameMixer + Snapshot.
    ///  - Tiếng sóng, biển, gió, hải âu: AudioSource đặt sẵn trong scene Beach / Ice.
    /// Script này chỉ làm những việc Mixer không tự biết:
    ///  - Play(Sfx): các script gameplay gọi khi sự kiện xảy ra.
    ///  - Trình phát nhạc (chuyển bài, nối chéo, tua, tạm dừng) và hai thanh âm lượng trong Cài đặt (tham số Exposed).
    ///  - Chọn Snapshot theo nơi người chơi đang ở (trên bờ / trên thuyền / trong thủy cung).
    ///  - Máy thuyền và nhịp mái chèo theo tốc độ thuyền.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class GameAudio : MonoBehaviour
    {
        static GameAudio inst;
        public static GameAudio Instance => inst;

        [Tooltip("Thư viện âm thanh (AudioLibrary.asset). Bắt buộc – trống thì không có tiếng và báo lỗi.")]
        [SerializeField] AudioLibrary library;

        // ---------------- cài đặt người chơi ----------------
        const string KeyMusic = "BienDao.MusicVol", KeySfx = "BienDao.SfxVol", KeyTrack = "BienDao.Track", KeyPaused = "BienDao.MusicPaused";
        public const int Levels = 5;                     // 0 tắt · 1 · 2 · 3 mặc định · 4 to
        public static int MusicLevel { get; private set; } = 3;
        public static int SfxLevel { get; private set; } = 3;
        static int musicBeforeMute = 3, sfxBeforeMute = 3;
        float LevelGain(int l) => lib.levelGains != null && l < lib.levelGains.Length ? lib.levelGains[l] : (l == 0 ? 0f : 1f);
        AudioLibrary lib;

        // ---------------- nguồn phát (AudioSource đặt sẵn trong prefab, không tạo lúc chạy) ----------------
        [Header("Nguồn phát (đặt sẵn trong prefab)")]
        [Tooltip("Các nguồn phát hiệu ứng một phát, dùng xoay vòng. Nhiều nguồn = nhiều tiếng chồng được cùng lúc (tối thiểu 1). Nhóm Mixer do từng tiếng quyết định (AudioLibrary → Output).")]
        [SerializeField] AudioSource[] sfxSources;
        [Tooltip("Hai nguồn của nhạc nền (nối chéo bài này sang bài kia). Output = nhóm 'Bai nhac' của GameMixer.")]
        [SerializeField] AudioSource musicSourceA, musicSourceB;
        [Tooltip("Nguồn tiếng máy thuyền (lặp). Output = nhóm Sfx.")]
        [SerializeField] AudioSource motorSource;

        AudioSource[] pool;
        int poolNext;
        AudioSource musicA, musicB;      // musicA = bài đang phát; musicB = bài trước đang nhỏ dần khi nối chéo
        AudioClip[] tracks;
        public static int Track { get; private set; }
        public static bool Paused { get; private set; }
        float fadeOld, fadeNew = 1f, xfadeLen = 1f;
        float motorVol, oarT;
        AudioMixerSnapshot snapshot;

        // =====================================================================
        /// Tạo bộ âm thanh một lần cho cả phiên chơi từ prefab GameAudio (ô Audio Prefab trên BeachGame). Sống xuyên các lần chuyển đảo.
        public static GameAudio Ensure(GameAudio prefab = null)
        {
            if (inst != null) return inst;
            if (prefab == null) { AssetLink.Missing("BeachGame → Audio Prefab (Assets/Prefabs/Audio/GameAudio) – không có tiếng"); return null; }
            if (prefab.library == null) { AssetLink.Missing("GameAudio (prefab Assets/Prefabs/Audio/GameAudio) → Library – không có tiếng"); return null; }
            if (!prefab.SourcesOk()) return null;
            var a = Instantiate(prefab); a.name = prefab.name;
            DontDestroyOnLoad(a.gameObject);
            inst = a;
            a.Init();
            return a;
        }

        /// Kiểm tra các ô nguồn phát trong prefab đã đủ chưa (thiếu = báo lỗi, không có tiếng).
        bool SourcesOk()
        {
            bool ok = sfxSources != null && sfxSources.Length > 0 && System.Array.IndexOf(sfxSources, null) < 0
                      && musicSourceA != null && musicSourceB != null && motorSource != null;
            if (!ok) AssetLink.Missing("GameAudio (prefab Assets/Prefabs/Audio/GameAudio) → Sfx Sources / Music Source A,B / Motor Source – không có tiếng");
            return ok;
        }

        void Init()
        {
            MusicLevel = Mathf.Clamp(SaveStore.GetInt(KeyMusic, 3), 0, Levels - 1);
            SfxLevel = Mathf.Clamp(SaveStore.GetInt(KeySfx, 3), 0, Levels - 1);
            Track = SaveStore.GetInt(KeyTrack, 0);
            Paused = SaveStore.GetInt(KeyPaused, 0) == 1;

            lib = library;                  // Ensure đã kiểm tra: không null
            pool = sfxSources;
            musicA = musicSourceA; musicB = musicSourceB;
            tracks = lib.tracks ?? new AudioClip[0];
            Track = tracks.Length > 0 ? Mathf.Clamp(Track, 0, tracks.Length - 1) : 0;
            motorSource.clip = lib.motorClip; motorSource.loop = true;
            snapshot = lib.onShoreSnapshot;   // = snapshot khởi đầu (dấu sao) của GameMixer
            StartTrack(Track, 0f);
        }

        // =====================================================================
        //  BÀN TRỘN: thanh âm lượng (mức 0..4) → dB trên các tham số đã Expose của GameMixer
        // =====================================================================
        const string ParamMusic = "MusicVol", ParamSfx = "SfxVol", ParamAmb = "AmbVol", ParamUi = "UiVol";

        /// Tai người nghe theo thang log: hệ số âm lượng g → dB = 20·log10(g). g = 0 → -80 dB (tắt hẳn).
        public static float ToDb(float g) => g <= 0.0001f ? -80f : 20f * Mathf.Log10(g);

        // Unity bỏ qua SetFloat gọi trong Awake (bàn trộn chưa sẵn sàng) → đặt ở Start.
        void Start() => ApplyMixer();

        void ApplyMixer()
        {
            if (lib == null) return;
            if (lib.mixer == null) { AssetLink.Missing("AudioLibrary → Mixer (Assets/Data/Audio/GameMixer.mixer) – thanh âm lượng trong Cài đặt không có tác dụng"); return; }
            float music = ToDb(LevelGain(MusicLevel)), sfx = ToDb(LevelGain(SfxLevel));
            lib.mixer.SetFloat(ParamMusic, music);
            lib.mixer.SetFloat(ParamSfx, sfx);        // thanh "Âm thanh" điều khiển cả hiệu ứng, tiếng nền và tiếng giao diện
            lib.mixer.SetFloat(ParamAmb, sfx);
            lib.mixer.SetFloat(ParamUi, sfx);
        }

        public static void SetMusicLevel(int l)
        {
            MusicLevel = Mathf.Clamp(l, 0, Levels - 1);
            if (MusicLevel > 0) musicBeforeMute = MusicLevel;
            SaveStore.SetInt(KeyMusic, MusicLevel); SaveStore.Flush();
            if (inst != null) inst.ApplyMixer();
        }

        public static void SetSfxLevel(int l)
        {
            SfxLevel = Mathf.Clamp(l, 0, Levels - 1);
            if (SfxLevel > 0) sfxBeforeMute = SfxLevel;
            SaveStore.SetInt(KeySfx, SfxLevel); SaveStore.Flush();
            if (inst != null) inst.ApplyMixer();
        }

        public static void ToggleMusicMute() => SetMusicLevel(MusicLevel == 0 ? musicBeforeMute : 0);
        public static void ToggleSfxMute() => SetSfxLevel(SfxLevel == 0 ? sfxBeforeMute : 0);

        // =====================================================================
        //  HIỆU ỨNG
        // =====================================================================

        /// Phát một hiệu ứng. vol: hệ số thêm theo ngữ cảnh (vd cú giật mạnh → to hơn); pan: -1 trái … 1 phải;
        /// pitch: hệ số cao độ theo ngữ cảnh (vd tiếng quay máy cao dần theo tiến độ). Biến thể / lệch cao độ ngẫu nhiên do container lo.
        public static void Play(Sfx s, float vol = 1f, float pan = 0f, float pitch = 1f)
        {
            if (inst == null) return;
            var e = inst.lib.Find(s);
            if (e == null || e.sound == null) return;
            var src = inst.pool[inst.poolNext];
            inst.poolNext = (inst.poolNext + 1) % inst.pool.Length;
            src.resource = e.sound;
            if (e.output != null) src.outputAudioMixerGroup = e.output;     // nguồn xoay vòng dùng chung → nhóm theo từng tiếng
            src.volume = Mathf.Clamp01(vol);
            src.pitch = pitch;
            src.panStereo = Mathf.Clamp(pan, -1f, 1f);
            src.Play();
        }

        /// Bước chân theo mặt đất (0 cát · 1 gỗ · 2 tuyết).
        public static void Step(int surface, float vol = 1f) =>
            Play(surface == 1 ? Sfx.StepWood : surface == 2 ? Sfx.StepSnow : Sfx.StepSand, vol);

        // =====================================================================
        //  TRÌNH PHÁT NHẠC
        // =====================================================================

        /// Tiến độ bài đang phát (0..1).
        public static float Progress01
        {
            get
            {
                if (inst == null || inst.musicA.clip == null || inst.musicA.clip.length <= 0f) return 0f;
                return Mathf.Clamp01(inst.musicA.time / inst.musicA.clip.length);
            }
        }

        public static void Next() { if (inst != null && inst.tracks.Length > 0) inst.StartTrack((Track + 1) % inst.tracks.Length, 1f); }

        /// Đang phát quá 3 giây: về đầu bài; còn không thì sang bài trước.
        public static void Prev()
        {
            if (inst == null || inst.tracks.Length == 0) return;
            if (inst.musicA.time > 3f) { inst.musicA.time = 0f; return; }
            inst.StartTrack((Track + inst.tracks.Length - 1) % inst.tracks.Length, 1f);
        }

        public static void TogglePause()
        {
            if (inst == null) return;
            Paused = !Paused;
            SaveStore.SetInt(KeyPaused, Paused ? 1 : 0); SaveStore.Flush();
            if (Paused) { inst.musicA.Pause(); inst.musicB.Stop(); }
            else if (inst.musicA.clip != null) { if (inst.musicA.time > 0f) inst.musicA.UnPause(); else inst.musicA.Play(); }
        }

        /// Tua tới vị trí k (0..1) của bài đang phát.
        public static void Seek(float k)
        {
            if (inst == null || inst.musicA.clip == null) return;
            inst.musicA.time = Mathf.Clamp01(k) * Mathf.Max(0f, inst.musicA.clip.length - 0.5f);
        }

        void StartTrack(int i, float xfade)
        {
            if (tracks == null || tracks.Length == 0 || i >= tracks.Length || tracks[i] == null) return;
            Track = i;
            SaveStore.SetInt(KeyTrack, i); SaveStore.Flush();
            // bài cũ chuyển sang nguồn B, nhỏ dần
            var old = musicA; musicA = musicB; musicB = old;
            fadeOld = musicB.isPlaying && xfade > 0f ? 1f : 0f;
            if (fadeOld <= 0f) musicB.Stop();
            musicA.clip = tracks[i];
            musicA.time = 0f;
            fadeNew = xfade > 0f ? 0f : 1f;
            xfadeLen = Mathf.Max(0.01f, xfade);
            if (!Paused) musicA.Play();
        }

        // =====================================================================
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            UpdateMusic(dt);
            UpdateWorld(dt);
        }

        /// Nối chéo hai bài (công suất không đổi: âm lượng theo căn bậc hai). Mức nhạc và việc hạ nhạc khi kéo cá nằm ở Mixer.
        void UpdateMusic(float dt)
        {
            fadeNew = Mathf.MoveTowards(fadeNew, 1f, dt / xfadeLen);
            fadeOld = Mathf.MoveTowards(fadeOld, 0f, dt / xfadeLen);
            if (fadeOld <= 0f && musicB.isPlaying) musicB.Stop();
            musicA.volume = Mathf.Sqrt(fadeNew);
            musicB.volume = Mathf.Sqrt(fadeOld);
            // gần hết bài: nối chéo sang bài kế
            if (!Paused && musicA.clip != null && musicA.clip.loadState == AudioDataLoadState.Loaded)
            {
                if (!musicA.isPlaying && musicA.time <= 0f) musicA.Play();
                else if (musicA.clip.length - musicA.time < lib.trackCrossfade) StartTrack((Track + 1) % tracks.Length, lib.trackCrossfade);
            }
        }

        void UpdateWorld(float dt)
        {
            var boat = Boat.Instance;
            bool sailing = boat != null && boat.Sailing;

            // nơi đang đứng → Snapshot (mức tiếng sóng / biển / gió / hải âu và bộ lọc trong nhà chỉnh trong Audio Mixer)
            var want = AquariumUI.Inside ? lib.indoorSnapshot : sailing ? lib.atSeaSnapshot : lib.onShoreSnapshot;
            if (want != null && want != snapshot) { snapshot = want; want.TransitionTo(lib.snapshotFade); }

            // máy thuyền theo tốc độ · thuyền chèo: tiếng mái chèo theo nhịp · thuyền buồm: không tiếng máy, không tiếng chèo
            float speed01 = 0f;
            if (sailing) speed01 = Mathf.Clamp01(boat.Velocity.magnitude / Mathf.Max(1f, boat.Type.FastSpeed));
            bool motorOn = sailing && boat.Type.Motor && !boat.Type.Sail;
            motorVol = Mathf.MoveTowards(motorVol, motorOn ? Mathf.Lerp(lib.motorIdle, 1f, speed01) : 0f, dt / lib.motorFade);
            motorSource.volume = motorVol * lib.motorVolume;
            motorSource.pitch = Mathf.Lerp(lib.motorPitch.x, lib.motorPitch.y, speed01);
            if (motorVol > 0.001f) { if (!motorSource.isPlaying && motorSource.clip != null) motorSource.Play(); }
            else if (motorSource.isPlaying) motorSource.Stop();

            if (sailing && !boat.Type.Motor && speed01 > 0.12f)
            {
                oarT -= dt;
                if (oarT <= 0f) { Play(Sfx.Oar, 0.7f + 0.3f * speed01); oarT = Mathf.Lerp(lib.oarInterval.x, lib.oarInterval.y, speed01); }
            }
            else oarT = 0.2f;
        }
    }
}
