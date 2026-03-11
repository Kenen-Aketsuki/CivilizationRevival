using System.Collections.Generic;
using System.Linq;
using System.Xml;
using System.Xml.Serialization;
using Demo.XmlUtil;
using UnityEngine;

namespace Demo.Map
{
    [CreateAssetMenu(fileName = "MapData", menuName = "游戏数值/地图数据")]
    /// <summary>
    /// 预设地图数据，类似配置
    /// 用于编辑器模式下，编辑地图数据
    /// </summary>
    public class MapData : ScriptableObject
    {
        public int width;

        public int height;

        public List<MapItemData> mapItemDataList = new();
    }
}