using System.Collections.Generic;
using UnityEngine;

namespace Beach
{
    /// Một sàn gỗ đi lại được (bến, lối ván, hiên nhà bè). Toạ độ map pixel, tính cả hai mép.
    public class Deck
    {
        public float X0, Y0, X1, Y1;     // vùng chân nhân vật đứng được
        public string Place;             // tên nơi bắt cá khi câu từ sàn này
        public bool FromShore;           // sàn chạy từ bãi cát ra: chặn không cho chui ngang dưới sàn
        public bool Contains(float x, float y) => x >= X0 && x <= X1 && y >= Y0 && y <= Y1;
    }

    /// <summary>
    /// Bố cục map. Mọi toạ độ ở đây là "map pixel": x sang phải, y hướng XUỐNG, gốc ở góc trên-trái.
    /// Biển ở phía trên, bãi cát ở giữa, cỏ ở dưới cùng.
    /// </summary>
    public static class BeachLayout
    {
        public const int PPU = 16;
        public const int MapW = 256;
        public const int MapH = 480;

        // Vùng nhìn (màn hình dọc), px gốc. Luôn phóng bội số NGUYÊN cho pixel sắc nét; bề ngang co giãn theo máy
        // (phần thừa thành vùng nhìn rộng thêm thay vì viền đen), chiều cao giới hạn để mọi máy thấy biển phía trước gần như nhau.
        public const int BaseW = 180;          // bề ngang tối thiểu (bố cục giao diện thiết kế theo mốc này)
        public const int MaxViewW = 216;       // bề ngang tối đa (máy rộng hơn: thanh mỏng hai bên)
        public const int MinViewH = 300, MaxViewH = 420;   // chiều cao: máy dài hơn → thanh mỏng trên dưới
        public const int RefH = 320;           // khung chụp ảnh / công cụ Editor
        /// Bề ngang vùng nhìn hiện tại (px gốc) – giao diện bám theo mép thật.
        public static int RefW { get; private set; } = BaseW;
        /// Chiều cao vùng nhìn hiện tại (px gốc).
        public static int ViewH { get; private set; } = 400;
        /// Hệ số phóng (bội số nguyên) hiện tại.
        public static int ViewZoom { get; private set; } = 1;
        /// Báo khi vùng nhìn đổi kích thước (xoay / đổi cỡ cửa sổ) – dựng lại những thứ vẽ theo bề ngang.
        public static event System.Action ViewChanged;
        static int fitSW = -1, fitSH = -1;

        /// Tính vùng nhìn cho màn hình screenW × screenH px thật. Trả về true nếu đổi.
        public static bool FitView(int screenW, int screenH)
        {
            if (screenW <= 0 || screenH <= 0 || (screenW == fitSW && screenH == fitSH)) return false;
            fitSW = screenW; fitSH = screenH;
            int z = Mathf.Max(1, screenW / BaseW);                       // phóng lớn nhất mà bề ngang vẫn ≥ 180
            while (z > 1 && screenH / z < MinViewH) z--;                 // màn thấp (cửa sổ ngang trên máy tính): bớt phóng
            int w = Mathf.Clamp(screenW / z, 1, MaxViewW), h = Mathf.Clamp(screenH / z, 1, MaxViewH);
            // làm tròn xuống số CHẴN: Pixel Perfect Camera cần nửa màn hình là số px nguyên, kích thước lẻ
            // làm camera lệch nửa pixel (rung / mờ 1 hàng) và Unity báo "odd-numbered resolution".
            w = Mathf.Max(2, w & ~1); h = Mathf.Max(2, h & ~1);
            bool changed = w != RefW || h != ViewH || z != ViewZoom;
            RefW = w; ViewH = h; ViewZoom = z;
            if (changed) ViewChanged?.Invoke();
            return changed;
        }

