using System;
using System.Collections.Generic;
using Demo.Piece;

namespace Cfg
{
    /// <summary>
    /// 升级组件配置
    /// </summary>
    [Serializable]
    public class PieceComLevelUp : PieceComBase
    {
        public override PieceComType ComType => PieceComType.LevelUp;

        public override Type CompType => typeof(PieceLevelUpComp);

        public override string ComName => "升级能力";

        /// <summary>
        /// 每级所需经验值列表（从1级到2级开始，索引0表示1->2级所需经验）
        /// </summary>
        [PieceComField("每级所需经验", Tooltip = "每个等级升到下一级所需的经验值。例如：第一个值是1级升到2级所需经验")]
        public List<int> ExpPerLevel = new();

        /// <summary>
        /// 经验获取途径配置列表
        /// </summary>
        [PieceComField("经验获取途径", Tooltip = "配置棋子可以通过哪些方式获取经验，以及每种方式的具体参数")]
        public List<ExpSourceConfig> ExpSources = new();
    }

    /// <summary>
    /// 经验来源类型（普通枚举，不使用 Flags）
    /// </summary>
    public enum ExpSourceType
    {
        /// <summary>参与战斗获得经验</summary>
        Battle,
        
        /// <summary>击杀敌人获得经验</summary>
        Kill,
    }

    /// <summary>
    /// 经验来源配置
    /// </summary>
    [Serializable]
    public class ExpSourceConfig
    {
        /// <summary>
        /// 经验来源类型
        /// </summary>
        [PieceComField("来源类型", Tooltip = "该经验来源的类型")]
        public ExpSourceType SourceType;

        /// <summary>
        /// 倍率
        /// </summary>
        [PieceComField("经验倍率", Tooltip = "经验倍率，用于某些需要根据其他因素计算的经验来源（如击杀经验）")]
        public float Multiplier = 1.0f;
    }
}

