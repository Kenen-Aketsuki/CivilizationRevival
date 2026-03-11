using System.Xml.Serialization;
using Cfg;
using Demo.XmlUtil;

namespace Demo.Piece
{
    public class PieceLevelUpComp : BasePieceComp<PieceComLevelUp, PieceLevelUpSaveData>
    {
        public override PieceComType ComType => PieceComType.LevelUp;
    }

    /// <summary>
    /// 升级组件存档数据
    /// </summary>
    public class PieceLevelUpSaveData : BasePieceCompSaveData
    {
        /// <summary>
        /// 当前等级
        /// </summary>
        [XmlElement("CurLevel")]
        public int CurLevel { get; set; } = 1;

        /// <summary>
        /// 当前经验值
        /// </summary>
        [XmlElement("CurExp")]
        public int CurExp { get; set; } = 0;
    }
}

