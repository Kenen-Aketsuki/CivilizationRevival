using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Managers
{
    /// <summary>
    /// 动画播放组件
    /// 采用类似指令结合嵌套协程的伪异步实现
    /// </summary>
    internal class AnimationItem
    {
        //对象
        private Transform animTarget;

        //指令队列
        private Queue<AnimCommandEnum> commandQueue;
        //参数队列 (如果某个指令没有参数，就在这里就加一个null占位)
        private Queue<List<object>> paramQueue;

        //动画组件
        private Animator comAnimation
        {
            get
            {
                GameObject go = animTarget.gameObject;
                return go.GetComponent<Animator>();
            }
        }

        public AnimationItem(Transform target)
        {
            this.animTarget = target;
            commandQueue = new Queue<AnimCommandEnum>();
            paramQueue = new Queue<List<object>>();
        }

        /// <summary>
        /// 执行一段逻辑，包括放动画和其他逻辑。因为StartPlay是以异步方式进行的，所以可以在此尽情写同步代码。
        /// </summary>
        /// <param name="callback">一个无输入的 Func<IEnumerator> 委托</param>
        /// <returns>自身</returns>
        public AnimationItem InvokeFunc(Action callback)
        {
            commandQueue.Enqueue(AnimCommandEnum.Invoke);

            List<object> actions = new List<object>(){callback};
            paramQueue.Enqueue(actions);
            return this;
        }

        /// <summary>
        /// 简单直线移动
        /// </summary>
        /// <param name="targetPos">目标位置</param>
        /// <param name="speed">移动速率</param>
        /// <param name="controlDirection">是否控制朝向</param>
        /// <returns></returns>
        public AnimationItem LinearMove(Vector3 targetPos, float speed, bool controlDirection = false)
        {
            commandQueue.Enqueue(AnimCommandEnum.LinearMove);

            List<object> paramList = new List<object> { targetPos, speed, controlDirection };

            paramQueue.Enqueue(paramList);


            return this;
        }

        /// <summary>
        /// 等待一段时间
        /// </summary>
        /// <param name="interval">等待时长（秒）</param>
        /// <returns></returns>
        public AnimationItem WaitTimes(float interval)
        {
            commandQueue.Enqueue(AnimCommandEnum.WaitTimes);

            List<object> param = new List<object>(){interval};
            paramQueue.Enqueue(param);

            return this;
        }

        /// <summary>
        /// 贝塞尔曲线的形式移动
        /// </summary>
        /// <param name="controlPos">控制点</param>
        /// <param name="timeCalse">移动用时</param>
        /// <param name="controlDirect">是否控制对象的方向</param>
        /// <returns></returns>
        public AnimationItem BazerMove(List<Vector3> controlPos, float timeCalse, bool controlDirect)
        {
            commandQueue.Enqueue(AnimCommandEnum.BazerMove);

            List<object> param = new List<object> { controlPos, timeCalse, controlDirect };
            paramQueue.Enqueue(param);

            return this;
        }

        #region Animator 控制方法

        /// <summary>
        /// 设置 Animator 的 Trigger 参数
        /// </summary>
        /// <param name="parameterName">参数名称</param>
        /// <returns></returns>
        public AnimationItem SetAnimatorTrigger(string parameterName)
        {
            commandQueue.Enqueue(AnimCommandEnum.SetAnimatorTrigger);
            List<object> param = new List<object> { parameterName };
            paramQueue.Enqueue(param);
            return this;
        }

        /// <summary>
        /// 设置 Animator 的 Bool 参数
        /// </summary>
        /// <param name="parameterName">参数名称</param>
        /// <param name="value">参数值</param>
        /// <returns></returns>
        public AnimationItem SetAnimatorBool(string parameterName, bool value)
        {
            commandQueue.Enqueue(AnimCommandEnum.SetAnimatorBool);
            List<object> param = new List<object> { parameterName, value };
            paramQueue.Enqueue(param);
            return this;
        }

        /// <summary>
        /// 设置 Animator 的 Int 参数
        /// </summary>
        /// <param name="parameterName">参数名称</param>
        /// <param name="value">参数值</param>
        /// <returns></returns>
        public AnimationItem SetAnimatorInt(string parameterName, int value)
        {
            commandQueue.Enqueue(AnimCommandEnum.SetAnimatorInt);
            List<object> param = new List<object> { parameterName, value };
            paramQueue.Enqueue(param);
            return this;
        }

        /// <summary>
        /// 设置 Animator 的 Float 参数
        /// </summary>
        /// <param name="parameterName">参数名称</param>
        /// <param name="value">参数值</param>
        /// <returns></returns>
        public AnimationItem SetAnimatorFloat(string parameterName, float value)
        {
            commandQueue.Enqueue(AnimCommandEnum.SetAnimatorFloat);
            List<object> param = new List<object> { parameterName, value };
            paramQueue.Enqueue(param);
            return this;
        }

        /// <summary>
        /// 等待 Animator 进入指定状态
        /// </summary>
        /// <param name="stateName">状态名称</param>
        /// <param name="layerIndex">层级索引，默认为 0</param>
        /// <param name="timeout">超时时间（秒），默认为 5 秒</param>
        /// <returns></returns>
        public AnimationItem WaitForAnimatorState(string stateName, int layerIndex = 0, float timeout = 5f)
        {
            commandQueue.Enqueue(AnimCommandEnum.WaitForAnimatorState);
            List<object> param = new List<object> { stateName, layerIndex, timeout };
            paramQueue.Enqueue(param);
            return this;
        }

        /// <summary>
        /// 等待 Animator 当前动画播放完成
        /// </summary>
        /// <param name="layerIndex">层级索引，默认为 0</param>
        /// <param name="normalizedTime">归一化时间阈值，默认为 1.0（完全播放完成）</param>
        /// <returns></returns>
        public AnimationItem WaitForAnimatorComplete(int layerIndex = 0, float normalizedTime = 1.0f)
        {
            commandQueue.Enqueue(AnimCommandEnum.WaitForAnimatorComplete);
            List<object> param = new List<object> { layerIndex, normalizedTime };
            paramQueue.Enqueue(param);
            return this;
        }

        #endregion

        //--------------------------------------------以下为Item控制相关--------------------------------------------//

        /// <summary>
        /// 开始播放动画，当然是异步的
        /// </summary>
        public void Play()
        {
            AnimCommandHandler().Forget();
        }

        /// <summary>
        /// 处理指令
        /// </summary>
        /// <returns></returns>
        private async UniTask AnimCommandHandler()
        {
            AnimCommandEnum currentComman;
            List<object> currentParam;
            while (commandQueue.Count > 0)
            {
                //取指令
                currentComman = commandQueue.Dequeue();
                currentParam = paramQueue.Dequeue();

                //分析指令
                switch (currentComman)
                {
                    case AnimCommandEnum.LinearMove:
                        //使用 await 等待 UniTask 完成
                        await AnimationUtil.I.LinearMove(animTarget, (Vector3)currentParam[0], (float)currentParam[1], (bool)currentParam[2]);
                        break;
                    case AnimCommandEnum.Invoke:
                        if (currentParam[0] is Action)
                        {
                            Action act = (Action)currentParam[0];
                            act();
                        }
                        break;
                    case AnimCommandEnum.WaitTimes:
                        await UniTask.Delay(TimeSpan.FromSeconds((float)currentParam[0]));
                        break;
                    case AnimCommandEnum.BazerMove:
                        await AnimationUtil.I.BazerMove(animTarget, (List<Vector3>)currentParam[0], (float)currentParam[1], (bool)currentParam[2]);
                        break;
                    case AnimCommandEnum.SetAnimatorTrigger:
                        if (comAnimation != null)
                            AnimationUtil.I.SetAnimatorTrigger(comAnimation, (string)currentParam[0]);
                        else
                            Debug.LogError("[AnimationItem] 目标对象上不存在 Animator 组件");
                        break;
                    case AnimCommandEnum.SetAnimatorBool:
                        if (comAnimation != null)
                            AnimationUtil.I.SetAnimatorBool(comAnimation, (string)currentParam[0], (bool)currentParam[1]);
                        else
                            Debug.LogError("[AnimationItem] 目标对象上不存在 Animator 组件");
                        break;
                    case AnimCommandEnum.SetAnimatorInt:
                        if (comAnimation != null)
                            AnimationUtil.I.SetAnimatorInt(comAnimation, (string)currentParam[0], (int)currentParam[1]);
                        else
                            Debug.LogError("[AnimationItem] 目标对象上不存在 Animator 组件");
                        break;
                    case AnimCommandEnum.SetAnimatorFloat:
                        if (comAnimation != null)
                            AnimationUtil.I.SetAnimatorFloat(comAnimation, (string)currentParam[0], (float)currentParam[1]);
                        else
                            Debug.LogError("[AnimationItem] 目标对象上不存在 Animator 组件");
                        break;
                    case AnimCommandEnum.WaitForAnimatorState:
                        if (comAnimation != null)
                            await AnimationUtil.I.WaitForAnimatorState(comAnimation, (string)currentParam[0], (int)currentParam[1], (float)currentParam[2]);
                        else
                            Debug.LogError("[AnimationItem] 目标对象上不存在 Animator 组件");
                        break;
                    case AnimCommandEnum.WaitForAnimatorComplete:
                        if (comAnimation != null)
                            await AnimationUtil.I.WaitForAnimatorComplete(comAnimation, (int)currentParam[0], (float)currentParam[1]);
                        else
                            Debug.LogError("[AnimationItem] 目标对象上不存在 Animator 组件");
                        break;
                    default:
                        Debug.LogError("未知的指令类型：" + currentComman);
                        break;
                }
            }
        }

    }

    enum AnimCommandEnum
    {
        Invoke, // 调用一段代码
        WaitTimes, // 等待一段时间（s）
        LinearMove, //直线运动
        BazerMove, // 贝塞尔曲线移动
        SetAnimatorTrigger, // 设置 Animator Trigger 参数
        SetAnimatorBool, // 设置 Animator Bool 参数
        SetAnimatorInt, // 设置 Animator Int 参数
        SetAnimatorFloat, // 设置 Animator Float 参数
        WaitForAnimatorState, // 等待 Animator 进入指定状态
        WaitForAnimatorComplete // 等待 Animator 当前动画播放完成
    }

}