using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Beach;
using Beach.Data;
using Beach.Fishing;

/// Ô "Zone" của loài cá hiện thành danh sách tên vùng thay vì con số.
/// Tên lấy từ file vùng biển (Systems/Boat → Zones Beach / Zones Ice): 0..3 Đảo Dừa · 4 Hồ băng · 5.. Đảo Băng.
[CustomPropertyDrawer(typeof(FishZoneAttribute))]
class FishZoneDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        if (property.propertyType != SerializedPropertyType.Integer) { EditorGUI.PropertyField(position, property, label); return; }
        var names = new List<string>();
        var values = new List<int>();
        var beach = SeaZones.BeachNames;
        for (int i = 0; i < FishData.Zones; i++) { names.Add("Đảo Dừa/" + i + " · " + (i < beach.Length ? beach[i] : "vùng " + i)); values.Add(i); }
        names.Add("Đảo Băng/" + FishData.IceLake + " · Hồ băng (câu trên đảo)"); values.Add(FishData.IceLake);
        var ice = SeaZones.IceNames;
        for (int i = 0; i < ice.Length; i++) { names.Add("Đảo Băng/" + (FishData.IceSea0 + i) + " · " + ice[i]); values.Add(FishData.IceSea0 + i); }
        if (!values.Contains(property.intValue)) { names.Add("(vùng " + property.intValue + " – không có)"); values.Add(property.intValue); }

        EditorGUI.BeginProperty(position, label, property);
        int idx = values.IndexOf(property.intValue);
        var opts = new GUIContent[names.Count];
        for (int i = 0; i < opts.Length; i++) opts[i] = new GUIContent(names[i]);
        int n = EditorGUI.Popup(position, label, idx, opts);
        if (n != idx) property.intValue = values[n];
        EditorGUI.EndProperty();
    }
}
