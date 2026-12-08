using UnityEngine;
using UnityEngine.InputSystem;
using Beach.Pixel;

namespace Beach
{
    /// <summary>
    /// Nhân vật top-down 3/4: WASD / phím mũi tên để đi, giữ Shift để chạy.
    /// Prefab Assets/Prefabs/Characters/Player.prefab: hình Body chạy bằng Animator (Player.controller: Idle / Walk theo hướng),
    /// tiếng bước + dấu chân là Animation Event "OnFootstep" trong clip Walk. Có bóng dưới chân, bóng dài hắt từ lửa trại.
    /// Vị trí đặt trong scene = chỗ đứng khi mở game.
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        [Header("Tốc độ (px / giây)")]
        public float walkSpeed = 44f;
        public float runSpeed = 76f;
        [Tooltip("Đi được bao nhiêu px thì sang khung bước kế (đi bộ / chạy). Hoạt ảnh tự chạy nhanh chậm theo tốc độ để chân không trượt.")]
        public float walkStride = 6f, runStride = 7f;
        [Tooltip("Sample Rate của clip Walk (khung / giây) – phải khớp clip trong Animation.")]
        public float walkClipFps = 8f;

        [Header("Tham chiếu trong prefab")]
        [SerializeField] Animator animator;
        [SerializeField] SpriteRenderer body;
        [SerializeField] SpriteRenderer blobShadow;
        [SerializeField] SpriteRenderer longShadow;
        [Tooltip("Prefab một dấu chân (pool tạo khi vào game).")]
        [SerializeField] SpriteRenderer footprintPrefab;
        [SerializeField] int footprintCount = 48;
        [Tooltip("Object rỗng 'Footprints' đặt sẵn trong scene – chứa các dấu chân (Instantiate từ prefab vào đây).")]
        [SerializeField] Transform footprintHolder;

        static readonly int HashMoving = Animator.StringToHash("Moving"), HashFaceX = Animator.StringToHash("FaceX"),
                            HashFaceY = Animator.StringToHash("FaceY"), HashWalkRate = Animator.StringToHash("WalkRate");

        Vector2 pos;                     // map pixel (chân nhân vật)
        BeachArt.Facing facing = BeachArt.Facing.Down;
        float moveSpeedNow;              // px/giây thực đi được khung này (cho tốc độ hoạt ảnh)
        Vector2 lastDir = Vector2.down;
        bool selfMoving;                 // tự đi (phím / chạm) – chỉ lúc này mới in dấu chân + tiếng bước
                [SerializeField, Tooltip("Đi liên tục bao nhiêu giây thì thở một lần.")] float breathInterval = 3f;
        float breathT;                   // đã đi liên tục bao lâu kể từ lần thở trước
        // dấu chân
        SpriteRenderer[] prints;
        float[] printAge;
        Vector2[] printPos;
        int nextPrint;
        bool leftFoot;
        const float PrintLife = 14f;

        public Vector2 MapPos => pos;

        /// Khoá di chuyển (khi đang câu cá).
        public bool Locked;
        /// Đang ngồi trên thuyền: không tự đi được; vị trí do Boat đặt.
        public bool InBoat;
        /// Ẩn hình nhân vật (khi đang ngồi chèo – hình ngồi do thuyền vẽ).
        public bool HideBody;
        /// Hướng phím / joystick người chơi đang bấm (map: y xuống), kể cả khi bị khoá.
        public Vector2 InputDir { get; private set; }
        public bool RunHeld { get; private set; }
        /// Độ kéo joystick 0..1 (0,9 trở lên = hết cỡ); -1 nếu đang dùng bàn phím.
        public float AnalogMove { get; private set; } = -1f;

        public void SetPosition(Vector2 p) { pos = p; }

