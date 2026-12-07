using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Beach.Data
{
    /// <summary>
    /// Danh sách các loài cá trong game = danh sách FILE loài cá (Assets/Data/Fish/*.asset), kéo-thả trong Inspector.
    /// Thứ tự trong danh sách = thứ tự trong album. Thêm / bỏ / đổi chỗ thoải mái: file lưu ghi theo Mã loài.
    /// Game đọc file này qua ô Systems/Fishing → Fish Database.
    /// </summary>
    [CreateAssetMenu(fileName = "FishDatabase", menuName = "BienDao/Dữ liệu cá")]
    public class FishDatabase : ScriptableObject
    {
        [Tooltip("Các loài cá (mỗi loài một file). Kéo file loài cá vào đây để đưa vào game; xoá khỏi đây để bỏ khỏi game.")]
        public List<FishSpeciesAsset> species = new List<FishSpeciesAsset>();

        [Header("Chỉ để đọc file lưu bản cũ (đừng sửa)")]
        [Tooltip("File lưu bản cũ ghi cá theo SỐ THỨ TỰ. Danh sách này giữ đúng thứ tự cũ để đổi số → loài khi người chơi mở game lần đầu sau cập nhật. Loài mới KHÔNG thêm vào đây.")]
        public List<FishSpeciesAsset> legacyOrder = new List<FishSpeciesAsset>();

        [Header("Bảng cũ (trước khi tách mỗi loài một file)")]
        [Tooltip("Dữ liệu cá kiểu cũ. Menu BienDao/Dữ liệu/Tách bảng cá thành mỗi loài một file dùng bảng này rồi xoá trống. Trống = đã chuyển xong.")]
        [FormerlySerializedAs("fish")] public List<FishEntry> oldTable = new List<FishEntry>();

        // đọc qua ô Systems/Fishing → Fish Database (không tải ngầm theo đường dẫn)
        static readonly AssetLink.Slot<Beach.Fishing.FishingController, FishDatabase> slot = new AssetLink.Slot<Beach.Fishing.FishingController, FishDatabase>(
            o => o.FishDb, "Systems/Fishing → Fish Database", AssetLink.EditorFile<FishDatabase>("Assets/Resources/Data/FishDatabase.asset"));
        static FishDatabase empty;

        /// File đang gán ở Systems/Fishing → Fish Database. Ô trống → lỗi đỏ + danh sách rỗng để game không vỡ.
        public static FishDatabase Load()
        {
            var d = slot.Value;
            if (d != null) return d;
            return empty != null ? empty : empty = CreateInstance<FishDatabase>();
        }
    }
}
