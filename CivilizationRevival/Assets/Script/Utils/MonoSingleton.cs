using UnityEngine;
using System;

/// <summary>
/// 基于MonoBehaviour的线程安全单例基类
/// 避免内存泄漏，支持DontDestroyOnLoad
/// </summary>
/// <typeparam name="T">继承自MonoSingleton的类</typeparam>
public abstract class MonoSingleton<T> : MonoBehaviour where T : MonoSingleton<T>
{
    // 静态实例变量，初始为null
    private static T _instance;
    
    // 锁定对象，用于线程同步
    private static readonly object _lock = new object();
    
    // 标记是否正在销毁，防止重复销毁
    private static bool _isDestroyed = false;
    
    // 标记是否正在初始化，防止重复初始化
    private static bool _isInitializing = false;

    /// <summary>
    /// 获取单例实例
    /// 线程安全，支持懒加载
    /// </summary>
    public static T I
    {
        get
        {
            // 如果已经销毁，返回null
            if (_isDestroyed)
            {
                Debug.LogWarning($"[MonoSingleton] {typeof(T).Name} 实例已被销毁，无法获取");
                return null;
            }

            // 第一次检查，避免不必要的锁定
            if (_instance == null)
            {
                lock (_lock)
                {
                    // 第二次检查，确保在等待锁的时候没有其他线程创建实例
                    if (_instance == null && !_isDestroyed)
                    {
                        // 检查场景中是否已存在实例
                        _instance = FindObjectOfType<T>();
                        
                        if (_instance == null)
                        {
                            // 创建新的GameObject和组件
                            GameObject singletonObject = new GameObject($"[{typeof(T).Name}]");
                            _instance = singletonObject.AddComponent<T>();
                            
                            // 设置为不销毁，避免场景切换时丢失
                            DontDestroyOnLoad(singletonObject);
                            
                            Debug.Log($"[MonoSingleton] 创建新的 {typeof(T).Name} 实例");
                        }
                        else
                        {
                            // 如果找到现有实例，也设置为不销毁
                            DontDestroyOnLoad(_instance.gameObject);
                            Debug.Log($"[MonoSingleton] 使用现有的 {typeof(T).Name} 实例");
                        }
                        
                        // 标记正在初始化
                        _isInitializing = true;
                        
                        // 调用初始化方法
                        _instance.Initialize();
                        
                        // 初始化完成
                        _isInitializing = false;
                    }
                }
            }
            
            return _instance;
        }
    }

    /// <summary>
    /// 检查单例是否存在
    /// </summary>
    public static bool HasInstance => _instance != null && !_isDestroyed;

    /// <summary>
    /// 初始化方法，子类可重写
    /// </summary>
    protected virtual void Initialize()
    {
        // 子类可重写此方法进行初始化
    }

    /// <summary>
    /// 销毁单例实例
    /// </summary>
    public static void DestroyInstance()
    {
        if (_instance != null)
        {
            lock (_lock)
            {
                if (_instance != null)
                {
                    _isDestroyed = true;
                    Destroy(_instance.gameObject);
                    _instance = null;
                    Debug.Log($"[MonoSingleton] 销毁 {typeof(T).Name} 实例");
                }
            }
        }
    }

    /// <summary>
    /// Unity Awake方法
    /// 确保只有一个实例存在
    /// </summary>
    protected virtual void Awake()
    {
        // 如果已经有实例且不是当前对象，销毁当前对象
        if (_instance != null && _instance != this)
        {
            Debug.LogWarning($"[MonoSingleton] 检测到重复的 {typeof(T).Name} 实例，销毁当前对象");
            Destroy(gameObject);
            return;
        }
        
        // 如果当前是第一个实例，设置为单例
        if (_instance == null)
        {
            _instance = this as T;
            DontDestroyOnLoad(gameObject);
            
            // 如果不在初始化过程中，调用初始化
            if (!_isInitializing)
            {
                Initialize();
            }
        }
    }

    /// <summary>
    /// Unity OnDestroy方法
    /// 清理静态引用，防止内存泄漏
    /// </summary>
    protected virtual void OnDestroy()
    {
        if (_instance == this)
        {
            _isDestroyed = true;
            _instance = null;
            Debug.Log($"[MonoSingleton] {typeof(T).Name} 实例被销毁");
        }
    }

    /// <summary>
    /// Unity OnApplicationQuit方法
    /// 应用退出时清理
    /// </summary>
    protected virtual void OnApplicationQuit()
    {
        _isDestroyed = true;
        _instance = null;
    }

    /// <summary>
    /// 重置单例状态（主要用于测试）
    /// </summary>
    public static void ResetInstance()
    {
        lock (_lock)
        {
            _isDestroyed = false;
            _isInitializing = false;
            _instance = null;
        }
    }
}
