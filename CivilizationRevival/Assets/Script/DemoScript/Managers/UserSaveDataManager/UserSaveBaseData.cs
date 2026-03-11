using System;
using System.Xml.Serialization;
using Demo.XmlUtil;

namespace Demo.UserSave
{
    /// <summary>
    /// 用户存档基础信息
    /// 包含存档名称、保存时间、创建时间等信息
    /// 支持 C# XML 序列化库进行序列化和反序列化
    /// </summary>
    [XmlRoot("UserSaveBaseData")]
    [XmlFilePath("save_info.xml")]
    public class UserSaveBaseData
    {
        /// <summary>
        /// 存档名称
        /// </summary>
        [XmlElement("SaveName")]
        public string SaveName { get; set; } = string.Empty;

        /// <summary>
        /// 保存时间（最后一次保存的时间）
        /// </summary>
        [XmlElement("SaveTime")]
        public DateTime SaveTime { get; set; } = DateTime.Now;

        /// <summary>
        /// 创建时间（存档创建的时间）
        /// </summary>
        [XmlElement("CreateTime")]
        public DateTime CreateTime { get; set; } = DateTime.Now;

        /// <summary>
        /// 无参构造函数（XML 序列化要求）
        /// </summary>
        public UserSaveBaseData()
        {
        }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="saveName">存档名称</param>
        public UserSaveBaseData(string saveName)
        {
            SaveName = saveName;
        }

        /// <summary>
        /// 更新保存时间
        /// </summary>
        public void UpdateSaveTime()
        {
            SaveTime = DateTime.Now;
        }

        /// <summary>
        /// 返回对象的字符串表示
        /// </summary>
        /// <returns>包含存档信息的字符串</returns>
        public override string ToString()
        {
            return $"UserSaveBaseData(名称: {SaveName}, 保存时间: {SaveTime:yyyy-MM-dd HH:mm:ss}, 创建时间: {CreateTime:yyyy-MM-dd HH:mm:ss})";
        }
    }
}

