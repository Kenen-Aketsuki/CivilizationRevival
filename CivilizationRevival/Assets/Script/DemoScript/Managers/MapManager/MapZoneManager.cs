using System.Collections.Generic;
using Unity.VisualScripting.Antlr3.Runtime.Collections;
using UnityEngine;
using Utils;

namespace Demo.Map
{
    /// <summary>
    /// 地图临时区域管理器
    /// </summary>
    public class MapZoneManager : BaseModel<MapZoneManager>
    {
        /// <summary>
        /// 临时区域区域范围
        /// </summary>
        public HashSet<Vector2Int> ZoneAreaList => m_zoneAreaList;
        private HashSet<Vector2Int> m_zoneAreaList = new();


        /// <summary>
        /// 临时区域类型
        /// </summary>
        public MapZoneTypeEnum ZoneType { get; private set; }

        protected override void OnEventRegiest()
        {
            base.OnEventRegiest();
        }

        /// <summary>
        /// 显示临时区域范围和类型
        /// </summary>
        /// <param name="zoneArea">临时区域范围</param>
        /// <param name="zoneType">临时区域类型</param>
        public void ShowZoneArea(HashSet<Vector2Int> zoneArea, MapZoneTypeEnum zoneType = MapZoneTypeEnum.None)
        {
            // 如果临时区域类型或范围发生变化，则完全清除后重新生成
            if (zoneType != ZoneType || zoneArea == null)
            {
                var delZoneArea = new HashSet<Vector2Int>(ZoneAreaList);

                ZoneType = zoneType;
                ZoneAreaList.Clear();

                var addZoneArea = zoneArea != null ? new HashSet<Vector2Int>(zoneArea) : new HashSet<Vector2Int>();

                if (zoneArea != null) ZoneAreaList.UnionWith(zoneArea);

                EventUtil.I.Trigger(MapEventEnum.ZoneChange, new MapZoneChangeEventData { DelZoneArea = delZoneArea, AddZoneArea = addZoneArea });
                return;
            }

            // 常规更新：分别计算需要删除和添加的区域
            var toRemove = new HashSet<Vector2Int>();
            var toAdd = new HashSet<Vector2Int>();

            // 遍历当前区域，找出需要删除的部分（在新区域中不存在）
            foreach (var pos in ZoneAreaList)
            {
                if (zoneArea.Contains(pos)) continue;
                toRemove.Add(pos);
            }

            // 遍历新区域，找出需要添加的部分（在当前区域中不存在）
            foreach (var pos in zoneArea)
            {
                if (ZoneAreaList.Contains(pos)) continue;
                toAdd.Add(pos);
            }

            // 应用更改到当前区域
            if (toRemove.Count > 0) ZoneAreaList.ExceptWith(toRemove);
            if (toAdd.Count > 0) ZoneAreaList.UnionWith(toAdd);
            ZoneType = zoneType;

            // 触发事件
            if (toRemove.Count > 0 || toAdd.Count > 0)
            {
                EventUtil.I.Trigger(MapEventEnum.ZoneChange, new MapZoneChangeEventData { DelZoneArea = toRemove, AddZoneArea = toAdd });
            }
        }

        /// <summary>
        /// 隐藏所有的临时区域
        /// </summary>
        public void HideZoneArea()
        {
            ShowZoneArea(null);
        }
    }
}

