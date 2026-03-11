using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace Utils
{
    /// <summary>
    /// 对象池管理器（管理多个不同类型的对象池）
    /// </summary>
    public class ObjectPoolManager : MonoSingleton<ObjectPoolManager>
    {
        private const int MAX_SIZE = 2500;

        /// <summary>
        /// 所有对象池的集合（使用 IDisposable 接口统一管理）
        /// </summary>
        private Dictionary<Type, IDisposable> m_pools = new Dictionary<Type, IDisposable>();

        /// <summary>
        /// 获取或创建指定类型的对象池
        /// </summary>
        public ObjectPool<T> GetOrCreatePool<T>(
            Func<T> createFunc,
            Action<T> onGet = null,
            Action<T> onRelease = null,
            Action<T> onDestroy = null,
            bool collectionCheck = true,
            int defaultCapacity = 10,
            int maxSize = MAX_SIZE) where T : class
        {
            Type type = typeof(T);

            if (m_pools.TryGetValue(type, out IDisposable disposable))
            {
                return disposable as ObjectPool<T>;
            }

            var newPool = new ObjectPool<T>(
                createFunc: createFunc,
                actionOnGet: onGet,
                actionOnRelease: onRelease,
                actionOnDestroy: onDestroy,
                collectionCheck: collectionCheck,
                defaultCapacity: defaultCapacity,
                maxSize: maxSize);

            m_pools[type] = newPool;
            return newPool;
        }

        /// <summary>
        /// 获取指定类型的对象池
        /// </summary>
        public ObjectPool<T> GetPool<T>() where T : class
        {
            Type type = typeof(T);

            if (m_pools.TryGetValue(type, out IDisposable disposable))
            {
                return disposable as ObjectPool<T>;
            }

            Debug.LogWarning($"对象池不存在: {type.Name}");
            return null;
        }

        /// <summary>
        /// 移除指定类型的对象池
        /// </summary>
        public void RemovePool<T>() where T : class
        {
            Type type = typeof(T);

            if (m_pools.TryGetValue(type, out IDisposable disposable))
            {
                // 如果池支持 Clear，先清理再释放
                if (disposable is ObjectPool<T> pool)
                {
                    pool.Clear();
                }
                disposable.Dispose();
                m_pools.Remove(type);
            }
        }

        /// <summary>
        /// 清空所有对象池
        /// </summary>
        public void ClearAllPools()
        {
            foreach (var disposable in m_pools.Values)
            {
                disposable.Dispose();
            }
            m_pools.Clear();
        }

        protected override void OnDestroy()
        {
            ClearAllPools();
            base.OnDestroy();
        }
    }
}