        // ---------- Vùng hiển thị / vùng biển ----------
        // Đảo nằm ở đáy một vùng biển hình thang ngược (rộng dần ra phía trên).
        // Cạnh trên của hình thang co giãn theo thuyền đang dùng (SeaLimit = khoảng xa nhất được đi, px).
        // 1 mét = PxPerMeter px trên bản đồ: biển to hơn 30% nhưng số mét hiển thị giữ nguyên (750 / 2.400 / 4.500 / 7.500 m).
        // Mọi chỗ tính theo MÉT (vùng biển, số mét hiển thị, mốc phao) phải đổi qua PxPerMeter; khoảng cách trận đấu
        // (tầm cá mập, tầm lao, va chạm) vẫn tính bằng px như cũ.
        public const float PxPerMeter = 1.3f;
        /// Đổi số mét (hiển thị) ra px trên bản đồ.
        public static float Px(float meters) => meters * PxPerMeter;
        // Hình thang CHỈNH TRONG SCENE: object World/Sea/SeaArea (kéo tay cầm trong Scene view). Số dưới đây chỉ là giá trị
        // trước khi SeaArea nạp vào (SeaArea.Awake gọi ApplySea). Mép xa từng vùng: file Resources/Data/SeaZones_*.asset.
        public static int SeaCX { get; private set; } = 128;          // trục giữa của hình thang
        public static int SeaBotY { get; private set; } = 200;        // đáy hình thang (sát đảo)
        public static int PortY { get; private set; } = 102;          // mốc 0 m = chỗ neo thuyền ở bến nhỏ (khoảng cách tính từ đây)
        public static int SeaHalfBot { get; private set; } = 450;     // nửa bề ngang ở đáy
        public static float SeaSlope { get; private set; } = 0.51f;   // mỗi px ra xa, nửa bề ngang rộng thêm bấy nhiêu

        /// Do SeaArea gọi (lúc vào scene, hoặc khi chỉnh số trong Inspector lúc đang Play).
        public static void ApplySea(int centerX, int bottomY, int portY, int halfBottom, float slope)
        {
            SeaCX = centerX; SeaBotY = bottomY; PortY = portY; SeaHalfBot = halfBottom; SeaSlope = slope;
        }

        /// Mép xa nhất của mọi vùng ở mọi đảo (px) – khung để dựng mặt nước, giới hạn camera, chỗ đặt kỳ quan.
        public static int MaxSeaDistance => Mathf.RoundToInt(Px(Mathf.Max(SeaZones.LastLimit(SeaZones.BeachSet), SeaZones.LastLimit(SeaZones.IceSet))));
        public static int MaxSeaTopY => PortY - MaxSeaDistance;
        public static int MaxSeaHalfTop => SeaHalfBot + (int)(SeaSlope * (SeaBotY - MaxSeaTopY)) + 1;

        /// Khoảng cách xa nhất thuyền hiện tại được đi (px, đã đổi từ mét) – do Boat cập nhật theo loại thuyền.
        public static float SeaLimit = 2400f;
        public static float SeaTopY => PortY - SeaLimit;
        public static float SeaHalfAt(float y) => SeaHalfBot + SeaSlope * (SeaBotY - y);

        // World* = toàn bộ vùng có thể lọt vào khung hình (biển xa nhất + đảo + lề camera).
        public static int WorldX0 => SeaCX - MaxSeaHalfTop - 120;
        public static int WorldY0 => MaxSeaTopY - 240;
        public static int WorldW => (MaxSeaHalfTop + 120) * 2;
        public static int WorldH => MapH + 190 - WorldY0;

        // Nền cát + cỏ chỉ cần phủ quanh đảo (phần còn lại là biển)
        // bờ đảo đi theo HÌNH đảo, không theo vùng lái thuyền → số cố định (= tâm 128 ± nửa đáy 450 ± 18 lúc vẽ đảo)
        public const int ShoreDipL = -340, ShoreDipR = 596;   // ngoài hai mốc này bờ cong xuống, biển ôm lấy đảo
        public const int GroundX0 = ShoreDipL - 70, GroundY0 = 150, GroundW = ShoreDipR + 70 - GroundX0, GroundH = MapH + 190 - GroundY0;
        /// Vùng đi bộ được theo chiều ngang (bãi biển dài hơn hẳn khung MapW cũ).
        public const int LandX0 = ShoreDipL + 43, LandX1 = ShoreDipR - 43;
        public const int PadBottom = 190;

        /// Khoảng cách (px) từ điểm tới mép vùng biển hiện được đi; âm = đã ra ngoài.
        /// Chỉ tính hai cạnh xiên và cạnh trên – cạnh đáy là đảo.
        public static float SeaEdgeDistance(float x, float y) => SeaEdgeDistance(x, y, SeaLimit);

