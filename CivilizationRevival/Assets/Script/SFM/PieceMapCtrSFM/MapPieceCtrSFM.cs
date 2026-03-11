using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

/// <summary>
/// 棋子 - 地图联合控制器状态机，用于控制状态
/// </summary>
internal class MapPieceCtrSFM : BaseSFM<BaseState, MapPieceCtrSFM>
{
    /// <summary>
    /// 子状态机返回栈
    /// </summary>
    private Stack<BaseState> m_SubStatesStack = new Stack<BaseState>();

    /// <summary>
    /// 进入子状态机
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public void EnterSubState<T>() where T : BaseState, new()
    {
        var curState = GetState();
        if (curState != null)
        {
            m_SubStatesStack.Push(curState);
        }
        setState<T>();
    }

    /// <summary>
    /// 退出子状态机
    /// </summary>
    public void ExitSubState()
    {
        if (!m_SubStatesStack.TryPop(out var prevState)) return;
        setState(prevState);
    }

    /// <summary>
    /// 重置状态机
    /// </summary>
    public void ResetState(){
        setState<MapPieceCtrState_None>();
        m_SubStatesStack.Clear();
    }
}

