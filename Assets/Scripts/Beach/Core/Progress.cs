using System;
using System.Collections.Generic;
using UnityEngine;
using Beach.Fishing;
using Beach.UI;

namespace Beach
{
    public class GearTier
    {
        public string Name;
        public int Price;
        public int Capacity;     // balo: số cá chứa được
    }

    /// Một chiếc cần câu bán ở quầy chú Ba. Mỗi vùng biển có một cần "đúng vùng":
    /// với cần đó, cá Huyền thoại mạnh nhất vùng giật mỗi cú ≈ 1/2 vùng xanh (khó nhưng thắng được).
    public class RodType
    {
        public string Name;
        public int Price;
        public float Power;      // sức cần – so với FishData.Power (sức con cá)
        public int Luck;         // may mắn (thang 0..10 như trước): tăng tỉ lệ cá hiếm và cá to
        public string Zone;      // vùng biển phù hợp
        public bool AdUnlock;    // true = mở bằng xem quảng cáo (không bán xu, không nằm trong 4 cần/đảo)
        public IslandId AdIsland;// tiệm đảo nào bán cần quảng cáo
    }

    /// <summary>
    /// Tiến trình người chơi: tiền, cấp balo, cần câu đang có, cá trong balo. Tự lưu vào PlayerPrefs.
    ///
    /// Cần câu: mua từng chiếc ở quầy chú Ba (không còn nâng chỉ số). Mỗi cần có sức + may mắn riêng,
    /// mỗi chiếc hợp với một vùng biển của đảo 1 (xem Rods).
    /// </summary>
    public static class Progress
    {
        static GearTier[] bags;
        /// Các cấp balo – dữ liệu trong Assets/Data/RodDatabase.asset.
        public static GearTier[] Bags
        {
            get
            {
                if (bags == null)
                {
                    var src = Beach.Data.RodDatabase.Load().bags;
                    bags = new GearTier[src.Count];
                    for (int i = 0; i < bags.Length; i++) bags[i] = new GearTier { Name = src[i].name, Price = src[i].price, Capacity = src[i].capacity };
                }
                return bags;
            }
        }

        public const int MaxStat = 10;
        /// Số liệu kinh tế (giá, công thức lao…) – file Assets/Data/EconomyData.asset, ô Systems/Shop → Economy Data.
        static Beach.Data.EconomyData Eco => Beach.Data.EconomyData.Load();
        public static int StartMoney => Eco.startMoney;

        /// 8 cần: 4 của Đảo Dừa (0–3, bán ở chú Ba) + 4 của Đảo Băng (4–7, bán ở Bác Thiết).
        /// Sức cần = 2,8 × sức con Huyền thoại mạnh nhất vùng phù hợp; mỗi vùng mạnh gấp đôi vùng trước, nối tiếp qua 2 đảo
        /// (100 / 200 / 400 / 800 → 1.600 / 3.200 / 6.400 / 12.800).
        /// Giá (vòng chơi nhanh) = trung vị tiền bán 12 con cá câu ở vùng TRƯỚC bằng cần của vùng đó, có tính bảo đảm cá lớn
        /// → người chơi trung bình đủ tiền ở con thứ 12–13, ~72% đủ trong 15 con (mô phỏng scratchpad StarterEcon.cs).
        /// Riêng Cần thường = tiền 7 con đầu: con hướng dẫn + 3 con + Cực hiếm (con 5) + Huyền thoại (con 6) đảm bảo + 1 con nữa.
        static RodType[] rods;
        /// Dữ liệu cần – trong Assets/Data/RodDatabase.asset (Inspector).
        public static RodType[] Rods
        {
            get
            {
                if (rods == null)
                {
                    var src = Beach.Data.RodDatabase.Load().rods;
                    rods = new RodType[src.Count];
                    for (int i = 0; i < rods.Length; i++)
                        rods[i] = new RodType { Name = src[i].name, Price = src[i].price, Power = src[i].power, Luck = src[i].luck, Zone = src[i].zone, AdUnlock = src[i].adUnlock, AdIsland = src[i].adIsland };
                }
                return rods;
            }
        }
        public const int RodsPerIsland = 4;
        /// Chỉ số cần đầu tiên bán ở đảo đang đứng (0 Đảo Dừa · 4 Đảo Băng).
        public static int IslandRod0 => Islands.IsIce ? RodsPerIsland : 0;

