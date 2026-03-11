using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Cfg
{
    [CreateAssetMenu(fileName = "PieceCfg", menuName = "游戏数值/棋子配置")]
    public class PieceCfg : ScriptableObject
    {
        #region 基础信息
        /// <summary>
        /// 棋子ID
        /// </summary>
        public string Id;

        /// <summary>
        /// 棋子名称
        /// </summary>
        public string Name;
        #endregion

        #region ECS配置
        /// <summary>
        /// 组件配置列表
        /// </summary>
        [SerializeReference]
        public List<PieceComBase> ComponentConfigs = new List<PieceComBase>();
        #endregion
    }

    #region Component 配置基类和枚举

    /// <summary>
    /// 棋子组件类型枚举
    /// </summary>
    public enum PieceComType
    {
        /// <summary>基础，棋子基础数据</summary>
        Basic,

        /// <summary>移动，在地图上移动程度的能力</summary>
        Move,

        /// <summary> 升级，提升棋子等级程度的能力</summary>
        LevelUp,
        /// <summary>战斗，伤害其他棋子程度的能力</summary>
        Battle,
        /// <summary>装备，装备配置武器、护甲等装备程度的能力</summary>
        Equipment,
        /// <summary>建造，改变地块程度的能力</summary>
        Build
    }

    /// <summary>
    /// 棋子组件配置基类
    /// </summary>
    [Serializable]
    public abstract class PieceComBase
    {
        /// <summary>
        /// 组件类型
        /// </summary>
        public abstract PieceComType ComType { get; }

        /// <summary>
        /// 组件名称
        /// </summary>
        public abstract string ComName { get; }

        /// <summary>
        /// 对应的运行时组件类型，用于通过反射创建组件实例
        /// 子类需要重写此属性以关联对应的运行时组件
        /// </summary>
        public abstract Type CompType { get; }

        /// <summary>
        /// 依赖的组件类型列表，如果一个组件依赖于其他组件，则需要将其他组件的类型添加到依赖列表中
        /// </summary>
        public virtual List<PieceComType> DependList { get; } = new List<PieceComType>();
    }

    #endregion
}

/*
棋子使用 ECS 框架编写，所有“组件”都代表一种“能力”
组件配置文件中，每个组件都对应一个类，类中包含组件的名称、类型、数值等属性
组件的类型枚举在 PieceComType 枚举中定义
组件的名称在 ComName 属性中定义
组件的数值在各个组件类中定义
组件的配置文件中，每个组件都对应一个类，类中包含组件的名称、类型、数值等属性
组件的类型枚举在 PieceComType 枚举中定义
组件的名称在 ComName 属性中定义
组件的数值在各个组件类中定义
*/
