using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;
using Beach;
using Beach.Pixel;
using Beach.UI;
using Beach.EditorTools;

/// Menu BienDao/Dựng lại (đã chạy)/Giao diện/8. Cài đặt + Joystick + Dấu chạm: dựng trong scene
///  - Cài đặt: nút bánh răng (UI/View/SafeArea/SettingsButton) + bảng UI/View/Settings (SettingsView).
///  - Joystick ảo: UI/View/Joystick (JoystickView + Input System OnScreenStick), hình đế / núm là PNG.
///  - Dấu chạm / đường đi: TapMarkers (SpriteRenderer thế giới, PNG) + nút Về bờ + dòng "Đang về bờ" trên Canvas (TapMarkerView).
/// Hình nướng ra Assets/Art/UI/Settings và Assets/Art/UI/Controls – sửa tay được.
static class UiControlsBuilder
{
    const string SetDir = "Assets/Art/UI/Settings";
    const string CtlDir = "Assets/Art/UI/Controls";
    const string RawDir = "Assets/Art/UI/ControlsRaw";      // ngoài atlas (vòng cầm cần đọc alpha lúc chạy)

    static readonly Color32 TextMain = UiSceneBuilder.TextMain, Shadow = UiSceneBuilder.Shadow, Gold = UiSceneBuilder.Gold;

    [MenuItem("BienDao/Dựng lại (đã chạy)/Giao diện/8. Cài đặt + Joystick + Dấu chạm")]
    static void BuildAll()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        if (!UiSceneBuilder.EnsureTmp()) return;
        if (UiSceneBuilder.Font("BienDaoPixel") == null) UiSceneBuilder.BuildFonts();
        if (UiSceneBuilder.Font("BienDaoPixel") == null) return;

        bool exists = Object.FindAnyObjectByType<SettingsView>(FindObjectsInactive.Include) != null
                      || Object.FindAnyObjectByType<JoystickView>(FindObjectsInactive.Include) != null
                      || Object.FindAnyObjectByType<TapMarkerView>(FindObjectsInactive.Include) != null;
        if (exists && !EditorUtility.DisplayDialog("Dựng lại?", "Scene đã có Cài đặt / Joystick / Dấu chạm. Xoá bản cũ và dựng lại?", "Dựng lại", "Huỷ"))
            return;

