using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cfg;
using Cysharp.Threading.Tasks;
using Unity.VisualScripting;
using UnityEngine;
using Utils;

namespace Demo.Managers
{
    /// <summary>
    /// 数值管线管理
    /// </summary>
    public class ValuePipelineManager : BaseModel<ValuePipelineManager>
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void AutoInit() { I?.OnGameStart(); }

        /// <summary>
        /// 过滤器依赖图根节点ID
        /// </summary>
        private const string FILTER_MAP_ROOT_NODE = "*.Root";

        /// <summary>
        /// 数值管线字典
        /// Key: 数值管线类型
        /// Value: 数值管线步骤ID列表(已排序)
        /// </summary>
        private Dictionary<ValuePiplineTypeEnum, List<string>> m_valuePipeLineDic = new();

        /// <summary>
        /// 数值管线过滤器字典
        /// Key: 数值管线步骤ID
        /// Value: 数值管线过滤器
        /// </summary>
        public Dictionary<string, IValuePipeFilter> m_valuePipeLineFilters = new();

        protected override void OnRegisterCfgLoad()
        {
            RegistConofigLoad(ValuePipeLineCfgProvider.I);
        }

        protected override void OnRegisterAsyncInit()
        {
            RegistModelAsyncInit(InitPipeLineDic);
        }

        /// <summary>
        /// 初始化数值管线字典，使用拓扑排序决定执行顺序
        /// </summary>
        /// <returns></returns>
        private async UniTask InitPipeLineDic()
        {
            await UniTask.SwitchToThreadPool();

            m_valuePipeLineDic.Clear();
            var valuePipeLineDic = ValuePipeLineCfgProvider.I.ValuePipeLineCfgDic;
            foreach (var item in valuePipeLineDic)
            {
                var filterMap = BuildPipeFilterMap(item.Value);
                var sortedFilterList = TopologicalSort(filterMap);
                m_valuePipeLineDic.Add(item.Key, sortedFilterList);
            }

            await UniTask.SwitchToMainThread();
        }

        /// <summary>
        /// 构建管道过滤器的依赖图
        /// </summary>
        /// <param name="filterList"></param>
        private Dictionary<string, PipeFilterMapItem> BuildPipeFilterMap(List<ValuePipeLineCfgItem> filterList)
        {
            var resu = new Dictionary<string, PipeFilterMapItem>();

            // 创建所有的过滤器节点
            foreach (var filter in filterList)
            {
                var filterNode = new PipeFilterMapItem();
                filterNode.Id = filter.Id;
                resu.Add(filter.Id, filterNode);
            }

            //创建根节点
            var starterNode = new PipeFilterMapItem
            {
                Id = FILTER_MAP_ROOT_NODE
            };
            resu.Add(FILTER_MAP_ROOT_NODE, starterNode);

            // 构建过滤器之间的依赖关系
            foreach (var filter in filterList)
            {
                var filterNode = resu[filter.Id];
                // 根据配置指定前驱后继
                foreach (var dependency in filter.RequiredBefore)
                {
                    if (resu.TryGetValue(dependency, out var dependencyNode))
                    {
                        filterNode.SetItemAsNext(dependencyNode);
                    }
                }

                // 没有前驱的指定起始节点为前驱
                if (filterNode.Previous.Count <= 0)
                {
                    starterNode.SetItemAsNext(filterNode);
                }
            }

            return resu;
        }

        /// <summary>
        /// 采用拓扑排序处理有向无环图，返回排序后的节点列表
        /// </summary>
        /// <param name="filterMap"></param>
        /// <returns></returns>
        private List<string> TopologicalSort(Dictionary<string, PipeFilterMapItem> filterMap)
        {
            var resu = new List<string>();
            var toSortQueue = new Queue<PipeFilterMapItem>();
            var closeList = new HashSet<string>();

            if (!filterMap.TryGetValue(FILTER_MAP_ROOT_NODE, out var rootNode))
            {
                Debug.LogError($"[ValuePipelineManager] 过滤器依赖图构建失败，根节点不存在");
                return resu;
            }
            toSortQueue.Enqueue(rootNode);

            while (toSortQueue.Count > 0)
            {
                var currentNode = toSortQueue.Dequeue();
                // 已处理过（曾多次入队），避免结果重复
                if (!closeList.Add(currentNode.Id))
                    continue;

                resu.Add(currentNode.Id);

                foreach (var nextNode in currentNode.Next)
                {
                    if (!filterMap.TryGetValue(nextNode, out var nextFilterMapItem))
                        continue;
                    // 已输出，避免重复入队
                    if (closeList.Contains(nextNode))
                        continue;
                    // 如果后继节点有未访问的前驱，则跳过
                    if (nextFilterMapItem.Previous.Any(p => !closeList.Contains(p)))
                        continue;

                    toSortQueue.Enqueue(nextFilterMapItem);
                }
            }

            return resu;
        }
    }

    /// <summary>
    /// 仅内部使用，过滤器图节点
    /// </summary>
    class PipeFilterMapItem
    {
        /// <summary>
        /// 过滤器ID
        /// </summary>
        public string Id;

        /// <summary>
        /// 前置过滤器ID列表 (入度)
        /// </summary>
        public HashSet<string> Previous = new();

        /// <summary>
        /// 后置过滤器ID列表 (出度)
        /// </summary>
        public HashSet<string> Next = new();

        /// <summary>
        /// 设置当前节点为后置节点
        /// </summary>
        /// <param name="next"></param>
        public void SetItemAsNext(PipeFilterMapItem next)
        {
            if (!Next.Contains(next.Id))
                Next.Add(next.Id);

            if (!next.Previous.Contains(Id))
                next.Previous.Add(Id);
        }
    }
}
