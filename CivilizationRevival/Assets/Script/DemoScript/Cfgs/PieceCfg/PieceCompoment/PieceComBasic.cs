using System;
using Demo.Piece;
using UnityEngine;


namespace Cfg
{
    [Serializable]
    public class PieceComBasic : PieceComBase
    {
        public override PieceComType ComType => PieceComType.Basic;

        public override string ComName => "基础能力";

        public override Type CompType => typeof(PieceBasicComp);

        /// <summary>
        /// 棋子生命值
        /// </summary>
        [PieceComField("棋子最大生命值", Tooltip = "棋子生命值如果归零，那么原地去势(什")]

        public float HP;

        /// <summary>
        /// 每回合生命回复比例
        /// </summary>
        [PieceComField("每回合生命回复比例", Tooltip = "衡量每回合生命回复比例的值，10 就是每回合回复10%的生命值")]
        public float HEL = 0f;
    }
}