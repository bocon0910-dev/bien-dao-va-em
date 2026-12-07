using System.Collections.Generic;
using Beach.Fishing;

namespace Beach.UI
{
    /// Cá trong balo. Sức chứa phụ thuộc cấp balo (Progress.Bag).
    public static class Backpack
    {
        static readonly List<Catch> fish = new List<Catch>();

        public static IReadOnlyList<Catch> Fish => fish;
        public static int Capacity => Progress.Bag.Capacity;
        public static bool IsFull => fish.Count >= Capacity;

        public static bool Add(Catch c)
        {
            if (IsFull) return false;
            fish.Add(c);
            Progress.Changed();
            return true;
        }

        public static void RemoveAt(int i)
        {
            if (i < 0 || i >= fish.Count) return;
            fish.RemoveAt(i);
            Progress.Changed();
        }

        /// Xoá nhiều con cùng lúc (chỉ số theo danh sách hiện tại).
        public static void RemoveMany(ICollection<int> indices)
        {
            var sorted = new List<int>(indices);
            sorted.Sort();
            for (int k = sorted.Count - 1; k >= 0; k--)
                if (sorted[k] >= 0 && sorted[k] < fish.Count) fish.RemoveAt(sorted[k]);
            Progress.Changed();
        }

        internal static void Clear() => fish.Clear();

        /// Mất hết cá (vỡ thuyền).
        public static int LoseAll()
        {
            int n = fish.Count;
            fish.Clear();
            Progress.Changed();
            return n;
        }
    }
}
