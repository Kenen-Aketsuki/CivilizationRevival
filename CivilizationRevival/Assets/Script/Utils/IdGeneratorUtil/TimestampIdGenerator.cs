using System;
using System.Threading;

namespace Utils
{
    /// <summary>
    /// 基于时间戳的ID生成器（单机游戏专用）
    /// 基于时间戳 + 序列号的简单方案，生成64位唯一ID
    /// </summary>
    public class TimestampIdGenerator : BaseSingleton<TimestampIdGenerator>
    {
        #region 私有字段

        /// <summary>
        /// 起始时间戳（2020-01-01 00:00:00 UTC），用于减少时间戳位数
        /// </summary>
        private static readonly DateTime Epoch = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        /// <summary>
        /// 上一次生成ID的时间戳（毫秒）
        /// </summary>
        private long m_lastTimestamp = -1L;

        /// <summary>
        /// 同一毫秒内的序列号（0-4095）
        /// </summary>
        private ushort m_sequence = 0;

        /// <summary>
        /// 线程锁对象，确保线程安全
        /// </summary>
        private readonly object m_lock = new object();

        #endregion

        #region 公共方法

        /// <summary>
        /// 生成下一个唯一ID（64位长整数）
        /// ID结构：高44位 = 时间戳（毫秒），低20位 = 序列号
        /// 单机环境下保证唯一性
        /// </summary>
        /// <returns>64位唯一ID</returns>
        public long GetNextId()
        {
            lock (m_lock)
            {
                long timestamp = GetCurrentTimestamp();

                // 同一毫秒内，使用序列号
                if (timestamp == m_lastTimestamp)
                {
                    m_sequence++;
                    if (m_sequence >= 4095) // 20位最大值约104万，这里用12位4095足够
                    {
                        // 序列号溢出，等待下一毫秒
                        timestamp = WaitNextMillisecond(m_lastTimestamp);
                        m_sequence = 0;
                    }
                }
                else
                {
                    // 新的毫秒，序列号重置为0
                    m_sequence = 0;
                }

                m_lastTimestamp = timestamp;

                // 组装ID：高44位 = 时间戳（毫秒），低20位 = 序列号
                return (timestamp << 20) | m_sequence;
            }
        }

        /// <summary>
        /// 生成下一个唯一ID（字符串格式）
        /// </summary>
        /// <returns>唯一ID字符串</returns>
        public string GetNextIdString()
        {
            return GetNextId().ToString();
        }

        /// <summary>
        /// 生成基于GUID的唯一ID（字符串格式）
        /// 最简单轻量的方案，单机游戏推荐使用
        /// </summary>
        /// <returns>GUID格式的唯一ID字符串（32字符，无连字符）</returns>
        public static string GetGuidId()
        {
            return Guid.NewGuid().ToString("N");
        }

        /// <summary>
        /// 从ID中解析出时间戳（毫秒）
        /// </summary>
        /// <param name="id">生成的ID</param>
        /// <returns>时间戳（毫秒，相对于Epoch）</returns>
        public static long GetTimestampFromId(long id)
        {
            return id >> 20;
        }

        /// <summary>
        /// 从ID中解析出序列号
        /// </summary>
        /// <param name="id">生成的ID</param>
        /// <returns>序列号</returns>
        public static ushort GetSequenceFromId(long id)
        {
            return (ushort)(id & 0xFFFFF); // 低20位
        }

        #endregion

        #region 私有方法

        /// <summary>
        /// 获取当前时间戳（毫秒）
        /// </summary>
        /// <returns>当前时间戳（毫秒）</returns>
        private long GetCurrentTimestamp()
        {
            return (long)(DateTime.UtcNow - Epoch).TotalMilliseconds;
        }

        /// <summary>
        /// 等待下一毫秒
        /// </summary>
        /// <param name="lastTimestamp">上一次的时间戳</param>
        /// <returns>新的时间戳</returns>
        private long WaitNextMillisecond(long lastTimestamp)
        {
            long timestamp = GetCurrentTimestamp();
            while (timestamp <= lastTimestamp)
            {
                Thread.Sleep(1);
                timestamp = GetCurrentTimestamp();
            }
            return timestamp;
        }

        #endregion
    }
}

