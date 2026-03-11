using System;
using System.Collections.Generic;
using UnityEngine;

namespace Cfg
{
    /// <summary>
    /// 数值流水线配置
    /// </summary>
    [CreateAssetMenu(fileName = "ValuePipeLineCfg", menuName = "游戏数值/数值流水线配置")]
    public class ValuePipeLineCfg : ScriptableObject
    {
        /// <summary>
        /// 数值管线步骤列表
        /// </summary>
        public List<ValuePipeLineCfgItem> Items;
    }

    [Serializable]
    public class ValuePipeLineCfgItem
    {
        /// <summary>
        /// 数值管线步骤ID
        /// </summary>
        public string Id;

        /// <summary>
        /// 所属管线类型
        /// </summary>
        public ValuePiplineTypeEnum Type;

        /// <summary>
        /// 必要先序步骤ID列表
        /// </summary>
        public List<string> RequiredBefore;
    }

    /// <summary>
    /// 数值管线类型
    /// </summary>
    public enum ValuePiplineTypeEnum
    {
        Move,
    }
}
