using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using UnityEngine;

/// <summary>
/// 数据包（Mods）管理，待重写
/// </summary>
internal class DataPackMgr : BaseSingleton<DataPackMgr>
{
    Dictionary<string, DataPackData> _packs = new Dictionary<string, DataPackData>();

    string currentRoot { get { return Environment.CurrentDirectory; } }

    //固定文件
    private static class FixFiles
    {
        public static string PackDiscription = "/PackInfo.xml";
    }

    /// <summary>
    /// 加载数据包
    /// </summary>
    public void LoadDataPack()
    {
        string directory = currentRoot + RootKeys.PackRoot;
        string[] packs = Directory.GetDirectories(directory);

        XmlDocument xmlDoc = new XmlDocument();
        foreach (string pack in packs)
        {
            string disFile = pack + FixFiles.PackDiscription;
            if (!File.Exists(disFile)) continue;
            xmlDoc.Load(disFile);
            XmlNode node = xmlDoc.DocumentElement;
            // DataPackData data = new DataPackData(pack);
            // data.Deserialization(node);

            // _packs.Add(data.id, data);
        }
    }

    /// <summary>
    /// 获取指定名称的数据包
    /// </summary>
    /// <param name="Id">数据包的名称</param>
    /// <returns>数据包描述文件和基础数据</returns>
    public DataPackData getDataPackById(string Id)
    {
        if (_packs.ContainsKey(Id)) return _packs[Id];
        else
        {
            Debug.LogError($"ID为{Id}的数据包无法找到");
            return null;
        }
    }

    /// <summary>
    /// 获取棋子数据
    /// </summary>
    /// <param name="packId">数据包名称</param>
    /// <returns>此包下棋子数据的集合</returns>
    public List<XmlDocument> getPieceData(string packId)
    {
        return getPackXMLData(packId, "PieceInfo", new string[] { RootKeys.PieceRoot });
    }

    /// <summary>
    /// 获取地块数据
    /// </summary>
    /// <param name="packId">数据包ID</param>
    /// <returns>此包下地块数据的集合</returns>
    public List<XmlDocument> getGroundData(string packId)
    {
        return getPackXMLData(packId, "GroundData", new string[] { RootKeys.MapRoot });
    }

    /// <summary>
    /// 从指定ID的数据包中读取XML数据
    /// </summary>
    /// <param name="packId">数据包的ID</param>
    /// <param name="xmlRootName">XML文件根节点的名称</param>
    /// <param name="rootList">路径组，按照路径顺序排布</param>
    /// <returns>返回文件实例</returns>
    public List<XmlDocument> getPackXMLData(string packId, string xmlRootName, string[] rootList)
    {
        List<XmlDocument> data = new List<XmlDocument>();
        if (getDataPackById(packId) == null) return data;

        // string dataRoot = getDataPackById(packId).packPath;
        // foreach (string rot in rootList)
        // {
        //     dataRoot += rot;
        // }
        // if (!Directory.Exists(dataRoot))
        // {
        //     Debug.LogError($"文件路径不存在\n{dataRoot}");
        //     return data;
        // }

        // string[] files = Directory.GetFiles(dataRoot, "*.xml", SearchOption.TopDirectoryOnly);
        // foreach (string file in files)
        // {
        //     XmlDocument xmlDoc = new XmlDocument();
        //     xmlDoc.Load(file);
        //     if (xmlDoc.DocumentElement.Name == xmlRootName) data.Add(xmlDoc);
        // }

        return data;
    }

    public void debugFunc()
    {
        List<XmlDocument> resu = getPackXMLData("DefaultPack", "BelongInfo", new string[] { RootKeys.MiscRoot });
        foreach (XmlDocument xmlDoc in resu)
        {
            XmlNode rootNode = xmlDoc.DocumentElement;
            foreach (XmlNode childNode in rootNode.ChildNodes)
            {
                Debug.Log(childNode.Attributes["Id"].Value);
            }
        }
    }

}

//资源包地址,可以拼接
public static class RootKeys
{
    public static string PackRoot = "/./DataPacks/";
    public static string ImageRoot = "/Img";

    public static string MapRoot = "/Maps";
    public static string PieceRoot = "/Pieces";
    public static string MiscRoot = "/Misc";
}