        // ---- đi tự động theo đường (chạm màn hình để đi – xem TapMove) ----
        readonly System.Collections.Generic.List<Vector2> path = new System.Collections.Generic.List<Vector2>();
        int pathIdx;
        float pathStuck;
        /// Đang đi theo đường chạm tới.
        public bool HasPath => pathIdx < path.Count;
        /// Điểm cuối của đường đang đi (chỉ hợp lệ khi HasPath).
        public Vector2 PathEnd => path.Count > 0 ? path[path.Count - 1] : pos;
        /// Phần đường còn phải đi: chỗ đang đứng → các điểm mốc còn lại → đích.
        public void RemainingPath(System.Collections.Generic.List<Vector2> into)
        {
            into.Clear();
            into.Add(pos);
            for (int i = pathIdx; i < path.Count; i++) into.Add(path[i]);
        }
        /// Khung hình vừa đi tới nơi (bằng Time.frameCount) – để TapMove mở NPC / rương / thuyền.
        public int ArrivedFrame { get; private set; } = -1;
        public void SetPath(System.Collections.Generic.List<Vector2> pts)
        {
            path.Clear(); path.AddRange(pts); pathIdx = 0; pathStuck = 0f; repathLeft = 2;
        }
        int repathLeft;
        readonly System.Collections.Generic.List<Vector2> repathBuf = new System.Collections.Generic.List<Vector2>();
        public void ClearPath() { path.Clear(); pathIdx = 0; }

        /// Đi theo kịch bản (bước qua cầu ván lên thuyền…): dời vị trí + quay mặt + nhịp bước chân như khi tự đi.
        public void WalkTo(Vector2 p)
        {
            Vector2 d = p - pos;
            float m = d.magnitude;
            pos = p;
            if (m < 0.001f) return;
            scriptWalk = true;
            if (Mathf.Abs(d.x) > Mathf.Abs(d.y) + 0.01f) facing = d.x > 0 ? BeachArt.Facing.Right : BeachArt.Facing.Left;
            else facing = d.y > 0 ? BeachArt.Facing.Down : BeachArt.Facing.Up;
            moveSpeedNow = m / Mathf.Max(0.0001f, Time.deltaTime);
        }
        bool scriptWalk;
        /// Nếu khác null, hiển thị sprite tư thế này thay cho khung đi/đứng.
        public Sprite PoseOverride;
        public BeachArt.Facing Facing { get => facing; set => facing = value; }
        /// Người chơi có đang bấm phím di chuyển không (kể cả khi bị khoá).
        public bool MoveInput { get; private set; }
        public bool IsWalking { get; private set; }
        public int BodyOrder => body.sortingOrder;
        /// Ép thứ tự vẽ (khi ngồi / đứng trên thuyền: luôn trên thân thuyền).
        [System.NonSerialized] public int? OrderOverride;     // chỉ lúc chạy, không lưu vào scene
        /// Độ lệch chỉ dùng khi VẼ (đứng trên thuyền: nhấp nhô + khớp pixel cùng thân thuyền). Logic, xếp lớp vẫn theo MapPos.
        public Vector2 DrawOffset;

        /// Vào game: đặt chỗ đứng + tạo pool dấu chân từ prefab.
        public void Init(Vector2 start)
        {
            pos = start;
            if (footprintPrefab != null && footprintHolder == null)
                Debug.LogError("[BienDao] PlayerController → Footprint Holder trống (kéo object 'Footprints' trong scene vào ô đó) – tắt dấu chân.");
            prints = new SpriteRenderer[footprintPrefab != null && footprintHolder != null ? footprintCount : 0];
            printAge = new float[prints.Length];
            printPos = new Vector2[prints.Length];
            var holder = footprintHolder;
            for (int i = 0; i < prints.Length; i++)
            {
                prints[i] = Instantiate(footprintPrefab, holder);
                prints[i].sortingOrder = BeachLayout.OrderFootprint;
                prints[i].enabled = false;
                printAge[i] = PrintLife;
            }
            if (animator != null) animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Apply();
        }

