using System.Collections.Generic;
using System.Diagnostics;
using System.Xml.Serialization;
using Cfg;
using Demo.XmlUtil;

namespace Demo.Piece
{
    public class PieceMoveComp : BasePieceComp<PieceComMove, PieceComMoveSaveData>
    {
        public override PieceComType ComType => PieceComType.Move;

        /// <summary>
        /// 当前剩余移动力
        /// </summary>
        public float CurMOV => SaveData.CurMOV;

        /// <summary>
        /// 是否可以移动
        /// </summary>
        public bool CanMove => CurMOV > 0;

        /// <summary>
        /// 创建新的基础组件存档数据
        /// </summary>
        public override PieceComMoveSaveData CreateNewSaveData()
        {
            var saveData = base.CreateNewSaveData();
            saveData.CurMOV = Cfg.MOV;
            return saveData;
        }

        public override void InitComp(PieceEntity entity)
        {
            base.InitComp(entity);
            entity.RegisterActionItem(new PieceActionItem
            {
                ActionId = "Demo.Move",
                DisplayName = "移动",
                ActionHandler = HandleMoveAction,
                CanActionHandler = () => CanMove
            });
            entity.RegisterActionItem(new PieceActionItem
            {
                ActionId = "Demo.Debug1",
                DisplayName = "测试1",
                ActionHandler = () => UnityEngine.Debug.Log("测试1"),
                CanActionHandler = () => true
            });
        }

        /// <summary>
        /// 设置当前剩余移动力
        /// </summary>
        /// <param name="curMOV"></param>
        public void SetCurMOV(float curMOV)
        {
            SaveData.CurMOV = curMOV;
        }

        /// <summary>
        /// 进入移动行动
        /// </summary>
        private void HandleMoveAction()
        {
            MapPieceCtrSFM.I.EnterSubState<PieceMoveState_Start>();
        }
    }

    /// <summary>
    /// 移动组件存档数据
    /// </summary>
    public class PieceComMoveSaveData : BasePieceCompSaveData
    {
        /// <summary>
        /// 当前剩余移动力
        /// </summary>
        [XmlElement("CurMOV")]
        public float CurMOV { get; set; } = 0f;
    }
}

