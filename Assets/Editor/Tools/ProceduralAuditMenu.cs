using UnityEditor;
using Beach;

/// Bật / tắt ghi "[Audit] dựng bằng code lúc chạy" khi Play (xem Beach.ProceduralAudit). Mặc định: bật.
static class ProceduralAuditMenu
{
    const string Menu = "BienDao/Công cụ/Kiểm tra vật dựng bằng code (khi Play)";

    [MenuItem(Menu)]
    static void Toggle() => EditorPrefs.SetBool(ProceduralAudit.PrefKey, !EditorPrefs.GetBool(ProceduralAudit.PrefKey, true));

    [MenuItem(Menu, true)]
    static bool Validate()
    {
        UnityEditor.Menu.SetChecked(Menu, EditorPrefs.GetBool(ProceduralAudit.PrefKey, true));
        return true;
    }
}
