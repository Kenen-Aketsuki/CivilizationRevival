using System;
using System.Collections.Generic;
using System.Xml.Serialization;
using Demo.XmlUtil;

namespace Demo.Role
{
    /// <summary>
    /// 角色存档数据
    /// </summary>
    [XmlType("RoleData")]
    public class RoleSaveData
    {
        /// <summary>
        /// 无参构造函数（XML 序列化要求）
        /// </summary>
        public RoleSaveData()
        {

        }

        public long id { get; set; }
        public string name { get; set; }
        public RoleEntity.RoleActionEnum actionState { get; set; }
        public DateTime createTime { get; set; } = DateTime.UtcNow;
    }
}