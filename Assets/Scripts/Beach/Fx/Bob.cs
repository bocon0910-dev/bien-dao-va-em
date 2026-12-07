using UnityEngine;
using UnityEngine.Rendering.Universal;
using Beach.Pixel;

namespace Beach
{
    /// Nhấp nhô theo sóng (thuyền, phao câu) – luôn khớp lưới pixel.
    public class Bob : MonoBehaviour
    {
        public Vector2 mapPos;
        public float amp = 1f, speed = 1.3f, phase;
        public bool useBoatCurve;

        void Update()
        {
            float o = useBoatCurve ? WaterSurface.BoatBob(Time.time)
                                   : Mathf.Round(Mathf.Sin(Time.time * speed + phase) * amp);
            transform.position = BeachLayout.ToWorld(mapPos.x, mapPos.y + o, transform.position.z);
        }
    }
}
