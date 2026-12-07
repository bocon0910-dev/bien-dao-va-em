using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Beach
{
    /// Tự đặt thứ tự vẽ theo chiều sâu (vật thấp hơn trên màn hình vẽ đè lên vật phía trên).
    /// Chỉ chạy trong Editor: kéo vật đi chỗ khác là thứ tự vẽ tự đúng. Lúc Play thứ tự đã lưu sẵn trong Sprite Renderer.
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class YSort : MonoBehaviour
    {
        [Tooltip("Dời điểm tính chiều sâu lên / xuống (px). Âm = coi như đứng cao hơn (vẽ sớm hơn).")]
        public float sortOffset;
        [Tooltip("Cộng thêm vào thứ tự vẽ (vd. +1 cho lớp phát sáng nằm trên vật).")]
        public int orderAdd;

        void Awake() { if (Application.isPlaying) enabled = false; }

        void OnEnable() => Apply();

        void Update()
        {
            if (Application.isPlaying || !transform.hasChanged) return;
            transform.hasChanged = false;
            Apply();
        }

        public void Apply()
        {
            var sr = GetComponent<SpriteRenderer>();
            if (sr == null) return;
            float mapY = BeachLayout.ToMap(transform.position).y;
            int o = BeachLayout.Order(mapY + sortOffset) + orderAdd;
            if (sr.sortingOrder != o) sr.sortingOrder = o;
        }
    }

}
