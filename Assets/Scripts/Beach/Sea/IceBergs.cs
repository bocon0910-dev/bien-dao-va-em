using System.Collections.Generic;
using UnityEngine;
using Beach.Pixel;
using Beach.UI;

namespace Beach
{
    /// <summary>
    /// Tảng băng nổi ở biển băng (cùng chỗ + bán kính với đá ngầm BeachLayout.SeaRocks).
    /// Thú dữ đang nổi lưng húc trúng thì tảng băng vỡ tan (mảnh băng trôi ra rồi tan), hết chặn thuyền;
    /// sau RegrowTime giây – khi thuyền ở xa – nó hiện lại dần.
    /// </summary>
    public class IceBergs : MonoBehaviour
    {
        static IceBergs instance;
        public const float RegrowTime = 45f, FadeTime = 1.2f, DebrisLife = 2.6f;
        const float RegrowClear = 110f;      // thuyền phải cách xa chừng này tảng băng mới mọc lại (không kẹt thuyền)

        [Header("Prefab (Assets/Prefabs/Sea/IceChunk.prefab)")]
        [Tooltip("Mảnh băng vụn văng ra khi tảng băng vỡ (1 SpriteRenderer, vật liệu Lit). Dùng pool vì sinh/tan liên tục.")]
        [SerializeField] SpriteRenderer chunkPrefab;
        [Tooltip("Tạo sẵn bấy nhiêu mảnh khi vào màn.")]
        [SerializeField, Min(0)] int prewarm = 24;

        [Header("Tảng băng đặt sẵn trong scene (menu tạo scene Đảo Băng điền)")]
        [Tooltip("Theo đúng thứ tự BeachLayout.SeaRocks (vị trí + bán kính va chạm lấy từ đó). Kéo vật chỉ dời HÌNH.")]
        [SerializeField] SpriteRenderer[] placed;
        public bool HasPlaced => placed != null && placed.Length > 0;

        SpriteRenderer[] srs;
        float[] goneT;                        // >= 0: đang vỡ (giây đã qua) · < 0: còn nguyên
        float[] fadeT;                        // > 0: đang hiện lại
        Sprite[] chunks;
        Material lit;

        class Debris { public SpriteRenderer sr; public Vector2 pos, vel; public float age, life; }
        readonly List<Debris> debris = new List<Debris>();
        PrefabPool<SpriteRenderer> pool;

        public void Build(Material litMat)
        {
            instance = this;
            lit = litMat;
            pool = new PrefabPool<SpriteRenderer>(chunkPrefab, transform, p => UiKit.NewSr("IceChunk", p, lit, 0), prewarm);
            int n = BeachLayout.SeaRocks.Length;
            srs = new SpriteRenderer[n];
            goneT = new float[n];
            fadeT = new float[n];
            for (int i = 0; i < n; i++) { goneT[i] = -1f; BeachLayout.RockGone[i] = false; }
            if (placed != null) for (int i = 0; i < Mathf.Min(n, placed.Length); i++) srs[i] = placed[i];
            BeachLayout.RockVersion++;
            chunks = new Sprite[4];
            for (int k = 0; k < chunks.Length; k++) chunks[k] = ChunkCanvas(k).ToSprite(4f, 3f);
        }

        void OnDestroy()
        {
            if (instance != this) return;
            instance = null;
            for (int i = 0; i < BeachLayout.RockGone.Length; i++) BeachLayout.RockGone[i] = false;
            BeachLayout.RockVersion++;
        }

        public void Register(int i, GameObject go)
        {
            var sr = go != null ? go.GetComponent<SpriteRenderer>() : null;
#if UNITY_EDITOR
            if (!Application.isPlaying)          // menu dựng scene: ghi vào danh sách đặt sẵn
            {
                int n = BeachLayout.SeaRocks.Length;
                if (placed == null || placed.Length != n) placed = new SpriteRenderer[n];
                if (i >= 0 && i < n) placed[i] = sr;
                return;
            }
#endif
            if (srs == null || i < 0 || i >= srs.Length || sr == null) return;
            srs[i] = sr;
        }

        /// Húc vỡ tảng băng i. Trả về true nếu vừa vỡ (chưa vỡ từ trước).
        public static bool Smash(int i, Vector2 from)
        {
            var me = instance;
            if (me == null || i < 0 || i >= me.srs.Length || me.goneT[i] >= 0f) return false;
            var r = BeachLayout.SeaRocks[i];
            Vector2 c = new Vector2(r.x, r.y);
            me.goneT[i] = 0f;
            me.fadeT[i] = 0f;
            BeachLayout.RockGone[i] = true;
            BeachLayout.RockVersion++;
            if (me.srs[i] != null) me.srs[i].enabled = false;
            WaterSurface.Splash(c, 1.6f + r.z * 0.08f, 16);
            // mảnh băng văng ra phía bị húc tới, trôi rồi tan
            Vector2 away = c - from;
            away = away.sqrMagnitude > 0.01f ? away.normalized : Vector2.up;
            int count = 4 + Mathf.RoundToInt(r.z * 0.5f);
            for (int k = 0; k < count; k++)
            {
                float a = Mathf.Atan2(away.y, away.x) + Random.Range(-1.6f, 1.6f);
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                me.Spawn(c + dir * Random.Range(0f, r.z), dir * Random.Range(10f, 26f), k);
            }
            return true;
        }

