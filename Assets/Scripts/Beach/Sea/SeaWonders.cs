using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Beach.Pixel;
using Beach.UI;

namespace Beach
{
    /// <summary>
    /// Kỳ quan + sự kiện ngoài khơi Đảo Dừa:
    ///  - Bộ xương Mosasaurus khổng lồ (cố định, chỉ để ngắm): MosaArt vẽ, cắt ô 256×256 (bỏ ô trống) – sprite gộp atlas lúc tải,
    ///    Unity tự bỏ vẽ ô ngoài màn hình → chỉ vài draw call khi đi qua.
    ///  - Sự kiện ngẫu nhiên (mỗi lúc tối đa 1 cái, 2–4 phút một lần, tồn tại 60–90 giây, từ Biển khơi trở ra, hiện trong tầm 1–2
    ///    màn hình trước mũi thuyền):
    ///      · Xác tàu đắm: lái tới sát → mở rương (≈ 5 con cá của vùng, 20% kèm 3–5 kim cương), xong thì chìm dần.
    ///      · Xoáy nước: báo trước 3 giây (vòng sóng), rồi hút thuyền + thú dữ vào tâm; càng gần tâm càng mạnh – thuyền chèo vào
    ///        quá nửa là khó thoát, thuyền máy chạy hết tốc thoát được. Chạm tâm: vỡ thuyền ngay. Thú dữ bị hút vào là mất luôn.
    /// </summary>
    public class SeaWonders : MonoBehaviour
    {
        public static SeaWonders Instance { get; private set; }

        [Header("File dữ liệu + hình (mọi hệ thống khác đọc qua các ô này – bấm vào ô để tới file)")]
        [Tooltip("Hình kỳ quan biển: xác tàu, xoáy nước, rương, bộ xương…")]
        [SerializeField] OffshoreArtAsset wondersArt;
        public OffshoreArtAsset WondersArt => wondersArt;

        [Header("Prefab (Assets/Prefabs/Sea) – tạo bằng menu BienDao/Dựng lại (đã chạy)/Prefab vật ngoài biển")]
        [Tooltip("Một mảnh bộ xương Mosasaurus (1 SpriteRenderer, vật liệu Lit). Dựng 1 lần cho mỗi mảnh.")]
        [SerializeField] SpriteRenderer bonePrefab;
        [Tooltip("Xác tàu đắm: thân tàu + rương + vòng vàng. Chỉ có 1 cái tại một thời điểm nên dựng 1 lần rồi bật/tắt.")]
        [SerializeField] WreckRig wreckPrefab;
        [Tooltip("Xoáy nước (1 SpriteRenderer, vật liệu Lit).")]
        [SerializeField] SpriteRenderer whirlPrefab;
        [Tooltip("Biểu tượng rương ở mép màn hình (gắn vào camera, vật liệu Unlit).")]
        [SerializeField] SpriteRenderer chestFarPrefab;

        [Header("Hình đặt sẵn trong scene (menu BienDao/Đưa vào scene/Bộ xương Mosa)")]
        [Tooltip("Gốc World/MosaSkeleton chứa các mảnh xương (kéo / sửa từng mảnh được). Để trống = dựng lúc chạy từ OffshoreArtAsset.")]
        [SerializeField] Transform skeleton;

        Camera cam;
        Material lit, unlit;

        // ---------------- bộ xương ----------------
        const int Tile = 256;

