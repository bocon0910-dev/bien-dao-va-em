using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Beach
{
    /// <summary>
    /// Chạy hiệu ứng chuyển đảo: tối màn hình → lưu đảo mới → nạp scene của đảo đó.
    /// Do Islands.TravelTo tạo lúc chạy (vật tạm "IslandTravel"), tự mất khi cảnh nạp lại – không đặt vào scene.
    /// </summary>
    public class IslandTravel : MonoBehaviour
    {
        [Tooltip("Thời gian màn hình tối dần (giây).")]
        public float fadeTime = 0.7f;
        [Tooltip("Chờ bao lâu (giây) rồi mới nạp lại cảnh – nên lớn hơn fadeTime một chút.")]
        public float loadDelay = 0.8f;

        public void Begin(IslandId target) => StartCoroutine(Run(target));

        IEnumerator Run(IslandId target)
        {
            if (SeaHud.Instance != null) SeaHud.Instance.FadeTo(1f, fadeTime);
            yield return new WaitForSeconds(loadDelay);
            Progress.SetIsland(target);
            Islands.Current = target;
            Islands.Arriving = true;
            // mỗi đảo một scene; đảo chưa có scene riêng thì nạp lại scene đang mở (BeachGame tự dựng đảo bằng code)
            if (Islands.HasScene(target)) SceneManager.LoadScene(Islands.SceneOf(target));
            else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
