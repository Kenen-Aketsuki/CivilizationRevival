using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Demo.Managers
{
    /// <summary>
    /// 绑定键盘事件的特性 
    /// 使用指定格式命名：总名称.模块名.事件名，如：Demo.Camera.MoveUp
    /// 目前仅用于点击类事件，非点击类事件需要另外编写
    /// </summary>
    public class KeyBoardHandlerAttribute : Attribute
    {
        /// <summary>
        /// 键盘事件类型（逻辑名）
        /// </summary>
        public string ActionName { get; }

        /// <summary>
        /// 默认键盘键码
        /// </summary>
        public KeyCode DefaultKeyCode { get; }

        /// <summary>
        /// Input System 的 Action 类型：Button 离散按下/松开，Value 连续值，PassThrough 透传每次变化。
        /// 键盘单键一般用 Button。
        /// </summary>
        public InputActionType ActionType { get; }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="actionName">键盘事件类型</param>
        /// <param name="defaultKeyCode">默认键盘键码</param>
        /// <param name="actionType">触发类型，默认 Button</param>
        public KeyBoardHandlerAttribute(string actionName, KeyCode defaultKeyCode, InputActionType actionType = InputActionType.Button)
        {
            ActionName = actionName;
            DefaultKeyCode = defaultKeyCode;
            ActionType = actionType;
        }
    }
}