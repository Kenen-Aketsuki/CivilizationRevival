using System;
using Demo;
using UnityEngine;

namespace Demo.SFM
{
    internal class GameLoadState_Success : BaseState
    {
        public override void onStateSet()
        {
            Debug.Log("加载完成");
            // 调用 Model 的生命周期
            ExecuteModelLifecycle();
        }

        /// <summary>
        /// 执行 Model 生命周期回调
        /// </summary>
        private void ExecuteModelLifecycle()
        {
            Debug.Log("[GameLoadState_Success] 开始执行 Model 生命周期回调");
        }
    }
}