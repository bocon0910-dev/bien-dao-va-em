using UnityEditor;
using UnityEngine;
using Beach;
using Beach.Data;

/// <summary>
/// Inspector + tay cầm của World/Sea/SeaArea.
/// INSPECTOR: các ô hình thang + BẢNG VÙNG (sửa thẳng file SeaZones của đảo – không cần mở file):
///   nhập BỀ DÀY từng vùng (m, tính từ vạch trước) → tự cộng dồn "từ → tới" và tự tính diện tích.
///   Bấm ○ đầu dòng → vùng đó tô màu trong Scene view.
/// SCENE VIEW (khi đang chọn):
///   ■ trắng ở đáy giữa  – kéo tự do: dời tâm + đáy vùng biển
///   ● góc đáy phải      – kéo ngang: bề ngang đáy
///   ● góc trên phải     – kéo ngang: độ xiên hai cạnh
///   ■ vàng (đường chấm) – kéo dọc: mốc bến 0 m
///   ● trên mỗi vạch vùng – kéo dọc: mép xa của vùng (làm tròn 10 m)
/// Khi KHÔNG chọn: bấm ô vuông nhỏ ở bến để chọn SeaArea. Mọi thao tác có Undo (Ctrl+Z).
/// </summary>
[CustomEditor(typeof(SeaArea))]
class SeaAreaEditor : Editor
{
    static GUIStyle label;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var a = (SeaArea)target;
        EditorGUILayout.Space(8);
        if (a.zones == null) { EditorGUILayout.HelpBox("Chưa gán file vùng biển (Zones).", MessageType.Warning); return; }
        // game đọc vùng biển qua ô trên Systems/Boat → phải cùng một file với ô Zones ở đây
        var map = a.GetComponentInParent<IslandMap>(true);
        var boat = Object.FindAnyObjectByType<Boat>(FindObjectsInactive.Include);
        if (map != null && boat != null)
        {
            var game = map.island == IslandId.Ice ? boat.ZonesIce : boat.ZonesBeach;
            if (game != a.zones)
                EditorGUILayout.HelpBox("Systems/Boat → " + (map.island == IslandId.Ice ? "Zones Ice" : "Zones Beach") + " đang trỏ tới "
                    + (game != null ? game.name : "(trống)") + ", khác file ở đây – game sẽ dùng file bên Boat. Chạy BienDao/Công cụ/Nối file dữ liệu + hình vào hệ thống hoặc kéo cho khớp.", MessageType.Error);
        }
        if (SeaZoneTableGUI.Draw(a.zones, a) && Application.isPlaying) a.Apply();
    }

    void OnSceneGUI()
    {
        var a = (SeaArea)target;
        if (label == null) label = new GUIStyle(EditorStyles.boldLabel) { normal = { textColor = Color.white } };
        float top = a.TopY;
        var set = a.zones;

        // ---------- vùng đang chọn trong bảng: tô màu ----------
        int sel = SeaZoneTableGUI.Selected;
        if (set != null && sel >= 0 && sel < set.zones.Length)
        {
            float y0 = a.ZoneY(sel > 0 ? set.zones[sel - 1].meters : 0), y1 = a.ZoneY(set.zones[sel].meters);
            var c = SeaZoneTableGUI.ColorOf(sel); c.a = 0.22f;
            Handles.color = c;
            Handles.DrawAAConvexPolygon(SeaArea.W(a.centerX - a.HalfAt(y0), y0), SeaArea.W(a.centerX + a.HalfAt(y0), y0),
                                        SeaArea.W(a.centerX + a.HalfAt(y1), y1), SeaArea.W(a.centerX - a.HalfAt(y1), y1));
        }

        // ---------- viền + vạch vùng ----------
        Vector3 bl = SeaArea.W(a.centerX - a.halfBottom, a.bottomY), br = SeaArea.W(a.centerX + a.halfBottom, a.bottomY);
        Vector3 tl = SeaArea.W(a.centerX - a.HalfAt(top), top), tr = SeaArea.W(a.centerX + a.HalfAt(top), top);
        Handles.color = a.edgeColor;
        Handles.DrawAAPolyLine(4f, tl, bl, br, tr);
        Handles.Label(bl, "  Bờ đảo (đáy vùng biển)", label);

        Handles.color = new Color(1f, 1f, 0.4f, 0.9f);
        Handles.DrawDottedLine(SeaArea.W(a.centerX - a.HalfAt(a.portY), a.portY), SeaArea.W(a.centerX + a.HalfAt(a.portY), a.portY), 6f);
        Handles.Label(SeaArea.W(a.centerX + a.HalfAt(a.portY), a.portY), "  Bến – 0 m", label);

        if (set != null)
            for (int i = 0; i < set.zones.Length; i++)
            {
                var z = set.zones[i];
                float y = a.ZoneY(z.meters);
                Handles.color = SeaZoneTableGUI.ColorOf(i);
                Handles.DrawAAPolyLine(3f, SeaArea.W(a.centerX - a.HalfAt(y), y), SeaArea.W(a.centerX + a.HalfAt(y), y));
                Handles.Label(SeaArea.W(a.centerX + a.HalfAt(y), y), "  " + z.name + " – tới " + (set.meterOffset + z.meters).ToString("N0") + " m", label);
            }

        // ---------- tay cầm ----------
        Vector3 p = SeaArea.W(a.centerX, a.bottomY);
        Handles.color = Color.white;
        EditorGUI.BeginChangeCheck();
        p = Handles.FreeMoveHandle(p, Size(p), Vector3.zero, Handles.CubeHandleCap);
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(a, "Dời vùng biển");
            var m = BeachLayout.ToMap(p);
            a.centerX = Mathf.RoundToInt(m.x); a.bottomY = Mathf.RoundToInt(m.y);
            Changed(a);
        }

        p = br;
        EditorGUI.BeginChangeCheck();
        p = Handles.Slider(p, Vector3.right, Size(p), Handles.DotHandleCap, 0f);
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(a, "Bề ngang vùng biển");
            a.halfBottom = Mathf.Max(10, Mathf.RoundToInt(BeachLayout.ToMap(p).x - a.centerX));
            Changed(a);
        }

        p = tr;
        EditorGUI.BeginChangeCheck();
        p = Handles.Slider(p, Vector3.right, Size(p), Handles.DotHandleCap, 0f);
        if (EditorGUI.EndChangeCheck() && a.bottomY - top > 1f)
        {
            Undo.RecordObject(a, "Độ xiên vùng biển");
            float s = (BeachLayout.ToMap(p).x - a.centerX - a.halfBottom) / (a.bottomY - top);
            a.slope = Mathf.Clamp(Mathf.Round(s * 100f) / 100f, 0f, 2f);
            Changed(a);
        }

        p = SeaArea.W(a.centerX, a.portY);
        Handles.color = new Color(1f, 1f, 0.4f, 1f);
        EditorGUI.BeginChangeCheck();
        p = Handles.Slider(p, Vector3.up, Size(p), Handles.CubeHandleCap, 0f);
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(a, "Mốc bến");
            a.portY = Mathf.RoundToInt(BeachLayout.ToMap(p).y);
            Changed(a);
        }

        if (set == null) return;
        for (int i = 0; i < set.zones.Length; i++)
        {
            float y = a.ZoneY(set.zones[i].meters);
            p = SeaArea.W(a.centerX + a.HalfAt(y) * 0.5f, y);
            Handles.color = SeaZoneTableGUI.ColorOf(i);
            EditorGUI.BeginChangeCheck();
            p = Handles.Slider(p, Vector3.up, Size(p), Handles.SphereHandleCap, 0f);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(set, "Mép vùng " + set.zones[i].name);
                int lo = i > 0 ? set.zones[i - 1].meters + 10 : 10;
                int hi = i < set.zones.Length - 1 ? set.zones[i + 1].meters - 10 : int.MaxValue;
                int mtr = Mathf.RoundToInt(a.ZoneMeters(BeachLayout.ToMap(p).y) / 10f) * 10;
                set.zones[i].meters = Mathf.Clamp(mtr, lo, hi);
                set.MarkChanged();
                EditorUtility.SetDirty(set);
                Repaint();
            }
        }
    }

    /// Ô vuông nhỏ ở bến – bấm vào trong Scene view để chọn SeaArea (viền không bấm được).
    [DrawGizmo(GizmoType.NonSelected | GizmoType.Pickable)]
    static void PickBox(SeaArea a, GizmoType t)
    {
        if (!a.alwaysShow) return;
        Gizmos.color = new Color(1f, 1f, 0.4f, 0.8f);
        Gizmos.DrawCube(SeaArea.W(a.centerX, a.portY), new Vector3(1.5f, 1.5f, 0.01f));
    }

    static float Size(Vector3 p) => HandleUtility.GetHandleSize(p) * 0.12f;

    static void Changed(SeaArea a)
    {
        EditorUtility.SetDirty(a);
        if (Application.isPlaying) a.Apply();
    }
}

