using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;
using Cfg;
using Unity.VisualScripting;
using Utils;
using System;

namespace Demo.Map
{
    /// <summary>
    /// 地图控制器
    /// </summary>
    public class MapView : MonoSingleton<MapView>
    {
        readonly string MAP_SORTING_LAYER_NAME = "Map";

        /// <summary>
        /// Unity 六角格系统的默认 cellSize（基础值）
        /// </summary>
        private static readonly Vector3 BASE_CELL_SIZE = new Vector3(0.8659766f, 1f, 0f);

        /// <summary>
        /// 地图 cellSize 的缩放因子
        /// 根据地块像素尺寸和导入时的 Pixels Per Unit 设置调整
        /// 例如：地块 256*256 像素，导入时每单位 64 像素，则缩放因子 = 256/64 = 4
        /// </summary>
        private static readonly float CELL_SIZE_SCALE = 256 / 64;

        [Header("地图容器")]
        [SerializeField] private GameObject m_mapContainer;

        [Header("地图层管理")]
        private Dictionary<MapLayerEnum, Tilemap> m_tilemaps = new Dictionary<MapLayerEnum, Tilemap>();

        /// <summary>
        /// 主要地图，公用
        /// </summary>
        public Tilemap MainMap { get; private set; } = null;

        override protected void Initialize()
        {
            base.Initialize();
            EventUtil.I.Register<MapEventEnum, MapBlockChangeEventData>(MapEventEnum.MapBlockChange, OnMapBlockChange);
            EventUtil.I.Register<MapEventEnum, MapZoneChangeEventData>(MapEventEnum.ZoneChange, OnZoneChange);
        }

        /// <summary>
        /// 初始化地图
        /// </summary>
        public void InitMap()
        {
            // 从地图中读取数据，并创建地图。
            // 1. 获取地图尺寸
            var mapModel = MapModel.I;
            if (mapModel.MapSize.x <= 0 || mapModel.MapSize.y <= 0)
            {
                Debug.LogError("[MapCtr] 地图尺寸无效，无法初始化地图！");
                return;
            }

            Debug.Log($"[MapCtr] 🗺️ 开始初始化地图，尺寸: {mapModel.MapSize.x} x {mapModel.MapSize.y}");

            // 2. 创建根据尺寸创建地图，要求地图中心为 <0,0>
            CreateMapContainer();

            // 2. 创建基础地图层（显示地图范围）
            CreateBaseMapLayer();

            // 3. 根据地图数据填充瓦片，在放置地块时检查并创建对应的地图层
            FillMapWithTiles();

            Debug.Log("[MapCtr] ✅ 地图初始化完成！");
        }

        /// <summary>
        /// 判定指定坐标是否在地图范围内
        /// </summary>
        /// <param name="pos">Tilemap坐标</param>
        /// <returns>是否在地图范围内</returns>
        public bool CheckIsPositionInMap(Vector3 pos)
        {
            var mapModel = MapModel.I;
            if (mapModel.MapSize.x <= 0 || mapModel.MapSize.y <= 0) return false;

            // 计算地图边界（与 CreateBaseMapLayer 保持一致）
            int offsetX = -mapModel.MapSize.x / 2;
            int offsetY = -mapModel.MapSize.y / 2;

            int x = (int)pos.x;
            int y = (int)pos.y;

            return x >= offsetX && x < offsetX + mapModel.MapSize.x &&
                   y >= offsetY && y < offsetY + mapModel.MapSize.y;
        }

        #region 地图块更新
        /// <summary>
        /// 从指定位置开始递归更新地图块显示
        /// </summary>
        /// <param name="position"></param>
        private void UpdateMapBlockFromPosition(Vector2Int position)
        {
            var todoList = new Queue<Vector2Int>();
            var doneList = new HashSet<Vector2Int>();

            todoList.Enqueue(position);

            // 广度优先，对修改的当前地块与所有其他关联地块进行更新
            Debug.Log("================ 开始更新地图块 ==================");

            while (todoList.Count > 0)
            {
                var currentPosition = todoList.Dequeue();
                var isChanged = UpdateSingleMapBlockAt(currentPosition);
                doneList.Add(currentPosition);
                Debug.Log($"[MapCtr] 🗺️ 更新地块: {currentPosition}，是否存在更新: {isChanged}");
                if (isChanged)
                {
                    var neighborList = HexMapUtil.GetAllNeighborPositions(currentPosition);
                    foreach (var neighbor in neighborList)
                    {
                        if (doneList.Contains(neighbor)) continue;
                        todoList.Enqueue(neighbor);
                    }
                }
            }

            Debug.Log("================ 更新地图块完成 ==================");
        }