        public IEnumerator BuildSkeleton(Material litMat)
        {
            // đường chính: bộ xương đã đặt sẵn trong scene → không dựng gì
            if (skeleton != null && skeleton.childCount > 0)
            {
                skeleton.gameObject.SetActive(true);
                yield break;
            }
            // GIÀN GIÁO TẠM (chưa chạy menu): dựng từ PNG, rồi mới tới vẽ code nếu cả PNG cũng chưa có
            var art = OffshoreArtAsset.Wonders;
            if (art != null)
            {
                var r0 = new GameObject("MosaSkeleton").transform;
                r0.SetParent(transform, false);
                for (int i = 0; i < art.boneTiles.Length; i++)
                {
                    var sr0 = NewBone(r0, litMat);
                    sr0.sprite = art.boneTiles[i];
                    sr0.transform.position = BeachLayout.ToWorld(art.bonePos[i].x, art.bonePos[i].y);
                    sr0.enabled = true;
                    if ((i & 3) == 3) yield return null;
                }
                yield break;
            }
            var b = MosaArt.Bounds;
            int nx = Mathf.CeilToInt(b.width / (float)Tile), ny = Mathf.CeilToInt(b.height / (float)Tile);
            var root = new GameObject("MosaSkeleton").transform;
            root.SetParent(transform, false);
            for (int ty = 0; ty < ny; ty++)
                for (int tx = 0; tx < nx; tx++)
                {
                    int ox = b.x + tx * Tile, oy = b.y + ty * Tile;
                    var c = new PixelCanvas(Tile, Tile);
                    MosaArt.Render(c, ox, oy);
                    if (!Crop(c, out var crop, out int cx, out int cy)) { yield return null; continue; }   // ô trống: bỏ
                    var sr = NewBone(root, litMat);
                    sr.sprite = crop.ToSprite(0f, 0f);
                    sr.transform.position = BeachLayout.ToWorld(ox + cx, oy + cy);
                    sr.enabled = true;
                    yield return null;
                }
        }

        /// Mảnh xương từ prefab; chưa có prefab thì dựng tạm bằng code (giàn giáo).
        SpriteRenderer NewBone(Transform parent, Material litMat)
        {
            if (bonePrefab == null) return UiKit.NewSr("Bone", parent, litMat, BeachLayout.OrderSeaRock);
            var b = Instantiate(bonePrefab, parent, false);
            b.name = "Bone";
            return b;
        }

        /// Cắt bỏ viền trong suốt (ô chỉ chứa phần có hình) – false nếu ô trống.
        public static bool Crop(PixelCanvas c, out PixelCanvas crop, out int x0, out int y0)
        {
            int minX = c.W, minY = c.H, maxX = -1, maxY = -1;
            for (int y = 0; y < c.H; y++)
                for (int x = 0; x < c.W; x++)
                    if (c.Get(x, y).a > 0) { if (x < minX) minX = x; if (x > maxX) maxX = x; if (y < minY) minY = y; if (y > maxY) maxY = y; }
            x0 = minX; y0 = minY; crop = null;
            if (maxX < 0) return false;
            crop = new PixelCanvas(maxX - minX + 1, maxY - minY + 1);
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++) crop.Set(x - minX, y - minY, c.Get(x, y));
            return true;
        }

        // ---------------- sự kiện ----------------
        enum Kind { None, Wreck, Whirl }
        Kind kind;
        float nextT, lifeT, life, age;
        Vector2 at;
        int zone;

        SpriteRenderer wreckSr, chestSr, whirlSr, ringSr;
        readonly List<Rect> wreckBlock = new List<Rect>();   // vật cản thân xác tàu (thuyền không đi xuyên qua)
        Sprite[] ringFrames, chestIconFrames;
        SpriteRenderer chestFar;
        Sprite wreckSprite, chestClosedA, chestClosedB, chestOpen;
        Sprite[] whirlFrames, warnFrames;
        bool opened;
        float sinkT;

        /// TEST: true = vừa ra khơi (kể cả nước nông) là có xác tàu ngay cạnh thuyền, mất đi thì 3 giây sau lại có cái mới.
        /// Nhớ trả về false trước khi build bản phát hành.
        public const bool DevWreckTest = false;

        const float QuickSink = 1.5f;      // giây chìm hẳn sau khi nhặt kho báu
        const float SpawnMin = 120f, SpawnMax = 240f, LifeMin = 60f, LifeMax = 90f;
        static readonly int[] ChestCoins = { 0, 2700, 5000, 12000 };
        // xoáy
        const float WarnTime = 3f, PullMax = 110f, KillR = 12f;
        const int WhirlFrames = 8;

