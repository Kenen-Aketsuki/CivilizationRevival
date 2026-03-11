using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using Demo.Map;
using System.Collections.Generic;
using System.Linq;
using Cfg;

namespace Demo.EditorTool
{
    [CustomEditor(typeof(MapData))]
    public class MapEditor : Editor
    {
        // 资源加载已由 MapAssetUtil 统一处理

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

        private MapData mapData;
        private GameObject mapContainer;
        private Dictionary<MapLayerEnum, Tilemap> tilemaps;
        private MapLayerEnum selectedTerrainType = MapLayerEnum.LandShape;
        private string selectedTerrainId = "";
        private MapBlockDirectionEnum selectedDirection = MapBlockDirectionEnum.NW;  // 边类地块的方向

        // 编辑器状态
        private bool isEditing = false;
        private bool showMapBounds = true;
        private bool showTerrainInfo = true;

        // 六边形相关工具方法已移至 HexMapUtil 静态类

        // 地图边界显示
        private List<Vector3> mapBoundaryPoints = new List<Vector3>();
        private Material boundaryMaterial;

        // 当前编辑的地图数据
        private Dictionary<Vector2Int, MapItemData> currentMapData = new();

        private void OnEnable()
        {
            mapData = target as MapData;
            InitializeMapContainer();
            LoadMapData();
        }