        public static float SeaEdgeDistance(float x, float y, float limit)
        {
            float side = (SeaHalfAt(y) - Mathf.Abs(x - SeaCX)) / Mathf.Sqrt(1f + SeaSlope * SeaSlope);
            return Mathf.Min(side, y - (PortY - limit));
        }

        /// Hướng vào trong vùng biển (đơn vị) tại một điểm gần mép.
        public static Vector2 SeaInward(float x, float y)
        {
            float side = (SeaHalfAt(y) - Mathf.Abs(x - SeaCX)) / Mathf.Sqrt(1f + SeaSlope * SeaSlope);
            if (y - SeaTopY < side) return new Vector2(0, 1);
            float s = Mathf.Sign(x - SeaCX);
            return new Vector2(-s, -SeaSlope).normalized;
        }

        // Bến gỗ chính (mép ngoài của mặt sàn)
        public const int DockX0 = 164, DockX1 = 188;
        public const int DockY0 = 52, DockY1 = 240;

        // Bến nhỏ bên trái: thân bến + sàn trống ở đầu
        public const int PierX0 = 86, PierX1 = 106, PierY0 = 150, PierY1 = 240;
        public const int PierPlatX0 = 70, PierPlatX1 = 122, PierPlatY0 = 118, PierPlatY1 = 152;

        // Nhà bè bên phải bến chính: lối ván + sàn (nhà ở nửa trên, hiên ở nửa dưới)
        public const int WalkX0 = 188, WalkX1 = 198, WalkY0 = 126, WalkY1 = 142;
        public const int RaftX0 = 198, RaftX1 = 252, RaftY0 = 84, RaftY1 = 148;
        public const int HutWallY = 124;                       // chân tường trước của nhà
        public static readonly Vector2 SmithPos = new Vector2(225, 115);   // chú thợ trong ô cửa quầy (đáy sprite nửa người)

        public static readonly Deck[] Decks =
        {
            new Deck { X0 = 165, Y0 = 55, X1 = 187, Y1 = 240, Place = "Bến gỗ", FromShore = true },
            new Deck { X0 = 185, Y0 = 128, X1 = 201, Y1 = 140, Place = "Nhà bè" },
            new Deck { X0 = 199, Y0 = 126, X1 = 251, Y1 = 147, Place = "Nhà bè" },
            new Deck { X0 = 87, Y0 = 150, X1 = 105, Y1 = 240, Place = "Bến nhỏ", FromShore = true },
            new Deck { X0 = 71, Y0 = 121, X1 = 121, Y1 = 152, Place = "Bến nhỏ" },
        };

        /// Vùng mặt nước bị công trình / thuyền chiếm – phao không được rơi vào đây (x, y, rộng, cao).
        public static readonly Rect[] WaterObstacles =
        {
            new Rect(160, 46, 32, 200),      // bến chính
            new Rect(186, 122, 14, 24),      // lối ván
            new Rect(194, 56, 62, 106),      // nhà bè + cọc

            new Rect(82, 148, 28, 96),       // thân bến nhỏ
            new Rect(66, 114, 60, 44),       // sàn bến nhỏ
        };

        /// Bóng công trình đổ xuống mặt nước.
        public static readonly Rect[] WaterShadows =
        {
            new Rect(162, 54, 32, 190),
            new Rect(188, 128, 12, 20),
            new Rect(198, 90, 60, 68),
            new Rect(84, 152, 28, 92),
            new Rect(70, 122, 58, 38),
        };

        /// Chân cọc cắm xuống nước (để vẽ gợn sóng), ngoài các cọc của bến chính.
        public static readonly Vector2[] Stilts =
        {
            // nhà bè: hàng cọc trước + cọc lối ván
            new Vector2(200, 157), new Vector2(217, 157), new Vector2(234, 157), new Vector2(250, 157),
            new Vector2(193, 148),
            // bến nhỏ: sàn + thân
            new Vector2(72, 158), new Vector2(120, 158), new Vector2(67, 132), new Vector2(125, 132),
            new Vector2(84, 176), new Vector2(108, 176), new Vector2(84, 198), new Vector2(108, 198),
        };

