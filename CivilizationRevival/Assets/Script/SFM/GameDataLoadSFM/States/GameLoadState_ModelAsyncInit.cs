using System;
using Demo;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Demo.SFM
{
    /// <summary>
    /// Model 异步初始化操作
    /// </summary>
    internal class GameLoadState_ModelAsyncInit : BaseState
    {
        public override void onStateSet()
        {
            Debug.Log("开始加载Model");
            loadModel();
        }

        private void loadModel()
        {
            // 使用 AsyncWaiter 等待异步加载完成
            AsyncWaiter.I.WaitAsyncTask(
                ExecuteAllModelActions(),
                callback: OnModelLoadSuccess,
                callBackWhenFaild: OnModelLoadError
            );
        }

        /// <summary>
        /// 执行所有 Model 初始化操作（异步）
        /// </summary>
        /// <returns>UniTask，成功返回 true，失败抛出异常</returns>
        private async UniTask<bool> ExecuteAllModelActions()
        {
            Debug.Log("[GameLoadState_ModelAsyncInit] 开始执行 Model 初始化");

            // 从数据提供者获取 Model 类型的异步加载回调
            var modelAsyncAction = GameStartTodoList.I.GetLoadAsyncActions(GameStartDelegeteType.ModelAsync);
            if (modelAsyncAction != null)
            {
                // 获取所有注册的异步 Action
                var delegates = modelAsyncAction.GetInvocationList();
                int successCount = 0;
                int failCount = 0;
                Exception lastException = null;

                // 依次执行异步委托
                foreach (var del in delegates)
                {
                    if (del is GameStartTodoList.AsyncInitAction asyncAction)
                    {
                        try
                        {
                            await asyncAction.Invoke();
                            successCount++;
                        }
                        catch (Exception e)
                        {
                            failCount++;
                            lastException = e;
                            Debug.LogError($"[GameLoadState_ModelAsyncInit] Model 初始化异步 Action 执行失败: {e.Message}\n堆栈跟踪: {e.StackTrace}");
                        }
                    }
                }

                Debug.Log($"[GameLoadState_ModelAsyncInit] Model 初始化完成: 成功 {successCount} 个, 失败 {failCount} 个");

                // 如果有失败，抛出最后一个异常
                if (failCount > 0 && lastException != null)
                {
                    throw lastException;
                }
            }
            else
            {
                Debug.LogWarning("[GameLoadState_ModelAsyncInit] 没有注册的 Model 初始化 Action");
            }

            return true;
        }

        /// <summary>
        /// Model 加载成功回调
        /// </summary>
        private void OnModelLoadSuccess(bool result)
        {
            Debug.Log("[GameLoadState_ModelAsyncInit] Model加载成功，进入下一状态");
            GameDataLoadSFM.I.setState<GameLoadState_Success>();
        }

        /// <summary>
        /// Model 加载失败回调
        /// </summary>
        private void OnModelLoadError(Exception exception)
        {
            Debug.LogError($"[GameLoadState_ModelAsyncInit] Model加载失败: {exception.Message}，转移到错误状态");
            GameDataLoadSFM.I.setState<GameLoadState_Err>();
        }
    }
}