        /// Chỉ số cần mở bằng quảng cáo của tiệm ở đảo đang đứng (-1 = đảo này không có).
        public static int IslandAdRod
        {
            get
            {
                var all = Rods;
                var isl = Islands.IsIce ? IslandId.Ice : IslandId.Beach;
                for (int i = 0; i < all.Length; i++) if (all[i].AdUnlock && all[i].AdIsland == isl) return i;
                return -1;
            }
        }

        /// Đã có ít nhất một cần BÁN XU ngoài cành cây (cần quảng cáo không tính – dùng cho nhiệm vụ "mua cần").
        public static bool OwnsPaidUpgradeRod
        {
            get { for (int i = 1; i < Rods.Length; i++) if (!Rods[i].AdUnlock && OwnsRod(i)) return true; return false; }
        }

        public static int Money { get; private set; }
        public static int BagTier { get; private set; }
        public static GearTier Bag => Bags[BagTier];

        /// Bit i = đã có cần loại i (cành cây luôn có).
        public static int RodsOwned { get; private set; } = 1;
        public static int EquippedRod { get; private set; }
        public static bool OwnsRod(int i) => (RodsOwned & (1 << i)) != 0;
        public static RodType Rod => Rods[EquippedRod];

        /// Kiểu dáng cần câu (0..3) = cần đang dùng.
        public static int RodTier => EquippedRod;
        public static string RodName => Rod.Name;
        public static float RodPower => Rod.Power;
        public static int Luck => Rod.Luck;

        /// Chiếc cần kế tiếp chưa có ở đảo đang đứng (-1 = có đủ cả).
        public static int CheapestRodToBuy
        {
            get { for (int i = IslandRod0; i < IslandRod0 + RodsPerIsland; i++) if (!OwnsRod(i)) return i; return -1; }
        }

        public static bool TryBuyRod(int i)
        {
            if (i < 0 || i >= Rods.Length || OwnsRod(i) || Rods[i].AdUnlock) return false;
            if (Money < Rods[i].Price) return false;
            Pay(Rods[i].Price);
            RodsOwned |= 1 << i;
            EquippedRod = i;
            Changed();
            GameAnalytics.OnPurchase("rod", Rods[i].Name, Rods[i].Price);
            return true;
        }

        /// Nhận cần mở bằng quảng cáo (sau khi xem xong): không trừ xu, dùng luôn như lúc mua.
        public static bool GrantAdRod(int i)
        {
            if (i < 0 || i >= Rods.Length || !Rods[i].AdUnlock || OwnsRod(i)) return false;
            RodsOwned |= 1 << i;
            EquippedRod = i;
            Changed();
            return true;
        }

        public static void EquipRod(int i)
        {
            if (i < 0 || i >= Rods.Length || !OwnsRod(i)) return;
            EquippedRod = i;
            Changed();
        }

        /// Làm tròn giá cho dễ đọc: dưới 100 → bội 5, dưới 1.000 → bội 10, còn lại → bội 50.
        static int Nice(float p)
        {
            int step = p < 100f ? 5 : p < 1000f ? 10 : 50;
            return Mathf.RoundToInt(p / step) * step;
        }

        /// Tăng mỗi khi có gì thay đổi để giao diện biết lúc nào cần vẽ lại.
        public static int Version { get; private set; }

        public static void Changed()
        {
            Version++;
            Save();
        }

        public static void AddDiamonds(int amount)
        {
            Diamonds = Mathf.Max(0, Diamonds + amount);
            Changed();
        }

        /// Cộng tiền. coinSound = false khi chỗ gọi đã có tiếng riêng (hoàn thành nhiệm vụ, mở rương).
        public static void AddMoney(int amount, bool coinSound = true)
        {
            Money = Mathf.Max(0, Money + amount);
            if (amount > 0 && coinSound) GameAudio.Play(Sfx.Coin);
            Changed();
        }

        /// Trừ tiền khi mua / sửa / nâng cấp (đã kiểm tra đủ tiền) + tiếng mua hàng.
        static void Pay(int cost)
        {
            Money -= cost;
            if (cost > 0) GameAudio.Play(Sfx.Purchase);   // đồ nhận miễn phí (xem quảng cáo) tự phát tiếng ở chỗ gọi
        }

