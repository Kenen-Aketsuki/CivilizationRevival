# XML 序列化指南

## 概述

XML 序列化系统基于 C# 的 `System.Xml.Serialization.XmlSerializer`，提供了完整的序列化/反序列化功能，支持 Unity 特有类型和复杂数据结构。系统不仅用于游戏存档，还适用于游戏设置、配置数据等需要持久化存储的场景。

## 目录

- [核心组件](#核心组件)
- [数据类编写规范](#数据类编写规范)
- [Unity 类型处理](#unity-类型处理)
- [复杂类型处理](#复杂类型处理)
- [序列化特性](#序列化特性)
- [容错机制](#容错机制)
- [使用示例](#使用示例)
- [常见问题](#常见问题)

---

## 核心组件

### 1. XmlDataLoadUtil

**位置**：`Assets/Script/Utils/XmlUtils/XmlDataLoadUtil.cs`

**职责**：
- 提供异步的文件读写功能
- 实现容错反序列化（处理格式不匹配的情况）
- 处理序列化/反序列化异常

**主要方法**：

#### ReadDataFromFile<TData>

```csharp
public static async UniTask<TData> ReadDataFromFile<TData>(string filePath) 
    where TData : class, new()
```

**功能**：从文件读取并反序列化数据

**特性**：
- 异步操作，使用 `UniTask`
- 文件 I/O 在线程池中执行
- 容错反序列化：格式不匹配时返回使用默认值的实例
- 详细的错误日志

**返回值**：
- 成功：反序列化后的数据实例
- 失败：`null` 或使用默认值构造的实例

#### SaveDataToFile<TData>

```csharp
public static async UniTask<bool> SaveDataToFile<TData>(
    string filePath, 
    TData dataInstance
) where TData : class, new()
```

**功能**：序列化数据并保存到文件

**特性**：
- 异步操作，使用 `UniTask`
- 自动创建目录（如果不存在）
- 使用 UTF-8 编码
- 详细的错误日志

**返回值**：
- 成功：`true`
- 失败：`false`

#### Serialize<TData> / Deserialize<TData>

`XmlDataLoadUtil` 还提供了封装的序列化/反序列化方法，支持多种输入输出格式：

**序列化方法**：
- `Serialize<TData>(XmlWriter writer, TData dataInstance)`：序列化到 `XmlWriter`
- `Serialize<TData>(Stream stream, TData dataInstance)`：序列化到流
- `Serialize<TData>(TextWriter textWriter, TData dataInstance)`：序列化到文本写入器

**反序列化方法**：
- `Deserialize<TData>(XmlReader reader)`：从 `XmlReader` 反序列化
- `Deserialize<TData>(Stream stream)`：从流反序列化
- `Deserialize<TData>(TextReader textReader)`：从文本读取器反序列化

**特性**：
- 自动处理扩展类查找（通过 `[XmlBaseClass]` 特性）
- 自动查找抽象类/接口的所有实现类
- 支持多态序列化，生成 `xsi:type` 属性
- 自动缓存查找结果，提高性能

**使用场景**：
- 在 `XmlDictionary` 中序列化值时使用
- 需要多态序列化时使用
- 需要自动扩展类查找时使用

### 2. XmlFilePathAttribute

**位置**：`Assets/Script/Utils/XmlUtils/XmlFilePathAttribute.cs`

**职责**：
- 为数据类指定保存路径（相对于存档目录或配置目录）
- 验证类是否带有 `[XmlRoot]` 特性

**使用方式**：
```csharp
[XmlRoot("UserSaveBaseData")]
[XmlFilePath("save_info.xml")]
public class UserSaveBaseData { ... }
```

**验证规则**：
- 使用 `[XmlFilePath]` 的类必须同时使用 `[XmlRoot]` 特性
- 可以通过 `XmlFilePathAttribute.IsValid(Type)` 进行运行时验证

**静态方法**：
- `GetAttribute(Type)`：获取特性实例（不需要实例化类）
- `GetFilePath(Type)`：获取文件路径
- `IsValid(Type)`：验证类型是否有效

### 3. XmlVector

**位置**：`Assets/Script/Utils/XmlUtils/XmlFitClass/XmlVector.cs`

**职责**：
- 包装 Unity 的 Vector 类型，使其可以被 XML 序列化
- 支持 `Vector2`、`Vector2Int`、`Vector3`、`Vector3Int`

**特性**：
- 提供隐式转换操作符，可以无缝转换
- 序列化为 XML 属性格式：`<Vector x="1" y="2" z="3" />`
- 支持双向转换（Unity Vector ↔ XmlVector）

**序列化格式**：
```xml
<Vector x="1" y="2" z="3" />
```

**使用示例**：
```csharp
[XmlElement("Position")]
public XmlVector XmlPosition
{
    get => m_position;
    set => m_position = value.ToVector2Int();
}
```

### 4. XmlDictionary

**位置**：`Assets/Script/Utils/XmlUtils/XmlFitClass/XmlDictionary.cs`

**职责**：
- 包装 `Dictionary<TKey, TValue>`，使其可以被 XML 序列化
- 实现 `IXmlSerializable` 接口
- 支持多态序列化（通过 `XmlDataLoadUtil` 自动处理扩展类）

**特性**：
- 继承自 `Dictionary<TKey, TValue>`，可以直接使用字典的所有方法
- 实现 `IXmlSerializable` 接口，自定义序列化格式
- 自动支持多态序列化，生成 `xsi:type` 属性

**序列化格式**：

当 `TKey` 为简单类型（int、long、string、enum 等）时：
```xml
<Dictionary>
  <DicItem Key="1">
    <Value>...</Value>
  </DicItem>
  <DicItem Key="2">
    <Value>...</Value>
  </DicItem>
</Dictionary>
```

当 `TKey` 为复杂类型时：
```xml
<Dictionary>
  <DicItem>
    <Key>...</Key>
    <Value>...</Value>
  </DicItem>
  <DicItem>
    <Key>...</Key>
    <Value>...</Value>
  </DicItem>
</Dictionary>
```

**使用示例**：
```csharp
[XmlElement("MapDataDic")]
public XmlDictionary<XmlVector, MapItemData> XmlMapDataDic
{
    get
    {
        return new XmlDictionary<XmlVector, MapItemData>(
            m_mapItemDataDict.ToDictionary(kvp => (XmlVector)kvp.Key, kvp => kvp.Value));
    }
    set
    {
        m_mapItemDataDict = value?.ToDictionary(kvp => kvp.Key.ToVector2Int(), kvp => kvp.Value)
            ?? new Dictionary<Vector2Int, MapItemData>();
    }
}
```

### 5. XmlBaseClassAttribute

**位置**：`Assets/Script/Utils/XmlUtils/XmlAttributes/XmlBindClassAttribute.cs`

**职责**：
- 声明数据类中使用的基类类型
- 用于自动查找和包含所有派生类，支持多态序列化

**使用方式**：
```csharp
[XmlRoot("PieceSaveData")]
[XmlFilePath("piece/piece_save_data.xml")]
[XmlBaseClass(typeof(BasePieceCompSaveData))]  // 声明基类
public class PieceSaveData
{
    [XmlElement("PieceCompSaveItems")]
    public XmlDictionary<PieceComType, BasePieceCompSaveData> PieceCompSaveItems { get; set; }
}
```

**工作原理**：
1. 系统会通过反射查找所有继承自 `BasePieceCompSaveData` 的类型
2. 在创建 `XmlSerializer` 时，自动将这些派生类作为 `extraTypes` 传入
3. 序列化时会生成 `xsi:type` 属性，标识具体的派生类型
4. 反序列化时可以根据 `xsi:type` 正确还原为派生类型

**注意事项**：
- 只能用在带有 `[XmlRoot]` 特性的类上
- 可以声明多个基类类型：`[XmlBaseClass(typeof(BaseType1), typeof(BaseType2))]`
- 系统会自动缓存查找结果，提高性能

---

## 数据类编写规范

### 1. 基本要求

所有需要序列化的数据类必须满足以下条件：

1. **必须有 `[XmlRoot]` 特性**：指定 XML 根元素名称
2. **必须有公共无参构造函数**：`XmlSerializer` 需要它来创建实例
3. **需要序列化的属性必须可读写**：`get` 和 `set` 访问器都必须存在
4. **可选：使用 `[XmlFilePath]` 特性**：指定保存路径（用于存档系统）

### 2. 基本示例

```csharp
using System;
using System.Xml.Serialization;
using Demo.XmlUtil;

namespace Demo.UserSave
{
    /// <summary>
    /// 用户存档基础信息
    /// </summary>
    [XmlRoot("UserSaveBaseData")]
    [XmlFilePath("save_info.xml")]  // 可选，用于存档系统
    public class UserSaveBaseData
    {
        /// <summary>
        /// 无参构造函数（XML 序列化要求）
        /// </summary>
        public UserSaveBaseData()
        {
            SaveName = string.Empty;
            SaveTime = DateTime.Now;
            CreateTime = DateTime.Now;
        }

        [XmlElement("SaveName")]
        public string SaveName { get; set; } = string.Empty;

        [XmlElement("SaveTime")]
        public DateTime SaveTime { get; set; } = DateTime.Now;

        [XmlElement("CreateTime")]
        public DateTime CreateTime { get; set; } = DateTime.Now;
    }
}
```

### 3. 嵌套类处理

嵌套类也需要满足序列化要求：

```csharp
[XmlRoot("MapItemData")]
public class MapItemData
{
    public MapItemData()
    {
        m_terrainDataList = new List<MapBlockItemData>();
    }

    [XmlArray("TerrainDataList")]
    [XmlArrayItem("TerrainData")]
    public List<MapBlockItemData> XmlTerrainDataList
    {
        get => m_terrainDataList;
        set => m_terrainDataList = value;
    }
}

[XmlType("TerrainData")]  // 指定在 XML 中的元素名称
public class MapBlockItemData
{
    public MapBlockItemData()
    {
        Type = MapLayerEnum.None;
        TerrainId = string.Empty;
        TerrainType = MapBlockTypeEnum.Center;
        ConnectDirection = MapBlockDirectionEnum.NW;
    }

    [XmlElement("Type")]
    public MapLayerEnum Type { get; set; }

    [XmlElement("TerrainId")]
    public string TerrainId { get; set; }
}
```

---

## Unity 类型处理

### 问题

Unity 的类型（如 `Vector2Int`、`Vector3` 等）无法直接被 `XmlSerializer` 序列化，因为：
- 它们是结构体（struct）
- 没有公共无参构造函数
- 字段访问限制

### 解决方案

使用 `XmlVector` 包装类进行转换。

### 完整示例

```csharp
[XmlRoot("MapItemData")]
public class MapItemData
{
    public MapItemData()
    {
        m_position = Vector2Int.zero;
    }

    // 私有字段
    [SerializeField]
    private Vector2Int m_position;

    // 原始属性（标记为 [XmlIgnore]）
    [XmlIgnore]
    public Vector2Int Position => m_position;

    // XML 序列化属性（使用 XmlVector）
    [XmlElement("Position")]
    public XmlVector XmlPosition
    {
        get => m_position;  // 隐式转换：Vector2Int → XmlVector
        set => m_position = value.ToVector2Int();  // 显式转换：XmlVector → Vector2Int
    }
}
```

### 支持的 Vector 类型

`XmlVector` 支持以下类型的转换：

- `Vector2` ↔ `XmlVector`
- `Vector2Int` ↔ `XmlVector`（使用 `ToVector2Int()`，向下取整）
- `Vector3` ↔ `XmlVector`
- `Vector3Int` ↔ `XmlVector`（使用 `ToVector3Int()`，向下取整）

### 转换方法

| Unity 类型 | 转换方法 | 说明 |
|-----------|---------|------|
| `Vector2` | 隐式转换 | 直接赋值 |
| `Vector2Int` | `ToVector2Int()` | 向下取整 |
| `Vector3` | 隐式转换 | 直接赋值 |
| `Vector3Int` | `ToVector3Int()` | 向下取整 |

---

## 复杂类型处理

### 1. Dictionary 处理

**问题**：`Dictionary<TKey, TValue>` 实现了 `IDictionary`，`XmlSerializer` 无法直接序列化。

**解决方案**：使用 `XmlDictionary<TKey, TValue>` 包装。

**完整示例**：
```csharp
[XmlRoot("MapSaveData")]
public class MapSaveData
{
    public MapSaveData()
    {
        m_mapItemDataDict = new Dictionary<Vector2Int, MapItemData>();
    }

    // 私有字段
    private Dictionary<Vector2Int, MapItemData> m_mapItemDataDict = new();

    // 原始属性（标记为 [XmlIgnore]）
    [XmlIgnore]
    public Dictionary<Vector2Int, MapItemData> MapItemDataDict => m_mapItemDataDict;

    // XML 序列化属性（使用 XmlDictionary）
    [XmlElement("MapDataDic")]
    public XmlDictionary<XmlVector, MapItemData> XmlMapDataDic
    {
        get
        {
            if (m_mapItemDataDict == null)
                return new XmlDictionary<XmlVector, MapItemData>();

            // 转换：Dictionary<Vector2Int, MapItemData> → XmlDictionary<XmlVector, MapItemData>
            return new XmlDictionary<XmlVector, MapItemData>(
                m_mapItemDataDict.ToDictionary(
                    kvp => (XmlVector)kvp.Key,  // Vector2Int → XmlVector
                    kvp => kvp.Value
                )
            );
        }
        set
        {
            // 转换：XmlDictionary<XmlVector, MapItemData> → Dictionary<Vector2Int, MapItemData>
            m_mapItemDataDict = value?.ToDictionary(
                kvp => kvp.Key.ToVector2Int(),  // XmlVector → Vector2Int
                kvp => kvp.Value
            ) ?? new Dictionary<Vector2Int, MapItemData>();
        }
    }
}
```

### 2. List 处理

`List<T>` 可以直接序列化，但需要正确的特性：

```csharp
[XmlArray("TerrainDataList")]      // 指定数组容器元素名称
[XmlArrayItem("TerrainData")]       // 指定数组项元素名称
public List<MapBlockItemData> XmlTerrainDataList
{
    get => m_terrainDataList;
    set => m_terrainDataList = value;
}
```

**序列化格式**：
```xml
<TerrainDataList>
  <TerrainData>
    <Type>LandShape</Type>
    <TerrainId>grass_01</TerrainId>
  </TerrainData>
  <TerrainData>
    <Type>PlantCover</Type>
    <TerrainId>tree_01</TerrainId>
  </TerrainData>
</TerrainDataList>
```

### 3. 枚举类型

枚举类型可以直接序列化：

```csharp
[XmlElement("Type")]
public MapLayerEnum Type { get; set; }

[XmlElement("TerrainType")]
public MapBlockTypeEnum TerrainType { get; set; }
```

**序列化格式**：
```xml
<Type>LandShape</Type>
<TerrainType>Center</TerrainType>
```

---

## 序列化特性

### XML 序列化特性说明

| 特性 | 用途 | 示例 | 说明 |
|------|------|------|------|
| `[XmlRoot]` | 指定 XML 根元素名称 | `[XmlRoot("MapData")]` | 必须，用于类定义 |
| `[XmlElement]` | 将属性序列化为 XML 元素 | `[XmlElement("SaveName")]` | 用于属性 |
| `[XmlAttribute]` | 将属性序列化为 XML 属性 | `[XmlAttribute("x")]` | 用于属性 |
| `[XmlArray]` | 指定数组/列表的容器元素名称 | `[XmlArray("TerrainDataList")]` | 用于 List 属性 |
| `[XmlArrayItem]` | 指定数组/列表项的元素名称 | `[XmlArrayItem("TerrainData")]` | 用于 List 属性 |
| `[XmlIgnore]` | 忽略属性，不进行序列化 | `[XmlIgnore]` | 用于不需要序列化的属性 |
| `[XmlType]` | 指定类型在 XML 中的元素名称 | `[XmlType("TerrainData")]` | 用于嵌套类 |
| `[XmlFilePath]` | 指定保存路径（自定义特性） | `[XmlFilePath("map/data.xml")]` | 用于存档系统 |
| `[XmlBaseClass]` | 声明基类类型（自定义特性） | `[XmlBaseClass(typeof(BaseType))]` | 用于多态序列化 |

### 多态序列化

系统支持多态序列化，可以自动处理继承关系：

**使用 `[XmlBaseClass]` 特性**：
```csharp
[XmlRoot("PieceSaveData")]
[XmlBaseClass(typeof(BasePieceCompSaveData))]  // 声明基类
public class PieceSaveData
{
    [XmlElement("PieceCompSaveItems")]
    public XmlDictionary<PieceComType, BasePieceCompSaveData> PieceCompSaveItems { get; set; }
}

// 派生类会自动被包含
public class PieceBasicSaveData : BasePieceCompSaveData { }
public class PieceMoveSaveData : BasePieceCompSaveData { }
```

**序列化结果**：
```xml
<PieceSaveData>
  <PieceCompSaveItems>
    <DicItem Key="Basic">
      <BasePieceCompSaveData xsi:type="PieceBasicSaveData" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
        <PieceType>Infantry</PieceType>
        <Position x="1" y="2" z="3" />
      </BasePieceCompSaveData>
    </DicItem>
  </PieceCompSaveItems>
</PieceSaveData>
```

**工作原理**：
1. `XmlDataLoadUtil` 会通过反射查找所有继承自声明基类的类型
2. 在创建 `XmlSerializer` 时，将这些派生类作为 `extraTypes` 传入
3. 序列化时，`XmlSerializer` 会生成 `xsi:type` 属性标识具体类型
4. 反序列化时，根据 `xsi:type` 正确还原为派生类型

**查找机制**：
- 系统会遍历当前应用程序域中的所有程序集
- 查找所有非抽象、非接口的派生类
- 自动缓存查找结果，避免重复查找
- 如果类型是抽象类或接口，系统也会自动查找所有实现类

**注意事项**：
- 派生类必须继承自声明的基类
- 系统会自动缓存查找结果，提高性能
- 如果类型是抽象类或接口，系统也会自动查找所有实现类
- 查找过程在首次序列化/反序列化时进行，之后使用缓存

### 序列化规则

1. **公共属性**：默认会被序列化（如果有 `public get`）
2. **私有字段**：默认会被忽略（除非使用 `[XmlElement]` 等特性）
3. **只读属性（只有 getter）**：会被序列化，但反序列化时会被忽略（因为没有 setter）
4. **只写属性（只有 setter）**：不会被序列化（因为没有 getter），但反序列化时会尝试设置值
5. **可读写属性（getter + setter）**：既会被序列化也会被反序列化
6. **Dictionary**：无法直接序列化，需要使用 `XmlDictionary` 包装
7. **Unity 类型**：无法直接序列化，需要使用包装类（如 `XmlVector`）
8. **枚举类型**：可以直接序列化，会序列化为枚举名称的字符串

**重要说明**：
- `XmlSerializer` 会尝试序列化所有有 `public get` 的属性
- `XmlSerializer` 会尝试反序列化所有有 `public set` 的属性
- 如果属性只有 `get` 没有 `set`，序列化时会写入值，但反序列化时无法读取（因为没有 setter）
- 如果属性只有 `set` 没有 `get`，序列化时不会写入值（因为没有 getter），但反序列化时会尝试设置值

### 序列化格式示例

**简单类**：
```csharp
[XmlRoot("UserData")]
public class UserData
{
    [XmlElement("Name")]
    public string Name { get; set; }
    
    [XmlElement("Age")]
    public int Age { get; set; }
}
```

**序列化结果**：
```xml
<?xml version="1.0" encoding="utf-8"?>
<UserData>
  <Name>张三</Name>
  <Age>25</Age>
</UserData>
```

**带属性的类**：
```csharp
[XmlRoot("Vector")]
public class XmlVector
{
    [XmlAttribute("x")]
    public float x;
    
    [XmlAttribute("y")]
    public float y;
}
```

**序列化结果**：
```xml
<Vector x="1" y="2" />
```

---

## 容错机制

### 容错反序列化

`XmlDataLoadUtil` 实现了容错反序列化机制：

1. **未知元素/属性处理**：
   - 订阅 `UnknownElement` 和 `UnknownAttribute` 事件
   - 未知的元素和属性会被忽略，不会导致异常
   - 记录警告日志，包含元素/属性名称和位置信息

2. **类型转换失败处理**：
   - 捕获 `InvalidOperationException`（通常是类型转换失败）
   - 返回使用默认值构造的实例
   - 记录详细错误日志

3. **默认值策略**：
   - 值类型：使用默认值（0、false 等）
   - 引用类型：使用 `null`
   - 集合类型：使用空集合

### 错误日志示例

**未知元素警告**：
```
[XmlDataLoadUtil] 反序列化成功，但发现以下失配项，已忽略：
  未知元素 (2 个):
    - OldFieldName (行 5, 列 10)
    - DeprecatedData (行 12, 列 8)
```

**类型转换失败警告**：
```
[XmlDataLoadUtil] XML 反序列化失败，返回使用默认值的实例：
文件路径: D:\...\map_save_data.xml
数据类型: MapSaveData
错误信息: There was an error deserializing the object...
内部异常: 无法将字符串 "invalid" 转换为 MapLayerEnum
失配的字段将使用默认值（值类型为 0/false，引用类型为 null）
```

---

## 使用示例

### 1. 直接使用 XmlDataLoadUtil

```csharp
using Demo.XmlUtil;
using Cysharp.Threading.Tasks;

public class XmlExample
{
    // 保存数据
    public async UniTask SaveData()
    {
        var data = new UserData
        {
            Name = "张三",
            Age = 25
        };

        string filePath = "D:/Data/user_data.xml";
        bool success = await XmlDataLoadUtil.SaveDataToFile(filePath, data);
        
        if (success)
        {
            Debug.Log("保存成功");
        }
    }

    // 读取数据
    public async UniTask LoadData()
    {
        string filePath = "D:/Data/user_data.xml";
        var data = await XmlDataLoadUtil.ReadDataFromFile<UserData>(filePath);
        
        if (data != null)
        {
            Debug.Log($"姓名: {data.Name}, 年龄: {data.Age}");
        }
        else
        {
            Debug.LogWarning("数据加载失败或文件不存在");
        }
    }
}
```

### 2. 游戏设置示例

```csharp
[XmlRoot("GameSettings")]
[XmlFilePath("settings/game_settings.xml")]
public class GameSettings
{
    public GameSettings()
    {
        MasterVolume = 1.0f;
        MusicVolume = 0.8f;
        SFXVolume = 0.9f;
        Language = "zh-CN";
        FullScreen = true;
    }

    [XmlElement("MasterVolume")]
    public float MasterVolume { get; set; }

    [XmlElement("MusicVolume")]
    public float MusicVolume { get; set; }

    [XmlElement("SFXVolume")]
    public float SFXVolume { get; set; }

    [XmlElement("Language")]
    public string Language { get; set; }

    [XmlElement("FullScreen")]
    public bool FullScreen { get; set; }
}

// 使用
public class SettingsManager
{
    private const string SETTINGS_PATH = "Settings/game_settings.xml";

    public async UniTask SaveSettings(GameSettings settings)
    {
        string fullPath = Path.Combine(Application.persistentDataPath, SETTINGS_PATH);
        bool success = await XmlDataLoadUtil.SaveDataToFile(fullPath, settings);
        // ...
    }

    public async UniTask<GameSettings> LoadSettings()
    {
        string fullPath = Path.Combine(Application.persistentDataPath, SETTINGS_PATH);
        return await XmlDataLoadUtil.ReadDataFromFile<GameSettings>(fullPath);
    }
}
```

### 3. 配置数据示例

```csharp
[XmlRoot("ConfigData")]
[XmlFilePath("config/mod_config.xml")]
public class ModConfig
{
    public ModConfig()
    {
        ModName = string.Empty;
        Version = "1.0.0";
        Enabled = true;
        Settings = new Dictionary<string, string>();
    }

    [XmlElement("ModName")]
    public string ModName { get; set; }

    [XmlElement("Version")]
    public string Version { get; set; }

    [XmlElement("Enabled")]
    public bool Enabled { get; set; }

    private Dictionary<string, string> m_settings = new();

    [XmlIgnore]
    public Dictionary<string, string> Settings => m_settings;

    [XmlElement("Settings")]
    public XmlDictionary<string, string> XmlSettings
    {
        get => new XmlDictionary<string, string>(m_settings);
        set => m_settings = value?.ToDictionary() ?? new Dictionary<string, string>();
    }
}
```

---

## 常见问题

### 问题 1：There was an error reflecting type 'XXX'

**原因**：
- 类缺少无参构造函数
- 类包含无法序列化的成员（如 `Dictionary`、Unity 类型）

**解决方案**：
1. 添加公共无参构造函数
2. 为无法序列化的属性添加 `[XmlIgnore]`
3. 创建包装属性用于序列化

### 问题 2：Cannot serialize member ... of type Dictionary

**原因**：`Dictionary` 实现了 `IDictionary`，无法直接序列化

**解决方案**：
- 使用 `XmlDictionary` 包装
- 标记原始属性为 `[XmlIgnore]`
- 在 getter/setter 中进行类型转换

### 问题 3：Vector2Int 等 Unity 类型无法序列化

**原因**：Unity 类型是结构体，没有公共无参构造函数

**解决方案**：
- 使用 `XmlVector` 包装
- 创建 `XmlVector` 类型的属性用于序列化
- 在 getter/setter 中进行转换

### 问题 4：只读/只写属性的序列化行为

**说明**：
- **只读属性（只有 `get`）**：会被序列化，但反序列化时会被忽略（因为没有 `set`）
- **只写属性（只有 `set`）**：不会被序列化（因为没有 `get`），但反序列化时会尝试设置值
- **可读写属性（`get` + `set`）**：既会被序列化也会被反序列化

**解决方案**：
- 如果属性不需要序列化：添加 `[XmlIgnore]`
- 如果属性需要序列化和反序列化：确保同时有 `get` 和 `set`
- 如果只需要序列化不需要反序列化：保持只有 `get`，但注意反序列化时值会丢失
- 如果只需要反序列化不需要序列化：保持只有 `set`，但注意序列化时值不会写入

### 问题 5：嵌套类序列化格式不正确

**原因**：缺少 `[XmlType]` 或 `[XmlArrayItem]` 特性

**解决方案**：
- 为嵌套类添加 `[XmlType("ElementName")]`
- 为 List 属性添加 `[XmlArray]` 和 `[XmlArrayItem]`

### 问题 6：多态序列化没有生成 xsi:type 属性

**原因**：
- 没有使用 `[XmlBaseClass]` 特性声明基类
- 没有使用 `XmlDataLoadUtil` 封装的序列化方法
- 在 `XmlDictionary` 中直接使用 `XmlSerializer` 而不是 `XmlDataLoadUtil.Serialize`

**解决方案**：
1. 在根数据类上添加 `[XmlBaseClass(typeof(BaseType))]` 特性
2. 使用 `XmlDataLoadUtil.Serialize()` 和 `Deserialize()` 方法
3. 在 `XmlDictionary` 中使用 `XmlDataLoadUtil.Serialize<TValue>()` 序列化值

**示例**：
```csharp
// 正确：使用 XmlBaseClass 特性
[XmlRoot("PieceSaveData")]
[XmlBaseClass(typeof(BasePieceCompSaveData))]
public class PieceSaveData { }

// 正确：使用 XmlDataLoadUtil 封装的序列化方法
XmlDataLoadUtil.Serialize(writer, dataInstance);

// 错误：直接使用 XmlSerializer（不会自动查找扩展类）
new XmlSerializer(typeof(TData)).Serialize(writer, dataInstance);
```

---

## 最佳实践

1. **总是提供无参构造函数**：即使类有其他构造函数
2. **使用 `[XmlIgnore]` 标记不需要序列化的属性**：特别是返回 Unity 类型或 Dictionary 的属性
3. **为 Unity 类型创建包装属性**：使用 `XmlVector` 等包装类
4. **为 Dictionary 创建包装属性**：使用 `XmlDictionary` 包装
5. **使用正确的特性**：`[XmlRoot]`、`[XmlElement]`、`[XmlArray]` 等
6. **使用 `[XmlBaseClass]` 支持多态序列化**：当需要序列化基类引用时
7. **使用 `XmlDataLoadUtil` 封装的序列化方法**：确保自动扩展类查找生效
8. **检查返回值**：读取数据时检查是否为 `null`
9. **处理异常**：虽然系统有容错机制，但仍建议在关键位置添加错误处理
10. **使用 `[XmlFilePath]` 指定路径**：避免硬编码路径（用于存档系统）

---

## 总结

XML 序列化系统提供了完整的序列化/反序列化功能，支持：
- Unity 特有类型（通过包装类）
- 复杂数据结构（Dictionary、List 等）
- 容错反序列化（格式不匹配时使用默认值）
- 异步操作（使用 `UniTask`）
- 详细的错误日志

**关键要点**：
- 所有类必须有公共无参构造函数
- Unity 类型使用 `XmlVector` 包装
- Dictionary 使用 `XmlDictionary` 包装
- 使用 `[XmlIgnore]` 标记不需要序列化的属性
- 使用 `[XmlBaseClass]` 支持多态序列化
- 使用 `XmlDataLoadUtil` 封装的序列化方法（自动处理扩展类）
- 使用正确的 XML 序列化特性

**适用场景**：
- 游戏存档数据
- 游戏设置
- 配置数据
- 任何需要持久化存储的数据