        private void OnDisable()
        {
            if (isEditing)
            {
                StopEditing();
            }
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            DrawMapInfo();
            EditorGUILayout.Space();

            DrawMapBoundsSettings();
            EditorGUILayout.Space();

            DrawTerrainSelector();
            EditorGUILayout.Space();

            DrawMapControls();
            EditorGUILayout.Space();

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawMapInfo()
        {
            EditorGUILayout.LabelField("🗺️ 地图信息", EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("地图宽度:", GUILayout.Width(80));
            mapData.width = EditorGUILayout.IntField(mapData.width, GUILayout.Width(100));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("地图高度:", GUILayout.Width(80));
            mapData.height = EditorGUILayout.IntField(mapData.height, GUILayout.Width(100));
            EditorGUILayout.EndHorizontal();

            if (EditorGUI.EndChangeCheck())
            {
                EditorUtility.SetDirty(mapData);
                UpdateMapBounds();
            }

            // 显示地图坐标范围信息
            int offsetX = -(mapData.width / 2);
            int offsetY = -(mapData.height / 2);
            int maxX = offsetX + mapData.width - 1;
            int maxY = offsetY + mapData.height - 1;

            EditorGUILayout.LabelField($"总格子数: {mapData.width * mapData.height}");
            EditorGUILayout.LabelField($"当前数据格子数: {currentMapData.Count}");
            EditorGUILayout.LabelField($"坐标范围: X({offsetX} 到 {maxX}), Y({offsetY} 到 {maxY})");
            EditorGUILayout.LabelField($"地图中心: (0, 0)");
        }

        private void DrawMapBoundsSettings()
        {
            EditorGUILayout.LabelField("🎯 显示设置", EditorStyles.boldLabel);

            showMapBounds = EditorGUILayout.Toggle("显示地图边界", showMapBounds);
            showTerrainInfo = EditorGUILayout.Toggle("显示地形信息", showTerrainInfo);

            if (showMapBounds)
            {
                EditorGUILayout.HelpBox("地图边界将以绿色线条显示在Scene视图中", MessageType.Info);
            }
        }

        private void DrawTerrainSelector()
        {
            EditorGUILayout.LabelField("🏔️ 地形选择", EditorStyles.boldLabel);

            // 地形类型选择
            EditorGUI.BeginChangeCheck();
            selectedTerrainType = (MapLayerEnum)EditorGUILayout.EnumPopup("地形类型:", selectedTerrainType);
            if (EditorGUI.EndChangeCheck())
            {
                UpdateActiveTilemap();
                selectedTerrainId = ""; // 清除选择的地形
            }

            // 地形类型按钮
            EditorGUILayout.BeginHorizontal();
            foreach (MapLayerEnum terrainType in System.Enum.GetValues(typeof(MapLayerEnum)))
            {
                if (terrainType == MapLayerEnum.None) continue;

                GUI.backgroundColor = selectedTerrainType == terrainType ? Color.green : Color.white;
                if (GUILayout.Button(GetTerrainTypeDisplayName(terrainType)))
                {
                    selectedTerrainType = terrainType;
                    UpdateActiveTilemap();
                    selectedTerrainId = "";
                }
                GUI.backgroundColor = Color.white;
            }
            EditorGUILayout.EndHorizontal();

            // 具体地形选择
            if (activeTilemap != null)
            {
                // 显示基础地图层信息
                EditorGUILayout.HelpBox("🗺️ 基础地图层：使用全白sprite显示地图范围，位于最底层", MessageType.Info);

                var terrainConfigs = GetTerrainConfigs();
                if (terrainConfigs.Count > 0)
                {
                    EditorGUILayout.LabelField($"选择地块 ({GetLayerDisplayName(selectedTerrainType)}):");
                    EditorGUILayout.BeginHorizontal();

                    int columns = Mathf.Max(1, Mathf.FloorToInt(EditorGUIUtility.currentViewWidth / 100));
                    int currentColumn = 0;

                    foreach (var config in terrainConfigs)
                    {
                        if (currentColumn >= columns)
                        {
                            EditorGUILayout.EndHorizontal();
                            EditorGUILayout.BeginHorizontal();
                            currentColumn = 0;
                        }

                        // 创建包含地块信息的按钮内容
                        string buttonText = $"{config.Name}\n({config.Id})";

                        GUI.backgroundColor = selectedTerrainId == config.Id ? Color.yellow : Color.white;
                        if (GUILayout.Button(buttonText, GUILayout.Width(90), GUILayout.Height(60)))
                        {
                            selectedTerrainId = config.Id;
                            Debug.Log($"选择了地块: {config.Name} (ID: {config.Id}, 类型: {config.terrainType})");
                        }
                        GUI.backgroundColor = Color.white;
                        currentColumn++;
                    }

                    EditorGUILayout.EndHorizontal();
                }
                else
                {
                    EditorGUILayout.HelpBox($"未找到{GetLayerDisplayName(selectedTerrainType)}配置", MessageType.Warning);
                }

                // 显示当前选择的地形详细信息
                if (!string.IsNullOrEmpty(selectedTerrainId))
                {
                    var selectedConfig = terrainConfigs.FirstOrDefault(config => config.Id == selectedTerrainId);
                    if (selectedConfig != null)
                    {
                        EditorGUILayout.Space();
                        EditorGUILayout.LabelField("当前选择的地形信息:", EditorStyles.boldLabel);
                        EditorGUILayout.LabelField($"ID: {selectedConfig.Id}");
                        EditorGUILayout.LabelField($"名称: {selectedConfig.Name}");
                        EditorGUILayout.LabelField($"地块类型: {selectedConfig.terrainType}");

                        // 如果是边类地块，显示方向选择器
                        if (selectedConfig.terrainType == MapBlockTypeEnum.Edge ||
                            selectedConfig.terrainType == MapBlockTypeEnum.Edge_Center)
                        {
                            EditorGUILayout.Space();
                            EditorGUILayout.LabelField("🧭 方向选择（边类地块）", EditorStyles.boldLabel);
                            selectedDirection = (MapBlockDirectionEnum)EditorGUILayout.EnumPopup("连接方向:", selectedDirection);

                            EditorGUILayout.HelpBox(
                                "边类地块需要指定方向。\n" +
                                "NW=西北, NE=东北, E=东, SE=东南, SW=西南, W=西",
                                MessageType.Info);
                        }
                    }
                }
            }
        }

        private void DrawMapControls()
        {
            EditorGUILayout.LabelField("🎮 地图控制", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            if (!isEditing)
            {
                if (GUILayout.Button("▶️ 开始编辑"))
                {
                    StartEditing();
                }
            }
            else
            {
                if (GUILayout.Button("⏹️ 停止编辑"))
                {
                    StopEditing();
                }
            }

            if (GUILayout.Button("🔄 刷新地图"))
            {
                RefreshMapFromData();
            }

            if (GUILayout.Button("🗑️ 清除地图"))
            {
                ClearMap();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("💾 保存到MapData"))
            {
                SaveToMapData();
            }

            if (GUILayout.Button("📂 从MapData加载"))
            {
                LoadMapData();
            }
            EditorGUILayout.EndHorizontal();

            if (isEditing)
            {
                EditorGUILayout.HelpBox("✅ 编辑模式已激活！在Scene视图中点击Grid格子进行编辑", MessageType.Info);
                EditorGUILayout.HelpBox("编辑流程：点击格子 → 修改数据 → 自动刷新地块显示", MessageType.Info);
                EditorGUILayout.HelpBox($"💡 操作提示：\n• 左键点击：放置选中的地块\n• Shift+左键：删除该位置的 {GetLayerDisplayName(selectedTerrainType)} 类型地块\n• 删除边类地块时会自动删除对向的边类地块", MessageType.Info);
            }
        }

        private void InitializeMapContainer()
        {
            // 查找现有的地图容器
            mapContainer = GameObject.Find("MapEditor_Container");

            // 如果不存在则创建新的
            if (mapContainer == null)
            {
                mapContainer = new GameObject("MapEditor_Container");
                var grid = mapContainer.AddComponent<Grid>();
                grid.cellLayout = GridLayout.CellLayout.Hexagon;
                grid.cellSwizzle = GridLayout.CellSwizzle.XYZ;
                // 使用Unity六角格系统的默认设置，应用缩放因子
                grid.cellSize = BASE_CELL_SIZE * CELL_SIZE_SCALE;
                // 注意：六边形布局不支持设置 cellGap

                // 设置地图容器位置，使地图中心在(0,0)
                mapContainer.transform.position = Vector3.zero;

                Debug.Log("🗺️ 创建了新的地图编辑器容器，使用Unity六角格系统默认设置，地图中心在(0,0)");
            }

            InitializeTilemaps();
            UpdateMapBounds();
        }

        private void InitializeTilemaps()
        {
            if (tilemaps == null)
            {
                tilemaps = new Dictionary<MapLayerEnum, Tilemap>();
            }

            // 清理无效的引用
            var keysToRemove = new List<MapLayerEnum>();
            foreach (var kvp in tilemaps)
            {
                if (kvp.Value == null)
                {
                    keysToRemove.Add(kvp.Key);
                }
            }
            foreach (var key in keysToRemove)
            {
                tilemaps.Remove(key);
            }

            foreach (MapLayerEnum terrainType in System.Enum.GetValues(typeof(MapLayerEnum)))
            {
                if (terrainType == MapLayerEnum.None) continue;

                if (!tilemaps.ContainsKey(terrainType))
                {
                    // 先尝试查找场景中现有的Tilemap
                    var existingTilemap = FindExistingTilemap(terrainType);
                    if (existingTilemap != null)
                    {
                        tilemaps[terrainType] = existingTilemap;
                        Debug.Log($"🗺️ 找到现有的Tilemap: {GetTerrainTypeDisplayName(terrainType)}");
                    }
                    else
                    {
                        // 只有在找不到时才创建新的
                        CreateTilemapForTerrainType(terrainType);
                        Debug.Log($"🗺️ 创建了新的Tilemap: {GetTerrainTypeDisplayName(terrainType)}");
                    }
                }
            }

            UpdateActiveTilemap();
        }

        private Tilemap FindExistingTilemap(MapLayerEnum terrainType)
        {
            if (mapContainer == null) return null;

            // 在mapContainer下查找对应名称的Tilemap
            var tilemapObj = mapContainer.transform.Find($"Tilemap_{terrainType}");
            if (tilemapObj != null)
            {
                var tilemap = tilemapObj.GetComponent<Tilemap>();
                if (tilemap != null)
                {
                    return tilemap;
                }
            }

            return null;
        }

        private void CreateTilemapForTerrainType(MapLayerEnum terrainType)
        {
            GameObject tilemapObj = new GameObject($"Tilemap_{terrainType}");
            tilemapObj.transform.SetParent(mapContainer.transform);

            var tilemap = tilemapObj.AddComponent<Tilemap>();
            var renderer = tilemapObj.AddComponent<TilemapRenderer>();

            tilemap.tileAnchor = new Vector3(0f, 0f, 0f);
            renderer.sortingOrder = GetSortingOrder(terrainType);

            tilemaps[terrainType] = tilemap;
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

        private string GetTerrainTypeDisplayName(MapLayerEnum terrainType)
        {
            return GetLayerDisplayName(terrainType);
        }

        private string GetLayerDisplayName(MapLayerEnum layer)
        {
            switch (layer)
            {
                case MapLayerEnum.LandShape: return "地形";
                case MapLayerEnum.PlantCover: return "植被";
                case MapLayerEnum.Facility: return "设施";
                case MapLayerEnum.None: return "无";
                default: return layer.ToString();
            }
        }

        private Tilemap activeTilemap;
        private void UpdateActiveTilemap()
        {
            if (tilemaps.ContainsKey(selectedTerrainType))
            {
                activeTilemap = tilemaps[selectedTerrainType];
            }
            else
            {
                // 如果Tilemap不存在，创建它
                CreateTilemapForTerrainType(selectedTerrainType);
                if (tilemaps.ContainsKey(selectedTerrainType))
                {
                    activeTilemap = tilemaps[selectedTerrainType];
                }
            }

            // 强制刷新场景视图
            SceneView.RepaintAll();
        }

        private List<Cfg.MapBlockCfg> GetTerrainConfigs()
        {
            // 根据当前选择的层级返回对应的配置
            List<Cfg.MapBlockCfg> configs = new List<Cfg.MapBlockCfg>();

            switch (selectedTerrainType)
            {
                case MapLayerEnum.LandShape:
                case MapLayerEnum.PlantCover:
                    // 地形和植被层级使用 TerrainData
                    // 在编辑器模式下，如果配置未加载，则同步加载
                    if (!Cfg.TerrainCfgProvider.I.IsLoaded)
                    {
                        Cfg.TerrainCfgProvider.I.LoadFromAssetDatabaseSync();
                    }
                    var terrainConfigs = Cfg.TerrainCfgProvider.I.GetCfgList();
                    if (terrainConfigs != null)
                    {
                        // 过滤出与当前层级匹配的配置
                        foreach (var cfg in terrainConfigs)
                        {
                            if (cfg.terrainLayer == selectedTerrainType)
                            {
                                configs.Add(cfg);
                            }
                        }
                    }
                    break;

                case MapLayerEnum.Facility:
                    // 设施层级使用 FacilityData
                    // 在编辑器模式下，如果配置未加载，则同步加载
                    if (!Cfg.FacilityCfgProvider.I.IsLoaded)
                    {
                        Cfg.FacilityCfgProvider.I.LoadFromAssetDatabaseSync();
                    }
                    var facilityConfigs = Cfg.FacilityCfgProvider.I.GetCfgList();
                    if (facilityConfigs != null)
                    {
                        // 过滤出设施层级的配置
                        foreach (var cfg in facilityConfigs)
                        {
                            if (cfg.terrainLayer == MapLayerEnum.Facility)
                            {
                                configs.Add(cfg);
                            }
                        }
                    }
                    break;
            }

            return configs;
        }

        private void StartEditing()
        {
            isEditing = true;
            SceneView.duringSceneGui += OnSceneGUI;

            // 确保地图容器和Tilemap存在
            InitializeMapContainer();

            // 强制刷新场景视图
            SceneView.RepaintAll();

            Debug.Log("🎮 地图编辑模式已启动");
        }

        private void StopEditing()
        {
            isEditing = false;
            SceneView.duringSceneGui -= OnSceneGUI;
            Debug.Log("⏹️ 地图编辑模式已停止");
        }

        private void OnSceneGUI(SceneView sceneView)
        {
            if (!isEditing) return;

            // 绘制地图边界
            if (showMapBounds)
            {
                DrawMapBounds();
            }

            Event e = Event.current;
            
            // Shift+左键：删除当前选择的地形类型的地块
            bool isDeleteMode = e.type == EventType.MouseDown && e.button == 0 && e.shift;
            
            // 左键点击：放置地块（需要选择地形）
            bool isPlaceMode = e.type == EventType.MouseDown && e.button == 0 && !e.shift && !string.IsNullOrEmpty(selectedTerrainId);

            if (isDeleteMode || isPlaceMode)
            {
                Vector3 mouseWorldPos = HandleUtility.GUIPointToWorldRay(e.mousePosition).origin;
                Vector2Int hexPosition = WorldToHexPosition(mouseWorldPos);

                // 计算地图边界，考虑地图中心在(0,0)的情况
                int offsetX = -(mapData.width / 2);
                int offsetY = -(mapData.height / 2);
                int maxX = offsetX + mapData.width - 1;
                int maxY = offsetY + mapData.height - 1;

                if (hexPosition.x >= offsetX && hexPosition.x <= maxX &&
                    hexPosition.y >= offsetY && hexPosition.y <= maxY)
                {
                    if (isDeleteMode)
                    {
                        DeleteMapTile(hexPosition);
                    }
                    else
                    {
                        EditMapTile(hexPosition);
                    }
                    e.Use();
                }
            }
        }

        private void DrawMapBounds()
        {
            if (mapBoundaryPoints.Count == 0) return;

            // 绘制地图边界线
            Handles.color = Color.green;
            Handles.DrawLine(mapBoundaryPoints[0], mapBoundaryPoints[1]);
            Handles.DrawLine(mapBoundaryPoints[1], mapBoundaryPoints[2]);
            Handles.DrawLine(mapBoundaryPoints[2], mapBoundaryPoints[3]);
            Handles.DrawLine(mapBoundaryPoints[3], mapBoundaryPoints[0]);

            // 绘制角点
            Handles.color = Color.red;
            foreach (var point in mapBoundaryPoints)
            {
                Handles.DrawWireCube(point, Vector3.one * 0.1f);
            }
        }

        private void UpdateMapBounds()
        {
            mapBoundaryPoints.Clear();

            if (mapData == null || mapData.width <= 0 || mapData.height <= 0) return;

            // 计算地图边界点
            int offsetX = -(mapData.width / 2);
            int offsetY = -(mapData.height / 2);

            Vector3 bottomLeft = new Vector3(offsetX - 0.5f, offsetY - 0.5f, 0);
            Vector3 bottomRight = new Vector3(offsetX + mapData.width - 0.5f, offsetY - 0.5f, 0);
            Vector3 topRight = new Vector3(offsetX + mapData.width - 0.5f, offsetY + mapData.height - 0.5f, 0);
            Vector3 topLeft = new Vector3(offsetX - 0.5f, offsetY + mapData.height - 0.5f, 0);

            mapBoundaryPoints.Add(bottomLeft);
            mapBoundaryPoints.Add(bottomRight);
            mapBoundaryPoints.Add(topRight);
            mapBoundaryPoints.Add(topLeft);
        }

        private void EditMapTile(Vector2Int hexPosition)
        {
            // 1. 优先修改数据
            ModifyMapData(hexPosition);

            // 2. 根据新数据刷新地块显示
            RefreshTileAtPosition(hexPosition);

            Debug.Log($"🎨 编辑了位置 ({hexPosition.x}, {hexPosition.y}) 的地形: {selectedTerrainId}");
        }

        private void ModifyMapData(Vector2Int position)
        {
            // 获取或创建该位置的MapItemData
            if (!currentMapData.ContainsKey(position))
            {
                currentMapData[position] = new MapItemData();
                currentMapData[position].Position = position;
            }

            var mapItemData = currentMapData[position];

            // 获取地形配置以确定地块类型
            var terrainConfigs = GetTerrainConfigs();
            var selectedConfig = terrainConfigs.FirstOrDefault(config => config.Id == selectedTerrainId);

            // 创建地形数据
            var terrainData = new MapBlockItemData
            {
                Type = selectedTerrainType,
                TerrainId = selectedTerrainId,
                TerrainType = selectedConfig != null ? selectedConfig.terrainType : MapBlockTypeEnum.Center,
                ConnectDirection = selectedDirection  // 保存当前选择的方向
            };

            // 设置地形数据（会替换同类型的现有数据）
            mapItemData.SetMapBlockData(terrainData);

            // 如果是边类地块，在对向的相邻格子也放置
            if (terrainData.TerrainType == MapBlockTypeEnum.Edge ||
                terrainData.TerrainType == MapBlockTypeEnum.Edge_Center)
            {
                PlaceOppositeEdgeTile(position, terrainData);
            }

            // 立即刷新瓦片显示
            RefreshTileAtPosition(position);

            string directionInfo = (terrainData.TerrainType == MapBlockTypeEnum.Edge || terrainData.TerrainType == MapBlockTypeEnum.Edge_Center)
                ? $", 方向: {selectedDirection}"
                : "";
            Debug.Log($"✏️ 编辑了位置 ({position.x}, {position.y}) 的地形为 {selectedTerrainId} (类型: {terrainData.TerrainType}{directionInfo})");
        }

        /// <summary>
        /// 删除指定位置的地块（只删除当前选择的地形类型）
        /// 如果是边类地块，会同时删除对向的边类地块
        /// </summary>
        /// <param name="position">要删除的位置</param>
        private void DeleteMapTile(Vector2Int position)
        {
            if (!currentMapData.ContainsKey(position))
            {
                Debug.Log($"位置 ({position.x}, {position.y}) 没有地块数据");
                return;
            }

            var mapItemData = currentMapData[position];
            var terrainDataList = new List<MapBlockItemData>(mapItemData.TerrainDataList);

            // 记录需要删除的边类地块信息（用于删除对向地块）
            List<MapBlockItemData> edgeTilesToDelete = new List<MapBlockItemData>();

            // 遍历所有地形数据，只删除当前选择的地形类型
            foreach (var terrainData in terrainDataList)
            {
                // 只删除当前选择的地形类型
                if (terrainData.Type == selectedTerrainType)
                {
                    // 如果是边类地块，记录用于删除对向地块
                    if (terrainData.TerrainType == MapBlockTypeEnum.Edge ||
                        terrainData.TerrainType == MapBlockTypeEnum.Edge_Center)
                    {
                        edgeTilesToDelete.Add(terrainData);
                    }

                    // 从列表中删除
                    mapItemData.TerrainDataList.Remove(terrainData);
                }
            }

            // 如果该位置没有其他数据了，从字典中移除
            if (mapItemData.TerrainDataList.Count == 0)
            {
                currentMapData.Remove(position);
            }

            // 删除对向的边类地块
            foreach (var edgeTile in edgeTilesToDelete)
            {
                DeleteOppositeEdgeTile(position, edgeTile);
            }

            // 刷新该位置的显示
            RefreshTileAtPosition(position);

            Debug.Log($"🗑️ 删除了位置 ({position.x}, {position.y}) 的 {GetLayerDisplayName(selectedTerrainType)} 类型地块");
        }

        /// <summary>
        /// 删除对向的边类地块
        /// </summary>
        /// <param name="sourcePosition">源位置</param>
        /// <param name="sourceData">源边类地块数据</param>
        private void DeleteOppositeEdgeTile(Vector2Int sourcePosition, MapBlockItemData sourceData)
        {
            // 计算相邻格子位置
            Vector2Int neighborPosition = HexMapUtil.GetNeighborPosition(sourcePosition, sourceData.ConnectDirection);

            // 检查相邻格子是否在地图范围内
            int offsetX = -(mapData.width / 2);
            int offsetY = -(mapData.height / 2);
            int maxX = offsetX + mapData.width - 1;
            int maxY = offsetY + mapData.height - 1;

            if (neighborPosition.x < offsetX || neighborPosition.x > maxX ||
                neighborPosition.y < offsetY || neighborPosition.y > maxY)
            {
                return; // 相邻格子超出范围，不需要删除
            }

            // 获取相邻格子的 MapItemData
            if (!currentMapData.ContainsKey(neighborPosition))
            {
                return; // 相邻格子没有数据，不需要删除
            }

            var neighborMapItemData = currentMapData[neighborPosition];

            // 获取对向方向
            MapBlockDirectionEnum oppositeDirection = HexMapUtil.GetOppositeDirection(sourceData.ConnectDirection);

            // 创建要删除的地块数据对象
            var blockDataToRemove = new MapBlockItemData
            {
                Type = sourceData.Type,
                TerrainId = sourceData.TerrainId,
                TerrainType = sourceData.TerrainType,
                ConnectDirection = oppositeDirection
            };

            // 删除对向的边类地块
            bool removed = neighborMapItemData.RemoveMapBlockData(blockDataToRemove);

            if (removed)
            {
                // 如果相邻格子没有其他数据了，从字典中移除
                if (neighborMapItemData.TerrainDataList.Count == 0)
                {
                    currentMapData.Remove(neighborPosition);
                }

                // 刷新相邻格子的显示
                RefreshTileAtPosition(neighborPosition);

                Debug.Log($"🔗 自动删除了相邻格子 ({neighborPosition.x}, {neighborPosition.y}) 的对向边类地块");
            }
        }

        /// <summary>
        /// 在对向的相邻格子放置边类地块
        /// </summary>
        private void PlaceOppositeEdgeTile(Vector2Int sourcePosition, MapBlockItemData sourceData)
        {
            // 获取对向方向
            MapBlockDirectionEnum oppositeDirection = HexMapUtil.GetOppositeDirection(sourceData.ConnectDirection);

            // 计算相邻格子位置
            Vector2Int neighborPosition = HexMapUtil.GetNeighborPosition(sourcePosition, sourceData.ConnectDirection);

            // 检查相邻格子是否在地图范围内
            int offsetX = -(mapData.width / 2);
            int offsetY = -(mapData.height / 2);
            int maxX = offsetX + mapData.width - 1;
            int maxY = offsetY + mapData.height - 1;

            if (neighborPosition.x < offsetX || neighborPosition.x > maxX ||
                neighborPosition.y < offsetY || neighborPosition.y > maxY)
            {
                Debug.Log($"相邻格子 ({neighborPosition.x}, {neighborPosition.y}) 超出地图范围，不放置对向地块noda");
                return;
            }

            // 获取或创建相邻格子的 MapItemData
            if (!currentMapData.ContainsKey(neighborPosition))
            {
                currentMapData[neighborPosition] = new MapItemData();
                currentMapData[neighborPosition].Position = neighborPosition;
            }

            var neighborMapItemData = currentMapData[neighborPosition];

            // 在对向方向创建相同的地形数据
            var oppositeTerrainData = new MapBlockItemData
            {
                Type = sourceData.Type,
                TerrainId = sourceData.TerrainId,
                TerrainType = sourceData.TerrainType,
                ConnectDirection = oppositeDirection  // 使用对向方向
            };

            // 设置地形数据
            neighborMapItemData.SetMapBlockData(oppositeTerrainData);

            // 刷新相邻格子的瓦片显示
            RefreshTileAtPosition(neighborPosition);

            Debug.Log($"🔗 自动在相邻格子 ({neighborPosition.x}, {neighborPosition.y}) 的 {oppositeDirection} 方向放置了对向地块da");
        }

        private void RefreshTileAtPosition(Vector2Int position)
        {
            // 获取该位置的地图数据
            if (currentMapData.ContainsKey(position))
            {
                var mapItemData = currentMapData[position];

                // 先清除该位置所有层级的所有 z 坐标的瓦片，避免残留
                foreach (var tilemap in tilemaps.Values)
                {
                    if (tilemap != null)
                    {
                        // 清除该位置所有可能的 z 坐标（0~5，对应6个方向）
                        for (int z = 0; z <= 5; z++)
                        {
                            Vector3Int tilePos = new Vector3Int(position.x, position.y, z);
                            tilemap.SetTile(tilePos, null);
                        }
                    }
                }

                // 为每个地形数据刷新瓦片
                foreach (var terrainData in mapItemData.TerrainDataList)
                {
                    if (!tilemaps.ContainsKey(terrainData.Type))
                    {
                        continue;
                    }

                    Tilemap targetTilemap = tilemaps[terrainData.Type];

                    // 根据地块类型确定 z 坐标
                    int zCoord = 0;
                    if (terrainData.TerrainType == MapBlockTypeEnum.Edge ||
                        terrainData.TerrainType == MapBlockTypeEnum.Edge_Center)
                    {
                        // 边类地块：使用方向枚举值作为 z 坐标（0~5）
                        zCoord = (int)terrainData.ConnectDirection;
                    }

                    // 使用正确的 Vector3Int，包含 z 坐标
                    Vector3Int tilemapPosition = new Vector3Int(position.x, position.y, zCoord);

                    // 使用 MapAssetUtil 创建 Tile
                    var tile = MapAssetUtil.I.CreateTileForElement(
                        terrainData.Type,
                        terrainData.TerrainId,
                        terrainData.TerrainType,
                        terrainData.ConnectDirection);

                    targetTilemap.SetTile(tilemapPosition, tile);

                    string directionInfo = (terrainData.TerrainType == MapBlockTypeEnum.Edge || terrainData.TerrainType == MapBlockTypeEnum.Edge_Center)
                        ? $", 方向: {terrainData.ConnectDirection}, z={zCoord}"
                        : "";
                    Debug.Log($"🎨 在位置 ({position.x}, {position.y}, {zCoord}) 放置了地形 {terrainData.TerrainId} (层级: {terrainData.Type}, 类型: {terrainData.TerrainType}{directionInfo})");
                }

                // 强制刷新场景视图
                SceneView.RepaintAll();
                
                // 标记所有相关 Tilemap 为脏状态
                foreach (var tilemap in tilemaps.Values)
                {
                    if (tilemap != null)
                    {
                        EditorUtility.SetDirty(tilemap);
                    }
                }
            }
        }

        // Tile创建逻辑已移至 MapAssetUtil.I.CreateTileForElement()
        // 不再需要在编辑器中重复实现

        private Vector2Int WorldToHexPosition(Vector3 worldPos)
        {
            if (mapContainer == null) return Vector2Int.zero;

            var grid = mapContainer.GetComponent<Grid>();
            if (grid == null) return Vector2Int.zero;

            Vector3Int cellPos = grid.WorldToCell(worldPos);
            return new Vector2Int(cellPos.x, cellPos.y);
        }

        private void RefreshMapFromData()
        {
            ClearMap();

            // 根据当前数据刷新所有地块
            foreach (var kvp in currentMapData)
            {
                var position = kvp.Key;
                var mapItemData = kvp.Value;

                // 为每个地图格填充对应的地形瓦片
                foreach (var terrainData in mapItemData.TerrainDataList)
                {
                    if (!tilemaps.ContainsKey(terrainData.Type))
                    {
                        continue;
                    }

                    Tilemap targetTilemap = tilemaps[terrainData.Type];

                    // 根据地块类型确定 z 坐标
                    int zCoord = 0;
                    if (terrainData.TerrainType == MapBlockTypeEnum.Edge ||
                        terrainData.TerrainType == MapBlockTypeEnum.Edge_Center)
                    {
                        // 边类地块：使用方向枚举值作为 z 坐标（0~5）
                        zCoord = (int)terrainData.ConnectDirection;
                    }

                    Vector3Int tilemapPosition = new Vector3Int(position.x, position.y, zCoord);

                    // 使用 MapAssetUtil 创建 Tile
                    var tile = MapAssetUtil.I.CreateTileForElement(
                        terrainData.Type,
                        terrainData.TerrainId,
                        terrainData.TerrainType,
                        terrainData.ConnectDirection);

                    if (tile != null)
                    {
                        targetTilemap.SetTile(tilemapPosition, tile);
                    }
                }
            }

            // 强制刷新所有场景视图
            SceneView.RepaintAll();

            // 标记所有 Tilemap 为脏状态
            foreach (var tilemap in tilemaps.Values)
            {
                if (tilemap != null)
                {
                    EditorUtility.SetDirty(tilemap);
                }
            }

            Debug.Log($"🔄 地图已刷新，共处理 {currentMapData.Count} 个地图格");
        }


        private void CreateBaseMapLayer()
        {
            if (mapData == null) return;

            // 查找或创建基础地图层
            var baseMapObj = mapContainer.transform.Find("BaseMapLayer");
            Tilemap baseMapTilemap = null;

            if (baseMapObj != null)
            {
                baseMapTilemap = baseMapObj.GetComponent<Tilemap>();
            }
            else
            {
                // 创建基础地图层GameObject
                GameObject baseMapGameObj = new GameObject("BaseMapLayer");
                baseMapGameObj.transform.SetParent(mapContainer.transform);

                baseMapTilemap = baseMapGameObj.AddComponent<Tilemap>();
                var baseMapRenderer = baseMapGameObj.AddComponent<TilemapRenderer>();

                baseMapTilemap.tileAnchor = new Vector3(0f, 0f, 0f);
                baseMapRenderer.sortingOrder = -1; // 最底层
            }

            // 创建全白的默认瓦片（使用 MapAssetUtil）
            var baseMapTile = MapAssetUtil.I.CreateWhiteTile();

            // 计算地图偏移，使地图中心在(0,0)
            int offsetX = -(mapData.width / 2);
            int offsetY = -(mapData.height / 2);

            // 填充整个地图范围
            for (int x = 0; x < mapData.width; x++)
            {
                for (int y = 0; y < mapData.height; y++)
                {
                    Vector3Int tilemapPosition = new Vector3Int(offsetX + x, offsetY + y, 0);
                    baseMapTilemap.SetTile(tilemapPosition, baseMapTile);
                }
            }

            Debug.Log($"🗺️ 基础地图层已创建，覆盖范围: X({offsetX} 到 {offsetX + mapData.width - 1}), Y({offsetY} 到 {offsetY + mapData.height - 1})");
        }

        private void ClearMap()
        {
            // 清除所有 Tilemap
            foreach (var tilemap in tilemaps.Values)
            {
                if (tilemap != null)
                {
                    tilemap.ClearAllTiles();
                }
            }

            Debug.Log("🗑️ 地图已清除");
        }

        private void LoadMapData()
        {
            if (mapData?.mapItemDataList == null)
            {
                Debug.LogWarning("⚠️ MapData中没有地图数据，无法加载");
                return;
            }

            // 清空当前数据
            currentMapData.Clear();

            // 加载MapData中的数据
            foreach (var mapItemData in mapData.mapItemDataList)
            {
                currentMapData[mapItemData.Position] = mapItemData;
            }

            Debug.Log($"📂 从MapData加载了 {currentMapData.Count} 个地图数据");

            // 创建基础地图层
            CreateBaseMapLayer();

            // 刷新地图显示
            RefreshMapFromData();
        }

        private void SaveToMapData()
        {
            if (mapData == null)
            {
                Debug.LogError("❌ MapData为空，无法保存");
                return;
            }

            // 将当前数据保存到MapData
            mapData.mapItemDataList = new List<MapItemData>(currentMapData.Values);

            // 标记为脏状态
            EditorUtility.SetDirty(mapData);

            // 强制保存到磁盘
            UnityEditor.AssetDatabase.SaveAssets();

            // 强制刷新AssetDatabase
            UnityEditor.AssetDatabase.Refresh();

            Debug.Log($"💾 保存完成，共保存 {currentMapData.Count} 个地图数据");
        }
    }
}