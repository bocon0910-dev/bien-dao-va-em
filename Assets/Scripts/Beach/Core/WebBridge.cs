using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Beach
{
    /// <summary>
    /// Cầu nối với trang web (bản WebGL, template BienDaoMobile):
    ///  - Game dựng cảnh xong → NotifyReady() gọi hàm JS (Assets/Plugins/WebGL/BienDaoWeb.jslib) → màn hình loading
    ///    cho nhân vật kéo lên một con cá lớn rồi hiện "Bấm để tiếp tục".
    ///  - Người chơi bấm → trang web gọi SendMessage("WebBridge", "Continue") → BeachGame.Continued = true
    ///    (lời chào của thuyền trưởng mới bắt đầu).
    /// GameObject phải tên đúng "WebBridge" (BeachGame tạo sẵn mỗi khi vào cảnh).
    /// </summary>
    [UnityEngine.Scripting.Preserve]
    public class WebBridge : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void BienDaoGameReady();
        [DllImport("__Internal")] static extern void BienDaoVibrate(int ms);
#endif

        /// Rung điện thoại ngắn (cá giật). Web: Android → navigator.vibrate(ms); iPhone (iOS 18+) → nhịp rung hệ thống
        /// qua công tắc ẩn (≥ 90 ms rung 2 nhịp); máy tính / iOS cũ: bỏ qua.
        /// App Android / iOS: Handheld.Vibrate (một nhịp cố định).
        public static void Vibrate(int ms)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            BienDaoVibrate(ms);
#elif (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }

        /// Báo trang web: game đã dựng xong, có thể tắt màn hình loading.
        public static void NotifyReady()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            BienDaoGameReady();
#endif
        }

        /// Trang web gọi khi người chơi bấm "Bấm để tiếp tục".
        [UnityEngine.Scripting.Preserve]            // gọi theo tên từ trang web (SendMessage) – không để Unity lược bỏ khi build
        public void Continue() => BeachGame.MarkContinued();
    }
}
