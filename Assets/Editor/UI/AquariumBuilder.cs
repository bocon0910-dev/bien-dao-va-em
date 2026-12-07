using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Beach;
using Beach.Pixel;
using Beach.UI;
using Beach.EditorTools;
using static Beach.Pixel.Pal;

/// Menu BienDao/Dựng lại (đã chạy)/Giao diện/10. Thủy cung: xuất mọi hình của thủy cung (toà nhà ngoài đảo, căn phòng bên trong, nút, dấu đích…) ra PNG
/// + asset AquariumArtAsset, rồi dựng trong scene:
///  - Canvas  UI/View/AquariumView  (nút chỉnh sửa, bảng "Chỉnh sửa bể", ô nhắc chữ),
///  - Main Camera/AquariumRoom + AquariumStage (các lớp căn phòng, đồ đạc, bong bóng, cá, dấu đích – rong / tia sáng / vệt sáng lặp bằng Animator),
///  - World/Aquarium/… (khu đất, toà nhà, quầng sáng, bụi; logic ở Systems/AquariumSite) và gán tham chiếu vào AquariumUI / AquariumSite.
/// Chạy lại được (hỏi trước khi dựng lại). Chỉ phần vẽ bằng code nằm trong menu này; lúc chơi game chỉ dùng PNG.
static class AquariumBuilder
{
    const string Dir = "Assets/Art/Aquarium";
    const string AnimDir = "Assets/Art/Aquarium/Anim";
    const string AssetPath = "Assets/Resources/Aquarium/AquariumArt.asset";
    const string Menu = "BienDao/Dựng lại (đã chạy)/Giao diện/10. Thủy cung";

    // thứ tự vẽ các lớp căn phòng (khớp hằng số trong AquariumRoom / AquariumUI)
    const int OBack = 2900, OKelpRear = 2901, ODecor = 2902, OKelp = 2903, OBubble = 2916, OLight = 2917, OGlass = 2918,
              OGlare = 2919, OCaustic = 2920, OGlow = 3135, OFloorDecal = 2921, OBackdrop = 2899, OExit = 3137, OFish0 = 2904;
    const int PanelW = InventoryArtW, PanelH = 228, SlotW = 30, SlotH = 24, Cols = 4, PerPage = 12;
    const int InventoryArtW = 136;       // = InventoryArt.PanelW
    const int TankTop = 34, BagTop = 128;
    const float PanelUp = 4f;            // = -PanelCy (PanelCy = -4: bảng hơi cao hơn tâm màn hình)

    [MenuItem(Menu)]
    static void Build()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        if (!UiSceneBuilder.EnsureTmp()) return;
        if (UiSceneBuilder.Font("BienDaoPixel") == null) UiSceneBuilder.BuildFonts();

        bool exists = Object.FindAnyObjectByType<AquariumView>(FindObjectsInactive.Include) != null
                      || GameObject.Find("AquariumRoom") != null;
        if (exists && !EditorUtility.DisplayDialog("Thủy cung", "Đã có thủy cung trong scene. Dựng lại (xoá bản cũ, chỉnh tay sẽ mất)?", "Dựng lại", "Hủy")) return;

