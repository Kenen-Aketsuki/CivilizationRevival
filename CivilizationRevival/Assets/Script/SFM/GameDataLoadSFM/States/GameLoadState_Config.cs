using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Demo.SFM
{

    /// <summary>
    /// 配置项初始化
    /// </summary>
    internal class GameLoadState_Config : BaseState
    {
        public override void onStateSet()
        {
            Debug.Log("[GameLoadState_Config] 开始加载Config");
            loadConfig();
        }

        private void loadConfig()
        {
            // 使用 AsyncWaiter 等待异步加载完成
            AsyncWaiter.I.WaitAsyncTask(
                ExecuteAllConfigActions(),
                callback: OnConfigLoadSuccess,
                callBackWhenFaild: OnConfigLoadError
            );
        }

        /// <summary>
        /// 执行所有配置加载操作（异步）
        /// </summary>
        /// <returns>UniTask，成功返回 true，失败抛出异常</returns>
        private async UniTask<bool> ExecuteAllConfigActions()
        {
            Debug.Log("[GameLoadState_Config] 开始执行 Config 初始化");

            // 从数据提供者获取 Config 类型的异步加载回调
            var configAsyncAction = GameStartTodoList.I.GetLoadAsyncActions(GameStartDelegeteType.Config);
            if (configAsyncAction != null)
            {
                // 获取所有注册的异步 Action
                var delegates = configAsyncAction.GetInvocationList();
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
                            Debug.LogError($"[GameLoadState_Config] Config 初始化异步 Action 执行失败: {e.Message}\n堆栈跟踪: {e.StackTrace}");
                        }
                    }
                }

                Debug.Log($"[GameLoadState_Config] Config 初始化完成: 成功 {successCount} 个, 失败 {failCount} 个");

                // 如果有失败，抛出最后一个异常
                if (failCount > 0 && lastException != null)
                {
                    throw lastException;
                }
            }
            else
            {
                Debug.LogWarning("[GameLoadState_Config] 没有注册的 Config 初始化 Action");
            }

            return true;
        }

        /// <summary>
        /// 配置加载成功回调
        /// </summary>
        private void OnConfigLoadSuccess(bool result)
        {
            Debug.Log("[GameLoadState_Config] 配置加载成功，进入下一状态");
            onConfigLoadSuccess();
        }

        /// <summary>
        /// 配置加载失败回调
        /// </summary>
        private void OnConfigLoadError(Exception exception)
        {
            Debug.LogError($"[GameLoadState_Config] 配置加载失败: {exception.Message}，转移到错误状态");
            onConfigLoadError();
        }

        private void onConfigLoadSuccess()
        {
            GameDataLoadSFM.I.setState<GameLoadState_ModelAsyncInit>();
        }

        private void onConfigLoadError()
        {
            GameDataLoadSFM.I.setState<GameLoadState_Err>();
        }
    }
}