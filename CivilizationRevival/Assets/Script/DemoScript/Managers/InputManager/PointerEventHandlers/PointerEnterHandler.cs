using System;
using System.Collections.Generic;
using UnityEngine.EventSystems;

namespace Demo.Managers
{
    /// <summary>
    /// 指针进入事件处理器，可选按 UGUI/非UGUI 命中过滤
    /// </summary>
    public struct PointerEnterHandler
    {
        #region 私有字段

        private bool m_IsInitialized;
        private List<(Action handler, PointerHitContext context)> m_Handlers;

        #endregion

        #region 公共注册方法

        /// <summary>
        /// 初始化处理器
        /// </summary>
        public void Initialize()
        {
            m_IsInitialized = true;
            m_Handlers = new List<(Action, PointerHitContext)>();
        }

        /// <summary>
        /// 检查是否已初始化
        /// </summary>
        public bool IsInitialized => m_IsInitialized;

        /// <summary>
        /// 注册鼠标进入事件
        /// </summary>
        /// <param name="handler">事件处理函数</param>
        /// <param name="hitContext">命中区域过滤，默认任意</param>
        public void Register(Action handler, PointerHitContext hitContext = PointerHitContext.UGUIOnly)
        {
            if (handler != null) m_Handlers.Add((handler, hitContext));
        }

        /// <summary>
        /// 取消注册鼠标进入事件
        /// </summary>
        public void Unregister(Action handler)
        {
            if (handler != null) m_Handlers.RemoveAll(e => e.handler == handler);
        }

        #endregion

        #region 事件触发方法

        /// <summary>
        /// 触发鼠标进入事件
        /// </summary>
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (m_Handlers == null) return;
            bool isUGUI = InputManager.I.IsUGUIHit(eventData);
            foreach (var (h, ctx) in m_Handlers)
            {
                if (InputManager.I.Matches(ctx, isUGUI))
                    h.Invoke();
            }
        }

        #endregion
    }
}

