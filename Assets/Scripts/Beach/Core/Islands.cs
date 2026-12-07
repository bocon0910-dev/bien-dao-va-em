using UnityEngine;

namespace Beach
{
    public enum IslandId { Beach = 0, Ice = 1 }

    /// <summary>
    /// Đảo đang ở. Chuyển đảo = tối màn hình → lưu → nạp lại cảnh → BeachGame dựng đảo mới → sáng dần.
    /// (Mọi hệ thống đều dựng lại từ đầu theo đảo hiện tại nên không lẫn trạng thái giữa hai đảo.)
    /// </summary>
    public static class Islands
    {
        public static IslandId Current { get; set; } = IslandId.Beach;
        public static bool IsIce => Current == IslandId.Ice;

        /// true ngay sau khi vừa đi phà tới – BeachGame đặt người ở bến của thuyền trưởng và cho màn hình sáng dần.
        public static bool Arriving { get; internal set; }
        public static bool Travelling { get; private set; }

        public static string Name(IslandId id) => id == IslandId.Ice ? "Đảo Băng" : "Đảo Dừa";

        /// Tên scene của từng đảo (Assets/Scenes/<tên>.unity, phải có trong Build Profiles / Build Settings).
        public static string SceneOf(IslandId id) => id == IslandId.Ice ? "Ice" : "Beach";
        /// Scene của đảo đã được thêm vào bản build chưa (chưa thì đảo đó tạm dựng bằng code trong scene đang mở).
        public static bool HasScene(IslandId id) => Application.CanStreamedLevelBeLoaded(SceneOf(id));
        /// Người mua cá / thợ nâng cấp của đảo đang đứng (viết hoa đầu câu khi làm tiêu đề).
        public static string Buyer => IsIce ? "Bà Sương" : "Ông Tư";
        public static string Smith => IsIce ? "Bác Thiết" : "Chú Ba";

        /// Đi phà sang đảo khác (màn hình tối dần rồi nạp lại cảnh).
        public static void TravelTo(IslandId target)
        {
            if (Travelling) return;
            if (IslandTravel.Instance == null)
            {
                Debug.LogError("[BienDao] Thiếu IslandTravel trong scene (Systems/IslandTravel) – không chuyển đảo được. Chạy menu BienDao/Đưa vào scene/Đặt IslandTravel vào scene.");
                return;
            }
            Travelling = true;
            IslandTravel.Instance.Begin(target);
        }

        /// BeachGame gọi sau khi dựng xong cảnh.
        public static void Arrived()
        {
            Arriving = false;
            Travelling = false;
        }
    }
}
