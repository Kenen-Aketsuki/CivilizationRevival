
public abstract class BaseSingleton<T> where T : class, new()
{
    // 静态实例变量，初始为null
    private static T _instance;

    // 锁定对象，用于线程同步
    private static readonly object _lock = new object();

    /// <summary>
    /// 是否完成初始化，默认直接完成
    /// </summary>
    public virtual bool IsInited => true;

    // 私有构造函数，防止外部实例化
    protected BaseSingleton() { }

    /// <summary>
    /// 被动初始化方法，子类可重写
    /// 如需在Unity启动时自动初始化，可在子类中添加：
    /// [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad )]
    /// public static void AutoInit() { _ = I; }
    /// </summary>
    protected virtual void Init() { }

    // 公共静态方法，用于获取实例
    public static T I
    {
        get
        {
            // 第一次检查，避免不必要的锁定
            if (_instance == null)
            {
                lock (_lock)
                {
                    // 第二次检查，确保在等待锁的时候没有其他线程创建实例
                    if (_instance == null)
                    {
                        _instance = new T();
                        (_instance as BaseSingleton<T>).Init();
                    }
                }
            }
            return _instance;
        }
    }
}