        PixelCanvas.Filter = null;
        ArtBaker.BeginBatch();
        try
        {
            var art = BakeArt();
            var ui = BakeUi();
            DeleteOld();
            BuildCanvas(art, ui);
            BuildRoom(art);
            BuildSite(art);
            ArtBaker.EnsureAtlas(Dir + "/Aquarium.spriteatlas", Dir);
            var confirm = Object.FindAnyObjectByType<ConfirmView>(FindObjectsInactive.Include);
            if (confirm != null) confirm.transform.SetAsLastSibling();      // hộp xác nhận luôn trên cùng
            var sc = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(sc);
            EditorSceneManager.SaveScene(sc);
            Debug.Log("[BienDao] Đã xuất hình thủy cung ra " + Dir + " và dựng trong scene (UI/View/AquariumView, Main Camera/AquariumRoom, World/Aquarium + Systems/AquariumSite).");
        }
        finally { PixelCanvas.Filter = null; ArtBaker.EndBatch(); }
    }

    // =====================================================================
    //  XUẤT HÌNH
    // =====================================================================
    static Sprite B(PixelCanvas c, string name, float px, float py) => ArtBaker.Bake(c.ToSprite(px, py), Dir + "/" + name + ".png");
    static Sprite BC(PixelCanvas c, string name) => B(c, name, c.W / 2f, c.H / 2f);

    static Sprite[] Frames(int n, System.Func<int, PixelCanvas> f, string name, float px, float py)
    {
        var r = new Sprite[n];
        for (int i = 0; i < n; i++) r[i] = B(f(i), name + "_" + i, px, py);
        return r;
    }

    static AquariumArtAsset BakeArt()
    {
        var a = LoadOrCreateAsset();
        float cx = AquariumArt.InW / 2f, cy = AquariumArt.InH / 2f;

        // ---- ngoài đảo: khu đất + toà nhà (Đảo Dừa / Đảo Băng phủ tuyết như AquariumSite cũ) ----
        a.plotBeach = B(AquariumArt.Plot(), "plot_beach", AquariumArt.PlotW / 2, AquariumArt.PlotH);
        a.buildingBeach = B(AquariumArt.Building(), "building_beach", AquariumArt.BuildW / 2, AquariumArt.BuildH);
        float cover = BeachArt.FrostCover; int seed = BeachArt.FrostSeed;
        try
        {
            BeachArt.FrostCover = 0.45f; BeachArt.FrostSeed = 17;
            PixelCanvas.Filter = BeachArt.FrostFilter;
            var pi = AquariumArt.Plot().ToSprite(AquariumArt.PlotW / 2, AquariumArt.PlotH);
            var bi = AquariumArt.Building().ToSprite(AquariumArt.BuildW / 2, AquariumArt.BuildH);
            PixelCanvas.Filter = null;
            a.plotIce = ArtBaker.Bake(pi, Dir + "/plot_ice.png");
            a.buildingIce = ArtBaker.Bake(bi, Dir + "/building_ice.png");
        }
        finally { PixelCanvas.Filter = null; BeachArt.FrostCover = cover; BeachArt.FrostSeed = seed; }
        a.buildingGlow = B(AquariumArt.BuildingGlow(), "building_glow", AquariumArt.BuildW / 2, AquariumArt.BuildH);
        var dc = new PixelCanvas(3, 3);
        dc.Rect(0, 1, 3, 1, C(222, 206, 170)); dc.Rect(1, 0, 1, 3, C(222, 206, 170));
        a.dust = B(dc, "dust", 1, 1);

        // ---- bên trong: nền (kèm bảng tên đảo) + lớp tĩnh ----
        foreach (IslandId id in new[] { IslandId.Beach, IslandId.Ice })
        {
            var back = AquariumArt.RoomBack();
            DrawPlaque(back, id);
            var s = B(back, "room_back_" + (id == IslandId.Ice ? "ice" : "beach"), cx, cy);
            if (id == IslandId.Ice) a.roomBackIce = s; else a.roomBackBeach = s;
        }
        a.tankDecor = B(AquariumArt.TankDecor(), "tank_decor", cx, cy);
        a.glass = B(AquariumArt.Glass(), "tank_glass", cx, cy);
        a.tankGlow = B(AquariumArt.TankGlow(), "tank_glow", cx, cy);
        var bd = new PixelCanvas(4, 4);
        bd.Rect(0, 0, 4, 4, C(10, 8, 14));
        a.backdrop = B(bd, "backdrop", 2, 2);

        // ---- bên trong: hoạt ảnh ----
        a.kelp = Frames(AquariumArt.KelpFrames, AquariumArt.Kelp, "kelp", cx, cy);
        a.kelpRear = Frames(AquariumArt.KelpFrames, AquariumArt.KelpRear, "kelp_rear", cx, cy);
        a.light = Frames(AquariumArt.LightFrames, AquariumArt.TankLight, "tank_light", cx, cy);
        a.caustic = Frames(AquariumArt.CausticFrames, AquariumArt.FloorCaustics, "floor_caustic", cx, cy);
        a.glare = Frames(AquariumArt.GlareFrames, AquariumArt.Glare, "glare", 0, 0);          // góc trên trái = GlassRect
        a.bubbles = new Sprite[4];
        for (int s = 1; s <= 4; s++) { var bc = AquariumArt.Bubble(s); a.bubbles[s - 1] = BC(bc, "bubble_" + s); }
        a.props = new AquariumArtAsset.Prop[AquariumArt.PropCount];
        for (int i = 0; i < a.props.Length; i++)
        {
            int n = Mathf.Max(1, AquariumArt.PropFrames[i]);
            var p = new AquariumArtAsset.Prop { name = AquariumArt.PropNames[i], frames = new Sprite[n] };
            for (int f = 0; f < n; f++)
            {
                var c = AquariumArt.Prop(i, f);
                p.frames[f] = B(c, "prop_" + p.name + "_" + f, c.W / 2, c.H);                 // giữa mép dưới = chân
            }
            a.props[i] = p;
        }

        // ---- giao diện trong phòng ----
        a.exitBadgeA = B(AquariumArt.ExitBadge(false), "exit_badge_0", AquariumArt.BadgeW / 2, AquariumArt.BadgeH - 1);
        a.exitBadgeB = B(AquariumArt.ExitBadge(true), "exit_badge_1", AquariumArt.BadgeW / 2, AquariumArt.BadgeH - 1);
        a.editButton = BC(AquariumArt.EditButton(), "edit_button");
        a.ringFrames = new Sprite[AquariumRoom.RingFrameCount];
        for (int f = 0; f < a.ringFrames.Length; f++) a.ringFrames[f] = BC(AquariumRoom.RingCanvas(f), "tap_ring_" + f);
        a.centerDot = B(AquariumRoom.DotCanvas(true), "tap_center", 1.5f, 1.5f);
        a.pathDot = B(AquariumRoom.DotCanvas(false), "tap_dot", 1.5f, 1.5f);

        // nhân vật + đèn cửa: KHÔNG xuất hình mới – trỏ tới đúng PNG đã có (một nguồn duy nhất)
        string[] dirs = { "Down", "Up", "Right", "Left" };
        a.avatarFrames = new Sprite[AquariumArtAsset.AvatarDirs * AquariumArtAsset.AvatarFramesPerDir];
        for (int d = 0; d < AquariumArtAsset.AvatarDirs; d++)
            for (int f = 0; f < AquariumArtAsset.AvatarFramesPerDir; f++)
                a.avatarFrames[d * AquariumArtAsset.AvatarFramesPerDir + f] =
                    AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/Player/Player_" + dirs[d] + "_" + f + ".png");
        if (!a.AvatarReady) Debug.LogWarning("[BienDao] Thủy cung: thiếu PNG nhân vật – hãy chạy BienDao/Dựng lại (đã chạy)/Tạo prefab nhân vật (Player) rồi chạy lại menu này.");
        a.doorLightCookie = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Lights/LightCookie40.png");
        if (a.doorLightCookie == null) Debug.LogWarning("[BienDao] Thủy cung: thiếu Assets/Art/Lights/LightCookie40.png (chạy lại menu dựng bản đồ).");
        EditorUtility.SetDirty(a);
        AssetDatabase.SaveAssets();
        return a;
    }

    /// Bảng tên đảo trên nền phòng – y hệt AquariumUI.ArtSteps.
    static void DrawPlaque(PixelCanvas b, IslandId id)
    {
        var pr = AquariumArt.PlaqueRect;
        string n = "Thủy cung " + Islands.Name(id);
        int tw = PixelFont.Measure(n);
        if (tw > pr.width - 4) n = "Thủy cung";
        tw = PixelFont.Measure(n);
        PixelFont.DrawShadowed(b, n, pr.x + (pr.width - tw) / 2, pr.y + (pr.height - 7) / 2 - PixelFont.Above, C(70, 44, 16), C(255, 236, 170));
    }

    static AquariumArtAsset LoadOrCreateAsset()
    {
        EnsureFolder("Assets/Resources/Aquarium");
        var a = AssetDatabase.LoadAssetAtPath<AquariumArtAsset>(AssetPath);
        if (a == null)
        {
            a = ScriptableObject.CreateInstance<AquariumArtAsset>();
            AssetDatabase.CreateAsset(a, AssetPath);
        }
        return a;
    }

    static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string[] parts = folder.Split('/');
        string cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = cur + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
    }

    // ---- hình giao diện của bảng ----
    class UiSprites { public Sprite close, slotEdge, edit; }

    static UiSprites BakeUi()
    {
        var u = new UiSprites();
        // nút đóng đỏ 12×12 có dấu X (y hệt InventoryArt.Header)
        var c = new PixelCanvas(12, 12);
        c.Rect(1, 0, 10, 12, C(176, 52, 60));
        c.Rect(0, 1, 12, 10, C(176, 52, 60));
        c.Rect(1, 10, 10, 1, C(126, 30, 44));
        for (int i = 0; i < 6; i++) { c.Set(3 + i, 3 + i, InventoryArt.TextMain); c.Set(8 - i, 3 + i, InventoryArt.TextMain); }
        u.close = UiSceneBuilder.Bake(c, Dir + "/Ui/close_button.png");
        // viền ô cá: hình trắng bo góc 1 px (nhuộm theo độ hiếm), 9-slice
        var e = new PixelCanvas(3, 3);
        var w = C(255, 255, 255);
        e.Rect(1, 0, 1, 3, w); e.Rect(0, 1, 3, 1, w);
        u.slotEdge = UiSceneBuilder.BakeSliced(e, Dir + "/Ui/slot_edge.png", new Vector4(1, 1, 1, 1));
        u.edit = AssetDatabase.LoadAssetAtPath<AquariumArtAsset>(AssetPath).editButton;
        return u;
    }

    // =====================================================================
    //  DỌN BẢN CŨ
    // =====================================================================
    static void DeleteOld()
    {
        foreach (var v in Object.FindObjectsByType<AquariumView>(FindObjectsInactive.Include))
            if (v != null) Undo.DestroyObjectImmediate(v.gameObject);
        foreach (var n in new[] { "AquariumRoom", "AquariumStage" })
        {
            var go = GameObject.Find(n);
            while (go != null) { Undo.DestroyObjectImmediate(go); go = GameObject.Find(n); }
        }
        var site = Object.FindAnyObjectByType<AquariumSite>(FindObjectsInactive.Include);
        if (site != null)
            for (int i = site.transform.childCount - 1; i >= 0; i--) Undo.DestroyObjectImmediate(site.transform.GetChild(i).gameObject);
        var home = GameObject.Find(SceneRoots.AquariumPath);           // hình ngoài đảo (World/Aquarium)
        if (home != null) Undo.DestroyObjectImmediate(home);
        if (AssetDatabase.IsValidFolder(AnimDir)) AssetDatabase.DeleteAsset(AnimDir);
    }

    // =====================================================================
    //  CANVAS: nút chỉnh sửa + bảng + ô nhắc
    // =====================================================================
    static void BuildCanvas(AquariumArtAsset art, UiSprites u)
    {
        var canvas = UiSceneBuilder.EnsureCanvas();
        var root = UiSceneBuilder.Rect("AquariumView", canvas.view);
        Undo.RegisterCreatedObjectUndo(root.gameObject, "AquariumView");
        UiSceneBuilder.Stretch(root);
        var view = root.gameObject.AddComponent<AquariumView>();

        // --- nút chỉnh sửa (cờ lê + tua vít), chỗ nút "Về bờ" ---
        var er = UiSceneBuilder.Rect("EditButton", root);
        UiSceneBuilder.Place(er, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                             new Vector2(BeachLayout.RefW / 2f - 4 - InventoryArt.HudW / 2f, -60), new Vector2(AquariumArt.ButtonW, AquariumArt.ButtonH));
        var ei = er.gameObject.AddComponent<Image>();
        ei.sprite = u.edit;
        var eb = er.gameObject.AddComponent<Button>();
        eb.transition = Selectable.Transition.None; eb.targetGraphic = ei;
        var eg = er.gameObject.AddComponent<CanvasGroup>();
        eg.alpha = 0f; eg.blocksRaycasts = false;
        view.editRect = er; view.editButton = eb; view.editGroup = eg;

        // --- bảng chỉnh sửa ---
        var panel = UiSceneBuilder.Panel("AquariumEditPanel", PanelW, PanelH, PanelUp, InventoryArt.Frame, out var body);
        panel.transform.SetParent(root, false);
        panel.dimAlpha = 0.6f; panel.slide = 10f; panel.openTime = 0.12f;
        view.panel = panel;
        var ob = panel.dim.gameObject.AddComponent<Button>();
        ob.transition = Selectable.Transition.None; ob.targetGraphic = panel.dim;
        view.outsideButton = ob;

        UiSceneBuilder.ShadowText(body, "Title", "Chỉnh sửa bể", 23, 3, 90, TextAlignmentOptions.TopLeft, UiSceneBuilder.TextMain, UiSceneBuilder.Shadow);
        var cr = UiSceneBuilder.Rect("CloseButton", body);
        UiSceneBuilder.PlaceTL(cr, PanelW - 18, 4, 12, 12);
        var ci = cr.gameObject.AddComponent<Image>();
        ci.sprite = u.close; ci.raycastPadding = new Vector4(-3, -3, -3, -3);
        var cb = cr.gameObject.AddComponent<Button>();
        cb.transition = Selectable.Transition.None; cb.targetGraphic = ci;
        view.closeButton = cb;

        view.tankLabel = UiSceneBuilder.ShadowText(body, "TankLabel", "Trong bể 0/12", 6, TankTop - 13, 100, TextAlignmentOptions.TopLeft, UiSceneBuilder.Gold, UiSceneBuilder.Shadow);
        view.bagLabel = UiSceneBuilder.ShadowText(body, "BagLabel", "Balo 0/20", 6, BagTop - 13, 100, TextAlignmentOptions.TopLeft, UiSceneBuilder.Gold, UiSceneBuilder.Shadow);
        view.tankSlots = Slots(body, "Tank", TankTop, u.slotEdge, view.tankSlotBg);
        view.bagSlots = Slots(body, "Bag", BagTop, u.slotEdge, view.bagSlotBg);

        var dim = new Color32(150, 164, 200, 255);          // InventoryArt.TextDim
        var grey = new Color32(70, 74, 92, 255);
        view.prevButton = UiSceneBuilder.MakeButton(body, "PrevButton", new RectInt(6, PanelH - 20, 22, 14), grey, "<", UiSceneBuilder.TextMain, out _, out _);
        view.nextButton = UiSceneBuilder.MakeButton(body, "NextButton", new RectInt(PanelW - 28, PanelH - 20, 22, 14), grey, ">", UiSceneBuilder.TextMain, out _, out _);
        view.pageLabel = UiSceneBuilder.ShadowText(body, "PageLabel", "1/2", 0, PanelH - 19, PanelW, TextAlignmentOptions.Top, dim, UiSceneBuilder.Shadow);
        view.hintLabel = UiSceneBuilder.ShadowText(body, "HintLabel", view.hint, 0, PanelH - 19, PanelW, TextAlignmentOptions.Top, dim, UiSceneBuilder.Shadow);
        view.prevButton.gameObject.SetActive(false); view.nextButton.gameObject.SetActive(false);
        view.pageLabel.GetComponent<TMP_Text>().text = "";
        if (view.pageLabel.under != null) view.pageLabel.under.text = "";

        // --- ô nhắc chữ (toast): thông báo vớt / thả cá ---
        view.toast = UiSceneBuilder.Tip(root, "Toast", 1, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 122), "Đã thả vào bể");
        view.toast.hideInEditor = true;

        panel.previewInEditor = false;
        EditorUtility.SetDirty(view);
        Selection.activeGameObject = root.gameObject;
    }

    static AquariumView.Slot[] Slots(Transform body, string prefix, int top, Sprite edge, Color bgColor)
    {
        var res = new AquariumView.Slot[PerPage];
        for (int i = 0; i < PerPage; i++)
        {
            var r = new RectInt(6 + (i % Cols) * (SlotW + 2), top + (i / Cols) * (SlotH + 2), SlotW, SlotH);
            var sr = UiSceneBuilder.Rect(prefix + "Slot" + i, body);
            UiSceneBuilder.PlaceTL(sr, r.x, r.y, r.width, r.height);
            var ei = sr.gameObject.AddComponent<Image>();
            ei.sprite = edge; ei.type = Image.Type.Sliced; ei.color = (Color)InventoryArt.SlotEdge;
            var b = sr.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None; b.targetGraphic = ei;
            var bgr = UiSceneBuilder.Rect("Bg", sr);
            UiSceneBuilder.PlaceTL(bgr, 1, 1, SlotW - 2, SlotH - 2);
            var bi = bgr.gameObject.AddComponent<Image>();
            bi.color = bgColor; bi.raycastTarget = false;
            var icr = UiSceneBuilder.Rect("Icon", sr);
            UiSceneBuilder.PlaceTL(icr, 2, 2, SlotW - 4, SlotH - 4);
            var ii = icr.gameObject.AddComponent<Image>();
            ii.raycastTarget = false; ii.enabled = false;
            res[i] = new AquariumView.Slot { button = b, edge = ei, bg = bi, icon = ii };
        }
        return res;
    }

    // =====================================================================
    //  CĂN PHÒNG (con của Main Camera): các lớp + đồ đạc + bong bóng + cá + dấu đích
    // =====================================================================
    static GameObject Layer(Transform parent, string name, Sprite s, int order, Vector2 room)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s; sr.sortingOrder = order; sr.enabled = false;
        // đặt như AquariumRoom.Place: toạ độ phòng (px, y xuống) → cách tâm màn hình
        Vector2 p = room - new Vector2(AquariumArt.InW / 2f, AquariumArt.InH / 2f);
        go.transform.localPosition = new Vector3(BeachLayout.Snap(Mathf.Round(p.x) / BeachLayout.PPU), BeachLayout.Snap(-Mathf.Round(p.y) / BeachLayout.PPU), 10);
        return go;
    }

    static void Loop(GameObject go, Sprite[] frames, float fps, float cycleOffset, string name)
    {
        EnsureFolder(AnimDir);
        var clip = new AnimationClip { frameRate = fps, name = name };
        var bind = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        var keys = new ObjectReferenceKeyframe[frames.Length + 1];
        for (int i = 0; i <= frames.Length; i++) keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i % frames.Length] };
        AnimationUtility.SetObjectReferenceCurve(clip, bind, keys);
        var st = AnimationUtility.GetAnimationClipSettings(clip);
        st.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, st);
        AssetDatabase.CreateAsset(clip, AnimDir + "/" + name + ".anim");
        var ctrl = AnimatorController.CreateAnimatorControllerAtPathWithClip(AnimDir + "/" + name + ".controller", clip);
        ctrl.layers[0].stateMachine.defaultState.cycleOffset = cycleOffset;
        var anim = go.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;
    }

    static void BuildRoom(AquariumArtAsset a)
    {
        var cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
        if (cam == null) { Debug.LogWarning("[BienDao] Không thấy Main Camera: bỏ qua phần căn phòng thủy cung."); return; }
        var ui = Object.FindAnyObjectByType<AquariumUI>(FindObjectsInactive.Include);
        if (ui == null)
        {
            var sys = GameObject.Find("Systems");
            if (sys == null) { sys = new GameObject("Systems"); Undo.RegisterCreatedObjectUndo(sys, "Systems"); }
            var go = new GameObject("AquariumUI");
            Undo.RegisterCreatedObjectUndo(go, "AquariumUI");
            go.transform.SetParent(sys.transform, false);
            ui = go.AddComponent<AquariumUI>();
            ui.enabled = false;                      // BeachGame bật sau khi Build xong
        }

        float cx = AquariumArt.InW / 2f, cy = AquariumArt.InH / 2f;
        var center = new Vector2(cx, cy);
        var root = new GameObject("AquariumRoom").transform;
        Undo.RegisterCreatedObjectUndo(root.gameObject, "AquariumRoom");
        root.SetParent(cam.transform, false);

        var back = Layer(root, "RoomBack", a.roomBackBeach, OBack, center);
        var kelpRear = Layer(root, "TankKelpRear", a.kelpRear[0], OKelpRear, center);
        var decor = Layer(root, "TankDecor", a.tankDecor, ODecor, center);
        var kelp = Layer(root, "TankKelp", a.kelp[0], OKelp, center);
        var light = Layer(root, "TankLight", a.light[0], OLight, center);
        var glass = Layer(root, "TankGlass", a.glass, OGlass, center);
        var glare = Layer(root, "TankGlare", a.glare[0], OGlare, new Vector2(AquariumArt.GlassRect.x, AquariumArt.GlassRect.y));
        var caustic = Layer(root, "FloorCaustics", a.caustic[0], OCaustic, center);
        var glow = Layer(root, "TankGlow", a.tankGlow, OGlow, center);
        // vòng lặp bằng Animator (cùng nhịp như code cũ: rong 5 khung/giây, rong sau lệch 2 khung, tia sáng 4, vệt sáng sàn 3,5)
        Loop(kelp, a.kelp, 5f, 0f, "TankKelp");
        Loop(kelpRear, a.kelpRear, 5f, 2f / a.kelpRear.Length, "TankKelpRear");
        Loop(light, a.light, 4f, 0f, "TankLight");
        Loop(caustic, a.caustic, 3.5f, 0f, "FloorCaustics");

        var propsRoot = new GameObject("Props").transform;
        propsRoot.SetParent(root, false);
        var props = new SpriteRenderer[AquariumArt.PropCount];
        for (int i = 0; i < props.Length; i++)
        {
            var foot = AquariumArt.PropFoot[i];
            props[i] = Layer(propsRoot, "Prop_" + AquariumArt.PropNames[i], a.props[i].frames[0], AquariumRoom.DepthOrder(foot.y), new Vector2(foot.x, foot.y)).GetComponent<SpriteRenderer>();
        }
        var bubRoot = new GameObject("Bubbles").transform;
        bubRoot.SetParent(root, false);
        var bubbles = new SpriteRenderer[30];
        for (int i = 0; i < bubbles.Length; i++) bubbles[i] = Layer(bubRoot, "Bubble" + i, a.bubbles[0], OBubble, center).GetComponent<SpriteRenderer>();

        // --- sân khấu: nền tối, nhân vật, cá, dấu đích, huy hiệu ra ngoài ---
        var stage = new GameObject("AquariumStage").transform;
        Undo.RegisterCreatedObjectUndo(stage.gameObject, "AquariumStage");
        stage.SetParent(cam.transform, false);
        SpriteRenderer S(Transform parent, string n, Sprite s, int order)
        {
            var go = new GameObject(n);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s; sr.sortingOrder = order; sr.enabled = false;
            return sr;
        }
        var backdrop = S(stage, "AquariumBackdrop", a.backdrop, OBackdrop);
        backdrop.transform.localPosition = new Vector3(0, 0, 10);
        backdrop.transform.localScale = new Vector3(BeachLayout.MaxViewW / 4f + 4, 180, 1);
        var avatar = S(stage, "AquariumAvatar", null, AquariumRoom.DepthOrder(AquariumArt.FloorTopY + 10));
        var fishRoot = new GameObject("Fish").transform;
        fishRoot.SetParent(stage, false);
        var fish = new SpriteRenderer[12];
        for (int i = 0; i < fish.Length; i++) fish[i] = S(fishRoot, "TankFish" + i, null, OFish0 + i);
        var mark = new GameObject("TapMark").transform;
        mark.SetParent(stage, false);
        var ring = S(mark, "AquariumTapRing", a.ringFrames[0], OFloorDecal);
        var cen = S(mark, "AquariumTapCenter", a.centerDot, OFloorDecal);
        var dots = new SpriteRenderer[40];
        for (int i = 0; i < dots.Length; i++) dots[i] = S(mark, "AquariumTapDot" + i, a.pathDot, OFloorDecal);
        var exit = S(stage, "AquariumExitBadge", a.exitBadgeA, OExit);

        var so = new SerializedObject(ui);
        void Set(string path, Object o) => so.FindProperty(path).objectReferenceValue = o;
        void Arr(string path, SpriteRenderer[] arr)
        {
            var p = so.FindProperty(path);
            p.arraySize = arr.Length;
            for (int i = 0; i < arr.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = arr[i];
        }
        Set("roomRefs.back", back.GetComponent<SpriteRenderer>());
        Set("roomRefs.kelpRear", kelpRear.GetComponent<SpriteRenderer>());
        Set("roomRefs.decor", decor.GetComponent<SpriteRenderer>());
        Set("roomRefs.kelp", kelp.GetComponent<SpriteRenderer>());
        Set("roomRefs.light", light.GetComponent<SpriteRenderer>());
        Set("roomRefs.glass", glass.GetComponent<SpriteRenderer>());
        Set("roomRefs.glare", glare.GetComponent<SpriteRenderer>());
        Set("roomRefs.caustic", caustic.GetComponent<SpriteRenderer>());
        Set("roomRefs.glow", glow.GetComponent<SpriteRenderer>());
        Arr("roomRefs.props", props);
        Arr("roomRefs.bubbles", bubbles);
        Set("sceneBackdrop", backdrop); Set("sceneAvatar", avatar); Set("sceneExitBadge", exit);
        Set("sceneRing", ring); Set("sceneCenter", cen);
        Arr("sceneDots", dots); Arr("sceneFish", fish);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(ui);
    }

    // =====================================================================
    //  NGOÀI ĐẢO: khu đất + toà nhà + quầng sáng + bụi (hình ở World/Aquarium – riêng Đảo Dừa;
    //  logic + ô tham chiếu ở Systems/AquariumSite, xem SceneRoots)
    // =====================================================================
    static void BuildSite(AquariumArtAsset a)
    {
        var site = Object.FindAnyObjectByType<AquariumSite>(FindObjectsInactive.Include);
        if (site == null)
        {
            var sys = GameObject.Find("Systems");
            if (sys == null) { sys = new GameObject("Systems"); Undo.RegisterCreatedObjectUndo(sys, "Systems"); }
            var go = new GameObject("AquariumSite");
            Undo.RegisterCreatedObjectUndo(go, "AquariumSite");
            go.transform.SetParent(sys.transform, false);
            site = go.AddComponent<AquariumSite>();
            site.enabled = false;
        }
        var home = SceneRoots.Ensure(SceneRoots.AquariumPath);
        Vector3 at = BeachLayout.ToWorld(AquariumSite.Base);
        int order = BeachLayout.Order(AquariumSite.Base.y);
        SpriteRenderer S(string n, Sprite s, int o, Vector3 pos)
        {
            var go = new GameObject(n);
            Undo.RegisterCreatedObjectUndo(go, n);
            go.transform.SetParent(home, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s; sr.sortingOrder = o; sr.enabled = false;
            go.transform.position = pos;
            return sr;
        }
        var plot = S("AquariumPlot", a.plotBeach, order, at);
        var build = S("Aquarium", a.buildingBeach, order, at);
        var glow = S("AquariumGlow", a.buildingGlow, order + 1, at);
        var dust = new SpriteRenderer[10];
        for (int i = 0; i < dust.Length; i++) dust[i] = S("Dust" + i, a.dust, order + 2, at);
        var so = new SerializedObject(site);
        so.FindProperty("plotSr").objectReferenceValue = plot;
        so.FindProperty("buildSr").objectReferenceValue = build;
        so.FindProperty("glowSr").objectReferenceValue = glow;
        var p = so.FindProperty("dust");
        p.arraySize = dust.Length;
        for (int i = 0; i < dust.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = dust[i];
        so.FindProperty("doorLight").objectReferenceValue = AquariumLightSceneBuilder.EnsureDoorLight(home, a.doorLightCookie);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(site);
    }
}
