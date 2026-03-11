using System.Collections.Generic;
using System.Xml.Serialization;
using UnityEngine;
using Demo.XmlUtil;

namespace Demo.Managers
{
    /// <summary>
    /// 键盘键位数据：实际按键与虚拟按键的绑定列表，用于 XML 存储与加载。
    /// </summary>
    [XmlRoot("KeyBoardData")]
    [XmlFilePath("key_binding.xml")]
    public class KeyBoardBindData
    {
        [XmlElement("Bindings")]
        public XmlDictionary<string, KeyCode> Bindings { get; set; } = new();

        public KeyBoardBindData() { }
    }
}
