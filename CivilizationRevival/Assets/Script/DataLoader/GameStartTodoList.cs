/*
游戏加载管理，在此处记录所有需要加载、初始化的类、配置。在游戏完成后会销毁
加载分为以下几点：

RuntimeInitializeLoadType.BeforeSceneLoad -> 自动注册所有需要加载的 Model 到 ModelLoadList
 => 在 Model 初始化时注册依赖的配置到 CfgLoadList

Awake => 启动状态机开始加载流程：Model 依次初始化 => 配置读取

设置守护进程/协程监听进度条

加载流程结束后销毁本实例

本类也是一个单例，但是会被销毁
*/

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Demo.SFM;
using Cysharp.Threading.Tasks;

namespace Demo
{
    public class GameStartTodoList : MonoSingleton<GameStartTodoList>
    {
        /// <summary>
        /// 异步委托类型
        /// </summary>
        public delegate UniTask AsyncInitAction();

        /// <summary>
        ///初始化委托字典
        /// Action 后续会视情况换为其他自定义委托，比如需要异步执行
        /// </summary>
        private Dictionary<GameStartDelegeteType, Action> m_initActDic = new();

        /// <summary>
        /// 异步委托字典
        /// </summary>
        public Dictionary<GameStartDelegeteType, AsyncInitAction> m_initActAsyncDic = new();

        /// <summary>
        /// 注册异步加载配置的方法
        /// </summary>
        /// <param name="actionCallBack">配置加载的 Action</param>
        public void RegistCfgInit(AsyncInitAction actionCallBack)
        {
            RegistAsyncInit(GameStartDelegeteType.Config, actionCallBack);
        }

        /// <summary>
        /// 注册Model初始化的异步操作
        /// </summary>
        /// <param name="actionCallBack"></param>
        public void RegistModelAsyncInit(AsyncInitAction actionCallBack)
        {
            RegistAsyncInit(GameStartDelegeteType.ModelAsync, actionCallBack);
        }

        /// <summary>
        /// 注册异步初始化委托
        /// </summary>
        /// <param name="type">委托类型</param>
        /// <param name="asyncAction">异步回调 Action</param>
        private void RegistAsyncInit(GameStartDelegeteType type, AsyncInitAction asyncAction)
        {
            if (asyncAction == null) return;

            if (m_initActAsyncDic.TryGetValue(type, out var existingAction))
            {
                // 如果已存在，追加到现有 Action
                m_initActAsyncDic[type] = existingAction + asyncAction;
            }
            else
            {
                // 如果不存在，创建新的 Action
                m_initActAsyncDic[type] = asyncAction;
            }
        }

        /// <summary>
        /// 注册初始化委托
        /// </summary>
        /// <param name="type">委托类型</param>
        /// <param name="actionCallBack">回调 Action</param>
        private void RegistInit(GameStartDelegeteType type, Action actionCallBack)
        {
            if (actionCallBack == null) return;

            if (m_initActDic.TryGetValue(type, out var existingAction))
            {
                // 如果已存在，追加到现有 Action
                m_initActDic[type] = existingAction + actionCallBack;
            }
            else
            {
                // 如果不存在，创建新的 Action
                m_initActDic[type] = actionCallBack;
            }
        }

        /// <summary>
        /// 获取指定类型的加载 Action（数据提供者）
        /// </summary>
        /// <param name="type">委托类型</param>
        /// <returns>注册的 Action，如果不存在则返回 null</returns>
        public Action GetLoadActions(GameStartDelegeteType type)
        {
            if (m_initActDic.TryGetValue(type, out var action))
            {
                return action;
            }
            return null;
        }

        /// <summary>
        /// 获取指定类型的异步加载 Action（数据提供者）
        /// </summary>
        /// <param name="type">委托类型</param>
        /// <returns>注册的异步 Action，如果不存在则返回 null</returns>
        public AsyncInitAction GetLoadAsyncActions(GameStartDelegeteType type)
        {
            if (m_initActAsyncDic.TryGetValue(type, out var asyncAction))
            {
                return asyncAction;
            }
            return null;
        }

        /// <summary>
        /// 启动状态机
        /// </summary>
        public void StartStateMachine()
        {
            Debug.Log("[GameStartTodoList] 启动状态机");
            // 启动 GameDataLoadSFM 状态机
            GameDataLoadSFM.I.setState<GameLoadState_Start>();
        }

        /// <summary>
        /// 判断游戏初始化是否完成
        /// </summary>
        /// <returns>如果游戏初始化完成，返回游戏初始化完成的类型，否则返回null</returns>
        public Type IsGameInitFinished()
        {
            var currentState = GameDataLoadSFM.I.GetState();
            if (currentState == null)
            {
                return null;
            }

            var stateType = currentState.GetType();
            // 直接比较类型名称，避免多次调用 CheckStateIs
            var stateTypeName = stateType.Name;
            if (stateTypeName == nameof(GameLoadState_Success) || stateTypeName == nameof(GameLoadState_Err))
            {
                return stateType;
            }
            return null;
        }

        /// <summary>
        /// 判断游戏初始化是否开始
        /// </summary>
        public bool IsGameInitStarted()
        {
            var currentState = GameDataLoadSFM.I.GetState();
            if (currentState == null)
            {
                return false;
            }

            var stateType = currentState.GetType();
            // 直接比较类型名称，避免多次调用 CheckStateIs
            var stateTypeName = stateType.Name;
            if (stateTypeName == nameof(GameLoadState_Start))
            {
                return false;
            }
            return true;

        }
    }

    /// <summary>
    /// 委托类型 / 初始化时机
    /// </summary>
    public enum GameStartDelegeteType
    {
        /// <summary>
        /// Model 异步初始化
        /// </summary>
        ModelAsync,

        /// <summary>
        /// 配置初始化
        /// </summary>
        Config,
    }
}