        /// <summary>
        /// 更新单个地块显示（增量更新，只更新变化的部分）
        /// </summary>
        /// <param name="position">地图位置</param>
        /// <returns>是否存在更新</returns>
        private bool UpdateSingleMapBlockAt(Vector2Int position)
        {
            var mapData = MapModel.I.GetMapItemDataAt(position);
            if (mapData == null)
            {
                // 数据为空，清除该位置所有瓦片
                ClearTilesAtPosition(position);
                return true;
            }

            // 是否更新过
            var hasUpdata = false;

            // 收集当前位置的所有瓦片名称（遍历所有 z 层）
            var currentTiles = new Dictionary<string, Tuple<Vector3Int, MapLayerEnum>>();
            foreach (var kvp in m_tilemaps)
            {
                var tilemap = kvp.Value;
                // 遍历所有可能的 z 层（0-5，对应6个方向）
                for (int z = 0; z < 6; z++)
                {
                    Vector3Int tilePos = new Vector3Int(position.x, position.y, z);
                    var tile = tilemap.GetTile(tilePos);
                    if (tile != null)
                    {
                        currentTiles[tile.name] = new Tuple<Vector3Int, MapLayerEnum>(tilePos, kvp.Key);
                    }
                }
            }

            // 开始检索是否需要更新
            mapData.TerrainDataList.ForEach(terrainData =>
            {
                var tileName = MapAssetUtil.I.GetTileName(terrainData.TerrainId, terrainData.TerrainType, terrainData.ConnectDirection);
                // 存在需要的瓦片，跳过
                if (currentTiles.ContainsKey(tileName))
                {
                    currentTiles.Remove(tileName);
                    return;
                }

                // 不存在需要的瓦片，需要创建并放置
                if (PlaceMapBlockAtPosition(position, terrainData))
                {
                    hasUpdata = true;
                }
            });

            // 移除多余的瓦片
            if (currentTiles.Count > 0)
            {
                foreach (var kvp in currentTiles)
                {
                    // 移除瓦片
                    m_tilemaps[kvp.Value.Item2].SetTile(kvp.Value.Item1, null);
                    hasUpdata = true;
                }
            }

            return hasUpdata;
        }
        #endregion

        #region 地图渲染

        /// <summary>
        /// 创建地图容器和Grid组件
        /// </summary>
        private void CreateMapContainer()
        {
            var grid = m_mapContainer.GetComponent<Grid>();
            if (grid == null)
            {
                grid = m_mapContainer.AddComponent<Grid>();

                // 3. 地图为点朝上的六边形瓦片地图，请注意。
                grid.cellLayout = GridLayout.CellLayout.Hexagon;
                grid.cellSwizzle = GridLayout.CellSwizzle.XYZ;
                // 使用Unity六角格系统的默认设置，应用缩放因子
                grid.cellSize = BASE_CELL_SIZE * CELL_SIZE_SCALE;
                // 注意：六边形布局不支持设置 cellGap

                // 设置地图容器位置，使地图中心在(0,0)
                m_mapContainer.transform.position = Vector3.zero;

                Debug.Log("[MapCtr] 🗺️ 创建了新的地图容器，使用六边形瓦片布局");
            }
        }


