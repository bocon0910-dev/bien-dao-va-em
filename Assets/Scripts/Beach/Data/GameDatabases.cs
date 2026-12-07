using System;
using System.Collections.Generic;
using UnityEngine;
using Beach.Fishing;

// Dữ liệu game nằm trong 3 file ScriptableObject ở Assets/Resources/Data (chỉnh trong Inspector):
//   FishDatabase.asset · RodDatabase.asset · BoatDatabase.asset
// Mặc định = đúng số cũ trong code. Chưa có file (hoặc danh sách rỗng) thì dùng mặc định.
// THỨ TỰ phần tử quan trọng: file lưu dùng chỉ số (cá = Id, cần = bit, thuyền, balo) → chỉ thêm vào CUỐI.
namespace Beach.Data
{
    // ---------------------------------------------------------------- CÁ
    /// Tên hàm vẽ hình cá (FishArt.*) – chọn trong Inspector.
    public enum FishShapeId
    {
        Scad,
        Snapper,
        Squid,
        Grouper,
        Tuna,
        Angler,
        Swordfish,
        Manta,
        Shark,
        ReefShark,
        Hammerhead,
        GreatWhite,
        Mackerel,
        FlyingFish,
        Mahi,
        Cuttlefish,
        Cutlass,
        Sailfish,
        Sunfish,
        BluefinTuna,
        Hatchetfish,
        Fangtooth,
        Viperfish,
        GulperEel,
        Barreleye,
        DumboOctopus,
        Oarfish,
        GoblinShark,
        GiantSquid,
        Jellyfish,
        Snailfish,
        TripodFish,
        VampireSquid,
        Dragonfish,
        Coelacanth,
        GiantAngler,
        SleeperShark,
        AbyssSerpent,
        ArcticChar,
        Whitefish,
        Perch,
        Pike,
        Taimen,
        Nokken,
        ArcticCod,
        Capelin,
        Redfish,
        Wolffish,
        Halibut,
        Hafgufa,
        Icefish,
        Silverfish,
        Eelpout,
        Chimaera,
        Toothfish,
        Kraken,
        LionsMane,
        IceLanternfish,
        IceDragonfish,
        IceOctopus,
        ColossalSquid,
        Jormungandr,
        LeopardSeal,
        Orca
    }

    public static class FishShapeMap
    {
        public static FishArt.Shape Get(FishShapeId id)
        {
            switch (id)
            {
                case FishShapeId.Scad: return FishArt.Scad;
                case FishShapeId.Snapper: return FishArt.Snapper;
                case FishShapeId.Squid: return FishArt.Squid;
                case FishShapeId.Grouper: return FishArt.Grouper;
                case FishShapeId.Tuna: return FishArt.Tuna;
                case FishShapeId.Angler: return FishArt.Angler;
                case FishShapeId.Swordfish: return FishArt.Swordfish;
                case FishShapeId.Manta: return FishArt.Manta;
                case FishShapeId.Shark: return FishArt.Shark;
                case FishShapeId.ReefShark: return FishArt.ReefShark;
                case FishShapeId.Hammerhead: return FishArt.Hammerhead;
                case FishShapeId.GreatWhite: return FishArt.GreatWhite;
                case FishShapeId.Mackerel: return FishArt.Mackerel;
                case FishShapeId.FlyingFish: return FishArt.FlyingFish;
                case FishShapeId.Mahi: return FishArt.Mahi;
                case FishShapeId.Cuttlefish: return FishArt.Cuttlefish;
                case FishShapeId.Cutlass: return FishArt.Cutlass;
                case FishShapeId.Sailfish: return FishArt.Sailfish;
                case FishShapeId.Sunfish: return FishArt.Sunfish;
                case FishShapeId.BluefinTuna: return FishArt.BluefinTuna;
                case FishShapeId.Hatchetfish: return FishArt.Hatchetfish;
                case FishShapeId.Fangtooth: return FishArt.Fangtooth;
                case FishShapeId.Viperfish: return FishArt.Viperfish;
                case FishShapeId.GulperEel: return FishArt.GulperEel;
                case FishShapeId.Barreleye: return FishArt.Barreleye;
                case FishShapeId.DumboOctopus: return FishArt.DumboOctopus;
                case FishShapeId.Oarfish: return FishArt.Oarfish;
                case FishShapeId.GoblinShark: return FishArt.GoblinShark;
                case FishShapeId.GiantSquid: return FishArt.GiantSquid;
                case FishShapeId.Jellyfish: return FishArt.Jellyfish;
                case FishShapeId.Snailfish: return FishArt.Snailfish;
                case FishShapeId.TripodFish: return FishArt.TripodFish;
                case FishShapeId.VampireSquid: return FishArt.VampireSquid;
                case FishShapeId.Dragonfish: return FishArt.Dragonfish;
                case FishShapeId.Coelacanth: return FishArt.Coelacanth;
                case FishShapeId.GiantAngler: return FishArt.GiantAngler;
                case FishShapeId.SleeperShark: return FishArt.SleeperShark;
                case FishShapeId.AbyssSerpent: return FishArt.AbyssSerpent;
                case FishShapeId.ArcticChar: return FishArt.ArcticChar;
                case FishShapeId.Whitefish: return FishArt.Whitefish;
                case FishShapeId.Perch: return FishArt.Perch;
                case FishShapeId.Pike: return FishArt.Pike;
                case FishShapeId.Taimen: return FishArt.Taimen;
                case FishShapeId.Nokken: return FishArt.Nokken;
                case FishShapeId.ArcticCod: return FishArt.ArcticCod;
                case FishShapeId.Capelin: return FishArt.Capelin;
                case FishShapeId.Redfish: return FishArt.Redfish;
                case FishShapeId.Wolffish: return FishArt.Wolffish;
                case FishShapeId.Halibut: return FishArt.Halibut;
                case FishShapeId.Hafgufa: return FishArt.Hafgufa;
                case FishShapeId.Icefish: return FishArt.Icefish;
                case FishShapeId.Silverfish: return FishArt.Silverfish;
                case FishShapeId.Eelpout: return FishArt.Eelpout;
                case FishShapeId.Chimaera: return FishArt.Chimaera;
                case FishShapeId.Toothfish: return FishArt.Toothfish;
                case FishShapeId.Kraken: return FishArt.Kraken;
                case FishShapeId.LionsMane: return FishArt.LionsMane;
                case FishShapeId.IceLanternfish: return FishArt.IceLanternfish;
                case FishShapeId.IceDragonfish: return FishArt.IceDragonfish;
                case FishShapeId.IceOctopus: return FishArt.IceOctopus;
                case FishShapeId.ColossalSquid: return FishArt.ColossalSquid;
                case FishShapeId.Jormungandr: return FishArt.Jormungandr;
                case FishShapeId.LeopardSeal: return FishArt.LeopardSeal;
                case FishShapeId.Orca: return FishArt.Orca;
            }
            return FishArt.Scad;
        }
    }

