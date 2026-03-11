using System.Collections.Generic;
using UnityEngine;

namespace Cfg
{
    public class PieceCfgProvider : BaseCfgProvider<PieceCfg, PieceCfgProvider>
    {
        protected override string CfgPath => "Cfgs/PieceCfg";
    }
}
