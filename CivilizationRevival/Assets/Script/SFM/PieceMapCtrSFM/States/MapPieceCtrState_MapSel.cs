using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Demo.Map;
using Demo.Piece;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using Utils;

/// <summary>
/// 棋子地图联控 - 地图选择中
/// </summary>
internal class MapPieceCtrState_MapSel : BaseState
{
    private const string EVENT_TAG = "PieceMapCtr_MapSel";
    public override void onStateSet()
    {
        base.onStateSet();
        EventUtil.I.Register<MapEventEnum, MapPosSelectEventData>(MapEventEnum.PosSelectChange, OnMapPosSelect, EVENT_TAG);

        var pos = MapPieceCtr.I.CurrentSelectPos;
        InitDebugUI(pos ?? Vector3Int.zero);
    }

    public override void onStateLost()
    {
        base.onStateLost();
        EventUtil.I.UnregisterByTag(EVENT_TAG);
        DestroyDebugUI();
    }

    /// <summary>
    /// 地图位置选择事件处理
    /// </summary>
    /// <param name="data"></param>
    private void OnMapPosSelect(in MapPosSelectEventData data)
    {
        if (data.CurrentPos == null)
        {
            MapPieceCtrSFM.I.setState<MapPieceCtrState_None>();
            return;
        }

        var pos = MapPieceCtr.I.CurrentSelectPos;
        InitDebugUI(pos ?? Vector3Int.zero);
    }


    #region Debug
    private GameObject m_DebugUI = null;
    private void InitDebugUI(Vector3Int pos)
    {
        var worldPos = HexMapUtil.ConvertCellPosToWorldPos(pos);
        if (m_DebugUI != null)
        {

            m_DebugUI.transform.position = worldPos;
            return;
        }

        // 在场景中找到 MainUICanvas，在里面创建一个 sprite 节点
        var mainUICanvas = GameObject.Find("DebugUI_world");
        if (mainUICanvas == null)
        {
            Debug.LogError("DebugUI_world not found");
            return;
        }
        var spriteNode = new GameObject("SpriteNode",typeof(RectTransform));
        spriteNode.transform.SetParent(mainUICanvas.transform);
        spriteNode.transform.position = worldPos;
        spriteNode.transform.localScale = Vector3.one;
        (spriteNode.transform as RectTransform).sizeDelta = new Vector2(4, 4);

        var image = spriteNode.AddComponent<Image>();
        ImageMgr.I.LoadSprite("TerrainTiles/select_sign.png", (sprite, args) =>
        {
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
        });

        m_DebugUI = spriteNode;
    }

    private void DestroyDebugUI()
    {
        if (m_DebugUI != null)
        {
            UnityEngine.Object.Destroy(m_DebugUI);
            m_DebugUI = null;
        }
    }
    #endregion
}