        public void Build(Camera camera, Material litMat, Material unlitMat)
        {
            Instance = this;
            cam = camera; lit = litMat; unlit = unlitMat;
            nextT = DevWreckTest ? 1f : Random.Range(SpawnMin * 0.5f, SpawnMax * 0.5f);         // lần đầu sớm hơn chút
            var art = OffshoreArtAsset.Wonders;
            if (art != null)
            {
                wreckSprite = art.wreck; chestClosedA = art.chestClosedA; chestClosedB = art.chestClosedB; chestOpen = art.chestOpen;
                whirlFrames = art.whirl; warnFrames = art.whirlWarn;
            }
            else
            {
            wreckSprite = BeachArt.Wreck().ToSprite(BeachArt.WreckW / 2f, BeachArt.WreckH / 2f);
            chestClosedA = BeachArt.WreckChest(false, 0).ToSprite(7f, 13f);
            chestClosedB = BeachArt.WreckChest(false, 1).ToSprite(7f, 13f);
            chestOpen = BeachArt.WreckChest(true, 0).ToSprite(7f, 13f);
            whirlFrames = new Sprite[WhirlFrames];
            for (int i = 0; i < WhirlFrames; i++) whirlFrames[i] = BeachArt.Whirlpool(i, WhirlFrames, 1f).ToSprite(BeachArt.WhirlR + 2f, BeachArt.WhirlR / 2f + 2f);
            warnFrames = new Sprite[6];
            for (int i = 0; i < warnFrames.Length; i++) warnFrames[i] = BeachArt.WhirlWarn(i / (float)warnFrames.Length).ToSprite(BeachArt.WhirlR + 2f, BeachArt.WhirlR / 2f + 2f);
            }
            if (wreckPrefab != null)
            {
                var rig = Instantiate(wreckPrefab, transform, false);
                rig.name = "Wreck";
                rig.OnSpawn();                         // đưa mọi lớp về trạng thái thiết kế trong prefab (tắt hết)
                wreckSr = rig.wreck; chestSr = rig.chest; ringSr = rig.ring;
            }
            else
            {
                wreckSr = UiKit.NewSr("Wreck", transform, lit, BeachLayout.OrderSeaRock);
                chestSr = UiKit.NewSr("WreckChest", transform, lit, BeachLayout.OrderSeaRock + 1);
                ringSr = UiKit.NewSr("TreasureRing", transform, unlit, BeachLayout.OrderSeaRock + 2);   // unlit: sáng rõ cả lúc tối trời
            }
            if (whirlPrefab != null) { whirlSr = Instantiate(whirlPrefab, transform, false); whirlSr.name = "Whirlpool"; }
            else whirlSr = UiKit.NewSr("Whirlpool", transform, lit, BeachLayout.OrderSeaRock);
            wreckSr.enabled = chestSr.enabled = whirlSr.enabled = ringSr.enabled = false;
            if (art != null) ringFrames = art.treasureRing;
            else
            {
            ringFrames = new Sprite[8];
            for (int i = 0; i < ringFrames.Length; i++)
                ringFrames[i] = BeachArt.TreasureRing(i, ringFrames.Length, 0.5f + 0.5f * Mathf.Sin(i * Mathf.PI * 2f / ringFrames.Length))
                                .ToSprite(BeachArt.TreasureRX + 4f, BeachArt.TreasureRY + 4f);
            }
            if (art != null) chestIconFrames = art.chestIcon;
            else
            {
            chestIconFrames = new Sprite[BeachArt.IconFrames];
            for (int i = 0; i < chestIconFrames.Length; i++) chestIconFrames[i] = BeachArt.ChestIcon(i).ToSprite(BeachArt.ChestIconW / 2f, BeachArt.ChestIconH / 2f);
            }
            if (chestFarPrefab != null) { chestFar = Instantiate(chestFarPrefab, cam.transform, false); chestFar.name = "WreckChestFar"; }
            else chestFar = UiKit.NewSr("WreckChestFar", cam.transform, unlit, 3141);
            chestFar.enabled = false;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            float dt = Time.deltaTime;
            var boat = Boat.Instance;
            bool sailing = boat != null && boat.Sailing;
            UpdateChestFar(boat);
            if (kind == Kind.None)
            {
                if (sailing && (boat.Zone >= 1 || DevWreckTest)) nextT -= dt;
                if (nextT <= 0f && sailing) TrySpawn(boat);
                return;
            }
            age += dt;
            if (!sailing && kind != Kind.None) { Despawn(); return; }     // về bờ / vỡ thuyền: dọn
            if (kind == Kind.Wreck) UpdateWreck(boat, dt);
            else UpdateWhirl(boat, dt);
        }

