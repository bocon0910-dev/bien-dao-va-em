using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Beach
{
    /// Gốc bản đồ một đảo dựng sẵn trong scene ("World"). BeachGame gọi Init() lúc vào game:
    /// đăng ký vùng chặn, bỏ các hình xem trước chỉ dùng trong Editor, khởi động mặt biển.
    public class IslandMap : MonoBehaviour
    {
        [Tooltip("Bản đồ này là của đảo nào. Mở game ở đảo khác → BeachGame chuyển sang scene của đảo đó.")]
        public IslandId island = IslandId.Beach;

        [Header("Vật liệu dùng chung (bóng đêm / phát sáng)")]
        public Material lit;
        public Material unlit;

        [Header("Hiệu ứng")]
        public WaterSurface water;
        [Tooltip("Ánh lửa trại (Light2D + FireFlicker). Lửa = object Campfire trong World (PNG + Animator + hạt).")]
        public Light2D fireLight;
        [Tooltip("Đảo Băng: các tảng băng nổi đặt sẵn (World/Sea/IceBergs). Đảo Dừa để trống.")]
        public IceBergs bergs;
        [Tooltip("Vùng biển lái thuyền của đảo này (World/Sea/SeaArea) – kéo tay cầm trong Scene view để đổi.")]
        public SeaArea sea;

        [Header("Chỉ để xem trong Editor (tự xoá khi Play)")]
        public GameObject[] editorPreviews;

        /// Scene đã có đá ngầm (SeaRock) chưa – chưa thì BeachGame tạm dựng bằng code.
        public bool HasSeaRocks => GetComponentsInChildren<SeaRock>().Length > 0;

        public void Init()
        {
            if (editorPreviews != null) foreach (var p in editorPreviews) if (p != null) Destroy(p);
            // mọi vùng chặn trong scene (bản đồ + NPC đặt ngoài World)
            foreach (var o in MapObstacle.Active) if (o != null) o.Register();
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
        }
    }
}
