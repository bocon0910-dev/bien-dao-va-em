using UnityEngine;

namespace Beach
{
    /// Thông số một loại thuyền.
    public class BoatType
    {
        public string Name;
        public int Price;
        public float Speed, FastSpeed, Accel;   // px/giây (1 px = 1 m)
        public float MaxHP;
        public float Bonus;                     // % cộng thêm cho sức khỏe / tốc độ kéo / may mắn khi câu trên thuyền này
        public int MaxZone;                     // vùng biển xa nhất đi được ở Đảo Dừa (0..3)
        public int IceZone;                     // vùng xa nhất ở biển băng (0 Vịnh Băng · 1 Biển Tuyết · 2 Vực Giá)
        public float HalfLength, HalfWidth;     // kích thước thân (va chạm)
        public bool Motor;                      // thuyền máy: không có mái chèo, người lái đứng trong ca-bin
        public int RepairCost => Mathf.Max(50, Price / 10);
    }

    /// Giá thuyền (vòng chơi nhanh) = trung vị tiền 6 con cá của vùng đang câu khi cần thuyền mới (cộng giá cần ≈ 18 con mỗi lần sang vùng):
    /// Thuyền máy ← Biển khơi · Tàu cá lớn ← Biển sâu · Tàu phá băng ← Biển Tuyết (scratchpad ZoneEcon.cs).
    public static class BoatTypes
    {
        static BoatType[] all;
        /// Dữ liệu thuyền – trong Assets/Resources/Data/BoatDatabase.asset (Inspector).
        public static BoatType[] All
        {
            get
            {
                if (all == null)
                {
                    var src = Beach.Data.BoatDatabase.Load().boats;
                    all = new BoatType[src.Count];
                    for (int i = 0; i < all.Length; i++)
                    {
                        var e = src[i];
                        all[i] = new BoatType
                        {
                            Name = e.name, Price = e.price, Speed = e.speed, FastSpeed = e.fastSpeed, Accel = e.accel, MaxHP = e.maxHP,
                            Bonus = e.bonus, MaxZone = e.maxZone, IceZone = e.iceZone, HalfLength = e.halfLength, HalfWidth = e.halfWidth, Motor = e.motor
                        };
                    }
                }
                return all;
            }
        }
    }

    /// Các vùng biển, tính theo khoảng cách tới đất liền (MÉT hiển thị; 1 m = BeachLayout.PxPerMeter px trên bản đồ).
    public static class SeaZones
    {
        /// Tên vùng biển Đảo Dừa (album dùng cố định).
        public static readonly string[] BeachNames = { "Nước nông", "Biển khơi", "Biển sâu", "Vực thẳm" };
        public static readonly int[] BeachLimits = { 750, 2400, 4500, 7500 };
        /// Biển băng: 3 vùng, số mét tính tiếp từ mốc xa nhất của biển cũ (7.500 m).
        public static readonly string[] IceNames = { "Vịnh Băng", "Biển Tuyết", "Vực Giá" };
        public static readonly int[] IceLimits = { 750, 2500, 5500 };
        public const int IceOffset = 7500;

        /// Tên vùng của đảo đang ở.
        public static string[] Names => Islands.IsIce ? IceNames : BeachNames;
        /// Mép xa của từng vùng, tính từ bến (m, chưa cộng Offset).
        public static int[] Limits => Islands.IsIce ? IceLimits : BeachLimits;
        /// Số mét cộng thêm khi hiển thị (biển băng nối tiếp biển cũ).
        public static int Offset => Islands.IsIce ? IceOffset : 0;

        /// Số mét hiển thị: tính từ chỗ neo thuyền ở bến (+ Offset ở biển băng).
        public static float Distance(float mapY) => Offset + Mathf.Max(0f, BeachLayout.PortY - mapY) / BeachLayout.PxPerMeter;

        /// Mép xa của vùng zone, tính bằng px trên bản đồ (từ bến).
        public static float LimitPx(int zone) => Limits[zone] * BeachLayout.PxPerMeter;

        public static int ZoneAt(float mapY)
        {
            float d = Mathf.Max(0f, BeachLayout.PortY - mapY) / BeachLayout.PxPerMeter;      // mét
            var lim = Limits;
            for (int i = 0; i < lim.Length; i++) if (d < lim[i]) return i;
            return lim.Length - 1;
        }

        /// Thú dữ: Đảo Dừa có cá mập từ Biển khơi trở ra; biển băng có hải cẩu báo / cá mập Greenland / orca ở mọi vùng (cách bến 200 m).
        public static bool HasSharks(int zone) => Islands.IsIce || zone >= 1;

        /// Vùng xa nhất loại thuyền này đi được ở đảo hiện tại.
        public static int MaxZoneFor(BoatType t) => Mathf.Min(Islands.IsIce ? t.IceZone : t.MaxZone, Limits.Length - 1);
        /// Mốc xa nhất (m, hiển thị) loại thuyền này đi tới được ở đảo hiện tại.
        public static int ReachMeters(BoatType t) => Offset + Limits[MaxZoneFor(t)];
    }
}