        void TrySpawn(Boat boat)
        {
            // trước mũi thuyền 160–240 px (trong tầm 1–2 màn hình), trong vùng được đi, từ Biển khơi trở ra
            for (int tries = 0; tries < 12; tries++)
            {
                Vector2 v = boat.Velocity;
                float a = v.sqrMagnitude > 25f ? Mathf.Atan2(v.y, v.x) + Random.Range(-0.8f, 0.8f) : Random.value * Mathf.PI * 2f;
                Vector2 p = boat.Pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (DevWreckTest ? Random.Range(190f, 240f) : Random.Range(160f, 240f));
                if (BeachLayout.SeaEdgeDistance(p.x, p.y) < 70f) continue;
                if (!ClearSpot(p, boat)) continue;                      // không đè lên đảo hải đăng / đá / bến / thuyền
                int z = SeaZones.ZoneAt(p.y);
                if ((z < 1 && !DevWreckTest) || !BeachLayout.OpenWater(p.x, p.y, BeachLayout.MaxSeaDistance)) continue;
                at = p; zone = DevWreckTest ? Mathf.Max(1, z) : z;      // test ở nước nông vẫn có tiền trong rương
                kind = DevWreckTest ? Kind.Wreck : (Random.value < 0.5f ? Kind.Wreck : Kind.Whirl);
                age = 0f; life = Random.Range(LifeMin, LifeMax); opened = false; sinkT = 0f;
                if (kind == Kind.Wreck)
                {
                    wreckSr.sprite = wreckSprite; wreckSr.enabled = true; chestSr.enabled = true; ringSr.enabled = true;
                    AddWreckBlock(p);
                    ringSr.color = Color.white;
                    wreckSr.color = chestSr.color = Color.white;
                }
                else { whirlSr.enabled = true; whirlSr.color = Color.white; }
                return;
            }
            nextT = DevWreckTest ? 1f : 10f;          // không tìm được chỗ: thử lại sau
        }

