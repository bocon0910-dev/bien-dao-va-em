using UnityEngine;
using Beach.UI;

namespace Beach
{
    /// <summary>
    /// Giao diện khi ra khơi:
    ///  - Thanh máu thuyền + vùng biển + số mét cách bờ: nằm trên cùng, giữa ô tiền và nút cài đặt (chừa chỗ cho thẻ nhiệm vụ và tầm nhìn).
    ///  - Bảng tên vùng biển hiện ra mỗi khi đi sang vùng mới.
    ///  - Lớp tối dần toàn màn hình (khi vỡ thuyền) + dòng thông báo lớn.
    /// </summary>
    public class SeaHud : MonoBehaviour
    {
        public static SeaHud Instance { get; private set; }
        /// Bảng tên vùng biển đang hiện (thẻ nhiệm vụ né ra).
        public static bool BannerShown { get; private set; }

        public const int BarW = 104, BarH = 24, HpW = 80, BannerW = 156, BannerH = 34;
        Camera cam;
        SeaHudView view;                    // giao diện Canvas nằm trong UI.prefab (bắt buộc)
        int lastHp = -1, lastMeters = -1, lastZone = -1, lastMax = -1;
        float bannerT = 99f, messageT = 99f, messageDur, barT;
        float fadeTarget, fadeValue, fadeSpeed = 1f;

        public float FadeValue => fadeValue;

        public void Build(Camera camera, Material unlit)
        {
            Instance = this;
            cam = camera;
            view = SeaHudView.Instance;
            if (view == null)
            {
                Debug.LogError("[BienDao] Không thấy SeaHudView trong UI.prefab (Canvas giao diện ra khơi) – thanh máu thuyền / bảng vùng biển / thông báo bị tắt.");
                enabled = false;
                return;
            }
            view.HideAll();
            if (Islands.Arriving) { fadeValue = fadeTarget = 1f; FadeTo(0f, 1.1f); }   // vừa đi phà tới: sáng dần
        }

        /// Làm tối dần (target 1) hoặc sáng lại (target 0) trong khoảng seconds.
        public void FadeTo(float target, float seconds)
        {
            fadeTarget = target;
            fadeSpeed = 1f / Mathf.Max(0.05f, seconds);
        }

        public void ShowMessage(string line1, string line2, Color32 col, float seconds)
        {
            if (view != null) view.SetMessage(line1, line2, col);
            messageT = 0f;
            messageDur = seconds;
        }

        void ShowZoneBanner(int zone, int meters)
        {
            bool sh = SeaZones.HasSharks(zone);
            view.SetBanner(SeaZones.Names[zone], sh ? "Cách bờ " + meters + " m · " + (Islands.IsIce ? "Có thú dữ!" : "Có cá mập!") : "Cách bờ " + meters + " m", sh);
            bannerT = 0f;
        }

        void Update()
        {
            var boat = Boat.Instance;
            bool sailing = boat != null && boat.Sailing && !InventoryUI.IsOpen;

            // ---- thanh máu + khoảng cách ----
            view.SetBarVisible(sailing);
            if (boat != null && boat.InBoat)
            {
                int hp = Mathf.CeilToInt(boat.HP), max = Mathf.RoundToInt(boat.MaxHP);
                int meters = Mathf.RoundToInt(SeaZones.Distance(boat.Pos.y));
                int zone = SeaZones.ZoneAt(boat.Pos.y);
                barT += Time.deltaTime;
                bool important = hp != lastHp || zone != lastZone || max != lastMax;
                if (important || (meters != lastMeters && barT >= 0.125f))
                {
                    DrawBar(hp, max, zone, meters);
                    barT = 0f;
                    if (zone != lastZone && lastZone >= 0 && boat.Sailing) ShowZoneBanner(zone, meters);
                    lastHp = hp; lastMeters = meters; lastZone = zone; lastMax = max;
                }
            }
            else lastZone = -1;
            // ---- bảng tên vùng ----
            bannerT += Time.deltaTime;
            bool bannerOn = bannerT < 2.8f && sailing;
            BannerShown = bannerOn;
            float bva = bannerT > 2.3f ? 1f - (bannerT - 2.3f) / 0.5f : 1f;
            view.PlaceBanner(bannerOn, bannerT, bva);

            // ---- màn hình tối dần ----
            fadeValue = Mathf.MoveTowards(fadeValue, fadeTarget, fadeSpeed * Time.deltaTime);
            view.SetFade(fadeValue);

            // ---- thông báo lớn ----
            messageT += Time.deltaTime;
            bool msgOn = messageT < messageDur;
            float mva = messageT > messageDur - 0.5f ? (messageDur - messageT) / 0.5f : Mathf.Clamp01(messageT / 0.3f);
            view.SetMessageAlpha(msgOn, mva);
        }

        void DrawBar(int hp, int max, int zone, int meters)
        {
            view.SetBar(hp, max, SeaZones.Names[zone], SeaZones.HasSharks(zone), meters);
        }
    }
}
