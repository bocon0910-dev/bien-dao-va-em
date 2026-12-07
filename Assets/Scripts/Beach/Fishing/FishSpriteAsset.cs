using System;
using UnityEngine;

namespace Beach.Fishing
{
    /// BỘ HÌNH CÁ KIỂU CŨ (Assets/Resources/Fishing/FishSprites.asset: mỗi loài một tấm PNG 3 cỡ, ghép theo số thứ tự).
    /// Game KHÔNG còn đọc file này – hình cá nằm trong từng file loài (FishSpeciesAsset → Hình).
    /// Chỉ giữ để menu BienDao/Dữ liệu/Tách bảng cá thành mỗi loài một file đọc lại hình cũ. Chạy menu đó xong thì xoá cả file này lẫn FishSprites.asset.
    public class FishSpriteAsset : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public string name;
            public int[] lengths = new int[3];
            public Sprite[] body = new Sprite[3];
            public Sprite[] glow = new Sprite[3];
        }

        public Entry[] species = new Entry[0];
    }
}
