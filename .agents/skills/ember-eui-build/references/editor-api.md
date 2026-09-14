# UI 中心接口核对

核对基线：com.ember 0.12.5。路径相对实际解析的包目录；版本变化时阅读源码确认，以下是定位线索。

| 位置 | 用途 |
|---|---|
| UIExtension/Editor/Pages/EUICreationService.cs | EUICreationRequest、TryBuildPlan、Create；Item/Page 标准骨架和首次生成 |
| UIExtension/Editor/Pages/EUIBindingEditorUtility.cs | GetBindingSnapshot、SetBindings、CollectBindings、ValidateBinding |
| UIExtension/Editor/EUIBindingCodeGenUtility.cs | UI 中心使用的统一生成流程，保留用户骨架、重新生成 Binding |
| UIExtension/Editor/Settings/CSharpLogicImplementationData.cs | 路径计算、模板、PageDef 对侧 partial 冲突检查 |
| UIExtension/Runtime/EUIBinding.cs | WidgetTypes、BindingEntry、CodePathMode |
| UIExtension/Runtime/EUIItemFactory.cs | TryCreate：不实例化、不销毁 GameObject，所有权仍属于宿主 |

新建 Item 示例：

```csharp
var request = new EUICreationRequest {
    PrefabName = "EUIInventorySlotItem",
    ClassName = "EUIInventorySlotItem",
    ClassPath = "Module/Inventory",
    Role = EUIBindingRole.Item,
    CodePathMode = EUIBinding.CodePathMode.Business,
    GenerateCustomSettings = false
};
if (!EUICreationService.TryBuildPlan(request, out var plan, out var preflight))
    throw new InvalidOperationException(preflight.Error);
var result = EUICreationService.Create(request);
if (!result.Success) throw new InvalidOperationException(result.Error);
```

Create 不自动 Refresh；调用方完成一批修改后统一刷新。检查 `RequiresRefresh`、`WaitingForCompilation` 只能判断请求状态，不能当成编译通过。

重新生成的统一入口在此版本是 internal：

```csharp
static bool TryGenerateCode(EUIBinding binding, bool showConfirmation,
    bool createPrefabIfNeeded, bool refreshAssets, out string error)
```

技能适配器先核对完整签名，再以 `false, false, false` 调用同一入口，不复制模板渲染逻辑、不绕过失败和项目模式校验。失败保留产物及错误，不盲目重试。

绑定路径相对当前 Item 根；根自身用空字符串。`SetBindings` 整体替换条目，未包含 `IsFramework`，只用于本次新建 Item。对既有 Page 使用 SerializedObject 精确追加授权条目，保留其原有模式和受保护条目。

绑定字段私有是正常的：用户 partial 和生成类合并后可以访问。读取真实生成结果后再实现业务，不凭计划提前写字段。