    /// Một loài cá (thô). Chỉ số trong danh sách = Id loài.
    [Serializable]
    public class FishEntry
    {
        [Tooltip("Tên loài (cũng là nhãn dòng trong danh sách).")]
        public string name;
        [Tooltip("Độ hiếm.")] public Rarity rarity;
        [Tooltip("Vùng sống: 0 bờ/nước nông, 1 biển khơi, 2 biển sâu, 3 vực thẳm, 4 hồ băng, 5 Vịnh Băng, 6 Biển Tuyết, 7 Vực Giá.")]
        public int zone;
        [Tooltip("Trọng số xuất hiện (0 = không câu được, chỉ săn bằng lao).")] public float weight;
        [Tooltip("Chiều dài nhỏ nhất (cm; cá đuối: sải cánh).")] public float minCm;
        [Tooltip("Chiều dài lớn nhất (cm).")] public float maxCm;
        [Tooltip("Cân nặng (kg) khi đạt chiều dài lớn nhất.")] public float kgAtMax;
        [Tooltip("Số giây để bấm KÉO sau khi cá cắn.")] public float biteWindow = 1f;
        [Tooltip("Giá bán = Min Price + Price Per Kg x kg.")] public int minPrice;
        [Tooltip("Giá thêm mỗi kg.")] public float pricePerKg;
        [Tooltip("Sức kéo ở cỡ trung bình. 0 = lấy mặc định theo độ hiếm (40/60/90/140/200).")] public float strength;
        [Tooltip("Cá khổng lồ (cần cần khoẻ, hay gặp ở nước sâu).")] public bool giant;
        [Tooltip("> 0: cá săn bằng lao (không câu được), giá bán gốc theo loài.")] public int huntPrice;
        [Tooltip("Hàm vẽ hình cá.")] public FishShapeId shape;
        [TextArea(1, 3)] [Tooltip("Câu giới thiệu trong album.")] public string info;
    }

    // ---------------------------------------------------------------- CẦN CÂU + BALO
    [Serializable]
    public class RodEntry
    {
        [Tooltip("Tên cần (nhãn dòng).")] public string name;
        [Tooltip("Giá mua.")] public int price;
        [Tooltip("Sức cần – so với sức con cá.")] public float power;
        [Tooltip("May mắn 0..10: tăng tỉ lệ cá hiếm và cá to.")] public int luck;
        [Tooltip("Vùng biển phù hợp (chữ hiển thị).")] public string zone;
    }

    [Serializable]
    public class BagEntry
    {
        [Tooltip("Tên balo (nhãn dòng).")] public string name;
        [Tooltip("Giá nâng cấp.")] public int price;
        [Tooltip("Số cá chứa được.")] public int capacity;
    }

    // ---------------------------------------------------------------- THUYỀN
    [Serializable]
    public class BoatEntry
    {
        [Tooltip("Tên thuyền (nhãn dòng).")] public string name;
        [Tooltip("Giá mua.")] public int price;
        [Tooltip("Tốc độ thường (px/giây, 1 px = 1 m).")] public float speed;
        [Tooltip("Tốc độ tăng tốc.")] public float fastSpeed;
        [Tooltip("Gia tốc.")] public float accel;
        [Tooltip("Máu tối đa.")] public float maxHP;
        [Tooltip("Cộng thêm cho sức khoẻ / tốc độ kéo / may mắn khi câu trên thuyền (0.05 = 5%).")] public float bonus;
        [Tooltip("Vùng biển xa nhất đi được ở Đảo Dừa (0..3).")] public int maxZone;
        [Tooltip("Vùng xa nhất ở biển băng (0 Vịnh Băng, 1 Biển Tuyết, 2 Vực Giá).")] public int iceZone;
        [Tooltip("Nửa chiều dài thân (va chạm).")] public float halfLength;
        [Tooltip("Nửa chiều rộng thân (va chạm).")] public float halfWidth;
        [Tooltip("Thuyền máy: không có mái chèo, người lái đứng trong ca-bin.")] public bool motor;
    }

}