        public static bool TryBuyBag()
        {
            if (BagTier >= Bags.Length - 1) return false;
            var next = Bags[BagTier + 1];
            if (Money < next.Price) return false;
            Pay(next.Price);
            BagTier++;
            Changed();
            return true;
        }

        // ---------------- thuyền ----------------
        /// Bit i = đã sở hữu thuyền loại i (thuyền chèo luôn có).
        public static int BoatsOwned { get; private set; } = 1;
        /// Bit i = thuyền loại i đang bị vỡ, phải trả tiền sửa.
        public static int BoatsBroken { get; private set; }
        public static int EquippedBoat { get; private set; }
        public static BoatType Boat => BoatTypes.All[EquippedBoat];

        public static bool OwnsBoat(int i) => (BoatsOwned & (1 << i)) != 0;
        public static bool BoatBroken(int i) => (BoatsBroken & (1 << i)) != 0;

        public static bool TryBuyBoat(int i)
        {
            if (OwnsBoat(i)) return false;
            var b = BoatTypes.All[i];
            if (Money < b.Price) return false;
            Pay(b.Price);
            BoatsOwned |= 1 << i;
            EquippedBoat = i;
            Changed();
            if (b.Price > 0) GameAnalytics.OnPurchase("boat", b.Name, b.Price);   // thuyền nhận bằng quảng cáo (giá 0) đã có ad_reward
            return true;
        }

        public static void EquipBoat(int i)
        {
            if (!OwnsBoat(i)) return;
            EquippedBoat = i;
            Changed();
        }

        public static void SetBoatBroken(int i, bool broken)
        {
            if (broken) BoatsBroken |= 1 << i; else BoatsBroken &= ~(1 << i);
            Changed();
        }

        public static bool TryRepairBoat(int i)
        {
            if (!BoatBroken(i)) return false;
            int cost = BoatTypes.All[i].RepairCost;
            if (Money < cost) return false;
            Pay(cost);
            BoatsBroken &= ~(1 << i);
            Changed();
            return true;
        }

        // ---------------- lao móc (săn cá mập) ----------------
        public static int HarpoonPrice => Eco.harpoonPrice;          // ≈ 3 con Biển khơi
        public static string[] HarpoonStatNames => Eco.harpoonStatNames;
        static float[] HarpoonBase => Eco.harpoonBase;           // nâng hết 3 chỉ số ≈ 33.000 (≈ 12 con Vực thẳm)
        static float[] HarpoonGrowth => Eco.harpoonGrowth;
        static readonly int[] hstats = new int[3];

        public static bool HasHarpoon { get; private set; }
        public static int HarpoonStat(int i) => hstats[i];
        /// Sát thương mỗi phát: 12 → 30.
        public static float HarpoonDamageAt(int lv) => Eco.harpoonDamageBase + Eco.harpoonDamagePerLevel * lv;
        /// Tầm ném (px tính từ người ném): 70 → 110.
        public static float HarpoonRangeAt(int lv) => Eco.harpoonRangeBase + Eco.harpoonRangePerLevel * lv;
        /// Giây giữa hai lần ném: 1.2 → 0.5.
        public static float HarpoonCooldownAt(int lv) => Eco.harpoonCooldownBase - Eco.harpoonCooldownPerLevel * lv;
        public static float HarpoonDamage => HarpoonDamageAt(hstats[0]);
        public static float HarpoonRange => HarpoonRangeAt(hstats[1]);
        public static float HarpoonCooldown => HarpoonCooldownAt(hstats[2]);

        public static int HarpoonStatPrice(int i)
        {
            int lv = hstats[i];
            if (lv >= MaxStat) return 0;
            return Nice(HarpoonBase[i] * Mathf.Pow(HarpoonGrowth[i], lv));
        }

        public static bool TryBuyHarpoon()
        {
            if (HasHarpoon || Money < HarpoonPrice) return false;
            Pay(HarpoonPrice);
            HasHarpoon = true;
            Changed();
            return true;
        }

