using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Xml;
using System.Xml.Serialization;
using Cysharp.Threading.Tasks;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.ResourceManagement.ResourceProviders;

namespace Demo.XmlUtil
{
    /// <summary>
    /// XML 数据加载工具，用于从路径加载/保存 XML 数据，并提供序列化 / 反序列化功能
    /// </summary>
    public class XmlDataLoadUtil
    {
        #region 私有字段

        /// <summary>
        /// 扩展类记录，用于保存扩展类与基类的映射关系
        /// 目前是数据类和其依赖的基类的扩展类绑定的，后续会视情况（指依赖增多）改为基类-扩展类绑定
        /// </summary>
        private static Dictionary<Type, List<Type>> m_extendClassDict = new();

        #endregion

        #region 文件读写

        /// <summary>
        /// 从文件读取数据并反序列化（异步）
        /// 使用 C# 的 XmlSerializer 进行反序列化
        /// </summary>
        /// <typeparam name="TData">数据类型</typeparam>
        /// <param name="filePath">完整文件路径</param>
        /// <returns>反序列化后的数据实例，失败返回 null</returns>
        public static async UniTask<TData> ReadDataFromFile<TData>(string filePath) where TData : class, new()
        {
            if (string.IsNullOrEmpty(filePath))
            {
                Debug.LogWarning("[XmlDataLoadUtil] 文件路径为空");
                return default;
            }

            // 检查文件是否存在
            bool fileExists = await UniTask.RunOnThreadPool(() => File.Exists(filePath));
            if (!fileExists)
            {
                Debug.LogWarning($"[XmlDataLoadUtil] 文件不存在：{filePath}");
                return default;
            }

            // 在线程池中读取文件并反序列化
            TData result = await UniTask.RunOnThreadPool(() =>
            {
                try
                {
                    return DeserializeWithDefaultValues<TData>(filePath);
                }
                catch (Exception ex)
                {
                    // 其他异常（文件读取错误、编码问题等）
                    Debug.LogError($"[XmlDataLoadUtil] 读取数据失败：\n" +
                        $"文件路径: {filePath}\n" +
                        $"异常类型: {ex.GetType().Name}\n" +
                        $"错误信息: {ex.Message}\n" +
                        $"堆栈跟踪: {ex.StackTrace}");
                    throw;
                }
            });

            return result;
        }