/// Inspector của file vùng biển (SeaZones_*.asset): cùng bảng như trong SeaArea, khoá thêm / bớt vùng.
[CustomEditor(typeof(SeaZoneSet))]
class SeaZoneSetEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var set = (SeaZoneSet)target;
        SeaArea area = null;
        foreach (var a in Object.FindObjectsByType<SeaArea>()) if (a.zones == set) { area = a; break; }
        SeaZoneTableGUI.Draw(set, area);
        if (area == null) EditorGUILayout.HelpBox("Mở scene của đảo này để thấy diện tích và tô vùng trong Scene view.", MessageType.None);
    }
}

/// Bảng vùng biển dùng chung cho 2 Inspector trên.
static class SeaZoneTableGUI
{
    /// Dòng đang chọn (tô màu trong Scene view). -1 = không.
    public static int Selected = -1;

    static readonly Color[] Palette =
    {
        new Color(0.3f, 0.85f, 0.8f), new Color(0.35f, 0.6f, 1f), new Color(0.65f, 0.45f, 1f),
        new Color(0.95f, 0.35f, 0.55f), new Color(1f, 0.7f, 0.3f), new Color(0.55f, 0.9f, 0.4f),
    };
    public static Color ColorOf(int i) => Palette[i % Palette.Length];

