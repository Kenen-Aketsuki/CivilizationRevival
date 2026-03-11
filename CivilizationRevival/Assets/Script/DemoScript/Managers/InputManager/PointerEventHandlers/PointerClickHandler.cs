using System;
using System.Collections.Generic;
using UnityEngine.EventSystems;

namespace Demo.Managers
{
    /// <summary>
    /// 指针点击事件处理器
    /// 处理鼠标/触摸点击事件，支持左键、右键、中键，可选按 UGUI/非UGUI 命中过滤
    /// </summary>
    public struct PointerClickHandler
    {
        #region 私有字段

        private bool m_IsInitialized;
        private List<(Action<PointerEventData.InputButton> handler, PointerHitContext context)> m_LeftClicks;
        private List<(Action<PointerEventData.InputButton> handler, PointerHitContext context)> m_RightClicks;
        private List<(Action<PointerEventData.InputButton> handler, PointerHitContext context)> m_MiddleClicks;

        #endregion

        #region 公共注册方法

        /// <summary>
        /// 初始化处理器
        /// </summary>
        public void Initialize()
        {
            m_IsInitialized = true;
            m_LeftClicks = new List<(Action<PointerEventData.InputButton>, PointerHitContext)>();
            m_RightClicks = new List<(Action<PointerEventData.InputButton>, PointerHitContext)>();
            m_MiddleClicks = new List<(Action<PointerEventData.InputButton>, PointerHitContext)>();
        }

        /// <summary>
        /// 检查是否已初始化
        /// </summary>
        public bool IsInitialized => m_IsInitialized;

        /// <summary>
        /// 注册鼠标点击事件
        /// </summary>
        /// <param name="handler">事件处理函数</param>
        /// <param name="button">鼠标按键类型，默认为左键</param>
        /// <param name="hitContext">命中区域过滤，默认 Any</param>
        public void RegisterPointerClick(Action<PointerEventData.InputButton> handler, PointerEventData.InputButton button = PointerEventData.InputButton.Left, PointerHitContext hitContext = PointerHitContext.UGUIOnly)
        {
            if (handler == null) return;

            var entry = (handler, hitContext);
            switch (button)
            {
                case PointerEventData.InputButton.Left:
                    m_LeftClicks.Add(entry);
                    break;
                case PointerEventData.InputButton.Right:
                    m_RightClicks.Add(entry);
                    break;
                case PointerEventData.InputButton.Middle:
                    m_MiddleClicks.Add(entry);
                    break;
            }
        }

        /// <summary>
        /// 取消注册鼠标点击事件
        /// </summary>
        public void UnregisterPointerClick(Action<PointerEventData.InputButton> handler)
        {
            if (handler == null) return;

            m_LeftClicks.RemoveAll(e => e.handler == handler);
            m_RightClicks.RemoveAll(e => e.handler == handler);
            m_MiddleClicks.RemoveAll(e => e.handler == handler);
        }

        #endregion

        #region 事件触发方法

        /// <summary>
        /// 触发鼠标点击事件
        /// </summary>
        public void OnPointerClick(PointerEventData eventData)
        {
            bool isUGUI = InputManager.I.IsUGUIHit(eventData);
            var list = eventData.button == PointerEventData.InputButton.Left ? m_LeftClicks
                : eventData.button == PointerEventData.InputButton.Right ? m_RightClicks
                : m_MiddleClicks;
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

