using UnityEngine;

/// <summary>
/// SpriteRenderer 专用的图片加载组件
/// </summary>
public class ComSpriteRendererLoader : ComImageLoaderBase<SpriteRenderer>
{
    protected override void SetSpriteToTarget(Sprite sprite)
    {
        if (target != null)
        {
            target.sprite = sprite;
        }
    }
}