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
        ChestOpen,
    }

    /// <summary>
    /// Âm thanh của game (sống xuyên các lần tải lại scene khi chuyển đảo):
    ///  - Nhạc nền: 2 bài (Resources/Audio/Music/music_1, music_2 – đã chuẩn hoá -18 LUFS) phát luân phiên, nối chéo 3 giây;
    ///    mức mặc định ≈ -24 LUFS (nhỏ hơn hiệu ứng ~6–8 dB như Stardew / Animal Crossing); đang kéo cá thì nhỏ còn một nửa.
    ///  - Môi trường (lặp, tự nối chéo – WebGL không lặp liền mạch được file nén): sóng vỗ bờ / biển khơi khi đi thuyền / gió băng.
    ///  - Hải âu kêu ngẫu nhiên ở Đảo Dừa, máy thuyền theo tốc độ, mái chèo của thuyền chèo.
    ///  - Tự bắt: mở / đóng bảng (ui_open / ui_close), tiền tăng (xu) / giảm (mua), xong nhiệm vụ.
    ///  - Hai thanh âm lượng 0..4 (Nhạc nền, Âm thanh) lưu PlayerPrefs; mức 3 là mặc định.
    /// Mỗi file có hệ số riêng (Gains) để mọi tiếng ở đúng độ to mục tiêu (đo bằng K-weighting, xem scratchpad/audio).
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class GameAudio : MonoBehaviour
    {
        static GameAudio inst;
        public static GameAudio Instance => inst;

        // ---------------- cài đặt ----------------
        const string KeyMusic = "BienDao.MusicVol", KeySfx = "BienDao.SfxVol", KeyTrack = "BienDao.Track", KeyPaused = "BienDao.MusicPaused";
        public const int Levels = 5;                     // 0 tắt · 1 · 2 · 3 mặc định · 4 to
        static readonly float[] LevelGain = { 0f, 0.2f, 0.447f, 1f, 1.585f };   // tắt · -14 dB · -7 dB · 0 · +4 dB
        public static int MusicLevel { get; private set; } = 3;
        public static int SfxLevel { get; private set; } = 3;
        static int musicBeforeMute = 3, sfxBeforeMute = 3;

        const float MusicBase = 0.5f;                    // -18 LUFS (file) → -24 LUFS
        const float DuckGain = 0.5f;                     // lúc kéo cá: -6 dB
        const float TrackXfade = 3f;

        // hệ số riêng từng file (đo độ to → mục tiêu theo nhóm)
        static readonly Dictionary<string, float> Gains = new Dictionary<string, float>
        {
            { "amb_ice", 0.519f },
            { "amb_sea", 0.692f },
            { "amb_shore", 0.631f },
            { "bite", 0.75f },
            { "boat_hit", 0.741f },
            { "cast", 0.385f },
            { "catch", 0.525f },
            { "catch_rare", 0.661f },
            { "chest_open", 0.771f },
            { "coin", 0.347f },
            { "escape", 0.55f },
            { "gull_1", 0.219f },
            { "gull_2", 0.282f },
            { "gull_3", 0.188f },
            { "harpoon_hit", 0.668f },
            { "harpoon_throw", 0.442f },
            { "jerk_1", 0.465f },
            { "jerk_2", 0.463f },
            { "motor_loop", 0.519f },
            { "oar_1", 0.193f },
            { "oar_2", 0.193f },
            { "plop", 0.507f },
            { "purchase", 0.495f },
            { "quest", 0.479f },
            { "reel_1", 0.841f },
            { "reel_2", 0.646f },
            { "reel_3", 0.61f },
            { "splash_big", 0.537f },
            { "splash_small", 0.531f },
            { "step_sand_1", 0.275f },
            { "step_sand_2", 0.214f },
            { "step_sand_3", 0.245f },
            { "step_sand_4", 0.309f },
            { "step_snow_1", 0.2f },
            { "step_snow_2", 0.263f },
            { "step_snow_3", 0.214f },
            { "step_snow_4", 0.204f },
            { "step_wood_1", 0.234f },
            { "step_wood_2", 0.224f },
            { "step_wood_3", 0.263f },
            { "step_wood_4", 0.24f },
            { "ui_click", 0.447f },
            { "ui_close", 0.234f },
            { "ui_open", 0.272f }
        };

        static readonly Dictionary<Sfx, string> Files = new Dictionary<Sfx, string>
        {
            { Sfx.Cast, "cast" }, { Sfx.Plop, "plop" }, { Sfx.Nibble, "plop" }, { Sfx.Bite, "bite" }, { Sfx.Reel, "reel_" },
            { Sfx.Jerk, "jerk_" }, { Sfx.SplashSmall, "splash_small" }, { Sfx.SplashBig, "splash_big" }, { Sfx.Catch, "catch" },
            { Sfx.CatchRare, "catch_rare" }, { Sfx.Escape, "escape" }, { Sfx.UiClick, "ui_click" }, { Sfx.UiOpen, "ui_open" },
            { Sfx.UiClose, "ui_close" }, { Sfx.Coin, "coin" }, { Sfx.Purchase, "purchase" }, { Sfx.Quest, "quest" },
            { Sfx.Oar, "oar_" }, { Sfx.HarpoonThrow, "harpoon_throw" }, { Sfx.HarpoonHit, "harpoon_hit" }, { Sfx.BoatHit, "boat_hit" },
            { Sfx.StepSand, "step_sand_" }, { Sfx.StepWood, "step_wood_" }, { Sfx.StepSnow, "step_snow_" }, { Sfx.Gull, "gull_" },
            { Sfx.ChestOpen, "chest_open" },
        };
        /// Độ lệch cao độ ngẫu nhiên mỗi lần phát (tỉ lệ) – tránh nghe "máy móc" khi lặp lại.
        static readonly Dictionary<Sfx, float> PitchVar = new Dictionary<Sfx, float>
        {
            { Sfx.Reel, 0.06f }, { Sfx.StepSand, 0.08f }, { Sfx.StepWood, 0.06f }, { Sfx.StepSnow, 0.08f }, { Sfx.Jerk, 0.05f },
            { Sfx.SplashSmall, 0.08f }, { Sfx.Plop, 0.05f }, { Sfx.Nibble, 0.05f }, { Sfx.Gull, 0.05f }, { Sfx.Oar, 0.06f },
            { Sfx.UiClick, 0.03f }, { Sfx.Coin, 0.04f },
        };

        class Bank { public AudioClip[] Clips; public float[] Gains; public int Last = -1; }
        readonly Dictionary<Sfx, Bank> banks = new Dictionary<Sfx, Bank>();

        // ---------------- nguồn phát ----------------
        const int PoolSize = 12;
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
        public static GameAudio Ensure()
        {
            if (inst != null) return inst;
            var go = new GameObject("GameAudio");
            DontDestroyOnLoad(go);
            inst = go.AddComponent<GameAudio>();
            inst.Init();
            return inst;
        }

        void Init()
        {
            MusicLevel = Mathf.Clamp(SaveStore.GetInt(KeyMusic, 3), 0, Levels - 1);
            SfxLevel = Mathf.Clamp(SaveStore.GetInt(KeySfx, 3), 0, Levels - 1);
            Track = SaveStore.GetInt(KeyTrack, 0);
            Paused = SaveStore.GetInt(KeyPaused, 0) == 1;

            pool = new AudioSource[PoolSize];
            for (int i = 0; i < PoolSize; i++) pool[i] = NewSource(false);
            musicA = NewSource(false); musicB = NewSource(false);
            tracks = new[] { Resources.Load<AudioClip>("Audio/Music/music_1"), Resources.Load<AudioClip>("Audio/Music/music_2") };
            Track = Mathf.Clamp(Track, 0, tracks.Length - 1);

            foreach (var kv in Files)
            {
                var b = new Bank();
                var clips = new List<AudioClip>(); var gains = new List<float>();
                if (kv.Value.EndsWith("_"))
                    for (int i = 1; i <= 8; i++) Add(kv.Value + i, clips, gains);
                else Add(kv.Value, clips, gains);
                b.Clips = clips.ToArray(); b.Gains = gains.ToArray();
                banks[kv.Key] = b;
            }
            shore = Loop("amb_shore", 3f); sea = Loop("amb_sea", 3f); wind = Loop("amb_ice", 3f); motor = Loop("motor_loop", 0.25f);

            Quests.Completed += _ => { questFrame = Time.frameCount; Play(Sfx.Quest); };
            SceneManager.sceneLoaded += (s, m) => { lastMoney = int.MinValue; panelWasOpen = false; };
            StartTrack(Track, 0f);
        }

        static void Add(string name, List<AudioClip> clips, List<float> gains)
        {
            var c = Resources.Load<AudioClip>("Audio/Sfx/" + name);
            if (c == null) return;
            clips.Add(c); gains.Add(Gains.TryGetValue(name, out float g) ? g : 0.5f);
        }

        AudioSource NewSource(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false; s.loop = loop; s.spatialBlend = 0f; s.dopplerLevel = 0f;
            return s;
        }

        LoopVoice Loop(string file, float xf)
        {
            var v = new LoopVoice { A = NewSource(false), B = NewSource(false), Clip = Resources.Load<AudioClip>("Audio/Sfx/" + file), Xf = xf };
            v.Gain = Gains.TryGetValue(file, out float g) ? g : 0.5f;
            if (v.Clip == null) v.Gain = 0f;
            return v;
        }

        // =====================================================================
        //  API
        // =====================================================================
        static float SfxMaster => LevelGain[SfxLevel];

        /// Phát một hiệu ứng (vol: hệ số thêm, pan: -1 trái … 1 phải).
        public static void Play(Sfx s, float vol = 1f, float pan = 0f, float pitch = 1f)
        {
            if (inst == null || SfxLevel == 0) return;
            if (!inst.banks.TryGetValue(s, out var b) || b.Clips.Length == 0) return;
            int i = 0;
            if (b.Clips.Length > 1) { i = Random.Range(0, b.Clips.Length - 1); if (i >= b.Last) i++; }   // không lặp lại biến thể vừa phát
            b.Last = i;
            var src = inst.pool[inst.poolNext];
            inst.poolNext = (inst.poolNext + 1) % PoolSize;
            float pv = PitchVar.TryGetValue(s, out float v) ? v : 0f;
            if (s == Sfx.Nibble) { vol *= 0.35f; pitch *= 1.25f; }
            if (s == Sfx.ChestOpen) inst.questFrame = Time.frameCount;   // rương đã có tiếng xu riêng: bỏ tiếng "coin" tự động     // phao rung: tiếng "tõm" nhỏ, cao
            src.pitch = pitch * (1f + Random.Range(-pv, pv));
            src.panStereo = Mathf.Clamp(pan, -1f, 1f);
            src.PlayOneShot(b.Clips[i], Mathf.Min(1f, b.Gains[i] * vol * SfxMaster));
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
        }

        public static void SetSfxLevel(int l)
        {
            SfxLevel = Mathf.Clamp(l, 0, Levels - 1);
            if (SfxLevel > 0) sfxBeforeMute = SfxLevel;
            SaveStore.SetInt(KeySfx, SfxLevel); SaveStore.Flush();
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

        public static void Next() { if (inst != null) inst.StartTrack((Track + 1) % inst.tracks.Length, 1f); }

        /// Đang phát quá 3 giây: về đầu bài; còn không thì sang bài trước.
        public static void Prev()
        {
            if (inst == null) return;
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
            if (tracks == null || tracks.Length == 0 || tracks[i] == null) return;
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
            duck = Mathf.MoveTowards(duck, fighting ? DuckGain : 1f, dt / (fighting ? 0.6f : 2.0f));
            fadeNew = Mathf.MoveTowards(fadeNew, 1f, dt / xfadeLen);
            fadeOld = Mathf.MoveTowards(fadeOld, 0f, dt / xfadeLen);
            if (fadeOld <= 0f && musicB.isPlaying) musicB.Stop();
            float m = MusicBase * LevelGain[MusicLevel] * duck;
            musicA.volume = Mathf.Min(1f, m * Mathf.Sqrt(fadeNew));
            musicB.volume = Mathf.Min(1f, m * Mathf.Sqrt(fadeOld));
            // gần hết bài: nối chéo sang bài kế
            if (!Paused && musicA.clip != null && musicA.clip.loadState == AudioDataLoadState.Loaded)
            {
                if (!musicA.isPlaying && musicA.time <= 0f) musicA.Play();
                else if (musicA.clip.length - musicA.time < TrackXfade) StartTrack((Track + 1) % tracks.Length, TrackXfade);
            }
        }

        void UpdateWorld(float dt)
        {
            float master = SfxMaster;
            bool inside = AquariumUI.Inside;
            var boat = Boat.Instance;
            bool sailing = boat != null && boat.Sailing;
            bool ice = Islands.IsIce;
            float room = inside ? 0.25f : 1f;                         // trong thủy cung: tiếng ngoài trời vọng vào nhỏ

            shore.Target = (!sailing ? (ice ? 0.45f : 1f) : 0f) * room;
            sea.Target = (sailing ? (ice ? 0.6f : 1f) : 0f) * room;
            wind.Target = ice ? room : 0f;
            shore.Update(dt, master, 2f); sea.Update(dt, master, 2f); wind.Update(dt, master, 2f);

            // máy thuyền theo tốc độ · thuyền chèo: tiếng mái chèo theo nhịp
            float speed01 = 0f;
            if (sailing) speed01 = Mathf.Clamp01(boat.Velocity.magnitude / Mathf.Max(1f, boat.Type.FastSpeed));
            bool motorOn = sailing && boat.Type.Motor;
            motor.Target = motorOn ? 0.45f + 0.55f * speed01 : 0f;
            motor.Pitch = 0.8f + 0.45f * speed01;
            motor.Update(dt, master, 0.4f);
            if (sailing && !boat.Type.Motor && speed01 > 0.12f)
            {
                oarT -= dt;
                if (oarT <= 0f) { Play(Sfx.Oar, 0.7f + 0.3f * speed01, Random.Range(-0.3f, 0.3f)); oarT = Mathf.Lerp(1.5f, 0.85f, speed01); }
            }
            else oarT = 0.2f;

            // hải âu: Đảo Dừa, ngoài trời, gần bờ (bờ + 2 vùng đầu)
            bool gullsHere = !ice && !inside && (!sailing || boat.Zone <= 1);
            gullT -= dt;
            if (gullT <= 0f)
            {
                gullT = Random.Range(9f, 24f);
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
