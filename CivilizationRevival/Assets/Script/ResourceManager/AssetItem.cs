using System;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

internal class AssetItem<T> : IReleaseable
{
    public T item { get; private set; }

    private int refCount;

    private AssetBundle assetBundle;
    
    private AsyncOperationHandle<T> addressableHandle;

    private ResLoadType loadType;

    public bool isRefCountZero
    {
        get
        {
            return refCount <= 0;
        }
    }

    public AssetItem(T item, ResLoadType loadType, AssetBundle bundle = null, AsyncOperationHandle<T> addressableHandle = default)
    {
        if (loadType == ResLoadType.AssetBundle && bundle == null)
        {
            throw new ArgumentNullException("从AssetBundle加载资源时需传入AB包实例");
        }
        
        if (loadType == ResLoadType.Addressable && !addressableHandle.IsValid())
        {
            throw new ArgumentException("从Addressable加载资源时需传入有效的AsyncOperationHandle");
        }

        this.item = item;
        refCount = 0;
        this.loadType = loadType;
        this.assetBundle = bundle;
        this.addressableHandle = addressableHandle;
    }

    public void AddRefCount()
    {
        refCount++;
    }

    public void ReduceRefCount()
    {
        refCount--;
    }

    public void Release()
    {
        switch (loadType)
        {
            case ResLoadType.AssetBundle:
                assetBundle.Unload(item as UnityEngine.Object);
                break;
            case ResLoadType.Addressable:
                if (addressableHandle.IsValid())
                {
                    Addressables.Release(addressableHandle);
                }
                break;
            case ResLoadType.DataPack:
                // 数据包资源由系统自动管理
                break;
        }
    }
}

enum ResLoadType
{
    DataPack,
    AssetBundle,
    Addressable
}
