using System;
using System.Collections.Generic;
using Cfg;
using Cysharp.Threading.Tasks;
using Demo;
using Demo.UserSave;
using Demo.XmlUtil;
using UnityEngine;
using Utils;

namespace Demo.Piece
{
    /// <summary>
    /// 棋子系统的Model
    /// </summary>
    public class PieceModel : BaseModel<PieceModel>
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void AutoInit() { I?.OnGameStart(); }

        // 棋子存储块大小
        readonly Vector3 PIECE_BLOCK_SIZE = new Vector3(5f, 5f);

        /// <summary>
        /// 棋子存档数据
        /// </summary>
        private PieceSaveData m_pieceSaveData = null;

        /// <summary>
        /// 棋子存档数据字典
        /// </summary>
        public Dictionary<long, PieceSaveDataItem> PieceSaveDataDic => m_pieceSaveData.PieceSaveItemsDic;

        /// <summary>
        /// 棋子实体字典
        /// </summary>
        public Dictionary<long, PieceEntity> PieceEntityDic => m_pieceEntityDic;
        private Dictionary<long, PieceEntity> m_pieceEntityDic = new();

        /// <summary>
        /// 棋子存储用的列表，为了方便检索将某个特定范围的棋子存放到一起
        /// </summary>
        public Dictionary<Vector3Int, HashSet<long>> ZippedPieceListDic => m_ZippedPieceListDic;
        private Dictionary<Vector3Int, HashSet<long>> m_ZippedPieceListDic = new();

        /// <summary>
        /// 棋子归属用字典，key - 玩家Id，value - 棋子ID哈希表
        /// </summary>
        public Dictionary<long, HashSet<long>> PieceBelongSetDic => m_pieceBelongSetDic;
        private Dictionary<long, HashSet<long>> m_pieceBelongSetDic = new();


        protected override void OnEventRegiest()
        {
            base.OnEventRegiest();
            EventUtil.I.Register(SystemEventKey.LoadPlayerSaving, HandleLoadPlayerSaving);
            EventUtil.I.Register(SystemEventKey.SavePlayerSaving, HandleSavePlayerSaving);
        }

        protected override void OnRegisterCfgLoad()
        {
            base.OnRegisterCfgLoad();
            RegistConofigLoad(PieceCfgProvider.I);
        }

        #region 增删棋子数据实体
        /// <summary>
        /// 根据棋子类型创建一个新的实体
        /// 这将创建一个全新的实体，并自动分配游戏内唯一ID
        /// </summary>
        /// <param name="pieceType">棋子类型ID，用于从配置表中获取棋子配置</param>
        /// <param name="position">棋子初始位置，如果为 null 则不设置位置</param>
        /// <param name="ownerId">棋子归属ID（阵营ID），如果为 0 则不设置归属</param>
        /// <returns>创建成功的棋子实体，失败返回 null</returns>
        public PieceEntity CreatePieceEntity(string pieceType, Vector3Int? position, long ownerId = 0)
        {
            var newPieceId = TimestampIdGenerator.I.GetNextId();

            var entity = new PieceEntity();
            var isSuc = entity.InitEntityWith(pieceType, newPieceId);

            if (!isSuc) return null;

            if (position != null) entity.BasicComp.SetPosition(position ?? Vector3Int.zero);
            if (ownerId != 0) entity.BasicComp.SetBelong(ownerId);

            // 添加到实体字典
            m_pieceEntityDic[newPieceId] = entity;
            AddPieceEntityToDictionaries(newPieceId, entity);
            return entity;
        }

        /// <summary>
        /// 根据存档数据创建一个实体
        /// </summary>
        /// <param name="pieceSaveDatas"></param>
        /// <returns></returns>
        public PieceEntity CreatePieceEntity(long inGameId)
        {
            // 防止重复创建
            if (PieceEntityDic.TryGetValue(inGameId, out var entity))
            {
                return entity;
            }

            // 直接读取棋子类型数据
            if (!PieceSaveDataDic.TryGetValue(inGameId, out var pieceSave))
            {
                Debug.LogError($"[PieceModel] 找不到棋子存档数据，InGameId: {inGameId}");
                return null;
            }

            // 从基础组件存档数据中获取棋子类型
            if (!pieceSave.PieceCompSaveItems.TryGetValue(PieceComType.Basic, out var basicSaveData) ||
                !(basicSaveData is PieceBasicSaveData basicData) || string.IsNullOrEmpty(basicData.PieceType))
            {
                Debug.LogError($"[PieceModel] 棋子存档数据中缺少基础组件数据或棋子类型，InGameId: {inGameId}");
                return null;
            }

            entity = new PieceEntity();
            var isSuc = entity.InitEntityWith(basicData.PieceType, inGameId: inGameId);

            if (!isSuc)
            {
                Debug.LogError($"[PieceModel] 棋子 {inGameId} 初始化失败");
                return null;
            }

            // 添加到实体字典
            m_pieceEntityDic[inGameId] = entity;
            AddPieceEntityToDictionaries(inGameId, entity);
            return entity;
        }

