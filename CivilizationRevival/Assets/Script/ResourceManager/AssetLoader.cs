using System;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

/// <summary>
/// 通用资源加载器（统一使用 Addressable）
/// </summary>
public class AssetLoader
{
    /// <summary>
    /// 加载资源
    /// </summary>
    /// <typeparam name="T">资源类型</typeparam>
    /// <param name="path">资源路径</param>
    /// <param name="callback">加载完成回调</param>
    /// <param name="args">回调参数</param>
    public static void LoadResource<T>(string path, Action<T, object> callback, object args = null) where T : UnityEngine.Object
    {
        // 检查缓存
        IReleaseable storedItem = ReleaseMgr.I.GetResourceItem(path);
        if (storedItem != null)
        {
            ReleaseMgr.I.AddResource(path);
            if (callback != null) callback((storedItem as AssetItem<T>).item, args);
            return;
        }

        LoadFromAddressable(path, callback, args);
    }

    /// <summary>
    /// 同步加载资源（使用 Addressable 的 WaitForCompletion）
    /// </summary>
    /// <typeparam name="T">资源类型</typeparam>
    /// <param name="path">资源路径</param>
    /// <returns>加载的资源，失败返回null</returns>
    public static T LoadResourceSync<T>(string path) where T : UnityEngine.Object
    {
        // 检查缓存
        IReleaseable storedItem = ReleaseMgr.I.GetResourceItem(path);
        if (storedItem != null)
        {
            ReleaseMgr.I.AddResource(path);
            return (storedItem as AssetItem<T>).item;
        }

        return LoadFromAddressableSync<T>(path);
    }

    /// <summary>
    /// 释放资源
    /// </summary>
    /// <param name="path">资源路径</param>
    public static void ReleaseResource(string path)
    {
        ReleaseMgr.I.ReleaseResource(path);
    }

    /// <summary>
    /// 检查资源是否存在
    /// </summary>
    /// <param name="path">资源路径</param>
    /// <returns>是否存在</returns>
    public static bool HasResource(string path)
    {
        return ReleaseMgr.I.GetResourceItem(path) != null;
    }

    /// <summary>
    /// 从Addressable加载资源
    /// </summary>
    /// <typeparam name="T">资源类型</typeparam>
    /// <param name="path">资源路径</param>
    /// <param name="callback">加载完成回调</param>
    /// <param name="args">回调参数</param>
    private static void LoadFromAddressable<T>(string path, Action<T, object> callback, object args = null) where T : UnityEngine.Object
    {
        var handle = Addressables.LoadAssetAsync<T>(path);
        handle.Completed += (operation) =>
        {
            if (operation.Status == AsyncOperationStatus.Succeeded)
            {
                ReleaseMgr.I.AddResource(path, new AssetItem<T>(operation.Result, ResLoadType.Addressable, addressableHandle: operation));
                if (callback != null) callback(operation.Result, args);
            }
            else
            {
                Debug.LogError($"加载Addressable资源失败: {path}, 错误: {operation.OperationException}");
                if (callback != null) callback(null, args);
            }
        };
    }

    /// <summary>
    /// 从Addressable同步加载资源
    /// </summary>
    /// <typeparam name="T">资源类型</typeparam>
    /// <param name="path">资源路径</param>
    /// <returns>加载的资源</returns>
    private static T LoadFromAddressableSync<T>(string path) where T : UnityEngine.Object
    {
        try
        {
            var handle = Addressables.LoadAssetAsync<T>(path);
            var resource = handle.WaitForCompletion();
            
            if (handle.Status == AsyncOperationStatus.Succeeded)
            {
                ReleaseMgr.I.AddResource(path, new AssetItem<T>(resource, ResLoadType.Addressable, addressableHandle: handle));
                return resource;
            }
            else
            {
                Debug.LogError($"同步加载Addressable资源失败: {path}");
                return null;
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"同步加载Addressable资源失败: {path}, 错误: {e.Message}");
            return null;
        }
    }
}
