using UnityEngine;
using UnityEngine.Rendering.Universal;
using Beach.Pixel;

namespace Beach
{
    /// Lặp khung hình sprite (cây dừa đung đưa, cỏ lay).
    public class FrameLoop : MonoBehaviour
    {
        public Sprite[] frames;
        public float fps = 3f;
        public bool pingPong = true;
        public float phase;
        SpriteRenderer sr;
        int last = -1;

        void Awake() => sr = GetComponent<SpriteRenderer>();

        void Update()
        {
            if (frames == null || frames.Length == 0) return;
            // ngoài khung hình thì thôi (lần đầu vẫn gán để có sprite tính bounds)
            if (sr.sprite != null && !sr.isVisible) return;
            int n = frames.Length;
            int f = Mathf.FloorToInt((Time.time + phase) * fps);
            int idx;
            if (pingPong && n > 1)
            {
                int period = n * 2 - 2;
                int k = ((f % period) + period) % period;
                idx = k < n ? k : period - k;
            }
            else idx = ((f % n) + n) % n;
            if (idx != last || sr.sprite == null) { sr.sprite = frames[idx]; last = idx; }
        }
    }

}
