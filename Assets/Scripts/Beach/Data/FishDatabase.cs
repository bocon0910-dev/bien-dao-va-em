using System;
using System.Collections.Generic;
using UnityEngine;
using Beach.Fishing;

namespace Beach.Data
{
    [CreateAssetMenu(fileName = "FishDatabase", menuName = "BienDao/Dữ liệu cá")]
    public class FishDatabase : ScriptableObject
    {
        [Tooltip("Danh sách loài. Id = vị trí trong danh sách (file lưu dùng Id) → chỉ thêm loài mới vào CUỐI.")]
        public List<FishEntry> fish = Defaults();

        static FishDatabase cached;

        /// File đang dùng: tải từ Resources/Data/FishDatabase, chưa có thì tạo bản mặc định trong bộ nhớ.
        public static FishDatabase Load()
        {
            if (cached == null) cached = Resources.Load<FishDatabase>("Data/FishDatabase");
            if (cached == null) cached = CreateInstance<FishDatabase>();
            if (cached.fish == null || cached.fish.Count == 0) cached.fish = Defaults();
            return cached;
        }

        void OnValidate()
        {
            if (fish == null) return;
            foreach (var e in fish)
            {
                if (e == null) continue;
                if (e.zone < 0) e.zone = 0;
                if (e.weight < 0f) e.weight = 0f;
                if (e.maxCm < e.minCm) e.maxCm = e.minCm;
            }
        }

        static FishEntry E(string name, Rarity rarity, int zone, float weight, float minCm, float maxCm, float kgAtMax, float biteWindow,
                           int minPrice, float pricePerKg, float strength, bool giant, int huntPrice, FishShapeId shape, string info)
        {
            return new FishEntry
            {
                name = name, rarity = rarity, zone = zone, weight = weight, minCm = minCm, maxCm = maxCm, kgAtMax = kgAtMax,
                biteWindow = biteWindow, minPrice = minPrice, pricePerKg = pricePerKg, strength = strength, giant = giant,
                huntPrice = huntPrice, shape = shape, info = info
            };
        }

