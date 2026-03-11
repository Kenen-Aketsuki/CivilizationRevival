using System;
using System.Reflection;
using System.Xml.Serialization;

namespace Demo.XmlUtil
{
    /// <summary>
    /// XML 文件路径特性，可以根据模块要求填写
    /// 注意：此特性依赖于 XmlRoot 特性，只能用在带有 [XmlRoot] 特性的类上
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    public class XmlFilePathAttribute : Attribute
    {
        /// <summary>
        /// 文件路径（相对于存档目录）
        /// </summary>
        public string FilePath { get; set; }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="filePath">文件路径（相对于存档目录）</param>
        public XmlFilePathAttribute(string filePath = null)
        {
            FilePath = filePath;
        }

        /// <summary>
        /// 验证目标类型是否带有 XmlRoot 特性
        /// 在运行时调用此方法进行验证
        /// </summary>
        /// <param name="targetType">目标类型</param>
        /// <returns>是否有效</returns>
        public static bool IsValid(Type targetType)
        {
            if (targetType == null)
                return false;

            // 检查是否有 XmlRoot 特性
            return targetType.GetCustomAttribute<XmlRootAttribute>() != null;
        }

        /// <summary>
        /// 从类型获取 XmlFilePathAttribute 特性实例（不需要实例化类）
        /// </summary>
        /// <param name="targetType">目标类型</param>
        /// <returns>特性实例，如果不存在则返回 null</returns>
        public static XmlFilePathAttribute GetAttribute(Type targetType)
        {
            if (targetType == null)
                return null;

            return targetType.GetCustomAttribute<XmlFilePathAttribute>();
        }
    }
}