        public static bool TryBuyHarpoonStat(int i)
        {
            if (!HasHarpoon || hstats[i] >= MaxStat) return false;
            int price = HarpoonStatPrice(i);
            if (Money < price) return false;
            Pay(price);
            hstats[i]++;
            Changed();
            return true;
        }

        // ---------------- đảo băng ----------------
        public static int IceSpeciesNeeded => Eco.iceSpeciesNeeded;     // album 30 loài
        public static int IceUnlockPrice => Eco.iceUnlockPrice;         // ≈ 20 con Vực thẳm (Cần vàng + Tàu cá lớn)
        /// THỬ NGHIỆM (chỉ trong Editor): true = tuyến Đảo Băng luôn mở sẵn. Đổi về false khi muốn chơi đúng luật.
        public static readonly bool DevIceOpen = false;      // readonly (không phải const) để trình biên dịch khỏi cảnh báo "code không chạy tới"
        /// Bản build thử nghiệm (define BIENDAO_TEST): số xu tối thiểu có sẵn khi mở game.
        public static int TestMoney => Eco.testMoney;
        public static IslandId CurrentIsland { get; private set; }
        public static bool IceUnlocked { get; private set; }

        /// Số loài đã CÂU được (album, không tính cá mập săn bằng lao).
        public static int CaughtSpeciesCount
        {
            get { int n = 0; foreach (var s in FishData.All) if (!s.Hunted && Discovered(s.Id)) n++; return n; }
        }

        public static bool CanUnlockIce => !IceUnlocked && CaughtSpeciesCount >= IceSpeciesNeeded && Money >= IceUnlockPrice;

        public static bool TryUnlockIce()
        {
            if (!CanUnlockIce) return false;
            Pay(IceUnlockPrice);
            IceUnlocked = true;
            Changed();
            return true;
        }

#if UNITY_EDITOR
        /// Chỉ trong Editor: mở tuyến Đảo Băng ngay (phím F8 cạnh thuyền trưởng) để thử nghiệm.
        public static void DebugUnlockIce()
        {
            IceUnlocked = true;
            Changed();
        }
#endif

        public static void SetIsland(IslandId id)
        {
            CurrentIsland = id;
            Changed();
        }

        // ---------------- album: các loài đã bắt được ----------------
        static readonly List<int> albumBest = new List<int>();     // cm lớn nhất theo Id loài (0 = chưa bắt)
        static readonly List<int> albumCount = new List<int>();    // số con đã bắt theo Id loài

        public static int AlbumBest(int id) => id >= 0 && id < albumBest.Count ? albumBest[id] : 0;
        public static int AlbumCount(int id) => id >= 0 && id < albumCount.Count ? albumCount[id] : 0;
        public static bool Discovered(int id) => AlbumCount(id) > 0;

        public static int DiscoveredCount
        {
            get { int n = 0; foreach (int v in albumCount) if (v > 0) n++; return n; }
        }

        /// Ghi một con vào album. Trả về true nếu là loài mới.
        public static bool RecordCatch(Catch c, bool save = true)
        {
            int id = c.Species.Id;
            while (albumBest.Count <= id) { albumBest.Add(0); albumCount.Add(0); }
            bool isNew = albumCount[id] == 0;
            albumCount[id]++;
            if (c.Cm > albumBest[id]) albumBest[id] = c.Cm;
            if (save) Changed();
            return isNew;
        }

        /// Tổng số con cá đã CÂU được (album, không tính thú săn bằng lao).
        public static int FishCaughtCount
        {
            get { int n = 0; foreach (var s in FishData.All) if (!s.Hunted) n += AlbumCount(s.Id); return n; }
        }

        // ---------------- kim cương + thành tựu ----------------
        public static int Diamonds { get; private set; }

        /// Bảo đảm cá lớn: số lần cá Thường / Không phổ biến / Hiếm cắn câu liên tiếp kể từ lần CÂU ĐƯỢC Sử thi / Huyền thoại gần nhất.
        /// Mỗi lần +1% tỉ lệ Sử thi và +1% Huyền thoại; đủ 15 lần thì con kế chắc chắn Sử thi / Huyền thoại (50/50). Chung mọi vùng.
        public static int PityCount { get; private set; }
        public static void AddPity() { PityCount++; Changed(); }
        public static void ResetPity() { if (PityCount == 0) return; PityCount = 0; Changed(); }