    /// Vẽ bảng; trả về true nếu có sửa.
    public static bool Draw(SeaZoneSet set, SeaArea area)
    {
        bool changed = false;
        EditorGUILayout.LabelField("Các vùng biển (" + set.name + ")", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("Mét tính từ BẾN (vạch chấm vàng) ra khơi. Nhập bề dày từng vùng, phần còn lại tự tính.", EditorStyles.wordWrappedMiniLabel);

        EditorGUI.BeginChangeCheck();
        int off = EditorGUILayout.IntField(new GUIContent("Cộng thêm khi hiển thị (m)",
            "Chỉ đổi SỐ HIỆN RA trên thanh máu thuyền / album (biển băng nối tiếp Đảo Dừa: 7.500). Không đổi khoảng cách thật."), set.meterOffset);
        if (EditorGUI.EndChangeCheck()) { Undo.RecordObject(set, "Sửa vùng biển"); set.meterOffset = off; changed = true; }

        const float wName = 100, wThick = 62, wRange = 108, wArea = 104;
        using (new EditorGUILayout.HorizontalScope())
        {
            GUILayout.Space(24);
            GUILayout.Label(new GUIContent("Tên", "Hiện trên thanh máu thuyền, album, nhiệm vụ."), EditorStyles.miniBoldLabel, GUILayout.Width(wName));
            GUILayout.Label(new GUIContent("Bề dày (m)", "Từ vạch vùng trước (hoặc từ bến) tới mép xa vùng này. Đổi bề dày → các vùng phía sau dời theo, giữ nguyên bề dày của chúng."), EditorStyles.miniBoldLabel, GUILayout.Width(wThick));
            GUILayout.Label(new GUIContent("Từ → tới (m)", "Số mét hiện trong game (đã cộng phần hiển thị)."), EditorStyles.miniBoldLabel, GUILayout.Width(wRange));
            if (area != null) GUILayout.Label(new GUIContent("Diện tích", "Phần hình thang tới vạch này trừ phần tới vạch trước (tính từ bến). Chỉ để xem / so độ lớn các vùng."), EditorStyles.miniBoldLabel, GUILayout.Width(wArea));
        }

        int n = set.zones.Length;
        float total = area != null && n > 0 ? Area(area, 0, set.zones[n - 1].meters) : 0f;
        int prev = 0;
        for (int i = 0; i < n; i++)
        {
            var z = set.zones[i];
            int thick = z.meters - prev;
            var row = EditorGUILayout.BeginHorizontal();
            if (Selected == i) EditorGUI.DrawRect(row, new Color(1f, 1f, 1f, 0.08f));

            var bg = GUI.backgroundColor;
            GUI.backgroundColor = ColorOf(i);
            if (GUILayout.Button(new GUIContent(Selected == i ? "◉" : "○", "Tô vùng này trong Scene view"), GUILayout.Width(20)))
            { Selected = Selected == i ? -1 : i; SceneView.RepaintAll(); }
            GUI.backgroundColor = bg;

            EditorGUI.BeginChangeCheck();
            string nm = EditorGUILayout.TextField(z.name, GUILayout.Width(wName));
            int t = EditorGUILayout.DelayedIntField(thick, GUILayout.Width(wThick));
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(set, "Sửa vùng biển");
                z.name = nm;
                int d = Mathf.Max(10, t) - thick;
                for (int j = i; j < n; j++) set.zones[j].meters += d;
                changed = true;
            }
            GUILayout.Label((set.meterOffset + prev).ToString("N0") + " → " + (set.meterOffset + z.meters).ToString("N0"), GUILayout.Width(wRange));
            if (area != null)
            {
                float ar = Area(area, prev, z.meters);
                GUILayout.Label((ar / 1e6f).ToString("0.00") + " km²  (" + (total > 0 ? ar / total * 100f : 0f).ToString("0") + "%)", GUILayout.Width(wArea));
            }
            EditorGUILayout.EndHorizontal();
            prev = z.meters;
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            GUILayout.FlexibleSpace();
            using (new EditorGUI.DisabledScope(true))
            {
                GUILayout.Button("+", GUILayout.Width(26));
                GUILayout.Button("–", GUILayout.Width(26));
            }
        }
        EditorGUILayout.HelpBox("Thêm / bớt vùng đang KHOÁ: cá, thuyền, album đang đánh số vùng cố định (Đảo Dừa 0–3, Hồ băng 4, biển băng 5–7). "
                                + "Cần chuyển các phần đó sang dữ liệu trước rồi mới mở khoá.", MessageType.Info);

        if (changed)
        {
            set.MarkChanged();
            EditorUtility.SetDirty(set);
            SceneView.RepaintAll();
        }
        return changed;
    }

    /// Diện tích (m²) phần biển từ mốc m0 tới m1 (mét tính từ bến).
    public static float Area(SeaArea a, int m0, int m1)
    {
        float y0 = a.ZoneY(m0), y1 = a.ZoneY(m1);
        float px2 = 2f * a.HalfAt((y0 + y1) * 0.5f) * (y0 - y1);     // hình thang: bề ngang giữa × chiều cao
        return px2 / (BeachLayout.PxPerMeter * BeachLayout.PxPerMeter);
    }
}
