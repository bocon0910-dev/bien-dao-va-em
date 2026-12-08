using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Beach.Fishing;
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
    /// Âm thanh của game (prefab Assets/Prefabs/Audio/GameAudio, sống xuyên các lần tải lại scene khi chuyển đảo).
    /// MỌI THÔNG SỐ (file, độ to, cao độ, luật trộn) nằm trong AudioLibrary (Assets/Data/Audio/AudioLibrary.asset) – chỉnh ở Inspector.
    /// Script này chỉ là bộ máy phát:
    ///  - Nhạc nền phát luân phiên, nối chéo; nhỏ lại khi kéo cá.
    ///  - Tiếng nền lặp tự nối chéo (sóng bờ / biển khơi / gió băng / máy thuyền theo tốc độ), mái chèo theo nhịp, hải âu ngẫu nhiên.
    ///  - Tự bắt: mở / đóng bảng, tiền tăng (xu) / giảm (mua), xong nhiệm vụ.
    ///  - Hai thanh âm lượng 0..4 (Nhạc nền, Âm thanh) lưu trong save; mức 3 là mặc định.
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

        // ---------------- nguồn phát (AudioSource đặt sẵn trong prefab – menu BienDao/Đưa vào scene/Âm thanh → nguồn phát) ----------------
        [Header("Nguồn phát (đặt sẵn trong prefab, không tạo lúc chạy)")]
        [Tooltip("Các nguồn phát hiệu ứng một phát, xoay vòng. Nhiều nguồn = nhiều tiếng chồng được cùng lúc (tối thiểu 1).")]
        [SerializeField] AudioSource[] sfxSources;
        [Tooltip("Hai nguồn của nhạc nền (nối chéo bài này sang bài kia).")]
        [SerializeField] AudioSource musicSourceA, musicSourceB;
        [Tooltip("Đúng 8 nguồn cho 4 tiếng nền lặp, mỗi tiếng 2 nguồn nối chéo theo thứ tự: sóng bờ, biển khơi, gió, máy thuyền.")]
        [SerializeField] AudioSource[] loopSources;
        const int LoopVoices = 4;

        class Bank { public AudioLibrary.SfxEntry Entry; public int Last = -1; }
        readonly Dictionary<Sfx, Bank> banks = new Dictionary<Sfx, Bank>();

        // ---------------- nguồn phát ----------------
        AudioSource[] pool;
        int poolNext;
        AudioSource musicA, musicB;      // musicA = bài đang phát; musicB = bài trước đang nhỏ dần khi nối chéo
        AudioClip[] tracks;
        public static int Track { get; private set; }
        public static bool Paused { get; private set; }
        float duck = 1f, fadeOld, fadeNew = 1f;

        /// Một tiếng nền lặp, tự nối chéo 2 nguồn ở cuối file (không phụ thuộc lặp liền mạch của bộ nén).
        class LoopVoice
        {
            public AudioSource A, B; public AudioClip Clip; public float Gain, Target, Vol, Pitch = 1f; public float Xf;
            bool aActive = true;
            public void Update(float dt, float master, float smooth)
            {
                Vol = Mathf.MoveTowards(Vol, Target, dt / Mathf.Max(0.01f, smooth));
                var cur = aActive ? A : B; var other = aActive ? B : A;
                if (Vol <= 0.0005f) { if (cur.isPlaying) cur.Stop(); if (other.isPlaying) other.Stop(); return; }
                if (!cur.isPlaying) { cur.clip = Clip; cur.time = Random.Range(0f, Clip.length * 0.5f); cur.Play(); }
                float left = Clip.length - cur.time;
                if (left < Xf && !other.isPlaying) { other.clip = Clip; other.time = 0f; other.Play(); aActive = !aActive; cur = aActive ? A : B; other = aActive ? B : A; }
                float k = other.isPlaying ? Mathf.Clamp01((Clip.length - other.time) / Xf) : 0f;   // nguồn cũ nhỏ dần
                if (other.isPlaying && other.time >= Clip.length - 0.02f) other.Stop();
                float baseV = Vol * Gain * master;
                cur.volume = baseV * Mathf.Sqrt(1f - k); other.volume = baseV * Mathf.Sqrt(k);
                cur.pitch = other.pitch = Pitch;
            }
        }
        LoopVoice shore, sea, wind, motor;

        float gullT = 12f, oarT;
        int lastMoney = int.MinValue;
        bool panelWasOpen;
        int questFrame = -99;

        // =====================================================================
        /// Tạo bộ âm thanh một lần cho cả phiên chơi từ prefab GameAudio (ô Audio Prefab trên BeachGame). Sống xuyên các lần chuyển đảo.
        public static GameAudio Ensure(GameAudio prefab = null)
        {
            if (inst != null) return inst;
            GameAudio a;
            if (prefab == null) { AssetLink.Missing("BeachGame → Audio Prefab (Assets/Prefabs/Audio/GameAudio) – không có tiếng"); return null; }
            if (prefab.library == null) { AssetLink.Missing("GameAudio (prefab Assets/Prefabs/Audio/GameAudio) → Library – không có tiếng"); return null; }
            if (!prefab.SourcesOk()) return null;
            a = Instantiate(prefab); a.name = prefab.name;
            DontDestroyOnLoad(a.gameObject);
            inst = a;
            a.Init();
            return a;
        }

        /// Kiểm tra các ô nguồn phát trong prefab đã đủ chưa (thiếu = báo lỗi, không có tiếng).
        bool SourcesOk()
        {
            bool ok = sfxSources != null && sfxSources.Length > 0 && System.Array.IndexOf(sfxSources, null) < 0
                      && musicSourceA != null && musicSourceB != null
                      && loopSources != null && loopSources.Length >= LoopVoices * 2 && System.Array.IndexOf(loopSources, null) < 0;
            if (!ok) AssetLink.Missing("GameAudio (prefab Assets/Prefabs/Audio/GameAudio) → Sfx Sources / Music Source A,B / Loop Sources (8) – chạy menu BienDao/Đưa vào scene/Âm thanh → nguồn phát – không có tiếng");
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

            if (lib.effects != null)
                foreach (var e in lib.effects)
                    if (e != null && e.clips != null && e.clips.Length > 0) banks[e.id] = new Bank { Entry = e };
            shore = Loop(lib.shore, 0); sea = Loop(lib.sea, 1); wind = Loop(lib.wind, 2); motor = Loop(lib.motor, 3);

            Quests.Completed += _ => { questFrame = Time.frameCount; Play(Sfx.Quest); };
            SceneManager.sceneLoaded += (s, m) => { lastMoney = int.MinValue; panelWasOpen = false; };
            StartTrack(Track, 0f);
        }

        // =====================================================================
        //  BÀN TRỘN: thanh âm lượng (mức 0..4) → dB trên các tham số đã Expose của GameMixer
        // =====================================================================
        const string ParamMusic = "MusicVol", ParamSfx = "SfxVol", ParamAmb = "AmbVol", ParamUi = "UiVol";

        /// Tai người nghe theo thang log: hệ số âm lượng g → dB = 20·log10(g). g = 0 → -80 dB (tắt hẳn).
        public static float ToDb(float g) => g <= 0.0001f ? -80f : 20f * Mathf.Log10(g);

        // Unity bỏ qua SetFloat gọi trong Awake (bàn trộn chưa sẵn sàng) → đặt lại ở Start.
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

        int snapState = -1;                                         // -1 chưa đặt · 0 ngoài trời · 1 trong nhà
        void UpdateSnapshot(bool inside)
        {
            int want = inside ? 1 : 0;
            if (want == snapState) return;
            snapState = want;
            var snap = inside ? lib.indoorSnapshot : lib.normalSnapshot;
            if (snap == null) { AssetLink.Missing("AudioLibrary → " + (inside ? "Indoor" : "Normal") + " Snapshot (GameMixer) – không đổi âm khi vào / ra thủy cung"); return; }
            snap.TransitionTo(lib.snapshotFade);
        }

        LoopVoice Loop(AudioLibrary.LoopSound s, int index)
        {
            var v = new LoopVoice { A = loopSources[index * 2], B = loopSources[index * 2 + 1], Clip = s != null ? s.clip : null, Xf = s != null ? s.crossfade : 1f };
            v.Gain = v.Clip != null ? s.volume : 0f;
            return v;
        }

        // =====================================================================
        //  API
        // =====================================================================

        /// Phát một hiệu ứng (vol: hệ số thêm, pan: -1 trái … 1 phải).
        public static void Play(Sfx s, float vol = 1f, float pan = 0f, float pitch = 1f)
        {
            if (inst == null || SfxLevel == 0) return;
            if (!inst.banks.TryGetValue(s, out var b)) return;
            var e = b.Entry;
            int n = e.clips.Length, i = 0;
            if (n > 1) { i = Random.Range(0, n - 1); if (i >= b.Last) i++; }   // không lặp lại biến thể vừa phát
            b.Last = i;
            var c = e.clips[i];
            if (c == null || c.clip == null) return;
            var src = inst.pool[inst.poolNext];
            inst.poolNext = (inst.poolNext + 1) % inst.pool.Length;
            if (s == Sfx.ChestOpen) inst.questFrame = Time.frameCount;   // rương đã có tiếng xu riêng: bỏ tiếng "coin" tự động
            src.pitch = pitch * e.pitch * (1f + Random.Range(-e.pitchVariation, e.pitchVariation));
            src.panStereo = Mathf.Clamp(pan, -1f, 1f);
            var group = e.bus == AudioLibrary.Bus.UI ? inst.lib.uiGroup : inst.lib.sfxGroup;
            if (group != null) src.outputAudioMixerGroup = group;          // nguồn xoay vòng dùng chung → đặt nhánh theo từng tiếng
            src.PlayOneShot(c.clip, Mathf.Min(1f, c.volume * e.volume * vol));
        }

        /// Bước chân theo mặt đất.
        public static void Step(int surface, float vol = 1f)
        {
            Play(surface == 1 ? Sfx.StepWood : surface == 2 ? Sfx.StepSnow : Sfx.StepSand, vol, Random.Range(-0.1f, 0.1f));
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
        float xfadeLen = 1f;

        // =====================================================================
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            UpdateMusic(dt);
            UpdateWorld(dt);
            UpdateUiCues();
        }

        void UpdateMusic(float dt)
        {
            bool fighting = FishingController.Fighting || FishingController.Biting;
            duck = Mathf.MoveTowards(duck, fighting ? lib.duckVolume : 1f, dt / (fighting ? 0.6f : 2.0f));
            fadeNew = Mathf.MoveTowards(fadeNew, 1f, dt / xfadeLen);
            fadeOld = Mathf.MoveTowards(fadeOld, 0f, dt / xfadeLen);
            if (fadeOld <= 0f && musicB.isPlaying) musicB.Stop();
            float m = lib.musicVolume * duck;                       // mức âm lượng người chơi chọn: ở bàn trộn (MusicVol)
            musicA.volume = Mathf.Min(1f, m * Mathf.Sqrt(fadeNew));
            musicB.volume = Mathf.Min(1f, m * Mathf.Sqrt(fadeOld));
            // gần hết bài: nối chéo sang bài kế
            if (!Paused && musicA.clip != null && musicA.clip.loadState == AudioDataLoadState.Loaded)
            {
                if (!musicA.isPlaying && musicA.time <= 0f) musicA.Play();
                else if (musicA.clip.length - musicA.time < lib.trackCrossfade) StartTrack((Track + 1) % tracks.Length, lib.trackCrossfade);
            }
        }

        void UpdateWorld(float dt)
        {
            const float master = 1f;                                 // mức âm lượng người chơi chọn: ở bàn trộn (AmbVol)
            bool inside = AquariumUI.Inside;
            var boat = Boat.Instance;
            bool sailing = boat != null && boat.Sailing;
            bool ice = Islands.IsIce;
            UpdateSnapshot(inside);                                  // trong thủy cung: snapshot Indoor (bít + nhỏ tiếng ngoài trời) – chỉnh ở Audio Mixer
            const float room = 1f;

            shore.Target = (!sailing ? (ice ? lib.shoreOnIce : 1f) : 0f) * room;
            sea.Target = (sailing ? (ice ? lib.seaOnIce : 1f) : 0f) * room;
            wind.Target = ice ? room : 0f;
            shore.Update(dt, master, lib.ambienceFade); sea.Update(dt, master, lib.ambienceFade); wind.Update(dt, master, lib.ambienceFade);

            // máy thuyền theo tốc độ · thuyền chèo: tiếng mái chèo theo nhịp
            float speed01 = 0f;
            if (sailing) speed01 = Mathf.Clamp01(boat.Velocity.magnitude / Mathf.Max(1f, boat.Type.FastSpeed));
            bool motorOn = sailing && boat.Type.Motor && !boat.Type.Sail;     // thuyền buồm: không tiếng máy, không tiếng chèo
            motor.Target = motorOn ? Mathf.Lerp(lib.motorIdle, 1f, speed01) : 0f;
            motor.Pitch = Mathf.Lerp(lib.motorPitch.x, lib.motorPitch.y, speed01);
            motor.Update(dt, master, lib.motorFade);
            if (sailing && !boat.Type.Motor && speed01 > 0.12f)
            {
                oarT -= dt;
                if (oarT <= 0f) { Play(Sfx.Oar, 0.7f + 0.3f * speed01, Random.Range(-0.3f, 0.3f)); oarT = Mathf.Lerp(lib.oarInterval.x, lib.oarInterval.y, speed01); }
            }
            else oarT = 0.2f;

            // hải âu: Đảo Dừa, ngoài trời, gần bờ (bờ + 2 vùng đầu)
            bool gullsHere = !ice && !inside && (!sailing || boat.Zone <= 1);
            gullT -= dt;
            if (gullT <= 0f)
            {
                gullT = Random.Range(lib.gullInterval.x, lib.gullInterval.y);
                if (gullsHere) Play(Sfx.Gull, Random.Range(0.55f, 1f), Random.Range(-0.7f, 0.7f), Random.Range(0.95f, 1.06f));
            }
        }

        static bool AnyPanelOpen =>
            InventoryUI.IsOpen || ShopUI.IsOpen || UpgradeUI.IsOpen || BoatShopUI.IsOpen || FerryUI.IsOpen || AlbumUI.IsOpen
            || SettingsUI.IsOpen || AchievementUI.IsOpen || ConfirmDialog.IsOpen;

        void UpdateUiCues()
        {
            bool open = AnyPanelOpen;
            if (open != panelWasOpen) Play(open ? Sfx.UiOpen : Sfx.UiClose);
            panelWasOpen = open;

            int money = Progress.Money;
            if (lastMoney != int.MinValue && money != lastMoney)
            {
                if (money < lastMoney) Play(Sfx.Purchase);
                else if (Time.frameCount - questFrame > 2) Play(Sfx.Coin);
            }
            lastMoney = money;
        }
    }
}
