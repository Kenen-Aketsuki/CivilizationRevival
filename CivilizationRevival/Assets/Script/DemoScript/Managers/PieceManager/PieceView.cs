using System.Collections.Generic;
using System.Linq;
using Demo.Map;
using UnityEngine;
using Utils;

namespace Demo.Piece
{
    /// <summary>
    /// 棋子系统的控制器，用于统一控制棋子的显示
    /// </summary>
    public class PieceView : MonoSingleton<PieceView>
    {
        // 棋子本体预制件
        [SerializeField] private GameObject m_PieceItemPrefab;

        // 棋子对象池父物体，用于存放棋子对象池
        [SerializeField] private RectTransform m_PieceItemPoolParent;

        // 棋子显示用父物体，用于放置显示中的棋子
        [SerializeField] private RectTransform m_PieceItemRoot;

        /// <summary>
        /// 棋子控制器字典，key - 棋子在游戏中的唯一ID，value - 棋子控制器
        /// </summary>
        private Dictionary<long, PieceItemCtr> m_PieceItemtDic;

        /// <summary>
        /// 棋子对象池
        /// </summary>
        public GameObjectPool PieceItemPool { get; private set; }

        protected override void Initialize()
        {
            // 初始化棋子存储列表
            if (m_PieceItemtDic != null)
            {
                m_PieceItemtDic.Clear();
            }
            else
            {
                m_PieceItemtDic = new();
            }

            // 初始化对象池
            var pool = GameObjectPoolManager.I.GetOrCreatePool(m_PieceItemPrefab, m_PieceItemPoolParent);
            if (pool == null)
            {
                throw new System.Exception("初始化棋子对象池失败");
            }
            PieceItemPool = pool;
        }

        #region 工具方法



        #endregion

        #region 查找棋子

        /// <summary>
        /// 获取某个位置上的所有棋子
        /// </summary>
        /// <param name="pos">目标位置</param>
        /// <returns></returns>
        public List<PieceItemCtr> GetPieceItemAtPos(Vector3Int pos)
        {
            var pieceIds = PieceModel.I.GetPieceIdsAtPos(pos);
            List<PieceItemCtr> result = new();
            foreach (var pieceId in pieceIds)
            {
                var pieceItem = GetPieceItemById(pieceId);
                if (pieceItem == null) continue;
                result.Add(pieceItem);
            }
            return result;
        }


        /// <summary>
        /// 获取棋子在游戏中的唯一ID对应的棋子控制器
        /// </summary>
        /// <param name="pieceId">棋子在游戏中的唯一ID</param>
        /// <returns></returns>
        public PieceItemCtr GetPieceItemById(long pieceId)
        {
            if (m_PieceItemtDic.TryGetValue(pieceId, out var pieceItemCtr))
            {
                return pieceItemCtr;
            }
            return null;
        }
        #endregion

        #region 新增棋子
        /// <summary>
        /// 根据存档数据创建棋子
        /// </summary>
        /// <param name="id">棋子在游戏中的唯一ID</param>
        /// <param name="dataEntity">棋子数据实体，如果为 null 则从存档数据创建</param>
        public void CreatePieceItemCtr(long id, PieceEntity dataEntity = null)
        {
            // 如果提供了实体但ID不匹配，则返回
            if (dataEntity != null && dataEntity.InGameId != id)
            {
                Debug.LogError($"[PieceView] 棋子实体ID不匹配，期望: {id}, 实际: {dataEntity.InGameId}");
                return;
            }

            // 如果不提供数据实体，就去 Model 里找
            if (dataEntity == null)
                dataEntity = PieceModel.I.GetPieceEntityById(id);

            // 检查实体是否提供
            if (dataEntity == null)
            {
                Debug.LogError($"[PieceView] 棋子视图创建失败: 数据实体不能为 null，棋子ID: {id}");
                return;
            }

            // 获取基础组件存档数据中的位置信息
            var basicSaveData = dataEntity.BasicSaveData;
            if (basicSaveData == null)
            {
                Debug.LogError($"[PieceView] 棋子 {id} 创建失败: 缺少基础组件存档数据");
                return;
            }

            // 从对象池获取棋子对象
            var go = PieceItemPool.Get();
            var pieceItemCtr = go?.GetComponent<PieceItemCtr>();
            if (pieceItemCtr == null)
            {
                Debug.LogError($"[PieceView] 棋子 {id} 创建失败: 无法获取有效的 PieceItemCtr 实例 - {go}");
                return;
            }

            // 初始化并放置棋子
            pieceItemCtr.transform.SetParent(m_PieceItemRoot);
            pieceItemCtr.Init(dataEntity);
            if (!m_PieceItemtDic.ContainsKey(id)) m_PieceItemtDic[id] = pieceItemCtr;
        }
        #endregion

        #region 删除棋子

        /// <summary>
        /// 根据 ID 删除棋子
        /// </summary>
        /// <param name="id"></param>
        public void RemovePieceById(long id)
        {
            PieceModel.I.RemovePieceEntityById(id);

            var pieceCtr = GetPieceItemById(id);
            if (pieceCtr == null) return;

            PieceItemPool.Release(pieceCtr.gameObject);
        }

        #endregion


        private bool isUnlock = true;
        void Update()
        {
            if (isUnlock && Input.GetKey(KeyCode.Space))
            {
                var entity = PieceModel.I.CreatePieceEntity("Infentry", Vector3Int.down);
                CreatePieceItemCtr(entity.InGameId, entity);
                isUnlock = false;
            }
        }
    }
}