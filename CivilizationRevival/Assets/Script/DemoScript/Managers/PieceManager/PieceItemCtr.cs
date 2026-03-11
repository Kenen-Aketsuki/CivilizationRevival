using Demo.Managers;
using Demo.Map;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Demo.Piece
{
    /// <summary>
    /// 棋子本体视图，用于显示棋子的外观、数据
    /// </summary>
    public class PieceItemCtr : MonoBehaviour
    {
        /// <summary> 棋子数据实体 </summary>
        public PieceEntity Entity => m_PieceEntity;
        private PieceEntity m_PieceEntity = null;

        /// <summary> 棋子在游戏中的唯一ID </summary>
        public long InGameId => Entity.InGameId;

        /// <summary> 棋子当前位置 </summary>
        public Vector3Int PiecePos => Entity.BasicSaveData.Position;

        /// <summary> 棋子 Icon </summary>
        [SerializeField] private Image m_PieceIcon;

        /// <summary> 棋子选中标识 </summary>
        [SerializeField] private Image m_PieceSelectSign;

        private void Start()
        {
            InputManager.I.RegisterPointerClick(gameObject, OnLeftPointerClick);
        }

        /// <summary>
        /// 初始化棋子
        /// </summary>
        /// <param name="pieceEntity">棋子的数据实体</param>
        public void Init(PieceEntity pieceEntity)
        {
            m_PieceEntity = pieceEntity;
            InitUI();
            SetPieceCellPosition(m_PieceEntity.Position);
        }

        /// <summary>
        /// 更新棋子状态
        /// </summary>
        public void UpdatePiece()
        {
            UpdateUI();
        }

        /// <summary>
        /// 初始化棋子UI
        /// </summary>
        private void InitUI()
        {
            PieceModel.I.LoadPieceIcon(Entity.PieceType, m_PieceIcon.gameObject);
            // TODO: 设置棋子的外观、数据

        }

        /// <summary>
        /// 更新棋子 UI
        /// </summary>
        private void UpdateUI()
        {
            // TODO: 更新棋子外观、数据
        }

        /// <summary>
        /// 设置棋子显示位置
        /// </summary>
        /// <param name="cellPos">棋子所在地图格子位置</param>
        public void SetPieceCellPosition(Vector3Int cellPos)
        {
            var worldPos = MapView.I.MainMap.CellToWorld(cellPos);
            SetPieceWorldPosition(worldPos);
        }

        /// <summary>
        /// 设置棋子位置
        /// </summary>
        /// <param name="worldPos"></param>
        public void SetPieceWorldPosition(Vector3 worldPos)
        {
            transform.position = worldPos;
        }

        #region UI交互事件响应

        /// <summary>
        /// 左键点击
        /// </summary>
        /// <param name="button">鼠标按键类型</param>
        private void OnLeftPointerClick(PointerEventData.InputButton button)
        {
            MapPieceCtr.I.HandlePieceClick(this);
        }

        #endregion

        #region 选中状态管理

        /// <summary>
        /// 选中棋子
        /// </summary>
        public void OnSelect()
        {
            m_PieceSelectSign.color = new Color(1, 1, 1, 1);
        }

        /// <summary>
        /// 取消选中棋子
        /// </summary>
        public void OnDeselect()
        {
            m_PieceSelectSign.color = new Color(1, 1, 1, 0);
        }

        #endregion
    }
}