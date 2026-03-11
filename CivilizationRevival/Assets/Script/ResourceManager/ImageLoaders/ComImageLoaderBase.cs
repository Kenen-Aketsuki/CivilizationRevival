using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 自动化图片加载组件基类
/// 负责管理图片加载与自动释放的通用逻辑
/// </summary>
/// <typeparam name="T">目标组件类型（Image 或 SpriteRenderer）</typeparam>
public abstract class ComImageLoaderBase<T> : MonoBehaviour where T : Component
{
    /// <summary>
    /// 当前加载的资源路径
    /// </summary>
    private string currentPath;

    /// <summary>
    /// 目标组件
    /// </summary>
    protected T target;

    /// <summary>
    /// 从 Texture2D 生成的 Sprite（需要手动销毁）
    /// </summary>
    private Sprite generatedSprite;

    /// <summary>
    /// 是否正在加载中
    /// </summary>
    private bool isLoading;

    /// <summary>
    /// 备用资源路径（加载失败时使用）
    /// </summary>
    private string fallbackPath;

    /// <summary>
    /// 初始化加载器，绑定目标 GameObject 上的组件
    /// </summary>
    /// <param name="targetGo">挂有目标组件的 GameObject</param>
    /// <returns>是否成功绑定</returns>
    public bool Init()
    {
        var targetGo = gameObject;
        if (targetGo == null)
        {
            Debug.LogWarning("[ComImageLoader] 目标 GameObject 为空");
            return false;
        }

        target = targetGo.GetComponent<T>();
        if (target == null)
        {
            Debug.LogWarning($"[ComImageLoader] {targetGo.name} 上没有找到 {typeof(T).Name} 组件");
            return false;
        }

        return true;
    }

    /// <summary>
    /// 加载 Sprite 并设置到目标组件
    /// </summary>
    /// <param name="path">Sprite 资源路径</param>
    /// <param name="defaultPath">加载失败时使用的备用路径</param>
    public void LoadSprite(string path, string defaultPath = null)
    {
        if (string.IsNullOrEmpty(path))
        {
            Debug.LogWarning("[ComImageLoader] 加载路径为空");
            return;
        }

        // 路径相同则不重复加载
        if (path == currentPath) return;

        // 释放旧资源
        ReleaseCurrentResource();

        // 记录新路径和备用路径并开始加载
        currentPath = path;
        fallbackPath = defaultPath;
        isLoading = true;
        ImageMgr.I.LoadSprite(path, OnSpriteLoaded);
    }

    /// <summary>
    /// 加载 Texture2D 并转换为 Sprite 设置到目标组件
    /// </summary>
    /// <param name="path">Texture2D 资源路径</param>
    public void LoadTexture(string path)
    {
        if (string.IsNullOrEmpty(path))
        {
            Debug.LogWarning("[ComImageLoader] 加载路径为空");
            return;
        }

        // 路径相同则不重复加载
        if (path == currentPath) return;

        // 释放旧资源
        ReleaseCurrentResource();

        // 记录新路径并开始加载
        currentPath = path;
        isLoading = true;
        ImageMgr.I.LoadImg(path, OnTextureLoaded);
    }

    /// <summary>
    /// 清除当前显示的图片并释放资源
    /// </summary>
    public void Clear()
    {
        ReleaseCurrentResource();
        SetSpriteToTarget(null);
    }

    /// <summary>
    /// 获取当前加载的资源路径
    /// </summary>
    public string CurrentPath => currentPath;

    /// <summary>
    /// 是否正在加载中
    /// </summary>
    public bool IsLoading => isLoading;

    /// <summary>
    /// 将 Sprite 设置到目标组件（由子类实现）
    /// </summary>
    /// <param name="sprite">要设置的 Sprite</param>
    protected abstract void SetSpriteToTarget(Sprite sprite);

    private void OnSpriteLoaded(Sprite sprite, object args)
    {
        isLoading = false;

        // 检查组件是否已被销毁
        if (this == null) return;

        if (sprite == null)
        {
            Debug.LogWarning($"[ComImageLoader] 加载 Sprite 失败: {currentPath}");
            
            // 尝试加载备用资源
            if (!string.IsNullOrEmpty(fallbackPath) && fallbackPath != currentPath)
            {
                var tempFallback = fallbackPath;
                fallbackPath = null; // 清空以避免递归
                LoadSprite(tempFallback);
            }
            return;
        }

        fallbackPath = null; // 加载成功，清空备用路径
        SetSpriteToTarget(sprite);
    }

    private void OnTextureLoaded(Texture2D texture, object args)
    {
        isLoading = false;

        // 检查组件是否已被销毁
        if (this == null) return;

        if (texture == null)
        {
            Debug.LogWarning($"[ComImageLoader] 加载 Texture2D 失败: {currentPath}");
            return;
        }

        // 从 Texture2D 生成 Sprite
        generatedSprite = Sprite.Create(
            texture,
            new Rect(0, 0, texture.width, texture.height),
            new Vector2(0.5f, 0.5f)
        );
        generatedSprite.name = texture.name + "_Sprite";

        SetSpriteToTarget(generatedSprite);
    }

    private void ReleaseCurrentResource()
    {
        if (string.IsNullOrEmpty(currentPath)) return;

        // 销毁生成的 Sprite
        if (generatedSprite != null)
        {
            Destroy(generatedSprite);
            generatedSprite = null;
        }

        // 释放资源引用
        ImageMgr.I.ReleaseImg(currentPath);
        currentPath = null;
    }

    private void OnDestroy()
    {
        ReleaseCurrentResource();
    }
}