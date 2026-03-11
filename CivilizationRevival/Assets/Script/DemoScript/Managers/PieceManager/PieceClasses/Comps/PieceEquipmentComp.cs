using System.Collections.Generic;
using System.Xml.Serialization;
using Cfg;
using Demo.XmlUtil;

namespace Demo.Piece
{
    public class PieceEquipmentComp : BasePieceComp<PieceComEquipment, PieceEquipmentSaveData>
    {
        public override PieceComType ComType => PieceComType.Equipment;
    }

    /// <summary>
    /// 装备组件存档数据
    /// </summary>
    public class PieceEquipmentSaveData : BasePieceCompSaveData
    {
        /// <summary>
        /// 已装备的装备ID字典（槽位类型 -> 装备ID），使用 XmlDictionary 以支持序列化
        /// </summary>
        [XmlElement("EquippedItems")]
        public XmlDictionary<EquipmentType, string> EquippedItems { get; set; } = new();
    }
}

