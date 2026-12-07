using UnityEngine;

namespace Beach
{
    /// Hình thủy cung đã xuất ra PNG (Assets/Art/Aquarium/*.png): toà nhà + khu đất ngoài đảo, căn phòng bên trong (nền, kính,
    /// rong, tia sáng, vệt sáng, bong bóng, đồ đạc), huy hiệu "ra ngoài", nút chỉnh sửa, dấu đích.
    /// Tạo bằng menu BienDao/Dựng lại (đã chạy)/Giao diện/10. Thủy cung. Chỉnh tay: thay PNG hoặc kéo hình khác vào ô tương ứng.
    /// Tải lười (không gọi từ khởi tạo field của MonoBehaviour). Không có asset → game vẽ lại bằng code cũ.
    public class AquariumArtAsset : ScriptableObject
    {
        [System.Serializable]
        public class Prop
        {
            public string name;
            [Tooltip("Khung 0 = đứng yên; chậu cây / dương xỉ có thêm 2 khung lá rung.")] public Sprite[] frames;
        }

        [Header("Ngoài đảo (Đảo Dừa / Đảo Băng phủ tuyết)")]
        public Sprite plotBeach, plotIce, buildingBeach, buildingIce, buildingGlow;
        [Tooltip("Hạt bụi bay lúc vừa xây xong.")] public Sprite dust;

        [Header("Bên trong – lớp tĩnh")]
        [Tooltip("Nền phòng kèm bảng tên đảo.")] public Sprite roomBackBeach, roomBackIce;
        public Sprite tankDecor, glass, tankGlow;
        [Tooltip("Nền tối khi màn hình cao hơn căn phòng.")] public Sprite backdrop;

        [Header("Bên trong – hoạt ảnh")]
        public Sprite[] kelp, kelpRear, light, caustic, glare;
        [Tooltip("Bong bóng cỡ 1..4 (phần tử 0 = cỡ 1).")] public Sprite[] bubbles;
        [Tooltip("Đồ đạc: bench, info, plant, fern, lamp, minitank.")] public Prop[] props;

        [Header("Giao diện trong phòng")]
        public Sprite exitBadgeA, exitBadgeB, editButton;
        public Sprite[] ringFrames;
        public Sprite centerDot, pathDot;

        [Header("Nhân vật + đèn (dùng chung file với ngoài đảo)")]
        [Tooltip("24 khung nhân vật = Assets/Art/Characters/Player/Player_<Hướng>_<khung>.png, thứ tự hướng Down, Up, Right, Left; " +
                 "mỗi hướng 6 khung (0–3 đi, 4–5 đứng thở). Sửa PNG nhân vật là trong thủy cung cũng đổi.")]
        public Sprite[] avatarFrames;
        [Tooltip("Khuôn đèn ấm trước cửa thủy cung (Light2D dạng Sprite).")] public Sprite doorLightCookie;

        public const int AvatarDirs = 4, AvatarFramesPerDir = 6;
        public bool AvatarReady => Full(avatarFrames, AvatarDirs * AvatarFramesPerDir);

        /// [hướng, khung] như BeachArt.Character() – để code cũ dùng thẳng.
        public Sprite[,] AvatarGrid()
        {
            var g = new Sprite[AvatarDirs, AvatarFramesPerDir];
            for (int d = 0; d < AvatarDirs; d++)
                for (int f = 0; f < AvatarFramesPerDir; f++) g[d, f] = avatarFrames[d * AvatarFramesPerDir + f];
            return g;
        }

        static readonly AssetLink.Slot<AquariumSite, AquariumArtAsset> slot = new AssetLink.Slot<AquariumSite, AquariumArtAsset>(
            o => o.ArtAsset, "Systems/AquariumSite → Aquarium Art", AssetLink.EditorFile<AquariumArtAsset>("Assets/Resources/Aquarium/AquariumArt.asset"));
        /// File đang gán ở Systems/AquariumSite → Aquarium Art (null = ô trống, đã báo lỗi).
        public static AquariumArtAsset Instance => slot.Value;

        public Sprite RoomBack(bool ice) => ice && roomBackIce != null ? roomBackIce : roomBackBeach;

        static bool Full(Sprite[] a, int n)
        {
            if (a == null || a.Length < n) return false;
            for (int i = 0; i < n; i++) if (a[i] == null) return false;
            return true;
        }

        /// Đủ hình để dựng căn phòng bên trong từ PNG (thiếu thứ gì thì dùng cách vẽ cũ).
        public bool RoomReady
        {
            get
            {
                if (roomBackBeach == null || tankDecor == null || glass == null || tankGlow == null) return false;
                if (!Full(kelp, AquariumArt.KelpFrames) || !Full(kelpRear, AquariumArt.KelpFrames)) return false;
                if (!Full(light, AquariumArt.LightFrames) || !Full(caustic, AquariumArt.CausticFrames)) return false;
                if (!Full(glare, AquariumArt.GlareFrames) || !Full(bubbles, 4)) return false;
                if (props == null || props.Length < AquariumArt.PropCount) return false;
                for (int i = 0; i < AquariumArt.PropCount; i++)
                    if (props[i] == null || !Full(props[i].frames, Mathf.Max(1, AquariumArt.PropFrames[i]))) return false;
                return exitBadgeA != null && exitBadgeB != null && Full(ringFrames, 7) && centerDot != null && pathDot != null;
            }
        }
    }
}