        /// <summary>
        /// 创建基础地图层，用于显示地图范围
        /// </summary>
        private void CreateBaseMapLayer()
        {
            var mapModel = MapModel.I;
            if (mapModel.MapSize.x <= 0 || mapModel.MapSize.y <= 0) return;

            // 创建基础地图层GameObject
            GameObject baseMapObj = new GameObject("BaseMapLayer");
            baseMapObj.transform.SetParent(m_mapContainer.transform);

            var baseMapTilemap = baseMapObj.AddComponent<Tilemap>();
            var baseMapRenderer = baseMapObj.AddComponent<TilemapRenderer>();
            baseMapObj.AddComponent<TilemapCollider2D>();

            baseMapTilemap.tileAnchor = new Vector3(0f, 0f, 0f);
            baseMapRenderer.sortingOrder = -1; // 最底层
            baseMapRenderer.sortingLayerName = MAP_SORTING_LAYER_NAME; // 将显示层设置为地图专属


            // 创建全白的默认瓦片（使用 MapAssetUtil）
            var baseMapTile = MapAssetUtil.I.CreateWhiteTile();

            // 计算地图偏移，使地图中心在(0,0)
            int offsetX = -mapModel.MapSize.x / 2;
            int offsetY = -mapModel.MapSize.y / 2;

            // 填充整个地图范围
            for (int x = 0; x < mapModel.MapSize.x; x++)
            {
                for (int y = 0; y < mapModel.MapSize.y; y++)
                {
                    Vector3Int tilemapPosition = new Vector3Int(offsetX + x, offsetY + y, 0);
                    baseMapTilemap.SetTile(tilemapPosition, baseMapTile);
                }
            }

            if (MainMap != null && !MainMap.IsDestroyed())
            {
                GameObject.Destroy(MainMap.gameObject);
            }
            MainMap = baseMapTilemap;

            Debug.Log($"[MapCtr] 🗺️ 基础地图层已创建，覆盖范围: X({offsetX} 到 {offsetX + mapModel.MapSize.x - 1}), Y({offsetY} 到 {offsetY + mapModel.MapSize.y - 1})");
        }

        /// <summary>
        /// 为特定地形类型创建Tilemap
        /// </summary>
        private void CreateTilemapForTerrainType(MapLayerEnum terrainType)
        {
            GameObject tilemapObj = new GameObject($"Tilemap_{terrainType}");
            tilemapObj.transform.SetParent(m_mapContainer.transform);

            var tilemap = tilemapObj.AddComponent<Tilemap>();
            var renderer = tilemapObj.AddComponent<TilemapRenderer>();

            tilemap.tileAnchor = new Vector3(0f, 0f, 0f);
            renderer.sortingOrder = GetSortingOrder(terrainType);
            renderer.sortingLayerName = MAP_SORTING_LAYER_NAME; // 将显示层设置为地图专属

            m_tilemaps[terrainType] = tilemap;
        }

        /// <summary>
        /// 根据地图数据填充瓦片
        /// </summary>
        private void FillMapWithTiles()
        {
            var mapModel = MapModel.I;

            // 初始化地图层字典
            if (m_tilemaps == null)
            {
                m_tilemaps = new Dictionary<MapLayerEnum, Tilemap>();
            }

            foreach (var kvp in mapModel.MapItemDataDict)
            {
                var position = kvp.Key;
                PlaceTilesAtPosition(position);
            }

            Debug.Log($"[MapCtr] 🎨 地图瓦片填充完成，共处理 {mapModel.MapItemDataDict.Count} 个地图格");
        }

        /// <summary>
        /// 清除指定位置的所有瓦片
        /// </summary>
        /// <param name="position">地图位置</param>
        private void ClearTilesAtPosition(Vector2Int position)
        {
            // 遍历所有地图层，清除该位置的瓦片
            foreach (var kvp in m_tilemaps)
            {
                var tilemap = kvp.Value;

                // 清除该位置所有 z 层的瓦片（边类地块可能有多个 z 层）
                for (int z = 0; z < 6; z++)
                {
                    Vector3Int tilemapPosition = new Vector3Int(position.x, position.y, z);
                    var tile = tilemap.GetTile(tilemapPosition);
                    tilemap.SetTile(tilemapPosition, null);
                    MapAssetUtil.I.StoreUnusedTile(tile as Tile);
                }
            }
        }

        /// <summary>
        /// 在指定位置放置瓦片
        /// </summary>
        /// <param name="position">地图位置</param>
        private void PlaceTilesAtPosition(Vector2Int position)
        {
            var mapModel = MapModel.I;

            // 从 MapModel 获取该位置的数据
            if (!mapModel.MapItemDataDict.TryGetValue(position, out var mapItemData))
            {
                // 该位置没有数据，无需放置瓦片
                return;
            }

            // 为每个地图格填充对应的地形瓦片
            foreach (var terrainData in mapItemData.TerrainDataList)
            {
                PlaceMapBlockAtPosition(position, terrainData);
            }
        }

