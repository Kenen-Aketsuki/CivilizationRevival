using System;
using System.Collections.Generic;
using Cfg;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.Pool;
using Utils;

namespace Demo.Map
{
    /// <summary>
    /// 地图资源加载工具类
    /// 负责地图元素素材的统一加载和释放
    /// </summary>
    public class MapAssetUtil : BaseSingleton<MapAssetUtil>
    {
        /// <summary>
        /// 地图元素类型到图片目录的映射
        /// </summary>
        private static readonly Dictionary<MapLayerEnum, string> TerrainLayerToDirectory = new Dictionary<MapLayerEnum, string>
        {
            { MapLayerEnum.LandShape, "LandShape" },    // 地形
            { MapLayerEnum.PlantCover, "PlantCover" },  // 植被
            { MapLayerEnum.Facility, "Facility" }       // 设施
        };

        /// <summary>
        /// 重写基类初始化方法
        /// </summary>
        protected override void Init()
        {
            base.Init();
            InitTilePool();
        }

        /// <summary>
        /// 已加载的纹理缓存
        /// Key: 完整资源路径，Value: 纹理对象
        /// </summary>
        private Dictionary<string, Texture2D> m_textureCache = new Dictionary<string, Texture2D>();

        /// <summary>
        /// 已加载的Sprite缓存
        /// Key: 完整资源路径，Value: Sprite对象
        /// </summary>
        private Dictionary<string, Sprite> m_spriteCache = new Dictionary<string, Sprite>();

        /// <summary>
        /// 初始化Tile对象池
        /// </summary>
        private void InitTilePool()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                return;
            }
#endif

