using System;
using System.Collections.Generic;
using System.Xml;
using System.Xml.Serialization;
using Demo.XmlUtil;
using UnityEngine;

namespace Demo.Map
{
    [Serializable]
    [XmlType("MapItemData")]
    public class MapItemData
    {
        /// <summary>
        /// 无参构造函数（XML 序列化要求）
        /// </summary>
        public MapItemData()
        {
            m_position = Vector2Int.zero;
            m_terrainDataList = new List<MapBlockItemData>();
        }

        [SerializeField]
        private Vector2Int m_position;
        [XmlIgnore]
        public Vector2Int Position { get => m_position; set => m_position = value; }

        [XmlElement("Position")]
        public XmlVector XmlPosition { get => m_position; set => m_position = value.ToVector2Int(); }



        [SerializeField]
        private List<MapBlockItemData> m_terrainDataList = new();

        [XmlIgnore]
        public List<MapBlockItemData> TerrainDataList => m_terrainDataList;

        [XmlArray("TerrainDataList")]
        [XmlArrayItem("TerrainData")]
        public List<MapBlockItemData> XmlTerrainDataList { get => m_terrainDataList; set => m_terrainDataList = value; }

        #region 地块数据操作
        /// <summary>
        /// 设置或更新地形数据，会覆盖同类，所以请注意外部判重
        /// </summary>
        /// <param name="mapBlockData">地形数据</param>
        public void SetMapBlockData(MapBlockItemData mapBlockData)
        {
            if (m_terrainDataList == null)
            {
                m_terrainDataList = new List<MapBlockItemData>();
            }

            // 查找是否已存在需要替换的数据
            int existingIndex = FindMatchingTerrainDataIndex(mapBlockData);

            if (existingIndex >= 0)
            {
                // 更新现有的
                m_terrainDataList[existingIndex] = mapBlockData;
            }
            else
            {
                // 添加新的
                m_terrainDataList.Add(mapBlockData);
            }
        }

        /// <summary>
        /// 移除指定的地块数据
        /// </summary>
        /// <param name="mapBlockData">地块数据</param>
        /// <returns>是否成功移除</returns>
        public bool RemoveMapBlockData(MapBlockItemData mapBlockData)
        {
            if (m_terrainDataList == null) return false;
            return m_terrainDataList.Remove(mapBlockData);
        }

        /// <summary>
        /// 移除指定的地块数据
        /// </summary>
        /// <param name="layer">地图层级</param>
        /// <param name="terrainId">地块ID</param>
        /// <param name="direction">连接方向（仅边类地块需要）</param>
        /// <returns>是否成功移除</returns>
        public bool RemoveOppositeMapBlockData(MapBlockItemData mapBlockData)
        {
            if (mapBlockData == null) return false;
            var targetDirection = HexMapUtil.GetOppositeDirection(mapBlockData.ConnectDirection);
            mapBlockData.ConnectDirection = targetDirection;
            return RemoveMapBlockData(mapBlockData);
        }

