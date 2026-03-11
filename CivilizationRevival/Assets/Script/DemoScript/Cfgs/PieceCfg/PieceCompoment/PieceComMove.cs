using System;
using System.Xml.Serialization;
using Demo.Piece;

namespace Cfg
{
    /// <summary>
    /// 移动组件配置
    /// </summary>
    [Serializable]
    public class PieceComMove : PieceComBase
    {
        public override PieceComType ComType => PieceComType.Move;

        public override Type CompType => typeof(PieceMoveComp);

        public override string ComName => "移动能力";

        /// <summary>
        /// 移动力
        /// </summary>
        [PieceComField("移动力", Tooltip = "衡量棋子移动能力的值")]
        public float MOV;
    }
}

