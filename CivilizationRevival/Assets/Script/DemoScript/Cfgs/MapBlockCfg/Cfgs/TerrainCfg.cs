using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Demo.Map;

namespace Cfg
{
    /// <summary>
    /// 地形配置
    /// 说明：继承自 MapBlockCfg 基类，使用 List 形式配置数值项
    /// 创建时会自动在列表中添加常用的修正项，主人只需修改数值即可
    /// 
    /// 基类字段：
    /// - Id: 地块ID
    /// - Name: 地块名称
    /// - terrainType: 地块类型
    /// - terrainLayer: 地块层级
    /// - facilityValues: 地块本格数值列表（基础产出、本格修正等）
    /// - facilityNearbyValues: 地块相邻加成列表（相邻修正等）
    /// </summary>
    [CreateAssetMenu(fileName = "TerrainCfg", menuName = "游戏数值/地形配置")]
    public class TerrainCfg : MapBlockCfg
    {
        [SerializeField, HideInInspector]
        private bool isInitialized = false;  // 标记是否已经初始化

        /// <summary>
        /// 在资源创建或首次加载时初始化默认的修正项列表
        /// </summary>
        private void OnValidate()
        {
            if (!isInitialized)
            {
                InitializeDefaultValues();
                isInitialized = true;
            }
        }

        /// <summary>
        /// 初始化默认的数值列表
        /// 在列表中预先添加常用的修正项，方便配置
        /// </summary>
        private void InitializeDefaultValues()
        {
            // 如果列表已经有内容，说明不是首次创建，跳过初始化
            if (facilityValues.Count > 0 || facilityNearbyValues.Count > 0)
                return;

            // 添加基础产出到本格数值列表
            facilityValues.Add(new MapBlockValueItem 
            { 
                valueType = MapblockValueTypeEnum.Food,  // 粮食产出
                value = 0, 
                calcultMethod = CalcultMethodEnum.Add 
            });
            
            facilityValues.Add(new MapBlockValueItem 
            { 
                valueType = MapblockValueTypeEnum.Mine,  // 矿物产出
                value = 0, 
                calcultMethod = CalcultMethodEnum.Add 
            });
            
            facilityValues.Add(new MapBlockValueItem 
            { 
                valueType = MapblockValueTypeEnum.Comfort,  // 舒适度产出
                value = 0, 
                calcultMethod = CalcultMethodEnum.Add 
            });

            // 添加本格修正到本格数值列表
            facilityValues.Add(new MapBlockValueItem 
            { 
                valueType = MapblockValueTypeEnum.MoveCostFix,  // 移动消耗修正
                value = 1, 
                calcultMethod = CalcultMethodEnum.Add 
            });
            
            facilityValues.Add(new MapBlockValueItem 
            { 
                valueType = MapblockValueTypeEnum.Beauty,  // 本格美观度
                value = 0, 
                calcultMethod = CalcultMethodEnum.Add 
            });
            
            facilityValues.Add(new MapBlockValueItem 
            { 
                valueType = MapblockValueTypeEnum.AgricultureSuitability,  // 农业适宜度
                value = 0, 
                calcultMethod = CalcultMethodEnum.Add 
            });
            
            facilityValues.Add(new MapBlockValueItem 
            { 
                valueType = MapblockValueTypeEnum.IndustrySuitability,  // 工业适宜度
                value = 0, 
                calcultMethod = CalcultMethodEnum.Add 
            });
            
            facilityValues.Add(new MapBlockValueItem 
            { 
                valueType = MapblockValueTypeEnum.ServiceSuitability,  // 第三产业适宜度
                value = 0, 
                calcultMethod = CalcultMethodEnum.Add 
            });
            
            facilityValues.Add(new MapBlockValueItem 
            { 
                valueType = MapblockValueTypeEnum.ResidentSuitability,  // 居民区适宜度
                value = 0, 
                calcultMethod = CalcultMethodEnum.Add 
            });

            // 添加相邻修正到相邻加成列表
            facilityNearbyValues.Add(new MapBlockValueItem 
            { 
                valueType = MapblockValueTypeEnum.Beauty,  // 相邻美观度
                value = 0, 
                calcultMethod = CalcultMethodEnum.Add 
            });
            
            facilityNearbyValues.Add(new MapBlockValueItem 
            { 
                valueType = MapblockValueTypeEnum.AgricultureSuitability,  // 相邻农业适宜度
                value = 0, 
                calcultMethod = CalcultMethodEnum.Add 
            });
            
            facilityNearbyValues.Add(new MapBlockValueItem 
            { 
                valueType = MapblockValueTypeEnum.IndustrySuitability,  // 相邻工业适宜度
                value = 0, 
                calcultMethod = CalcultMethodEnum.Add 
            });
            
            facilityNearbyValues.Add(new MapBlockValueItem 
            { 
                valueType = MapblockValueTypeEnum.ServiceSuitability,  // 相邻第三产业适宜度
                value = 0, 
                calcultMethod = CalcultMethodEnum.Add 
            });
            
            facilityNearbyValues.Add(new MapBlockValueItem 
            { 
                valueType = MapblockValueTypeEnum.ResidentSuitability,  // 相邻居民区适宜度
                value = 0, 
                calcultMethod = CalcultMethodEnum.Add 
            });
        }
    }
}
