using UnityEngine;

namespace Beach
{
    /// Hình một loại tàu máy đã xuất ra PNG (menu BienDao/Dựng lại (đã chạy)/Xuất hình thuyền): 8 hướng, mỗi hướng cắt thành n lát theo độ sâu.
    /// Ảnh nằm trong một tấm atlas PNG (Assets/Resources/Boats/ShipN.png), file này chỉ giữ danh sách sprite + độ sâu từng lát.
    public class ShipArtAsset : ScriptableObject
    {
        [System.Serializable]
        public class Dir
        {
            [Tooltip("Số lát theo độ sâu.")] public int n;
            [Tooltip("Độ lệch mặt đất mỗi lát so với chỗ đặt tàu (px, y xuống).")] public float[] y;
            [Tooltip("Thân tàu: [khung * n + lát] (3 khung).")] public Sprite[] hull;
            [Tooltip("Lớp phát sáng: [mức * n + lát] (0 đèn, 1 + cửa sổ, 2 + người lái).")] public Sprite[] glow;
            [Tooltip("Bọt rẽ nước: 4 sprite (chậm A/B, nhanh A/B).")] public Sprite[] wave;
        }

        [Tooltip("Loại thuyền: 1 thuyền máy · 2 tàu cá lớn · 3 tàu phá băng.")]
        public int type;
        public Dir[] dirs = new Dir[8];

        public BeachArt.ShipSet ToSet()
        {
            var set = new BeachArt.ShipSet { slices = new BeachArt.ShipSlices[8], wave = new Sprite[8, 4] };
            for (int d = 0; d < 8 && d < dirs.Length; d++)
            {
                var a = dirs[d];
                if (a == null || a.n <= 0) continue;
                int n = a.n;
                var sl = set.slices[d] = new BeachArt.ShipSlices { n = n, y = a.y, hull = new Sprite[BeachArt.ShipFrames, n], glow = new Sprite[3, n] };
                for (int f = 0; f < BeachArt.ShipFrames; f++) for (int s = 0; s < n; s++) sl.hull[f, s] = a.hull[f * n + s];
                for (int l = 0; l < 3; l++) for (int s = 0; s < n; s++) sl.glow[l, s] = a.glow[l * n + s];
                for (int w = 0; w < 4; w++) set.wave[d, w] = a.wave[w];
            }
            return set;
        }

        static readonly AssetLink.Slot<Boat, ShipArtAsset[]> slot = new AssetLink.Slot<Boat, ShipArtAsset[]>(
            o => o.ShipArt, "Systems/Boat → Ship Art", EditorShips);

        static ShipArtAsset[] EditorShips()
        {
            var r = new ShipArtAsset[4];
            for (int t = 1; t < r.Length; t++) { var f = AssetLink.EditorFile<ShipArtAsset>("Assets/Resources/Boats/Ship" + t + ".asset"); r[t] = f != null ? f() : null; }
            return r;
        }

        /// Hình tàu loại `type`: file gán ở ô Systems/Boat → Ship Art [type]; ô trống thì tạm vẽ bằng code.
        public static BeachArt.ShipSet Load(int type, int onlyDir = -1)
        {
            var arr = slot.Value;
            var a = arr != null && type >= 0 && type < arr.Length ? arr[type] : null;
            if (a != null) return a.ToSet();
            Debug.LogWarning("[BienDao] Ô Systems/Boat → Ship Art [" + type + "] trống – kéo file Ship" + type + " vào (hoặc BienDao/Công cụ/Nối file dữ liệu + hình vào hệ thống). Tạm vẽ bằng code.");
            return BeachArt.MotorBoatSet(type, onlyDir);
        }
    }
}
