using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;


internal class BaseState
{
    /// <summary>
    /// 当设置为本状态时调用.
    /// </summary>
    public virtual void onStateSet()
    {
        Debug.Log("当前状态机状态设置为: " + getClassName());
    }

    /// <summary>
    /// 当失去本状态时调用
    /// </summary>
    public virtual void onStateLost()
    {
        Debug.Log("当前状态机失去状态: " + getClassName());
    }

    private string getClassName()
    {
        return GetType().Name;
    }
}

