using System;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

namespace Beach
{
    /// <summary>
    /// Kho tái sử dụng cho vật sinh ra lúc chơi (cá mập, mũi tên cảnh báo, lao…), bọc UnityEngine.Pool.ObjectPool của Unity.
    ///
    /// Vì sao dùng pool: Instantiate/Destroy liên tục tạo rác cho bộ thu gom bộ nhớ (GC) → giật khung hình, nhất là WebGL / điện thoại.
    /// Pool tạo sẵn vài cái, "giết" = tắt đi cất vào kho, "sinh" = lấy ra bật lên.
    ///
    /// Cách dùng:  pool = new PrefabPool&lt;SharkRig&gt;(prefab, parent, fallback, prewarm: 6);
    ///             var rig = pool.Get();  …  pool.Release(rig);
    /// prefab = bản gốc kéo vào Inspector (Assets/Prefabs/…). fallback chỉ là giàn giáo tạm khi chưa có prefab.
    /// </summary>
    public sealed class PrefabPool<T> where T : Component
    {
        readonly T prefab;
        readonly Transform parent;
        readonly Func<Transform, T> fallback;
        readonly ObjectPool<T> pool;
        readonly string cloneName;

        public PrefabPool(T prefab, Transform parent, Func<Transform, T> fallback = null, int prewarm = 0, int maxSize = 64)
        {
            this.prefab = prefab;
            this.parent = parent;
            this.fallback = fallback;
            cloneName = prefab != null ? prefab.name : typeof(T).Name;
            if (prefab == null && fallback == null)
                throw new ArgumentException("PrefabPool<" + typeof(T).Name + ">: cần prefab hoặc fallback.");
            pool = new ObjectPool<T>(Create, OnGet, OnRelease, OnDestroyItem,
                                     collectionCheck: Application.isEditor,      // Editor: báo lỗi nếu cất cùng một vật hai lần
                                     defaultCapacity: Mathf.Max(1, prewarm), maxSize: maxSize);
            Prewarm(prewarm);
        }

        /// true nếu đang dùng prefab thật (false = giàn giáo vẽ bằng code).
        public bool UsesPrefab => prefab != null;
        public int CountActive => pool.CountActive;

        public T Get() => pool.Get();

        public void Release(T item)
        {
            if (item != null) pool.Release(item);
        }

        /// Tạo sẵn n vật rồi cất vào kho (gọi lúc tải màn → không giật khi bầy cá mập kéo tới).
        public void Prewarm(int n)
        {
            if (n <= 0) return;
            var tmp = new T[n];
            for (int i = 0; i < n; i++) tmp[i] = pool.Get();
            for (int i = 0; i < n; i++) pool.Release(tmp[i]);
        }

        T Create()
        {
            T item = prefab != null ? Object.Instantiate(prefab, parent, false) : fallback(parent);
            item.name = cloneName;                                  // bỏ đuôi "(Clone)" cho Hierarchy gọn
            item.gameObject.SetActive(false);
            return item;
        }

        static void OnGet(T item)
        {
            if (item is IPoolable p) p.OnSpawn();
            else if (item is Renderer r) r.enabled = false;         // vật đơn (1 SpriteRenderer): hệ thống tự bật khi cần
            item.gameObject.SetActive(true);
        }

        static void OnRelease(T item)
        {
            if (item is IPoolable p) p.OnDespawn();
            item.gameObject.SetActive(false);
        }

        static void OnDestroyItem(T item)
        {
            if (item != null) Object.Destroy(item.gameObject);
        }
    }
}