        /// <summary>
        /// 获取地图层级的排序顺序
        /// 枚举值顺序：None=0, LandShape=1, PlantCover=2, Facility=3
        /// 排序顺序：LandShape=0, PlantCover=1, Facility=2
        /// </summary>
        private int GetSortingOrder(MapLayerEnum terrainType)
        {
            if (terrainType == MapLayerEnum.None) return -1;
            return (int)terrainType - 1;  // 枚举值减1即为排序顺序
        }

        /// <summary>
        /// 获取地图层级的显示名称
        /// </summary>
        private string GetTerrainTypeDisplayName(MapLayerEnum terrainType)
        {
            switch (terrainType)
            {
                case MapLayerEnum.LandShape: return "地形";
                case MapLayerEnum.PlantCover: return "植被";
                case MapLayerEnum.Facility: return "设施";
                case MapLayerEnum.None: return "无";
                default: return terrainType.ToString();
            }
        }

        #endregion

        #region 地图临时区域渲染
        /// <summary>
        /// 设置临时区域
        /// </summary>
        private void SetTempZone(HashSet<Vector2Int> zoneAreaList)
        {
            var zoneManager = MapZoneManager.I;
            if (zoneManager == null)
            {
                Debug.LogWarning("[MapCtr] MapZoneManager 未初始化，无法设置临时区域");
                return;
            }

            // 重新显示现有的临时区域
            var zoneType = zoneManager.ZoneType;

            if (zoneAreaList == null || zoneAreaList.Count == 0) return;
            if (zoneType == MapZoneTypeEnum.None) return;

            // 为每个区域位置放置瓦片（使用封装的方法）
            int placedCount = 0;
            foreach (var zonePos in zoneAreaList)
            {
                if (!PlaceTempZoneBlockAtPosition(zonePos, zoneType))
                    Debug.LogWarning($"[MapCtr] 无法在位置 {zonePos} 放置临时区域瓦片，类型: {zoneType}");
                else
                    placedCount++;

            }

            Debug.Log($"[MapCtr] 临时区域显示完成，类型: {zoneType}，共放置 {placedCount} 个瓦片");
        }

        /// <summary>
        /// 清除临时区域瓦片
        /// 为了保证性能，此处仅做增量剔除操作
        /// </summary>
        /// <param name="clearZone">需要清除的区域位置集合</param>
        private void ClearTempZoneTilemap(HashSet<Vector2Int> clearZone)
        {
            if (clearZone == null || clearZone.Count == 0)
            {
                return;
            }

            // 检查临时区域地图层是否存在
            if (!m_tilemaps.ContainsKey(MapLayerEnum.TempZone))
            {
                return;
            }

            var tempZoneTilemap = m_tilemaps[MapLayerEnum.TempZone];
            int clearedCount = 0;

            // 清除指定位置的临时区域瓦片（临时区域使用 z 坐标为 0）
            foreach (var pos in clearZone)
            {
                Vector3Int tilemapPosition = new Vector3Int(pos.x, pos.y, 0);
                var tile = tempZoneTilemap.GetTile(tilemapPosition);
                tempZoneTilemap.SetTile(tilemapPosition, null);
                MapAssetUtil.I.StoreUnusedTile(tile as Tile);

                clearedCount++;
            }

            Debug.Log($"[MapCtr] 🗑️ 清除临时区域瓦片完成，共清除 {clearedCount} 个位置");
        }
        /// <summary>
        /// 创建临时区域瓦片
        /// </summary>
        /// <param name="zoneType">临时区域类型</param>
        /// <returns>创建的Tile，失败返回null</returns>
        private Tile CreateTempZoneTile(MapZoneTypeEnum zoneType)
        {
            return MapAssetUtil.I.CreateTempZoneTile(zoneType);
        }
        #endregion
        /// <summary>
        /// 获取瓦片在 Tilemap 中的位置（包含 z 坐标）
        /// Center 类型：z 坐标为 0
        /// Edge/Edge_Center 类型：z 坐标为方向枚举值（0~5）
        /// </summary>
        /// <param name="position">地图位置（Vector2Int）</param>
        /// <param name="terrainType">地块类型</param>
        /// <param name="connectDirection">连接方向（仅 Edge/Edge_Center 类型需要）</param>
        /// <returns>瓦片在 Tilemap 中的位置（Vector3Int）</returns>
        private Vector3Int GetTilemapPosition(Vector2Int position, MapBlockTypeEnum terrainType, MapBlockDirectionEnum connectDirection)
        {
            int zCoord = 0;
            if (terrainType == MapBlockTypeEnum.Edge ||
                terrainType == MapBlockTypeEnum.Edge_Center)
            {
                // 边类地块：使用方向枚举值作为 z 坐标（0~5）
                zCoord = (int)connectDirection;
            }

            return new Vector3Int(position.x, position.y, zCoord);
        }