        void Spawn(Vector2 p, Vector2 v, int k)
        {
            var sr = pool.Get();
            sr.enabled = true;
            sr.sprite = chunks[(k + Random.Range(0, chunks.Length)) % chunks.Length];
            sr.flipX = Random.value < 0.5f;
            sr.color = Color.white;
            debris.Add(new Debris { sr = sr, pos = p, vel = v, life = DebrisLife * Random.Range(0.8f, 1.2f) });
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var boat = Boat.Instance;
            Vector2 bp = boat != null ? boat.Pos : new Vector2(9999f, 9999f);
            for (int i = 0; i < goneT.Length; i++)
            {
                if (goneT[i] < 0f) continue;
                var r = BeachLayout.SeaRocks[i];
                Vector2 c = new Vector2(r.x, r.y);
                if (fadeT[i] > 0f)
                {
                    // đang hiện lại: alpha tăng theo bậc (giữ chất pixel)
                    fadeT[i] += dt;
                    float a = Mathf.Ceil(Mathf.Clamp01(fadeT[i] / FadeTime) * 4f) / 4f;
                    if (srs[i] != null) srs[i].color = new Color(1, 1, 1, a);
                    if (fadeT[i] >= FadeTime)
                    {
                        goneT[i] = -1f; fadeT[i] = 0f;
                        if (srs[i] != null) srs[i].color = Color.white;
                    }
                    continue;
                }
                goneT[i] += dt;
                if (goneT[i] < RegrowTime || (bp - c).sqrMagnitude < (r.z + RegrowClear) * (r.z + RegrowClear)) continue;
                // mọc lại: chặn thuyền ngay từ lúc bắt đầu hiện (thuyền đang ở xa nên không bị kẹt)
                fadeT[i] = 0.0001f;
                BeachLayout.RockGone[i] = false;
                BeachLayout.RockVersion++;
                WaterSurface.Splash(c, 0.6f, 4);
                if (srs[i] != null) { srs[i].enabled = true; srs[i].color = new Color(1, 1, 1, 0f); }
            }

            for (int i = debris.Count - 1; i >= 0; i--)
            {
                var d = debris[i];
                d.age += dt;
                if (d.age >= d.life)
                {
                    d.sr.enabled = false;
                    pool.Release(d.sr);
                    debris.RemoveAt(i);
                    continue;
                }
                d.vel *= Mathf.Max(0f, 1f - 1.8f * dt);       // nước hãm dần
                d.pos += d.vel * dt;
                float bob = Mathf.Round(Mathf.Sin(d.age * 3f + i) * 0.6f);
                Vector3 w = BeachLayout.ToWorld(d.pos + new Vector2(0, bob));
                w.z = BeachLayout.ToWorld(d.pos).z;
                d.sr.transform.position = w;
                d.sr.sortingOrder = BeachLayout.Order(d.pos.y);
                float left = d.life - d.age;
                d.sr.color = new Color(1, 1, 1, left < 1f ? Mathf.Ceil(left * 4f) / 4f : 1f);
            }
        }

        /// Mảnh băng vụn nổi: 4 kiểu, ~5–8 px, mặt trên sáng, mép dưới chìm xanh.
        static PixelCanvas ChunkCanvas(int k)
        {
            var c = new PixelCanvas(8, 6);
            Color32 hi = new Color32(240, 250, 255, 255), mid = new Color32(196, 226, 244, 255), sh = new Color32(130, 182, 214, 255),
                    wet = new Color32(78, 136, 178, 220), ol = new Color32(46, 92, 132, 255);
            int w = 4 + (k % 3), h = 2 + (k % 2);
            int x0 = (8 - w) / 2, y0 = 1;
            for (int y = 0; y < h + 2; y++)
                for (int x = 0; x < w + 2; x++)
                {
                    int px = x0 - 1 + x, py = y0 - 1 + y;
                    bool corner = (x == 0 || x == w + 1) && (y == 0 || y == h + 1);
                    bool inside = x > 0 && x <= w && y > 0 && y <= h;
                    if (corner) continue;
                    if (!inside) { c.Set(px, py, ol); continue; }
                    int ix = x - 1, iy = y - 1;
                    Color32 col = iy == 0 ? (ix < w - 1 - (k & 1) ? hi : mid) : iy == h - 1 ? sh : mid;
                    if (k == 3 && ix == w - 1 && iy == 0) col = sh;        // mảnh vỡ góc
                    c.Set(px, py, col);
                }
            // viền nước dưới chân
            for (int x = x0; x < x0 + w; x++) c.Set(x, y0 + h + 1, wet);
            return c;
        }
    }
}
