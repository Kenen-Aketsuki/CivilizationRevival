using System;
using System.Collections.Generic;
using Demo.Piece;

namespace Cfg
{
    /// <summary>
    /// 装备组件配置
    /// </summary>
    [Serializable]
    public class PieceComEquipment : PieceComBase
    {
        public override PieceComType ComType => PieceComType.Equipment;

        public override Type CompType => typeof(PieceEquipmentComp);

        public override string ComName => "装备能力";

        /// <summary>
        /// 装备类型列表
        /// </summary>
        [PieceComField("装备类型列表", Tooltip = "棋子可以装备的装备类型列表")]
        public List<EquipmentType> EquipmentTypes = new List<EquipmentType>();
    }


    /// <summary>
    /// 装备类型（槽位）
    /// </summary>
    public enum EquipmentType
    {
        /// <summary>武器</summary>
        Weapon,
        /// <summary>护甲</summary>
        Armor,
        /// <summary>载具</summary>
        Vehicle,
    }
}

