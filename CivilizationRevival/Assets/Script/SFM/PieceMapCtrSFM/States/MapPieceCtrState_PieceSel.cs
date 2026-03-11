using System;
using System.Collections.Generic;
using Demo.Map;
using Demo.Piece;
using UnityEngine;
using UnityEngine.UI;
using Utils;
using TMPro;
using Unity.VisualScripting;

/// <summary>
/// 棋子地图联控 - 棋子选择中
/// </summary>
internal class MapPieceCtrState_PieceSel : BaseState
{
    private const string EVENT_TAG = "PieceMapCtr_PieceSel";
    public override void onStateSet()
    {
        base.onStateSet();
        EventUtil.I.Register<PieceEventEnum, PieceSelectEventData>(PieceEventEnum.PieceSelectChange, OnPieceSelect, EVENT_TAG);
        InitDebugUI();
    }

    public override void onStateLost()
    {
        base.onStateLost();
        EventUtil.I.UnregisterByTag(EVENT_TAG);
        DestroyDebugUI();
    }

    private void OnPieceSelect(in PieceSelectEventData data)
    {
        if (data.CurrentPieceId == 0)
        {
            MapPieceCtrSFM.I.setState<MapPieceCtrState_None>();
            return;
        }
        InitDebugUI();
    }

    #region Debug

    private const float LIST_MIN_WIDTH = 4f;
    private const float LIST_MIN_HEIGHT = 1f;

    private GameObject m_DebugUI = null;

    /// <summary>
    /// 生成一列按钮，与当前选中棋子的可用行为绑定；不可执行的行为不显示；按钮文字为行为 ActionId。
    /// 复用已有列表根节点，仅清空子节点后按当前棋子重建按钮，避免重复创建根节点与布局组件。
    /// </summary>
    private void InitDebugUI()
    {
        var piece = MapPieceCtr.I?.CurrentSelectPiece;
        if (piece?.Entity == null)
        {
            DestroyDebugUI();
            return;
        }

        var actionItems = piece.Entity.ActionItems;
        if (actionItems == null) actionItems = new();

        var canvasGo = GameObject.Find("DebugUI_world");
        if (canvasGo == null)
        {
            Debug.LogError("DebugUI_world not found");
            return;
        }

        GameObject listRoot;
        var piecePos = piece.Entity.Position;
        var piecePosWorld = HexMapUtil.ConvertCellPosToWorldPos(piecePos);
        if (m_DebugUI != null)
        {
            listRoot = m_DebugUI;
            for (int i = listRoot.transform.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(listRoot.transform.GetChild(i).gameObject);
        }
        else
        {
            listRoot = new GameObject("PieceActionButtonList", typeof(RectTransform));
            var rectTransform = (RectTransform)listRoot.transform;
            rectTransform.SetParent(canvasGo.transform, false);
            rectTransform.pivot = new Vector2(0.5f, 1f);
            rectTransform.anchoredPosition = piecePosWorld + new Vector3(3f, 0f, 0f);

            // 计算高度和子节点位置
            var height = 0.5f;
            var counterItem = 0;
            foreach (var actionItem in piece.Entity.ActionItems)
            {
                if (actionItem.CanActionHandler != null && !actionItem.CanActionHandler())
                    continue;
                height += 1f;

                if (counterItem > 0)
                    height += 0.5f;

                counterItem++;
            }
            height += 0.5f;

            rectTransform.sizeDelta = new Vector2(2f, height);

            var image = listRoot.AddComponent<Image>();
            ImageMgr.I.LoadSprite("DefaultGround/Debug_UiBG.png", (sprite, args) =>
            {
                image.sprite = sprite;
                image.color = new Color(0.7f, 0.7f, 0.7f, 0.95f);
            });

            m_DebugUI = listRoot;
        }

        var padding = 0.5f;
        var spaceY = 0.5f;
        var counter = 0;
        foreach (var actionItem in piece.Entity.ActionItems)
        {
            if (actionItem.CanActionHandler != null && !actionItem.CanActionHandler())
                continue;
            counter++;

            var btnGo = new GameObject("Btn_" + actionItem.ActionId, typeof(RectTransform));
            btnGo.transform.SetParent(listRoot.transform, false);
            var btnRect = (RectTransform)btnGo.transform;
            btnRect.sizeDelta = new Vector2(3f, 1f);
            btnRect.anchorMin = new Vector2(0.5f, 1f);
            btnRect.anchorMax = new Vector2(0.5f, 1f);

            var height = btnRect.sizeDelta.y + spaceY;
            var yPos = padding + (counter - 1) * height + btnRect.sizeDelta.y / 2;
            btnRect.anchoredPosition = new Vector2(0f, -yPos);

            var image = btnGo.AddComponent<Image>();
            image.color = new Color(0.2f, 0.2f, 0.2f, 0.9f);

            var button = btnGo.AddComponent<Button>();
            var handler = actionItem.ActionHandler;
            button.onClick.AddListener(() => handler?.Invoke());

            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(btnGo.transform, false);
            var textRect = (RectTransform)textGo.transform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(0.2f, 0.1f);
            textRect.offsetMax = new Vector2(-0.2f, -0.1f);

            var tmpText = textGo.AddComponent<TextMeshProUGUI>();
            tmpText.text = actionItem.ActionId ?? "";
            tmpText.fontSize = 0.3f;
            tmpText.alignment = TextAlignmentOptions.Center;
        }

        // ContentSizeFitter 只按内容 Preferred 算尺寸，不会自动保底；布局更新后钳到最小尺寸
        Canvas.ForceUpdateCanvases();
        var rt = (RectTransform)listRoot.transform;
        var size = rt.sizeDelta;
        rt.sizeDelta = new Vector2(Mathf.Max(size.x, LIST_MIN_WIDTH), Mathf.Max(size.y, LIST_MIN_HEIGHT));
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

