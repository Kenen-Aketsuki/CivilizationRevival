using UnityEngine;
using UnityEngine.EventSystems;
using System;

namespace Demo.Managers
{
    /// <summary>
    /// 指针输入处理器 - MonoBehaviour 组件
    /// 实现 UGUI 事件接口，用于处理鼠标/触摸输入事件
    /// 按需自动创建各个事件处理器，支持事件注册
    /// </summary>
    public class PointerInputHandler : MonoBehaviour,
        IPointerClickHandler,
        IPointerDownHandler,
        IPointerUpHandler,
        IPointerEnterHandler,
        IPointerExitHandler
    {
        #region 事件处理器

        /// <summary>
        /// 点击事件处理器
        /// </summary>
        private PointerClickHandler m_ClickHandler;

        /// <summary>
        /// 按下事件处理器
        /// </summary>
        private PointerDownHandler m_DownHandler;

        /// <summary>
        /// 弹起事件处理器
        /// </summary>
        private PointerUpHandler m_UpHandler;

        /// <summary>
        /// 进入事件处理器
        /// </summary>
        private PointerEnterHandler m_EnterHandler;

        /// <summary>
        /// 离开事件处理器
        /// </summary>
        private PointerExitHandler m_ExitHandler;

        #endregion

        #region 公共注册方法

        /// <summary>
        /// 注册鼠标点击事件
        /// </summary>
        /// <param name="handler">事件处理函数</param>
        /// <param name="button">鼠标按键类型，默认为左键</param>
        /// <param name="hitContext">命中区域过滤：仅UGUI / 仅非UGUI / 任意，默认任意</param>
        public void RegisterPointerClick(Action<PointerEventData.InputButton> handler, PointerEventData.InputButton button = PointerEventData.InputButton.Left, PointerHitContext hitContext = PointerHitContext.UGUIOnly)
        {
            if (!m_ClickHandler.IsInitialized)
            {
                m_ClickHandler = new PointerClickHandler();
                m_ClickHandler.Initialize();
            }
            m_ClickHandler.RegisterPointerClick(handler, button, hitContext);
        }

        /// <summary>
        /// 注册鼠标按下事件
        /// </summary>
        /// <param name="handler">事件处理函数</param>
        /// <param name="button">鼠标按键类型，默认为左键</param>
        /// <param name="hitContext">命中区域过滤：仅UGUI / 仅非UGUI / 任意，默认任意</param>
        public void RegisterPointerDown(Action<PointerEventData.InputButton> handler, PointerEventData.InputButton button = PointerEventData.InputButton.Left, PointerHitContext hitContext = PointerHitContext.UGUIOnly)
        {
            if (!m_DownHandler.IsInitialized)
            {
                m_DownHandler = new PointerDownHandler();
                m_DownHandler.Initialize();
            }

            switch (button)
            {
                case PointerEventData.InputButton.Left:
                    m_DownHandler.RegisterLeft(handler, hitContext);
                    break;
                case PointerEventData.InputButton.Right:
                    m_DownHandler.RegisterRight(handler, hitContext);
                    break;
                case PointerEventData.InputButton.Middle:
                    m_DownHandler.RegisterMiddle(handler, hitContext);
                    break;
            }
        }

        /// <summary>
        /// 注册鼠标弹起事件
        /// </summary>
        /// <param name="handler">事件处理函数</param>
        /// <param name="button">鼠标按键类型，默认为左键</param>
        /// <param name="hitContext">命中区域过滤：仅UGUI / 仅非UGUI / 任意，默认任意</param>
        public void RegisterPointerUp(Action<PointerEventData.InputButton> handler, PointerEventData.InputButton button = PointerEventData.InputButton.Left, PointerHitContext hitContext = PointerHitContext.UGUIOnly)
        {
            if (!m_UpHandler.IsInitialized)
            {
                m_UpHandler = new PointerUpHandler();
                m_UpHandler.Initialize();
            }

            switch (button)
            {
                case PointerEventData.InputButton.Left:
                    m_UpHandler.RegisterLeft(handler, hitContext);
                    break;
                case PointerEventData.InputButton.Right:
                    m_UpHandler.RegisterRight(handler, hitContext);
                    break;
                case PointerEventData.InputButton.Middle:
                    m_UpHandler.RegisterMiddle(handler, hitContext);
                    break;
            }
        }

        /// <summary>
        /// 注册鼠标进入事件
        /// </summary>
        /// <param name="hitContext">命中区域过滤：仅UGUI / 仅非UGUI / 任意，默认任意</param>
        public void RegisterPointerEnter(Action handler, PointerHitContext hitContext = PointerHitContext.UGUIOnly)
        {
            if (!m_EnterHandler.IsInitialized)
            {
                m_EnterHandler = new PointerEnterHandler();
                m_EnterHandler.Initialize();
            }

            m_EnterHandler.Register(handler, hitContext);
        }

        /// <summary>
        /// 注册鼠标离开事件
        /// </summary>
        /// <param name="hitContext">命中区域过滤：仅UGUI / 仅非UGUI / 任意，默认任意</param>
        public void RegisterPointerExit(Action handler, PointerHitContext hitContext = PointerHitContext.UGUIOnly)
        {
            if (!m_ExitHandler.IsInitialized)
            {
                m_ExitHandler = new PointerExitHandler();
                m_ExitHandler.Initialize();
            }

            m_ExitHandler.Register(handler, hitContext);
        }

        #endregion

        #region UGUI 事件接口实现

        /// <summary>
        /// 鼠标点击事件
        /// </summary>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (m_ClickHandler.IsInitialized)
                m_ClickHandler.OnPointerClick(eventData);
        }

        /// <summary>
        /// 鼠标按下事件
        /// </summary>
        public void OnPointerDown(PointerEventData eventData)
        {
            if (m_DownHandler.IsInitialized)
                m_DownHandler.OnPointerDown(eventData);
        }

        /// <summary>
        /// 鼠标弹起事件
        /// </summary>
        public void OnPointerUp(PointerEventData eventData)
        {
            if (m_UpHandler.IsInitialized)
                m_UpHandler.OnPointerUp(eventData);
        }

        /// <summary>
        /// 鼠标进入事件
        /// </summary>
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (m_EnterHandler.IsInitialized)
                m_EnterHandler.OnPointerEnter(eventData);
        }

        /// <summary>
        /// 鼠标离开事件
        /// </summary>
        public void OnPointerExit(PointerEventData eventData)
        {
            if (m_ExitHandler.IsInitialized)
                m_ExitHandler.OnPointerExit(eventData);
        }

        #endregion
    }
}