        /// <summary>
        /// 根据棋子在游戏中的唯一ID删除棋子数据实体
        /// </summary>
        /// <param name="inGameId">棋子在游戏中的唯一ID</param>
        public void RemovePieceEntityById(long inGameId)
        {
            var pieceEntity = GetPieceEntityById(inGameId);
            if (pieceEntity == null)
            {
                Debug.LogWarning($"[PieceModel] 尝试删除不存在的棋子实体，InGameId: {inGameId}");
                return;
            }

            // 从辅助字典里删除棋子
            RemovePieceEntityFromDictionaries(inGameId, pieceEntity);

            //清除棋子自身的数据
            RemovePieceCompData(inGameId);
            m_pieceEntityDic.Remove(inGameId);
        }
        #endregion

        #region 查询棋子数据实体
        /// <summary>
        /// 根据棋子在游戏中的唯一ID获取棋子数据实体
        /// </summary>
        /// <param name="inGameId"></param>
        /// <returns></returns>
        public PieceEntity GetPieceEntityById(long inGameId)
        {
            if (m_pieceEntityDic.TryGetValue(inGameId, out var entity))
            {
                return entity;
            }
            return null;
        }

        /// <summary>
        /// 获取某个位置上的所有棋子的在游戏中的唯一ID
        /// </summary>
        /// <param name="pos">目标位置</param>
        /// <returns></returns>
        public List<long> GetPieceIdsAtPos(Vector3Int pos)
        {
            var groupKey = GetPieceGroupKey(pos);
            List<long> result = new();

            if (!ZippedPieceListDic.TryGetValue(groupKey, out var piecesIds) || piecesIds == null)
                return result;

            foreach (var pieceId in piecesIds)
            {
                var pieceEntity = GetPieceEntityById(pieceId);
                if (pieceEntity == null) continue;
                if (!pieceEntity.Position.Equals(pos)) continue;

                result.Add(pieceId);
            }
            return result;
        }

        /// <summary>
        /// 获取某个位置上的所有棋子的数据实体
        /// </summary>
        /// <param name="pos">目标位置</param>
        /// <returns></returns>
        public List<PieceEntity> GetPieceEntityAtPos(Vector3Int pos)
        {
            var groupKey = GetPieceGroupKey(pos);
            List<PieceEntity> result = new();

            if (!ZippedPieceListDic.TryGetValue(groupKey, out var piecesIds) || piecesIds == null)
                return result;

            foreach (var pieceId in piecesIds)
            {
                var pieceEntity = GetPieceEntityById(pieceId);
                if (pieceEntity == null) continue;
                if (!pieceEntity.Position.Equals(pos)) continue;

                result.Add(pieceEntity);
            }
            return result;
        }

        /// <summary>
        /// 获取某个归属（阵营）下的所有棋子在游戏中的唯一ID
        /// </summary>
        /// <param name="belonging">归属（阵营）ID</param>
        /// <returns></returns>
        public HashSet<long> GetPieceIdsByBelonging(long belonging)
        {
            if (!PieceBelongSetDic.TryGetValue(belonging, out var pieceIds) || pieceIds == null)
                return new HashSet<long>();
            return pieceIds;
        }

        /// <summary>
        /// 获取某个归属（阵营）下的所有棋子数据实体
        /// </summary>
        /// <param name="belonging">归属（阵营）ID</param>
        /// <returns></returns>
        public List<PieceEntity> GetPieceEntityByBelonging(long belonging)
        {
            var pieceIds = GetPieceIdsByBelonging(belonging);
            List<PieceEntity> result = new();
            foreach (var pieceId in pieceIds)
            {
                var pieceEntity = GetPieceEntityById(pieceId);
                if (pieceEntity == null) continue;
                result.Add(pieceEntity);
            }
            return result;
        }
        #endregion

        #region 存档数据相关

        /// <summary>
        /// 创建新的棋子存档数据
        /// </summary>
        public void CreateNewPieceSaveData()
        {
            m_pieceSaveData = new PieceSaveData();
            m_pieceEntityDic.Clear();
        }