        public static readonly Vector2 FirePos = new Vector2(96, 318);
        public static readonly Vector2 LanternPos = new Vector2(186, 46);   // vị trí đèn (kính)
        // Thuyền neo ở đầu bến nhỏ bên trái, mũi quay sang phải
        public static readonly Vector2 MoorPos = new Vector2(96, 102);
        public static readonly Vector2 DisembarkPos = new Vector2(80, 136);   // chỗ đứng trên sàn bến khi lên / xuống thuyền (mép trái sàn, cạnh thuyền neo dọc)
        public static readonly Vector2 TentBase = new Vector2(42, 292);
        public static readonly Vector2 PlayerStart = new Vector2(112, 372);
        /// Chỗ đứng khi vừa đi phà tới (cuối bến gỗ bên phải, cạnh thuyền trưởng).
        public static readonly Vector2 FerryArrival = new Vector2(176, 76);
        static readonly Vector2 DefChestPos = new Vector2(77, 291);
        /// Hòm đồ: lấy vị trí từ vật "Chest" trong scene (Interactable) nếu có.
        public static Vector2 ChestPos => Interactable.FootOr(SpotRole.Chest, DefChestPos);     // hòm đồ cạnh lửa trại (mở balo)
        public const float MoonX = 66f;

        // ---------- Đảo Băng ----------
        /// Hồ băng bên trái làng (elip) + 4 lỗ câu khoét sẵn trên mặt băng.
        public static readonly Vector2 IceLakeC = new Vector2(-160, 322);
        public const float IceLakeRX = 76f, IceLakeRY = 42f;
        public static readonly Vector2[] IceHoles =
        {
            new Vector2(-204, 314), new Vector2(-154, 302), new Vector2(-178, 340), new Vector2(-122, 330),
        };
        /// Độ "ở trong" hồ: < 1 là trên mặt băng.
        public static float IceLakeE(float x, float y)
        {
            float ex = (x - IceLakeC.x) / IceLakeRX, ey = (y - IceLakeC.y) / IceLakeRY;
            return ex * ex + ey * ey;
        }
        /// Lối mòn trong làng tuyết: (ax, ay, bx, by), bề rộng nửa = 5.
        public static readonly Vector4[] IcePaths =
        {
            new Vector4(96, 318, 176, 250), new Vector4(96, 318, 96, 250), new Vector4(96, 318, 52, 300),
            new Vector4(96, 318, 224, 284), new Vector4(176, 250, 224, 284), new Vector4(96, 318, -80, 326),
            new Vector4(96, 318, 112, 372), new Vector4(112, 372, 124, 440),
        };
        public static float IcePathDist(float x, float y)
        {
            float best = 1e9f;
            var p = new Vector2(x, y);
            foreach (var s in IcePaths)
            {
                Vector2 a = new Vector2(s.x, s.y), b = new Vector2(s.z, s.w), ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }

        /// Đá ngầm: (x, y, bán kính). 3 hòn gần đảo + một loạt hòn rải rác ngoài khơi.
        /// Đá ngầm (x, y, bán kính). Mặc định sinh ngẫu nhiên cố định; Đảo Dừa lấy từ các vật SeaRock trong scene (IslandMap.Init).
        public static Vector3[] SeaRocks { get; private set; } = MakeSeaRocks();
        /// Đảo Băng: tảng băng đang bị thú dữ húc tan (tạm hết va chạm / bọt quanh chân) – xem IceBergs.
        public static bool[] RockGone { get; private set; } = new bool[SeaRocks.Length];

        /// Thay danh sách đá ngầm (từ scene). Phao ranh giới tính lại cho khỏi trùng đá.
        public static void SetSeaRocks(Vector3[] rocks)
        {
            SeaRocks = rocks;
            RockGone = new bool[rocks.Length];
            buoys = null;
            RockVersion++;
        }

        /// Về bộ đá mặc định (Đảo Băng – chưa có scene riêng).
        public static void ResetSeaRocks() => SetSeaRocks(MakeSeaRocks());
        /// Tăng mỗi lần có tảng băng tan / mọc lại (mặt nước dựng lại danh sách đá).
        public static int RockVersion;

        static Vector3[] MakeSeaRocks()
        {
            var list = new List<Vector3> { new Vector3(-34, 116, 6), new Vector3(-16, 136, 4), new Vector3(232, 182, 5) };
            var rng = new System.Random(41);
            int guard = 0;
            while (list.Count < 240 && guard++ < 40000)
            {
                float y = rng.Next(MaxSeaTopY + 40, 40);
                float half = SeaHalfAt(y) - 40;
                float x = SeaCX + ((float)rng.NextDouble() * 2 - 1) * half;
                float r = 4 + rng.Next(0, 6);
                var p = new Vector2(x, y);
                if (Vector2.Distance(p, new Vector2(SeaCX, 60)) < 220) continue;      // chừa vùng quanh bến
                if (Vector2.Distance(p, new Vector2(SeaCX, PortY - 9520)) < 420) continue;   // chừa quanh đảo hải đăng (Lighthouse.Center)
                bool tooClose = false;
                foreach (var o in list) if (Vector2.Distance(p, new Vector2(o.x, o.y)) < 200) tooClose = true;
                if (tooClose) continue;
                list.Add(new Vector3(Mathf.Round(x), Mathf.Round(y), r));
            }
            return list.ToArray();
        }

        /// Phao đèn đánh dấu ranh giới các vùng biển (750 m, 2400 m, 4500 m), cách đều nhau.
        static Vector2[] buoys;
        public static Vector2[] Buoys => buoys ?? (buoys = MakeBuoys());

        static Vector2[] MakeBuoys()
        {
            var list = new List<Vector2>();
            int[] marks = { 750, 2400, 4500 };
            foreach (int d in marks)
            {
                float y = Mathf.Round(PortY - d * PxPerMeter);
                float half = SeaHalfAt(y) - 30;
                int n = Mathf.Max(2, Mathf.RoundToInt(half * 2 / 260f));
                for (int i = 0; i <= n; i++)
                {
                    var p = new Vector2(Mathf.Round(SeaCX - half + half * 2 * i / n), y);
                    bool rock = false;
                    foreach (var r in SeaRocks) if (Vector2.Distance(p, new Vector2(r.x, r.y)) < r.z + 14) rock = true;
                    if (!rock) list.Add(p);
                }
            }
            return list.ToArray();
        }

        // ---------- Sorting orders ----------
        public const int OrderSand = -200;
        public const int OrderFootprint = -190;
        public const int OrderGroundDecal = -170;
        public const int OrderWater = -150;
        public const int OrderWaterFx = -149;
        public const int OrderSeaRock = -148;
        public const int OrderBoat = -140;
        public const int OrderBobber = -138;
        public const int OrderDock = -120;
        public const int OrderDockDecal = -118;
        public const int OrderShadow = -110;
        public const int OrderSmoke = 1500;
        /// Viền tối quanh màn hình: trên cả đảo lẫn mọi lớp trong thủy cung (2900–3135), dưới huy hiệu / joystick / HUD (3137+).
        public const int OrderVignette = 3136;

        /// Thứ tự vẽ theo chiều sâu: vật càng ở dưới màn hình càng được vẽ sau.
        /// Ngoài khơi (y âm) được nén lại trong khoảng (-130, 0) để luôn nằm TRÊN lớp nước (-150).
        public static int Order(float mapY) =>
            mapY >= 0f ? Mathf.RoundToInt(mapY * 2f) : Mathf.RoundToInt(-130f * (1f - Mathf.Exp(mapY / 150f)));

        // ---------- Toạ độ ----------
        /// Order() ngoài khơi bị nén (nhiều vật trùng thứ tự vẽ) → mọi vật đều có z theo y để
        /// vật ở thấp hơn trên màn hình (y lớn hơn) vẫn được vẽ đè lên vật ở xa hơn.
        public static Vector3 ToWorld(float x, float y, float z = 0) =>
            new Vector3(Snap(x / PPU), Snap((MapH - y) / PPU), z == 0f ? -y * 0.0001f : z);

        public static Vector3 ToWorld(Vector2 p, float z = 0) => ToWorld(p.x, p.y, z);

        public static Vector2 ToMap(Vector3 w) => new Vector2(w.x * PPU, MapH - w.y * PPU);

        public static float Snap(float units) => Mathf.Round(units * PPU) / PPU;

        // ---------- Địa hình ----------
        /// Đường bờ cơ sở (y của mép nước khi nước rút hẳn).
        /// Hai bên đảo bờ cong xuống để biển bao quanh đảo.
        public static float Shore(float x) =>
            205f + 7f * Mathf.Sin(x * 0.031f + 0.6f) + 3f * Mathf.Sin(x * 0.083f + 2.0f)
            + 0.5f * Mathf.Pow(Mathf.Max(0f, ShoreDipL - x), 1.5f) + 0.5f * Mathf.Pow(Mathf.Max(0f, x - ShoreDipR), 1.5f);

        /// Sóng tràn lên bờ rồi rút, trả về độ lệch so với Shore().
        public static float Wash(float x, float t)
        {
            float p = t * 0.85f + x * 0.012f + Mathf.Sin(x * 0.05f) * 0.4f;
            return 4f + 5f * Mathf.Sin(p) + 1.5f * Mathf.Sin(t * 1.9f + x * 0.07f);
        }

        /// Wash đang dâng lên (true) hay rút xuống.
        public static bool WashAdvancing(float x, float t)
        {
            float p = t * 0.85f + x * 0.012f + Mathf.Sin(x * 0.05f) * 0.4f;
            return Mathf.Cos(p) > 0;
        }

        public static float WaterEdge(float x, float t) => Shore(x) + Wash(x, t);

        public static float GrassTop(float x) =>
            416f + 6f * Mathf.Sin(x * 0.045f + 1.3f) + 4f * Mathf.Sin(x * 0.13f);

        /// Sàn gỗ chứa điểm (x, y), null nếu không đứng trên sàn nào.
        public static Deck DeckAt(float x, float y)
        {
            foreach (var d in Decks)
                if (d.Contains(x, y)) return d;
            return null;
        }

        public static bool OnDock(float x, float y) => DeckAt(x, y) != null;

        /// Vật cản di động trên mặt nước (thuyền) – do Boat đăng ký.
        /// Vật cản mặt nước dựng lúc chạy (tàu neo của thuyền trưởng…) – xóa cùng ClearColliders.
        public static readonly List<Rect> ExtraObstacles = new List<Rect>();

        public static System.Func<float, float, bool> DynamicBlock;

        /// Điểm mặt nước trống, đủ xa bờ để thả phao.
        public static bool OpenWater(float x, float y) => OpenWater(x, y, SeaLimit);

        public static bool OpenWater(float x, float y, float limit)
        {
            // trong vùng biển hình thang (chừa một khoảng so với mép), không chạm bờ
            if (SeaEdgeDistance(x, y, limit) < 8f) return false;
            if (y > Shore(x) - 10) return false;
            foreach (var r in WaterObstacles)
                if (r.Contains(new Vector2(x, y))) return false;
            foreach (var r in ExtraObstacles)
                if (r.Contains(new Vector2(x, y))) return false;
            if (DynamicBlock != null && DynamicBlock(x, y)) return false;
            for (int i = 0; i < SeaRocks.Length; i++)
            {
                if (RockGone[i]) continue;
                var r = SeaRocks[i];
                if (Vector2.Distance(new Vector2(x, y), new Vector2(r.x, r.y)) < r.z + 7) return false;
            }
            return true;
        }

        // ---------- Va chạm ----------
        struct Circle { public float x, y, r; }
        struct Box { public float x0, y0, x1, y1; }

        static readonly List<Circle> circles = new List<Circle>();
        static readonly List<Box> boxes = new List<Box>();

        public static void ClearColliders() { circles.Clear(); boxes.Clear(); ExtraObstacles.Clear(); }
        public static void AddCircle(float x, float y, float r) => circles.Add(new Circle { x = x, y = y, r = r });
        public static void AddBox(float x0, float y0, float x1, float y1) => boxes.Add(new Box { x0 = x0, y0 = y0, x1 = x1, y1 = y1 });

        public static bool Walkable(float x, float y)
        {
            if (Lighthouse.Active && Lighthouse.InArea(x, y)) return Lighthouse.Walkable(x, y);   // đảo hải đăng ngoài khơi
            if (x < LandX0 || x > LandX1 || y > MapH - 4) return false;

            if (!OnDock(x, y))
            {
                // Không bước xuống nước (cho phép đi trên cát ướt)
                if (y < Shore(x) + 4f) return false;
                // Không đi xuyên qua thân bến từ hai bên
                foreach (var d in Decks)
                    if (d.FromShore && x > d.X0 - 3 && x < d.X1 + 3 && y < d.Y1 - 2) return false;
            }

            foreach (var c in circles)
            {
                float dx = x - c.x, dy = (y - c.y) * 1.6f;
                if (dx * dx + dy * dy < c.r * c.r) return false;
            }
            foreach (var b in boxes)
                if (x > b.x0 && x < b.x1 && y > b.y0 && y < b.y1) return false;
            return true;
        }
    }
}
