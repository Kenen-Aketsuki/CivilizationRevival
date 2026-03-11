using System;
using System.Collections.Generic;
using System.Xml.Serialization;
using Demo.XmlUtil;

namespace Demo.Role
{
    [XmlRoot("RoleSaveList")]
    [XmlFilePath("role/roles.xml")]
    public class RoleSaveList
    {
        /// <summary>
        /// 无参构造函数（XML 序列化要求）
        /// </summary>
        public RoleSaveList()
        {

        }

        [XmlArray("RoleDataList")]
        [XmlArrayItem("RoleData")]
        public List<RoleSaveData> Roles { get; set; } = new List<RoleSaveData>();
    }
}