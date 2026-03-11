using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cysharp.Threading.Tasks;
using Demo.XmlUtil;
using UnityEngine;
using Utils;

namespace Demo.UserSave
{
    /// <summary>
    /// 玩家存档管理
    /// 提供存档列表检索与读写服务
    /// </summary>
    public class UserSaveDataModel : BaseModel<UserSaveDataModel>
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void AutoInit() { I?.OnGameStart(); }

        private const string PLAYER_SAVING_PATH = "GameSaves";

        protected override void OnGameStart()
        {
            base.OnGameStart();
            GameStartTodoList.I.RegistModelAsyncInit(async () =>
            {
                await I.UpdatePlayerSavingListAsync();
                I.SetDataInited(true);
            });
        }


        /// <summary>
        /// 数据是否初始化完成（考虑到有异步内容）
        /// </summary>
        private bool m_isInited = false;

        /// <summary>
        /// 数据是否初始化完成（重写基类属性）
        /// </summary>
        public override bool IsInited => m_isInited;

        /// <summary>
        /// 玩家存档根目录缓存
        /// </summary>
        private string m_playerSaveRootPathCache = null;

        /// <summary>
        /// 获取项目运行路径
        /// </summary>
        private string GetProjectPath()
        {
            return Environment.CurrentDirectory;
        }

        /// <summary>
        /// 玩家存档根目录
        /// </summary>
        private string PlayerSaveRootPath
        {
            get
            {
                if (m_playerSaveRootPathCache == null)
                {
                    m_playerSaveRootPathCache = Path.Combine(GetProjectPath(), PLAYER_SAVING_PATH);
                }
                return m_playerSaveRootPathCache;
            }
        }

        /// <summary>
        /// 玩家存档路径缓存
        /// </summary>
        private string m_playerSavePathCache = null;

        /// <summary>
        /// 玩家存档路径
        /// </summary>
        private string PlayerSavePath
        {
            get
            {
                if (m_playerSavePathCache == null)
                {
                    m_playerSavePathCache = Path.Combine(GetProjectPath(), PLAYER_SAVING_PATH, PlayerSavingName);
                }
                return m_playerSavePathCache;
            }
        }

        /// <summary>
        /// 玩家存档列表
        /// </summary>
        private List<string> m_playerSavingList = new();

        /// <summary>
        /// 每个存档文件对应路径缓存，防止每次都用反射
        /// </summary>
        private Dictionary<Type, string> m_saveFilePathDic = new();

        /// <summary>
        /// 玩家当前存档名称
        /// </summary>
        public string PlayerSavingName { get; private set; } = string.Empty;

        /// <summary>
        /// 存档基础数据
        /// </summary>
        public UserSaveBaseData BaseData { get; private set; } = null;

        /// <summary>
        /// 设置数据初始化状态
        /// </summary>
        /// <param name="inited">是否已初始化</param>
        private void SetDataInited(bool inited)
        {
            m_isInited = inited;
        }

        protected override void OnEventRegiest()
        {
            base.OnEventRegiest();
            EventUtil.I.Register(SystemEventKey.LoadPlayerSaving, HandleLoadPlayerSaving);
            EventUtil.I.Register(SystemEventKey.SavePlayerSaving, HandleSavePlayerSaving);
        }

        /// <summary>
        /// 获取玩家存档列表
        /// 如果列表为空，会先更新列表（同步方式，因为通常很快）
        /// </summary>
        /// <returns>玩家存档目录列表</returns>
        public List<string> GetPlayerSavingList()
        {
            return m_playerSavingList;
        }

        /// <summary>
        /// 选定玩家存档名称
        /// </summary>
        /// <param name="name"></param>
        public void SetPlayerSaveFolderName(string name)
        {
            PlayerSavingName = name;
            // 清除路径缓存，因为 PlayerSavePath 依赖于 PlayerSavingName
            m_playerSavePathCache = null;
        }

        /// <summary>
        /// 异步更新玩家存档列表
        /// 推荐在读取存档列表前都刷新一下
        /// </summary>
        public async UniTask UpdatePlayerSavingListAsync()
        {
            // 在主线程获取路径（Application.persistentDataPath 只能在主线程访问）
            string rootPath = PlayerSaveRootPath;

            await UniTask.SwitchToThreadPool();

            List<string> savingList;

            // 检查目录是否存在
            if (!Directory.Exists(rootPath))
            {
                // 目录不存在，创建它
                Directory.CreateDirectory(rootPath);
                savingList = new List<string>();
            }
            else
            {
                // 目录存在，获取所有子目录
                var directories = Directory.GetDirectories(rootPath);
                savingList = directories != null ? directories.ToList() : new List<string>();
            }

            await UniTask.SwitchToMainThread();
            m_playerSavingList = savingList;
        }

        /// <summary>
        /// 创建一个新存档
        /// </summary>
        /// <param name="saveName"></param>
        public void CreateNewSave(string saveName)
        {
            SetPlayerSaveFolderName(saveName);
            BaseData = new(saveName);
        }

        /// <summary>
        /// 加载存档基础数据
        /// </summary>
        /// <exception cref="InvalidOperationException">当存档数据加载失败时抛出</exception>
        public async UniTask LoadSaveBaseData()
        {
            if (string.IsNullOrEmpty(PlayerSavingName)) return;

            var data = await ReadUserDataAt<UserSaveBaseData>();

            if (data == null)
            {
                throw new InvalidOperationException($"无法加载存档基础数据。存档名称: {PlayerSavingName}，可能原因：文件不存在、文件格式错误或反序列化失败。");
            }

            BaseData = data;
        }

        /// <summary>
        /// 保存存档基础数据
        /// </summary>
        public async UniTask SaveBasicSaveData()
        {
            await SaveUserDataAt(BaseData);
        }

        /// <summary>
        /// 从文件读取用户数据并反序列化（异步）
        /// </summary>
        /// <typeparam name="TData">数据类型</typeparam>
        /// <param name="dataPath">文件路径（相对于存档目录）</param>
        /// <returns>反序列化后的数据实例，失败时返回 new TData() 并打错误日志</returns>
        public async UniTask<TData> ReadUserDataAt<TData>() where TData : class, new()
        {
            var dataPath = GetSaveFilePath(typeof(TData));
            if (string.IsNullOrEmpty(dataPath))
            {
                Debug.LogError($"[UserSaveDataModel] 读取数据失败：未找到类型 {typeof(TData).Name} 的存档路径");
                return null;
            }

            var dataFilePath = Path.Combine(PlayerSavePath, dataPath);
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
        public async UniTask<bool> SaveUserDataAt<TData>(TData dataInstance) where TData : class, new()
        {
            // 在主线程获取路径（Application.persistentDataPath 只能在主线程访问）
            var dataPath = GetSaveFilePath(typeof(TData));
            if (string.IsNullOrEmpty(dataPath))
            {
                return false;
            }

            // 构建完整文件路径
            var savePath = PlayerSavePath;
            var dataFilePath = Path.Combine(savePath, dataPath);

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

        /// <summary>
        /// 响应加载玩家存档事件
        /// </summary>
        private void HandleLoadPlayerSaving()
        {
            LoadSaveBaseData().Forget();
        }

        /// <summary>
        /// 响应保存玩家存档事件
        /// </summary>
        private void HandleSavePlayerSaving()
        {
            SaveBasicSaveData().Forget();
        }
    }
}