        /// Sức kéo (cột strength): Đảo 1: Huyền thoại mạnh nhất mỗi vùng = 100 / 200 / 400 / 800 (= 1/2,8 sức cần vùng đó).
        /// Đảo Băng ×2 mỗi vùng: 1.600 / 3.200 / 6.400 / 12.800. Cá săn bằng lao để 0 = mặc định theo độ hiếm.
        public static List<FishEntry> Defaults()
        {
            return new List<FishEntry>
            {
            E("Cá Nục", Rarity.Common, 0, 40f, 14f, 24f, 0.25f, 1.3f, 8, 40f, 20f, false, 0, FishShapeId.Scad,
              "Đàn cá nhỏ ánh bạc, quanh bến lúc nào cũng có."),
            E("Cá Hồng", Rarity.Uncommon, 0, 22f, 25f, 55f, 3.0f, 1.2f, 20, 25f, 32f, false, 0, FishShapeId.Snapper,
              "Màu đỏ hồng rực, thịt ngọt – món khoái khẩu của ông Tư."),
            E("Mực Ống", Rarity.Uncommon, 0, 18f, 15f, 35f, 0.6f, 1.2f, 25, 60f, 28f, false, 0, FishShapeId.Squid,
              "Bơi giật lùi rất nhanh, phun mực khi hoảng."),
            E("Cá Mú Chấm", Rarity.Rare, 0, 11f, 30f, 75f, 7.5f, 1.1f, 60, 30f, 45f, false, 0, FishShapeId.Grouper,
              "Nằm rình dưới đá ngầm, đốm nâu như da báo."),
            E("Cá Ngừ Vây Vàng", Rarity.Epic, 0, 7f, 60f, 140f, 45f, 1.0f, 150, 12f, 65f, false, 0, FishShapeId.Tuna,
              "Vây vàng óng, bơi nhanh như tên bắn."),
            E("Cá Đèn Lồng", Rarity.Legendary, 0, 2f, 20f, 45f, 2.2f, 0.9f, 500, 200f, 85f, false, 0, FishShapeId.Angler,
              "Ngọn đèn trên đầu dụ mồi trong đêm tối."),
            E("Cá Kiếm", Rarity.Rare, 0, 6f, 150f, 300f, 140f, 1.0f, 300, 6f, 55f, true, 0, FishShapeId.Swordfish,
              "Mỏ dài như thanh kiếm, quẫy một cái là đứt dây."),
            E("Cá Đuối Manta", Rarity.Epic, 0, 4f, 300f, 600f, 500f, 0.95f, 400, 4f, 75f, true, 0, FishShapeId.Manta,
              "Sải cánh rộng như chiếc thuyền, lượn chậm rãi dưới trăng."),
            E("Cá Mập Hổ", Rarity.Legendary, 0, 2.5f, 250f, 450f, 650f, 0.9f, 700, 5f, 100f, true, 0, FishShapeId.Shark,
              "Sọc vằn như hổ, thứ gì cũng đớp."),
            E("Cá Mập Thường", Rarity.Rare, 1, 0f, 150f, 250f, 120f, 1f, 0, 0f, 0f, true, 600, FishShapeId.ReefShark,
              "Kẻ tuần tra biển khơi, chóp vây đen. Chỉ săn được bằng lao."),
            E("Cá Mập Đầu Búa", Rarity.Epic, 2, 0f, 250f, 420f, 380f, 1f, 0, 0f, 0f, true, 1500, FishShapeId.Hammerhead,
              "Đôi mắt ở hai đầu cái búa nhìn thấy mọi phía. Chỉ săn được bằng lao."),
            E("Cá Mập Trắng Lớn", Rarity.Legendary, 3, 0f, 400f, 600f, 1500f, 1f, 0, 0f, 0f, true, 4000, FishShapeId.GreatWhite,
              "Chúa tể đại dương, hàm răng cưa đáng sợ. Chỉ săn được bằng lao."),
            E("Cá Thu", Rarity.Common, 1, 40f, 40f, 90f, 6f, 1.15f, 30, 18f, 40f, false, 0, FishShapeId.Mackerel,
              "Thân sọc rằn ri, bơi thành đàn lớn ngoài khơi."),
            E("Cá Chuồn", Rarity.Common, 1, 30f, 20f, 40f, 0.6f, 1.1f, 35, 70f, 36f, false, 0, FishShapeId.FlyingFish,
              "Xòe vây như cánh, lướt bay trên mặt sóng cả chục mét."),
            E("Cá Nục Heo", Rarity.Uncommon, 1, 20f, 60f, 150f, 25f, 1.05f, 70, 10f, 64f, false, 0, FishShapeId.Mahi,
              "Trán gồ, xanh vàng rực rỡ, đổi màu khi được kéo lên."),
            E("Mực Nang", Rarity.Uncommon, 1, 18f, 15f, 40f, 3f, 1.1f, 60, 45f, 56f, false, 0, FishShapeId.Cuttlefish,
              "Đổi màu da trong chớp mắt, mai bên trong cứng như xương."),
            E("Cá Hố", Rarity.Rare, 1, 10f, 80f, 200f, 5f, 1.0f, 140, 35f, 90f, false, 0, FishShapeId.Cutlass,
              "Dài như dải lụa bạc, răng nhọn hoắt."),
            E("Cá Cờ", Rarity.Rare, 1, 7f, 180f, 320f, 90f, 0.95f, 550, 9f, 110f, true, 0, FishShapeId.Sailfish,
              "Vây lưng như cánh buồm, nhanh nhất đại dương."),
            E("Cá Mặt Trăng", Rarity.Epic, 1, 4f, 150f, 300f, 1000f, 0.95f, 900, 2f, 140f, true, 0, FishShapeId.Sunfish,
              "Tròn như cái mâm, nặng cả tấn mà hiền khô."),
            E("Cá Ngừ Đại Dương", Rarity.Legendary, 1, 2.5f, 200f, 330f, 680f, 0.9f, 1600, 5f, 200f, true, 0, FishShapeId.BluefinTuna,
              "Vua của các loài cá ngừ – một con đổi được cả chiếc thuyền."),
            E("Cá Rìu Bạc", Rarity.Common, 2, 38f, 5f, 12f, 0.05f, 1.05f, 70, 300f, 72f, false, 0, FishShapeId.Hatchetfish,
              "Nhỏ xíu, mỏng như lưỡi rìu, bụng phát sáng xanh."),
            E("Cá Răng Nanh", Rarity.Common, 2, 32f, 12f, 18f, 0.12f, 1.0f, 80, 250f, 80f, false, 0, FishShapeId.Fangtooth,
              "Răng to nhất so với thân trong mọi loài cá."),
            E("Cá Rắn Vực", Rarity.Uncommon, 2, 22f, 20f, 35f, 0.3f, 0.95f, 140, 300f, 115f, false, 0, FishShapeId.Viperfish,
              "Nanh dài thò ra ngoài miệng, đèn nhỏ dụ mồi trên lưng."),
            E("Cá Chình Miệng Túi", Rarity.Uncommon, 2, 18f, 60f, 100f, 1.5f, 0.95f, 180, 100f, 128f, false, 0, FishShapeId.GulperEel,
              "Cái miệng như cái túi nuốt được con mồi to hơn mình."),
            E("Cá Mắt Thùng", Rarity.Rare, 2, 10f, 10f, 15f, 0.1f, 0.9f, 450, 1000f, 170f, false, 0, FishShapeId.Barreleye,
              "Đầu trong suốt như vòm kính, mắt xanh nhìn ngược lên trên."),
            E("Bạch Tuộc Tai Voi", Rarity.Rare, 2, 9f, 20f, 30f, 0.8f, 0.95f, 380, 200f, 185f, false, 0, FishShapeId.DumboOctopus,
              "Hai cái 'tai' phe phẩy như chú voi con biết bơi."),
            E("Cá Mái Chèo", Rarity.Epic, 2, 4.5f, 300f, 800f, 270f, 0.9f, 1300, 4f, 260f, true, 0, FishShapeId.Oarfish,
              "Dài cả chục mét, mào đỏ – người xưa tưởng là rồng biển."),
            E("Cá Mập Yêu Tinh", Rarity.Epic, 2, 3.5f, 250f, 380f, 210f, 0.9f, 1600, 6f, 280f, true, 0, FishShapeId.GoblinShark,
              "Mõm dẹt như lưỡi dao, hàm phóng ra đớp mồi."),
            E("Mực Khổng Lồ", Rarity.Legendary, 2, 2f, 600f, 1300f, 275f, 0.85f, 2800, 8f, 400f, true, 0, FishShapeId.GiantSquid,
              "Mắt to bằng cái đĩa – quái vật trong truyện thủy thủ."),
            E("Sứa Lửa", Rarity.Common, 3, 36f, 10f, 40f, 0.5f, 1.0f, 130, 200f, 145f, false, 0, FishShapeId.Jellyfish,
              "Chuông lửa trôi dạt, xúc tu lấp lánh như than hồng."),
            E("Cá Ốc Vực Thẳm", Rarity.Common, 3, 30f, 15f, 30f, 0.2f, 1.0f, 150, 400f, 160f, false, 0, FishShapeId.Snailfish,
              "Sống ở nơi sâu nhất đại dương, mềm như thạch."),
            E("Cá Ba Chân", Rarity.Uncommon, 3, 20f, 25f, 40f, 0.6f, 0.95f, 240, 300f, 230f, false, 0, FishShapeId.TripodFish,
              "Đứng chờ mồi trên ba chiếc vây dài như chân kiềng."),
            E("Mực Ma Cà Rồng", Rarity.Rare, 3, 11f, 15f, 30f, 0.45f, 0.9f, 550, 600f, 340f, false, 0, FishShapeId.VampireSquid,
              "Áo choàng đỏ thẫm, lộn ngược người khi gặp nguy."),
            E("Cá Rồng Đen", Rarity.Rare, 3, 9f, 30f, 45f, 0.3f, 0.9f, 650, 900f, 370f, false, 0, FishShapeId.Dragonfish,
              "Đen tuyền, râu cằm treo bóng đèn hồng."),
            E("Cá Vây Tay", Rarity.Epic, 3, 5f, 120f, 200f, 90f, 0.85f, 1900, 15f, 520f, false, 0, FishShapeId.Coelacanth,
              "Hóa thạch sống 400 triệu năm, vây như những bàn tay."),
            E("Cá Câu Khổng Lồ", Rarity.Epic, 3, 4f, 60f, 120f, 50f, 0.85f, 2100, 30f, 560f, false, 0, FishShapeId.GiantAngler,
              "Ngọn đèn cam lớn dẫn lối con mồi vào hàm răng."),
            E("Cá Mập Ngủ", Rarity.Legendary, 3, 1.3f, 400f, 640f, 1000f, 0.85f, 3200, 4f, 720f, true, 0, FishShapeId.SleeperShark,
              "Cá mập ngủ Thái Bình Dương, họ hàng cá mập Greenland. Lơ lửng ngủ ở vực sâu."),
            E("Thủy Quái Vực Thẳm", Rarity.Legendary, 3, 0.6f, 800f, 1500f, 1500f, 0.8f, 8000, 6f, 800f, true, 0, FishShapeId.AbyssSerpent,
              "Chưa ai kéo được nó lên… cho tới bây giờ?"),
            E("Cá Hồi Bắc Cực", Rarity.Common, 4, 40f, 20f, 70f, 4.5f, 1.15f, 40, 22f, 320f, false, 0, FishShapeId.ArcticChar,
              "Cá hồi Bắc Cực, sống ở hồ lạnh nhất Trái Đất. Bụng đỏ rực như than hồng."),
            E("Cá Trắng Hồ", Rarity.Common, 4, 34f, 15f, 45f, 1.2f, 1.15f, 35, 40f, 280f, false, 0, FishShapeId.Whitefish,
              "Bạc trong như thủy tinh, cả đàn lấp lánh dưới lớp băng."),
            E("Cá Rô Phương Bắc", Rarity.Uncommon, 4, 22f, 15f, 45f, 1.5f, 1.1f, 60, 45f, 450f, false, 0, FishShapeId.Perch,
              "Sọc đen như rằn ri, vây lưng đầy gai nhọn – cầm cẩn thận!"),
            E("Cá Chó Phương Bắc", Rarity.Rare, 4, 10f, 50f, 130f, 18f, 1.0f, 180, 18f, 690f, false, 0, FishShapeId.Pike,
              "Kẻ phục kích của hồ phương Bắc, miệng như mỏ vịt đầy răng."),
            E("Cá Hồi Taimen", Rarity.Epic, 4, 4.5f, 100f, 200f, 60f, 0.92f, 900, 10f, 1070f, true, 0, FishShapeId.Taimen,
              "Cá hồi lớn nhất thế giới, có trong Sách Đỏ. Nặng ngang một người lớn."),
            E("Thủy Linh Nøkken", Rarity.Legendary, 4, 1.5f, 120f, 260f, 80f, 0.85f, 3000, 12f, 1600f, true, 0, FishShapeId.Nokken,
              "Thủy linh Nøkken trong truyền thuyết Na Uy, cất tiếng đàn dụ người xuống hồ."),
            E("Cá Tuyết Bắc Cực", Rarity.Common, 5, 40f, 15f, 40f, 0.4f, 1.1f, 60, 80f, 570f, false, 0, FishShapeId.ArcticCod,
              "Cá tuyết Bắc Cực, sống sát mép băng. Máu có chất chống đông."),
            E("Cá Trứng", Rarity.Common, 5, 34f, 10f, 22f, 0.06f, 1.1f, 55, 300f, 490f, false, 0, FishShapeId.Capelin,
              "Nhỏ mà quan trọng: cả vùng Bắc Cực sống nhờ đàn cá trứng."),
            E("Cá Rô Đỏ Na Uy", Rarity.Uncommon, 5, 20f, 25f, 60f, 3f, 1.0f, 140, 40f, 860f, false, 0, FishShapeId.Redfish,
              "Đỏ như san hô, sống hơn 70 năm. Có tên trong Sách Đỏ."),
            E("Cá Sói Biển", Rarity.Rare, 5, 10f, 60f, 150f, 18f, 0.95f, 400, 22f, 1380f, false, 0, FishShapeId.Wolffish,
              "Hàm răng nghiền nát cả vỏ cua. Dân chài gọi là cá sói."),
            E("Cá Bơn Lưỡi Ngựa", Rarity.Epic, 5, 4f, 100f, 260f, 300f, 0.9f, 1500, 5f, 2070f, true, 0, FishShapeId.Halibut,
              "Cá dẹt khổng lồ, hai mắt nằm cùng một bên. Có tên trong Sách Đỏ."),
            E("Thủy Quái Hafgufa", Rarity.Legendary, 5, 1f, 600f, 1400f, 2000f, 0.82f, 8000, 2f, 3200f, true, 0, FishShapeId.Hafgufa,
              "Hafgufa – thủy quái to như hòn đảo. Thủy thủ Viking từng neo nhầm thuyền lên lưng nó."),
            E("Cá Băng Máu Trắng", Rarity.Common, 6, 38f, 25f, 60f, 1.5f, 1.0f, 110, 60f, 1160f, false, 0, FishShapeId.Icefish,
              "Cá băng máu trắng: không có hồng cầu, thân trong như thạch."),
            E("Cá Bạc Nam Cực", Rarity.Common, 6, 32f, 10f, 25f, 0.08f, 1.05f, 90, 400f, 1020f, false, 0, FishShapeId.Silverfish,
              "Cá bạc Nam Cực, bơi thành đàn khổng lồ dưới thềm băng."),
            E("Cá Chình Băng", Rarity.Uncommon, 6, 20f, 20f, 55f, 1f, 1.0f, 200, 120f, 1730f, false, 0, FishShapeId.Eelpout,
              "Thân như lươn, nằm im dưới bùn đáy biển lạnh."),
            E("Cá Chuột Bắc Cực", Rarity.Rare, 6, 10f, 50f, 110f, 2.5f, 0.9f, 600, 150f, 2670f, false, 0, FishShapeId.Chimaera,
              "Họ hàng cá mập cổ đại, mắt xanh óng ánh, đuôi như roi."),
            E("Cá Răng Nam Cực", Rarity.Epic, 6, 4f, 100f, 200f, 130f, 0.88f, 2000, 12f, 4090f, true, 0, FishShapeId.Toothfish,
              "Cá răng Nam Cực sống hơn 40 năm, máu có chất chống đông."),
            E("Kraken", Rarity.Legendary, 6, 1f, 500f, 1200f, 900f, 0.82f, 9000, 6f, 6400f, true, 0, FishShapeId.Kraken,
              "Kraken – quái vật Na Uy kéo chìm cả chiến thuyền chỉ bằng một xúc tu."),
            E("Sứa Bờm Sư Tử", Rarity.Common, 7, 36f, 30f, 120f, 3f, 1.0f, 200, 120f, 2400f, false, 0, FishShapeId.LionsMane,
              "Sứa bờm sư tử, loài sứa lớn nhất thế giới. Xúc tu dài hơn cá voi xanh."),
            E("Cá Đèn Nam Cực", Rarity.Common, 7, 30f, 5f, 12f, 0.03f, 1.0f, 220, 1500f, 2160f, false, 0, FishShapeId.IceLanternfish,
              "Cá đèn Nam Cực, hai hàng đèn xanh lơ sáng lấp lánh trong bóng tối."),
            E("Cá Rồng Băng", Rarity.Uncommon, 7, 20f, 20f, 40f, 0.4f, 0.95f, 380, 300f, 3520f, false, 0, FishShapeId.IceDragonfish,
              "Cá rồng băng mõm nhọn hoắt, đôi mắt to nhìn rõ trong bóng tối."),
            E("Bạch Tuộc Băng", Rarity.Rare, 7, 10f, 30f, 60f, 2f, 0.9f, 900, 250f, 5440f, false, 0, FishShapeId.IceOctopus,
              "Bạch tuộc Nam Cực, máu có sắc tố riêng nên không đông cứng."),
            E("Mực Khổng Lồ Nam Cực", Rarity.Epic, 7, 4f, 500f, 1000f, 500f, 0.85f, 3500, 8f, 8640f, true, 0, FishShapeId.ColossalSquid,
              "Mực khổng lồ Nam Cực, mắt to bằng quả bóng – lớn nhất giới động vật."),
            E("Rắn Jörmungandr", Rarity.Legendary, 7, 0.6f, 1000f, 2000f, 2500f, 0.8f, 15000, 5f, 12800f, true, 0, FishShapeId.Jormungandr,
              "Jörmungandr – Rắn Thế Giới quấn quanh Midgard. Khi nó nhả đuôi, tận thế bắt đầu."),
            E("Hải Cẩu Báo", Rarity.Rare, 5, 0f, 250f, 350f, 450f, 1f, 0, 0f, 0f, true, 2000, FishShapeId.LeopardSeal,
              "Hải cẩu báo: nằm phơi trên tảng băng, thấy thuyền là trượt xuống phục kích. Chỉ săn được bằng lao."),
            E("Cá Mập Greenland", Rarity.Epic, 6, 0f, 400f, 640f, 1000f, 1f, 0, 0f, 0f, true, 4500, FishShapeId.SleeperShark,
              "Chậm chạp nhưng bám dai, sống hơn 400 năm dưới biển giá. Chỉ săn được bằng lao."),
            E("Cá Voi Sát Thủ", Rarity.Legendary, 7, 0f, 600f, 900f, 5500f, 1f, 0, 0f, 0f, true, 10000, FishShapeId.Orca,
              "Chúa tể biển cực, nhảy vọt khỏi mặt nước trước khi húc thuyền. Chỉ săn được bằng lao."),
            };
        }
    }
}
