using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Demo.Map
{
    /// <summary>
    /// 六边形地图工具类
    /// 提供方向计算、相邻格子计算等公共功能
    /// </summary>
    public static class HexMapUtil
    {
        /// <summary>
        /// 方向对应关系：每个方向的对向
        /// </summary>
        public static readonly Dictionary<MapBlockDirectionEnum, MapBlockDirectionEnum> OppositeDirections = new Dictionary<MapBlockDirectionEnum, MapBlockDirectionEnum>
        {
            { MapBlockDirectionEnum.NW, MapBlockDirectionEnum.SE },
            { MapBlockDirectionEnum.NE, MapBlockDirectionEnum.SW },
            { MapBlockDirectionEnum.E, MapBlockDirectionEnum.W },
            { MapBlockDirectionEnum.SE, MapBlockDirectionEnum.NW },
            { MapBlockDirectionEnum.SW, MapBlockDirectionEnum.NE },
            { MapBlockDirectionEnum.W, MapBlockDirectionEnum.E }
        };

        /// <summary>
        /// 六边形相邻偏移量（点朝上的六边形，odd-r布局）
        /// 根据行的奇偶性，相邻格子的偏移量不同
        /// </summary>
        public static readonly Dictionary<MapBlockDirectionEnum, Vector2Int[]> HexNeighborOffsets = new Dictionary<MapBlockDirectionEnum, Vector2Int[]>
        {
            // [0] 是偶数行的偏移，[1] 是奇数行的偏移
            { MapBlockDirectionEnum.NW, new Vector2Int[] { new Vector2Int(-1, 1), new Vector2Int(0, 1) } },
            { MapBlockDirectionEnum.NE, new Vector2Int[] { new Vector2Int(0, 1), new Vector2Int(1, 1) } },
            { MapBlockDirectionEnum.E, new Vector2Int[] { new Vector2Int(1, 0), new Vector2Int(1, 0) } },
            { MapBlockDirectionEnum.SE, new Vector2Int[] { new Vector2Int(0, -1), new Vector2Int(1, -1) } },
            { MapBlockDirectionEnum.SW, new Vector2Int[] { new Vector2Int(-1, -1), new Vector2Int(0, -1) } },
            { MapBlockDirectionEnum.W, new Vector2Int[] { new Vector2Int(-1, 0), new Vector2Int(-1, 0) } }
        };

        /// <summary>
        /// 获取对向方向
        /// </summary>
        /// <param name="direction">原方向</param>
        /// <returns>对向方向</returns>
        public static MapBlockDirectionEnum GetOppositeDirection(MapBlockDirectionEnum direction)
        {
            if (OppositeDirections.TryGetValue(direction, out MapBlockDirectionEnum opposite))
            {
                return opposite;
            }
            Debug.LogWarning($"未找到方向 {direction} 的对向");
            return direction;
        }

        /// <summary>
        /// 获取指定方向的相邻格子位置（六边形坐标系统）
        /// </summary>
        /// <param name="position">当前位置</param>
        /// <param name="direction">方向</param>
        /// <returns>相邻格子位置</returns>
        public static Vector2Int GetNeighborPosition(Vector2Int position, MapBlockDirectionEnum direction)
        {
            if (!HexNeighborOffsets.TryGetValue(direction, out Vector2Int[] offsets))
            {
                Debug.LogWarning($"未找到方向 {direction} 的偏移量配置");
                return position;
            }

            // 根据行的奇偶性选择偏移量
            // odd-r 布局：奇数行向右偏移
            int offsetIndex = (position.y % 2 == 0) ? 0 : 1;
            Vector2Int offset = offsets[offsetIndex];

            return new Vector2Int(position.x + offset.x, position.y + offset.y);
        }

        /// <summary>
        /// 获取所有方向的相邻格子位置列表
        /// </summary>
        /// <param name="position">当前位置</param>
        /// <returns>所有相邻格子位置列表</returns>
        public static List<Vector2Int> GetAllNeighborPositions(Vector2Int position)
        {
            List<Vector2Int> neighbors = new List<Vector2Int>();
            foreach (MapBlockDirectionEnum direction in System.Enum.GetValues(typeof(MapBlockDirectionEnum)))
            {
                neighbors.Add(GetNeighborPosition(position, direction));
            }
            return neighbors;
        }

        /// <summary>
        /// 将世界坐标转换为地图格子坐标
        /// </summary>
        /// <param name="worldPos">世界坐标</param>
        /// <returns>地图格子坐标</returns>
        public static Vector3Int ConvertWorldPosToCellPos(Vector3 worldPos)
        {
            return MapView.I.MainMap.WorldToCell(worldPos);
        }

        /// <summary>
        /// 将地图格子坐标转换为世界坐标
        /// </summary>
        /// <param name="cellPos">地图格子坐标</param>
        /// <returns>世界坐标</returns>
        public static Vector3 ConvertCellPosToWorldPos(Vector3Int cellPos)
        {
            return MapView.I.MainMap.CellToWorld(cellPos);
        }
    }
}