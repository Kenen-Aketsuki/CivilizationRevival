using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI Image 专用的图片加载组件
/// </summary>
public class ComUIImageLoader : ComImageLoaderBase<Image>
{
    protected override void SetSpriteToTarget(Sprite sprite)
    {
        if (target != null)
        {
            target.sprite = sprite;
        }
    }
}