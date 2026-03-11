using Demo.Map;
using UnityEngine;
using Utils;

/// <summary>
/// 棋子移动流程 - 起始状态
/// </summary>
internal class PieceMoveState_Start : BaseState
{
    private const string EVENT_TAG = "PieceMoveState_Start";
    public override void onStateSet()
    {
        base.onStateSet();
        EventUtil.I.Register<MapEventEnum, MapPosSelectEventData>(MapEventEnum.MapClickL, OnMapClickL, EVENT_TAG);
    }

    public override void onStateLost()
    {
        base.onStateLost();
        EventUtil.I.UnregisterByTag(EVENT_TAG);
    }

    private void OnMapClickL(in MapPosSelectEventData data)
    {
        Debug.Log("地图点击事件处理: " + data.CurrentPos);
    }
}
