using System;
using Utils;

namespace Utils
{
    /// <summary>
    /// 自增ID生成工具
    /// 提供线程安全的自增ID生成功能，支持多种ID类型和格式
    /// </summary>
    public class AutoIncrementIdGenerator : BaseSingleton<AutoIncrementIdGenerator>
    {
        /// <summary>
        /// 当前ID值（无符号整数）
        /// </summary>
        private uint m_currentId = 0;

        /// <summary>
        /// 线程锁对象，确保线程安全
        /// </summary>
        private readonly object m_lock = new object();

        /// <summary>
        /// 获取下一个自增ID（无符号整数）
        /// </summary>
        /// <returns>新的唯一ID</returns>
        /// <exception cref="InvalidOperationException">ID 溢出（已达 uint.MaxValue）时抛出</exception>
        public uint GetNextUInt()
        {
            lock (m_lock)
            {
                if (m_currentId == uint.MaxValue)
                {
                    throw new InvalidOperationException($"[IncreaceIdGenUtil] ID 已达上限（{uint.MaxValue}），无法继续分配。");
                }
                return ++m_currentId;
            }
        }

        /// <summary>
        /// 获取下一个自增ID（字符串格式）
        /// </summary>
        /// <returns>新的唯一ID字符串</returns>
        /// <exception cref="InvalidOperationException">ID 溢出（已达 uint.MaxValue）时抛出</exception>
        public string GetNextString()
        {
            return GetNextUInt().ToString();
        }

        /// <summary>
        /// 获取下一个自增ID（带前缀的字符串格式）
        /// </summary>
        /// <param name="prefix">ID前缀</param>
        /// <returns>格式为 "{prefix}_{id}" 的唯一ID字符串</returns>
        /// <exception cref="InvalidOperationException">ID 溢出（已达 uint.MaxValue）时抛出</exception>
        public string GetNextString(string prefix)
        {
            if (string.IsNullOrEmpty(prefix))
            {
                return GetNextString();
            }
            return $"{prefix}_{GetNextUInt()}";
        }

        /// <summary>
        /// 将当前ID重置为指定值（下次 GetNext 将返回 value + 1）
        /// 仅当确定无引用旧ID时使用
        /// </summary>
        /// <param name="value">重置后的当前值，下次分配从 value + 1 开始</param>
        public void Reset(uint value = 0)
        {
            lock (m_lock)
            {
                m_currentId = value;
            }
        }

        /// <summary>
        /// 获取下一次将分配的值（不消耗ID）
        /// </summary>
        /// <returns>下一次将分配的ID值</returns>
        /// <exception cref="InvalidOperationException">ID 已达上限时抛出</exception>
        public uint PeekNext()
        {
            lock (m_lock)
            {
                if (m_currentId == uint.MaxValue)
                {
                    throw new InvalidOperationException($"[IncreaceIdGenUtil] ID 已达上限（{uint.MaxValue}）。");
                }
                return m_currentId + 1;
            }
        }

        /// <summary>
        /// 获取当前ID值（最后一次分配的ID）
        /// </summary>
        /// <returns>当前ID值，如果从未分配过则返回0</returns>
        public uint GetCurrent()
        {
            lock (m_lock)
            {
                return m_currentId;
            }
        }

        /// <summary>
        /// 设置当前ID值（用于从存档加载时恢复ID状态）
        /// 确保设置的值大于等于当前值，避免ID冲突
        /// </summary>
        /// <param name="value">要设置的ID值</param>
        /// <param name="force">是否强制设置（即使小于当前值）</param>
        /// <returns>是否设置成功</returns>
        public bool SetCurrent(uint value, bool force = false)
        {
            lock (m_lock)
            {
                if (!force && value < m_currentId)
                {
                    UnityEngine.Debug.LogWarning($"[IncreaceIdGenUtil] 尝试设置ID为 {value}，但当前ID为 {m_currentId}，设置失败。如需强制设置，请使用 force=true。");
                    return false;
                }
                m_currentId = value;
                return true;
            }
        }
    }
}

namespace Demo.UserSave
{
    /// <summary>
    /// 一些存档中的零散数据
    /// </summary>
    public partial class UserSaveGenericData
    {

    }
}

