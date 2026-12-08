using UnityEngine;
using UnityEngine.InputSystem;
using Beach.Fishing;

namespace Beach.UI
{
    /// <summary>
    /// Thành tựu + kim cương:
    ///  - Nút cúp ngay TRÊN nút balo (cột phải); chấm đỏ khi có thưởng chờ nhận.
    ///  - Ô kim cương ngay DƯỚI ô xu (góc trên trái).
    ///  - Bảng "Thành tựu": 3 dòng (Nhà sưu tầm / Bậc thầy câu cá / Thợ săn thủy quái), mỗi dòng: bậc hiện tại,
    ///    thanh tiến độ, nút "Nhận +N kim cương" (sáng khi đủ mốc). Nhận xong mở bậc kế tiếp.
    /// Bảng đang mở: chặn input các hệ thống khác qua ConfirmDialog.ExternalModal.
    /// </summary>
    [DefaultExecutionOrder(-85)]
    public class AchievementUI : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        static AchievementUI instance;

        [Header("File dữ liệu (Assets/Data/AchievementDatabase.asset)")]
        [Tooltip("Định nghĩa thành tựu: tên, đơn vị, mốc, thưởng từng bậc.")]
        [SerializeField] Beach.Data.AchievementDatabase achievementData;
        public Beach.Data.AchievementDatabase AchievementDb => achievementData;
        /// Mở bảng (nút cúp / xem thử) nếu lúc này được phép.
        public static void RequestOpen() { if (instance != null) instance.TryOpen(); }

        PlayerController player;
        Camera cam;
        AchievementView view;      // nút cúp / ô kim cương / bảng trên Canvas (UI/View/Achievements)
        int drawnDiamonds = -1, drawnPanel = -1;

        public void Build(PlayerController p, Camera camera, Material unlit)
        {
            player = p; cam = camera;
            IsOpen = false;
            instance = this;
            view = AchievementView.Instance;
            if (view == null)
            {
                Debug.LogError("[BienDao] Thiếu AchievementView: kéo prefab Assets/Prefabs/Shared/UI.prefab (UI/View/Achievements) vào scene. Thành tựu bị tắt.");
                enabled = false;
                return;
            }
            view.panel.Hide();
            view.TrophyClicked = TryOpen;
            view.CloseClicked = Close;
            view.ClaimClicked = Claim;
        }

        void OnDestroy()
        {
            if (IsOpen) ConfirmDialog.ExternalModal = false;
            IsOpen = false;
            if (instance == this) instance = null;
            if (view != null) { view.TrophyClicked = null; view.CloseClicked = null; view.ClaimClicked = null; }
        }

        static bool Blocked => FishingController.Busy || OthersOpen || Islands.Travelling || !BeachGame.Continued;

        void TryOpen() { if (!IsOpen && !Blocked) Open(); }

        static bool OthersOpen => InventoryUI.IsOpen || ShopUI.IsOpen || UpgradeUI.IsOpen || BoatShopUI.IsOpen || FerryUI.IsOpen
                                  || ConfirmDialog.IsOpen || AlbumUI.IsOpen || SettingsUI.IsOpen || AquariumUI.EditOpen;

        void Update()
        {
            if (cam == null) return;
            var kb = Keyboard.current;
            if (!IsOpen)
            {
                if (kb != null && kb.tKey.wasPressedThisFrame) TryOpen();
            }
            else
            {
                UiKit.Consume();                                        // bảng đang mở: mọi cú chạm thuộc về bảng
                if (kb != null && kb.escapeKey.wasPressedThisFrame) Close();
            }
            UpdateView();
        }

        void Open()
        {
            if (!IsOpen) GameAudio.Play(Sfx.UiOpen);
            IsOpen = true;
            drawnPanel = -1;
            ConfirmDialog.ExternalModal = true;
            RefreshView();
            view.panel.Show();
            UiKit.Consume();
        }

        void Close()
        {
            if (IsOpen) GameAudio.Play(Sfx.UiClose);
            IsOpen = false;
            ConfirmDialog.ExternalModal = false;
            view.panel.Hide();
        }

        // =====================================================================
        //  BẢN CANVAS (AchievementView)
        // =====================================================================
        void UpdateView()
        {
            view.SetAlert(Achievements.AnyClaimable);
            view.SetTrophyBusy((FishingController.Busy || OthersOpen) && !IsOpen);
            if (Progress.Diamonds != drawnDiamonds)
            {
                view.SetDiamonds(InventoryArt.Money(Progress.Diamonds));
                drawnDiamonds = Progress.Diamonds;
            }
            if (IsOpen && Progress.Version != drawnPanel) RefreshView();
        }

        /// Nạp nội dung 3 dòng thành tựu vào bảng Canvas.
        void RefreshView()
        {
            drawnPanel = Progress.Version;
            for (int i = 0; i < Achievements.Tracks; i++)
            {
                bool done = Achievements.Finished(i), can = Achievements.CanClaim(i);
                int val = Achievements.Value(i), target = Achievements.Target(i);
                string title = done ? Achievements.Name(i) + " IV" : Achievements.Title(i);
                string prog = done ? "Hoàn thành!" : Mathf.Min(val, target) + "/" + target + " " + Achievements.Unit(i);
                view.SetRow(i, title, done, can, Mathf.Clamp01(val / (float)target), prog, "Nhận " + Achievements.Reward(i));
            }
        }

        void Claim(int i)
        {
            if (!IsOpen) return;
            string name = Achievements.Title(i);
            int got = Achievements.Claim(i);
            if (got > 0) view.ShowToast("+" + got + " kim cương · " + name, true);
            else if (!Achievements.Finished(i)) view.ShowToast("Chưa đủ mốc!", false);
            RefreshView();
        }
    }
}
