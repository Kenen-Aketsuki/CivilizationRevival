using UnityEngine;

namespace Demo.SFM
{
    internal class GameLoadState_Start : BaseState
    {
        public override void onStateSet()
        {
            Debug.Log("开始进入加载流程.");
            GameDataLoadSFM.I.setState<GameLoadState_Config>();
        }
    }
}