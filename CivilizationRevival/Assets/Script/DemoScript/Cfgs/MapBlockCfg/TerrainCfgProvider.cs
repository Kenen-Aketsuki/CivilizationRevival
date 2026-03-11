using System.Collections.Generic;
using UnityEngine;

namespace Cfg
{
    /// <summary>
    /// 地形数据
    /// </summary>
    public class TerrainCfgProvider : BaseCfgProvider<MapBlockCfg, TerrainCfgProvider>
    {
        protected override string CfgPath => "Cfgs/TerrainCfg";
    }
}
