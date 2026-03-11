using System;
using System.Collections.Generic;
using Demo.Piece;

namespace Cfg
{
    /// <summary>
    /// 战斗组件配置
    /// </summary>
    [Serializable]
    public class PieceComBattle : PieceComBase
    {
        public override PieceComType ComType => PieceComType.Battle;

        public override Type CompType => typeof(PieceBattleComp);

        public override string ComName => "战斗能力";

        public override List<PieceComType> DependList { get; } = new List<PieceComType>() { PieceComType.Equipment };

        /// <summary>
        /// 基础战斗效能
        /// </summary>
        [PieceComField("基础战斗效能", Tooltip = "衡量棋子基础战斗效能的值")]
        public int BEFT;

        /// <summary>
        /// 攻击范围
        /// </summary>
        [PieceComField("攻击范围", Tooltip = "棋子攻击范围，但是可能会被视野阻挡。大于1的距离为“远程攻击”，不会触发敌人反击")]
        public int RANGE = 1;

        /// <summary>
        /// 最大跟进距离
        /// </summary>
        [PieceComField("最大跟进距离", Tooltip = "打出一次“敌方后撤（R）”战果后，可以追击的距离")]
        public int MFD = 1;

        /// <summary>
        /// 控制区半径
        /// </summary>
        [PieceComField("控制区半径", Tooltip = "棋子控制区的半径")]
        public int ZOC = 1;
    }

    /*
    * 这里的数值代表一个部队在没有任何护具，赤手空拳的情况下的战斗能力。
    * 后续如果拥有装备，那么会进行对应修正。
    */
}

