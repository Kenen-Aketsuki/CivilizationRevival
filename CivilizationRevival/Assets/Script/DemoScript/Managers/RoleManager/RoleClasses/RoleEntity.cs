using System;
using UnityEngine;
using Utils;

namespace Demo.Role
{
    /// <summary>
    /// 角色运行时实体
    /// </summary>
    [System.Serializable]
    public class RoleEntity
    {
        // ============ 基础属性 ============
        private long _id;
        private string _name;
        private RoleActionEnum _actionState;

        public long Id => _id;
        public string Name => _name;
        public RoleActionEnum ActionState => _actionState;

        public bool CanAct => _actionState == RoleActionEnum.BeforeAction;
        public bool IsAlive => _actionState != RoleActionEnum.Died;

        // ============ 构造函数 ============

        /// <summary>
        /// 创建新角色
        /// </summary>
        public RoleEntity(string name)
        {
            _id = TimestampIdGenerator.I.GetNextId();
            _name = name;
            _actionState = RoleActionEnum.BeforeAction;
        }

        /// <summary>
        /// 从存档数据重建角色
        /// </summary>
        public RoleEntity(RoleSaveData saveData)
        {
            _id = saveData.id;
            _name = saveData.name;
            _actionState = saveData.actionState;
        }

        // ============ 业务逻辑方法 ============

        public void RestartAct()
        {
            _actionState = RoleActionEnum.BeforeAction;
        }

        public void StartAct()
        {
            if (!CanAct) return;

            _actionState = RoleActionEnum.InAction;
            // TODO: 执行行动逻辑（外部调用）
            _actionState = RoleActionEnum.AfterAction;
        }

        // ============ 序列化方法 ============

        public RoleSaveData ToSaveData()
        {
            return new RoleSaveData
            {
                id = _id,
                name = _name,
                actionState = _actionState
            };
        }

        public enum RoleActionEnum
        {
            BeforeAction,   // 未行动
            InAction,       // 行动中
            AfterAction,    // 行动结束
            Died,           // 去世
        }
    }
}