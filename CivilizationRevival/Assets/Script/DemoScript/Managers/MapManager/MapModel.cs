using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Cfg;
using Cysharp.Threading.Tasks;
using Demo.UserSave;
using Unity.VisualScripting;
using UnityEngine;
using Utils;

namespace Demo.Map
{
    /// <summary>
    /// 地图系统的Model
    /// </summary>
    public class MapModel : BaseModel<MapModel>
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void AutoInit() { I?.OnGameStart(); }

        protected override void OnRegisterCfgLoad()
        {
            base.OnRegisterCfgLoad();
            RegistConofigLoad(Cfg.TerrainCfgProvider.I);
            RegistConofigLoad(FacilityCfgProvider.I);
            RegistConofigLoad(PieceCfgProvider.I);
        }

        protected override void OnEventRegiest()
        {
            base.OnEventRegiest();
            EventUtil.I.Register(SystemEventKey.LoadPlayerSaving, HandleLoadPlayerSaving);
            EventUtil.I.Register(SystemEventKey.SavePlayerSaving, HandleSavePlayerSaving);
        }

        /// <summary>
        /// 地图存档信息
        /// </summary>
        public MapSaveData CurMapSaveData
        {
            get
            {
                if (m_mapSaveData == null)
                {
                    m_mapSaveData = new MapSaveData();
                }
                return m_mapSaveData;
            }
        }
        private MapSaveData m_mapSaveData = null;

        /// <summary>
        /// 临时地块列表。这里地块不会被保存到地图数据中，只是临时使用。
        /// </summary>
        public List<Vector2Int> TmpMapBlockList => m_tmpMapBlockList;
        private List<Vector2Int> m_tmpMapBlockList = new();

        /// <summary>
        /// 地图格子数据
        /// </summary>
        public Dictionary<Vector2Int, MapItemData> MapItemDataDict => CurMapSaveData.MapItemDataDict;

        /// <summary>
        /// 地图尺寸
        /// </summary>
        public Vector2Int MapSize => CurMapSaveData.Size;

        /// <summary>
        /// 从配置初始化地图数据
        /// </summary>
        /// <param name="mapCfg"></param>
        public void InitMapDataFromCfg(MapData mapCfg)
        {
            // 清空数据
            m_mapSaveData = new();

            foreach (var item in mapCfg.mapItemDataList)
            {
                m_mapSaveData.MapItemDataDict[item.Position] = item;
            }

            m_mapSaveData.SetSize(new Vector2Int(mapCfg.width, mapCfg.height));
        }

        /// <summary>
        /// 从保存的数据初始化地图数据
        /// </summary>
        public async UniTask InitMapDataFromSaveData()
        {
            m_mapSaveData = null;

            var data = await UserSaveDataModel.I.ReadUserDataAt<MapSaveData>();
            if (data == null)
            {
                string saveName = UserSaveDataModel.I.PlayerSavingName ?? "未知";
                Debug.LogError($"[MapModel] 地图数据读取失败\n" +
                    $"存档名称: {saveName}\n" +
                    $"可能原因: 文件不存在、文件格式错误或反序列化失败");
                return;
            }

            m_mapSaveData = data;
        }

        /// <summary>
        /// 将地图数据保存到存档
        /// </summary>
        public async UniTask SaveMapDataToSaveData()
        {
            if (m_mapSaveData == null) return;
            await UserSaveDataModel.I.SaveUserDataAt(m_mapSaveData);
        }

        /// <summary>
        /// 渲染地图
        /// </summary>
        public void RenderMap()
        {
            if (m_mapSaveData == null) return;
            if (m_mapSaveData.MapItemDataDict == null || m_mapSaveData.MapItemDataDict.Count <= 0) return;
            if (m_mapSaveData.Size.x <= 0 || m_mapSaveData.Size.y <= 0) return;
            if (MapView.I == null) return;

            MapView.I.InitMap();
        }

        #region 地块增加

