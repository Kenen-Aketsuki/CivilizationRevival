using UnityEngine;
using Demo.Managers;
using UnityEngine.InputSystem;

namespace Demo.Controllers
{
    /// <summary>
    /// 监听 WASD（或键位配置中的替代键）控制摄像机在水平面（XZ）移动，走 InputModel 键位配置。
    /// </summary>
    public class CameraCtr : MonoSingleton<CameraCtr>
    {
        private const string ACTION_MOVE_UP = "Demo.Camera.MoveUp";
        private const string ACTION_MOVE_DOWN = "Demo.Camera.MoveDown";
        private const string ACTION_MOVE_LEFT = "Demo.Camera.MoveLeft";
        private const string ACTION_MOVE_RIGHT = "Demo.Camera.MoveRight";
        private const string ACTION_MOVE_SPEED_UP = "Demo.Camera.MoveSpeedUp";

        /// <summary>
        /// 摄像机
        /// </summary>
        [SerializeField] private Camera m_camera;

        // 移动速度
        [SerializeField] private float m_moveSpeed = 10f;

        // 移动方向
        [SerializeField]
        private Vector3 m_moveDirection = Vector3.zero;
        public Vector3 MoveDirection { get { return m_moveDirection; } private set { m_moveDirection = value; } }

        [Tooltip("最小缩放")]
        [SerializeField] private float m_minOrthographicSize = 5f;

        [Tooltip("最大缩放")]
        [SerializeField] private float m_maxOrthographicSize = 10f;

        [Tooltip("基础缩放倍数")]
        [SerializeField] private float m_baseOrthographicSize = 1f;

        [Tooltip("标准滚动值，用于均衡不同鼠标设置的滚动距离")]
        [SerializeField] private float m_standardScrollValue = 120f;

        [Tooltip("标准摄像机缩放倍数，用于均衡镜头移动速度")]
        [SerializeField] private float m_standardCameraOrthographicSize = 10f;

        [Tooltip("加速移动倍率")]
        [SerializeField] private float m_speedUpMoveRate = 2f;


        // 是否加速移动
        [SerializeField] private bool m_isSpeedUpMove = false;
        // 移动锁
        [SerializeField] private bool m_moveLock = false;

        protected override void Initialize()
        {
            base.Initialize();
        }

        private void OnEnable()
        {
            if (InputManager.I != null)
            {
                InputManager.I.PushGlobalScroll(OnScroll);
            }
        }

        private void OnDisable()
        {
            if (InputManager.I != null)
            {
                InputManager.I.PopGlobalScroll(OnScroll);
            }
        }

        /// <summary>
        /// 设置移动锁
        /// </summary>
        /// <param name="isLock"></param>
        public void SetMoveLock(bool isLock)
        {
            m_moveLock = isLock;
        }

        protected void FixedUpdate()
        {
            if (m_moveLock) return;
            if (m_moveDirection == Vector3.zero) return;

            var timeDelta = Time.fixedDeltaTime;

            // 修正相机缩放带来的速度差异
            var camZoomSpeedFix = m_camera.orthographicSize / m_standardCameraOrthographicSize;
            // 加速移动倍率
            var speedUpMoveRate = m_isSpeedUpMove ? m_speedUpMoveRate : 1f;
            // 最终速度
            var finalSpeed = m_moveSpeed * camZoomSpeedFix * speedUpMoveRate;
            // 移动距离
            var moveDistance = finalSpeed * timeDelta;
            // 移动
            transform.Translate(m_moveDirection.normalized * moveDistance);
        }

        #region 键鼠事件响应

        private void OnScroll(Vector2 scrollDelta)
        {
            if (m_moveLock) return;
            // scrollDelta.y：上滚为正、下滚为负，可按需做缩放等
            float y = scrollDelta.y / m_standardScrollValue;
            if (Mathf.Approximately(y, 0f)) return;
            // 示例：此处可驱动摄像机缩放或其它逻辑

            var newSize = m_camera.orthographicSize + y * m_baseOrthographicSize;
            m_camera.orthographicSize = Mathf.Clamp(newSize, m_minOrthographicSize, m_maxOrthographicSize);
        }

        [KeyBoardHandler(ACTION_MOVE_UP, KeyCode.W)]
        public static void OnCameraMoveUp(InputAction.CallbackContext ctx)
        {
            ApplyMoveInput(Vector3.up, ctx.ReadValue<float>());
        }

        [KeyBoardHandler(ACTION_MOVE_DOWN, KeyCode.S)]
        public static void OnCameraMoveDown(InputAction.CallbackContext ctx)
        {
            ApplyMoveInput(Vector3.down, ctx.ReadValue<float>());
        }

        [KeyBoardHandler(ACTION_MOVE_LEFT, KeyCode.A)]
        public static void OnCameraMoveLeft(InputAction.CallbackContext ctx)
        {
            ApplyMoveInput(Vector3.left, ctx.ReadValue<float>());
        }

        [KeyBoardHandler(ACTION_MOVE_RIGHT, KeyCode.D)]
        public static void OnCameraMoveRight(InputAction.CallbackContext ctx)
        {
            ApplyMoveInput(Vector3.right, ctx.ReadValue<float>());
        }

        [KeyBoardHandler(ACTION_MOVE_SPEED_UP, KeyCode.LeftShift)]
        public static void OnCameraMoveSpeedUp(InputAction.CallbackContext ctx)
        {
            I.m_isSpeedUpMove = ctx.ReadValue<float>() > 0f;
        }

        /// <summary>
        /// 根据方向与按键输入值更新移动方向并归一化。value 为 1 时加上方向，为 0 时减去方向。
        /// </summary>
        private static void ApplyMoveInput(Vector3 direction, float inputValue)
        {
            // Debug.Log($"[CameraCtr] ApplyMoveInput 方向：{direction} | 输入值：{inputValue}");
            if (I == null) return;
            switch (inputValue)
            {
                case 1:
                    I.m_moveDirection += direction;
                    break;
                case 0:
                    I.m_moveDirection -= direction;
                    break;
            }
        }
        #endregion
    }
}
