using System;
using System.Xml.Serialization;
using Demo.XmlUtil;

namespace Demo.Runtime
{
    [XmlRoot("RoundState")]
    [XmlFilePath("runtime/round_state.xml")]
    public class RoundSaveData
    {
        /// <summary>
        /// 无参构造函数（XML 序列化要求）
        /// </summary>
        public RoundSaveData()
        {
            CurrentRound = 1;
        }

        [XmlElement("round")]
        public int CurrentRound { get; set; }

        public void nextRound()
        {
            CurrentRound++;
        }
    }
}