            // 通过 ObjectPoolManager 创建或获取对象池
            ObjectPoolManager.I.GetOrCreatePool<Tile>(
                createFunc: () => ScriptableObject.CreateInstance<Tile>(),
                onGet: (tile) =>
                {
                    // 从对象池获取时重置属性
                    tile.name = string.Empty;
                    tile.sprite = null;
                },
                onRelease: (tile) =>
                {
                    // 回收到对象池时清理属性
                    if (tile != null)
                    {
                        tile.name = string.Empty;
                        tile.sprite = null;
                    }
                },
                onDestroy: (tile) =>
                {
                    // 销毁时清理
                    if (tile != null)
                    {
                        UnityEngine.Object.Destroy(tile);
                    }
                },
                defaultCapacity: 50,
                maxSize: 1000
            );
        }

        #region 路径生成

        /// <summary>
        /// 获取地图元素的Sprite资源路径（Center类型）
        /// </summary>
        /// <param name="terrainLayer">地形层级</param>
        /// <param name="elementId">元素ID</param>
        /// <returns>Sprite资源路径</returns>
        public string GetSpritePathForElement(MapLayerEnum terrainLayer, string elementId)
        {
            if (terrainLayer == MapLayerEnum.None)
            {
                Debug.LogWarning("地形层级为None，无法获取资源路径noda");
                return string.Empty;
            }

            if (!TerrainLayerToDirectory.ContainsKey(terrainLayer))
            {
                Debug.LogWarning($"未找到地形层级 {terrainLayer} 对应的目录映射nanoda");
                return string.Empty;
            }

            string layerName = TerrainLayerToDirectory[terrainLayer];
            // Center 类型：TerrainTiles/<LayerName>/<elementId>.png（相对路径，AssetLoader会自动拼接基础路径）
            return $"TerrainTiles/{layerName}/{elementId}.png";
        }

        /// <summary>
        /// 获取地图元素的Sprite资源路径（Edge/Edge_Center类型）
        /// </summary>
        /// <param name="terrainLayer">地形层级</param>
        /// <param name="elementId">元素ID</param>
        /// <param name="direction">方向</param>
        /// <returns>Sprite资源路径</returns>
        public string GetSpritePathForEdgeElement(MapLayerEnum terrainLayer, string elementId, MapBlockDirectionEnum direction)
        {
            if (terrainLayer == MapLayerEnum.None)
            {
                Debug.LogWarning("地形层级为None，无法获取资源路径noda");
                return string.Empty;
            }

            if (!TerrainLayerToDirectory.ContainsKey(terrainLayer))
            {
                Debug.LogWarning($"未找到地形层级 {terrainLayer} 对应的目录映射nanoda");
                return string.Empty;
            }

            string layerName = TerrainLayerToDirectory[terrainLayer];
            int directionValue = (int)direction;
            // Edge/Edge_Center 类型：TerrainTiles/<LayerName>/<elementId>/<direction>.png（相对路径，AssetLoader会自动拼接基础路径）
            return $"TerrainTiles/{layerName}/{elementId}/{directionValue}.png";
        }

        /// <summary>
        /// 获取地图元素的Texture资源路径（Center类型）
        /// </summary>
        /// <param name="terrainLayer">地形层级</param>
        /// <param name="elementId">元素ID</param>
        /// <returns>Texture资源路径</returns>
        public string GetTexturePathForElement(MapLayerEnum terrainLayer, string elementId)
        {
            // 与Sprite路径相同
            return GetSpritePathForElement(terrainLayer, elementId);
        }

        /// <summary>
        /// 获取地图元素的Texture资源路径（Edge/Edge_Center类型）
        /// </summary>
        /// <param name="terrainLayer">地形层级</param>
        /// <param name="elementId">元素ID</param>
        /// <param name="direction">方向</param>
        /// <returns>Texture资源路径</returns>
        public string GetTexturePathForEdgeElement(MapLayerEnum terrainLayer, string elementId, MapBlockDirectionEnum direction)
        {
            // 与Sprite路径相同
            return GetSpritePathForEdgeElement(terrainLayer, elementId, direction);
        }

        #endregion

        #region 异步加载

        /// <summary>
        /// 异步加载地图元素的Sprite（Center类型）
        /// </summary>
        /// <param name="terrainLayer">地形层级</param>
        /// <param name="elementId">元素ID</param>
        /// <param name="callback">加载完成回调</param>
        /// <param name="args">回调参数</param>
        public void LoadElementSprite(MapLayerEnum terrainLayer, string elementId, Action<Sprite, object> callback, object args = null)
        {
            string path = GetSpritePathForElement(terrainLayer, elementId);
            if (string.IsNullOrEmpty(path))
            {
                callback?.Invoke(null, args);
                return;
            }

            // 检查缓存
            if (m_spriteCache.TryGetValue(path, out Sprite cachedSprite))
            {
                callback?.Invoke(cachedSprite, args);
                return;
            }

            // 使用ImageMgr加载
            ImageMgr.I.LoadSprite(path, (sprite, callbackArgs) =>
            {
                if (sprite != null)
                {
                    // 缓存加载的Sprite
                    m_spriteCache[path] = sprite;
                }
                callback?.Invoke(sprite, callbackArgs);
            }, args);
        }

        /// <summary>
        /// 异步加载地图元素的Sprite（Edge/Edge_Center类型）
        /// </summary>
        /// <param name="terrainLayer">地形层级</param>
        /// <param name="elementId">元素ID</param>
        /// <param name="direction">方向</param>
        /// <param name="callback">加载完成回调</param>
        /// <param name="args">回调参数</param>
        public void LoadElementSpriteForEdge(MapLayerEnum terrainLayer, string elementId, MapBlockDirectionEnum direction, Action<Sprite, object> callback, object args = null)
        {
            string path = GetSpritePathForEdgeElement(terrainLayer, elementId, direction);
            if (string.IsNullOrEmpty(path))
            {
                callback?.Invoke(null, args);
                return;
            }

            // 检查缓存
            if (m_spriteCache.TryGetValue(path, out Sprite cachedSprite))
            {
                callback?.Invoke(cachedSprite, args);
                return;
            }

            // 使用ImageMgr加载
            ImageMgr.I.LoadSprite(path, (sprite, callbackArgs) =>
            {
                if (sprite != null)
                {
                    // 缓存加载的Sprite
                    m_spriteCache[path] = sprite;
                }
                callback?.Invoke(sprite, callbackArgs);
            }, args);
        }

        /// <summary>
        /// 异步加载地图元素的Texture2D（Center类型）
        /// </summary>
        /// <param name="terrainLayer">地形层级</param>
        /// <param name="elementId">元素ID</param>
        /// <param name="callback">加载完成回调</param>
        /// <param name="args">回调参数</param>
        public void LoadElementTexture(MapLayerEnum terrainLayer, string elementId, Action<Texture2D, object> callback, object args = null)
        {
            string path = GetTexturePathForElement(terrainLayer, elementId);
            if (string.IsNullOrEmpty(path))
            {
                callback?.Invoke(null, args);
                return;
            }

            // 检查缓存
            if (m_textureCache.TryGetValue(path, out Texture2D cachedTexture))
            {
                callback?.Invoke(cachedTexture, args);
                return;
            }

            // 使用ImageMgr加载
            ImageMgr.I.LoadImg(path, (texture, callbackArgs) =>
            {
                if (texture != null)
                {
                    // 缓存加载的Texture
                    m_textureCache[path] = texture;
                }
                callback?.Invoke(texture, callbackArgs);
            }, args);
        }

        /// <summary>
        /// 异步加载地图元素的Texture2D（Edge/Edge_Center类型）
        /// </summary>
        /// <param name="terrainLayer">地形层级</param>
        /// <param name="elementId">元素ID</param>
        /// <param name="direction">方向</param>
        /// <param name="callback">加载完成回调</param>
        /// <param name="args">回调参数</param>
        public void LoadElementTextureForEdge(MapLayerEnum terrainLayer, string elementId, MapBlockDirectionEnum direction, Action<Texture2D, object> callback, object args = null)
        {
            string path = GetTexturePathForEdgeElement(terrainLayer, elementId, direction);
            if (string.IsNullOrEmpty(path))
            {
                callback?.Invoke(null, args);
                return;
            }

            // 检查缓存
            if (m_textureCache.TryGetValue(path, out Texture2D cachedTexture))
            {
                callback?.Invoke(cachedTexture, args);
                return;
            }

            // 使用ImageMgr加载
            ImageMgr.I.LoadImg(path, (texture, callbackArgs) =>
            {
                if (texture != null)
                {
                    // 缓存加载的Texture
                    m_textureCache[path] = texture;
                }
                callback?.Invoke(texture, callbackArgs);
            }, args);
        }

        #endregion

        #region 同步加载

        /// <summary>
        /// 同步加载地图元素的Sprite（Center类型）
        /// </summary>
        /// <param name="terrainLayer">地形层级</param>
        /// <param name="elementId">元素ID</param>
        /// <returns>加载的Sprite，失败返回null</returns>
        public Sprite LoadElementSpriteSync(MapLayerEnum terrainLayer, string elementId)
        {
            string path = GetSpritePathForElement(terrainLayer, elementId);
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            // 检查缓存
            if (m_spriteCache.TryGetValue(path, out Sprite cachedSprite))
            {
                return cachedSprite;
            }

            // 使用ImageMgr同步加载
            Sprite sprite = ImageMgr.I.LoadSpriteSync(path);
            if (sprite != null)
            {
                // 缓存加载的Sprite
                m_spriteCache[path] = sprite;
            }
            return sprite;
        }

        /// <summary>
        /// 同步加载地图元素的Sprite（Edge/Edge_Center类型）
        /// </summary>
        /// <param name="terrainLayer">地形层级</param>
        /// <param name="elementId">元素ID</param>
        /// <param name="direction">方向</param>
        /// <returns>加载的Sprite，失败返回null</returns>
        public Sprite LoadElementSpriteSyncForEdge(MapLayerEnum terrainLayer, string elementId, MapBlockDirectionEnum direction)
        {
            string path = GetSpritePathForEdgeElement(terrainLayer, elementId, direction);
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            // 检查缓存
            if (m_spriteCache.TryGetValue(path, out Sprite cachedSprite))
            {
                return cachedSprite;
            }

            // 使用ImageMgr同步加载
            Sprite sprite = ImageMgr.I.LoadSpriteSync(path);
            if (sprite != null)
            {
                // 缓存加载的Sprite
                m_spriteCache[path] = sprite;
            }
            return sprite;
        }

        /// <summary>
        /// 同步加载地图元素的Texture2D（Center类型）
        /// </summary>
        /// <param name="terrainLayer">地形层级</param>
        /// <param name="elementId">元素ID</param>
        /// <returns>加载的Texture2D，失败返回null</returns>
        public Texture2D LoadElementTextureSync(MapLayerEnum terrainLayer, string elementId)
        {
            string path = GetTexturePathForElement(terrainLayer, elementId);
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            // 检查缓存
            if (m_textureCache.TryGetValue(path, out Texture2D cachedTexture))
            {
                return cachedTexture;
            }

            // 使用ImageMgr同步加载
            Texture2D texture = ImageMgr.I.LoadImgSync(path);
            if (texture != null)
            {
                // 缓存加载的Texture
                m_textureCache[path] = texture;
            }
            return texture;
        }

        /// <summary>
        /// 同步加载地图元素的Texture2D（Edge/Edge_Center类型）
        /// </summary>
        /// <param name="terrainLayer">地形层级</param>
        /// <param name="elementId">元素ID</param>
        /// <param name="direction">方向</param>
        /// <returns>加载的Texture2D，失败返回null</returns>
        public Texture2D LoadElementTextureSyncForEdge(MapLayerEnum terrainLayer, string elementId, MapBlockDirectionEnum direction)
        {
            string path = GetTexturePathForEdgeElement(terrainLayer, elementId, direction);
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            // 检查缓存
            if (m_textureCache.TryGetValue(path, out Texture2D cachedTexture))
            {
                return cachedTexture;
            }

            // 使用ImageMgr同步加载
            Texture2D texture = ImageMgr.I.LoadImgSync(path);
            if (texture != null)
            {
                // 缓存加载的Texture
                m_textureCache[path] = texture;
            }
            return texture;
        }

        #endregion

        #region 资源释放

        /// <summary>
        /// 释放指定地图元素的Sprite资源
        /// </summary>
        /// <param name="terrainLayer">地形层级</param>
        /// <param name="elementId">元素ID</param>
        public void ReleaseElementSprite(MapLayerEnum terrainLayer, string elementId)
        {
            string path = GetSpritePathForElement(terrainLayer, elementId);
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            // 从缓存中移除
            m_spriteCache.Remove(path);

            // 释放资源
            ImageMgr.I.ReleaseImg(path);
        }

        /// <summary>
        /// 释放指定地图元素的Texture资源
        /// </summary>
        /// <param name="terrainLayer">地形层级</param>
        /// <param name="elementId">元素ID</param>
        public void ReleaseElementTexture(MapLayerEnum terrainLayer, string elementId)
        {
            string path = GetTexturePathForElement(terrainLayer, elementId);
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            // 从缓存中移除
            m_textureCache.Remove(path);

            // 释放资源
            ImageMgr.I.ReleaseImg(path);
        }

        /// <summary>
        /// 释放指定地形层级的所有资源
        /// </summary>
        /// <param name="terrainLayer">地形层级</param>
        public void ReleaseLayerAssets(MapLayerEnum terrainLayer)
        {
            if (!TerrainLayerToDirectory.ContainsKey(terrainLayer))
            {
                return;
            }

            // 缓存中存储的是完整路径，所以需要使用完整路径检查
            string relativePath = $"TerrainTiles/{TerrainLayerToDirectory[terrainLayer]}/";
            string fullDirectoryPath = $"{ImageMgr.GameTexturesBasePath}/{relativePath}";

            // 释放所有该层级的Sprite缓存
            List<string> spritesToRemove = new List<string>();
            foreach (var kvp in m_spriteCache)
            {
                if (kvp.Key.StartsWith(fullDirectoryPath))
                {
                    spritesToRemove.Add(kvp.Key);
                }
            }
            foreach (var path in spritesToRemove)
            {
                m_spriteCache.Remove(path);
                // ReleaseImg 会接受完整路径或相对路径，AssetLoader会自动处理
                ImageMgr.I.ReleaseImg(path);
            }

            // 释放所有该层级的Texture缓存
            List<string> texturesToRemove = new List<string>();
            foreach (var kvp in m_textureCache)
            {
                if (kvp.Key.StartsWith(fullDirectoryPath))
                {
                    texturesToRemove.Add(kvp.Key);
                }
            }
            foreach (var path in texturesToRemove)
            {
                m_textureCache.Remove(path);
                // ReleaseImg 会接受完整路径或相对路径，AssetLoader会自动处理
                ImageMgr.I.ReleaseImg(path);
            }
        }

        /// <summary>
        /// 释放所有地图资源
        /// </summary>
        public void ReleaseAllAssets()
        {
            // 释放所有Sprite缓存
            foreach (var kvp in m_spriteCache)
            {
                ImageMgr.I.ReleaseImg(kvp.Key);
            }
            m_spriteCache.Clear();

            // 释放所有Texture缓存
            foreach (var kvp in m_textureCache)
            {
                ImageMgr.I.ReleaseImg(kvp.Key);
            }
            m_textureCache.Clear();
        }

        #endregion

        #region 工具方法

        /// <summary>
        /// 检查指定地图元素资源是否已加载
        /// </summary>
        /// <param name="terrainLayer">地形层级</param>
        /// <param name="elementId">元素ID</param>
        /// <returns>是否已加载</returns>
        public bool IsElementLoaded(MapLayerEnum terrainLayer, string elementId)
        {
            string path = GetSpritePathForElement(terrainLayer, elementId);
            return m_spriteCache.ContainsKey(path) || m_textureCache.ContainsKey(path);
        }

        /// <summary>
        /// 获取已加载的地图元素Sprite（从缓存中）
        /// </summary>
        /// <param name="terrainLayer">地形层级</param>
        /// <param name="elementId">元素ID</param>
        /// <returns>Sprite对象，未加载返回null</returns>
        public Sprite GetCachedSprite(MapLayerEnum terrainLayer, string elementId)
        {
            string path = GetSpritePathForElement(terrainLayer, elementId);
            m_spriteCache.TryGetValue(path, out Sprite sprite);
            return sprite;
        }

        /// <summary>
        /// 获取已加载的地图元素Texture（从缓存中）
        /// </summary>
        /// <param name="terrainLayer">地形层级</param>
        /// <param name="elementId">元素ID</param>
        /// <returns>Texture2D对象，未加载返回null</returns>
        public Texture2D GetCachedTexture(MapLayerEnum terrainLayer, string elementId)
        {
            string path = GetTexturePathForElement(terrainLayer, elementId);
            m_textureCache.TryGetValue(path, out Texture2D texture);
            return texture;
        }

        /// <summary>
        /// 获取地形层级的显示名称
        /// </summary>
        /// <param name="terrainLayer">地形层级</param>
        /// <returns>显示名称</returns>
        public string GetLayerDisplayName(MapLayerEnum terrainLayer)
        {
            switch (terrainLayer)
            {
                case MapLayerEnum.LandShape: return "地形";
                case MapLayerEnum.PlantCover: return "植被";
                case MapLayerEnum.Facility: return "设施";
                case MapLayerEnum.None: return "无";
                default: return terrainLayer.ToString();
            }
        }

        #endregion

        #region Tile创建

        /// <summary>
        /// 获取 Tile 的名称
        /// Center 类型：仅使用元素ID
        /// Edge/Edge_Center 类型：元素ID + 方向
        /// </summary>
        /// <param name="elementId">元素ID</param>
        /// <param name="terrainType">地形类型</param>
        /// <param name="direction">方向（仅 Edge/Edge_Center 类型需要）</param>
        /// <returns>Tile 名称</returns>
        public string GetTileName(string elementId, MapBlockTypeEnum terrainType, MapBlockDirectionEnum direction)
        {
            if (terrainType == MapBlockTypeEnum.Center)
            {
                return elementId;
            }
            return $"{elementId}_{direction}";
        }

        /// <summary>
        /// 为地图元素创建对应的 Tile
        /// 自动根据地形类型选择正确的加载方法
        /// </summary>
        /// <param name="terrainLayer">地形层级</param>
        /// <param name="elementId">元素ID</param>
        /// <param name="terrainType">地形类型（Center、Edge、Edge_Center）</param>
        /// <param name="direction">方向（仅 Edge/Edge_Center 类型需要，默认为 NW）</param>
        /// <returns>创建的 Tile，失败返回带有默认 Sprite 的 Tile</returns>
        public Tile CreateTileForElement(
            MapLayerEnum terrainLayer,
            string elementId,
            MapBlockTypeEnum terrainType,
            MapBlockDirectionEnum direction = MapBlockDirectionEnum.NW)
        {
            // 从对象池获取Tile
            var tile = GetTileFromPool();
            if (tile == null)
            {
                Debug.LogError("[MapAssetUtil] 获取Tile失败");
                return null;
            }

            tile.name = GetTileName(elementId, terrainType, direction);

            Sprite sprite;

            // 根据地形类型选择正确的加载方法
            switch (terrainType)
            {
                case MapBlockTypeEnum.Center:
                    // Center 类型：直接使用元素ID加载
                    sprite = LoadElementSpriteSync(terrainLayer, elementId);
                    break;

                case MapBlockTypeEnum.Edge:
                case MapBlockTypeEnum.Edge_Center:
                    // Edge/Edge_Center 类型：需要根据方向加载
                    sprite = LoadElementSpriteSyncForEdge(terrainLayer, elementId, direction);
                    break;

                default:
                    Debug.LogWarning($"未知的地形类型: {terrainType}，使用 Center 类型加载nanoda");
                    sprite = LoadElementSpriteSync(terrainLayer, elementId);
                    break;
            }

            // 如果加载失败，尝试加载默认 sprite
            if (sprite == null)
            {
                // 使用相对路径，AssetLoader会自动拼接基础路径
                string defaultPath = "DefaultGround/Default_Core.png";
                sprite = ImageMgr.I.LoadSpriteSync(defaultPath);
            }

            // 设置 sprite
            if (sprite != null)
            {
                tile.sprite = sprite;
            }
            else
            {
                Debug.LogWarning($"未找到地形瓦片资源: {elementId}（层级: {terrainLayer}，类型: {terrainType}），使用纯色瓦片替代noda");
                tile.sprite = CreateFallbackSprite(Color.gray);
            }

            return tile;
        }

        /// <summary>
        /// 从对象池获取Tile
        /// </summary>
        /// <returns>Tile对象</returns>
        public Tile GetTileFromPool()
        {
#if UNITY_EDITOR
            // 仅在编辑器且非运行/预览环境下直接创建，避免依赖对象池
            if (!Application.isPlaying)
                return ScriptableObject.CreateInstance<Tile>();
#endif
            var tilePool = GetTilePool();
            if (tilePool == null)
            {
                Debug.LogError("[MapAssetUtil] Tile对象池未初始化");
                return null;
            }
            var tile = tilePool.Get();
            return tile;
        }

        /// <summary>
        /// 回收未使用的Tile到对象池
        /// </summary>
        /// <param name="tile">要回收的Tile</param>
        public void StoreUnusedTile(Tile tile)
        {
            if (tile != null)
            {
                var tilePool = GetTilePool();
                if (tilePool != null)
                {
                    tilePool.Release(tile);
                }
            }
        }

        /// <summary>
        /// 获取Tile对象池
        /// </summary>
        /// <returns>Tile对象池</returns>
        private ObjectPool<Tile> GetTilePool()
        {
            return ObjectPoolManager.I.GetPool<Tile>();
        }


        /// <summary>
        /// 创建纯色 Sprite（用于加载失败时的回退）
        /// </summary>
        /// <param name="color">颜色</param>
        /// <returns>纯色 Sprite</returns>
        private Sprite CreateFallbackSprite(Color color)
        {
            Texture2D texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, color);
            texture.Apply();

            return Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f));
        }

        /// <summary>
        /// 创建默认的白色 Tile（用于基础地图层）
        /// </summary>
        /// <returns>白色 Tile</returns>
        public Tile CreateWhiteTile()
        {
            // 从对象池获取Tile
            var tile = GetTileFromPool();
            tile.name = "WhiteTile";

            // 尝试加载默认的白色 sprite（使用相对路径，AssetLoader会自动拼接基础路径）
            string defaultPath = "DefaultGround/Default_Core.png";
            var whiteSprite = ImageMgr.I.LoadSpriteSync(defaultPath);

            if (whiteSprite != null)
            {
                tile.sprite = whiteSprite;
            }
            else
            {
                // 如果没有找到默认 sprite，创建纯白色 sprite
                tile.sprite = CreateFallbackSprite(Color.white);
            }

            return tile;
        }

        /// <summary>
        /// 获取临时区域的Sprite资源路径
        /// </summary>
        /// <param name="zoneId">区域ID</param>
        /// <returns>Sprite资源路径</returns>
        public string GetTempZoneSpritePath(string zoneId)
        {
            // 临时区域的图片路径格式：TempZone/{zoneId}.png（相对路径，AssetLoader会自动拼接基础路径）
            return $"TempZone/{zoneId}.png";
        }

        /// <summary>
        /// 同步加载临时区域的Sprite
        /// </summary>
        /// <param name="zoneId">区域ID</param>
        /// <returns>加载的Sprite，失败返回null</returns>
        public Sprite LoadTempZoneSpriteSync(string zoneId)
        {
            string path = GetTempZoneSpritePath(zoneId);
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            // 检查缓存
            if (m_spriteCache.TryGetValue(path, out Sprite cachedSprite))
            {
                return cachedSprite;
            }

            // 使用ImageMgr同步加载
            Sprite sprite = ImageMgr.I.LoadSpriteSync(path);
            if (sprite != null)
            {
                // 缓存加载的Sprite
                m_spriteCache[path] = sprite;
            }
            return sprite;
        }

        /// <summary>
        /// 创建临时区域瓦片
        /// </summary>
        /// <param name="zoneType">临时区域类型</param>
        /// <returns>创建的Tile，失败返回null</returns>
        public Tile CreateTempZoneTile(MapZoneTypeEnum zoneType)
        {
            if (zoneType == MapZoneTypeEnum.None)
            {
                Debug.LogWarning("[MapAssetUtil] 临时区域类型为None，无法创建瓦片");
                return null;
            }

            // 从对象池获取Tile
            string tileName = $"TempZone_{zoneType}";
            var tilePool = GetTilePool();
            if (tilePool == null)
            {
                Debug.LogError("[MapAssetUtil] Tile对象池未初始化");
                return null;
            }
            var tile = tilePool.Get();
            tile.name = tileName;

            // 加载临时区域Sprite
            Sprite sprite = LoadTempZoneSpriteSync(zoneType.ToString());

            // 如果加载失败，尝试加载默认sprite
            if (sprite == null)
            {
                // 使用相对路径，AssetLoader会自动拼接基础路径
                string defaultPath = "DefaultGround/Default_Core.png";
                sprite = ImageMgr.I.LoadSpriteSync(defaultPath);
            }

            // 设置sprite
            if (sprite != null)
            {
                tile.sprite = sprite;
            }
            else
            {
                Debug.LogWarning($"[MapAssetUtil] 未找到临时区域瓦片资源: {zoneType}（类型: {zoneType}），使用纯色瓦片替代");
                tile.sprite = CreateFallbackSprite(Color.gray);
            }

            return tile;
        }

        #endregion
    }
}