        /// <summary>
        /// 添加地块到指定位置
        /// </summary>
        /// <param name="position">位置</param>
        /// <param name="mapBlockId">地块配置</param>
        /// <param name="direction">方向</param>
        public void AddMapBlockAt(Vector2Int position, MapBlockCfg mapBlockCfg, MapBlockDirectionEnum direction = MapBlockDirectionEnum.NW)
        {
            if (mapBlockCfg == null) return;
            if (position.x < 0 || position.x >= MapSize.x || position.y < 0 || position.y >= MapSize.y) return;

            switch (mapBlockCfg.terrainType)
            {
                case MapBlockTypeEnum.Center:
                    AddCenterBlockAt(position, mapBlockCfg);
                    break;
                case MapBlockTypeEnum.Edge:
                case MapBlockTypeEnum.Edge_Center:
                    AddEdgeBlockAt(position, mapBlockCfg, direction);
                    break;
            }


            //事件分发
            var eventData = new MapBlockChangeEventData() { Position = position };
            EventUtil.I.Trigger(MapEventEnum.MapBlockChange, eventData);
        }

        /// <summary>
        /// 添加中心地块到指定位置
        /// </summary>
        /// <param name="position">位置</param>
        /// <param name="mapBlockCfg">地块配置</param>
        private void AddCenterBlockAt(Vector2Int position, MapBlockCfg mapBlockCfg)
        {
            // 如果此位置不存在地块，则认为是地图外，因为所有地块在初始化时至少都拥有一个地形
            if (!MapItemDataDict.TryGetValue(position, out MapItemData mapItemData)) return;
            // 如果此位置存在同互斥组的同类地块，则拒绝放置
            if (IsExistSameGroupBlockAt(position, mapBlockCfg.terrainLayer)) return;

            mapItemData.SetMapBlockData(new MapBlockItemData
            {
                Type = mapBlockCfg.terrainLayer,
                TerrainId = mapBlockCfg.Id,
                TerrainType = MapBlockTypeEnum.Center
            });
        }

        /// <summary>
        /// 添加边缘地块(包括纯边缘和过中心的边缘)到指定位置
        /// </summary>
        /// <param name="position">位置</param>
        /// <param name="mapBlockCfg">地块配置</param>
        /// <param name="direction">方向</param>
        private void AddEdgeBlockAt(Vector2Int position, MapBlockCfg mapBlockCfg, MapBlockDirectionEnum direction)
        {
            // 如果此位置不存在地块，则认为是地图外，因为所有地块在初始化时至少都拥有一个地形
            if (!MapItemDataDict.TryGetValue(position, out MapItemData mapItemData)) return;
            // 如果此位置存在同互斥组的同类地块，则拒绝放置
            if (IsExistSameGroupBlockAt(position, mapBlockCfg.terrainLayer, direction)) return;

            mapItemData.SetMapBlockData(new MapBlockItemData
            {
                Type = mapBlockCfg.terrainLayer,
                TerrainId = mapBlockCfg.Id,
                TerrainType = mapBlockCfg.terrainType,
                ConnectDirection = direction
            });


            var oppositeDirection = HexMapUtil.GetOppositeDirection(direction);
            var oppositePosition = HexMapUtil.GetNeighborPosition(position, direction);

            if (!MapItemDataDict.TryGetValue(oppositePosition, out MapItemData oppositeMapItemData)) return;
            if (IsExistSameGroupBlockAt(oppositePosition, mapBlockCfg.terrainLayer, oppositeDirection)) return;

            oppositeMapItemData.SetMapBlockData(new MapBlockItemData
            {
                Type = mapBlockCfg.terrainLayer,
                TerrainId = mapBlockCfg.Id,
                TerrainType = mapBlockCfg.terrainType,
                ConnectDirection = oppositeDirection
            });
        }
        #endregion

