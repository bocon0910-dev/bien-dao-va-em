using UnityEngine;
using UnityEngine.Rendering.Universal;
using Beach.UI;

namespace Beach
{
    /// <summary>
    /// Cảnh vật ngoài khơi: phao đèn nhấp nháy đánh dấu ranh giới các vùng biển.
    /// (Đàn cá phát quang + cá heo đã bỏ để giảm số thứ phải vẽ.)
    /// Phao ngoài tầm nhìn: tắt hẳn sprite + đèn, không tính gì thêm.
    /// </summary>
    public class SeaLife : MonoBehaviour
    {
        [Header("Prefab (Assets/Prefabs/Sea)")]
        [Tooltip("Một phao đèn: thân + bóng đèn + Light2D. Mỗi phao cố định dựng 1 lần từ prefab này.")]
        [SerializeField] BuoyRig buoyPrefab;

        Camera cam;

        SpriteRenderer[] buoyBody, buoyLamp;
        Light2D[] buoyLight;
        float[] buoyPhase;
        bool[] buoyOn;

        public void Build(Camera camera, Material lit, Material unlit)
        {
            cam = camera;
            var buoys = BeachLayout.Buoys;
            buoyBody = new SpriteRenderer[buoys.Length];
            buoyLamp = new SpriteRenderer[buoys.Length];
            buoyLight = new Light2D[buoys.Length];
            buoyPhase = new float[buoys.Length];
            buoyOn = new bool[buoys.Length];
            var common = PredatorArtAsset.Common;
            var cookie = common != null ? common.buoyLightCookie : BeachArt.LightCookie(22);
            for (int i = 0; i < buoys.Length; i++)
            {
                bool red = i % 2 == 0;
                Sprite body, lamp;
                if (common != null) { body = common.buoyBody[red ? 0 : 1]; lamp = common.buoyLamp[red ? 0 : 1]; }
                else body = BeachArt.Buoy(red, out lamp);
                var rig = buoyPrefab != null ? Instantiate(buoyPrefab, transform, false) : FallbackRig(lit, unlit);
                rig.name = "Buoy";
                rig.transform.SetParent(transform, false);
                rig.body.sortingOrder = BeachLayout.Order(buoys[i].y);
                rig.lamp.sortingOrder = BeachLayout.Order(buoys[i].y) + 1;
                rig.body.sprite = body;
                rig.lamp.sprite = lamp;
                rig.light2D.transform.position = BeachLayout.ToWorld(buoys[i] + new Vector2(0, -17));
                var l = rig.light2D;
                l.lightType = Light2D.LightType.Sprite;
                l.lightCookieSprite = cookie;
                l.color = red ? new Color(1f, 0.35f, 0.3f) : new Color(0.35f, 1f, 0.45f);
                l.intensity = 0.8f;
                l.enabled = false;
                buoyBody[i] = rig.body; buoyLamp[i] = rig.lamp; buoyLight[i] = l;
                buoyPhase[i] = i * 0.73f;
                buoyBody[i].enabled = buoyLamp[i].enabled = false;
            }
        }

        /// GIÀN GIÁO TẠM: chưa có prefab thì dựng phao bằng code y như prefab.
        static BuoyRig FallbackRig(Material lit, Material unlit)
        {
            var go = new GameObject("Buoy");
            var rig = go.AddComponent<BuoyRig>();
            rig.body = UiKit.NewSr("Buoy", go.transform, lit, 0);
            rig.lamp = UiKit.NewSr("BuoyLamp", go.transform, unlit, 1);
            var lg = new GameObject("BuoyLight");
            lg.transform.SetParent(go.transform, false);
            rig.light2D = lg.AddComponent<Light2D>();
            return rig;
        }

        void Update()
        {
            float t = Time.time;
            Vector2 camMap = BeachLayout.ToMap(cam.transform.position);
            float viewHalfH = UiKit.HalfH(cam) + 40, viewHalfW = BeachLayout.RefW / 2f + 40;

            var buoys = BeachLayout.Buoys;
            for (int i = 0; i < buoys.Length; i++)
            {
                bool vis = Mathf.Abs(buoys[i].x - camMap.x) < viewHalfW && Mathf.Abs(buoys[i].y - camMap.y) < viewHalfH;
                if (vis != buoyOn[i])
                {
                    buoyOn[i] = vis;
                    buoyBody[i].enabled = buoyLamp[i].enabled = buoyLight[i].enabled = vis;
                }
                if (!vis) continue;
                float bob = Mathf.Round(Mathf.Sin(t * 1.7f + buoyPhase[i]) * 1.2f);
                Vector3 w = BeachLayout.ToWorld(buoys[i] + new Vector2(0, bob));
                buoyBody[i].transform.position = w;
                buoyLamp[i].transform.position = w;
                bool on = Mathf.Repeat(t * 0.8f + buoyPhase[i], 2f) < 1.3f;
                buoyLamp[i].color = on ? Color.white : new Color(1, 1, 1, 0.15f);
                buoyLight[i].intensity = on ? 0.8f : 0.1f;
            }
        }
    }
}