        /// Mở màn: lần cắn câu sau khi đã kéo được 4 con là Cực hiếm Cá Ngừ Vây Vàng, sau 5 con là Huyền thoại Cá Đèn Lồng
        /// (con hướng dẫn tính là con số 1). Mỗi suất chỉ một lần: cá sổng là mất suất.
        public static int StarterEpicAt => Eco.starterEpicAt;
        public static int StarterLegendAt => Eco.starterLegendAt;
        public static bool StarterEpicUsed { get; private set; }
        public static bool StarterLegendUsed { get; private set; }
        /// Lần cắn câu này có phải con đảm bảo không: 0 không · 1 Cực hiếm · 2 Huyền thoại. Gọi là dùng luôn suất.
        public static int TakeStarterFish()
        {
            int n = FishCaughtCount;
            if (n == StarterEpicAt && !StarterEpicUsed) { StarterEpicUsed = true; Changed(); return 1; }
            if (n == StarterLegendAt && !StarterLegendUsed) { StarterLegendUsed = true; Changed(); return 2; }
            return 0;
        }
        /// Số thủy quái (cá mập, hải cẩu, Greenland, orca) đã hạ gục bằng lao.
        public static int HuntKills { get; private set; }
        static readonly int[] achClaimed = new int[3];
        /// Số bậc đã nhận thưởng của thành tựu track (0..4).
        public static int AchClaimed(int track) => achClaimed[track];

        public static void AddHuntKill()
        {
            HuntKills++;
            Changed();
        }

        /// Nhận thưởng bậc kế tiếp của thành tựu track: + kim cương, mở bậc sau.
        public static void ClaimAchievement(int track, int diamonds)
        {
            achClaimed[track]++;
            Diamonds += Mathf.Max(0, diamonds);
            Changed();
        }

        // ---------------- thủy cung (mỗi đảo một cái) ----------------
        public const int TankCapacity = 12;
        static readonly bool[] aquariumBuilt = new bool[2];
        static readonly List<Catch>[] tanks = { new List<Catch>(), new List<Catch>() };

        public static int AquariumPrice(IslandId id) => id == IslandId.Ice ? Eco.aquariumPriceIce : Eco.aquariumPriceBeach;   // ≈ 12 con Biển Tuyết / Biển sâu
        public static bool AquariumBuilt(IslandId id) => aquariumBuilt[(int)id];
        public static IReadOnlyList<Catch> Tank(IslandId id) => tanks[(int)id];

        public static bool TryBuildAquarium(IslandId id)
        {
            int price = AquariumPrice(id);
            if (aquariumBuilt[(int)id] || Money < price) return false;
            Pay(price);
            aquariumBuilt[(int)id] = true;
            Changed();
            return true;
        }

        /// Thả con cá thứ bagIndex trong balo vào bể của đảo id. Thú săn (xác) không thả được.
        public static bool MoveToTank(IslandId id, int bagIndex)
        {
            var tank = tanks[(int)id];
            if (bagIndex < 0 || bagIndex >= Backpack.Fish.Count || tank.Count >= TankCapacity) return false;
            var c = Backpack.Fish[bagIndex];
            if (c.Species.Hunted) return false;
            Backpack.RemoveAt(bagIndex);
            tank.Add(c);
            Changed();
            return true;
        }

        /// Vớt con cá thứ tankIndex trong bể ra balo (balo phải còn chỗ).
        public static bool MoveToBag(IslandId id, int tankIndex)
        {
            var tank = tanks[(int)id];
            if (tankIndex < 0 || tankIndex >= tank.Count || Backpack.IsFull) return false;
            var c = tank[tankIndex];
            tank.RemoveAt(tankIndex);
            Backpack.Add(c);
            Changed();
            return true;
        }

        // ---------------- cá mập săn được, chờ vào balo ----------------
        // Cập bến thì xác cá mập đang kéo được chuyển vào đây; balo còn chỗ là vào balo ngay.
        static readonly List<Catch> pendingHunt = new List<Catch>();
        public static IReadOnlyList<Catch> PendingHunt => pendingHunt;

        public static void AddPendingHunt(Catch c)
        {
            pendingHunt.Add(c);
            Changed();
        }