        #region 地块删除
        /// <summary>
        /// 删除地块
        /// </summary>
        /// <param name="position">位置</param>
        /// <param name="mapBlockItemData">地块数据</param>
        public void RemoveBlockAt(Vector2Int position, MapBlockItemData mapBlockItemData)
        {
            if (mapBlockItemData == null) return;
            if (position.x < 0 || position.x >= MapSize.x || position.y < 0 || position.y >= MapSize.y) return;

            switch (mapBlockItemData.TerrainType)
            {
                case MapBlockTypeEnum.Center:
                    RemoveCenterBlockAt(position, mapBlockItemData);
                    break;
                case MapBlockTypeEnum.Edge:
                case MapBlockTypeEnum.Edge_Center:
                    RemoveEdgeBlockAt(position, mapBlockItemData);
                    break;
            }

            //事件分发
            var eventData = new MapBlockChangeEventData() { Position = position };
            EventUtil.I.Trigger(MapEventEnum.MapBlockChange, eventData);
        }

        /// <summary>
        /// 移除中心地块
        /// </summary>
        /// <param name="position">位置</param>
        /// <param name="mapBlockItemData">地块数据</param>
        private void RemoveCenterBlockAt(Vector2Int position, MapBlockItemData mapBlockItemData)
        {
            // 判空
            if (mapBlockItemData == null) return;

            // 如果此位置不存在地块，则认为是地图外
            if (!MapItemDataDict.TryGetValue(position, out MapItemData mapItemData)) return;

            // 移除地块数据
            mapItemData.RemoveMapBlockData(mapBlockItemData);
        }

        /// <summary>
        /// 移除边缘地块（包括纯边缘和过中心的边缘）
        /// 会同时移除对向位置的对应边地块
        /// </summary>
        /// <param name="position">位置</param>
        /// <param name="mapBlockItemData">地块数据</param>
        private void RemoveEdgeBlockAt(Vector2Int position, MapBlockItemData mapBlockItemData)
        {
            // 判空
            if (mapBlockItemData == null) return;

            // 如果此位置不存在地块，则认为是地图外
            if (!MapItemDataDict.TryGetValue(position, out MapItemData mapItemData)) return;

            // 移除当前位置的地块数据
            mapItemData.RemoveMapBlockData(mapBlockItemData);

            // 计算对向位置和方向
            var currentDirection = mapBlockItemData.ConnectDirection;
            var facePosition = HexMapUtil.GetNeighborPosition(position, currentDirection);

            // 如果对向位置存在，也移除对应的边地块
            if (MapItemDataDict.TryGetValue(facePosition, out MapItemData oppositeMapItemData))
            {
                // 移除对向位置的地块数据
                oppositeMapItemData.RemoveOppositeMapBlockData(mapBlockItemData);
            }
        }

        /// <summary>
        /// 判断指定位置是否存在同互斥组的同类地块
        /// </summary>
        /// <param name="position">位置</param>
        /// <param name="layer">层级</param>
        /// <returns>是否存在</returns>
        private bool IsExistSameGroupBlockAt(Vector2Int position, MapLayerEnum layer, MapBlockDirectionEnum? direction = null)
        {
            if (MapItemDataDict.TryGetValue(position, out MapItemData mapItemData))
            {
                foreach (var data in mapItemData.TerrainDataList)
                {
                    if (data.Type == layer && (direction == null || data.ConnectDirection == direction))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        #endregion

        #region 地块查询
        // TODO： 根据后续需求添加查询

        /// <summary>
        /// 根据位置获取地块数据
        /// </summary>
        /// <param name="position">位置</param>
        /// <returns>地块数据</returns>
        public MapItemData GetMapItemDataAt(Vector2Int position)
        {
            if (MapItemDataDict.TryGetValue(position, out MapItemData mapItemData))
            {
                return mapItemData;
            }
            return null;
        }

        #endregion

        #region 事件响应
        /// <summary>
        /// 响应加载玩家存档事件
        /// </summary>
        private void HandleLoadPlayerSaving()
        {
            InitMapDataFromSaveData().Forget();
        }

        /// <summary>
        /// 响应保存玩家存档事件
        /// </summary>
        private void HandleSavePlayerSaving()
        {
            SaveMapDataToSaveData().Forget();
        }

        #endregion
    }
}
