using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Beach
{
    /// Vùng chặn đường đi của nhân vật (hộp hoặc tròn), đi theo vật thể. Hiện khung xanh lá trong Scene view.
    /// Toạ độ tính bằng pixel bản đồ, so với vị trí vật (trục y hướng XUỐNG như bản đồ).
    public class MapObstacle : MonoBehaviour
    {
        public enum Shape { Box, Circle }
        public Shape shape = Shape.Box;
        [Tooltip("Tâm vùng chặn so với chân vật (px). y dương = phía dưới.")]
        public Vector2 offset;
        [Tooltip("Hộp: rộng × cao (px).")]
        public Vector2 size = new Vector2(16, 8);
        [Tooltip("Tròn: bán kính (px).")]
        public float radius = 4f;

        Vector2 Center => BeachLayout.ToMap(transform.position) + offset;

        /// Các vùng chặn đang bật (mỗi vùng tự ghi tên khi bật / tự xoá khi tắt – không ai phải đi tìm).
        public static readonly System.Collections.Generic.List<MapObstacle> Active = new System.Collections.Generic.List<MapObstacle>();
        void OnEnable() { if (!Active.Contains(this)) Active.Add(this); }
        void OnDisable() { Active.Remove(this); }

        /// Đăng ký vào bản đồ va chạm (IslandMap gọi lúc vào game).
        public void Register()
        {
            var c = Center;
            if (shape == Shape.Circle) BeachLayout.AddCircle(c.x, c.y, radius);
            else BeachLayout.AddBox(c.x - size.x / 2f, c.y - size.y / 2f, c.x + size.x / 2f, c.y + size.y / 2f);
        }

        /// Đặt vùng chặn từ toạ độ bản đồ tuyệt đối (công cụ dựng scene dùng).
        public void SetBox(float x0, float y0, float x1, float y1)
        {
            shape = Shape.Box;
            size = new Vector2(x1 - x0, y1 - y0);
            offset = new Vector2((x0 + x1) / 2f, (y0 + y1) / 2f) - BeachLayout.ToMap(transform.position);
        }

        public void SetCircle(float x, float y, float r)
        {
            shape = Shape.Circle;
            radius = r;
            offset = new Vector2(x, y) - BeachLayout.ToMap(transform.position);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.3f, 1f, 0.4f, 0.8f);
            var c = Center;
            float k = 1f / BeachLayout.PPU;
            Vector3 w = new Vector3(c.x * k, (BeachLayout.MapH - c.y) * k, 0f);
            if (shape == Shape.Box) Gizmos.DrawWireCube(w, new Vector3(size.x * k, size.y * k, 0f));
            else
            {
                const int n = 20;
                for (int i = 0; i < n; i++)
                {
                    float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                    Gizmos.DrawLine(w + new Vector3(Mathf.Cos(a0), Mathf.Sin(a0)) * radius * k, w + new Vector3(Mathf.Cos(a1), Mathf.Sin(a1)) * radius * k);
                }
            }
        }
    }
}