        /// <summary>
        /// 移除指定的地形数据
        /// </summary>
        /// <param name="layer">地图层级</param>
        /// <param name="terrainId">地块ID</param>
        /// <param name="direction">连接方向（仅边类地块需要）</param>
        /// <returns>是否成功移除</returns>
        public bool RemoveMapBlockData(MapLayerEnum layer, string terrainId, MapBlockDirectionEnum? direction = null)
        {
            if (m_terrainDataList == null) return false;

            for (int i = m_terrainDataList.Count - 1; i >= 0; i--)
            {
                var data = m_terrainDataList[i];

                // 匹配层级和ID
                if (data.Type == layer && data.TerrainId == terrainId)
                {
                    // 如果指定了方向，还需要匹配方向
                    if (direction.HasValue)
                    {
                        if (data.ConnectDirection == direction.Value)
                        {
                            m_terrainDataList.RemoveAt(i);
                            return true;
                        }
                    }
                    else
                    {
                        // 没有指定方向，移除所有匹配的
                        m_terrainDataList.RemoveAt(i);
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// 查找匹配的地形数据索引
        /// </summary>
        public int FindMatchingTerrainDataIndex(MapBlockItemData terrainData)
        {
            for (int i = 0; i < m_terrainDataList.Count; i++)
            {
                if (m_terrainDataList[i] == terrainData)
                {
                    return i;
                }
            }
            return -1;
        }
        #endregion

        /// <summary>
        /// 重写ToString方法用于调试.
        /// </summary>
        /// <returns>字符串表示</returns>
        public override string ToString()
        {
            string result = $"Position: ({m_position.x}, {m_position.y})\n";
            result += "TerrainData:\n";
            if (m_terrainDataList != null)
            {
                foreach (var terrainData in m_terrainDataList)
                {
                    result += $"  {terrainData.Type}: {terrainData}\n";
                }
            }
            else
            {
                result += "  (无地形数据)\n";
            }
            return result;
        }
    }

    /// <summary>
    /// 地图上的地块数据
    /// </summary>
    [Serializable]
    [XmlType("TerrainData")]
    public class MapBlockItemData
    {
        /// <summary>
        /// 无参构造函数（XML 序列化要求）
        /// </summary>
        public MapBlockItemData()
        {
            Type = MapLayerEnum.None;
            TerrainId = string.Empty;
            TerrainType = MapBlockTypeEnum.Center;
            ConnectDirection = MapBlockDirectionEnum.NW;
        }

        [XmlElement("Type")]
        public MapLayerEnum Type;

        [XmlElement("TerrainId")]
        public string TerrainId;

        [XmlElement("TerrainType")]
        public MapBlockTypeEnum TerrainType;

        /// <summary>
        /// 连接方向，如果这是个针对边的地图元素，那么就要指定连接方向
        /// </summary>
        [XmlElement("ConnectDirection")]
        public MapBlockDirectionEnum ConnectDirection;

        #region 相等性比较

        /// <summary>
        /// 判断两个地形数据是否相等（用于替换判断）
        /// Center 类型：同一层级的 Center 类型即相等
        /// Edge/Edge_Center 类型：需要 层级+ID+方向 都相同
        /// </summary>
        public static bool operator ==(MapBlockItemData left, MapBlockItemData right)
        {
            if (ReferenceEquals(left, right)) return true;
            if (left is null || right is null) return false;

            // 层级必须相同
            if (left.Type != right.Type) return false;

            // 根据地块类型判断
            if (left.TerrainType == MapBlockTypeEnum.Center)
            {
                // Center 类型：同一层级的 Center 类型即匹配
                return right.TerrainType == MapBlockTypeEnum.Center;
            }
            else if (left.TerrainType == MapBlockTypeEnum.Edge ||
                     left.TerrainType == MapBlockTypeEnum.Edge_Center)
            {
                // Edge 类型：需要 层级+ID+方向 都相同
                return (right.TerrainType == MapBlockTypeEnum.Edge ||
                        right.TerrainType == MapBlockTypeEnum.Edge_Center) &&
                       left.TerrainId == right.TerrainId &&
                       left.ConnectDirection == right.ConnectDirection;
            }

            return false;
        }

        /// <summary>
        /// 判断两个地形数据是否不相等
        /// </summary>
        public static bool operator !=(MapBlockItemData left, MapBlockItemData right)
        {
            return !(left == right);
        }

        /// <summary>
        /// 重写 Equals 方法
        /// </summary>
        public override bool Equals(object obj)
        {
            return obj is MapBlockItemData other && this == other;
        }

        /// <summary>
        /// 重写 GetHashCode 方法
        /// </summary>
        public override int GetHashCode()
        {
            unchecked
            {
                int hash = Type.GetHashCode();
                if (TerrainType == MapBlockTypeEnum.Center)
                {
                    // Center 类型：只使用层级
                    return hash;
                }
                else
                {
                    // Edge 类型：使用层级+ID+方向
                    hash = (hash * 397) ^ (TerrainId?.GetHashCode() ?? 0);
                    hash = (hash * 397) ^ ConnectDirection.GetHashCode();
                    return hash;
                }
            }
        }

        #endregion

        public override string ToString()
        {
            string result = $"ID:{TerrainId}, 类型:{TerrainType}";
            if (TerrainType == MapBlockTypeEnum.Edge || TerrainType == MapBlockTypeEnum.Edge_Center)
            {
                result += $", 方向:{ConnectDirection}";
            }
            return result;
        }
    }
}