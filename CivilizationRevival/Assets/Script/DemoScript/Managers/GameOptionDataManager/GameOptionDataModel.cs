using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cysharp.Threading.Tasks;
using Demo.XmlUtil;
using UnityEngine;
using Utils;

namespace Demo.Managers
{
    /// <summary>
    /// 玩家存档管理
    /// 提供存档列表检索与读写服务
    /// </summary>
    public class GameOptionDataModel : BaseModel<GameOptionDataModel>
    {
        private const string GAME_OPTION_PATH = "GameOption";

        /// <summary>
        /// 获取项目运行路径
        /// </summary>
        private string GetProjectPath => Environment.CurrentDirectory;

        /// <summary>
        /// 每个存档文件对应路径缓存，防止每次都用反射
        /// </summary>
        private Dictionary<Type, string> m_saveFilePathDic = new Dictionary<Type, string>();

        /// <summary>
        /// 从文件读取用户数据并反序列化（异步）
        /// </summary>
        /// <typeparam name="TData">数据类型</typeparam>
        /// <param name="dataPath">文件路径（相对于存档目录）</param>
        /// <returns>反序列化后的数据实例，失败时返回 new TData() 并打错误日志</returns>
        public async UniTask<TData> ReadGameOptionAt<TData>() where TData : class, new()
        {
            var dataPath = GetSaveFilePath(typeof(TData));
            if (string.IsNullOrEmpty(dataPath))
            {
                Debug.LogError($"[UserSaveDataModel] 读取数据失败：未找到类型 {typeof(TData).Name} 的存档路径");
                return null;
            }

            var dataFilePath = Path.Combine(GetProjectPath, GAME_OPTION_PATH, dataPath);
            try
            {
                var resu = await XmlDataLoadUtil.ReadDataFromFile<TData>(dataFilePath);
                if (resu == null) resu = new TData();
                return resu;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[UserSaveDataModel] 读取数据失败：{ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 保存用户数据到文件（异步）
        /// </summary>
        /// <typeparam name="TData">数据类型</typeparam>
        /// <param name="dataPath">文件路径（相对于存档目录）</param>
        /// <param name="dataInstance">要保存的数据实例</param>
        /// <returns>是否成功</returns>
        public async UniTask<bool> SaveGameOptionAt<TData>(TData dataInstance) where TData : class, new()
        {
            // 在主线程获取路径（Application.persistentDataPath 只能在主线程访问）
            var dataPath = GetSaveFilePath(typeof(TData));
            if (string.IsNullOrEmpty(dataPath))
            {
                return false;
            }

            // 构建完整文件路径
            var dataFilePath = Path.Combine(GetProjectPath, GAME_OPTION_PATH, dataPath);

            // 调用工具类进行文件读写
            return await XmlDataLoadUtil.SaveDataToFile(dataFilePath, dataInstance);
        }

        /// <summary>
        /// 获取数据类对应的路径
        /// </summary>
        /// <param name="type"></param>
        /// <returns></returns>
        private string GetSaveFilePath(Type type)
        {
            if (m_saveFilePathDic.TryGetValue(type, out var path))
            {
                return path;
            }

            // 从类型获取 XmlFilePathAttribute 特性
            var filePathAttr = XmlFilePathAttribute.GetAttribute(type);

            if (filePathAttr == null)
            {
                Debug.LogError($"[UserSaveDataModel] 类型 {type.Name} 没有 [XmlFilePath] 特性");
                return null;
            }

            // 验证是否有 XmlRoot 特性（运行时验证）
            if (!XmlFilePathAttribute.IsValid(type))
            {
                Debug.LogError($"[UserSaveDataModel] 类型 {type.Name} 使用了 [XmlFilePath] 特性，但缺少必需的 [XmlRoot] 特性。请在类上添加 [XmlRoot] 特性。");
                return null;
            }

            // 获取文件路径
            path = filePathAttr.FilePath;

            if (string.IsNullOrEmpty(path))
            {
                Debug.LogWarning($"[UserSaveDataModel] 类型 {type.Name} 的 [XmlFilePath] 特性中文件路径为空");
                return null;
            }

            // 缓存路径
            m_saveFilePathDic[type] = path;

            return path;
        }
    }
}