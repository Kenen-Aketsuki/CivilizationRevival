using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

/// <summary>
/// 图片资源管理器
/// </summary>
public class ImageMgr : BaseSingleton<ImageMgr>
{
    /// <summary>
    /// 游戏图片资源的基础路径
    /// </summary>
    public static readonly string GameTexturesBasePath = "Assets/GameAssets/Textures";

    //支持的图片扩展名
    string[] IMAGE_EXPAND_NAMES = { ".png", ".jpg" };

    /// <summary>
    /// 将相对路径转换为完整路径
    /// 编辑器环境下拼接基础路径，生产环境下直接返回（Addressable使用标签或相对路径）
    /// </summary>
    /// <param name="relativePath">相对路径</param>
    /// <returns>完整路径（编辑器）或原路径（生产环境）</returns>
    private string GetFullPath(string relativePath)
    {
        if (string.IsNullOrEmpty(relativePath))
        {
            return relativePath;
        }

#if UNITY_EDITOR
        // 编辑器环境：如果已经是完整路径（以 Assets/ 开头），直接返回；否则拼接基础路径
        if (relativePath.StartsWith("Assets/"))
        {
            return relativePath;
        }
        return $"{GameTexturesBasePath}/{relativePath}";
#else
        // 生产环境：直接返回相对路径（Addressable使用标签或相对路径）
        return relativePath;
#endif
    }

    //Debug用函数
    //将图片分割成一个Sprite
    public void DebugFunc(string path)
    {
        Debug.Log(path + "\n这是Debug");
    }

    /// <summary>
    /// 获取数据包中图片
    /// </summary>
    /// <param name="imagePath">图片路径，不需要扩展名</param>
    /// <param name="callback">加载完成回调</param>
    /// <param name="args">回调参数</param>
    /// <exception cref="PathIsNullException">路径为空</exception>
    /// <exception cref="FileNotFoundException">文件不存在</exception>
    public void LoadDataPackImg(string imagePath, Action<Texture2D, object> callback, object args = null)
    {
        IReleaseable storedItem = ReleaseMgr.I.GetResourceItem(imagePath);
        if (storedItem != null)
        {
            ReleaseMgr.I.AddResource(imagePath);
            if (callback != null) callback((storedItem as AssetItem<Texture2D>).item, args);
            return;
        }

        if (string.IsNullOrEmpty(imagePath)) throw new PathIsNullException();

        int i = 0;
        string finalPath = "";
        for (; i < IMAGE_EXPAND_NAMES.Length; i++)
        {
            finalPath = imagePath + IMAGE_EXPAND_NAMES[i];
            if (File.Exists(imagePath + IMAGE_EXPAND_NAMES[i])) break;
        }
        if (i == IMAGE_EXPAND_NAMES.Length) throw new FileNotFoundException(imagePath);

        UnityWebRequest www = UnityWebRequestTexture.GetTexture("file:///" + finalPath);
        UnityWebRequestAsyncOperation opera = www.SendWebRequest();

        IEnumerator WwwWaiter()
        {
            while (!opera.isDone)
            {
                yield return null;
            }
            Texture2D texture = DownloadHandlerTexture.GetContent(www);
            texture.name = Path.GetFileName(finalPath);
            ReleaseMgr.I.AddResource(imagePath, new AssetItem<Texture2D>(texture, ResLoadType.DataPack));
            if (callback != null) callback(texture, args);
        }

        AsyncWaiter.I.StartCoroutine(WwwWaiter());
    }

    /// <summary>
    /// 加载图片资源（通用方法）
    /// </summary>
    /// <param name="imagePath">图片路径（相对路径或完整路径）</param>
    /// <param name="callback">加载完成回调</param>
    /// <param name="args">回调参数</param>
    public void LoadImg(string imagePath, Action<Texture2D, object> callback, object args = null)
    {
        string fullPath = GetFullPath(imagePath);
        AssetLoader.LoadResource<Texture2D>(fullPath, callback, args);
    }

    /// <summary>
    /// 加载Sprite资源（通用方法）
    /// </summary>
    /// <param name="spritePath">Sprite路径（相对路径或完整路径）</param>
    /// <param name="callback">加载完成回调</param>
    /// <param name="args">回调参数</param>
    public void LoadSprite(string spritePath, Action<Sprite, object> callback, object args = null)
    {
        string fullPath = GetFullPath(spritePath);
        AssetLoader.LoadResource<Sprite>(fullPath, callback, args);
    }

    /// <summary>
    /// 同步加载图片资源
    /// </summary>
    /// <param name="imagePath">图片路径（相对路径或完整路径）</param>
    /// <returns>加载的图片，失败返回null</returns>
    public Texture2D LoadImgSync(string imagePath)
    {
        string fullPath = GetFullPath(imagePath);
        return AssetLoader.LoadResourceSync<Texture2D>(fullPath);
    }

