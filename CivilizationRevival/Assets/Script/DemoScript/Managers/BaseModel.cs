using Cfg;
using UnityEngine;
using Utils;

namespace Demo
{
    /// <summary>
    /// Model 基类
    /// 提供 Model 的通用功能和生命周期方法声明
    /// </summary>
    /// <para>
    /// 因为这是个泛型类，所以需要在子类中添加：
    /// </para>
    /// <code>
    /// [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    /// public static void AutoInit() { I?.OnGameStart(); }
    /// </code>
    /// <typeparam name="T">具体的 Model 类型</typeparam>
    public abstract class BaseModel<T> : BaseSingleton<T> where T : BaseModel<T>, new()
    {
        /// <summary>
        /// 数据是否初始化完成
        /// 子类应重写此属性
        /// </summary>
        public override bool IsInited => true;

        protected override void Init()
        {
            base.Init();
            ExecuteModelLifecycle();
        }

        /// <summary>
        /// 回调 - 通过 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] 在游戏开始时自动调用
        /// 不要在这里执行异步操作，异步初始化流程请在此注册到 GameStartTodoList。
        /// 在场景初始化 (第一个 awake) 前调用，所以请谨慎选择此处执行的操作。
        /// 如果 Model 没有什么必须在游戏一开始就执行的逻辑，可以不使用这个方法。
        /// </summary>
        protected virtual void OnGameStart() { }

        /// <summary>
        /// 回调 - 注册事件
        /// </summary>
        protected virtual void OnEventRegiest() { }

        /// <summary>
        /// 回调 - 注册配置加载
        /// </summary>
        protected virtual void OnRegisterCfgLoad() { }


        /// <summary>
        /// 回调 - 注册异步初始化
        /// </summary>
        protected virtual void OnRegisterAsyncInit() { }

        /// <summary>
        /// 注册配置加载
        /// </summary>
        /// <typeparam name="TCfgProvider">配置提供者类型</typeparam>
        /// <param name="cfgProvider">配置提供者实例</param>
        protected void RegistConofigLoad<TCfgProvider>(TCfgProvider cfgProvider) where TCfgProvider : ICfgProviderLoader
        {
            GameStartTodoList.I.RegistCfgInit(cfgProvider.LoadAllData);
        }

        /// <summary>
        /// 注册Model异步初始化
        /// </summary>
        /// <param name="actionCallBack">异步初始化委托</param>
        protected void RegistModelAsyncInit(GameStartTodoList.AsyncInitAction actionCallBack)
        {
            GameStartTodoList.I.RegistModelAsyncInit(actionCallBack);
        }

        /// <summary>
        /// 执行回调
        /// </summary>
        private void ExecuteModelLifecycle()
        {
            OnEventRegiest();
            OnRegisterCfgLoad();
            OnRegisterAsyncInit();
        }
    }
}

