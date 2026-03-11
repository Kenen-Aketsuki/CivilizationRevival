using System.Collections.Generic;
using System.Xml;
using System.Xml.Serialization;
using Cfg;
using Demo.XmlUtil;

namespace Demo.Piece
{
    /// <summary>
    /// 棋子存档数据
    /// </summary>
    [XmlRoot("PieceSaveData")]
    [XmlFilePath("piece/piece_save_data.xml")]
    [XmlBaseClass(typeof(BasePieceCompSaveData))]
    public class PieceSaveData
    {
        /// <summary>
        /// 棋子存档数据字典，key - 棋子 ID，value - 棋子存档数据项
        /// </summary>
        [XmlElement("PieceSaveItems")]
        public XmlDictionary<long, PieceSaveDataItem> PieceSaveItemsDic { get; set; } = new();

        /// <summary>
        /// 无参构造函数（XML 序列化要求）
        /// </summary>
        public PieceSaveData()
        {
        }
    }

    /// <summary>
    /// 棋子存档数据项
    /// </summary>
    public class PieceSaveDataItem
    {
        /// <summary>
        /// 棋子在游戏中的唯一ID
        /// </summary>
        [XmlAttribute("PieceId")]
        public long PieceId { get; set; }

        /// <summary>
        /// 棋子组件存档数据字典，key - 组件类型，value - 组件存档数据
        /// </summary>
        [XmlElement("PieceCompSaveItems")]
        public XmlDictionary<PieceComType, BasePieceCompSaveData> PieceCompSaveItems { get; set; } = new();

        /// <summary>
        /// 无参构造函数（XML 序列化要求）
        /// </summary>
        public PieceSaveDataItem()
        {
        }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="pieceId">棋子在游戏中的唯一ID</param>
        public PieceSaveDataItem(long pieceId)
        {
            PieceId = pieceId;
        }
    }
}