        void Update()
        {
            if (prints == null) return;          // chưa Init (BeachGame đang dựng cảnh)
            Vector2 input = Vector2.zero;
            bool run = false;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input.x -= 1;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) input.y -= 1;   // map y hướng xuống
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) input.y += 1;
                run = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            }
            float analog = -1f;
            // joystick ảo (cài đặt "Joystick"): tốc độ tăng dần theo độ kéo, kéo hết cỡ = tốc độ chạy
            Vector2 joy = Beach.UI.VirtualJoystick.Value;
            if (joy.sqrMagnitude > 0.0001f && input.sqrMagnitude < 0.01f)
            {
                input = joy;
                analog = Mathf.Clamp01(joy.magnitude / 0.9f);
                run = analog > 0.99f;
            }
            float dt = Time.deltaTime;
            // bấm phím thì huỷ đường đang đi; ngồi thuyền / bị khoá lâu (đang câu) thì cũng huỷ
            if (input.sqrMagnitude > 0.01f || InBoat) ClearPath();
            bool pathing = false;
            if (HasPath)
            {
                // đi theo đường chạm tới: luôn chạy
                Vector2 to = path[pathIdx] - pos;
                while (to.sqrMagnitude < 1.2f * 1.2f && pathIdx < path.Count - 1) { pathIdx++; to = path[pathIdx] - pos; }
                if (to.sqrMagnitude < 1.2f * 1.2f)
                {
                    pos = path[path.Count - 1];
                    ClearPath();
                    ArrivedFrame = Time.frameCount;
                }
                else
                {
                    input = to;
                    run = true;
                    pathing = true;
                }
            }


            MoveInput = input.sqrMagnitude > 0.01f;
            InputDir = input; RunHeld = run; AnalogMove = analog;
            if (Locked || InBoat) input = Vector2.zero;
            bool moving = input.sqrMagnitude > 0.01f;
            if (moving)
            {
                input.Normalize();
                if (Mathf.Abs(input.x) > Mathf.Abs(input.y) + 0.01f)
                    facing = input.x > 0 ? BeachArt.Facing.Right : BeachArt.Facing.Left;
                else
                    facing = input.y > 0 ? BeachArt.Facing.Down : BeachArt.Facing.Up;

                float speed = analog >= 0f ? Mathf.Lerp(walkSpeed * 0.45f, runSpeed, analog) : run ? runSpeed : walkSpeed;
                Vector2 delta = input * speed * dt;
                if (pathing)
                {
                    // không bước lố qua điểm mốc
                    float left = (path[pathIdx] - pos).magnitude;
                    if (delta.magnitude > left) delta = input * left;
                }
                Vector2 before = pos;
                // đi theo đường: bước thẳng cả hai trục một lần (đúng đoạn đường đã dò) – chỉ khi vướng mới trượt từng trục
                if (!(pathing && TryStep(delta)))
                {
                    TryMove(new Vector2(delta.x, 0));
                    TryMove(new Vector2(0, delta.y));
                }
                float moved = (pos - before).magnitude;
                // đi theo đường mà bị kẹt: tìm đường lại từ chỗ đang đứng (tối đa 2 lần) rồi mới thôi
                if (pathing)
                {
                    pathStuck = moved < 0.05f ? pathStuck + dt : 0f;
                    if (pathStuck > 0.2f)
                    {
                        Vector2 goal = path[path.Count - 1];
                        if (repathLeft > 0 && Beach.UI.WalkGrid.Find(pos, goal, repathBuf))
                        {
                            repathLeft--;
                            path.Clear(); path.AddRange(repathBuf); pathIdx = 0; pathStuck = 0f;
                        }
                        else ClearPath();
                    }
                }

                stepDist = speed > (walkSpeed + runSpeed) * 0.5f ? runStride : walkStride;
                moveSpeedNow = moved / Mathf.Max(0.0001f, dt);
                lastDir = input;
                if (moved < 0.001f) moving = false;
            }
            else if (!scriptWalk) moveSpeedNow = 0f;

            selfMoving = moving;
                        // thở: đi liên tục đủ breathInterval giây thì phát 1 lần, dừng lại thì đếm lại từ đầu
            if (selfMoving)
            {
                breathT += dt;
                if (breathT >= breathInterval) { breathT = 0f; GameAudio.Play(Sfx.Breath); }
            }
            else breathT = 0f;
            Apply(moving || scriptWalk);
            scriptWalk = false;
            UpdatePrints(dt);
        }

        /// Bước cả hai trục cùng lúc (cùng điều kiện đứng được như TryMove). Vướng (vd góc vuông) thì thử lách lệch
        /// ±35° rồi ±70° – vẫn tiến về phía trước, không đứng khựng ở góc.
        bool TryStep(Vector2 d)
        {
            if (StepOk(pos + d)) { pos += d; return true; }
            float m = d.magnitude;
            if (m < 0.0001f) return false;
            float a0 = Mathf.Atan2(d.y, d.x);
            for (int k = 1; k <= 2; k++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float a = a0 + s * k * 35f * Mathf.Deg2Rad;
                    Vector2 n = pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * m;
                    if (StepOk(n)) { pos = n; return true; }
                }
            return false;
        }

        static bool StepOk(Vector2 n) =>
            BeachLayout.Walkable(n.x - 3, n.y) && BeachLayout.Walkable(n.x + 3, n.y) && BeachLayout.Walkable(n.x, n.y - 2);

        void TryMove(Vector2 d)
        {
            Vector2 n = pos + d;
            if (BeachLayout.Walkable(n.x - 3, n.y) && BeachLayout.Walkable(n.x + 3, n.y) && BeachLayout.Walkable(n.x, n.y - 2))
                pos = n;
        }

        float stepDist = 6f;             // px mỗi khung bước đang dùng (đi bộ / chạy)

        void Apply(bool moving = false)
        {
            IsWalking = moving;
            if (animator != null)
            {
                animator.SetBool(HashMoving, moving);
                animator.SetFloat(HashFaceX, facing == BeachArt.Facing.Right ? 1f : facing == BeachArt.Facing.Left ? -1f : 0f);
                animator.SetFloat(HashFaceY, facing == BeachArt.Facing.Up ? 1f : facing == BeachArt.Facing.Down ? -1f : 0f);
                animator.SetFloat(HashWalkRate, moving ? moveSpeedNow / Mathf.Max(0.1f, stepDist) / Mathf.Max(0.1f, walkClipFps) : 1f);
            }
            body.sortingOrder = OrderOverride ?? BeachLayout.Order(pos.y);
            transform.position = BeachLayout.ToWorld(pos + DrawOffset);
            body.enabled = !HideBody;
            blobShadow.enabled = !InBoat;

            // bóng dài hắt ra từ lửa trại
            Vector2 away = pos - Campfire.MapPos;
            float dist = away.magnitude;
            const float reach = 92f;
            if (dist < reach && dist > 2f && !InBoat)
            {
                longShadow.enabled = true;
                Vector2 dirWorld = new Vector2(away.x, -away.y).normalized;
                float ang = Mathf.Atan2(dirWorld.y, dirWorld.x) * Mathf.Rad2Deg - 90f;
                longShadow.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Round(ang / 7.5f) * 7.5f);
                float len = Mathf.Lerp(0.55f, 1.35f, dist / reach);
                longShadow.transform.localScale = new Vector3(1f, len, 1f);
                longShadow.color = new Color(1, 1, 1, Mathf.Clamp01(1f - dist / reach) * 0.9f + 0.1f);
            }
            else longShadow.enabled = false;
        }

        /// Tư thế đặc biệt (câu cá, ném lao…) đè lên hình Animator vừa đặt.
        void LateUpdate()
        {
            if (PoseOverride != null) body.sprite = PoseOverride;
        }

        /// Animation Event trong clip Walk (khung 2 và 4): tiếng bước + dấu chân.
        public void OnFootstep()
        {
            if (selfMoving) Footstep(lastDir);
        }

        void Footstep(Vector2 dir)
        {
            bool dock = BeachLayout.OnDock(pos.x, pos.y) || (Lighthouse.Instance != null && Lighthouse.OnPier(pos.x, pos.y));
            GameAudio.Step(dock ? 1 : Islands.IsIce ? 2 : 0);          // gỗ · tuyết · cát
            if (dock) return;
            if (pos.y > BeachLayout.GrassTop(pos.x) - 2) return;
            Vector2 side = new Vector2(-dir.y, dir.x) * (leftFoot ? -1.5f : 1.5f);
            leftFoot = !leftFoot;
            Vector2 p = pos + side;
            int i = nextPrint;
            nextPrint = (nextPrint + 1) % prints.Length;
            printPos[i] = new Vector2(Mathf.Round(p.x), Mathf.Round(p.y));
            printAge[i] = 0;
            prints[i].transform.position = BeachLayout.ToWorld(printPos[i]);
            prints[i].enabled = true;
        }

        void UpdatePrints(float dt)
        {
            float t = Time.time;
            for (int i = 0; i < prints.Length; i++)
            {
                if (!prints[i].enabled) continue;
                Vector2 p = printPos[i];
                bool washed = p.y < BeachLayout.WaterEdge(p.x, t) + 1f;
                printAge[i] += washed ? dt * 10f : dt;
                if (printAge[i] >= PrintLife) { prints[i].enabled = false; continue; }
                float a = 1f - printAge[i] / PrintLife;
                a = Mathf.Floor(a * 4f + 0.99f) / 4f;   // mờ dần theo nấc cho hợp chất pixel
                prints[i].color = new Color(1, 1, 1, a);
            }
        }
    }
}
