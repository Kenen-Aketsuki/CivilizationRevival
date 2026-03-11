using Cfg;
using Demo.XmlUtil;

namespace Demo.Piece
{
    public class PieceBattleComp : BasePieceComp<PieceComBattle, PieceBattleSaveData>
    {
        public override PieceComType ComType => PieceComType.Battle;
    }

    /// <summary>
    /// 战斗组件存档数据
    /// </summary>
    public class PieceBattleSaveData : BasePieceCompSaveData
    {

    }
}

