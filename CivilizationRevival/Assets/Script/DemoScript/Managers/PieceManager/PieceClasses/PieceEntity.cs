using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Xml.Serialization;
using Cfg;
using Demo.XmlUtil;
using UnityEngine;
using Utils;

namespace Demo.Piece
{
    /// <summary>
    /// 基础棋子
    /// </summary>
    public class PieceEntity : IPieceEntityInternal
    {
        /// <summary>
        /// 棋子可用行动项
        /// </summary>
        public List<PieceActionItem> ActionItems { get; private set; } = new();

        /// <summary>
        /// 棋子组件字典
        /// </summary>
        private Dictionary<PieceComType, IPieceComponent> m_Coms = new();

        /// <summary>
        /// 棋子ID，用于标识棋子类型
        /// </summary>
        public string PieceType => BasicSaveData?.PieceType ?? m_TmpType;

        /// <summary>
        /// 临时ID，用于初始化时临时读取
        /// </summary>
        private string m_TmpType = "";

        /// <summary>
        /// 棋子在游戏中的唯一ID，用于标识棋子在游戏中的唯一性
        /// </summary>
        public long InGameId { get; private set; } = -1;

        /// <summary>
        /// 棋子位置
        /// </summary>
        public Vector3Int Position => BasicSaveData.Position;

        /// <summary>
        /// 棋子配置
        /// </summary>
        public PieceCfg Cfg
        {
            get
            {
                return PieceCfgProvider.I.GetCfgByKey(PieceType);
            }
        }
        #region 存档数据快捷访问

        /// <summary> 基础棋子存档数据 </summary>
        public PieceBasicSaveData BasicSaveData => GetComSaveData<PieceBasicSaveData>(PieceComType.Basic);

        #endregion

        #region 组件快捷访问

        /// <summary> 基础棋子存档数据 </summary>
        public PieceBasicComp BasicComp => GetComponent<PieceBasicComp>(PieceComType.Basic);

        #endregion

        // 显式实现内部接口（类似 C++ 友元访问）
        T IPieceEntityInternal.GetComSaveData<T>(PieceComType comType) => GetComSaveData<T>(comType);
        void IPieceEntityInternal.SetComSaveData<T>(PieceComType comType, BasePieceCompSaveData value) => SetComSaveData(comType, (T)value);

        /// <summary>
        /// 获取每个组件的存档数据
        /// </summary>
        /// <typeparam name="T">存档数据类型</typeparam>
        /// <param name="comType">组件类型</param>
        /// <returns>返回存档数据</returns>
        protected T GetComSaveData<T>(PieceComType comType) where T : BasePieceCompSaveData, new()
        {
            var saveData = PieceModel.I.GetPieceSaveDataByPieceId(InGameId);
            if (saveData == null)
            {
                return null;
            }
            var isSuc = saveData.TryGetValue(comType, out var value);
            if (!isSuc && CheckHasComCfg(comType))
            {
                return null;
            }
            return (T)value;
        }

        /// <summary>
        /// 保存每个组件的存档数据
        /// </summary>
        /// <typeparam name="T">存档数据类型</typeparam>
        /// <param name="comType">组件类型</param>
        /// <param name="value">存档数据</param>
        protected void SetComSaveData<T>(PieceComType comType, T value) where T : BasePieceCompSaveData, new()
        {
            PieceModel.I.SetPieceCompData(InGameId, comType, value);
        }

        /// <summary>
        /// 检查组件配置是否存在
        /// </summary>
        /// <param name="comType">组件类型</param>
        /// <returns>是否存在</returns>
        protected bool CheckHasComCfg(PieceComType comType)
        {
            if (Cfg == null) return false;
            foreach (var com in Cfg.ComponentConfigs)
            {
                if (com.ComType == comType)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 添加组件
        /// </summary>
        /// <param name="comType">组件类型</param>
        /// <param name="comp">组件实例</param>
        protected void AddComponent(PieceComType comType, IPieceComponent comp)
        {
            m_Coms[comType] = comp;
        }

        /// <summary>
        /// 删除组件
        /// </summary>
        /// <param name="comType">要删除的组件，默认全部删除</param>
        protected void RemoveComponent(PieceComType comType)
        {
            if (m_Coms == null) return;

            // 删除指定的
            var isSuc = m_Coms.TryGetValue(comType, out var comp);
            if (!isSuc)
            {
                UnityEngine.Debug.LogError("[PieceEntity] 你在删除一个不存在的组件！");
                return;
            }

            comp.OnCompDestroy();
            m_Coms.Remove(comType);
        }

        /// <summary>
        /// 清空所有的组件
        /// </summary>
        protected void ClearComponent()
        {
            foreach (var kvp in m_Coms)
            {
                var compInner = kvp.Value;
                compInner.OnCompDestroy();
            }
            m_Coms.Clear();
        }

        /// <summary>
        /// 获取组件
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="comType"></param>
        /// <returns></returns>
        public T GetComponent<T>(PieceComType comType) where T : class, IPieceComponent
        {
            var isSuc = m_Coms.TryGetValue(comType, out var comp);
            if (!isSuc)
            {
                UnityEngine.Debug.LogError($"组件不存在: {comType}");
                return null;
            }
            return (T)comp;
        }

        /// <summary>
        /// 初始化新的棋子实体，会自动分配游戏内 ID
        /// </summary>
        /// <param name="pieceType">棋子类型</param>
        /// <param name="inGameId">局内唯一 ID </param>
        /// <returns>是否成功</returns>
        public bool InitEntityWith(string pieceType, long inGameId)
        {
            if (pieceType == "" || inGameId <= 0)
            {
                UnityEngine.Debug.LogError($"[PieceEntity]  {inGameId} - {pieceType} 传入棋子类型为空");
                return false;
            }

            var pieceCfg = PieceCfgProvider.I.GetCfgByKey(pieceType);
            if (pieceCfg == null)
            {
                UnityEngine.Debug.LogError($"[PieceEntity]  {pieceType} 初始化失败：棋子 ID 对应配置不存在");
                return false;
            }

            InGameId = inGameId;
            m_TmpType = pieceType;

            // 依次初始化组件
            foreach (var comCfg in pieceCfg.ComponentConfigs)
            {
                var comp = (IPieceComponent)Activator.CreateInstance(comCfg.CompType);
                comp.InitComp(this);
                AddComponent(comCfg.ComType, comp);
            }

            return true;
        }

        /// <summary>
        /// 注册棋子可用行动项
        /// </summary>
        /// <param name="actionItem">棋子可用行动项</param>
        public void RegisterActionItem(PieceActionItem actionItem)
        {
            if (ActionItems.Contains(actionItem))
            {
                UnityEngine.Debug.LogError($"[PieceEntity] 你在注册一个已经注册的行动项！{actionItem.ActionId}");
                return;
            }
            ActionItems.Add(actionItem);
        }
        // TODO: 在保存时设置此棋子为 “脏”，用于记录那些棋子需要进行保存
    }

    /// <summary>
    /// 棋子可用行动项
    /// 用于每个组件注册自己的棋子可用行动项
    /// </summary>
    public struct PieceActionItem
    {
        /// <summary>
        ///  动作ID
        /// </summary>
        public string ActionId { get; set; }

        /// <summary>
        /// 动作显示名称
        /// </summary>
        public string DisplayName { get; set; }


        /// <summary>
        /// 动作处理委托
        /// </summary>
        public Action ActionHandler { get; set; }

        /// <summary>
        /// 是否可以执行动作委托
        /// </summary>
        /// <returns>是否可以执行</returns>
        public Func<bool> CanActionHandler { get; set; }
    }
}