        /// <summary>
        /// 在指定位置放置瓦片
        /// 根据地形数据创建瓦片并设置到对应的 Tilemap
        /// </summary>
        /// <param name="position">地图位置（Vector2Int）</param>
        /// <param name="terrainData">地形数据</param>
        /// <returns>是否成功放置</returns>
        private bool PlaceMapBlockAtPosition(Vector2Int position, MapBlockItemData terrainData)
        {
            if (terrainData == null) return false;

            // 创建瓦片
            var tile = MapAssetUtil.I.CreateTileForElement(
                terrainData.Type,
                terrainData.TerrainId,
                terrainData.TerrainType,
                terrainData.ConnectDirection);

            if (tile == null) return false;

            // 计算瓦片在 Tilemap 中的位置（包含 z 坐标）
            Vector3Int tilemapPosition = GetTilemapPosition(position, terrainData.TerrainType, terrainData.ConnectDirection);

            PlaceTileAtPosition(tilemapPosition, terrainData.Type, tile);
            return true;
        }

        /// <summary>
        /// 在指定位置放置临时区域瓦片
        /// </summary>
        /// <param name="position">地图位置（Vector2Int）</param>
        /// <param name="zoneType">临时区域类型</param>
        /// <returns>是否成功放置</returns>
        private bool PlaceTempZoneBlockAtPosition(Vector2Int position, MapZoneTypeEnum zoneType)
        {
            Vector3Int tilemapPosition = new Vector3Int(position.x, position.y, 0);

            var tempZoneTile = CreateTempZoneTile(zoneType);
            if (tempZoneTile == null) return false;
            PlaceTileAtPosition(tilemapPosition, MapLayerEnum.TempZone, tempZoneTile);
            return true;
        }

        /// <summary>
        /// 在指定位置放置瓦片
        /// </summary>
        /// <param name="position">瓦片位置（Vector3Int）</param>
        /// <param name="terrainType">地图层级</param>
        /// <param name="tile">瓦片</param>
        private void PlaceTileAtPosition(Vector3Int position, MapLayerEnum terrainType, Tile tile)
        {
            // 检查对应地图层是否存在，不存在则创建
            if (!m_tilemaps.ContainsKey(terrainType))
            {
                CreateTilemapForTerrainType(terrainType);
                Debug.Log($"[MapCtr] 🗺️ 创建了地图层: {GetTerrainTypeDisplayName(terrainType)}");
            }

            // 设置瓦片到 Tilemap
            m_tilemaps[terrainType].SetTile(position, tile);
        }

        /// <summary>
        /// 地图块变化事件处理
        /// 当地图块发生变化时，更新对应位置的瓦片显示
        /// </summary>
        /// <param name="data">事件数据，包含变化的位置</param>
        private void OnMapBlockChange(in MapBlockChangeEventData data)
        {
            if (m_tilemaps == null || m_tilemaps.Count == 0)
            {
                // 地图层尚未初始化，忽略事件
                return;
            }

            // 递归更新当前位置与所有其他关联位置的地图
            UpdateMapBlockFromPosition(data.Position);
        }

        /// <summary>
        /// 临时区域变化事件处理
        /// 当地图临时区域发生变化时，更新临时区域显示
        /// </summary>
        private void OnZoneChange(in MapZoneChangeEventData data)
        {
            Debug.Log("[MapCtr] 🗺️ 临时区域变化，开始更新临时区域显示");
            ClearTempZoneTilemap(data.DelZoneArea);
            SetTempZone(data.AddZoneArea);
        }
    }
}
