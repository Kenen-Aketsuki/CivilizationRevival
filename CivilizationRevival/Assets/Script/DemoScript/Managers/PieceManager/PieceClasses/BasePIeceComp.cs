using System.Collections.Generic;
using Cfg;
using Demo.XmlUtil;

namespace Demo.Piece
{
    /// <summary>
    /// 内部接口，用于组件访问 PieceEntity 的存档数据（类似 C++ 友元）
    /// </summary>
    internal interface IPieceEntityInternal
    {
        T GetComSaveData<T>(PieceComType comType) where T : BasePieceCompSaveData, new();
        void SetComSaveData<T>(PieceComType comType, BasePieceCompSaveData value) where T : BasePieceCompSaveData, new();
    }

    public interface IPieceComponent
    {
        /// <summary>
        /// 组件类型
        /// </summary>
        PieceComType ComType { get; }

        /// <summary>
        /// 初始化组件
        /// </summary>
        /// <param name="entity">棋子实体</param>
        void InitComp(PieceEntity entity);

        void OnCompDestroy();
    }

    /// <summary>
    /// 棋子组件基类
    /// </summary>
    /// <typeparam name="TData">存档数据类型</typeparam>
    public abstract class BasePieceComp<TCfg, TData> : IPieceComponent
    where TData : BasePieceCompSaveData, new()
    where TCfg : PieceComBase
    {
        private TData m_SaveData = null;
        /// <summary>
        /// 存档数据
        /// </summary>
        public TData SaveData => m_SaveData;

        /// <summary>
        /// 组件配置
        /// </summary>
        public TCfg Cfg
        {
            get
            {
                if (Entity?.Cfg == null)
                {
                    return null;
                }

                // 从配置列表中查找基础组件配置
                foreach (var compCfg in Entity.Cfg.ComponentConfigs)
                {
                    if (compCfg != null && compCfg.ComType == ComType)
                    {
                        return compCfg as TCfg;
                    }
                }

                return null;
            }
        }

        private PieceEntity m_Entity = null;
        /// <summary>
        /// 棋子实体
        /// </summary>
        public PieceEntity Entity => m_Entity;

        abstract public PieceComType ComType { get; }

        /// <summary>
        /// 初始化组件
        /// </summary>
        /// <param name="entity">棋子实体</param>
        virtual public void InitComp(PieceEntity entity)
        {
            m_Entity = entity;
            // 通过内部接口访问存档数据（类似 C++ 友元）
            var internalEntity = (IPieceEntityInternal)entity;
            // 此处数据引用和 Entity 字典中的引用一致，理论上不需要手动保存
            TData saveData = internalEntity.GetComSaveData<TData>(ComType);
            if (saveData == null)
            {
                saveData = CreateNewSaveData();
                internalEntity.SetComSaveData<TData>(ComType, saveData);
            }
            m_SaveData = saveData;
        }

        /// <summary>
        /// 创建新的存档数据
        /// </summary>
        /// <returns>新的存档数据</returns>
        virtual public TData CreateNewSaveData()
        {
            return new TData();
        }

        /// <summary>
        /// 组件销毁时调用
        /// </summary>
        virtual public void OnCompDestroy() { }
    }

    /// <summary>
    /// 棋子组件存档数据基类
    /// </summary>
    public abstract class BasePieceCompSaveData { }
}