    /// <summary>
    /// 同步加载Sprite资源
    /// </summary>
    /// <param name="spritePath">Sprite路径（相对路径或完整路径）</param>
    /// <returns>加载的Sprite，失败返回null</returns>
    public Sprite LoadSpriteSync(string spritePath)
    {
        string fullPath = GetFullPath(spritePath);
        return AssetLoader.LoadResourceSync<Sprite>(fullPath);
    }

    /// <summary>
    /// 释放图片资源
    /// </summary>
    /// <param name="imagePath">图片路径（相对路径或完整路径）</param>
    public void ReleaseImg(string imagePath)
    {
        string fullPath = GetFullPath(imagePath);
        AssetLoader.ReleaseResource(fullPath);
    }

    /// <summary>
    /// 检查图片资源是否存在
    /// </summary>
    /// <param name="imagePath">图片路径</param>
    /// <returns>是否存在</returns>
    private bool HasImg(string imagePath)
    {
        return AssetLoader.HasResource(imagePath);
    }

    /// <summary>
    /// 根据传入2D纹理生成精灵数组，可以按照网格进行分割。默认不分割
    /// </summary>
    /// <param name="texture">纹理</param>
    /// <param name="xCount">列数</param>
    /// <param name="yCount">行数</param>
    /// <returns>Sprite列表，按照从左到右从上到下的顺序</returns>
    public List<Sprite> GernSprite(Texture2D texture, int xCount = 1, int yCount = 1)
    {
        List<Sprite> sprites = new List<Sprite>();
        if (texture == null) return sprites;

        //计算
        float xStep = texture.width / xCount;
        float yStep = texture.height / yCount;

        for (int j = 0; j < yCount; j++)
        {
            for (int i = 0; i < xCount; i++)
            {
                Rect rect = new Rect(xStep * i, yStep * j, xStep, yStep);
                Sprite spr = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f));
                sprites.Add(spr);
            }
        }

        return sprites;
    }

    #region 自动图片加载器接口
    /// <summary>
    /// 加载 Sprite 到目标 GameObject（自动判断 Image 或 SpriteRenderer）
    /// </summary>
    /// <param name="targetGo">目标 GameObject</param>
    /// <param name="path">Sprite 资源路径</param>
    public void LoadSpriteToTarget(string path, GameObject targetGo, string defaultPath = null)
    {
        var loader = GetOrCreateLoader(targetGo);
        if (loader is ComUIImageLoader uiLoader)
        {
            uiLoader.LoadSprite(path, defaultPath);
        }
        else if (loader is ComSpriteRendererLoader spriteLoader)
        {
            spriteLoader.LoadSprite(path, defaultPath);
        }
    }

    /// <summary>
    /// 加载 Texture2D 到目标 GameObject（自动判断 Image 或 SpriteRenderer）
    /// </summary>
    /// <param name="targetGo">目标 GameObject</param>
    /// <param name="path">Texture2D 资源路径</param>
    public void LoadTextureToTarget(GameObject targetGo, string path)
    {
        var loader = GetOrCreateLoader(targetGo);
        if (loader is ComUIImageLoader uiLoader)
        {
            uiLoader.LoadTexture(path);
        }
        else if (loader is ComSpriteRendererLoader spriteLoader)
        {
            spriteLoader.LoadTexture(path);
        }
    }

    /// <summary>
    /// 获取或创建图片加载器（自动判断 Image 或 SpriteRenderer）
    /// </summary>
    /// <param name="targetGo">目标 GameObject（需挂有 Image 或 SpriteRenderer）</param>
    /// <returns>图片加载器基类，失败返回 null</returns>
    private MonoBehaviour GetOrCreateLoader(GameObject targetGo)
    {
        if (targetGo == null)
        {
            Debug.LogWarning("[ImageMgr] 目标 GameObject 为空");
            return null;
        }

        // 优先检查 Image
        var image = targetGo.GetComponent<Image>();
        if (image != null)
        {
            var uiLoader = targetGo.GetComponent<ComUIImageLoader>();
            if (uiLoader == null)
            {
                uiLoader = targetGo.AddComponent<ComUIImageLoader>();
                uiLoader.Init();
            }
            return uiLoader;
        }

        // 再检查 SpriteRenderer
        var spriteRenderer = targetGo.GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            var spriteLoader = targetGo.GetComponent<ComSpriteRendererLoader>();
            if (spriteLoader == null)
            {
                spriteLoader = targetGo.AddComponent<ComSpriteRendererLoader>();
                spriteLoader.Init();
            }
            return spriteLoader;
        }

        Debug.LogWarning($"[ImageMgr] {targetGo.name} 上没有找到 Image 或 SpriteRenderer 组件");
        return null;
    }
    #endregion
}
