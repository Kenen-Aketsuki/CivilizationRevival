using System;
using System.Collections.Generic;
using UnityEngine.EventSystems;

namespace Demo.Managers
{
    /// <summary>
    /// 指针按下事件处理器，可选按 UGUI/非UGUI 命中过滤
    /// </summary>
    public struct PointerDownHandler
    {
        #region 私有字段

        private bool m_IsInitialized;
        private List<(Action<PointerEventData.InputButton> handler, PointerHitContext context)> m_Left;
        private List<(Action<PointerEventData.InputButton> handler, PointerHitContext context)> m_Right;
        private List<(Action<PointerEventData.InputButton> handler, PointerHitContext context)> m_Middle;

        #endregion

        #region 公共注册方法

        /// <summary>
        /// 初始化处理器
        /// </summary>
        public void Initialize()
        {
            m_IsInitialized = true;
            m_Left = new List<(Action<PointerEventData.InputButton>, PointerHitContext)>();
            m_Right = new List<(Action<PointerEventData.InputButton>, PointerHitContext)>();
            m_Middle = new List<(Action<PointerEventData.InputButton>, PointerHitContext)>();
        }

        /// <summary>
        /// 检查是否已初始化
        /// </summary>
        public bool IsInitialized => m_IsInitialized;

        /// <summary>
        /// 注册左键按下事件
        /// </summary>
        /// <param name="hitContext">命中区域过滤，默认任意</param>
        public void RegisterLeft(Action<PointerEventData.InputButton> handler, PointerHitContext hitContext = PointerHitContext.UGUIOnly)
        {
            if (handler != null) m_Left.Add((handler, hitContext));
        }

        /// <summary>
        /// 取消注册左键按下事件
        /// </summary>
        public void UnregisterLeft(Action<PointerEventData.InputButton> handler)
        {
            if (handler != null) m_Left.RemoveAll(e => e.handler == handler);
        }

        /// <summary>
        /// 注册右键按下事件
        /// </summary>
        /// <param name="hitContext">命中区域过滤，默认任意</param>
        public void RegisterRight(Action<PointerEventData.InputButton> handler, PointerHitContext hitContext = PointerHitContext.UGUIOnly)
        {
            if (handler != null) m_Right.Add((handler, hitContext));
        }

        /// <summary>
        /// 取消注册右键按下事件
        /// </summary>
        public void UnregisterRight(Action<PointerEventData.InputButton> handler)
        {
            if (handler != null) m_Right.RemoveAll(e => e.handler == handler);
        }

        /// <summary>
        /// 注册中键按下事件
        /// </summary>
        /// <param name="hitContext">命中区域过滤，默认任意</param>
        public void RegisterMiddle(Action<PointerEventData.InputButton> handler, PointerHitContext hitContext = PointerHitContext.UGUIOnly)
        {
            if (handler != null) m_Middle.Add((handler, hitContext));
        }

        /// <summary>
        /// 取消注册中键按下事件
        /// </summary>
        public void UnregisterMiddle(Action<PointerEventData.InputButton> handler)
        {
            if (handler != null) m_Middle.RemoveAll(e => e.handler == handler);
        }

        #endregion

        #region 事件触发方法

        /// <summary>
        /// 触发鼠标按下事件
        /// </summary>
        public void OnPointerDown(PointerEventData eventData)
        {
            bool isUGUI = InputManager.I.IsUGUIHit(eventData);
            var list = eventData.button == PointerEventData.InputButton.Left ? m_Left
                : eventData.button == PointerEventData.InputButton.Right ? m_Right
                : m_Middle;
            if (list == null) return;
            foreach (var (h, ctx) in list)
            {
                if (InputManager.I.Matches(ctx, isUGUI))
                    h.Invoke(eventData.button);
            }
        }

        #endregion
    }
}

