using System;
using System.Collections.Generic;
using System.Xml;
using System.Xml.Schema;
using System.Xml.Serialization;

/**
 * XML 序列化用的一些类，用于解决 C# 自带 XML 序列化工具无法序列化Unity对象的问题
 */
namespace Demo.XmlUtil
{
    /// <summary>
    /// Dictionary 的 XML 序列化包装类
    /// 继承自 Dictionary，实现 IXmlSerializable 接口
    /// 将 Dictionary 序列化为 &lt;DicItem&gt;&lt;Key&gt;&lt;/Key&gt;&lt;Value&gt;&lt;/Value&gt;&lt;/DicItem&gt; 格式。
    /// 当 TKey 为简单类型时，Key 写入 DicItem 的 Key 属性，且不包 Value 节点，格式为 &lt;DicItem Key="..."&gt;&lt;实际值根节点&gt;&lt;/&gt;&lt;/DicItem&gt;；否则为 &lt;DicItem&gt;&lt;Key&gt;&lt;/Key&gt;&lt;Value&gt;&lt;/Value&gt;&lt;/DicItem&gt;。
    /// </summary>
    /// <typeparam name="TKey">键类型</typeparam>
    /// <typeparam name="TValue">值类型</typeparam>
    [XmlRoot("Dictionary")]
    public class XmlDictionary<TKey, TValue> : Dictionary<TKey, TValue>, IXmlSerializable
    {
        /// <summary>
        /// 无参构造函数（XML 序列化要求）
        /// </summary>
        public XmlDictionary() : base()
        {
        }

        /// <summary>
        /// 从 Dictionary 创建
        /// </summary>
        /// <param name="dictionary">Dictionary</param>
        public XmlDictionary(Dictionary<TKey, TValue> dictionary) : base(dictionary ?? new Dictionary<TKey, TValue>())
        {
        }

        private static bool IsSimpleKeyType()
        {
            var t = typeof(TKey);
            return t == typeof(int) || t == typeof(long) || t == typeof(float) || t == typeof(double)
                   || t == typeof(bool) || t == typeof(string) || t.IsEnum;
        }

        private static string KeyToAttributeValue(TKey key)
        {
            if (key == null)
                return string.Empty;
            var t = typeof(TKey);
            if (t == typeof(string)) return (string)(object)key;
            if (t == typeof(int)) return XmlConvert.ToString((int)(object)key);
            if (t == typeof(long)) return XmlConvert.ToString((long)(object)key);
            if (t == typeof(float)) return XmlConvert.ToString((float)(object)key);
            if (t == typeof(double)) return XmlConvert.ToString((double)(object)key);
            if (t == typeof(bool)) return XmlConvert.ToString((bool)(object)key);
            if (t.IsEnum) return ((Enum)(object)key).ToString();
            return key.ToString();
        }

        private static TKey AttributeValueToKey(string value)
        {
            var t = typeof(TKey);
            if (t == typeof(string)) return (TKey)(object)(value ?? string.Empty);
            if (t == typeof(int)) return (TKey)(object)XmlConvert.ToInt32(value);
            if (t == typeof(long)) return (TKey)(object)XmlConvert.ToInt64(value);
            if (t == typeof(float)) return (TKey)(object)XmlConvert.ToSingle(value);
            if (t == typeof(double)) return (TKey)(object)XmlConvert.ToDouble(value);
            if (t == typeof(bool)) return (TKey)(object)XmlConvert.ToBoolean(value);
            if (t.IsEnum) return (TKey)Enum.Parse(t, value ?? string.Empty);
            throw new InvalidOperationException("TKey 不是支持的简单类型。");
        }

        /// <summary>
        /// 序列化 Value，使用基类类型 TValue 以确保生成 xsi:type 属性
        /// </summary>
        /// <param name="writer">XML 写入器</param>
        /// <param name="value">要序列化的值</param>
        private static void SerializeValue(XmlWriter writer, TValue value)
        {
            if (value == null)
                return;

            // 直接调用 XmlDataLoadUtil.Serialize<TValue>（支持扩展类和 xsi:type）
            // 使用 TValue 类型（基类），而不是实际值的类型，这样才能生成 xsi:type
            XmlDataLoadUtil.Serialize(writer, value);
        }

        #region IXmlSerializable 实现

        /// <summary>
        /// 获取 XML Schema（未实现）
        /// </summary>
        public XmlSchema GetSchema()
        {
            return null;
        }

        /// <summary>
        /// 从 XML 读取并反序列化
        /// </summary>
        /// <param name="reader">XML 读取器</param>
        public void ReadXml(XmlReader reader)
        {
            Clear();
            reader.Read();
            if (reader.NodeType == XmlNodeType.EndElement)
                return;

            // var keySerializer = new XmlSerializer(typeof(TKey));
            // var valueSerializer = new XmlSerializer(typeof(TValue));
            bool keyAsAttribute = IsSimpleKeyType();

            while (reader.NodeType != XmlNodeType.EndElement)
            {
                if (reader.Name == "DicItem" && reader.NodeType == XmlNodeType.Element)
                {
                    TKey key;
                    TValue value;
                    if (keyAsAttribute)
                    {
                        string keyStr = reader.GetAttribute("Key");
                        key = AttributeValueToKey(keyStr ?? string.Empty);
                        reader.ReadStartElement("DicItem");
                        if (reader.NodeType == XmlNodeType.EndElement)
                            value = default;
                        else
                            value = XmlDataLoadUtil.Deserialize<TValue>(reader);
                    }
                    else
                    {
                        reader.ReadStartElement("DicItem");
                        reader.ReadStartElement("Key");
                        key = XmlDataLoadUtil.Deserialize<TKey>(reader);
                        reader.ReadEndElement();
                        reader.ReadStartElement("Value");
                        value = XmlDataLoadUtil.Deserialize<TValue>(reader);
                        reader.ReadEndElement();
                    }

                    this[key] = value;
                    reader.ReadEndElement();
                }
                else
                {
                    reader.Read();
                }
            }

            reader.ReadEndElement();
        }

        /// <summary>
        /// 序列化到 XML
        /// </summary>
        /// <param name="writer">XML 写入器</param>
        public void WriteXml(XmlWriter writer)
        {
            if (Count == 0)
                return;

            bool keyAsAttribute = IsSimpleKeyType();

            foreach (var kvp in this)
            {
                writer.WriteStartElement("DicItem");
                if (keyAsAttribute)
                {
                    writer.WriteAttributeString("Key", KeyToAttributeValue(kvp.Key));
                    SerializeValue(writer, kvp.Value);
                }
                else
                {
                    writer.WriteStartElement("Key");
                    XmlDataLoadUtil.Serialize(writer, kvp.Key);
                    writer.WriteEndElement();
                    writer.WriteStartElement("Value");
                    SerializeValue(writer, kvp.Value);
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
        }

        #endregion
    }
}

