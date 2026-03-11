using System;
using System.Linq;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Demo.Role;
using Demo.UserSave;
using UnityEngine;
using Utils;

namespace Demo.Runtime
{
    /// <summary>
    /// 专门管理角色的运行时管理器
    /// </summary>
    public class RoleModel : BaseModel<RoleModel>
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void AutoInit() { I?.OnGameStart(); }

        protected override void OnEventRegiest()
        {
            base.OnEventRegiest();
            EventUtil.I.Register(SystemEventKey.LoadPlayerSaving, () => LoadRolesDataFromSaveData().Forget());
            EventUtil.I.Register(SystemEventKey.SavePlayerSaving, () => SaveRolesDataToSaveData().Forget());
        }

        /// <summary>
        /// 数据是否初始化完成（考虑到有异步内容）
        /// </summary>
        private bool m_isInited = false;

        /// <summary>
        /// 数据是否初始化完成（重写基类属性）
        /// </summary>
        public override bool IsInited => m_isInited;

        private RoleSaveList m_roleSaveData = null;

        public RoleSaveList CurRoleSaveList
        {
            get
            {
                if (m_roleSaveData == null)
                {
                    m_roleSaveData = new RoleSaveList();
                }
                return m_roleSaveData;
            }
        }

        /// <summary>
        /// 从保存的数据初始化角色列表数据
        /// </summary>
        public async UniTask LoadRolesDataFromSaveData()
        {
            m_roleSaveData = null;

            var data = await UserSaveDataModel.I.ReadUserDataAt<RoleSaveList>();
            if (data == null)
            {
                string saveName = UserSaveDataModel.I.PlayerSavingName ?? "未知";
                Debug.LogError($"[RoleModel] 角色数据读取失败\n" +
                    $"存档名称: {saveName}\n" +
                    $"可能原因: 文件不存在、文件格式错误或反序列化失败");
                return;
            }

            m_roleSaveData = data;
            List<RoleSaveData> loadRoleList = m_roleSaveData.Roles;
            ClearAllRoles();
            foreach (var roleData in loadRoleList)
            {
                var id = roleData.id;
                _roles[id] = new RoleEntity(roleData);
            }
        }

        /// <summary>
        /// 将角色列表数据保存到存档
        /// </summary>
        public async UniTask SaveRolesDataToSaveData()
        {
            if (m_roleSaveData == null) return;
            List<RoleSaveData> list = new();
            foreach (var roleEntity in _roles.Values)
            {
                list.Add(roleEntity.ToSaveData());
            }
            m_roleSaveData.Roles = list;
            await UserSaveDataModel.I.SaveUserDataAt(m_roleSaveData);
        }

        /// <summary>
        /// 设置数据初始化状态
        /// </summary>
        /// <param name="inited">是否已初始化</param>
        private void SetDataInited(bool inited)
        {
            m_isInited = inited;
        }

        private Dictionary<long, RoleEntity> _roles = new();

        // 角色管理方法（专注于角色相关逻辑）
        public RoleEntity CreateRole(string name)
        {
            var role = new RoleEntity(name);
            _roles[role.Id] = role;
            return role;
        }

        public RoleEntity GetRole(long roleId) => _roles.TryGetValue(roleId, out var role) ? role : null;
        public List<RoleEntity> GetAllRoles() => new List<RoleEntity>(_roles.Values);
        public bool RemoveRole(long roleId) => _roles.Remove(roleId);
        public void ClearAllRoles() => _roles.Clear();

        // 角色特定逻辑
        public List<RoleEntity> GetActableRoles()
        {
            var result = new List<RoleEntity>();
            foreach (var role in _roles.Values)
            {
                if (role.CanAct) result.Add(role);
            }
            return result;
        }

        public List<RoleEntity> GetAliveRoles()
        {
            var result = new List<RoleEntity>();
            foreach (var role in _roles.Values)
            {
                if (role.IsAlive) result.Add(role);
            }
            return result;
        }
    }
}