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
        [Tooltip("Hình mảnh băng vụn (chọn ngẫu nhiên mỗi mảnh) – Assets/Art/IceIsland/IceChunk_*.png, vẽ lại tay thoải mái.")]
        [SerializeField] Sprite[] chunkSprites = new Sprite[4];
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
            if (chunkPrefab != null) pool = new PrefabPool<SpriteRenderer>(chunkPrefab, transform, null, prewarm);
            else Debug.LogError("[BienDao] Ô World/Sea/IceBergs → Chunk Prefab đang trống – kéo Assets/Prefabs/Sea/IceChunk.prefab vào. Tảng băng vỡ sẽ không có mảnh vụn.");
            int n = BeachLayout.SeaRocks.Length;
            srs = new SpriteRenderer[n];
            goneT = new float[n];
            fadeT = new float[n];
            for (int i = 0; i < n; i++) { goneT[i] = -1f; BeachLayout.RockGone[i] = false; }
            if (placed != null) for (int i = 0; i < Mathf.Min(n, placed.Length); i++) srs[i] = placed[i];
            BeachLayout.RockVersion++;
            chunks = chunkSprites;
            if (chunks == null || chunks.Length == 0 || chunks[0] == null)
                AssetLink.Missing("World/Sea/IceBergs → Chunk Sprites (menu BienDao/Đưa vào scene/Đảo Băng: tuyết + mảnh băng vỡ)");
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
            if (pool == null || chunks == null || chunks.Length == 0) return;
            var sr = pool.Get();
            sr.enabled = true;
            sr.sprite = chunks[(k + Random.Range(0, chunks.Length)) % chunks.Length];
            sr.flipX = Random.value < 0.5f;
            sr.color = Color.white;
            debris.Add(new Debris { sr = sr, pos = p, vel = v, life = DebrisLife * Random.Range(0.8f, 1.2f) });
        }

        void Update()
        {
            if (goneT == null) return;           // chưa Build (đặt sẵn trong scene, BeachGame chưa dựng xong / đang chuyển scene)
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
    }
}
