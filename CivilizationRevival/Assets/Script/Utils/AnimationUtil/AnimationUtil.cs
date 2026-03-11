using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Managers
{
    /// <summary>
    /// 动画控制器
    /// </summary>
    internal class AnimationUtil : BaseSingleton<AnimationUtil>
    {
        /*
         * 预计支持：
         * 简单运动：直线运动（缓动）、曲线运动（贝塞尔）
         * Unity自带Animtor组件
         * 
         * Spain动画或任何其他骨骼动画
         * 
         * 每次调用都会返回一个AnimationItem实例，这个实例可以调用自身成员函数来播放特定动画。
         * 
         * 看情况使用对象池
         */
        /// <summary>
        /// 移动目标到终点距离最小值，小于这个值则认为运动结束
        /// </summary>
        private readonly float MIN_TARGET_RANGE = 0.01f;

        /// <summary>
        /// 创建一个动画Item
        /// </summary>
        /// <param name="ani_target">动画对象，如果涉及状态机动画请保证这个对象上带有Animator组件</param>
        /// <returns></returns>
        public AnimationItem CreateAnimationItem(Transform ani_target)
        {
            return new AnimationItem(ani_target);
        }

        /// <summary>
        /// 匀速直线运动，用于异步任务
        /// </summary>
        /// <param name="aniTarget">动画对象</param>
        /// <param name="targetPos">运动的目的地</param>
        /// <param name="speed">移动速度（必须大于0）</param>
        /// <param name="controlDirection">是否控制朝向</param>
        /// <exception cref="ArgumentNullException">当 aniTarget 为 null 时抛出</exception>
        /// <exception cref="ArgumentException">当 speed 小于等于 0 时抛出</exception>
        /// <returns></returns>
        public async UniTask LinearMove(Transform aniTarget, Vector3 targetPos, float speed, bool controlDirection = false)
        {
            // 参数验证
            if (aniTarget == null)
            {
                throw new ArgumentNullException(nameof(aniTarget), "动画对象不能为空");
            }

            if (speed <= 0)
            {
                throw new ArgumentException("移动速度必须大于0", nameof(speed));
            }

            Vector3 currentPos = aniTarget.position;
            while (Vector3.Distance(currentPos, targetPos) > MIN_TARGET_RANGE)
            {
                currentPos = Vector3.MoveTowards(currentPos, targetPos, speed * Time.deltaTime);
                aniTarget.position = currentPos;

                if (controlDirection)
                {
                    // 计算移动方向（从当前位置指向目标位置）
                    Vector3 moveDirection = (targetPos - currentPos).normalized;
                    if (moveDirection != Vector3.zero)
                    {
                        SetAnimTargetFacing(aniTarget, moveDirection);
                    }
                }

                await UniTask.Yield();
            }
            aniTarget.position = targetPos;
            Debug.Log("线性移动完成");
        }

        /// <summary>
        /// 贝塞尔曲线移动
        /// </summary>
        /// <param name="aniTarget">动画对象</param>
        /// <param name="controlPoints">控制点集合（必须包含4个点：起点、两个中间控制点、终点）</param>
        /// <param name="duration">移动用时（秒，必须大于0）</param>
        /// <param name="controlDirection">是否控制朝向</param>
        /// <exception cref="ArgumentNullException">当 aniTarget 或 controlPoints 为 null 时抛出</exception>
        /// <exception cref="ArgumentException">当 controlPoints 数量不等于4或 duration 小于等于0时抛出</exception>
        /// <returns></returns>
        public async UniTask BazerMove(Transform aniTarget, List<Vector3> controlPoints, float duration, bool controlDirection = false)
        {
            // 参数验证
            if (aniTarget == null)
            {
                throw new ArgumentNullException(nameof(aniTarget), "动画对象不能为空");
            }

            if (controlPoints == null)
            {
                throw new ArgumentNullException(nameof(controlPoints), "控制点集合不能为空");
            }

            if (controlPoints.Count != 4)
            {
                throw new ArgumentException($"贝塞尔曲线需要4个控制点，当前提供 {controlPoints.Count} 个", nameof(controlPoints));
            }

            if (duration <= 0)
            {
                throw new ArgumentException("移动用时必须大于0", nameof(duration));
            }

            float passedTime = 0;

            while (passedTime < duration)
            {
                passedTime += Time.deltaTime;
                float currentRate = Mathf.Clamp01(passedTime / duration);

                //计算当前位置并赋值
                Vector3 currentPos = BazerUtil.I.GetBazerPoint(controlPoints, currentRate);
                aniTarget.position = currentPos;

                if (controlDirection)
                {
                    //计算当前位置切线方向
                    Vector3 facingDir = BazerUtil.I.GetCubicBezierTangent(controlPoints, currentRate);
                    SetAnimTargetFacing(aniTarget, facingDir);
                }

                await UniTask.Yield();
            }

            // 确保最终位置精确
            aniTarget.position = controlPoints[3];
        }

        /// <summary>
        /// 设置动画对象朝向
        /// </summary>
        /// <param name="aniTarget">动画对象</param>
        /// <param name="facingDirection">朝向方向向量（会被归一化）</param>
        /// <exception cref="ArgumentNullException">当 aniTarget 为 null 时抛出</exception>
        private void SetAnimTargetFacing(Transform aniTarget, Vector3 facingDirection)
        {
            if (aniTarget == null)
            {
                throw new ArgumentNullException(nameof(aniTarget), "动画对象不能为空");
            }

            if (facingDirection == Vector3.zero)
            {
                // 如果方向向量为零，不进行旋转
                return;
            }

            aniTarget.up = facingDirection.normalized;
        }

        #region Animator 控制方法

        /// <summary>
        /// 设置 Animator 的 Trigger 参数
        /// </summary>
        /// <param name="animator">Animator 组件</param>
        /// <param name="parameterName">参数名称</param>
        /// <exception cref="ArgumentNullException">当 animator 为 null 时抛出</exception>
        /// <exception cref="ArgumentException">当参数名称为空或参数不存在时抛出</exception>
        public void SetAnimatorTrigger(Animator animator, string parameterName)
        {
            if (animator == null)
            {
                throw new ArgumentNullException(nameof(animator), "Animator 组件不能为空");
            }

            if (string.IsNullOrEmpty(parameterName))
            {
                throw new ArgumentException("参数名称不能为空", nameof(parameterName));
            }

            if (!animator.parameters.Any(p => p.name == parameterName && p.type == AnimatorControllerParameterType.Trigger))
            {
                Debug.LogWarning($"[AnimationUtil] Animator 中不存在名为 '{parameterName}' 的 Trigger 参数");
                return;
            }

            animator.SetTrigger(parameterName);
        }

        /// <summary>
        /// 设置 Animator 的 Bool 参数
        /// </summary>
        /// <param name="animator">Animator 组件</param>
        /// <param name="parameterName">参数名称</param>
        /// <param name="value">参数值</param>
        /// <exception cref="ArgumentNullException">当 animator 为 null 时抛出</exception>
        /// <exception cref="ArgumentException">当参数名称为空或参数不存在时抛出</exception>
        public void SetAnimatorBool(Animator animator, string parameterName, bool value)
        {
            if (animator == null)
            {
                throw new ArgumentNullException(nameof(animator), "Animator 组件不能为空");
            }

            if (string.IsNullOrEmpty(parameterName))
            {
                throw new ArgumentException("参数名称不能为空", nameof(parameterName));
            }

            if (!animator.parameters.Any(p => p.name == parameterName && p.type == AnimatorControllerParameterType.Bool))
            {
                Debug.LogWarning($"[AnimationUtil] Animator 中不存在名为 '{parameterName}' 的 Bool 参数");
                return;
            }

            animator.SetBool(parameterName, value);
        }

        /// <summary>
        /// 设置 Animator 的 Int 参数
        /// </summary>
        /// <param name="animator">Animator 组件</param>
        /// <param name="parameterName">参数名称</param>
        /// <param name="value">参数值</param>
        /// <exception cref="ArgumentNullException">当 animator 为 null 时抛出</exception>
        /// <exception cref="ArgumentException">当参数名称为空或参数不存在时抛出</exception>
        public void SetAnimatorInt(Animator animator, string parameterName, int value)
        {
            if (animator == null)
            {
                throw new ArgumentNullException(nameof(animator), "Animator 组件不能为空");
            }

            if (string.IsNullOrEmpty(parameterName))
            {
                throw new ArgumentException("参数名称不能为空", nameof(parameterName));
            }

            if (!animator.parameters.Any(p => p.name == parameterName && p.type == AnimatorControllerParameterType.Int))
            {
                Debug.LogWarning($"[AnimationUtil] Animator 中不存在名为 '{parameterName}' 的 Int 参数");
                return;
            }

            animator.SetInteger(parameterName, value);
        }

        /// <summary>
        /// 设置 Animator 的 Float 参数
        /// </summary>
        /// <param name="animator">Animator 组件</param>
        /// <param name="parameterName">参数名称</param>
        /// <param name="value">参数值</param>
        /// <exception cref="ArgumentNullException">当 animator 为 null 时抛出</exception>
        /// <exception cref="ArgumentException">当参数名称为空或参数不存在时抛出</exception>
        public void SetAnimatorFloat(Animator animator, string parameterName, float value)
        {
            if (animator == null)
            {
                throw new ArgumentNullException(nameof(animator), "Animator 组件不能为空");
            }

            if (string.IsNullOrEmpty(parameterName))
            {
                throw new ArgumentException("参数名称不能为空", nameof(parameterName));
            }

            if (!animator.parameters.Any(p => p.name == parameterName && p.type == AnimatorControllerParameterType.Float))
            {
                Debug.LogWarning($"[AnimationUtil] Animator 中不存在名为 '{parameterName}' 的 Float 参数");
                return;
            }

            animator.SetFloat(parameterName, value);
        }

        /// <summary>
        /// 等待 Animator 进入指定状态
        /// </summary>
        /// <param name="animator">Animator 组件</param>
        /// <param name="stateName">状态名称</param>
        /// <param name="layerIndex">层级索引，默认为 0</param>
        /// <param name="timeout">超时时间（秒），默认为 5 秒</param>
        /// <exception cref="ArgumentNullException">当 animator 为 null 时抛出</exception>
        /// <exception cref="ArgumentException">当状态名称为空时抛出</exception>
        /// <returns>如果成功进入状态返回 true，超时返回 false</returns>
        public async UniTask<bool> WaitForAnimatorState(Animator animator, string stateName, int layerIndex = 0, float timeout = 5f)
        {
            if (animator == null)
            {
                throw new ArgumentNullException(nameof(animator), "Animator 组件不能为空");
            }

            if (string.IsNullOrEmpty(stateName))
            {
                throw new ArgumentException("状态名称不能为空", nameof(stateName));
            }

            float elapsedTime = 0f;
            while (elapsedTime < timeout)
            {
                AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(layerIndex);
                if (stateInfo.IsName(stateName))
                {
                    return true;
                }

                elapsedTime += Time.deltaTime;
                await UniTask.Yield();
            }

            Debug.LogWarning($"[AnimationUtil] 等待 Animator 状态 '{stateName}' 超时");
            return false;
        }

        /// <summary>
        /// 等待 Animator 当前动画播放完成
        /// </summary>
        /// <param name="animator">Animator 组件</param>
        /// <param name="layerIndex">层级索引，默认为 0</param>
        /// <param name="normalizedTime">归一化时间阈值，默认为 1.0（完全播放完成）</param>
        /// <exception cref="ArgumentNullException">当 animator 为 null 时抛出</exception>
        /// <returns></returns>
        public async UniTask WaitForAnimatorComplete(Animator animator, int layerIndex = 0, float normalizedTime = 1.0f)
        {
            if (animator == null)
            {
                throw new ArgumentNullException(nameof(animator), "Animator 组件不能为空");
            }

            while (true)
            {
                AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(layerIndex);
                if (stateInfo.normalizedTime >= normalizedTime)
                {
                    break;
                }

                await UniTask.Yield();
            }
        }

        #endregion
    }

}