        /// <summary>
        /// 容错反序列化：当节点不匹配时，为失配的成员变量设置默认值
        /// </summary>
        /// <typeparam name="TData">数据类型</typeparam>
        /// <param name="filePath">文件路径</param>
        /// <returns>反序列化后的数据实例，失败时返回使用默认值构造的实例</returns>
        private static TData DeserializeWithDefaultValues<TData>(string filePath) where TData : class, new()
        {
            // 先创建默认实例（所有字段都是默认值）
            TData defaultInstance = new TData();
            var unknownElements = new List<string>();
            var unknownAttributes = new List<string>();

            try
            {
                // 使用支持扩展类的序列化器
                var serializer = CreateXmlSerializer(typeof(TData));

                // 订阅未知元素和属性事件（这些会被忽略，不会导致异常）
                serializer.UnknownElement += (sender, e) =>
                {
                    unknownElements.Add($"{e.Element.Name} (行 {e.LineNumber}, 列 {e.LinePosition})");
                    Debug.LogWarning($"[XmlDataLoadUtil] 发现未知元素，将被忽略: {e.Element.Name} (行 {e.LineNumber}, 列 {e.LinePosition})");
                };

                serializer.UnknownAttribute += (sender, e) =>
                {
                    unknownAttributes.Add($"{e.Attr.Name} (行 {e.LineNumber}, 列 {e.LinePosition})");
                    Debug.LogWarning($"[XmlDataLoadUtil] 发现未知属性，将被忽略: {e.Attr.Name} (行 {e.LineNumber}, 列 {e.LinePosition})");
                };

                using (var reader = new StreamReader(filePath, Encoding.UTF8))
                {
                    var result = serializer.Deserialize(reader) as TData;
                    if (result != null)
                    {
                        // 成功反序列化，但可能有未知元素/属性被忽略
                        if (unknownElements.Count > 0 || unknownAttributes.Count > 0)
                        {
                            var message = new StringBuilder();
                            message.AppendLine($"[XmlDataLoadUtil] 反序列化成功，但发现以下失配项，已忽略：");

                            if (unknownElements.Count > 0)
                            {
                                message.AppendLine($"  未知元素 ({unknownElements.Count} 个):");
                                foreach (var element in unknownElements)
                                {
                                    message.AppendLine($"    - {element}");
                                }
                            }

                            if (unknownAttributes.Count > 0)
                            {
                                message.AppendLine($"  未知属性 ({unknownAttributes.Count} 个):");
                                foreach (var attr in unknownAttributes)
                                {
                                    message.AppendLine($"    - {attr}");
                                }
                            }

                            Debug.LogWarning(message.ToString());
                        }
                        return result;
                    }
                }
            }
            catch (InvalidOperationException ex)
            {
                // 反序列化失败（通常是类型转换失败、根元素不匹配等）
                // 返回使用默认值构造的实例
                Debug.LogWarning($"[XmlDataLoadUtil] XML 反序列化失败，返回使用默认值的实例：\n" +
                    $"文件路径: {filePath}\n" +
                    $"数据类型: {typeof(TData).Name}\n" +
                    $"错误信息: {ex.Message}\n" +
                    $"内部异常: {ex.InnerException?.Message ?? "无"}\n" +
                    $"失配的字段将使用默认值（值类型为 0/false，引用类型为 null）");
                return defaultInstance;
            }
            catch (Exception ex)
            {
                // 其他异常（文件读取错误、编码问题等）
                Debug.LogError($"[XmlDataLoadUtil] 反序列化过程出错：{ex.Message}");
                throw;
            }

            // 理论上不会到达这里，但为了安全返回默认实例
            return defaultInstance;
        }

        /// <summary>
        /// 保存数据到文件（异步）
        /// 使用 C# 的 XmlSerializer 进行序列化
        /// </summary>
        /// <typeparam name="TData">数据类型</typeparam>
        /// <param name="filePath">完整文件路径</param>
        /// <param name="dataInstance">要保存的数据实例</param>
        /// <returns>是否成功</returns>
        public static async UniTask<bool> SaveDataToFile<TData>(string filePath, TData dataInstance) where TData : class, new()
        {
            if (dataInstance == null)
            {
                Debug.LogError("[XmlDataLoadUtil] 保存数据失败：数据实例为空");
                return false;
            }

            if (string.IsNullOrEmpty(filePath))
            {
                Debug.LogError("[XmlDataLoadUtil] 保存数据失败：文件路径为空");
                return false;
            }

            // 在线程池中执行序列化和文件写入
            bool success = await UniTask.RunOnThreadPool(() =>
            {
                try
                {
                    // 确保目录存在
                    string directory = Path.GetDirectoryName(filePath);
                    if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                    {
                        Directory.CreateDirectory(directory);
                    }

                    var serializer = CreateXmlSerializer(typeof(TData));
                    using (var writer = new StreamWriter(filePath, false, Encoding.UTF8))
                    {
                        Serialize(writer, dataInstance);
                    }

                    return true;
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[XmlDataLoadUtil] 保存数据失败：\n" +
                        $"异常类型: {ex.GetType().Name}\n" +
                        $"错误信息: {ex.Message}\n" +
                        $"内部异常: {ex.InnerException?.Message ?? "无"}\n" +
                        $"堆栈跟踪: {ex.StackTrace}");
                    return false;
                }
            });

            return success;
        }

        #endregion

        #region 扩展类查找

