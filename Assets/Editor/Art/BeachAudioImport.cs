using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Luật nhập âm thanh của game (Resources/Audio/…):
///  - Music/* và tiếng nền lặp (amb_*, motor_loop): nén Vorbis, giữ NÉN trong bộ nhớ (bài nhạc 5 phút giải nén ≈ 100 MB – điện thoại
///    sẽ văng), nhạc tải nền (không chặn lúc vào game).
///  - Hiệu ứng ngắn: giải nén sẵn khi tải (phát tức thì, không trễ), ép mono.
/// WebGL tự đổi sang AAC; các vòng lặp được GameAudio nối chéo thủ công nên không lo hở tiếng ở chỗ lặp.
/// </summary>
public class BeachAudioImport : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        string p = assetPath.Replace('\\', '/');
        if (!p.Contains("/Resources/Audio/")) return;
        var ai = (AudioImporter)assetImporter;
        string file = Path.GetFileNameWithoutExtension(p);
        bool music = p.Contains("/Audio/Music/");
        bool loop = file.StartsWith("amb_") || file == "motor_loop";

        var s = ai.defaultSampleSettings;
        s.compressionFormat = AudioCompressionFormat.Vorbis;
        s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
        if (music)
        {
            s.loadType = AudioClipLoadType.CompressedInMemory;
            s.quality = 0.5f;
            s.preloadAudioData = false;
        }
        else if (loop)
        {
            s.loadType = AudioClipLoadType.CompressedInMemory;
            s.quality = 0.6f;
            s.preloadAudioData = true;
        }
        else
        {
            s.loadType = AudioClipLoadType.DecompressOnLoad;
            s.quality = 0.7f;
            s.preloadAudioData = true;
        }
        ai.defaultSampleSettings = s;
        ai.forceToMono = !music && !loop;
        ai.loadInBackground = music;
    }
}
