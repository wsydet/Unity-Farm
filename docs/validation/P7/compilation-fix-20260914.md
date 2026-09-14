# P7 编译兼容修复：2026-09-14

状态：已按用户报错修复源码，待Unity手动编译复验；Gate P7仍未通过。

## 实际来源与复现

用户在当前P7代码编译时回传三条诊断，未提供测试XML或编译通过确认：

```text
Assets\Game\Tests\PlayMode\FarmM1\FarmM1PlayModeTests.cs(17,6): CS0246 NonParallelizableAttribute could not be found
Assets\Game\Tests\PlayMode\FarmM1\FarmM1PlayModeTests.cs(17,6): CS0246 NonParallelizable could not be found
Assets\Game\Tests\EditMode\FarmM1Assets\FarmM1AssetEditTests.cs(28,36): CS0619 objectReferenceInstanceIDValue is obsolete. Use objectReferenceEntityIdValue instead
```

磁盘环境：Unity6000.5.4f1、Test Framework1.7.0、Unity Custom NUnit2.1.0（基于NUnit3.5）。这是新增测试代码的兼容缺陷，导致项目编译阻断，按本项目分级为P0；不是已证明的玩法运行缺陷。改动分流：仅UnityFarm。

## 最小修复

- 移除当前NUnit未提供的NonParallelizable特性；保留UnityTest、SetUp/TearDown和存档pending保护，不改测试断言或升级NUnit。
- 将序列化引用检查改为 `iterator.objectReferenceEntityIdValue != EntityId.None`，继续对非空引用标识要求objectReferenceValue非null，保留对悬空引用的检查；不通过删除该检查绕过错误。
- 未改玩法、正式资源、Binding、依赖、框架或PackageCache。PackageCache仅用于只读核对当前版本与Test Runner源码。

新属性及空标识的类型已核对Unity6000.5官方API：[objectReferenceEntityIdValue](https://docs.unity3d.com/6000.5/Documentation/ScriptReference/SerializedProperty-objectReferenceEntityIdValue.html)、[EntityId.None](https://docs.unity3d.com/6000.5/Documentation/ScriptReference/EntityId.None.html)。

## 验证状态与下一步

静态检查：项目测试源码中这两种旧写法的使用已清理；两处修复只涉及属性/特性兼容。安装与备份见compilation-fix-20260914-installation.json。

本轮工具目录无Unity MCP，未执行Unity编译或Test Runner，没有新增通过数或XML。用户回传的报错是真实编译失败证据；源码修复不是编译复验通过。

请在Unity中手动触发编译。先确认这三条诊断消失且无其它红色编译错误；如果仍有报错，回传首条错误和完整堆栈。无错后按现有临时手册B部分运行四个EditMode程序集及FarmM1 PlayMode程序集，回传实际XML。只有相应结果取得后才更新任务/Gate，未提前进入M2，不提交Git。