using System;

namespace Demo.XmlUtil
{
    /// <summary>
    /// XML 基类声明特性，用于声明一个数据类中使用的基类（迷惑）
    /// 注意：此特性依赖于 XmlRoot 特性，只能用在带有 [XmlRoot] 特性的类上
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    public class XmlBaseClassAttribute : Attribute
    {   
        /// <summary>
        /// 基类类型
        /// </summary>
        public Type[] BaseTypes { get; }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="baseTypes">基类类型</param>
        public XmlBaseClassAttribute(params Type[] baseTypes)
        {
            BaseTypes = baseTypes;
        }
    }
}