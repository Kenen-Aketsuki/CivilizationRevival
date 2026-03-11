using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Demo.SFM
{
    /// <summary>
    /// 数据包初始化
    /// </summary>
    internal class GameLoadState_DataPack : BaseState
    {
        public override void onStateSet()
        {
            Debug.Log("开始进入DataPack流程");
            loadDataBackBase();
        }

        private void loadDataBackBase()
        {
            //TODO:DataPack加载

            // Task<int> tsk = Task.Run(() =>
            // {
            //     DataPackMgr.I.LoadDataPack();
            //     return 0;
            // });
            // AsyncWaiter.I.WaitAsyncTask(tsk, (resu) =>
            // {
            //     Debug.Log("数据包基本信息加载完成");
            //     GameDataLoadSFM.I.setState<GameLoadState_Success>();
            // }, (err) =>
            // {
            //     Debug.LogError(err.Message);
            //     GameDataLoadSFM.I.setState<GameLoadState_Err>();
            // });
        }
    }
}

