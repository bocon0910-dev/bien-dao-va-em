using UnityEditor;

namespace Beach.EditorTools
{
    /// <summary>
    /// Khi sửa code lúc đang Play: đợi bấm Stop rồi mới biên dịch lại
    /// (mặc định Unity nạp lại code ngay giữa trận → mọi tham chiếu mất, lỗi tràn, có thể treo).
    /// Tương đương Edit ▸ Preferences ▸ General ▸ Script Changes While Playing = "Recompile After Finished Playing".
    /// </summary>
    [InitializeOnLoad]
    static class BeachEditorSetup
    {
        const string Key = "ScriptCompilationDuringPlay";
        const int RecompileAfterFinishedPlaying = 1;

        static BeachEditorSetup()
        {
            if (EditorPrefs.GetInt(Key, 0) != RecompileAfterFinishedPlaying)
                EditorPrefs.SetInt(Key, RecompileAfterFinishedPlaying);
        }
    }
}
