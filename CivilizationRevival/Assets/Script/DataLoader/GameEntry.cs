using Cfg;
using Demo.Map;
using Utils;
using UnityEngine;
using Demo;
using Unity.VisualScripting;
using System;
using Demo.SFM;
using System.Collections;
using Demo.UserSave;
using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using Demo.Piece;
using Demo.Managers;

public class GameEntry : MonoBehaviour
{
    // Demo 用的地图数据
    [SerializeField] private MapData m_demoMapData;

    //梦开始的地方
    protected void Start()
    {
        // 启动状态机
        GameStartTodoList.I.StartStateMachine();
        // 开始检查游戏初始化是否完成
        StartCoroutine(checkGameInitFinished());
    }

    /// <summary>
    /// 检查游戏初始化是否完成
    /// </summary>
    /// <returns>如果游戏初始化完成，返回游戏初始化完成的状态类型，否则返回null</returns>
    private IEnumerator checkGameInitFinished()
    {
        // 游戏完成时的状态
        Type type;
        // 减少检查频率，每 0.1 秒检查一次而不是每帧
        while ((type = GameStartTodoList.I.IsGameInitFinished()) == null)
        {
            yield return new WaitForSeconds(0.1f);
        }
        handleGameInitFinished(type);
    }

    /// <summary>
    /// 处理游戏初始化完成
    /// </summary>
    /// <param name="type">游戏初始化完成的状态类型</param>
    private void handleGameInitFinished(Type type)
    {
        if (type == typeof(GameLoadState_Success))
        {
            // 加载成功处理
            handleGameInitSuccess();
        }
        else if (type == typeof(GameLoadState_Err))
        {
            // 加载错误处理
            handleGameInitError();
        }
    }

    /// <summary>
    /// 处理游戏初始化成功
    /// </summary>
    private void handleGameInitSuccess()
    {
        var saveModel = UserSaveDataModel.I;
        var mapModel = MapModel.I;
        var pieceModel = PieceModel.I;
        // saveModel.SetPlayerSaveFolderName("test");
        // saveModel.LoadSaveBaseData().ContinueWith(() =>
        // {
        //     Debug.Log(saveModel.BaseData);
        // });

        var testSaveName = "test_WTF";
        // saveModel.UpdatePlayerSavingListAsync().ContinueWith(() =>
        // {
        //     var list = saveModel.GetPlayerSavingList();
        //     list.ForEach(item => Debug.Log(item));
        //     Debug.Log(list.Contains(testSaveName));
        // });

        saveModel.SetPlayerSaveFolderName(testSaveName);
        // saveModel.LoadSaveBaseData().ContinueWith(() =>
        // {
        //     Debug.Log(saveModel.BaseData);
        // });

        // EventUtil.I.Trigger(SystemEventKey.LoadPlayerSaving);

        // saveModel.CreateNewSave(testSaveName);
        // saveModel.DoSaveBasicSaveData().ContinueWith(() =>
        // {
        //     Debug.Log("保存存档基础数据完成");
        // });

        mapModel.InitMapDataFromCfg(m_demoMapData);
        // mapModel.InitMapDataFromSaveData().ContinueWith(() =>
        // {
        //     Debug.Log("地图数据加载完成");
        //     mapModel.InitMap();

        //     var cfg = FacilityCfgProvider.I.GetCfgByKey("Road");
        //     mapModel.AddMapBlockAt(new Vector2Int(0, 0), cfg, MapBlockDirectionEnum.E);
        //     AsyncWaiter.I.WaitAsyncTask(DebugFunc());
        // });
        mapModel.RenderMap();
        mapModel.SaveMapDataToSaveData().ContinueWith(() =>
        {
            Debug.Log("地图数据保存完成");
        });

        // 并非推荐流程
        // pieceModel.CreateNewPieceSaveData();
        // pieceModel.CreatePieceEntity("Infentry", Vector3.zero);
        // pieceModel.SavePieceSaveDataToSaveData().Forget();

        pieceModel.InitPieceSaveDataFromSaveData().ContinueWith(() =>
        {
            Debug.Log("棋子数据加载完成");
            foreach (var kvp in pieceModel.PieceSaveDataDic)
            {
                // 使用 PieceId 属性，更清晰.
                var entity = pieceModel.CreatePieceEntity(kvp.Key);
                PieceView.I.CreatePieceItemCtr(entity.InGameId);
            }
        });
    }

    private async UniTask DebugFunc()
    {
        await UniTask.WaitForSeconds(2);
        var cfg = FacilityCfgProvider.I.GetCfgByKey("Road");
        MapModel.I.AddMapBlockAt(new Vector2Int(0, 0), cfg, MapBlockDirectionEnum.NE);

        await UniTask.WaitForSeconds(2);
        var terrainList = MapModel.I.GetMapItemDataAt(new Vector2Int(0, 0)).TerrainDataList;
        MapModel.I.RemoveBlockAt(new Vector2Int(0, 0), terrainList[1]);

        await UniTask.WaitForSeconds(2);
        MapZoneManager.I.ShowZoneArea(new HashSet<Vector2Int> {
            new Vector2Int(0, 0),
            new Vector2Int(0, 1),
            new Vector2Int(1, 0),
            new Vector2Int(1, 1)
          }, MapZoneTypeEnum.MoveRange);

        await UniTask.WaitForSeconds(2);
        var list = HexMapUtil.GetAllNeighborPositions(new Vector2Int(0, 0));
        MapZoneManager.I.ShowZoneArea(list.ToHashSet(), MapZoneTypeEnum.MoveRange);

        await UniTask.WaitForSeconds(2);
        MapZoneManager.I.HideZoneArea();
    }

    /// <summary>
    /// 处理游戏初始化错误
    /// </summary>
    private void handleGameInitError()
    {
        Debug.LogError("游戏初始化失败，重新加载场景");
        // 这里可以添加错误处理逻辑，比如重新加载场景、显示错误信息等
    }
}