        /// Thân xác tàu thành vật cản: chia theo cột 4 px, mỗi cột một dải chữ nhật bám đúng hình thân tàu trong BeachArt.Wreck()
        /// (trục nghiêng −0,2 rad, dài ±66, rộng ±20 + dải mạn 9 px phía gần). Phần đuôi chìm sâu (u &lt; −0,7) cho đi qua.
        void AddWreckBlock(Vector2 center)
        {
            RemoveWreckBlock();
            const float ang = -0.2f, L = 66f, B = 20f, sideH = 9f;
            float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
            Vector2 hull = center + new Vector2(76f - BeachArt.WreckW / 2f, 50f - BeachArt.WreckH / 2f);
            for (float x = -L; x < L; x += 4f)
            {
                float y0 = float.MaxValue, y1 = float.MinValue;
                for (float y = -40f; y <= 40f; y += 1f)
                {
                    float dx = x + 2f, u = (dx * ca + y * sa) / L, v = -dx * sa + y * ca;
                    if (u < -0.7f || u > 1f) continue;
                    float hw = u > 0.35f ? B * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((u - 0.35f) / 0.65f, 1.6f))) : B;
                    if (v < -hw || v > hw + sideH * 0.6f) continue;
                    y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y);
                }
                if (y0 > y1) continue;
                var r = new Rect(hull.x + x, hull.y + y0, 4f, y1 - y0 + 1f);
                wreckBlock.Add(r); BeachLayout.ExtraObstacles.Add(r);
            }
        }

        void RemoveWreckBlock()
        {
            foreach (var r in wreckBlock) BeachLayout.ExtraObstacles.Remove(r);
            wreckBlock.Clear();
        }

        /// Cả vòng vàng phải nằm trên nước trống: không chạm đảo, đá, vật cản nào và không trùm lên thuyền.
        static bool ClearSpot(Vector2 p, Boat boat)
        {
            if (Vector2.Distance(p, Lighthouse.Center) < 420f) return false;
            float rx = BeachArt.TreasureRX + 14f, ry = BeachArt.TreasureRY + 10f;
            if (Mathf.Pow((boat.Pos.x - p.x) / (rx + boat.HalfLength), 2f) + Mathf.Pow((boat.Pos.y - p.y) / (ry + boat.HalfLength), 2f) < 1f) return false;
            if (!BeachLayout.OpenWater(p.x, p.y, BeachLayout.MaxSeaDistance)) return false;
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8f;
                for (float k = 0.5f; k <= 1.01f; k += 0.5f)
                    if (!BeachLayout.OpenWater(p.x + Mathf.Cos(a) * rx * k, p.y + Mathf.Sin(a) * ry * k, BeachLayout.MaxSeaDistance)) return false;
            }
            return true;
        }

        void Despawn()
        {
            RemoveWreckBlock();
            kind = Kind.None;
            wreckSr.enabled = chestSr.enabled = whirlSr.enabled = ringSr.enabled = false;
            nextT = DevWreckTest ? 3f : Random.Range(SpawnMin, SpawnMax);
        }

        // ---------------- xác tàu ----------------
        void UpdateWreck(Boat boat, float dt)
        {
            float bob = Mathf.Round(Mathf.Sin(Time.time * 0.9f) * 1f);
            Vector2 p = at + new Vector2(0, bob + Mathf.Round(sinkT * 10f));
            wreckSr.transform.position = BeachLayout.ToWorld(p);
            Vector2 chestAt = p + new Vector2(BeachArt.WreckChestX - BeachArt.WreckW / 2f, BeachArt.WreckChestY - BeachArt.WreckH / 2f);
            chestSr.transform.position = BeachLayout.ToWorld(chestAt);
            chestSr.sprite = opened ? chestOpen : (Mathf.FloorToInt(Time.time * 3f) % 2 == 0 ? chestClosedA : chestClosedB);

            // vòng vàng quanh rương: thuyền (tâm thuyền) đi vào trong elip là nhặt được
            ringSr.transform.position = BeachLayout.ToWorld(p);
            ringSr.sprite = ringFrames[Mathf.FloorToInt(Time.time * 8f) % ringFrames.Length];
            Vector2 rc = p;                                // bất kỳ điểm nào của thân thuyền chạm vào vòng vàng là nhặt được
            bool InRing(Vector2 q) { float ex = (q.x - rc.x) / BeachArt.TreasureRX, ey = (q.y - rc.y) / BeachArt.TreasureRY; return ex * ex + ey * ey <= 1f; }
            if (!opened && boat.HullTouches(InRing))
            {
                opened = true;
                ringSr.enabled = false;
                GameAudio.Play(Sfx.ChestOpen);
                int coins = ChestCoins[Mathf.Clamp(zone, 0, ChestCoins.Length - 1)];
                coins = Mathf.RoundToInt(coins * Random.Range(0.85f, 1.15f) / 50f) * 50;
                int dia = Random.value < 0.2f ? Random.Range(3, 6) : 0;
                Progress.AddMoney(coins);
                if (dia > 0) Progress.AddDiamonds(dia);
                WaterSurface.Splash(chestAt, 1f, 10);
                if (SeaHud.Instance != null)
                    SeaHud.Instance.ShowMessage("Kho báu xác tàu!", "+" + coins.ToString("N0").Replace(',', '.') + " xu" + (dia > 0 ? "  +" + dia + " kim cương" : ""),
                                                new Color32(255, 214, 90, 255), 2.6f);
                life = age + QuickSink;                     // chạm vòng: xác tàu chìm nhanh ngay
                RemoveWreckBlock();                         // đang chìm: không chặn thuyền nữa
            }
            float sinkDur = opened ? QuickSink : 4f;
            if (age > life - sinkDur)
            {
                sinkT += dt / sinkDur;                     // chưa ai nhặt: 4 giây cuối chìm dần; nhặt rồi: chìm nhanh
                float a = Mathf.Clamp01(1f - sinkT);
                wreckSr.color = chestSr.color = ringSr.color = new Color(1, 1, 1, Mathf.Ceil(a * 4f) / 4f);
                if (Random.value < dt * (opened ? 30f : 8f)) WaterSurface.Splash(at + Random.insideUnitCircle * 50f, opened ? 0.7f : 0.4f, 2);
            }
            if (age > life) Despawn();
        }

        /// Xác tàu còn rương mà ngoài màn hình: biểu tượng rương nhấp nháy ở mép màn hình, đúng hướng tới xác tàu.
        void UpdateChestFar(Boat boat)
        {
            bool show = kind == Kind.Wreck && !opened && boat != null && boat.Sailing && sinkT <= 0f;
            Vector2 camMap = BeachLayout.ToMap(cam.transform.position);
            float halfW = BeachLayout.RefW / 2f, halfH = UiKit.HalfH(cam);
            Vector2 d = at - camMap;
            if (show && Mathf.Abs(d.x) < halfW - 6f && Mathf.Abs(d.y) < halfH - 6f) show = false;     // đã thấy trên màn hình
            chestFar.enabled = show;
            if (!show) return;
            chestFar.sprite = chestIconFrames[Mathf.FloorToInt(Time.time * 5f) % chestIconFrames.Length];
            float m = 20f;
            float k = Mathf.Min((halfW - m) / Mathf.Max(0.01f, Mathf.Abs(d.x)), (halfH - m - 20f) / Mathf.Max(0.01f, Mathf.Abs(d.y)));
            Vector2 s = d * k;
            float bob = Mathf.Round(Mathf.Sin(Time.time * 3f + 1.3f) * 1f);
            chestFar.transform.localPosition = new Vector3(BeachLayout.Snap(s.x / BeachLayout.PPU), BeachLayout.Snap(-(s.y + bob) / BeachLayout.PPU), 10f);
        }

        // ---------------- xoáy nước ----------------
        void UpdateWhirl(Boat boat, float dt)
        {
            whirlSr.transform.position = BeachLayout.ToWorld(at);
            if (age < WarnTime)
            {
                whirlSr.sprite = warnFrames[Mathf.FloorToInt(age * 4f) % warnFrames.Length];
                return;
            }
            float strength = Mathf.Clamp01((age - WarnTime) / 1.5f) * Mathf.Clamp01((life - age) / 3f);   // mạnh dần / tan dần
            whirlSr.sprite = whirlFrames[Mathf.FloorToInt(Time.time * 10f) % WhirlFrames];
            whirlSr.color = new Color(1, 1, 1, Mathf.Ceil(strength * 4f) / 4f);
            if (strength > 0.1f && Random.value < dt * 10f) WaterSurface.Splash(at + Random.insideUnitCircle * 40f, 0.5f, 2);

            float R = BeachArt.WhirlR;
            // thuyền: kéo về tâm (cộng vào bước đi của thuyền); chạm tâm = vỡ thuyền
            Vector2 d = at - boat.Pos;
            float dist = Ellipse(d);
            if (dist < R && strength > 0f)
            {
                float k = 1f - dist / R;
                boat.Current += d.normalized * (PullMax * Mathf.Pow(k, 1.2f) * strength) + new Vector2(-d.y, d.x).normalized * (30f * k * strength);   // hút + cuốn vòng
                if (dist < KillR) boat.Damage(boat.HP + 1f, at, 0f);
            }
            // thú dữ bị hút vào là mất luôn
            Sharks.SuckIn(at, R, KillR, PullMax * strength, dt);
            if (age > life) Despawn();
        }

        /// Khoảng cách tính theo elip của xoáy (dẹt theo chiều dọc như hình vẽ).
        static float Ellipse(Vector2 d) => Mathf.Sqrt(d.x * d.x + (d.y * 2f) * (d.y * 2f));
    }
}
