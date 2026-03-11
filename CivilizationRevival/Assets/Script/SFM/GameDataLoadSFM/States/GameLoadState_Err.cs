using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Demo.SFM
{
    internal class GameLoadState_Err : BaseState
    {
        public override void onStateSet()
        {
            Debug.LogError("加载出错(悲)");
        }
    }

}