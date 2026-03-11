using System.Collections.Generic;
using UnityEngine.Pool;

namespace Utils
{
    /// <summary>
    /// 常用集合对象池（使用Unity内置的CollectionPool）
    /// </summary>
    public static class CollectionPoolUtil
    {
        /// <summary>
        /// 获取List对象
        /// </summary>
        public static List<T> GetList<T>()
        {
            return ListPool<T>.Get();
        }

        /// <summary>
        /// 回收List对象
        /// </summary>
        public static void ReleaseList<T>(List<T> list)
        {
            ListPool<T>.Release(list);
        }

        /// <summary>
        /// 获取HashSet对象
        /// </summary>
        public static HashSet<T> GetHashSet<T>()
        {
            return HashSetPool<T>.Get();
        }

        /// <summary>
        /// 回收HashSet对象
        /// </summary>
        public static void ReleaseHashSet<T>(HashSet<T> hashSet)
        {
            HashSetPool<T>.Release(hashSet);
        }

        /// <summary>
        /// 获取Dictionary对象
        /// </summary>
        public static Dictionary<TKey, TValue> GetDictionary<TKey, TValue>()
        {
            return DictionaryPool<TKey, TValue>.Get();
        }

        /// <summary>
        /// 回收Dictionary对象
        /// </summary>
        public static void ReleaseDictionary<TKey, TValue>(Dictionary<TKey, TValue> dictionary)
        {
            DictionaryPool<TKey, TValue>.Release(dictionary);
        }
    }
}