        /// <summary>
        /// 从存档加载棋子数据
        /// </summary>
        public async UniTask InitPieceSaveDataFromSaveData()
        {
            m_pieceSaveData = null;

            var data = await UserSaveDataModel.I.ReadUserDataAt<PieceSaveData>();
            if (data == null)
            {
                string saveName = UserSaveDataModel.I.PlayerSavingName ?? "未知";
                Debug.LogError($"[PieceModel] 棋子存档数据读取失败\n" +
                    $"存档名称: {saveName}\n" +
                    "可能原因: 文件不存在、文件格式错误或反序列化失败");
                return;
            }

            m_pieceSaveData = data;
            m_pieceEntityDic.Clear();
        }

        /// <summary>
        /// 将棋子存档数据保存到存档
        /// </summary>
        public async UniTask SavePieceSaveDataToSaveData()
        {
            if (m_pieceSaveData == null) return;
            await UserSaveDataModel.I.SaveUserDataAt(m_pieceSaveData);
        }

        /// <summary>
        /// 根据棋子ID获取棋子存档数据项
        /// </summary>
        /// <param name="pieceId">棋子在游戏中的唯一ID</param>
        /// <returns>棋子存档数据项，如果不存在则返回 null</returns>
        public PieceSaveDataItem GetPieceSaveDataItem(long pieceId)
        {
            if (m_pieceSaveData == null)
            {
                return null;
            }

            if (m_pieceSaveData.PieceSaveItemsDic.TryGetValue(pieceId, out var item))
            {
                // 确保 PieceId 和字典key一致（兼容旧数据）
                if (item.PieceId != pieceId)
                {
                    item.PieceId = pieceId;
                }
                return item;
            }
            return null;
        }

        /// <summary>
        /// 根据棋子ID获取棋子组件存档数据字典
        /// </summary>
        /// <param name="pieceId">棋子在游戏中的唯一ID</param>
        /// <returns>组件存档数据字典，如果不存在则返回 null</returns>
        public Dictionary<PieceComType, BasePieceCompSaveData> GetPieceSaveDataByPieceId(long pieceId)
        {
            var item = GetPieceSaveDataItem(pieceId);
            return item?.PieceCompSaveItems;
        }

        /// <summary>
        /// 获取或创建棋子存档数据项
        /// </summary>
        /// <param name="pieceId">棋子在游戏中的唯一ID</param>
        /// <returns>棋子存档数据项</returns>
        private PieceSaveDataItem GetOrCreatePieceSaveDataItem(long pieceId)
        {
            if (m_pieceSaveData == null)
            {
                return null;
            }

            if (m_pieceSaveData.PieceSaveItemsDic.TryGetValue(pieceId, out var item))
            {
                // 确保 PieceId 和字典key一致
                if (item.PieceId != pieceId)
                {
                    item.PieceId = pieceId;
                }
                return item;
            }

            // 创建新的存档数据项
            item = new PieceSaveDataItem(pieceId);
            m_pieceSaveData.PieceSaveItemsDic.Add(pieceId, item);
            return item;
        }

        /// <summary>
        /// 设置棋子组件存档数据
        /// </summary>
        /// <param name="pieceId">棋子在游戏中的唯一ID</param>
        /// <param name="comType">组件类型</param>
        /// <param name="data">组件存档数据</param>
        public void SetPieceCompData(long pieceId, PieceComType comType, BasePieceCompSaveData data)
        {
            var item = GetOrCreatePieceSaveDataItem(pieceId);
            if (item != null)
            {
                item.PieceCompSaveItems[comType] = data;
            }
        }

        /// <summary>
        /// 删除棋子存档数据
        /// </summary>
        /// <param name="pieceId">棋子在游戏中的唯一ID</param>
        /// <param name="comType">组件类型，如果为 null，则删除该棋子的所有组件数据</param>
        public void RemovePieceCompData(long pieceId, PieceComType? comType = null)
        {
            var item = GetPieceSaveDataItem(pieceId);
            if (item == null) return;

            if (comType != null)
            {
                item.PieceCompSaveItems.Remove(comType.Value);
            }
            else
            {
                item.PieceCompSaveItems.Clear();
            }

            // 如果该棋子的所有组件数据都删除了，则删除该棋子的存档数据项
            if (item.PieceCompSaveItems.Count == 0)
            {
                m_pieceSaveData.PieceSaveItemsDic.Remove(pieceId);
            }
        }

        #endregion

        #region 工具方法

