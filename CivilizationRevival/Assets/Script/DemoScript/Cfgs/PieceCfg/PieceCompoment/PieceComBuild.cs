using System;
using Demo.Piece;

namespace Cfg
{
    /// <summary>
    /// 建造组件配置
    /// </summary>
    [Serializable]
    public class PieceComBuild : PieceComBase
    {
        public override PieceComType ComType => PieceComType.Build;

        public override Type CompType => typeof(PieceBuildComp);

        public override string ComName => "建造能力";

        /// <summary>
        /// 建造速度
        /// </summary>
        [PieceComField("建造速度", Tooltip = "衡量棋子建造能力的值")]
        public float BuildSpeed = 1f;
    }
}

