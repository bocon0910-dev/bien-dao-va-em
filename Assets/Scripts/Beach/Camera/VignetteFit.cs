using UnityEngine;

namespace Beach
{
    /// <summary>
    /// Viền tối dither quanh màn hình (con của Main Camera, Hierarchy: Main Camera → Vignette).
    ///  - Cách chuẩn: SpriteRenderer dùng ô trắng VignetteQuad.png + Material Vignette.mat (shader Beach/Vignette).
    ///    Chỉnh màu / độ tối / độ dày viền / số nấc dither ngay trên Material. Script này chỉ phóng ô cho phủ vừa màn hình
    ///    và báo cỡ vùng (px game) cho shader – tự chạy lại khi xoay máy / đổi cỡ cửa sổ.
    ///  - Giàn giáo tạm (chưa chạy menu BienDao/Dựng lại (đã chạy)/Camera + ánh sáng + viền tối): vẽ ảnh viền bằng code như cũ.
    /// </summary>
    [ExecuteAlways, RequireComponent(typeof(SpriteRenderer))]
    public class VignetteFit : MonoBehaviour
    {
        [Tooltip("Chiều cao vùng phủ (px game) – nên lớn hơn chiều cao màn hình tối đa (BeachLayout.MaxViewH = 420).")]
        [SerializeField, Min(16)] int heightPx = 440;

        static readonly int SizeId = Shader.PropertyToID("_SizePx");
        SpriteRenderer sr;
        MaterialPropertyBlock block;

        bool UsesShader => sr.sharedMaterial != null && sr.sharedMaterial.HasProperty(SizeId) && sr.sprite != null;

        void OnEnable()
        {
            sr = GetComponent<SpriteRenderer>();
            BeachLayout.ViewChanged += Fit;
            Fit();
        }

        void OnDisable() => BeachLayout.ViewChanged -= Fit;

        public void Fit()
        {
            if (sr == null) return;
            int w = BeachLayout.RefW, h = heightPx;
            if (UsesShader)
            {
                // phóng ô trắng cho đúng w × h px game (sprite có thể là 4×4 px hay cỡ nào cũng được)
                Vector2 spx = sr.sprite.rect.size;
                transform.localScale = new Vector3(w / spx.x, h / spx.y, 1f);
                block ??= new MaterialPropertyBlock();
                sr.GetPropertyBlock(block);
                block.SetVector(SizeId, new Vector4(w, h, 0, 0));
                sr.SetPropertyBlock(block);
            }
            else
            {
                // GIÀN GIÁO TẠM: vẽ lại ảnh viền theo bề ngang (như bản cũ)
                if (!Application.isPlaying) return;
                sr.sprite = BeachArt.Vignette(w, h);
                transform.localScale = Vector3.one;
            }
        }

#if UNITY_EDITOR
        void OnValidate() { if (isActiveAndEnabled && sr != null) Fit(); }
#endif
    }
}
