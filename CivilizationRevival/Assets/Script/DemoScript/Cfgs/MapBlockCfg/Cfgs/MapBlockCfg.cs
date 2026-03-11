using System;
using System.Collections;
using System.Collections.Generic;
using Demo.Map;
using UnityEngine;

namespace Cfg
{
    [CreateAssetMenu(fileName = "MapBlockCfg", menuName = "游戏数值/地块配置")]
    public class MapBlockCfg : ScriptableObject
    {
        /// <summary>
        /// 地块ID
        /// </summary>
        [Header("地块ID")]
        public string Id;

        /// <summary>
        /// 地块名称
        /// </summary>
        [Header("地块名称")]
        public string Name;

        /// <summary>
        /// 地块类型
        /// </summary>
        [Header("地块类型")]
        public MapBlockTypeEnum terrainType;

        /// <summary>
        /// 地块层级
        /// </summary>
        [Header("地块层级")]
        public MapLayerEnum terrainLayer;

        /// <summary>
        /// 设施本体数值项
        /// </summary>
        [Header("地块本格数值")]
        public List<MapBlockValueItem> facilityValues = new List<MapBlockValueItem>();

        /// <summary>
        /// 设施加成项
        /// </summary>
        [Header("地块相邻加成")]
        public List<MapBlockValueItem> facilityNearbyValues = new List<MapBlockValueItem>();
    }

    /// <summary>
    /// 地块数值项
    /// </summary>
    [Serializable]
    public class MapBlockValueItem
    {
        /// <summary>
        /// 数值项
        /// </summary>
        public MapblockValueTypeEnum valueType;
        /// <summary>
        /// 数值
        /// </summary>
        public float value;
        /// <summary>
        /// 计算方法
        /// </summary>
        public CalcultMethodEnum calcultMethod;
    }
}
#region 相关设置，后续会转移到更合适的位置

/// <summary>
/// 设施本体数值
/// </summary>
public enum MapblockValueTypeEnum
{
    Health,
    // 基础产出
    Food,  // 粮食产出
    Mine,  // 矿物产出
    Comfort,  // 舒适度产出
    // 修正项（可用于本格或相邻）
    MoveCostFix,  // 移动消耗修正
    Beauty,  // 美观度
    AgricultureSuitability,  // 农业适宜度
    IndustrySuitability,  // 工业适宜度
    ServiceSuitability,  // 第三产业适宜度
    ResidentSuitability,  // 居民区适宜度
}

/// <summary>
/// 计算方法
/// </summary>
public enum CalcultMethodEnum
{
    // 相加 - 所有此项的值进行求和
    Add,
    // 最大相乘 - 选择此项的最大值进行求积
    MultiplyCeli,
    // 最小相乘 - 选择此项的最小值进行求积
    MultiplyFloor,
    // 相加相乘 - 所有此项的值进行求和，然后进行求积
    MultiplyAdd,
    // 固定值 - 将结果固定为此值（已弃用）
    // FixSet
}

/*
* 数值计算方法说明：
* 
* (相加类之和)*(相加相乘类之和 或 最大（最小）相乘) = 结果
* 
* 特殊算法优先级：固定值 > 相加相乘 > 最大（最小）相乘
* 加法运算因为是数值的基础，所以不做限制
* 
* 同种特殊算法，按照地图层级确定优先级，同地图层级，按照 过格心的边 > 边 > 中心 的顺序确定优先级
* 计算时只会使用 1 种特殊算法。
* 特殊算法仅能使用此算法相关的值，固定值使用优先级最高的值。
*/

#endregion