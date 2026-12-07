using UnityEditor;
using Beach;

/// Bật / tắt ghi "[Audit] dựng bằng code lúc chạy" khi Play (xem Beach.ProceduralAudit). Mặc định: bật.
static class ProceduralAuditMenu
{
    // menu BẬT/TẮT (có dấu ✓) – không phải nút chạy kiểm tra: bật thì mỗi lần Play tự ghi dòng [Audit]
    const string Menu = "BienDao/Công cụ/Bật ghi [Audit] khi Play (dấu ✓ = đang bật)";

    [MenuItem(Menu)]
    static void Toggle()
    {
        bool on = !EditorPrefs.GetBool(ProceduralAudit.PrefKey, true);
        EditorPrefs.SetBool(ProceduralAudit.PrefKey, on);
        UnityEngine.Debug.Log("[BienDao] Ghi [Audit] khi Play: " + (on ? "BẬT" : "TẮT") + ".");
    }

    [MenuItem(Menu, true)]
    static bool Validate()
    {
        UnityEditor.Menu.SetChecked(Menu, EditorPrefs.GetBool(ProceduralAudit.PrefKey, true));
        return true;
    }
}
