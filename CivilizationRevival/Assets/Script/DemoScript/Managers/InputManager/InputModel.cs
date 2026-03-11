using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using System.Collections.Generic;
using System;
using Cysharp.Threading.Tasks;
using System.Reflection;
using System.Linq;
using Demo.XmlUtil;
using Unity.VisualScripting;

namespace Demo.Managers
{
    /// <summary>
    /// 输入系统的 Manager。继承 BaseModel 单纯为了统一管理生命周期。
    /// 提供键盘输入、鼠标输入、指针事件注册服务。
    /// </summary>
    public class InputManager : BaseModel<InputManager>
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void AutoInit() { I?.OnGameStart(); }

        protected override void OnRegisterAsyncInit()
        {
            base.OnRegisterAsyncInit();
            RegistModelAsyncInit(InitKeyboardInputAsync);
            RegistModelAsyncInit(InitMouseGlobalAsync);
        }

        /// <summary>
        /// 当前鼠标的世界坐标
        /// </summary>
        public Vector3 CurMouseWorldPosition => Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());

        #region 处理键盘输入

        /// <summary>
        /// Unity Input System 的键盘 Action 图，用于接收按键并触发已注册的静态方法
        /// </summary>
        private InputActionMap m_keyboardActionMap;

        /// <summary>
        /// 已注册的键盘处理器（Action 名 → 条目），由 InitKeyboardInputAsync 填充
        /// </summary>
        private readonly Dictionary<string, KeyBoardHandlerEntry> m_keyHandlers = new Dictionary<string, KeyBoardHandlerEntry>();

        /// <summary>
        /// 键位配置数据
        /// </summary>
        private KeyBoardBindData m_keyBoardBindData = null;

        /// <summary>
        /// 初始化键盘输入，从程序集中收集所有带 KeyBoardHandlerAttribute 的静态公有方法并注册
        /// </summary>
        private async UniTask InitKeyboardInputAsync()
        {
            await UniTask.SwitchToThreadPool();
            var assembly = typeof(InputManager).Assembly;
            var handlerMethods = assembly.GetTypes()
                .SelectMany(t => t.GetMethods(BindingFlags.Static | BindingFlags.Public))
                .Where(m => m.GetCustomAttribute<KeyBoardHandlerAttribute>() != null)
                .ToList();

            foreach (var method in handlerMethods)
            {
                var attr = method.GetCustomAttribute<KeyBoardHandlerAttribute>();
                if (attr == null || string.IsNullOrEmpty(attr.ActionName)) continue;
                m_keyHandlers.Add(attr.ActionName, new KeyBoardHandlerEntry
                {
                    ActionName = attr.ActionName,
                    DefaultKeyCode = attr.DefaultKeyCode,
                    ActionType = attr.ActionType,
                    Method = method
                });
            }

            await ReadKeyBoardBindDataAsync();

            // 更新键位配置，适配当前所有可用键位
            UpdateKeyBoardBindData();

            await UniTask.SwitchToMainThread();

            // 将其注册到 Unity Input System 中
            lock (m_keyHandlers)
            {
                m_keyboardActionMap?.Dispose();
                m_keyboardActionMap = new InputActionMap("Keyboard");

                foreach (var entryKvp in m_keyHandlers)
                {
                    if (!m_keyBoardBindData.Bindings.TryGetValue(entryKvp.Key, out var keyCode))
                    {
                        keyCode = entryKvp.Value.DefaultKeyCode;
                    }

                    string path = KeyCodeToInputSystemPath(keyCode);
                    if (string.IsNullOrEmpty(path)) continue;
                    var action = m_keyboardActionMap.AddAction(entryKvp.Key, entryKvp.Value.ActionType, path);
                    if (entryKvp.Value.Method != null)
                    {
                        void InvokeHandler(InputAction.CallbackContext ctx)
                        {
                            try { entryKvp.Value.Method.Invoke(null, new object[] { ctx }); }
                            catch (Exception ex) { Debug.LogException(ex); }
                        }
                        action.performed += InvokeHandler;   // 按下
                        action.canceled += InvokeHandler;    // 弹起
                    }
                }

                m_keyboardActionMap.Enable();
            }
        }

        /// <summary>
        /// 将 KeyCode 转为 Input System 键盘绑定路径，如 &lt;Keyboard&gt;/space
        /// </summary>
        private string KeyCodeToInputSystemPath(KeyCode keyCode)
        {
            if (keyCode == KeyCode.None) return null;
            string name = keyCode.ToString();
            if (string.IsNullOrEmpty(name)) return null;
            // 数字行（主键盘）、小键盘与 Input System 命名区分
            switch (keyCode)
            {
                case KeyCode.Return: name = "enter"; break;
                case KeyCode.KeypadEnter: name = "numpadEnter"; break;
                // 主键盘数字行
                case KeyCode.Alpha0: name = "digit0"; break;
                case KeyCode.Alpha1: name = "digit1"; break;
                case KeyCode.Alpha2: name = "digit2"; break;
                case KeyCode.Alpha3: name = "digit3"; break;
                case KeyCode.Alpha4: name = "digit4"; break;
                case KeyCode.Alpha5: name = "digit5"; break;
                case KeyCode.Alpha6: name = "digit6"; break;
                case KeyCode.Alpha7: name = "digit7"; break;
                case KeyCode.Alpha8: name = "digit8"; break;
                case KeyCode.Alpha9: name = "digit9"; break;

                // 小键盘数字
                case KeyCode.Keypad0: name = "numpad0"; break;
                case KeyCode.Keypad1: name = "numpad1"; break;
                case KeyCode.Keypad2: name = "numpad2"; break;
                case KeyCode.Keypad3: name = "numpad3"; break;
                case KeyCode.Keypad4: name = "numpad4"; break;
                case KeyCode.Keypad5: name = "numpad5"; break;
                case KeyCode.Keypad6: name = "numpad6"; break;
                case KeyCode.Keypad7: name = "numpad7"; break;
                case KeyCode.Keypad8: name = "numpad8"; break;
                case KeyCode.Keypad9: name = "numpad9"; break;
                case KeyCode.KeypadPeriod: name = "numpadPeriod"; break;
                case KeyCode.KeypadDivide: name = "numpadDivide"; break;
                case KeyCode.KeypadMultiply: name = "numpadMultiply"; break;
                case KeyCode.KeypadMinus: name = "numpadMinus"; break;
                case KeyCode.KeypadPlus: name = "numpadPlus"; break;

                // 左右修饰键：Input System 控件名为 camelCase，需显式映射
                case KeyCode.LeftShift: name = "leftShift"; break;
                case KeyCode.RightShift: name = "rightShift"; break;
                case KeyCode.LeftControl: name = "leftCtrl"; break;
                case KeyCode.RightControl: name = "rightCtrl"; break;
                case KeyCode.LeftAlt: name = "leftAlt"; break;
                case KeyCode.RightAlt: name = "rightAlt"; break;
                default:
                    if (name.Length == 1) name = name.ToLowerInvariant();
                    else if (name.StartsWith("Alpha")) name = name.Substring(5).ToLowerInvariant();
                    else name = name.ToLowerInvariant();
                    break;
            }
            return $"<Keyboard>/{name}";
        }

        /// <summary>
        /// 重新绑定键盘键位
        /// </summary>
        /// <param name="actionName">事件名</param>
        /// <param name="keyCode">新的键位</param>
        public void RebindKey(string actionName, KeyCode keyCode)
        {
            // 更新 m_keyboardActionMap 中的键位绑定
            var action = m_keyboardActionMap.FindAction(actionName);
            if (action == null) return;
            action.ApplyBindingOverride(keyCode.ToString());

            // 更新键位配置数据并保存
            m_keyBoardBindData.Bindings[actionName] = keyCode;
        }
        #endregion

        #region 读取和保存键位配置
        /// <summary>
        /// 从 GameOption 目录读取键位配置到内存（key_binding.xml）
        /// </summary>
        private async UniTask ReadKeyBoardBindDataAsync()
        {
            var data = await GameOptionDataModel.I.ReadGameOptionAt<KeyBoardBindData>();
            m_keyBoardBindData = data ?? null;
        }

        /// <summary>
        /// 更新键位配置数据
        /// </summary>
        private void UpdateKeyBoardBindData()
        {
            if (m_keyBoardBindData == null)
                m_keyBoardBindData = new KeyBoardBindData { Bindings = new XmlDictionary<string, KeyCode>() };

            var bindingDic = m_keyBoardBindData.Bindings;

            // 1. 更新或添加所有当前存在的键为默认值
            foreach (var kvp in m_keyHandlers)
            {
                if (bindingDic.ContainsKey(kvp.Key)) continue;
                bindingDic[kvp.Key] = kvp.Value.DefaultKeyCode;
            }

            // 2. 删除在 bindingDic 中存在但不在 m_keyHandlers 中的键
            var keysToRemove = new List<string>();
            foreach (var key in bindingDic.Keys)
            {
                if (!m_keyHandlers.ContainsKey(key))
                    keysToRemove.Add(key);
            }

            foreach (var key in keysToRemove)
            {
                bindingDic.Remove(key);
            }
        }

        /// <summary>
        /// 将当前键位配置写入 GameOption 目录（key_binding.xml）
        /// </summary>
        public async UniTask SaveKeyBoardBindDataAsync()
        {
            if (m_keyBoardBindData.Bindings == null)
                m_keyBoardBindData.Bindings = new XmlDictionary<string, KeyCode>();
            await GameOptionDataModel.I.SaveGameOptionAt(m_keyBoardBindData);
        }

        #endregion

        #region 全局鼠标栈（滚轮 + 移动，动态注册，栈顶优先，不持久化）
        /// <summary>
        /// 全局滚轮栈：栈顶接收事件，Pop 后自动交给下一层。不依赖 Raycaster，不持久化。
        /// </summary>
        private readonly Stack<Action<Vector2>> m_globalScrollStack = new Stack<Action<Vector2>>();

        /// <summary>
        /// 全局鼠标移动栈：栈顶接收 delta。不依赖 Raycaster，不持久化。
        /// </summary>
        private readonly Stack<Action<Vector2>> m_globalMoveStack = new Stack<Action<Vector2>>();

        /// <summary>
        /// 全局鼠标 Action 图（滚轮 + 移动），保持引用以免被 GC
        /// </summary>
        private InputActionMap m_mouseGlobalMap;

        private InputAction m_globalScrollAction;
        private InputAction m_globalMoveAction;

        /// <summary>
        /// RaycastAll 结果缓存，避免每帧 new List
        /// </summary>
        private readonly List<RaycastResult> m_raycastResultCache = new List<RaycastResult>();

        /// <summary>
        /// 初始化全局鼠标输入（滚轮 + 移动），使用 &lt;Mouse&gt;/scroll 与 &lt;Mouse&gt;/delta，不依赖 Raycaster
        /// </summary>
        private async UniTask InitMouseGlobalAsync()
        {
            await UniTask.SwitchToMainThread();
            m_mouseGlobalMap = new InputActionMap("MouseGlobal");
            m_globalScrollAction = m_mouseGlobalMap.AddAction("Scroll", InputActionType.Value, "<Mouse>/scroll");
            m_globalScrollAction.performed += OnGlobalScrollPerformed;
            m_globalMoveAction = m_mouseGlobalMap.AddAction("Move", InputActionType.Value, "<Mouse>/delta");
            m_globalMoveAction.performed += OnGlobalMovePerformed;
            m_mouseGlobalMap.Enable();
        }

        /// <summary>
        /// 全局滚轮事件：用 UniTask 延迟到本帧 LastPostLateUpdate 后再查 IsPointerOverGameObject（此时为本帧 UI 状态），仅非 UI 上才派发
        /// </summary>
        private void OnGlobalScrollPerformed(InputAction.CallbackContext ctx)
        {
            Vector2 delta = ctx.ReadValue<Vector2>();
            Action<Vector2> top;
            lock (m_globalScrollStack)
            {
                if (m_globalScrollStack.Count == 0) return;
                top = m_globalScrollStack.Peek();
            }
            DelayToLastPostLateUpdateAsync(delta, top).Forget();
        }

        /// <summary>
        /// 全局鼠标移动事件：延迟派发，仅非 UI 上才调用
        /// </summary>
        private void OnGlobalMovePerformed(InputAction.CallbackContext ctx)
        {
            Vector2 delta = ctx.ReadValue<Vector2>();
            Action<Vector2> top;
            lock (m_globalMoveStack)
            {
                if (m_globalMoveStack.Count == 0) return;
                top = m_globalMoveStack.Peek();
            }
            DelayToLastPostLateUpdateAsync(delta, top).Forget();
        }

        /// <summary>
        /// 延迟到本帧 LastPostLateUpdate 后查询“是否在 UGUI 上”（避免在 Input 回调中查得到上一帧），仅当指针不在 UGUI 上时派发。
        /// 使用“顶层命中是否为 GraphicRaycaster”区分 UGUI，不包含仅被 PhysicsRaycaster 命中的非 UI 物体。
        /// </summary>
        private async UniTask DelayToLastPostLateUpdateAsync(Vector2 delta, Action<Vector2> handler)
        {
            await UniTask.Yield(PlayerLoopTiming.LastPostLateUpdate);
            if (IsPointerOverUGUIOnly()) return;
            try { handler?.Invoke(delta); }
            catch (Exception ex) { Debug.LogException(ex); }
        }

        /// <summary>
        /// 当前指针是否仅在 UGUI 上（顶层命中来自 GraphicRaycaster）。与 IsPointerOverGameObject 不同，不包含仅被 Physics/Physics2D Raycaster 命中的物体。
        /// </summary>
        private bool IsPointerOverUGUIOnly()
        {
            var es = EventSystem.current;
            if (es == null) return false;

            Vector2 screenPos = Mouse.current != null ? Mouse.current.position.ReadValue() : (Vector2)Input.mousePosition;
            var eventData = new PointerEventData(es) { position = screenPos };
            m_raycastResultCache.Clear();
            es.RaycastAll(eventData, m_raycastResultCache);

            if (m_raycastResultCache.Count == 0) return false;

            var first = m_raycastResultCache[0];
            if (first.module is not GraphicRaycaster) return false;

            var canvas = first.gameObject.GetComponentInParent<Canvas>();
            return canvas != null && canvas.sortingLayerName == "UI";
        }

        /// <summary>
        /// 将滚轮处理者压栈，之后滚轮事件只发给栈顶；Pop 后自动发给新的栈顶
        /// </summary>
        public void PushGlobalScroll(Action<Vector2> handler)
        {
            if (handler == null) return;
            lock (m_globalScrollStack) m_globalScrollStack.Push(handler);
        }

        /// <summary>
        /// 将滚轮处理者出栈，之后事件自动交给下一层
        /// </summary>
        public void PopGlobalScroll(Action<Vector2> handler)
        {
            if (handler == null) return;
            lock (m_globalScrollStack)
            {
                if (!m_globalScrollStack.TryPeek(out var top))
                    return;

                if (top != handler)
                {
                    Debug.LogError("[InputManager] 滚轮处理者出栈失败，handler 不匹配");
                    return;
                }

                m_globalScrollStack.Pop();
            }
        }

        /// <summary>
        /// 将鼠标移动处理者压栈，之后 delta 只发给栈顶；Pop 后自动发给新的栈顶
        /// </summary>
        public void PushGlobalMouseMove(Action<Vector2> handler)
        {
            if (handler == null) return;
            lock (m_globalMoveStack) m_globalMoveStack.Push(handler);
        }
        #endregion

        #region 注册指针事件 (UGUI 与 非UGUI 通用，依赖射线检测）
        /// <summary>
        /// 注册鼠标点击事件
        /// </summary>
        /// <param name="go">目标 GameObject</param>
        /// <param name="handler">事件处理函数</param>
        /// <param name="button">鼠标按键类型，默认为左键</param>
        /// <param name="hitContext">命中区域过滤：仅UGUI / 仅非UGUI / 任意，默认任意</param>
        public void RegisterPointerClick(GameObject go, Action<PointerEventData.InputButton> handler, PointerEventData.InputButton button = PointerEventData.InputButton.Left, PointerHitContext hitContext = PointerHitContext.UGUIOnly)
        {
            var pointerHandler = GetOrAddHandler(go);
            pointerHandler?.RegisterPointerClick(handler, button, hitContext);
        }

        /// <summary>
        /// 注册鼠标按下事件
        /// </summary>
        /// <param name="go">目标 GameObject</param>
        /// <param name="handler">事件处理函数</param>
        /// <param name="button">鼠标按键类型，默认为左键</param>
        /// <param name="hitContext">命中区域过滤：仅UGUI / 仅非UGUI / 任意，默认任意</param>
        public void RegisterPointerDown(GameObject go, Action<PointerEventData.InputButton> handler, PointerEventData.InputButton button = PointerEventData.InputButton.Left, PointerHitContext hitContext = PointerHitContext.UGUIOnly)
        {
            var pointerHandler = GetOrAddHandler(go);
            pointerHandler?.RegisterPointerDown(handler, button, hitContext);
        }

        /// <summary>
        /// 注册鼠标弹起事件
        /// </summary>
        /// <param name="go">目标 GameObject</param>
        /// <param name="handler">事件处理函数</param>
        /// <param name="button">鼠标按键类型，默认为左键</param>
        /// <param name="hitContext">命中区域过滤：仅UGUI / 仅非UGUI / 任意，默认任意</param>
        public void RegisterPointerUp(GameObject go, Action<PointerEventData.InputButton> handler, PointerEventData.InputButton button = PointerEventData.InputButton.Left, PointerHitContext hitContext = PointerHitContext.UGUIOnly)
        {
            var pointerHandler = GetOrAddHandler(go);
            pointerHandler?.RegisterPointerUp(handler, button, hitContext);
        }

        /// <summary>
        /// 注册鼠标离开事件
        /// </summary>
        /// <param name="go">目标 GameObject</param>
        /// <param name="handler">事件处理函数</param>
        /// <param name="hitContext">命中区域过滤：仅UGUI / 仅非UGUI / 任意，默认任意</param>
        public void RegisterPointerExit(GameObject go, Action handler, PointerHitContext hitContext = PointerHitContext.UGUIOnly)
        {
            var pointerHandler = GetOrAddHandler(go);
            pointerHandler?.RegisterPointerExit(handler, hitContext);
        }


        /// <summary>
        /// 获取或添加 PointerInputHandler 组件
        /// </summary>
        /// <param name="go">目标 GameObject</param>
        /// <returns>PointerInputHandler 组件实例</returns>
        private PointerInputHandler GetOrAddHandler(GameObject go)
        {
            if (go == null)
            {
                Debug.LogError("[InputManager] GameObject 不能为 null");
                return null;
            }

            // 检查是否已有组件
            PointerInputHandler handler = go.GetComponent<PointerInputHandler>();
            if (handler == null)
            {
                // 如果没有，则添加组件
                handler = go.AddComponent<PointerInputHandler>();
            }

            return handler;
        }
        #endregion

        #region 工具方法

        /// <summary>当前命中是否来自 UGUI（GraphicRaycaster）</summary>
        public bool IsUGUIHit(PointerEventData eventData) => eventData?.pointerCurrentRaycast.module is GraphicRaycaster;

        /// <summary>是否应触发：根据注册的 context 与当前是否 UGUI 命中判断</summary>
        public bool Matches(PointerHitContext context, bool isUGUIHit)
        {
            switch (context)
            {
                case PointerHitContext.UGUIOnly: return isUGUIHit;
                case PointerHitContext.NonUGUIOnly: return !isUGUIHit;
                default: return false;
            }
        }

        #endregion
    }

    /// <summary>
    /// 键盘处理器项：Action 名、默认键位、触发类型与静态方法
    /// </summary>
    internal struct KeyBoardHandlerEntry
    {
        public string ActionName;
        public KeyCode DefaultKeyCode;
        public InputActionType ActionType;
        public MethodInfo Method;
    }

    /// <summary>
    /// 指针命中的区域类型过滤：用于区分事件来自 UGUI 还是非 UGUI（如 PhysicsRaycaster 命中）。
    /// </summary>
    public enum PointerHitContext
    {
        /// <summary>仅当命中来自 UGUI（GraphicRaycaster）时触发</summary>
        UGUIOnly,
        /// <summary>仅当命中来自非 UGUI（如 PhysicsRaycaster）时触发</summary>
        NonUGUIOnly
    }
}
