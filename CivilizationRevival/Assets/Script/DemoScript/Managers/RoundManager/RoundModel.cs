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
    /// 运行时回合数管理器
    /// </summary>
    public class RoundModel : BaseModel<RoundModel>
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void AutoInit() { I?.OnGameStart(); }

        protected override void OnEventRegiest()
        {
            base.OnEventRegiest();
            EventUtil.I.Register(SystemEventKey.LoadPlayerSaving, () => LoadRoundDataFromSaveData().Forget());
            EventUtil.I.Register(SystemEventKey.SavePlayerSaving, () => SaveRoundDataToSaveData().Forget());
        }

        /// <summary>
        /// 数据是否初始化完成（考虑到有异步内容）
        /// </summary>
        private bool m_isInited = false;

        /// <summary>
        /// 数据是否初始化完成（重写基类属性）
        /// </summary>
        public override bool IsInited => m_isInited;

        private RoundSaveData m_roundSaveData = null;

        public RoundSaveData CurRoundSaveData
        {
            get
            {
                if (m_roundSaveData == null)
                {
                    m_roundSaveData = new RoundSaveData();
                }
                return m_roundSaveData;
            }
        }

        /// <summary>
        /// 从保存的数据初始化回合数据
        /// </summary>
        public async UniTask LoadRoundDataFromSaveData()
        {
            m_roundSaveData = null;

            var data = await UserSaveDataModel.I.ReadUserDataAt<RoundSaveData>();
            if (data == null)
            {
                string saveName = UserSaveDataModel.I.PlayerSavingName ?? "未知";
                Debug.LogError($"[RoundModel] 回合数据读取失败\n" +
                    $"存档名称: {saveName}\n" +
                    $"可能原因: 文件不存在、文件格式错误或反序列化失败");
                return;
            }

            m_roundSaveData = data;
        }

        /// <summary>
        /// 将地图数据保存到存档
        /// </summary>
        public async UniTask SaveRoundDataToSaveData()
        {
            if (m_roundSaveData == null) return;
            await UserSaveDataModel.I.SaveUserDataAt(m_roundSaveData);
        }

        /// <summary>
        /// 设置数据初始化状态
        /// </summary>
        /// <param name="inited">是否已初始化</param>
        private void SetDataInited(bool inited)
        {
            m_isInited = inited;
        }


        /// <summary>
        /// 进入下一回合，重置所有角色的行动状态
        /// TODO: 将来在此处处理其余回合相关逻辑（如事件触发、资源刷新等）
        /// </summary>
        public void NextRound()
        {
            m_roundSaveData.nextRound();
            List<RoleEntity> actableRoles = RoleModel.I.GetAliveRoles();
            foreach (var role in actableRoles)
            {
                role.RestartAct();
            }
        }
    }
}