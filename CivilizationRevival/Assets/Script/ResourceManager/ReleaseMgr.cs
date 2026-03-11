using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

internal class ReleaseMgr : BaseSingleton<ReleaseMgr>
{
    private Dictionary<string, IReleaseable> releaseables = new Dictionary<string, IReleaseable>();

    public void ReleaseResource(string resUrl)
    {
        if (releaseables.ContainsKey(resUrl))
        {
            releaseables[resUrl].ReduceRefCount();
            if (releaseables[resUrl].isRefCountZero)
            {
                releaseables[resUrl].Release();
                releaseables.Remove(resUrl);
            }
        }
    }

    public void AddResource(string resUrl, IReleaseable resItem = null)
    {
        if (!releaseables.ContainsKey(resUrl))
        {
            releaseables.Add(resUrl, resItem);
            return;
        }else if(resItem == null){
            releaseables.TryGetValue(resUrl, out resItem);
        }

        if(resItem != null)
        {
            resItem.AddRefCount();
            return;
        }
        throw new ArgumentNullException($"{resUrl} 指代的resItem不能为空");
    }

    public IReleaseable GetResourceItem(string resUrl)
    {
        IReleaseable resItem;
        releaseables.TryGetValue(resUrl, out resItem);
        return resItem;
    }

    public void DebugFunc()
    {
        if(releaseables.Count <= 0)
        {
            Debug.Log("当前通用资源储备为空");
            return;
        }

        Debug.Log(releaseables.Count);
        foreach(KeyValuePair<string, IReleaseable> kvp in releaseables)
        {
            Debug.Log(kvp.Key + " —— "+ kvp.Value.isRefCountZero);
        }
    }
}

