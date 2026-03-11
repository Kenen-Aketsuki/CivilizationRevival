using System.Xml.Serialization;
using Cfg;
using Demo.XmlUtil;
using UnityEngine;

namespace Demo.Piece
{
    public class PieceBasicComp : BasePieceComp<PieceComBasic, PieceBasicSaveData>
    {
        override public PieceComType ComType => PieceComType.Basic;

        /// <summary>
        /// 棋子显示名称
        /// </summary>
        public string DisplayName => SaveData.DisplayName;

        /// <summary>
        /// 棋子归属
        /// </summary>
        public long Belonging => SaveData.Belonging;

        /// <summary>
        /// 棋子类型
        /// </summary>
        public string PieceType => SaveData.PieceType;

        /// <summary>
        /// 棋子位置
        /// </summary>
        public Vector3Int Position => SaveData.Position;

        /// <summary>
        /// 棋子当前生命值
        /// </summary>
        public float CurHP => SaveData.CurHP;

        /// <summary>
        /// 创建新的基础组件存档数据
        /// </summary>
        public override PieceBasicSaveData CreateNewSaveData()
        {
            var saveData = base.CreateNewSaveData();
            saveData.PieceType = Entity.PieceType;
            var comCfg = Cfg;
            saveData.CurHP = comCfg.HP;
            return saveData;
        }

        /// <summary>
        /// 设置棋子位置
        /// </summary>
        /// <param name="target"></param>
        public void SetPosition(Vector3Int target)
        {
            SaveData.Position = target;
        }

        /// <summary>
        /// 设置棋子归属
        /// </summary>
        /// <param name="ownerId"></param>
        public void SetBelong(long ownerId)
        {
            SaveData.Belonging = ownerId;
        }
    }

    /// <summary>
    /// 棋子基础数据存储，用于存储棋子共有的一些数据
    /// </summary>
    public class PieceBasicSaveData : BasePieceCompSaveData
    {
        /// <summary>
        /// 棋子位置
        /// </summary>
        [XmlIgnore]
        public Vector3Int Position { get; set; } = Vector3Int.zero;
        [XmlElement("Position")]
        public XmlVector XmlPosition { get => Position; set => Position = value.ToVector3Int(); }

        /// <summary>
        /// 棋子类型，用于和配置表中的项绑定
        /// </summary>
        [XmlElement("PieceType")]
        public string PieceType { get; set; } = "";

        /// <summary>
        /// 棋子显示名称
        /// </summary>
        [XmlElement("DisplayName")]
        public string DisplayName { get; set; } = "";

        /// <summary>
        /// 棋子当前生命值
        /// </summary>
        [XmlElement("CurHP")]
        public float CurHP { get; set; } = 0f;

        /// <summary>
        /// 棋子归属，此处为阵营ID
        /// 0 为中立
        /// </summary>
        [XmlElement("Belonging")]
        public long Belonging { get; set; } = 0;

        public PieceBasicSaveData() { }
    }
}
