using System;
using System.Collections.Generic;
using UnityEngine;
using Beach.Fishing;

// Dữ liệu game: FishDatabase (danh sách file loài cá – Assets/Data/Fish) · RodDatabase · BoatDatabase (Assets/Data).
// Cá: file lưu ghi theo Mã loài → thêm/bỏ/đổi chỗ tự do. Cần, thuyền, balo: file lưu dùng chỉ số → chỉ thêm vào CUỐI.
namespace Beach.Data
{
    // ---------------------------------------------------------------- CÁ
    /// Một dòng của BẢNG CÁ KIỂU CŨ (FishDatabase.oldTable) – chỉ để menu tách thành mỗi loài một file đọc. Loài cá mới: FishSpeciesAsset.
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
        [Header("Cần mở bằng quảng cáo")]
        [Tooltip("Bật = cần này KHÔNG bán bằng xu: xem 1 quảng cáo là nhận (hàng thứ 5 trong tiệm). Cần loại này phải nằm CUỐI danh sách (chỉ số ≥ 8), không tính vào 4 cần/đảo.")] public bool adUnlock;
        [Tooltip("Tiệm của đảo nào bán cần quảng cáo này (chỉ dùng khi Ad Unlock bật).")] public IslandId adIsland;
        [Header("Màu cần (vẽ cần lúc câu + icon)")]
        [Tooltip("Cán cầm.")] public Color32 grip = new Color32(70, 48, 32, 255);
        [Tooltip("Thân cần.")] public Color32 rod = new Color32(132, 92, 58, 255);
        [Tooltip("Ngọn cần.")] public Color32 tip = new Color32(150, 170, 90, 255);
        [Tooltip("Máy câu (cành cây: dây buộc ở gốc).")] public Color32 reel = new Color32(214, 196, 150, 255);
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
        [Tooltip("Thuyền buồm: vẽ như tàu (người đứng boong) nhưng chạy bằng buồm – không tiếng máy, không khói, không tiếng chèo.")] public bool sail;
        [Tooltip("Mở khoá bằng xem 1 quảng cáo có thưởng (giá 0): hàng thuyền hiện nút 'Xem QC' thay cho giá.")] public bool adUnlock;
    }

}