        /// <summary>
        /// 将棋子实体添加到辅助字典中
        /// </summary>
        /// <param name="inGameId">棋子在游戏中的唯一ID</param>
        /// <param name="entity">棋子实体</param>
        private void AddPieceEntityToDictionaries(long inGameId, PieceEntity entity)
        {
            if (entity == null)
            {
                Debug.LogError($"[PieceModel] 尝试添加 null 棋子实体，InGameId: {inGameId}");
                return;
            }

            // 获取棋子位置并添加到位置索引字典
            var piecePos = entity.Position;
            var groupKey = GetPieceGroupKey(piecePos);

            if (!m_ZippedPieceListDic.TryGetValue(groupKey, out var pieceIds) || pieceIds == null)
            {
                pieceIds = new HashSet<long>();
                m_ZippedPieceListDic[groupKey] = pieceIds;
            }
            // 避免重复添加
            if (!pieceIds.Contains(inGameId)) pieceIds.Add(inGameId);


            // 记录棋子所属玩家ID
            var belonging = entity.BasicComp.Belonging;
            if (!PieceBelongSetDic.TryGetValue(belonging, out pieceIds) || pieceIds == null)
            {
                pieceIds = new HashSet<long>();
                PieceBelongSetDic[belonging] = pieceIds;
            }
            // 避免重复添加
            if (!pieceIds.Contains(inGameId)) pieceIds.Add(inGameId);
        }

        /// <summary>
        /// 从辅助字典里删除棋子
        /// </summary>
        /// <param name="inGameId">棋子在游戏中的唯一ID</param>
        /// <param name="pieceEntity">棋子实体</param>
        private void RemovePieceEntityFromDictionaries(long inGameId, PieceEntity pieceEntity)
        {
            // 从 ZippedPieceListDic 中删除棋子 ID
            var piecePos = pieceEntity.Position;
            var groupKey = GetPieceGroupKey(piecePos);
            if (ZippedPieceListDic.TryGetValue(groupKey, out var pieceIds) && pieceIds != null)
            {
                pieceIds.Remove(inGameId);

                // 如果该组中已经没有棋子了，删除该组
                if (pieceIds.Count == 0)
                {
                    ZippedPieceListDic.Remove(groupKey);
                }
            }

            // 从 PieceBelongSetDic 中删除棋子 ID
            var belonging = pieceEntity.BasicComp.Belonging;
            if (m_pieceBelongSetDic.TryGetValue(belonging, out var belongSet) && belongSet != null)
            {
                belongSet.Remove(inGameId);
                if (belongSet.Count == 0)
                    m_pieceBelongSetDic.Remove(belonging);
            }
        }

        /// <summary>
        /// 获取棋子位置对应的组键
        /// </summary>
        /// <param name="pos">棋子位置</param>
        /// <returns>组键（用于在字典中查找棋子列表）</returns>
        public Vector3Int GetPieceGroupKey(Vector3Int pos)
        {
            var scaled = new Vector3(pos.x / PIECE_BLOCK_SIZE.x, pos.y / PIECE_BLOCK_SIZE.y, 0);
            return Vector3Int.FloorToInt(scaled);
        }

        #endregion

        #region 资源加载相关
        /// <summary>
        /// 加载棋子 Icon
        /// </summary>
        /// <param name="pieceId"></param>
        /// <param name="target"></param>
        public void LoadPieceIcon(string pieceId, GameObject target)
        {
            // 生成路径
            var iconPath = GetPieceAssetPath(pieceId);
            // 加载
            ImageMgr.I.LoadSpriteToTarget(iconPath, target);
        }

        /// <summary>
        /// 生成棋子美术资源的路径
        /// </summary>
        /// <returns></returns>
        public string GetPieceAssetPath(string pieceId)
        {
            return $"Piece/{pieceId}.png";
        }

        #endregion

        #region 事件响应

        /// <summary>
        /// 响应加载玩家存档事件
        /// </summary>
        private void HandleLoadPlayerSaving()
        {
            InitPieceSaveDataFromSaveData().Forget();
        }

        /// <summary>
        /// 响应保存玩家存档事件
        /// </summary>
        private void HandleSavePlayerSaving()
        {
            SavePieceSaveDataToSaveData().Forget();
        }

        #endregion
    }

    public enum PieceEventEnum
    {
        PieceSelectChange,
        PieceClick
    }

    /// <summary>
    /// 棋子选中事件数据
    /// </summary>
    public struct PieceSelectEventData
    {
        /// <summary>
        /// 之前选中的棋子 ID
        /// </summary>
        public long PrevPieceId;

        /// <summary>
        /// 当前选中的棋子 ID
        /// </summary>
        public long CurrentPieceId;
    }

    /// <summary>
    /// 棋子点击事件数据
    /// </summary>
    public struct PieceClickEventData
    {
        /// <summary>
        /// 被点击的棋子控制器
        /// </summary>
        public PieceItemCtr PieceItemCtr;
    }
}