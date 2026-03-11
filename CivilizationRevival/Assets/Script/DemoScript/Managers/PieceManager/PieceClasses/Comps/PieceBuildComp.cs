using System.Xml.Serialization;
using Cfg;
using Demo.XmlUtil;

namespace Demo.Piece
{
    public class PieceBuildComp : BasePieceComp<PieceComBuild, PieceBuildSaveData>
    {
        public override PieceComType ComType => PieceComType.Build;
    }

    /// <summary>
    /// 建造组件存档数据
    /// </summary>
    public class PieceBuildSaveData : BasePieceCompSaveData
    {
        /// <summary>
        /// 当前建造进度
        /// </summary>
        [XmlElement("BuildProgress")]
        public float BuildProgress { get; set; } = 0f;
    }
}

