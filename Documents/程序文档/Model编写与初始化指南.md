# Model 编写与初始化指南

## 概述

Model 是游戏系统的数据管理层，负责管理业务逻辑和数据状态。所有 Model 都继承自 `BaseModel<T>`，采用单例模式，并在游戏启动时自动初始化。

## 目录

- [创建新的 Model](#创建新的-model)
- [初始化流程](#初始化流程)
- [生命周期方法](#生命周期方法)
- [配置注册](#配置注册)
- [完整示例](#完整示例)
- [注意事项](#注意事项)

---

## 创建新的 Model

### 1. 基本结构

创建一个新的 Model 需要以下步骤：

```csharp
using Demo;
using UnityEngine;

namespace Demo.YourNamespace
{
    /// <summary>
    /// 你的系统 Model
    /// </summary>
    public class YourModel : BaseModel<YourModel>
    {
        // 必须：添加 AutoInit 方法
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void AutoInit() { I?.OnGameStart(); }

        // 可选：重写生命周期方法
        protected override void OnGameStart()
        {
            base.OnGameStart();
            // 在这里注册配置加载回调
        }

        protected override void OnConfigLoaded()
        {
            base.OnConfigLoaded();
            // 配置加载完成后执行的操作
        }

        protected override void OnEventRegiest()
        {
            // 注册事件监听
        }
    }
}
```

### 2. 为什么需要 AutoInit？

由于 `BaseModel<T>` 是泛型基类，Unity 的 `[RuntimeInitializeOnLoadMethod]` 特性在泛型类上的行为不符合预期。因此，**每个具体的 Model 类都必须添加自己的 `AutoInit()` 方法**，以确保 `OnGameStart()` 被正确调用。

---

## 初始化流程

Model 的初始化遵循以下流程：

```
游戏启动
  ↓
[RuntimeInitializeOnLoadMethod] 触发
  ↓
AutoInit() 被调用
  ↓
访问 I 属性 → 创建单例实例
  ↓
OnGameStart() 被调用
  ↓
注册配置加载回调到 GameStartTodoList
  ↓
（游戏加载流程开始）
  ↓
配置加载完成
  ↓
OnConfigLoaded() 被调用
  ↓
OnEventRegiest() 被调用
```

### 详细说明

1. **BeforeSceneLoad 阶段**
   - Unity 在场景加载前调用所有带有 `[RuntimeInitializeOnLoadMethod]` 的方法
   - `AutoInit()` 被调用，触发单例创建和 `OnGameStart()`

2. **OnGameStart() 阶段**
   - 在此阶段注册配置加载回调
   - **不要执行异步操作**，只进行注册
   - 可以访问其他单例（如 `GameStartTodoList.I`）

3. **配置加载阶段**
   - 由 `GameStartTodoList` 管理的状态机执行
   - 所有注册的配置按顺序异步加载

4. **配置加载完成后**
   - `OnConfigLoaded()` 被调用
   - `OnEventRegiest()` 被调用
   - 此时可以安全地使用配置数据

---

## 生命周期方法

### OnGameStart()

**调用时机**：游戏启动时，场景加载前

**用途**：
- 注册配置加载回调
- 注册 Model 异步初始化操作
- 执行同步的初始化操作

**限制**：
- ❌ 不要执行异步操作
- ❌ 不要访问可能尚未初始化的单例
- ✅ 可以注册到 `GameStartTodoList`

**示例**：
```csharp
protected override void OnGameStart()
{
    base.OnGameStart();
    
    // 注册配置加载
    GameStartTodoList.I.RegistCfgInit(YourConfigData.I.LoadAllData);
    
    // 注册 Model 异步初始化（如果需要）
    GameStartTodoList.I.RegistModelAsyncInit(async () =>
    {
        await SomeAsyncInitialization();
    });
}
```

### OnConfigLoaded()

**调用时机**：所有配置加载完成后

**用途**：
- 使用已加载的配置数据进行初始化
- 建立配置数据之间的关联
- 执行依赖配置数据的操作

**示例**：
```csharp
protected override void OnConfigLoaded()
{
    base.OnConfigLoaded();
    
    // 现在可以安全地使用配置数据
    var configs = YourConfigData.I.GetCfgList();
    foreach (var cfg in configs)
    {
        // 处理配置数据
    }
}
```

### OnEventRegiest()

**调用时机**：配置加载完成后，与 `OnConfigLoaded()` 一起调用

**用途**：
- 注册事件监听
- 建立事件响应机制

**示例**：
```csharp
protected override void OnEventRegiest()
{
    // 注册事件
    EventUtil.Register<SomeEvent>(OnSomeEvent);
}

private void OnSomeEvent(in SomeEventData data)
{
    // 处理事件
}
```

---

## 配置注册

### 注册配置加载

在 `OnGameStart()` 中注册配置加载回调：

```csharp
protected override void OnGameStart()
{
    base.OnGameStart();
    
    // 注册单个配置
    GameStartTodoList.I.RegistCfgInit(YourConfigData.I.LoadAllData);
    
    // 注册多个配置
    GameStartTodoList.I.RegistCfgInit(ConfigA.I.LoadAllData);
    GameStartTodoList.I.RegistCfgInit(ConfigB.I.LoadAllData);
    GameStartTodoList.I.RegistCfgInit(ConfigC.I.LoadAllData);
}
```

### 配置加载顺序

配置按照注册顺序依次加载。如果配置之间有依赖关系，请确保依赖的配置先注册。

---

## 完整示例

### 示例 1：简单的 Model

```csharp
using Demo;
using Cfg;
using UnityEngine;

namespace Demo.Example
{
    /// <summary>
    /// 示例 Model
    /// </summary>
    public class ExampleModel : BaseModel<ExampleModel>
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void AutoInit() { I?.OnGameStart(); }

        protected override void OnGameStart()
        {
            base.OnGameStart();
            // 注册配置加载
            GameStartTodoList.I.RegistCfgInit(ExampleConfig.I.LoadAllData);
        }

        protected override void OnConfigLoaded()
        {
            base.OnConfigLoaded();
            Debug.Log("配置加载完成，可以开始使用配置数据");
        }

        // 业务方法
        public void DoSomething()
        {
            var config = ExampleConfig.I.GetCfgByKey("someKey");
            // 使用配置数据
        }
    }
}
```

### 示例 2：带异步初始化的 Model

```csharp
using Demo;
using Cfg;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Demo.Example
{
    /// <summary>
    /// 带异步初始化的 Model
    /// </summary>
    public class AsyncExampleModel : BaseModel<AsyncExampleModel>
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void AutoInit() { I?.OnGameStart(); }

        protected override void OnGameStart()
        {
            base.OnGameStart();
            
            // 注册配置加载
            GameStartTodoList.I.RegistCfgInit(ExampleConfig.I.LoadAllData);
            
            // 注册异步初始化
            GameStartTodoList.I.RegistModelAsyncInit(async () =>
            {
                await LoadAdditionalData();
            });
        }

        private async UniTask LoadAdditionalData()
        {
            // 执行异步加载操作
            await UniTask.Delay(1000);
            Debug.Log("异步数据加载完成");
        }

        protected override void OnConfigLoaded()
        {
            base.OnConfigLoaded();
            Debug.Log("配置加载完成");
        }
    }
}
```

### 示例 3：参考实现

可以参考以下现有实现：
- `MapModel` - 地图系统 Model
- `PieceModel` - 棋子系统 Model
- `UserSaveDataModel` - 用户存档 Model

---

## 注意事项

### ⚠️ 重要提示

1. **必须添加 AutoInit 方法**
   - 由于泛型基类的限制，每个 Model 类都必须添加自己的 `AutoInit()` 方法
   - 忘记添加会导致 `OnGameStart()` 不被调用

2. **不要忘记调用 base.OnGameStart()**
   - 基类的 `OnGameStart()` 会注册生命周期回调
   - 如果不调用，`OnConfigLoaded()` 和 `OnEventRegiest()` 不会被调用

3. **OnGameStart() 中不要执行异步操作**
   - 异步操作应该注册到 `GameStartTodoList` 的 `RegistModelAsyncInit()`
   - 在 `OnGameStart()` 中执行异步操作会导致初始化顺序混乱

4. **配置访问时机**
   - 在 `OnConfigLoaded()` 之前，配置数据可能尚未加载
   - 使用配置前检查 `IsLoaded` 属性（如果可用）

5. **单例访问**
   - 在 `OnGameStart()` 中访问其他单例时要小心
   - 某些单例可能尚未初始化

### ✅ 最佳实践

1. **命名空间组织**
   - 将相关的 Model 放在同一个命名空间下
   - 例如：`Demo.Map`、`Demo.Piece`

2. **配置注册**
   - 在 `OnGameStart()` 中集中注册所有依赖的配置
   - 按照依赖顺序注册

3. **生命周期方法**
   - 只在需要时重写生命周期方法
   - 重写时记得调用 `base` 方法

4. **代码组织**
   - 使用 `#region` 组织相关功能
   - 添加清晰的 XML 注释

---

## 常见问题

### Q: 为什么我的 OnGameStart() 没有被调用？

A: 检查是否添加了 `AutoInit()` 方法，并且使用了正确的特性：
```csharp
[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
public static void AutoInit() { I?.OnGameStart(); }
```

### Q: 配置数据什么时候可以使用？

A: 在 `OnConfigLoaded()` 方法中，所有配置都已加载完成，可以安全使用。

### Q: 如何注册异步初始化？

A: 在 `OnGameStart()` 中使用 `RegistModelAsyncInit()`：
```csharp
GameStartTodoList.I.RegistModelAsyncInit(async () => {
    await YourAsyncMethod();
});
```

### Q: 可以在 OnGameStart() 中访问其他 Model 吗？

A: 可以，但要注意初始化顺序。建议只访问已经确定会先初始化的单例。

---

## 相关文档

- `BaseModel.cs` - Model 基类实现
- `GameStartTodoList.cs` - 游戏启动流程管理
- `BaseDataManager.cs` - 配置数据管理基类

---

**最后更新**：2024年

**维护者**：开发团队

