using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Utils
{
    /// <summary>
    /// 事件分发系统
    /// 支持使用枚举作为事件key，string作为tag的双重索引
    /// 使用 (Type, int) 元组作为键，避免装箱操作
    /// </summary>
    public class EventUtil : BaseSingleton<EventUtil>
    {
        /// <summary>
        /// 事件回调类型
        /// </summary>
        /// <param name="data">事件数据</param>
        public delegate void EventHandler<TEventData>(in TEventData data) where TEventData : struct;

        /// <summary>
        /// 事件处理器字典（有参数）
        /// Key: (枚举类型, 枚举值)，Value: (tag, 处理器)字典
        /// </summary>
        private Dictionary<EnumKey, Dictionary<string, Delegate>> m_eventHandlers
            = new Dictionary<EnumKey, Dictionary<string, Delegate>>();

        /// <summary>
        /// 事件处理器字典（无参数 Action）
        /// Key: (枚举类型, 枚举值)，Value: (tag, Action)字典
        /// </summary>
        private Dictionary<EnumKey, Dictionary<string, Action>> m_actionHandlers
            = new Dictionary<EnumKey, Dictionary<string, Action>>();

        /// <summary>
        /// Tag到枚举的映射，用于通过tag快速查找对应的事件类型（有参数）
        /// </summary>
        private Dictionary<string, HashSet<EnumKey>> m_tagHolder = new();

        /// <summary>
        /// Tag到枚举的映射，用于通过tag快速查找对应的事件类型（无参数）
        /// </summary>
        private Dictionary<string, HashSet<EnumKey>> m_actionTagHolder = new();

        #region 事件注册

        /// <summary>
        /// 注册事件监听（有参数）
        /// </summary>
        /// <typeparam name="T">枚举类型</typeparam>
        /// <param name="eventType">事件类型枚举值</param>
        /// <param name="handler">事件处理器</param>
        /// <param name="tag">可选标签，用于区分同一事件的不同监听者</param>
        public void Register<T, TEventData>(T eventType, EventHandler<TEventData> handler, string tag = "") where T : struct, Enum where TEventData : struct
        {
            if (handler == null)
            {
                Debug.LogError("事件处理器不能为空");
                return;
            }

            var key = new EnumKey(eventType);

            if (!m_eventHandlers.TryGetValue(key, out var tagHandlers))
            {
                tagHandlers = new Dictionary<string, Delegate>();
                m_eventHandlers[key] = tagHandlers;
            }

            if (tagHandlers.ContainsKey(tag))
            {
                tagHandlers[tag] = Delegate.Combine(tagHandlers[tag], handler);
            }
            else
            {
                tagHandlers[tag] = handler;
            }

            // 记录tag映射
            if (!string.IsNullOrEmpty(tag))
            {
                if (!m_tagHolder.TryGetValue(tag, out var keys))
                {
                    keys = new HashSet<EnumKey>();
                    m_tagHolder[tag] = keys;
                }
                keys.Add(key);
            }
        }

        /// <summary>
        /// 注册事件监听（无参数）
        /// </summary>
        /// <typeparam name="T">事件类型</typeparam>
        /// <param name="eventType">事件类型枚举值</param>
        /// <param name="handler">事件处理器</param>
        /// <param name="tag">可选标签</param>
        public void Register<T>(T eventType, Action handler, string tag = "") where T : struct, Enum
        {
            if (handler == null)
            {
                Debug.LogError("事件处理器不能为空");
                return;
            }

            var key = new EnumKey(eventType);

            if (!m_actionHandlers.TryGetValue(key, out var tagHandlers))
            {
                tagHandlers = new Dictionary<string, Action>();
                m_actionHandlers[key] = tagHandlers;
            }

            if (tagHandlers.ContainsKey(tag))
            {
                tagHandlers[tag] = (Action)Delegate.Combine(tagHandlers[tag], handler);
            }
            else
            {
                tagHandlers[tag] = handler;
            }

            // 记录tag映射
            if (!string.IsNullOrEmpty(tag))
            {
                if (!m_actionTagHolder.TryGetValue(tag, out var keys))
                {
                    keys = new HashSet<EnumKey>();
                    m_actionTagHolder[tag] = keys;
                }
                keys.Add(key);
            }
        }

        /// <summary>
        /// 取消注册事件监听（有参数）
        /// </summary>
        /// <typeparam name="T">枚举类型</typeparam>
        /// <typeparam name="TEventData">事件数据类型</typeparam>
        /// <param name="eventType">事件类型枚举值</param>
        /// <param name="handler">事件处理器</param>
        /// <param name="tag">可选标签</param>
        public void Unregister<T, TEventData>(T eventType, EventHandler<TEventData> handler, string tag = "") where T : struct, Enum where TEventData : struct
        {
            var key = new EnumKey(eventType);

            if (m_eventHandlers.TryGetValue(key, out var tagHandlers))
            {
                if (tagHandlers.TryGetValue(tag, out var existingHandler))
                {
                    var newHandler = Delegate.Remove(existingHandler, handler);
                    if (newHandler == null)
                    {
                        tagHandlers.Remove(tag);
                    }
                    else
                    {
                        tagHandlers[tag] = newHandler;
                    }
                }
            }
        }

        /// <summary>
        /// 取消注册事件监听（无参数）
        /// </summary>
        /// <typeparam name="T">事件类型</typeparam>
        /// <param name="eventType">事件类型枚举值</param>
        /// <param name="handler">事件处理器</param>
        /// <param name="tag">可选标签</param>
        public void Unregister<T>(T eventType, Action handler, string tag = "") where T : struct, Enum
        {
            var key = new EnumKey(eventType);

            if (m_actionHandlers.TryGetValue(key, out var tagHandlers))
            {
                if (tagHandlers.TryGetValue(tag, out var existingHandler))
                {
                    var newHandler = (Action)Delegate.Remove(existingHandler, handler);
                    if (newHandler == null)
                    {
                        tagHandlers.Remove(tag);
                    }
                    else
                    {
                        tagHandlers[tag] = newHandler;
                    }
                }
            }
        }

        /// <summary>
        /// 通过tag取消注册事件监听
        /// </summary>
        /// <param name="tag">标签</param>
        public void UnregisterByTag(string tag)
        {
            // 处理有参数的事件
            if (m_tagHolder.TryGetValue(tag, out var keys))
            {
                foreach (var key in keys)
                {
                    if (m_eventHandlers.TryGetValue(key, out var tagHandlers))
                    {
                        tagHandlers.Remove(tag);
                    }
                }
                m_tagHolder.Remove(tag);
            }

            // 处理无参数的事件
            if (m_actionTagHolder.TryGetValue(tag, out var actionKeys))
            {
                foreach (var key in actionKeys)
                {
                    if (m_actionHandlers.TryGetValue(key, out var tagHandlers))
                    {
                        tagHandlers.Remove(tag);
                    }
                }
                m_actionTagHolder.Remove(tag);
            }
        }

        #endregion

        #region 事件触发

        /// <summary>
        /// 触发事件（有参数）
        /// </summary>
        /// <typeparam name="T">枚举类型</typeparam>
        /// <typeparam name="TEventData">事件数据类型</typeparam>
        /// <param name="eventType">事件类型枚举值</param>
        /// <param name="data">事件数据</param>
        /// <param name="tag">可选标签，如果指定则只触发该tag的监听者</param>
        public void Trigger<T, TEventData>(T eventType, in TEventData data, string tag = null) where T : struct, Enum where TEventData : struct
        {
            var key = new EnumKey(eventType);

            // 触发有参数的事件处理器
            if (m_eventHandlers.TryGetValue(key, out var tagHandlers))
            {
                if (tag != null)
                {
                    // 只触发指定tag的监听者
                    if (tagHandlers.TryGetValue(tag, out var handler) && handler is EventHandler<TEventData> typedHandler)
                    {
                        typedHandler.Invoke(in data);
                    }
                }
                else
                {
                    // 触发所有监听者（快照遍历，避免回调中 Register/Unregister 导致“集合已修改”）
                    foreach (var handler in tagHandlers.Values.ToList())
                    {
                        if (handler is EventHandler<TEventData> typedHandler)
                        {
                            typedHandler.Invoke(in data);
                        }
                    }
                }
            }

            // 同时触发无参数的事件处理器（如果有的话）
            if (m_actionHandlers.TryGetValue(key, out var actionTagHandlers))
            {
                if (tag != null)
                {
                    // 只触发指定tag的监听者
                    if (actionTagHandlers.TryGetValue(tag, out var actionHandler))
                    {
                        actionHandler.Invoke();
                    }
                }
                else
                {
                    // 触发所有监听者（快照遍历，避免回调中 Register/Unregister 导致“集合已修改”）
                    foreach (var actionHandler in actionTagHandlers.Values.ToList())
                    {
                        actionHandler.Invoke();
                    }
                }
            }
        }

        /// <summary>
        /// 触发事件（无参数）
        /// </summary>
        /// <typeparam name="T">枚举类型</typeparam>
        /// <param name="eventType">事件类型枚举值</param>
        /// <param name="tag">可选标签，如果指定则只触发该tag的监听者</param>
        public void Trigger<T>(T eventType, string tag = null) where T : struct, Enum
        {
            var key = new EnumKey(eventType);

            if (m_actionHandlers.TryGetValue(key, out var actionTagHandlers))
            {
                if (tag != null)
                {
                    // 只触发指定tag的监听者
                    if (actionTagHandlers.TryGetValue(tag, out var actionHandler))
                    {
                        actionHandler.Invoke();
                    }
                }
                else
                {
                    // 触发所有监听者（快照遍历，避免回调中 Register/Unregister 导致“集合已修改”）
                    foreach (var actionHandler in actionTagHandlers.Values.ToList())
                    {
                        actionHandler.Invoke();
                    }
                }
            }
        }

        #endregion

        #region 查询功能

        /// <summary>
        /// 获取指定事件类型的所有tag
        /// </summary>
        /// <typeparam name="T">枚举类型</typeparam>
        /// <param name="eventType">事件类型枚举值</param>
        /// <returns>tag列表</returns>
        public List<string> GetTagsForEvent<T>(T eventType) where T : struct, Enum
        {
            var key = new EnumKey(eventType);
            var tags = new HashSet<string>();

            // 收集有参数事件的tag
            if (m_eventHandlers.TryGetValue(key, out var tagHandlers))
            {
                foreach (var tag in tagHandlers.Keys)
                {
                    tags.Add(tag);
                }
            }

            // 收集无参数事件的tag
            if (m_actionHandlers.TryGetValue(key, out var actionTagHandlers))
            {
                foreach (var tag in actionTagHandlers.Keys)
                {
                    tags.Add(tag);
                }
            }

            return new List<string>(tags);
        }

        /// <summary>
        /// 检查指定事件是否有监听者
        /// </summary>
        /// <typeparam name="T">枚举类型</typeparam>
        /// <param name="eventType">事件类型枚举值</param>
        /// <returns>是否有监听者</returns>
        public bool HasListener<T>(T eventType) where T : struct, Enum
        {
            var key = new EnumKey(eventType);

            // 检查有参数的事件
            if (m_eventHandlers.TryGetValue(key, out var tagHandlers) && tagHandlers.Count > 0)
            {
                return true;
            }

            // 检查无参数的事件
            if (m_actionHandlers.TryGetValue(key, out var actionTagHandlers) && actionTagHandlers.Count > 0)
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// 清除所有事件监听
        /// </summary>
        public void Clear()
        {
            m_eventHandlers.Clear();
            m_actionHandlers.Clear();
            m_tagHolder.Clear();
            m_actionTagHolder.Clear();
        }

        #endregion
    }
}