        PixelCanvas.Filter = null;
        ArtBaker.BeginBatch();
        try
        {
            var ui = UiSceneBuilder.EnsureCanvas();
            Cleanup(ui);
            var s1 = BuildSettings(ui);
            BuildJoystick(ui);
            BuildTap(ui);
            // hộp xác nhận luôn là bảng trên cùng
            var confirm = Object.FindAnyObjectByType<ConfirmView>(FindObjectsInactive.Include);
            if (confirm != null) confirm.transform.SetAsLastSibling();

            ArtBaker.EnsureAtlas(SetDir + "/Settings.spriteatlas", SetDir);
            ArtBaker.EnsureAtlas(CtlDir + "/Controls.spriteatlas", CtlDir);
            EditorSceneManager.MarkSceneDirty(s1.gameObject.scene);
            EditorSceneManager.SaveScene(s1.gameObject.scene);
            Selection.activeGameObject = s1.gameObject;
            Debug.Log("[BienDao] Đã dựng Cài đặt (UI/View/Settings + nút bánh răng), Joystick (UI/View/Joystick, OnScreenStick) và Dấu chạm (TapMarkers + nút Về bờ).");
        }
        finally { ArtBaker.EndBatch(); }
    }

    static void Cleanup(UiCanvas ui)
    {
        foreach (var o in new Object[] { Object.FindAnyObjectByType<SettingsView>(FindObjectsInactive.Include),
                                         Object.FindAnyObjectByType<JoystickView>(FindObjectsInactive.Include),
                                         Object.FindAnyObjectByType<TapMarkerView>(FindObjectsInactive.Include) })
            if (o != null) Undo.DestroyObjectImmediate(((Component)o).gameObject);
        Kill(ui.safeArea, "SettingsButton"); Kill(ui.safeArea, "HomeLabel"); Kill(ui.view, "HomeButton");
    }

    static void Kill(Transform parent, string n)
    {
        var t = parent != null ? parent.Find(n) : null;
        if (t != null) Undo.DestroyObjectImmediate(t.gameObject);
    }

    // ---- tiện ích ----
    static Sprite Bake(PixelCanvas c, string dir, string n) => UiSceneBuilder.Bake(c, dir + "/" + n + ".png");

    static Image Img(Transform parent, string n, Sprite sp, float x, float y, float w, float h, bool ray)
    {
        var rt = UiSceneBuilder.Rect(n, parent);
        UiSceneBuilder.PlaceTL(rt, x, y, w, h);
        var im = rt.gameObject.AddComponent<Image>();
        im.sprite = sp; im.raycastTarget = ray;
        return im;
    }

    static Image Solid(Transform parent, string n, float x, float y, float w, float h, Color32 col, bool ray = false)
    {
        var im = Img(parent, n, null, x, y, w, h, ray);
        im.color = col;
        return im;
    }

    static Button Btn(Image g)
    {
        var b = g.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None; b.targetGraphic = g;
        return b;
    }

    static void Resync(PixelText px) { px.enabled = false; px.enabled = true; }

    // =====================================================================
    //  CÀI ĐẶT
    // =====================================================================
    static SettingsView BuildSettings(UiCanvas ui)
    {
        const int W = SettingsUI.W, H = SettingsUI.H;
        Color32 on = new Color32(62, 150, 84, 255), off = new Color32(70, 74, 92, 255);
        Color32 textDim = InventoryArt.TextDim;

        // ---- hình ----
        var gear = Bake(SettingsUI.ButtonArt(), SetDir, "GearButton");
        var close = Bake(SettingsUI.CloseArt(), SetDir, "Close");
        var tapOn = Bake(SettingsUI.CardArt(false, true), SetDir, "CardTap_On");
        var tapOff = Bake(SettingsUI.CardArt(false, false), SetDir, "CardTap_Off");
        var joyOn = Bake(SettingsUI.CardArt(true, true), SetDir, "CardJoy_On");
        var joyOff = Bake(SettingsUI.CardArt(true, false), SetDir, "CardJoy_Off");
        var check = Bake(SettingsUI.CheckArt(), SetDir, "Check");
        var divider = Bake(SettingsUI.DividerArt(), SetDir, "Divider");
        var discs = new Sprite[2];
        for (int t = 0; t < 2; t++)
        {
            var c = new PixelCanvas(12, 12);
            SettingsUI.DiscDraw(c, 0, 0, t == 0 ? SettingsUI.DiscLabel0 : SettingsUI.DiscLabel1);
            discs[t] = Bake(c, SetDir, "Disc_" + t);
        }
        var seekC = new PixelCanvas(SettingsUI.SeekRect.width, 5);
        SettingsUI.SeekBarDraw(seekC, 0, 0, SettingsUI.SeekRect.width);
        var seek = Bake(seekC, SetDir, "SeekBar");
        Sprite Glyph(string n, int w, int h, bool main, System.Action<PixelCanvas, RectInt> glyph)
        {
            var c = new PixelCanvas(w, h);
            var r = new RectInt(0, 0, w, h);
            SettingsUI.IconButton(c, r, main);
            glyph(c, r);
            return Bake(c, SetDir, n);
        }
        var prev = Glyph("BtnPrev", 18, 14, false, SettingsUI.PrevGlyph);
        var next = Glyph("BtnNext", 18, 14, false, SettingsUI.NextGlyph);
        var play = Glyph("BtnPlay", 22, 16, true, SettingsUI.PlayGlyph);
        var pause = Glyph("BtnPause", 22, 16, true, SettingsUI.PauseGlyph);
        Sprite Icon(string n, System.Action<PixelCanvas, RectInt> draw)
        {
            var c = new PixelCanvas(14, 12);
            draw(c, new RectInt(0, 0, 12, 12));
            return Bake(c, SetDir, n);
        }
        var noteOn = Icon("Note_On", (c, r) => SettingsUI.NoteIcon(c, r, false));
        var noteOff = Icon("Note_Muted", (c, r) => SettingsUI.NoteIcon(c, r, true));
        var spkOn = Icon("Speaker_On", (c, r) => SettingsUI.SpeakerIcon(c, r, false));
        var spkOff = Icon("Speaker_Muted", (c, r) => SettingsUI.SpeakerIcon(c, r, true));
        var barMusic = new Sprite[4]; var barSfx = new Sprite[4]; var barOff = new Sprite[4];
        for (int i = 0; i < 4; i++)
        {
            Sprite Bar(string n, bool isOn, Color32 col)
            {
                var c = new PixelCanvas(17, 15);
                SettingsUI.VolumeBar(c, new RectInt(0, 0, 17, 15), i, isOn, col);
                return Bake(c, SetDir, n + "_" + i);
            }
            barMusic[i] = Bar("Vol_Music", true, SettingsUI.MusicC);
            barSfx[i] = Bar("Vol_Sfx", true, SettingsUI.SfxC);
            barOff[i] = Bar("Vol_Off", false, SettingsUI.MusicC);
        }
        var tutOn = UiSceneBuilder.ButtonSprite(on);
        var tutOff = UiSceneBuilder.ButtonSprite(off);

        // ---- nút bánh răng: góc trên-phải vùng an toàn, ngang hàng ô tiền (cách mép 4 px) ----
        var gearRt = UiSceneBuilder.Rect("SettingsButton", ui.safeArea);
        Undo.RegisterCreatedObjectUndo(gearRt.gameObject, "SettingsButton");
        UiSceneBuilder.Place(gearRt, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-4, -11), new Vector2(SettingsUI.BtnW, SettingsUI.BtnH));
        var gearImg = gearRt.gameObject.AddComponent<Image>();
        gearImg.sprite = gear;
        var gearBtn = Btn(gearImg);
        var gearGroup = gearRt.gameObject.AddComponent<CanvasGroup>();

        // ---- bảng ----
        var panel = UiSceneBuilder.Panel("Settings", W, H, 10, InventoryArt.Frame, out var body);
        panel.dimAlpha = 0.6f;
        var dc = panel.dim.color; dc.a = 0.6f; panel.dim.color = dc;
        var v = panel.gameObject.AddComponent<SettingsView>();
        v.panel = panel;
        v.gearButton = gearBtn; v.gearGroup = gearGroup;

        UiSceneBuilder.ShadowText(body, "Title", "Cài đặt", 23, 3, 80, TextAlignmentOptions.TopLeft, TextMain, Shadow);
        var closeImg = Img(body, "CloseButton", close, InventoryArt.CloseRect.x, InventoryArt.CloseRect.y, 12, 12, true);
        v.closeButton = Btn(closeImg);
        var outside = Btn(panel.dim);
        v.outsideButton = outside;

        // điều khiển
        UiSceneBuilder.ShadowText(body, "ControlLabel", "Điều khiển", 8, 22, 100, TextAlignmentOptions.TopLeft, TextMain, Shadow);
        Image Card(string n, RectInt r, Sprite sp, string title, string sub, bool selected, out PixelText titleText, out GameObject chk)
        {
            var im = Img(body, n, sp, r.x, r.y, r.width, r.height, true);
            titleText = UiSceneBuilder.ShadowText(im.transform, "Title", title, 0, 50, r.width, TextAlignmentOptions.Top, selected ? Gold : TextMain, Shadow);
            UiSceneBuilder.ShadowText(im.transform, "Sub", sub, 0, 62, r.width, TextAlignmentOptions.Top, textDim, Shadow);
            var ci = Img(im.transform, "Check", check, r.width - 9, -3, 9, 10, false);
            chk = ci.gameObject;
            chk.SetActive(selected);
            return im;
        }
        var tapImg = Card("TapCard", SettingsUI.CardTap, tapOn, "Chỉ điểm", "chạm · giữ", true, out var tapTitle, out var tapChk);
        var joyImg = Card("JoystickCard", SettingsUI.CardJoy, joyOff, "Joystick", "kéo cần", false, out var joyTitle, out var joyChk);
        v.tapCard = Btn(tapImg); v.joyCard = Btn(joyImg);
        v.tapImage = tapImg; v.joyImage = joyImg;
        v.tapOn = tapOn; v.tapOff = tapOff; v.joyOn = joyOn; v.joyOff = joyOff;
        v.tapCheck = tapChk; v.joyCheck = joyChk;
        v.tapTitle = tapTitle; v.joyTitle = joyTitle;
        v.titleOn = Gold; v.titleOff = TextMain;

        // hướng dẫn
        UiSceneBuilder.ShadowText(body, "TutorialLabel", "Hướng dẫn", 8, SettingsUI.TutRect.y + 1, 80, TextAlignmentOptions.TopLeft, TextMain, Shadow);
        v.tutButton = UiSceneBuilder.MakeButton(body, "TutorialButton", SettingsUI.TutRect, on, "Bật", TextMain, out var tutImg, out var tutText);
        v.tutImage = tutImg; v.tutLabel = tutText; v.tutOn = tutOn; v.tutOff = tutOff;
        v.tutLabelOn = TextMain; v.tutLabelOff = new Color32(170, 176, 196, 255);
        v.tutShadowOn = UiSceneBuilder.Mul(on, 0.45f); v.tutShadowOff = UiSceneBuilder.Mul(off, 0.45f);

        // âm thanh
        Img(body, "Divider", divider, 10, 137, W - 20, 1, false);
        var discImg = Img(body, "Disc", discs[0], SettingsUI.DiscRect.x, SettingsUI.DiscRect.y, 12, 12, false);
        var sr = SettingsUI.SeekRect;
        var seekImg = Img(body, "SeekBar", seek, sr.x, sr.y, sr.width, sr.height, false);
        var fill = Solid(seekImg.transform, "Fill", 1, 1, 40, sr.height - 2, SettingsUI.MusicC);
        var knob = Solid(seekImg.transform, "Knob", 40, -1, 3, sr.height + 2, SettingsUI.IconC);
        var hit = Solid(body, "SeekHit", sr.x, sr.y - 4, sr.width, sr.height + 8, new Color32(255, 255, 255, 0), true);
        v.seekButton = Btn(hit);
        v.disc = discImg; v.discs = discs;
        v.seekBar = seekImg.rectTransform; v.seekFill = fill.rectTransform; v.seekKnob = knob.rectTransform;

        Image Transport(string n, RectInt r, Sprite sp, out Button b)
        {
            var im = Img(body, n, sp, r.x, r.y, r.width, r.height, true);
            b = Btn(im);
            return im;
        }
        Transport("PrevButton", SettingsUI.PrevRect, prev, out var prevB);
        var playImg = Transport("PlayButton", SettingsUI.PlayRect, pause, out var playB);
        Transport("NextButton", SettingsUI.NextRect, next, out var nextB);
        v.prevButton = prevB; v.playButton = playB; v.nextButton = nextB;
        v.playImage = playImg; v.playSprite = play; v.pauseSprite = pause;

        var mi = Img(body, "MusicIcon", noteOn, SettingsUI.MusicIcon.x, SettingsUI.MusicIcon.y, 14, 12, true);
        var si = Img(body, "SfxIcon", spkOn, SettingsUI.SfxIcon.x, SettingsUI.SfxIcon.y, 14, 12, true);
        v.musicIcon = Btn(mi); v.sfxIcon = Btn(si);
        v.musicIconImage = mi; v.sfxIconImage = si;
        v.musicOnSprite = noteOn; v.musicMutedSprite = noteOff; v.sfxOnSprite = spkOn; v.sfxMutedSprite = spkOff;
        v.musicBars = new Button[4]; v.sfxBars = new Button[4]; v.musicBarImages = new Image[4]; v.sfxBarImages = new Image[4];
        for (int i = 0; i < 4; i++)
        {
            var a = SettingsUI.VolBar(0, i); var b = SettingsUI.VolBar(1, i);
            v.musicBarImages[i] = Img(body, "MusicBar" + (i + 1), i < 3 ? barMusic[i] : barOff[i], a.x, a.y, 17, 15, true);
            v.sfxBarImages[i] = Img(body, "SfxBar" + (i + 1), i < 3 ? barSfx[i] : barOff[i], b.x, b.y, 17, 15, true);
            v.musicBars[i] = Btn(v.musicBarImages[i]); v.sfxBars[i] = Btn(v.sfxBarImages[i]);
        }
        v.musicBarOn = barMusic; v.sfxBarOn = barSfx; v.barOff = barOff;

        panel.previewInEditor = false;
        EditorUtility.SetDirty(v);
        return v;
    }

    // =====================================================================
    //  JOYSTICK (OnScreenStick)
    // =====================================================================
    static void BuildJoystick(UiCanvas ui)
    {
        const int BaseSize = VirtualJoystick.BaseSize, KnobSize = VirtualJoystick.KnobSize;
        var baseIdle = Bake(VirtualJoystick.BaseArt(false), CtlDir, "JoystickBase_Idle");
        var baseActive = Bake(VirtualJoystick.BaseArt(true), CtlDir, "JoystickBase_Active");
        var knobIdle = Bake(VirtualJoystick.KnobArt(false), CtlDir, "JoystickKnob_Idle");
        var knobActive = Bake(VirtualJoystick.KnobArt(true), CtlDir, "JoystickKnob_Active");

        // vòng cầm: đĩa trắng bán kính 42 (trong suốt khi dùng) – cần đọc alpha nên để ngoài atlas
        var grabC = new PixelCanvas(84, 84);
        for (int y = 0; y < 84; y++)
            for (int x = 0; x < 84; x++)
            {
                float dx = x + 0.5f - 42f, dy = y + 0.5f - 42f;
                if (dx * dx + dy * dy <= 42f * 42f) grabC.Set(x, y, new Color32(255, 255, 255, 255));
            }
        var grab = Bake(grabC, RawDir, "GrabCircle");
        var imp = (TextureImporter)AssetImporter.GetAtPath(RawDir + "/GrabCircle.png");
        if (!imp.isReadable) { imp.isReadable = true; imp.SaveAndReimport(); grab = AssetDatabase.LoadAssetAtPath<Sprite>(RawDir + "/GrabCircle.png"); }

        // ô rỗng nằm GIỮA Canvas (OnScreenStick so toạ độ chạm với anchoredPosition của núm → núm phải neo giữa Canvas)
        var root = UiSceneBuilder.Rect("Joystick", ui.view);
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Joystick");
        UiSceneBuilder.Place(root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var group = root.gameObject.AddComponent<CanvasGroup>();
        var jv = root.gameObject.AddComponent<JoystickView>();
        float restY = -ui.view.sizeDelta.y / 2f + jv.marginBottom + BaseSize / 2f;

        var bs = UiSceneBuilder.Rect("Base", root);
        UiSceneBuilder.Place(bs, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, restY), new Vector2(BaseSize, BaseSize));
        var bi = bs.gameObject.AddComponent<Image>(); bi.sprite = baseIdle; bi.raycastTarget = false;

        var kn = UiSceneBuilder.Rect("Knob", root);
        UiSceneBuilder.Place(kn, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, restY), new Vector2(KnobSize, KnobSize));
        var ki = kn.gameObject.AddComponent<Image>(); ki.sprite = knobIdle; ki.raycastTarget = false;
        var stick = kn.gameObject.AddComponent<OnScreenStick>();
        var so = new SerializedObject(stick);          // (không gán qua property: controlPath = ... sẽ dựng thiết bị ngay trong Editor)
        so.FindProperty("m_ControlPath").stringValue = "<Joystick>/stick";
        so.FindProperty("m_MovementRange").floatValue = jv.movementRange;
        so.FindProperty("m_Behaviour").enumValueIndex = (int)OnScreenStick.Behaviour.ExactPositionWithStaticOrigin;
        so.ApplyModifiedPropertiesWithoutUndo();

        var ga = UiSceneBuilder.Rect("GrabArea", kn);
        UiSceneBuilder.Place(ga, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(jv.grabRadius * 2f, jv.grabRadius * 2f));
        var gi = ga.gameObject.AddComponent<Image>();
        gi.sprite = grab; gi.color = new Color(1, 1, 1, 0); gi.raycastTarget = true; gi.alphaHitTestMinimumThreshold = 0.5f;

        jv.group = group; jv.baseImage = bi; jv.knobImage = ki; jv.stick = stick; jv.grabArea = ga;
        jv.baseIdle = baseIdle; jv.baseActive = baseActive; jv.knobIdle = knobIdle; jv.knobActive = knobActive;
        root.SetAsFirstSibling();                       // dưới mọi nút / bảng khác
        EditorUtility.SetDirty(jv);
    }

    // =====================================================================
    //  DẤU CHẠM / ĐƯỜNG ĐI + NÚT VỀ BỜ
    // =====================================================================
    static void BuildTap(UiCanvas ui)
    {
        var ring = new Sprite[TapMove.RingFrames];
        for (int f = 0; f < ring.Length; f++) ring[f] = Bake(TapMove.RingArt(f), CtlDir, "TapRing_" + f);
        var centerDot = Bake(TapMove.DotArt(true), CtlDir, "TapCenter");
        var pathDot = Bake(TapMove.DotArt(false), CtlDir, "TapDot");
        var homeIdle = Bake(TapMove.HomeArt(false), CtlDir, "HomeButton_Idle");
        var homeActive = Bake(TapMove.HomeArt(true), CtlDir, "HomeButton_Active");
        var ld = new PixelCanvas(4, 4);
        ld.Rect(1, 1, 2, 2, new Color32(255, 214, 80, 255));
        ld.Outline(InventoryArt.Ink);
        var labelDot = Bake(ld, CtlDir, "HomeLabelDot");

        // ---- thế giới ----
        var unlit = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/SpriteUnlit.mat");
        var root = new GameObject("TapMarkers");
        Undo.RegisterCreatedObjectUndo(root, "TapMarkers");
        var tv = root.AddComponent<TapMarkerView>();
        SpriteRenderer Sr(string n, Sprite sp, Vector3 pos)
        {
            var go = new GameObject(n);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp; sr.sharedMaterial = unlit; sr.sortingOrder = 0;
            return sr;
        }
        tv.ring = Sr("Ring", ring[0], Vector3.zero);
        tv.center = Sr("Center", centerDot, Vector3.zero);
        tv.dots = new SpriteRenderer[TapMove.MaxDots];
        for (int i = 0; i < tv.dots.Length; i++) tv.dots[i] = Sr("Dot_" + i.ToString("00"), pathDot, new Vector3(-(i + 1) * TapMove.DotGap / BeachLayout.PPU, 0, 0));
        tv.ringFrames = ring; tv.centerDot = centerDot; tv.pathDot = pathDot;
        tv.ringPeriod = TapMove.RingPeriod; tv.dotGap = TapMove.DotGap;

        // ---- nút Về bờ: cột phải, ngay dưới nút album (balo cao 36 → khe 2 → album → khe 2) ----
        var home = UiSceneBuilder.Rect("HomeButton", ui.view);
        Undo.RegisterCreatedObjectUndo(home.gameObject, "HomeButton");
        float below = InventoryArt.HudH + UiKit.AlbumGap + AlbumUI.BtnH + UiKit.AlbumGap;
        UiSceneBuilder.Place(home, new Vector2(1, 0.575f), new Vector2(1, 1), new Vector2(-4, 32 - below), new Vector2(TapMove.HomeW, TapMove.HomeH));
        var hi = home.gameObject.AddComponent<Image>(); hi.sprite = homeIdle;
        var hb = Btn(hi);
        var hg = home.gameObject.AddComponent<CanvasGroup>();
        tv.homeButton = hb; tv.homeImage = hi; tv.homeIdle = homeIdle; tv.homeActive = homeActive; tv.homeGroup = hg;

        // ---- "Đang về bờ" + 3 chấm nhảy: giữa-đầu màn hình, dưới thanh máu thuyền ----
        const string label = "Đang về bờ";
        int labelW = PixelFont.Measure(label) + 2;
        float total = labelW + 2 + 3 * 4;
        float left = -total / 2f;
        float bottom = 12 + SeaHud.BarH + 14;                       // đáy dòng chữ, tính xuống từ mép trên vùng an toàn
        var lr = UiSceneBuilder.Rect("HomeLabel", ui.safeArea);
        Undo.RegisterCreatedObjectUndo(lr.gameObject, "HomeLabel");
        UiSceneBuilder.Place(lr, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
        void At(RectTransform r, float x, float y, float w, float h)
        {
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 1);
            r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(w, h);
        }
        var txt = UiSceneBuilder.OutlinedText("Label", lr, label, new Color32(255, 214, 80, 255), TextAlignmentOptions.TopLeft, "BienDaoPixel-Outline8");
        float spriteLeft = Mathf.Round(left + labelW / 2f) - Mathf.Floor(labelW / 2f);
        At(txt.rectTransform, spriteLeft + 1, bottom - 13, labelW, 13);
        Resync(txt.GetComponent<PixelText>());
        tv.labelDots = new RectTransform[3];
        for (int i = 0; i < 3; i++)
        {
            var d = Img(lr, "Dot" + i, labelDot, 0, 0, 4, 4, false);
            At(d.rectTransform, Mathf.Round(left + labelW + 1 + i * 4), bottom - 7, 4, 4);
            tv.labelDots[i] = d.rectTransform;
        }
        tv.labelRoot = lr.gameObject;
        EditorUtility.SetDirty(tv);
    }
}
