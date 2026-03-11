using System.Xml;
using Demo.XmlUtil;
using UnityEditor;

public class DataPackData
{
    public string id { get; private set; }
    public string name { get; private set; }
    public string author { get; private set; }
    public string version { get; private set; }
    public string description { get; private set; }

    public void Deserialization(XmlNode xmlNode)
    {
        #region 反序列化
        XmlNode tempNode;

        tempNode = xmlNode.SelectSingleNode("name");
        name = tempNode != null ? tempNode.InnerText : "数据丢失";

        tempNode = xmlNode.SelectSingleNode("author");
        author = tempNode != null ? tempNode.InnerText : "数据丢失";

        tempNode = xmlNode.SelectSingleNode("version");
        version = tempNode != null ? tempNode.InnerText : "数据丢失";

        tempNode = xmlNode.SelectSingleNode("description");
        description = tempNode != null ? tempNode.InnerText : "数据丢失";
        #endregion

        #region 序列化
        XmlAttribute tempAttribute;

        tempAttribute = xmlNode.Attributes["id"];
        id = tempAttribute == null ? "数据丢失" : tempAttribute.Value;
        #endregion
    }

    public XmlElement Serialization(XmlDocument doc)
    {
        XmlElement root = doc.CreateElement("packInfo");
        XmlElement temp;

        temp = doc.CreateElement("name");
        temp.InnerText = name;
        root.AppendChild(temp);

        temp = doc.CreateElement("author");
        temp.InnerText = author;
        root.AppendChild(temp);

        temp = doc.CreateElement("version");
        temp.InnerText = version;
        root.AppendChild(temp);

        temp = doc.CreateElement("description");
        temp.InnerText = description;
        root.AppendChild(temp);

        return root;
    }

    public override string ToString()
    {
        string resu = "";
        resu += $"id: {id}\n";
        resu += $"name: {name}\n";
        resu += $"author: {author}\n";
        resu += $"version: {version}\n";
        resu += $"description: {description}\n";

        return resu;
    }
}
