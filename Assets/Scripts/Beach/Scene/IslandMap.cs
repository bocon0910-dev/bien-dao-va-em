using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Beach
{
    /// Gốc bản đồ một đảo dựng sẵn trong scene ("World"). BeachGame gọi Init() lúc vào game:
    /// đăng ký vùng chặn, bỏ các hình xem trước chỉ dùng trong Editor, khởi động mặt biển + lửa trại.
    public class IslandMap : MonoBehaviour
    {
        [Tooltip("Bản đồ này là của đảo nào. Mở game ở đảo khác → BeachGame chuyển sang scene của đảo đó.")]
        public IslandId island = IslandId.Beach;

        [Header("Vật liệu dùng chung (bóng đêm / phát sáng)")]
        public Material lit;
        public Material unlit;

        [Header("Hiệu ứng mô phỏng lúc chạy")]
        public WaterSurface water;
        public CampfireFx campfire;
        public Light2D fireLight;
        [Tooltip("Đảo Băng: các tảng băng nổi đặt sẵn (World/Sea/IceBergs). Đảo Dừa để trống.")]
        public IceBergs bergs;

        [Header("Chỉ để xem trong Editor (tự xoá khi Play)")]
        public GameObject[] editorPreviews;

        /// Scene đã có đá ngầm (SeaRock) chưa – chưa thì BeachGame tạm dựng bằng code.
        public bool HasSeaRocks => GetComponentsInChildren<SeaRock>().Length > 0;

        public void Init()
        {
            if (editorPreviews != null) foreach (var p in editorPreviews) if (p != null) Destroy(p);
            // mọi vùng chặn trong scene (bản đồ + NPC đặt ngoài World)
            foreach (var o in FindObjectsByType<MapObstacle>(FindObjectsInactive.Exclude)) o.Register();
            // đá ngầm đặt trong scene → thay bộ mặc định (trước khi mặt biển dựng danh sách đá)
            var rocks = GetComponentsInChildren<SeaRock>();
            if (rocks.Length > 0)
            {
                var list = new Vector3[rocks.Length];
                for (int i = 0; i < rocks.Length; i++)
                {
                    var m = BeachLayout.ToMap(rocks[i].transform.position);
                    list[i] = new Vector3(Mathf.Round(m.x), Mathf.Round(m.y), rocks[i].radius);
                }
                BeachLayout.SetSeaRocks(list);
            }
            else BeachLayout.ResetSeaRocks();
            if (water != null) water.Build(lit, unlit);
            if (campfire != null) campfire.Build(lit, unlit, fireLight);
        }
    }
}
