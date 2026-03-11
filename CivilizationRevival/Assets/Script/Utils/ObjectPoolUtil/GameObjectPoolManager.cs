using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace Utils
{
    /// <summary>
    /// GameObject对象池（基于Unity官方ObjectPool）
    /// </summary>
    public class GameObjectPool : IDisposable
    {
        private GameObject m_prefab;
        private Transform m_parent;
        private ObjectPool<GameObject> m_pool;

        /// <summary>
        /// 当前池中对象数量
        /// </summary>
        public int CountInactive => m_pool.CountInactive;

        /// <summary>
        /// 当前已创建的对象总数（包括活跃和非活跃）
        /// </summary>
        public int CountAll => m_pool.CountAll;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="prefab">预制体</param>
        /// <param name="parent">父物体（可选）</param>
        /// <param name="collectionCheck">是否检查重复回收</param>
        /// <param name="defaultCapacity">默认容量</param>
        /// <param name="maxSize">最大容量</param>
        public GameObjectPool(
            GameObject prefab,
            Transform parent = null,
            bool collectionCheck = true,
            int defaultCapacity = 10,
            int maxSize = 10000)
        {
            m_prefab = prefab;
            m_parent = parent;

            m_pool = new ObjectPool<GameObject>(
                createFunc: () =>
                {
                    GameObject obj = UnityEngine.Object.Instantiate(m_prefab, m_parent);
                    obj.SetActive(false);
                    return obj;
                },
                actionOnGet: (obj) =>
                {
                    obj.SetActive(true);
                },
                actionOnRelease: (obj) =>
                {
                    if (obj != null)
                    {
                        obj.SetActive(false);
                        if (m_parent != null)
                        {
                            obj.transform.SetParent(m_parent);
                        }
                    }
                },
                actionOnDestroy: (obj) =>
                {
                    if (obj != null)
                    {
                        UnityEngine.Object.Destroy(obj);
                    }
                },
                collectionCheck: collectionCheck,
                defaultCapacity: defaultCapacity,
                maxSize: maxSize);
        }

        /// <summary>
        /// 获取对象
        /// </summary>
        public GameObject Get()
        {
            return m_pool.Get();
        }

        /// <summary>
        /// 获取对象（指定位置和旋转）
        /// </summary>
        public GameObject Get(Vector3 position, Quaternion rotation)
        {
            GameObject obj = m_pool.Get();
            obj.transform.position = position;
            obj.transform.rotation = rotation;
            return obj;
        }

        /// <summary>
        /// 获取对象（指定位置、旋转和父物体）
        /// </summary>
        public GameObject Get(Vector3 position, Quaternion rotation, Transform parent)
        {
            GameObject obj = m_pool.Get();
            obj.transform.SetParent(parent);
            obj.transform.position = position;
            obj.transform.rotation = rotation;
            return obj;
        }

        /// <summary>
        /// 回收对象
        /// </summary>
        public void Release(GameObject obj)
        {
            m_pool.Release(obj);
        }

        /// <summary>
        /// 清空对象池（销毁所有对象）
        /// </summary>
        public void Clear()
        {
            m_pool.Clear();
        }

        /// <summary>
        /// 释放对象池
        /// </summary>
        public void Dispose()
        {
            m_pool.Dispose();
        }
    }

    /// <summary>
    /// GameObject对象池管理器
    /// </summary>
    public class GameObjectPoolManager : MonoSingleton<GameObjectPoolManager>
    {
        /// <summary>
        /// 所有GameObject对象池的集合（按预制体名称存储）
        /// </summary>
        private Dictionary<string, GameObjectPool> m_pools = new Dictionary<string, GameObjectPool>();

        /// <summary>
        /// 获取或创建GameObject对象池
        /// </summary>
        /// <param name="prefab">预制体</param>
        /// <param name="parent">父物体</param>
        /// <param name="collectionCheck">是否检查重复回收</param>
        /// <param name="defaultCapacity">默认容量</param>
        /// <param name="maxSize">最大容量</param>
        public GameObjectPool GetOrCreatePool(
            GameObject prefab,
            Transform parent = null,
            bool collectionCheck = true,
            int defaultCapacity = 10,
            int maxSize = 10000)
        {
            string key = prefab.name;

            GameObjectPool pool = GetPool(key);
            if (pool != null)
            {
                return pool;
            }
            else
            {

                var newPool = new GameObjectPool(
                    prefab: prefab,
                    parent: parent,
                    collectionCheck: collectionCheck,
                    defaultCapacity: defaultCapacity,
                    maxSize: maxSize);

                m_pools[key] = newPool;
                return newPool;
            }
        }

        /// <summary>
        /// 获取GameObject对象池
        /// </summary>
        public GameObjectPool GetPool(string prefabName)
        {
            if (m_pools.TryGetValue(prefabName, out GameObjectPool pool))
            {
                return pool;
            }

            Debug.LogWarning($"GameObject对象池不存在: {prefabName}");
            return null;
        }

        /// <summary>
        /// 移除GameObject对象池
        /// </summary>
        public void RemovePool(string prefabName)
        {
            if (m_pools.TryGetValue(prefabName, out GameObjectPool pool))
            {
                pool.Clear();
                pool.Dispose();
                m_pools.Remove(prefabName);
            }
        }

        /// <summary>
        /// 清空所有对象池
        /// </summary>
        public void ClearAllPools()
        {
            foreach (var pool in m_pools.Values)
            {
                pool.Clear();
                pool.Dispose();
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

