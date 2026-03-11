using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

internal class GameDataLoadSFM : BaseSFM<BaseState, GameDataLoadSFM>
{
    public void DebugFunc()
    {
        Debug.Log(state.GetType().Name);
    }
}

