using UnityEngine;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach
{
    /// Các tư thế câu cá của nhân vật (dùng chung bảng màu với BeachArt.Character).
    public static partial class BeachArt
    {
        public enum Pose { Hold = 0, Windup = 1, Pull1 = 2, Pull2 = 3, Lift1 = 4, Lift2 = 5 }

#if UNITY_EDITOR
        static readonly Color32 MOUTH = C(150, 48, 60);

        /// poses[facing, pose]. Lift1/Lift2 luôn quay mặt về phía người chơi (tư thế khoe cá).
        public static Sprite[,] FishingPoses()
        {
            var r = new Sprite[4, 6];
            for (int d = 0; d < 4; d++)
                for (int p = 0; p < 6; p++)
                {
                    var c = new PixelCanvas(16, 25);
                    var f = (Facing)d;
                    var pose = (Pose)p;
                    bool lift = pose >= Pose.Lift1;
                    if (lift || f == Facing.Down) PoseFront(c, pose, false);
                    else if (f == Facing.Up) PoseFront(c, pose, true);
                    else PoseSide(c, pose);
                    if (f == Facing.Left && !lift) c.MirrorX();
                    c.Outline(InkDark);
                    r[d, p] = c.ToSprite(8, 23);
                }
            return r;
        }
#endif

        /// Vị trí tay cầm cần và ngọn cần (map pixel, so với chân nhân vật, y hướng xuống).
        public static void RodGeometry(Facing f, Pose p, out Vector2 hand, out Vector2 tip)
        {
            Facing g = f == Facing.Left ? Facing.Right : f;
            hand = Vector2.zero; tip = new Vector2(0, -20);
            if (g == Facing.Right)
            {
                switch (p)
                {
                    case Pose.Hold: hand = new Vector2(3, -9); tip = new Vector2(17, -21); break;
                    case Pose.Windup: hand = new Vector2(-4, -16); tip = new Vector2(-12, -26); break;
                    case Pose.Pull1: hand = new Vector2(3, -10); tip = new Vector2(9, -27); break;
                    case Pose.Pull2: hand = new Vector2(4, -12); tip = new Vector2(4, -29); break;
                }
            }
            else if (g == Facing.Up)
            {
                switch (p)
                {
                    case Pose.Hold: hand = new Vector2(0, -8); tip = new Vector2(2, -31); break;
                    case Pose.Windup: hand = new Vector2(5, -19); tip = new Vector2(9, -30); break;
                    case Pose.Pull1: hand = new Vector2(0, -9); tip = new Vector2(-2, -30); break;
                    case Pose.Pull2: hand = new Vector2(0, -10); tip = new Vector2(-4, -28); break;
                }
            }
            else
            {
                switch (p)
                {
                    case Pose.Windup: hand = new Vector2(1, -9); tip = new Vector2(7, -25); break;
                    case Pose.Pull1: hand = new Vector2(1, -9); tip = new Vector2(11, -15); break;
                    case Pose.Pull2: hand = new Vector2(1, -9); tip = new Vector2(8, -21); break;
                    default: hand = new Vector2(1, -8); tip = new Vector2(11, -1); break;   // quay mặt xuống: cần chĩa về phía người xem
                }
            }
            if (f == Facing.Left)
            {
                hand = new Vector2(-hand.x - 1, hand.y);
                tip = new Vector2(-tip.x - 1, tip.y);
            }
        }

        /// Độ cao của tay khi giơ cá lên (map pixel so với chân).
        public static int LiftHandY(Pose p) => p == Pose.Lift2 ? -20 : -19;

#if UNITY_EDITOR
        // ------------------------------------------------------------------
        static void PoseFront(PixelCanvas c, Pose pose, bool back)
        {
            bool lift = pose >= Pose.Lift1;
            bool pull = pose == Pose.Pull1 || pose == Pose.Pull2;
            int y0 = pose == Pose.Lift2 ? 3 : (pull && back ? 5 : 4);
            int boot = pose == Pose.Lift2 ? 20 : 21;
            int legTop = y0 + 15;

            if (pull && back) { Leg(c, 4, legTop, 21); Leg(c, 10, legTop, 21); }   // đứng tấn
            else { Leg(c, 5, legTop, boot); Leg(c, 9, legTop, boot); }

            FrontCoat(c, y0, back);

            if (lift)
            {
                ArmUp(c, 2, y0, true);
                ArmUp(c, 12, y0, false);
            }
            else if (back)
            {
                if (pose == Pose.Hold)
                {
                    c.Rect(3, y0 + 9, 2, 2, COAT); c.Rect(4, y0 + 11, 2, 1, COAT_SH);
                    c.Rect(11, y0 + 9, 2, 2, COAT); c.Rect(10, y0 + 11, 2, 1, COAT_SH);
                }
                else if (pull)
                {
                    int ay = pose == Pose.Pull2 ? y0 + 7 : y0 + 8;
                    c.Rect(2, ay, 2, 3, COAT); c.Set(2, ay + 1, COAT_SH);
                    c.Rect(12, ay, 2, 3, COAT); c.Set(13, ay + 1, COAT_SH);
                }
            }
            else
            {
                c.Rect(3, y0 + 9, 2, 3, COAT); c.Rect(11, y0 + 9, 2, 3, COAT);
                c.Rect(5, y0 + 12, 2, 1, SKIN); c.Rect(9, y0 + 12, 2, 1, SKIN);
            }

            FrontHead(c, y0, back, lift);

            if (back && pose == Pose.Windup)
            {
                // hai tay giơ thẳng qua đầu, nhìn từ sau lưng
                ArmUp(c, 2, y0, true);
                ArmUp(c, 12, y0, false);
            }
        }

        static void FrontCoat(PixelCanvas c, int y0, bool back)
        {
            c.Rect(4, y0 + 9, 8, 6, COAT);
            c.Rect(10, y0 + 9, 2, 6, COAT_SH);
            c.Rect(4, y0 + 14, 8, 1, COAT_SH);
            if (!back)
            {
                c.Rect(5, y0 + 10, 1, 3, COAT_HI);
                c.Rect(6, y0 + 9, 4, 1, COAT_HI);
                c.Rect(7, y0 + 10, 1, 4, COAT_SH);
                c.Set(8, y0 + 11, COAT_HI);
            }
            else
            {
                c.Rect(5, y0 + 9, 6, 2, COAT_SH);
                c.Rect(5, y0 + 9, 6, 1, COAT_HI);
                c.Rect(7, y0 + 11, 2, 3, COAT_SH);
            }
        }

        static void FrontHead(PixelCanvas c, int y0, bool back, bool happy)
        {
            Hat(c, y0, 4, 8);
            if (back)
            {
                c.Rect(4, y0 + 5, 8, 3, HAIR);
                c.Rect(5, y0 + 8, 6, 1, HAIR);
                c.Set(6, y0 + 6, HAIR_HI); c.Set(9, y0 + 5, HAIR_HI);
                c.Rect(6, y0 + 8, 4, 1, SKIN_SH);
                return;
            }
            c.Rect(4, y0 + 5, 8, 3, SKIN);
            c.Rect(5, y0 + 8, 6, 1, SKIN_SH);
            c.Set(4, y0 + 5, HAIR); c.Set(11, y0 + 5, HAIR);
            c.Rect(5, y0 + 5, 2, 1, HAIR); c.Set(9, y0 + 5, HAIR);
            c.Set(6, y0 + 6, EYE); c.Set(6, y0 + 7, EYE);
            c.Set(9, y0 + 6, EYE); c.Set(9, y0 + 7, EYE);
            c.Set(5, y0 + 7, BLUSH); c.Set(10, y0 + 7, BLUSH);
            if (happy)
            {
                // miệng cười há to + mắt long lanh
                c.Set(6, y0 + 6, C(250, 250, 255));
                c.Set(9, y0 + 6, C(250, 250, 255));
                c.Rect(7, y0 + 8, 2, 1, MOUTH);
                c.Set(6, y0 + 8, Mul(SKIN_SH, 0.9f)); c.Set(9, y0 + 8, Mul(SKIN_SH, 0.9f));
            }
        }

        static void ArmUp(PixelCanvas c, int x, int y0, bool left)
        {
            c.Rect(x, y0 + 2, 2, 8, COAT);
            for (int y = y0 + 3; y <= y0 + 8; y++) c.Set(left ? x : x + 1, y, COAT_SH);
            c.Set(left ? x + 1 : x, y0 + 2, COAT_HI);
            c.Set(left ? x + 2 : x - 1, y0 + 9, COAT);
            c.Rect(x, y0, 2, 2, SKIN);
            c.Set(left ? x : x + 1, y0 + 1, SKIN_SH);
        }

        static void PoseSide(PixelCanvas c, Pose pose)
        {
            bool pull = pose == Pose.Pull1 || pose == Pose.Pull2;
            int y0 = 4;
            int hdx = pose == Pose.Windup || pull ? -1 : 0;
            int legTop = y0 + 15;

            if (pull)
            {
                SideLeg(c, legTop, -1, PANTS_SH);
                SideLeg(c, legTop, +1, PANTS);
            }
            else
            {
                for (int y = legTop; y < 21; y++) { c.Set(7, y, PANTS); c.Set(8, y, PANTS_SH); }
                c.Rect(7, 21, 3, 1, BOOT);
            }

            c.Rect(5, y0 + 9, 6, 6, COAT);
            c.Rect(5, y0 + 9, 1, 6, COAT_SH);
            c.Rect(5, y0 + 14, 6, 1, COAT_SH);
            c.Rect(10, y0 + 10, 1, 3, COAT_HI);
            c.Rect(5, y0 + 9, 3, 1, COAT_SH);

            switch (pose)
            {
                case Pose.Hold:
                    c.Rect(7, y0 + 10, 3, 2, COAT); c.Set(7, y0 + 11, COAT_SH); c.Set(8, y0 + 10, COAT_HI);
                    c.Rect(10, y0 + 10, 2, 2, SKIN); c.Set(11, y0 + 11, SKIN_SH);
                    break;
                case Pose.Pull1:
                    c.Rect(7, y0 + 9, 3, 2, COAT); c.Set(7, y0 + 10, COAT_SH); c.Set(9, y0 + 9, COAT_HI);
                    c.Rect(10, y0 + 9, 2, 2, SKIN); c.Set(11, y0 + 10, SKIN_SH);
                    break;
                case Pose.Pull2:
                    c.Rect(7, y0 + 9, 2, 2, COAT); c.Rect(9, y0 + 8, 2, 2, COAT); c.Set(7, y0 + 10, COAT_SH);
                    c.Rect(11, y0 + 7, 2, 2, SKIN); c.Set(12, y0 + 8, SKIN_SH);
                    break;
            }

            // đầu (ngả ra sau khi vung / kéo)
            Hat(c, y0, 5 + hdx, 7);
            c.Rect(5 + hdx, y0 + 5, 3, 3, HAIR);
            c.Rect(8 + hdx, y0 + 5, 3, 3, SKIN);
            c.Rect(6 + hdx, y0 + 8, 4, 1, SKIN_SH);
            c.Set(11 + hdx, y0 + 6, SKIN);
            c.Set(9 + hdx, y0 + 6, EYE);
            c.Set(9 + hdx, y0 + 7, pull ? SKIN : EYE);   // nheo mắt khi gồng kéo
            c.Set(10 + hdx, y0 + 7, BLUSH);
            c.Set(7 + hdx, y0 + 6, SKIN_SH);
            c.Set(5 + hdx, y0 + 6, HAIR_HI);

            if (pose == Pose.Windup)
            {
                c.Rect(6, y0 + 7, 2, 3, COAT); c.Set(6, y0 + 8, COAT_SH);
                c.Rect(5, y0 + 5, 2, 2, COAT); c.Set(6, y0 + 5, COAT_HI);
                c.Rect(4, y0 + 3, 2, 2, SKIN); c.Set(4, y0 + 4, SKIN_SH);
            }
        }
#endif
    }
}
