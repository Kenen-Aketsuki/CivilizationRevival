using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using Cysharp.Threading.Tasks;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Cfg
{
    /// <summary>
    /// 配置提供者基类
    /// </summary>
    /// <typeparam name="T">配置类型</typeparam>
    /// <typeparam name="U">提供者类型</typeparam>
    public abstract class BaseCfgProvider<T, U> : BaseSingleton<U>, ICfgProviderLoader
        where T : ScriptableObject
        where U : class, new()
    {
        /// <summary>
        /// 配置根路径
        /// </summary>
        readonly private string CFG_ROOT_PATH = "Assets/GameAssets/";

        /// <summary>
        /// 配置相对路径（相对于 CFG_ROOT_PATH）
        /// </summary>
        protected abstract string CfgPath { get; }

        /// <summary>
        /// 配置字典
        /// </summary>
        protected Dictionary<string, T> dataDict = new();

        /// <summary>
        /// 是否已加载完成
        /// </summary>
        public bool IsLoaded { get; private set; } = false;

        /// <summary>
        /// 加载所有配置（异步）
        /// 未来会从文件系统、网络中获取数据
        /// </summary>
        public virtual async UniTask LoadAllData()
        {
#if UNITY_EDITOR
            await LoadFromAssetDatabase();
#else
            await LoadFromAddressable();
#endif
        }

#if UNITY_EDITOR
        /// <summary>
        /// 从 AssetDatabase 加载配置（编辑器模式，异步）
        /// </summary>
        private async UniTask LoadFromAssetDatabase()
        {
            await UniTask.Yield(); // 让出控制权，保持异步语义

            LoadFromAssetDatabaseSync();
        }

        /// <summary>
        /// 从 AssetDatabase 同步加载配置（编辑器模式，同步）
        /// 用于编辑器工具中需要立即获取配置的场景
        /// </summary>
        public void LoadFromAssetDatabaseSync()
        {
            if (IsLoaded) return; // 已加载，直接返回

            string fullPath = CFG_ROOT_PATH + CfgPath;
            var guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { fullPath });

            if (guids == null || guids.Length == 0)
            {
                Debug.LogWarning($"没有找到配置数据，路径：{fullPath}");
                return;
            }

            dataDict.Clear(); // 清空现有数据，重新加载

            foreach (var guid in guids)
            {
                var assetPath = AssetDatabase.GUIDToAssetPath(guid);
                var item = AssetDatabase.LoadAssetAtPath<T>(assetPath);

                if (item == null)
                {
                    Debug.LogError($"无法加载资源：{assetPath}");
                    continue;
                }

                AddConfigToDict(item);
            }

            IsLoaded = true;
            Debug.Log($"成功加载 {dataDict.Count} 个配置（路径：{fullPath}）");
        }
#endif

        /// <summary>
        /// 从 Addressable 加载配置（运行时，异步）
        /// </summary>
        private async UniTask LoadFromAddressable()
        {
            // 运行时使用 Addressable 标签加载
            var handle = Addressables.LoadAssetsAsync<T>(CfgPath, null);

            // 等待加载完成（使用 ToUniTask 转换为 UniTask）
            await handle.ToUniTask();

            if (handle.Status != AsyncOperationStatus.Succeeded)
            {
                Debug.LogError($"加载配置失败，标签：{CfgPath}");
                return;
            }

            var items = handle.Result;
            if (items == null || items.Count == 0)
            {
                Debug.LogWarning($"没有找到配置数据，标签：{CfgPath}");
                return;
            }

            foreach (var item in items)
            {
                AddConfigToDict(item);
            }

            IsLoaded = true;
            Debug.Log($"成功加载 {dataDict.Count} 个配置（标签：{CfgPath}）");
        }

        /// <summary>
        /// 添加配置到字典
        /// </summary>
        private void AddConfigToDict(T item)
        {
            if (item == null)
            {
                Debug.LogError("加载到空配置项");
                return;
            }

            if (string.IsNullOrEmpty(item.name))
            {
                Debug.LogError("配置名称不能为空！");
                return;
            }

            if (dataDict.ContainsKey(item.name))
            {
                Debug.LogWarning($"重复的配置：{item.name}");
                return;
            }

            dataDict.Add(item.name, item);
        }

        /// <summary>
        /// 根据键获取配置
        /// </summary>
        /// <param name="key">配置键</param>
        /// <returns>配置，如果不存在返回null</returns>
        public virtual T GetCfgByKey(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                Debug.LogError("配置键不能为空！");
                return null;
            }

            if (dataDict.TryGetValue(key, out var cfg))
            {
                return cfg;
            }

            Debug.LogWarning($"未找到配置：{key}");
            return null;
        }

        /// <summary>
        /// 获取所有配置
        /// </summary>
        /// <returns>所有配置的列表</returns>
        public virtual List<T> GetCfgList()
        {
            return new List<T>(dataDict.Values);
        }

        /// <summary>
        /// 检查配置是否存在
        /// </summary>
        /// <param name="key">配置键</param>
        /// <returns>是否存在</returns>
        public virtual bool HasCfg(string key)
        {
            return !string.IsNullOrEmpty(key) && dataDict.ContainsKey(key);
        }

        /// <summary>
        /// 调试控制台日志输出
        /// </summary>
        public virtual void DebugConsoleLog()
        {
            string output = $"=== {typeof(T).Name} 配置列表 ===\n";

            if (dataDict == null || dataDict.Count == 0)
            {
                output += "无配置数据\n";
                Debug.Log(output);
                return;
            }

            foreach (var kvp in dataDict)
            {
                var cfg = kvp.Value;
                output += $"配置: {kvp.Key}";

                // 使用反射获取所有公共字段和属性，自动处理所有配置类型
                var fields = cfg.GetType().GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                var properties = cfg.GetType().GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);

                // 输出字段
                foreach (var field in fields)
                {
                    if (field.IsPublic && !field.IsStatic)
                    {
                        var value = field.GetValue(cfg);
                        output += $" | {field.Name}: {value}";
                    }
                }

                // 输出属性
                foreach (var property in properties)
                {
                    if (property.CanRead && property.GetGetMethod() != null && property.GetGetMethod().IsPublic)
                    {
                        try
                        {
                            var value = property.GetValue(cfg);
                            output += $" | {property.Name}: {value}";
                        }
                        catch
                        {
                            // 忽略无法读取的属性
                            output += $" | {property.Name}: <无法读取>";
                        }
                    }
                }

                output += "\n";
            }

            Debug.Log(output);
        }
    }

    /// <summary>
    /// 配置提供者加载器接口，用于兼容泛型类
    /// </summary>
    public interface ICfgProviderLoader
    {
        UniTask LoadAllData();
    }
}
