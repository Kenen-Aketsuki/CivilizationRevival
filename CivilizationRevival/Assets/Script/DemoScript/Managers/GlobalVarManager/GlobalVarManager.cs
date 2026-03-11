using System;
using System.Collections.Generic;
using Demo.Managers;
using Utils;

namespace Demo.Runtime
{
    /// <summary>
    /// 单个类型的变量桶，仅存储该类型的 key-value。
    /// 使用 EnumKey 作为键，避免依赖字符串。
    /// </summary>
    internal sealed class VariableBucket<T> : IVariableBucket
    {
        private readonly Dictionary<EnumKey, T> m_data = new Dictionary<EnumKey, T>();

        public void Set(EnumKey key, T value)
        {
            m_data[key] = value;
        }

        public T Get(EnumKey key)
        {
            return m_data.TryGetValue(key, out T value) ? value : default;
        }

        public bool TryGet(EnumKey key, out T value)
        {
            return m_data.TryGetValue(key, out value);
        }

        public bool Has(EnumKey key) => m_data.ContainsKey(key);
        public bool Remove(EnumKey key) => m_data.Remove(key);
        public void Clear() => m_data.Clear();
    }

    /// <summary>
    /// 变量桶的非泛型接口，用于按 Type 统一存放。
    /// </summary>
    internal interface IVariableBucket
    {
        bool Has(EnumKey key);
        bool Remove(EnumKey key);
        void Clear();
    }

    /// <summary>
    /// 存储全局变量数据的单例类。
    /// 按泛型 T 对应桶：有则用，没有则创建再存；获取时无桶或桶里没有 key 则返回默认值。
    /// </summary>
    public class GlobalVarManager : BaseSingleton<GlobalVarManager>
    {
        private readonly Dictionary<Type, IVariableBucket> m_buckets = new Dictionary<Type, IVariableBucket>();

        private VariableBucket<T> GetOrCreateBucket<T>()
        {
            Type t = typeof(T);
            if (!m_buckets.TryGetValue(t, out IVariableBucket b))
            {
                b = new VariableBucket<T>();
                m_buckets[t] = b;
            }
            return (VariableBucket<T>)b;
        }

        private VariableBucket<T> GetBucket<T>()
        {
            return m_buckets.TryGetValue(typeof(T), out IVariableBucket b) ? (VariableBucket<T>)b : null;
        }

        /// <summary>
        /// 设置变量。若尚无该类型的桶则先创建再放入。
        /// 使用枚举作为 key（通过 EnumKey 包装），避免直接使用字符串。
        /// </summary>
        public void Set<TEnum, TValue>(TEnum key, TValue value)
            where TEnum : struct, Enum
        {
            var enumKey = new EnumKey((Enum)(object)key);
            GetOrCreateBucket<TValue>().Set(enumKey, value);
        }

        /// <summary>
        /// 获取变量。若该类型没有桶或桶里没有 key，返回 default(TValue)。
        /// </summary>
        public TValue Get<TEnum, TValue>(TEnum key)
            where TEnum : struct, Enum
        {
            var enumKey = new EnumKey((Enum)(object)key);
            var bucket = GetBucket<TValue>();
            return bucket == null ? default : bucket.Get(enumKey);
        }

        /// <summary>
        /// 尝试获取变量。
        /// </summary>
        public bool TryGet<TEnum, TValue>(TEnum key, out TValue value)
            where TEnum : struct, Enum
        {
            var enumKey = new EnumKey((Enum)(object)key);
            var bucket = GetBucket<TValue>();
            if (bucket == null)
            {
                value = default;
                return false;
            }
            return bucket.TryGet(enumKey, out value);
        }

        /// <summary>
        /// 是否在任意桶中存在该 key。
        /// </summary>
        public bool Has<TEnum>(TEnum key) where TEnum : struct, Enum
        {
            var enumKey = new EnumKey((Enum)(object)key);
            foreach (var b in m_buckets.Values)
                if (b.Has(enumKey)) return true;
            return false;
        }

        /// <summary>
        /// 从所有桶中移除该 key。
        /// </summary>
        public bool Remove<TEnum>(TEnum key) where TEnum : struct, Enum
        {
            var enumKey = new EnumKey((Enum)(object)key);
            bool any = false;
            foreach (var b in m_buckets.Values)
                any |= b.Remove(enumKey);
            return any;
        }

        /// <summary>
        /// 清空所有桶。
        /// </summary>
        public void Clear()
        {
            foreach (var b in m_buckets.Values)
                b.Clear();
        }
    }
}
