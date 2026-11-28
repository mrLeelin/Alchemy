# Alchemy

Alchemy 是一个 Unity Inspector 扩展。这个 fork 在 Annulus Games 的 Alchemy 基础上补充了分组、条件显示、枚举、集合和数值控件，方便把原先使用 Odin 的 Inspector 迁移到 Alchemy。普通的 `MonoBehaviour` 和 `ScriptableObject` 都可以直接使用这些属性。

## 安装

在 Unity 的 **Window → Package Manager** 中，点击 **+ → Install package from git URL**（部分版本显示 **Add package from git URL**），粘贴下面的地址。

```text
https://github.com/mrLeelin/Alchemy.git?path=/Alchemy/Assets/Alchemy#main
```

也可以将以下条目合并到项目 `Packages/manifest.json` 的 `dependencies` 中。

```json
{
  "dependencies": {
    "com.annulusgames.alchemy": "https://github.com/mrLeelin/Alchemy.git?path=/Alchemy/Assets/Alchemy#main"
  }
}
```

包声明的最低 Unity 版本是 **2021.2**。本 fork 的两个示例窗口已在 **Unity 6000.3.6f1** 验证。使用 Alchemy 的序列化扩展时，还需安装 `com.unity.serialization` 2.0 或以上版本。

## 去哪里看效果

### 属性示例窗口

打开 **Tools → Alchemy → Attributes Example Window**。在左侧搜索属性名，右侧可以直接改值并查看对应的 C# 写法。例如，选 **Groups → Box Group** 可以切换四个页签，对照普通分组、带标题的分组和框内按钮的布局。

![属性示例窗口，左侧是分类，右侧是 Box Group 的可编辑预览和源码](docs/images/fork-attribute-examples.png)

点 **View Component Code** 查看完整组件，**Copy View** 复制当前代码，**Save Component Script** 把示例导出为项目里的 C# 脚本。

### 单位换算窗口

打开 **Tools → Alchemy → Unit Overview Window**。窗口内置 **18 类、228 种单位**。选 **DataStorage**，在 **Byte** 行输入 `2 kB` 并按回车，可以同时看到 `2000 B` 和 `16000 bit`。点击单位名称或符号即可复制，底部源码会随所选单位切换。

![单位换算窗口，DataStorage 分类同时展示 bit、Byte 和千字节等单位](docs/images/fork-unit-overview.png)

## 在自己的组件上使用

把下面的代码保存为 `WeaponSettings.cs`，挂到 GameObject 上。在 Inspector 中将攻击方式从 **Melee** 切到 **Ranged**，射程字段就会出现。射程在面板中以厘米输入，脚本里存的是米。

```csharp
using Alchemy.Inspector;
using UnityEngine;

public class WeaponSettings : MonoBehaviour
{
    public enum AttackMode { Melee, Ranged }

    [FoldoutGroup("武器", expanded: true)]
    [EnumToggleButtons]
    public AttackMode mode;

    [FoldoutGroup("武器")]
    [ShowIf(nameof(mode), AttackMode.Ranged)]
    [Unit(Units.Meter, Units.Centimeter)]
    public float range = 2f;

    [FoldoutGroup("武器")]
    [ProgressBar(0, 100)]
    public int durability = 75;
}
```

## 常用属性

| 用途 | 属性与行为 |
| --- | --- |
| 分组和布局 | `FoldoutGroup` 设置初始展开状态，用 `/` 嵌套分组。`BoxGroup`、`TabGroup`、`HorizontalGroup` 分别用于方框、页签和横向布局。 |
| 条件显示和编辑 | `ShowIf`、`HideIf`、`EnableIf`、`DisableIf` 可读取字段、属性或无参方法，也可与指定的枚举值比较。迁移 Odin 的 `@` 表达式时，把条件写成布尔属性或方法，再用 `nameof` 引用。 |
| 显示 C# 属性 | 用 `ShowInInspector` 显示计算结果。只有 getter 的数值属性以只读方式显示，有 setter 时可编辑；修改后的值能否保存取决于底层字段的序列化方式。 |
| 枚举与下拉框 | `EnumToggleButtons` 可用于普通枚举和 `[Flags]` 多选枚举。`ValueDropdown` 可配合 `ValueDropdownList<T>` 为实际值提供单独的显示名称。 |
| 列表与表格 | `ListDrawerSettings` 可设置分页、索引、拖动和增删按钮。`TableList` 把列表元素的成员按列展示。 |
| 字典 | `DictionaryDrawerSettings` 可修改键值列标题、键列宽度和折叠方式。普通 `Dictionary<TKey, TValue>` 要随场景或资产保存，还需配置序列化，见下文。 |
| 数值 | `ProgressBar` 支持拖动改值、分段显示和动态范围。`Unit` 可以分别指定字段的存储单位和 Inspector 显示单位。 |

## 序列化与编辑器扩展

- 要**保存字典等类型**，在 `partial` 类型上标记 `[AlchemySerialize]`，在目标字段上标记 `[AlchemySerializeField, NonSerialized]`。已有 Odin 序列化资产需要单独迁移数据。[字典、HashSet 和可空值示例](docs/articles/en/serialization-extension.md)
- 给**接口或抽象类字段**添加 Unity 的 `[SerializeReference]`，就可以在 Inspector 中选择具体实现类型。[托管引用示例](docs/articles/en/serialize-reference.md)
- 制作**自定义编辑器窗口**时，可继承 `AlchemyEditorWindow` 来使用 Inspector 属性，也可以为自己的属性编写绘制器。[EditorWindow 示例](docs/articles/en/alchemy-editor-window.md) · [自定义属性](docs/articles/en/creating-custom-attribute.md)
- 在 **Hierarchy** 中可以显示开关、图标和分隔项。[开关与图标](docs/articles/en/hierarchy-toggles-and-icons.md) · [层级装饰](docs/articles/en/decorating-hierarchy.md)

## 来源与许可

本仓库基于 Yusuke Nakada（Annulus Games）的 Alchemy，采用 MIT 许可证。[上游项目](https://github.com/annulusgames/Alchemy) · [许可证](LICENSE)
