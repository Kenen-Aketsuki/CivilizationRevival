using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;


internal class BaseSFM<T, S> : BaseSingleton<S> where S : BaseSFM<T, S>, new() where T : BaseState
{
    //当前状态
    protected T state = null;

    /// <summary>
    /// 缓存状态
    /// </summary>
    protected Dictionary<string, T> m_States = new Dictionary<string, T>();

    /// <summary>
    /// 设置特定状态
    /// </summary>
    /// <typeparam name="U">状态类，必须直接或间接继承BaseState类</typeparam>
    public virtual void setState<U>() where U : T, new()
    {
        //获取类名
        string typeName = typeof(U).Name;

        //获取类实例
        T stateObj;
        m_States.TryGetValue(typeName, out stateObj);
        if (stateObj == null)
        {
            stateObj = new U();
            m_States.Add(typeName, stateObj);
        }

        //设置状态，调用周期函数
        if (state != null) state.onStateLost();
        state = stateObj;
        stateObj.onStateSet();
    }

    /// <summary>
    /// 通过直接给出状态实例来设置状态
    /// </summary>
    /// <typeparam name="U"></typeparam>
    /// <param name="stateObj"></param>
    public virtual void setState<U>(U stateObj) where U : T, new()
    {
        if (state.GetType().Name == stateObj.GetType().Name) return;

        if (state != null) state.onStateLost();
        state = stateObj;
        stateObj.onStateSet();
    }

    /// <summary>
    /// 获取当前状态
    /// </summary>
    /// <returns>状态实例</returns>
    public virtual T GetState()
    {
        return state;
    }

    /// <summary>
    /// 判定当前状态机是否处于某个状态
    /// </summary>
    /// <typeparam name="U">需要判断的状态，必须直接或间接继承BaseState类</typeparam>
    /// <returns></returns>
    public virtual bool CheckStateIs<U>() where U : T, new()
    {
        if (state == null)
        {
            return false;
        }
        string typeName = typeof(U).Name;
        string currentTypeName = state.GetType().Name;
        return typeName == currentTypeName;
    }
}