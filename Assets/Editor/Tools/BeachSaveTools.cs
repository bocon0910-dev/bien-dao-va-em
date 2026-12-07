using UnityEditor;
using UnityEngine;

/// <summary>
/// Menu BienDao → Xoá dữ liệu chơi: xoá tiến trình + nhiệm vụ (giữ cài đặt điều khiển / âm lượng).
///  - Đang Play: xoá rồi nạp lại cảnh (chơi lại từ đầu ngay).
///  - Không Play: xoá thẳng trong PlayerPrefs của Editor; lần Play sau bắt đầu mới.
/// Phím tắt trong Play: F9 (cửa sổ Game phải đang được chọn).
/// </summary>
public static class BeachSaveTools
{
    const string SaveKey = "BienDao.Save.v1", QuestKey = "BienDao.Quest.v1";

    [MenuItem("BienDao/Test/Xoá dữ liệu chơi (save + nhiệm vụ)", priority = 20)]
    static void Wipe()
    {
        if (!EditorUtility.DisplayDialog("Xoá dữ liệu chơi",
                "Xoá tiến trình (tiền, cá, cần, thuyền, album, thủy cung…) và nhiệm vụ để chơi lại từ đầu?\nCài đặt điều khiển và âm lượng được giữ nguyên.",
                "Xoá", "Huỷ")) return;
        if (Application.isPlaying)
        {
            Beach.Progress.WipeAndRestart();
        }
        else
        {
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.DeleteKey(QuestKey);
            PlayerPrefs.Save();
        }
        Debug.Log("[Beach] Đã xoá dữ liệu chơi.");
    }

    /// Cộng 100.000 xu để test (chỉ khi đang Play). Phím tắt trong Play: F10.
    [MenuItem("BienDao/Test/+100.000 xu", priority = 21)]
    static void AddMoney()
    {
        Beach.Progress.AddMoney(100000);
        Debug.Log("[Beach] +100.000 xu → " + Beach.Progress.Money);
    }

    [MenuItem("BienDao/Test/+100.000 xu", true)]
    static bool AddMoneyValid() => Application.isPlaying;

    /// Dịch chuyển thuyền đang lái tới trước đảo hải đăng (chỉ khi đang Play, đang lái thuyền ở Đảo Dừa). Phím tắt: F11.
    [MenuItem("BienDao/Test/Dịch chuyển thuyền tới hải đăng", priority = 22)]
    static void TeleportLighthouse()
    {
        Debug.Log(Beach.Lighthouse.DevTeleportBoat() ? "[Beach] Thuyền đã tới đảo hải đăng." : "[Beach] Cần đang lái thuyền ở Đảo Dừa.");
    }

    [MenuItem("BienDao/Test/Dịch chuyển thuyền tới hải đăng", true)]
    static bool TeleportLighthouseValid() => Application.isPlaying;

    /// Mở tuyến phà Đảo Băng ngay (bỏ qua điều kiện số loài cá + tiền). Lưu vào save như mở thật.
    [MenuItem("BienDao/Test/Mở khoá Đảo Băng", priority = 23)]
    static void UnlockIce()
    {
        Beach.Progress.DebugUnlockIce();
        Debug.Log("[Beach] Đã mở khoá Đảo Băng – ra gặp thuyền trưởng để đi phà, hoặc dùng BienDao/Test/Đi ngay sang Đảo Băng.");
    }

    [MenuItem("BienDao/Test/Mở khoá Đảo Băng", true)]
    static bool UnlockIceValid() => Application.isPlaying && !Beach.Progress.IceUnlocked;

    /// Đi phà ngay sang đảo kia (màn hình tối dần → nạp scene đảo đó), không cần ra bến. Tự mở khoá nếu chưa mở.
    [MenuItem("BienDao/Test/Đi ngay sang Đảo Băng", priority = 24)]
    static void GoIce()
    {
        if (!Beach.Progress.IceUnlocked) Beach.Progress.DebugUnlockIce();
        Beach.Islands.TravelTo(Beach.IslandId.Ice);
    }

    [MenuItem("BienDao/Test/Đi ngay sang Đảo Băng", true)]
    static bool GoIceValid() => Application.isPlaying && !Beach.Islands.IsIce && !Beach.Islands.Travelling;

    [MenuItem("BienDao/Test/Đi ngay về Đảo Dừa", priority = 25)]
    static void GoBeach() => Beach.Islands.TravelTo(Beach.IslandId.Beach);

    [MenuItem("BienDao/Test/Đi ngay về Đảo Dừa", true)]
    static bool GoBeachValid() => Application.isPlaying && Beach.Islands.IsIce && !Beach.Islands.Travelling;
}
