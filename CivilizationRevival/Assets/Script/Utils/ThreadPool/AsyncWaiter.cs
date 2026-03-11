using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

/// <summary>
/// 异步任务等待器
/// 使用 UniTask 等待异步操作完成，并提供成功/失败回调机制
/// 继承自 MonoSingleton，提供单例访问
/// </summary>
public class AsyncWaiter : MonoSingleton<AsyncWaiter>
{
    /// <summary>
    /// 等待 UniTask 完成并执行回调（有返回值版本）
    /// 使用 UniTask 直接等待，完成后根据结果调用相应的回调
    /// </summary>
    /// <typeparam name="T">UniTask 的返回值类型</typeparam>
    /// <param name="taskToWait">要等待的 UniTask</param>
    /// <param name="callback">成功回调，参数为 UniTask 的返回值</param>
    /// <param name="callBackWhenFaild">失败回调，参数为异常信息</param>
    /// <example>
    /// <code>
    /// var task = SomeAsyncMethod();
    /// AsyncWaiter.I.WaitAsyncTask(task, 
    ///     callback: (result) => Debug.Log($"结果: {result}"),
    ///     callBackWhenFaild: (ex) => Debug.LogError($"错误: {ex.Message}")
    /// );
    /// </code>
    /// </example>
    public void WaitAsyncTask<T>(UniTask<T> taskToWait, Action<T> callback = null, Action<Exception> callBackWhenFaild = null)
    {
        WaitAsyncTaskInternal(taskToWait, callback, callBackWhenFaild).Forget();
    }

    /// <summary>
    /// 等待 UniTask 完成并执行回调（无返回值版本）
    /// 使用 UniTask 直接等待，完成后根据结果调用相应的回调
    /// </summary>
    /// <param name="taskToWait">要等待的 UniTask</param>
    /// <param name="callback">成功回调，无参数</param>
    /// <param name="callBackWhenFaild">失败回调，参数为异常信息</param>
    /// <example>
    /// <code>
    /// var task = SomeAsyncMethod();
    /// AsyncWaiter.I.WaitAsyncTask(task, 
    ///     callback: () => Debug.Log("完成"),
    ///     callBackWhenFaild: (ex) => Debug.LogError($"错误: {ex.Message}")
    /// );
    /// </code>
    /// </example>
    public void WaitAsyncTask(UniTask taskToWait, Action callback = null, Action<Exception> callBackWhenFaild = null)
    {
        WaitAsyncTaskInternal(taskToWait, callback, callBackWhenFaild).Forget();
    }

    /// <summary>
    /// 内部方法：等待 UniTask&lt;T&gt; 完成并处理结果
    /// 使用 await 直接等待 UniTask，完成后获取结果并调用相应回调
    /// </summary>
    /// <typeparam name="T">返回值类型</typeparam>
    /// <param name="taskToWait">要等待的 UniTask</param>
    /// <param name="callback">成功回调</param>
    /// <param name="callBackWhenFaild">失败回调</param>
    /// <returns>UniTask</returns>
    private async UniTaskVoid WaitAsyncTaskInternal<T>(UniTask<T> taskToWait, Action<T> callback, Action<Exception> callBackWhenFaild)
    {
        try
        {
            // 直接使用 await 等待 UniTask 完成
            T result = await taskToWait;
            
            // 任务执行成功，调用成功回调并传递结果
            if (callback != null) callback(result);
        }
        catch (Exception ex)
        {
            // 任务执行失败，记录错误并调用失败回调
            Debug.LogError($"UniTask 执行失败: {ex.Message}");
            if (callBackWhenFaild != null) callBackWhenFaild(ex);
        }
    }

    /// <summary>
    /// 内部方法：等待 UniTask 完成并处理结果（无返回值版本）
    /// 使用 await 直接等待 UniTask，完成后调用相应回调
    /// </summary>
    /// <param name="taskToWait">要等待的 UniTask</param>
    /// <param name="callback">成功回调</param>
    /// <param name="callBackWhenFaild">失败回调</param>
    /// <returns>UniTask</returns>
    private async UniTaskVoid WaitAsyncTaskInternal(UniTask taskToWait, Action callback, Action<Exception> callBackWhenFaild)
    {
        try
        {
            // 直接使用 await 等待 UniTask 完成
            await taskToWait;
            
            // 任务执行成功，调用成功回调
            if (callback != null) callback();
        }
        catch (Exception ex)
        {
            // 任务执行失败，记录错误并调用失败回调
            Debug.LogError($"UniTask 执行失败: {ex.Message}");
            if (callBackWhenFaild != null) callBackWhenFaild(ex);
        }
    }
}
