using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace Beach.UI
{
    /// Cài đặt trên Canvas: nút bánh răng (góc trên-phải, đối xứng ô tiền) + bảng cài đặt (2 thẻ điều khiển, bật / tắt
    /// hướng dẫn, trình phát nhạc, 2 thanh âm lượng). Mọi hình là PNG trong Assets/Art/UI/Settings, mọi nút là Button Unity UI –
    /// chỉnh tay trong scene. SettingsUI (logic) bắt các sự kiện qua onGear / onClose / onMode / onTutorial; phần âm thanh
    /// gọi thẳng GameAudio như bảng cũ.
    public class SettingsView : MonoBehaviour
    {
        public static SettingsView Instance { get; private set; }

        public UiPanel panel;

        [Header("Nút bánh răng")]
        public Button gearButton;
        public CanvasGroup gearGroup;
        [Range(0f, 1f), Tooltip("Nút mờ đi khi đang bận (câu cá, đang mở bảng khác).")] public float busyAlpha = 0.45f;

        [Header("Đóng bảng")]
        public Button closeButton;
        [Tooltip("Chạm lớp tối ngoài bảng = đóng.")] public Button outsideButton;

        [Header("Điều khiển: 2 thẻ")]
        public Button tapCard;
        public Button joyCard;
        public Image tapImage, joyImage;
        public Sprite tapOn, tapOff, joyOn, joyOff;
        public GameObject tapCheck, joyCheck;
        public PixelText tapTitle, joyTitle;
        public Color titleOn = new Color32(255, 214, 80, 255), titleOff = new Color32(255, 252, 244, 255);

        [Header("Hướng dẫn (bật / tắt)")]
        public Button tutButton;
        public Image tutImage;
        public Sprite tutOn, tutOff;
        public PixelText tutLabel;
        public Color tutLabelOn = new Color32(255, 252, 244, 255), tutLabelOff = new Color32(170, 176, 196, 255);
        public Color tutShadowOn = new Color32(28, 68, 38, 255), tutShadowOff = new Color32(32, 33, 41, 255);

        [Header("Trình phát nhạc")]
        public Image disc;
        [Tooltip("Đĩa theo bài: 0 = bài đầu, 1 = các bài còn lại.")] public Sprite[] discs;
        [Tooltip("Thanh tiến độ: nền (khung).")] public RectTransform seekBar;
        public RectTransform seekFill, seekKnob;
        [Tooltip("Vùng chạm tua (rộng bằng thanh, cao hơn một chút).")] public Button seekButton;
        public Button prevButton, playButton, nextButton;
        public Image playImage;
        public Sprite playSprite, pauseSprite;

        [Header("Âm lượng")]
        public Button musicIcon, sfxIcon;
        public Image musicIconImage, sfxIconImage;
        public Sprite musicOnSprite, musicMutedSprite, sfxOnSprite, sfxMutedSprite;
        [Tooltip("4 cột âm lượng mỗi hàng (nấc 1..4).")] public Button[] musicBars, sfxBars;
        public Image[] musicBarImages, sfxBarImages;
        public Sprite[] musicBarOn, sfxBarOn, barOff;

        // SettingsUI (logic) đặt
        public System.Action onGear, onClose, onTutorial;
        public System.Action<bool> onMode;

        void OnEnable()
        {
            Instance = this;
            if (!Application.isPlaying) return;
            Hook(gearButton, () => onGear?.Invoke());
            Hook(closeButton, () => { if (!panel.JustOpened()) onClose?.Invoke(); });
            Hook(outsideButton, () => { if (!panel.JustOpened()) onClose?.Invoke(); });
            Hook(tapCard, () => { if (!panel.JustOpened()) onMode?.Invoke(false); });
            Hook(joyCard, () => { if (!panel.JustOpened()) onMode?.Invoke(true); });
            Hook(tutButton, () => { if (!panel.JustOpened()) onTutorial?.Invoke(); });
            Hook(prevButton, () => Audio(GameAudio.Prev));
            Hook(playButton, () => Audio(GameAudio.TogglePause));
            Hook(nextButton, () => Audio(GameAudio.Next));
            Hook(seekButton, OnSeek);
            Hook(musicIcon, () => Audio(GameAudio.ToggleMusicMute));
            Hook(sfxIcon, () => Audio(GameAudio.ToggleSfxMute));
            for (int i = 0; musicBars != null && i < musicBars.Length; i++) { int l = i + 1; Hook(musicBars[i], () => Audio(() => GameAudio.SetMusicLevel(l))); }
            for (int i = 0; sfxBars != null && i < sfxBars.Length; i++) { int l = i + 1; Hook(sfxBars[i], () => Audio(() => GameAudio.SetSfxLevel(l))); }
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            Unhook(gearButton); Unhook(closeButton); Unhook(outsideButton); Unhook(tapCard); Unhook(joyCard); Unhook(tutButton);
            Unhook(prevButton); Unhook(playButton); Unhook(nextButton); Unhook(seekButton); Unhook(musicIcon); Unhook(sfxIcon);
            if (musicBars != null) foreach (var b in musicBars) Unhook(b);
            if (sfxBars != null) foreach (var b in sfxBars) Unhook(b);
        }

        static void Hook(Button b, UnityEngine.Events.UnityAction a) { if (b != null) b.onClick.AddListener(a); }
        static void Unhook(Button b) { if (b != null) b.onClick.RemoveAllListeners(); }

        void Audio(System.Action a)
        {
            if (panel != null && panel.JustOpened()) return;
            a();
            GameAudio.Play(Sfx.UiClick);
        }

        void OnSeek()
        {
            if (panel != null && panel.JustOpened()) return;
            var p = Pointer.current;
            if (p == null || seekButton == null) return;
            var rt = (RectTransform)seekButton.transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, p.position.ReadValue(), null, out Vector2 local)) return;
            GameAudio.Seek(Mathf.Clamp01((local.x - rt.rect.xMin) / Mathf.Max(1f, rt.rect.width)));
            GameAudio.Play(Sfx.UiClick);
        }

        /// Nút bánh răng mờ đi khi bận.
        public void SetGearBusy(bool busy)
        {
            if (gearGroup != null) gearGroup.alpha = busy ? busyAlpha : 1f;
        }

        void Update()
        {
            if (Application.isPlaying && panel != null && panel.Shown) Refresh();
        }

        /// Đổ trạng thái hiện tại (cách điều khiển, hướng dẫn, nhạc, âm lượng) lên hình.
        public void Refresh()
        {
            bool joy = GameSettings.UseJoystick;
            if (tapImage != null) tapImage.sprite = joy ? tapOff : tapOn;
            if (joyImage != null) joyImage.sprite = joy ? joyOn : joyOff;
            if (tapCheck != null && tapCheck.activeSelf == joy) tapCheck.SetActive(!joy);
            if (joyCheck != null && joyCheck.activeSelf != joy) joyCheck.SetActive(joy);
            Tint(tapTitle, joy ? titleOff : titleOn);
            Tint(joyTitle, joy ? titleOn : titleOff);

            bool tut = GameSettings.Tutorial;
            if (tutImage != null) tutImage.sprite = tut ? tutOn : tutOff;
            if (tutLabel != null)
            {
                tutLabel.Set(tut ? "Bật" : "Tắt");
                tutLabel.GetComponent<TMPro.TMP_Text>().color = tut ? tutLabelOn : tutLabelOff;
                if (tutLabel.under != null) tutLabel.under.color = tut ? tutShadowOn : tutShadowOff;
            }

            if (disc != null && discs != null && discs.Length > 0) disc.sprite = discs[Mathf.Min(GameAudio.Track == 0 ? 0 : 1, discs.Length - 1)];
            if (playImage != null) playImage.sprite = GameAudio.Paused ? playSprite : pauseSprite;
            if (seekBar != null && seekFill != null && seekKnob != null)
            {
                int fill = Mathf.RoundToInt(GameAudio.Progress01 * (seekBar.sizeDelta.x - 2f));
                seekFill.sizeDelta = new Vector2(fill, seekFill.sizeDelta.y);
                seekFill.gameObject.SetActive(fill > 0);
                var kp = seekKnob.anchoredPosition; kp.x = fill; seekKnob.anchoredPosition = kp;
            }

            if (musicIconImage != null) musicIconImage.sprite = GameAudio.MusicLevel == 0 ? musicMutedSprite : musicOnSprite;
            if (sfxIconImage != null) sfxIconImage.sprite = GameAudio.SfxLevel == 0 ? sfxMutedSprite : sfxOnSprite;
            Bars(musicBarImages, musicBarOn, GameAudio.MusicLevel);
            Bars(sfxBarImages, sfxBarOn, GameAudio.SfxLevel);
        }

        void Bars(Image[] imgs, Sprite[] on, int level)
        {
            if (imgs == null) return;
            for (int i = 0; i < imgs.Length; i++)
            {
                if (imgs[i] == null) continue;
                var s = level > i ? (on != null && i < on.Length ? on[i] : null) : (barOff != null && i < barOff.Length ? barOff[i] : null);
                if (s != null) imgs[i].sprite = s;
            }
        }

        static void Tint(PixelText t, Color c) { if (t != null) t.GetComponent<TMPro.TMP_Text>().color = c; }

        // ---- xem thử: chuột phải vào component SettingsView trong Inspector ----
        [ContextMenu("Xem thử: hiện bảng cài đặt")]
        void Preview()
        {
            if (Application.isPlaying) { SettingsUI.RequestOpen(); return; }
            Refresh();
            panel.previewInEditor = true;
        }

        [ContextMenu("Xem thử: ẩn bảng")]
        void PreviewHide() { if (!Application.isPlaying) panel.previewInEditor = false; }
    }
}
