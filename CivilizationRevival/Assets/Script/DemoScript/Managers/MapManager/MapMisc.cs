using System.Collections.Generic;
using UnityEngine;

namespace Demo.Map
{
    /// <summary>
    /// 地块变化事件数据
    /// </summary>
    public struct MapBlockChangeEventData
    {
        /// <summary> 发生更新的地块位置 </summary>
        public Vector2Int Position;
    }

    /// <summary>
    /// 临时区域变化事件数据
    /// </summary>
    public struct MapZoneChangeEventData
    {
        /// <summary> 删除的临时区域地块位置 </summary>
        public HashSet<Vector2Int> DelZoneArea;
        /// <summary> 新增的临时区域地块位置 </summary>
        public HashSet<Vector2Int> AddZoneArea;
    }

    public struct MapPosSelectEventData
    {
        /// <summary>
        /// 之前选中的位置
        /// </summary>
        public Vector3Int? PrevPos;

        /// <summary>
        /// 当前选中的位置
        /// </summary>
        public Vector3Int? CurrentPos;
    }

    /// <summary>
    /// 地图事件类型
    /// </summary>
    public enum MapEventEnum
    {
        MapBlockChange, // 地块变化，用于界面更新
        ZoneChange, // 临时区域变化，用于界面更新
        PosSelectChange, // 位置选择变化，用于界面更新
        MapClickL, // 地图点击
    }

    /// <summary>
    /// 临时区域地块数据
    /// </summary>
    public struct MapZoneMapBlockData
    {
        public Vector2Int Position;
        public MapZoneTypeEnum ZoneType;
    }

    /// <summary>
    /// 地图元素的互斥组，每个地图格上相同互斥组的元素只能存在一个
    /// </summary>
    public enum MapLayerEnum
    {
        None,
        LandShape, // 地形
        PlantCover, // 植被
        Facility, // 设施
        TempZone, // 临时区域，临时显示之用
    }

    /// <summary>
    /// 地块类型
    /// </summary>
    public enum MapBlockTypeEnum
    {
        // 完整占据一个格子的
        Center,
        // 纯边缘类，如城墙、河流
        Edge,
        // 过中心的边缘类，如各种道路
        Edge_Center
    }

    /// <summary>
    /// 地图地块方向枚举
    /// </summary>
    public enum MapBlockDirectionEnum
    {
        NW, // 西北(左上)
        NE, // 东北(右上)
        E, // 东(右)
        SE, // 东南(右下)
        SW, // 西南(左下)
        W, // 西(左)
    }

    public enum MapZoneTypeEnum
    {
        None,
        ZoneOfCtrl,// 控制区 ZOC
        MoveRange, // 可移动区域
    }
}