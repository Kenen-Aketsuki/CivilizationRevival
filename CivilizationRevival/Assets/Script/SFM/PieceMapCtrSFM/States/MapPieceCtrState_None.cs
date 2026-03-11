using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Demo.Map;
using Demo.Piece;
using Unity.VisualScripting;
using UnityEngine;
using Utils;

/// <summary>
/// 棋子地图联控 - 空状态
/// </summary>
internal class MapPieceCtrState_None : BaseState
{
    private const string EVENT_TAG = "PieceMapCtrState_None";
    public override void onStateSet()
    {
        base.onStateSet();
        EventUtil.I.Register<PieceEventEnum, PieceSelectEventData>(PieceEventEnum.PieceSelectChange, OnPieceSelect, EVENT_TAG);
        EventUtil.I.Register<MapEventEnum, MapPosSelectEventData>(MapEventEnum.PosSelectChange, OnMapPosSelect, EVENT_TAG);
    }

    public override void onStateLost()
    {
        base.onStateLost();
        EventUtil.I.UnregisterByTag(EVENT_TAG);
    }

    /// <summary>
    /// 地图位置选择事件处理
    /// </summary>
    /// <param name="data"></param>
    private void OnMapPosSelect(in MapPosSelectEventData data)
    {
        if(data.CurrentPos == Vector3Int.zero) return;
        MapPieceCtrSFM.I.setState<MapPieceCtrState_MapSel>();
    }

    /// <summary>
    /// 棋子选择事件处理
    /// </summary>
    /// <param name="data"></param>
    private void OnPieceSelect(in PieceSelectEventData data)
    {
        if(data.CurrentPieceId == 0) return;
        MapPieceCtrSFM.I.setState<MapPieceCtrState_PieceSel>();
    }
}

