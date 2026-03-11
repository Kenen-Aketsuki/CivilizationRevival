using Demo.Controllers;
using Demo.Managers;
using Demo.Piece;
using UnityEngine;
using UnityEngine.EventSystems;
using Utils;

namespace Demo.Map
{
    /// <summary>
    /// 地图-棋子联合控制器，负责地图模块和棋子模块的交互
    /// 因为地图和棋子二者交互的耦合太多，所以单独拉出来做
    /// </summary>
    public class MapPieceCtr : MonoSingleton<MapPieceCtr>
    {
        /// <summary>
        /// 当前选中的棋子
        /// </summary>
        public PieceItemCtr CurrentSelectPiece { get; private set; } = null;

        /// <summary>
        /// 当前选中的位置
        /// </summary>
        public Vector3Int? CurrentSelectPos { get; private set; } = null;

        protected override void Initialize()
        {
            base.Initialize();
            InputManager.I.RegisterPointerClick(gameObject, HandleMapPointerClick, hitContext: PointerHitContext.NonUGUIOnly);
            InputManager.I.RegisterPointerClick(gameObject, HandleMapPointerRClick, button: PointerEventData.InputButton.Right, hitContext: PointerHitContext.NonUGUIOnly);

            MapPieceCtrSFM.I.ResetState();
        }

        /// <summary>
        /// 选中棋子
        /// </summary>
        /// <param name="pieceItemCtr">试图选中的棋子</param>
        public void SelectPiece(PieceItemCtr pieceItemCtr)
        {
            if (CurrentSelectPiece == null && pieceItemCtr == null)
                return;

            if (CurrentSelectPiece != null && CurrentSelectPiece.InGameId == (pieceItemCtr?.InGameId ?? 0))
                return;

            PieceItemCtr prevPieceItem = CurrentSelectPiece;
            CurrentSelectPiece?.OnDeselect();

            CurrentSelectPiece = pieceItemCtr;
            CurrentSelectPiece?.OnSelect();

            var eventData = new PieceSelectEventData
            {
                PrevPieceId = prevPieceItem?.InGameId ?? 0,
                CurrentPieceId = pieceItemCtr?.InGameId ?? 0
            };

            EventUtil.I.Trigger(PieceEventEnum.PieceSelectChange, eventData);
        }

        /// <summary>
        /// 选中位置
        /// </summary>
        /// <param name="pos">选中的位置, null 为置空</param>
        public void SelectPos(Vector3Int? pos)
        {
            if (CurrentSelectPos == pos)
                return;

            var prevPos = CurrentSelectPos;
            CurrentSelectPos = pos;
            var eventData = new MapPosSelectEventData
            {
                PrevPos = prevPos,
                CurrentPos = pos
            };

            EventUtil.I.Trigger(MapEventEnum.PosSelectChange, eventData);
        }

        #region 事件处理

        /// <summary>
        /// 处理棋子点击事件
        /// </summary>
        /// <param name="pieceItemCtr">被点击的棋子控制器</param>
        public void HandlePieceClick(PieceItemCtr pieceItemCtr)
        {
            var currentState = MapPieceCtrSFM.I.GetState();
            switch (currentState)
            {
                case MapPieceCtrState_None:
                    SelectPiece(pieceItemCtr);
                    break;
                case MapPieceCtrState_PieceSel:
                    SelectPiece(pieceItemCtr);
                    break;
                case MapPieceCtrState_MapSel:
                    SelectPos(null);
                    SelectPiece(pieceItemCtr);
                    break;
                default:
                    var param = new PieceClickEventData { PieceItemCtr = pieceItemCtr };
                    EventUtil.I.Trigger(PieceEventEnum.PieceClick, param);
                    break;
            }

        }

        /// <summary>
        /// 地图鼠标点击事件处理
        /// </summary>
        /// <param name="button"></param>
        private void HandleMapPointerClick(PointerEventData.InputButton button)
        {
            var pointerPos = InputManager.I.CurMouseWorldPosition;
            var cellPos = HexMapUtil.ConvertWorldPosToCellPos(pointerPos);

            var currentState = MapPieceCtrSFM.I.GetState();
            switch (currentState)
            {
                case MapPieceCtrState_None:
                    SelectPos(cellPos);
                    break;
                case MapPieceCtrState_MapSel:
                    SelectPos(cellPos);
                    break;
                case MapPieceCtrState_PieceSel:
                    SelectPiece(null);
                    SelectPos(cellPos);
                    break;
                default:
                    EventUtil.I.Trigger(MapEventEnum.MapClickL, cellPos);
                    break;
            }
        }

        /// <summary>
        /// 地图鼠标右键点击事件处理
        /// </summary>
        /// <param name="button"></param>
        private void HandleMapPointerRClick(PointerEventData.InputButton button)
        {
            var currentState = MapPieceCtrSFM.I.GetState();
            switch (currentState)
            {
                case MapPieceCtrState_MapSel:
                    SelectPos(null);
                    break;
                case MapPieceCtrState_PieceSel:
                    SelectPiece(null);
                    break;
            }
        }
        #endregion
    }
}