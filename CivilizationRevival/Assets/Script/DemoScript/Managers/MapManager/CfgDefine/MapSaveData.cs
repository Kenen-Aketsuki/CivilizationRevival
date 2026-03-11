using System.Collections.Generic;
using System.Linq;
using System.Xml;
using System.Xml.Serialization;
using Demo.XmlUtil;
using UnityEngine;

namespace Demo.Map
{
    [XmlRoot("MapData")]
    [XmlFilePath("map/map_save_data.xml")]
    public class MapSaveData
    {
        /// <summary>
        /// 无参构造函数（XML 序列化要求）
        /// </summary>
        public MapSaveData()
        {
            m_size = Vector2Int.zero;
            m_mapItemDataDict = new Dictionary<Vector2Int, MapItemData>();
        }

        /// <summary>
        /// 地图尺寸
        /// </summary>
        private Vector2Int m_size;
        [XmlIgnore]
        public Vector2Int Size => m_size;
        public void SetSize(Vector2Int size)
        {
            m_size = size;
        }

        [XmlElement("Size")]
        public XmlVector XmlSize
        {
            get => m_size;
            set => m_size = value.ToVector2Int();
        }

        private Dictionary<Vector2Int, MapItemData> m_mapItemDataDict = new();
        /// <summary>
        /// 地图格子数据
        /// 使用懒加载的方式，避免在序列化时初始化
        /// </summary>
        [XmlIgnore]
        public Dictionary<Vector2Int, MapItemData> MapItemDataDict => m_mapItemDataDict;


        [XmlElement("MapDataDic")]
        /// <summary>
        /// XML 序列化用 地图格子数据
        /// 使用懒加载的方式，避免在序列化时初始化
        /// </summary>
        public Demo.XmlUtil.XmlDictionary<XmlVector, MapItemData> XmlMapItemDataDic
        {
            get
            {
                if (m_mapItemDataDict == null)
                    return new Demo.XmlUtil.XmlDictionary<XmlVector, MapItemData>();

                // 将 Dictionary<Vector2Int, MapItemData> 转换为 XmlDictionary<XmlVector, MapItemData>
                return new Demo.XmlUtil.XmlDictionary<XmlVector, MapItemData>(
                    m_mapItemDataDict.ToDictionary(kvp => (XmlVector)kvp.Key, kvp => kvp.Value));
            }
            set
            {
                // 将 XmlDictionary<XmlVector, MapItemData> 转换为 Dictionary<Vector2Int, MapItemData>
                m_mapItemDataDict = value?.ToDictionary(kvp => kvp.Key.ToVector2Int(), kvp => kvp.Value)
                    ?? new Dictionary<Vector2Int, MapItemData>();
            }
        }
    }
}