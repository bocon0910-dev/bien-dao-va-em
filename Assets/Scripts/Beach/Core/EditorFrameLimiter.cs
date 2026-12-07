#if UNITY_EDITOR
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using Unity.Profiling;
using UnityEngine;

namespace Beach
{
    /// <summary>
    /// Chỉ dùng trong Unity Editor: khoá số khung hình / giây khi Play.
    /// Editor thường bỏ qua Application.targetFrameRate và chạy hết tốc lực (hàng trăm FPS),
    /// làm máy tính nóng và quạt kêu to. Bản build trên điện thoại không cần (và không có) script này.
    /// Đồng thời ghi FPS + thời gian từng phần (game / editor / script) vào Temp/beach_perf.txt.
    /// </summary>
    [DefaultExecutionOrder(10000)]
    public class EditorFrameLimiter : MonoBehaviour
    {
        public int fps = 60;

        // NonSerialized: khi Unity nạp lại code giữa lúc Play, đồng hồ chạy lại từ 0
        // nhưng các giá trị cũ không được khôi phục → tránh treo vì chờ tới mốc thời gian cũ.
        [System.NonSerialized] Stopwatch clock = Stopwatch.StartNew();
        [System.NonSerialized] double next, statStart, waitedMs;
        [System.NonSerialized] int frames;

        static readonly string[] Markers =
        {
            "PlayerLoop", "EditorLoop",
            "Update.ScriptRunBehaviourUpdate", "PreLateUpdate.ScriptRunBehaviourLateUpdate",
        };
        ProfilerRecorder[] recs;
        double[] sums;

#if UNITY_EDITOR_WIN
        // Mặc định Windows chỉ ngủ theo nấc ~15.6 ms → Sleep(1) có thể ngủ quá cả một khung hình (16.7 ms)
        // làm FPS chập chờn. Xin độ phân giải 1 ms trong lúc Play.
        [System.Runtime.InteropServices.DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms);
        [System.Runtime.InteropServices.DllImport("winmm.dll")] static extern uint timeEndPeriod(uint ms);
        [System.NonSerialized] bool hiRes;
#endif

        void OnEnable()
        {
#if UNITY_EDITOR_WIN
            try { hiRes = timeBeginPeriod(1) == 0; } catch { hiRes = false; }
#endif
            recs = new ProfilerRecorder[Markers.Length];
            sums = new double[Markers.Length];
            for (int i = 0; i < Markers.Length; i++)
                recs[i] = ProfilerRecorder.StartNew(ProfilerCategory.Internal, Markers[i]);
        }

        void OnDisable()
        {
#if UNITY_EDITOR_WIN
            if (hiRes) { try { timeEndPeriod(1); } catch { } hiRes = false; }
#endif
            if (recs == null) return;
            foreach (var r in recs) r.Dispose();
        }

        void LateUpdate()
        {
            double now = clock.Elapsed.TotalSeconds;
            if (fps > 0)
            {
                double step = 1.0 / fps;
                // bắt đầu / bị tụt lại quá xa / mốc chờ vô lý (đồng hồ bị đặt lại) thì đặt lại nhịp
                if (next <= 0 || now - next > 0.25 || next - now > 0.5) next = now;
                next += step;
                double t0 = clock.Elapsed.TotalSeconds;
                // ngủ phần lớn thời gian chờ, phần lẻ cuối cùng thì chờ bận cho chính xác
                while (next - clock.Elapsed.TotalSeconds > 0.002) Thread.Sleep(1);
                while (clock.Elapsed.TotalSeconds < next) { }
                waitedMs += (clock.Elapsed.TotalSeconds - t0) * 1000.0;
            }

            frames++;
            for (int i = 0; i < recs.Length; i++)
                if (recs[i].Valid) sums[i] += recs[i].LastValue / 1e6;   // ns → ms (khung hình trước)

            now = clock.Elapsed.TotalSeconds;
            if (now - statStart >= 2.0)
            {
                var sb = new StringBuilder();
                sb.AppendLine("fps " + (frames / (now - statStart)).ToString("0.0"));
                sb.AppendLine("cho_doi_ms " + (waitedMs / frames).ToString("0.00"));
                for (int i = 0; i < recs.Length; i++)
                    sb.AppendLine(Markers[i] + " " + (recs[i].Valid ? (sums[i] / frames).ToString("0.000") : "n/a"));
                try { File.WriteAllText("Temp/beach_perf.txt", sb.ToString()); } catch { }
                frames = 0;
                waitedMs = 0;
                for (int i = 0; i < sums.Length; i++) sums[i] = 0;
                statStart = now;
            }
        }
    }
}
#endif