        /// Chuyển cá mập đang chờ vào balo tới khi balo đầy. Trả về số con đã chuyển.
        public static int DeliverPendingHunt(List<Catch> delivered = null)
        {
            int n = 0;
            while (pendingHunt.Count > 0 && !Backpack.IsFull)
            {
                var c = pendingHunt[0];
                pendingHunt.RemoveAt(0);
                Backpack.Add(c);
                delivered?.Add(c);
                n++;
            }
            if (n > 0) Changed();
            return n;
        }

        // ---------------- lưu / tải ----------------
        const string Key = "BienDao.Save.v1";

        // k = Mã loài (bản mới). s = số thứ tự loài (chỉ bản lưu cũ, đổi qua FishDatabase.legacyOrder); bản mới ghi s = -1.
        [Serializable] class FishSave { public string k; public int s = -1; public int cm; public float kg; public string place; public bool big; }
        [Serializable]
        class SaveData
        {
            public int money, bag;
            public int rod = 0;             // bản lưu cũ: cấp cần 0..3
            public int str, spd, luck;
            public bool stats;              // true = bản lưu đã có 3 chỉ số (bản cũ – nay đổi sang cần)
            public int rodsOwned, rodEquipped;
            public bool rods;               // true = bản lưu đã dùng kiểu mua từng cần
            public int boatsOwned, boatsBroken, boatEquipped;
            public List<FishSave> fish = new List<FishSave>();
            public bool harpoon;
            public int hdmg, hrange, hspeed;
            public List<FishSave> pendingHunt = new List<FishSave>();
            public bool album;                                   // false = bản lưu cũ chưa có album
            public int island;
            public bool iceUnlocked;
            public List<int> albumBest = new List<int>(), albumCount = new List<int>();   // bản lưu cũ: theo số thứ tự loài
            public List<string> albumK = new List<string>();                              // bản mới: theo Mã loài
            public List<int> albumB = new List<int>(), albumC = new List<int>();
            // kim cương + thành tựu (bậc đã nhận của từng loại) + số thủy quái đã hạ
            public int diamonds;
            public int pity;
            public bool starterEp, starterLg;       // đã dùng suất cá Cực hiếm / Huyền thoại mở màn
            public int[] ach = new int[0];
            public int huntKills;
            public bool huntKillsSet;               // false = bản lưu cũ: lấy số thú đã mang về trong album làm số khởi đầu
            // thủy cung của từng đảo: đã xây chưa + cá trong bể
            public bool aqBeach, aqIce;
            public List<FishSave> tankBeach = new List<FishSave>(), tankIce = new List<FishSave>();
        }

        static FishSave ToSave(Catch f) => new FishSave { k = f.Species.Key, s = -1, cm = f.Cm, kg = f.Kg, place = f.Place, big = f.Big };

        /// Loài theo bản lưu: Mã (bản mới) hoặc số thứ tự cũ → FishDatabase.legacyOrder. null = loài đã bị bỏ khỏi game.
        static FishSpecies SavedSpecies(string key, int legacyIndex)
        {
            if (!string.IsNullOrEmpty(key)) return FishData.ByKey(key);
            var old = Beach.Data.FishDatabase.Load().legacyOrder;
            return legacyIndex >= 0 && legacyIndex < old.Count ? FishData.Of(old[legacyIndex]) : null;
        }

        static bool FromSave(FishSave f, out Catch c)
        {
            c = default;
            var sp = SavedSpecies(f.k, f.s);
            if (sp == null) { Debug.LogWarning("[Beach] Bản lưu có cá loài \"" + (f.k ?? "#" + f.s) + "\" không còn trong Fish Database – bỏ qua."); return false; }
            c = FishData.Make(sp, f.cm, f.place, f.big);
            c.Kg = f.kg;
            return true;
        }

        static void SetAlbum(FishSpecies sp, int best, int count)
        {
            if (sp == null) return;
            while (albumBest.Count <= sp.Id) { albumBest.Add(0); albumCount.Add(0); }
            albumBest[sp.Id] = Mathf.Max(albumBest[sp.Id], best);
            albumCount[sp.Id] += count;
        }

        static bool loading;

