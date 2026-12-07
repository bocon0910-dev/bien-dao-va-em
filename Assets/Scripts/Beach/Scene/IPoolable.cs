namespace Beach
{
    /// <summary>
    /// Vật dùng lại qua PrefabPool: được báo khi lấy ra (OnSpawn) và khi cất vào (OnDespawn) để tự đưa về trạng thái ban đầu.
    /// Nhờ vậy hệ thống gọi pool không cần biết vật đó gồm những gì.
    /// </summary>
    public interface IPoolable
    {
        void OnSpawn();
        void OnDespawn();
    }
}
