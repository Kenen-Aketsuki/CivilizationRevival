using System.Collections.Generic;
using Unity.VisualScripting;

namespace Cfg
{
    /// <summary>
    /// 数值流水线配置提供者
    /// </summary>
    public class ValuePipeLineCfgProvider : BaseCfgProvider<ValuePipeLineCfg, ValuePipeLineCfgProvider>
    {
        protected override string CfgPath => "Cfgs/ValuePipelineCfg";

        private Dictionary<ValuePiplineTypeEnum, List<ValuePipeLineCfgItem>> m_valuePipeLineCfgDic = new();

        public Dictionary<ValuePiplineTypeEnum, List<ValuePipeLineCfgItem>> ValuePipeLineCfgDic{
            get{
                if(m_valuePipeLineCfgDic.Count == 0){
                    var valuePipeLineCfg = GetCfgList();
                    foreach(var item in valuePipeLineCfg){
                        var pipeList = item.Items;
                        foreach(var pipe in pipeList){
                            if(!m_valuePipeLineCfgDic.ContainsKey(pipe.Type)){
                                m_valuePipeLineCfgDic[pipe.Type] = new List<ValuePipeLineCfgItem>();
                            }
                            m_valuePipeLineCfgDic[pipe.Type].Add(pipe);
                        }
                    }
                }

                return m_valuePipeLineCfgDic;
            }
        }
    }
}