        public static void Save()
        {
            if (loading) return;
            // Fish Database trống / chưa nối → KHÔNG ghi (ghi lúc này sẽ xoá sạch cá, album của người chơi)
            if (FishData.All.Length == 0) { AssetLink.Missing("Systems/Fishing → Fish Database (danh sách loài trống – tạm không lưu game)"); return; }
            var d = new SaveData { money = Money, bag = BagTier, rodsOwned = RodsOwned, rodEquipped = EquippedRod, rods = true,
                                   boatsOwned = BoatsOwned, boatsBroken = BoatsBroken, boatEquipped = EquippedBoat,
                                   harpoon = HasHarpoon, hdmg = hstats[0], hrange = hstats[1], hspeed = hstats[2] };
            foreach (var f in Backpack.Fish) d.fish.Add(ToSave(f));
            foreach (var f in pendingHunt) d.pendingHunt.Add(ToSave(f));
            d.album = true;
            d.island = (int)CurrentIsland;
            d.iceUnlocked = IceUnlocked;
            foreach (var s in FishData.All)
                if (AlbumCount(s.Id) > 0 || AlbumBest(s.Id) > 0) { d.albumK.Add(s.Key); d.albumB.Add(AlbumBest(s.Id)); d.albumC.Add(AlbumCount(s.Id)); }
            d.diamonds = Diamonds;
            d.pity = PityCount;
            d.starterEp = StarterEpicUsed; d.starterLg = StarterLegendUsed;
            d.ach = (int[])achClaimed.Clone();
            d.huntKills = HuntKills;
            d.huntKillsSet = true;
            d.aqBeach = aquariumBuilt[0];
            d.aqIce = aquariumBuilt[1];
            foreach (var f in tanks[0]) d.tankBeach.Add(ToSave(f));
            foreach (var f in tanks[1]) d.tankIce.Add(ToSave(f));
            SaveStore.SetString(Key, JsonUtility.ToJson(d));
            SaveStore.Flush();
        }