        /// <summary>
        /// 获取扩展类列表
        /// </summary>
        /// <param name="type">类型</param>
        /// <returns>扩展类列表</returns>
        private static List<Type> GetExtendClassList(Type type)
        {
            // 检查这个类是否有特性：XmlBaseClassAttribute
            var baseClassAttr = type.GetCustomAttribute<XmlBaseClassAttribute>();
            if (baseClassAttr == null)
            {
                return null;
            }

            if (m_extendClassDict.TryGetValue(type, out var list))
            {
                return list;
            }

            var result = new List<Type>();
            // 遍历所有声明的基类类型，查找它们的扩展类
            foreach (var baseType in baseClassAttr.BaseTypes)
            {
                var extendClasses = FindAllExtendClassList(baseType);
                if (extendClasses != null)
                {
                    result.AddRange(extendClasses);
                }
            }

            // 缓存结果
            m_extendClassDict[type] = result;
            return result;
        }

        /// <summary>
        /// 寻找 Type 的所有扩展类
        /// </summary>
        /// <param name="baseType">基类类型</param>
        /// <returns>扩展类列表</returns>
        private static List<Type> FindAllExtendClassList(Type baseType)
        {
            if (baseType == null)
            {
                return new List<Type>();
            }

            var result = new List<Type>();

            try
            {
                // 遍历当前应用程序域中的所有程序集
                foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    try
                    {
                        // 获取程序集中的所有类型
                        var types = assembly.GetTypes();
                        foreach (var type in types)
                        {
                            // 跳过抽象类和接口
                            if (type.IsAbstract || type.IsInterface)
                            {
                                continue;
                            }

                            // 检查类型是否继承自 baseType
                            if (baseType.IsAssignableFrom(type) && type != baseType)
                            {
                                result.Add(type);
                            }
                        }
                    }
                    catch (ReflectionTypeLoadException ex)
                    {
                        // 某些类型可能无法加载（例如依赖项缺失），记录警告但继续处理
                        Debug.LogWarning($"[XmlDataLoadUtil] 加载程序集 {assembly.FullName} 的类型时出错: {ex.Message}");
                    }
                    catch (Exception ex)
                    {
                        // 其他异常也记录警告但继续处理
                        Debug.LogWarning($"[XmlDataLoadUtil] 处理程序集 {assembly.FullName} 时出错: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[XmlDataLoadUtil] 查找扩展类时发生错误: {ex.Message}");
            }

            return result;
        }

        #endregion

        #region Serializer 封装

        /// <summary>
        /// 创建支持扩展类的 XmlSerializer
        /// 如果类型有 XmlBaseClassAttribute 特性，会自动查找并包含所有扩展类
        /// 如果类型是抽象类或基类，也会自动查找所有派生类
        /// </summary>
        /// <param name="type">要序列化的类型</param>
        /// <returns>配置好的 XmlSerializer</returns>
        private static XmlSerializer CreateXmlSerializer(Type type)
        {
            // 获取扩展类列表（通过特性）
            var extendClassList = GetExtendClassList(type);

            // 如果类型是抽象类或基类，也查找所有派生类
            if (type.IsAbstract || type.IsClass)
            {
                var derivedClasses = FindAllExtendClassList(type);
                if (derivedClasses != null && derivedClasses.Count > 0)
                {
                    if (extendClassList == null)
                    {
                        extendClassList = derivedClasses;
                    }
                    else
                    {
                        // 合并两个列表，去重
                        foreach (var derived in derivedClasses)
                        {
                            if (!extendClassList.Contains(derived))
                            {
                                extendClassList.Add(derived);
                            }
                        }
                    }
                }
            }

            if (extendClassList != null && extendClassList.Count > 0)
            {
                // 创建包含扩展类的类型数组
                // extraTypes 参数只需要包含派生类，不需要包含 type 本身（type 已经作为第一个参数传入）
                return new XmlSerializer(type, extendClassList.ToArray());
            }
            else
            {
                // 没有扩展类，使用标准序列化器
                return new XmlSerializer(type);
            }
        }

        /// <summary>
        /// 封装 XmlSerializer.Serialize，自动处理扩展类
        /// 如果类型有 XmlBaseClassAttribute 特性，会自动查找并包含所有扩展类
        /// </summary>
        /// <typeparam name="TData">数据类型</typeparam>
        /// <param name="writer">XML 写入器</param>
        /// <param name="dataInstance">要序列化的数据实例</param>
        public static void Serialize<TData>(XmlWriter writer, TData dataInstance)
        {
            if (dataInstance == null && default(TData) == null)
            {
                throw new ArgumentNullException(nameof(dataInstance));
            }

            var serializer = CreateXmlSerializer(typeof(TData));
            serializer.Serialize(writer, dataInstance);
        }

        /// <summary>
        /// 封装 XmlSerializer.Serialize，自动处理扩展类
        /// 如果类型有 XmlBaseClassAttribute 特性，会自动查找并包含所有扩展类
        /// </summary>
        /// <typeparam name="TData">数据类型</typeparam>
        /// <param name="stream">输出流</param>
        /// <param name="dataInstance">要序列化的数据实例</param>
        public static void Serialize<TData>(Stream stream, TData dataInstance)
        {
            if (dataInstance == null && default(TData) == null)
            {
                throw new ArgumentNullException(nameof(dataInstance));
            }

            var serializer = CreateXmlSerializer(typeof(TData));
            serializer.Serialize(stream, dataInstance);
        }

        /// <summary>
        /// 封装 XmlSerializer.Serialize，自动处理扩展类
        /// 如果类型有 XmlBaseClassAttribute 特性，会自动查找并包含所有扩展类
        /// </summary>
        /// <typeparam name="TData">数据类型</typeparam>
        /// <param name="textWriter">文本写入器</param>
        /// <param name="dataInstance">要序列化的数据实例</param>
        public static void Serialize<TData>(TextWriter textWriter, TData dataInstance)
        {
            if (dataInstance == null && default(TData) == null)
            {
                throw new ArgumentNullException(nameof(dataInstance));
            }

            var serializer = CreateXmlSerializer(typeof(TData));
            serializer.Serialize(textWriter, dataInstance);
        }

        #endregion

        #region Deserializer 封装

        /// <summary>
        /// 封装 XmlSerializer.Deserialize，自动处理扩展类
        /// 如果类型有 XmlBaseClassAttribute 特性，会自动查找并包含所有扩展类
        /// </summary>
        /// <typeparam name="TData">数据类型</typeparam>
        /// <param name="reader">XML 读取器</param>
        /// <returns>反序列化后的数据实例</returns>
        public static TData Deserialize<TData>(XmlReader reader)
        {
            var serializer = CreateXmlSerializer(typeof(TData));
            var result = serializer.Deserialize(reader);
            if (result is TData)
                return (TData)result;
            return default(TData);
        }

        /// <summary>
        /// 封装 XmlSerializer.Deserialize，自动处理扩展类
        /// 如果类型有 XmlBaseClassAttribute 特性，会自动查找并包含所有扩展类
        /// </summary>
        /// <typeparam name="TData">数据类型</typeparam>
        /// <param name="stream">输入流</param>
        /// <returns>反序列化后的数据实例</returns>
        public static TData Deserialize<TData>(Stream stream)
        {
            var serializer = CreateXmlSerializer(typeof(TData));
            var result = serializer.Deserialize(stream);
            if (result is TData)
                return (TData)result;
            return default(TData);
        }

        /// <summary>
        /// 封装 XmlSerializer.Deserialize，自动处理扩展类
        /// 如果类型有 XmlBaseClassAttribute 特性，会自动查找并包含所有扩展类
        /// </summary>
        /// <typeparam name="TData">数据类型</typeparam>
        /// <param name="textReader">文本读取器</param>
        /// <returns>反序列化后的数据实例</returns>
        public static TData Deserialize<TData>(TextReader textReader)
        {
            var serializer = CreateXmlSerializer(typeof(TData));
            var result = serializer.Deserialize(textReader);
            if (result is TData)
                return (TData)result;
            return default(TData);
        }

        #endregion
    }
}