        public static void Load()
        {
            loading = true;
            Money = StartMoney; BagTier = 0;
            BoatsOwned = 1; BoatsBroken = 0; EquippedBoat = 0;
            RodsOwned = 1; EquippedRod = 0;
            HasHarpoon = false;
            hstats[0] = hstats[1] = hstats[2] = 0;
            pendingHunt.Clear();
            albumBest.Clear(); albumCount.Clear();
            CurrentIsland = IslandId.Beach; IceUnlocked = false;
            Diamonds = 0; HuntKills = 0; PityCount = 0;
            StarterEpicUsed = StarterLegendUsed = false;
            System.Array.Clear(achClaimed, 0, achClaimed.Length);
            aquariumBuilt[0] = aquariumBuilt[1] = false;
            tanks[0].Clear(); tanks[1].Clear();
            bool huntSeeded = false;
            Backpack.Clear();
            try
            {
                string json = SaveStore.GetString(Key, "");
                if (!string.IsNullOrEmpty(json))
                {
                    var d = JsonUtility.FromJson<SaveData>(json);
                    Money = Mathf.Max(0, d.money);
                    BagTier = Mathf.Clamp(d.bag, 0, Bags.Length - 1);
                    BoatsOwned = d.boatsOwned | 1;
                    BoatsBroken = d.boatsBroken;
                    EquippedBoat = Mathf.Clamp(d.boatEquipped, 0, BoatTypes.All.Length - 1);
                    if (!OwnsBoat(EquippedBoat)) EquippedBoat = 0;
                    if (d.rods)
                    {
                        RodsOwned = (d.rodsOwned | 1) & ((1 << Rods.Length) - 1);
                        EquippedRod = Mathf.Clamp(d.rodEquipped, 0, Rods.Length - 1);
                        if (!OwnsRod(EquippedRod)) EquippedRod = 0;
                    }
                    else
                    {
                        // bản lưu cũ: đổi cấp Sức khỏe (0–2 / 3–5 / 6–8 / 9–10) – hoặc cần kiểu cũ 0..3 – sang cần tương ứng
                        int str = d.stats ? Mathf.Clamp(d.str, 0, MaxStat) : Mathf.Clamp(d.rod, 0, 3) * 3;
                        int tier = Mathf.Min(RodsPerIsland - 1, str / 3);
                        RodsOwned = (1 << (tier + 1)) - 1;      // có luôn các cần thấp hơn
                        EquippedRod = tier;
                    }
                    foreach (var f in d.fish)
                    {
                        bool ok = FromSave(f, out var c);
                        if (ok) Backpack.Add(c);
                    }
                    HasHarpoon = d.harpoon;
                    hstats[0] = Mathf.Clamp(d.hdmg, 0, MaxStat);
                    hstats[1] = Mathf.Clamp(d.hrange, 0, MaxStat);
                    hstats[2] = Mathf.Clamp(d.hspeed, 0, MaxStat);
                    if (d.pendingHunt != null)
                        foreach (var f in d.pendingHunt)
                        {
                            bool ok = FromSave(f, out var c);
                            if (ok) pendingHunt.Add(c);
                        }
                    IceUnlocked = d.iceUnlocked;
                    CurrentIsland = IceUnlocked && d.island == (int)IslandId.Ice ? IslandId.Ice : IslandId.Beach;
                    if (d.album && d.albumK != null && d.albumK.Count > 0)
                    {
                        for (int i = 0; i < d.albumK.Count; i++)
                            SetAlbum(FishData.ByKey(d.albumK[i]), i < d.albumB.Count ? d.albumB[i] : 0, i < d.albumC.Count ? d.albumC[i] : 0);
                    }
                    else if (d.album && d.albumCount != null)
                    {
                        // bản lưu cũ: album theo số thứ tự loài → đổi qua FishDatabase.legacyOrder
                        for (int i = 0; i < d.albumCount.Count; i++)
                            SetAlbum(SavedSpecies(null, i), d.albumBest != null && i < d.albumBest.Count ? d.albumBest[i] : 0, d.albumCount[i]);
                    }
                    else
                    {
                        // bản lưu cũ: cá đang có trong balo coi như đã bắt được
                        foreach (var f in Backpack.Fish) RecordCatch(f, false);
                    }
                    Diamonds = Mathf.Max(0, d.diamonds);
                    PityCount = Mathf.Max(0, d.pity);
                    StarterEpicUsed = d.starterEp; StarterLegendUsed = d.starterLg;
                    if (d.ach != null)
                        for (int i = 0; i < achClaimed.Length && i < d.ach.Length; i++) achClaimed[i] = Mathf.Max(0, d.ach[i]);
                    HuntKills = Mathf.Max(0, d.huntKills);
                    huntSeeded = d.huntKillsSet;
                    aquariumBuilt[0] = d.aqBeach;
                    aquariumBuilt[1] = d.aqIce;
                    if (d.tankBeach != null) foreach (var f in d.tankBeach) if (FromSave(f, out var c)) tanks[0].Add(c);
                    if (d.tankIce != null) foreach (var f in d.tankIce) if (FromSave(f, out var c)) tanks[1].Add(c);
                }
                // bản lưu cũ (chưa có bộ đếm thủy quái): lấy số thú săn đã mang về trong album làm số khởi đầu
                if (!huntSeeded)
                {
                    int n = 0;
                    foreach (var s in FishData.All) if (s.Hunted) n += AlbumCount(s.Id);
                    HuntKills = n;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Beach] Không đọc được file lưu, chơi lại từ đầu: " + e.Message);
            }
#if UNITY_EDITOR
            if (DevIceOpen) IceUnlocked = true;
#elif BIENDAO_TEST
            // bản build THỬ NGHIỆM (ItchBuild "bản test"): mở sẵn Đảo Băng + luôn có ít nhất TestMoney xu mỗi lần mở game
            IceUnlocked = true;
            if (Money < TestMoney) Money = TestMoney;
#endif
            loading = false;
            Version++;
        }

        public static void ResetAll()
        {
            SaveStore.DeleteKey(Key);
            Load();
            Quests.ResetAll();
        }

        /// Xoá sạch tiến trình + nhiệm vụ rồi NẠP LẠI CẢNH để mọi thứ (người, thuyền, đảo, bảng, nhiệm vụ) dựng lại từ đầu.
        /// Giữ cài đặt (điều khiển, hướng dẫn, âm lượng). Dùng cho F9 trong Editor và menu BienDao → Xoá dữ liệu chơi.
        public static void WipeAndRestart()
        {
            ResetAll();
            SaveStore.Flush();
            Islands.Current = IslandId.Beach;
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }
    }
}
