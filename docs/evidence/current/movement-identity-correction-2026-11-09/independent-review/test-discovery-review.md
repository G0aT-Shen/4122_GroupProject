# PlayMode 发现正常、执行空套的独立源码复核

> 开发记录署名：Shen Hanyang

作者：Shen Hanyang。2026-11-09。

**此前 total=0 的空测试套不计为通过。源码显示 UTF 1.8.0 的程序集缓存清理方式与当前禁用 domain reload 的设置冲突，能够完整解释“发现约 250 项，但多种筛选执行均为零”。本复核只读源码与已有证据，没有操作 Unity、启动测试或更改包/配置。**

## 已有事实

- `test-discovery.txt` 包含项目 PlayMode 测试及本轮所需的 18 项；主代理也已确认测试类型实际存在。
- 主代理先后尝试 fixture、正则 group 和 18 个准确方法名，均得到零测试执行。
- 已有结果 XML 的根与唯一 TestSuite 均为 `testcasecount=0`、`total=0`，无程序集/fixture 子套，根套 `platform=0`。这是空执行结果，不能作为回归通过证据。
- `ProjectSettings/EditorSettings.asset:29–30` 为 `m_EnterPlayModeOptionsEnabled: 1`、`m_EnterPlayModeOptions: 1`，即启用自定义进入 PlayMode 设置并禁用 domain reload。

## 源码因果链

包根：`Library/PackageCache/com.unity.test-framework@7a3849e09bd0`；`package.json` 标注版本 1.8.0。

1. `UnityEngine.TestRunner/Utils/AssemblyProvider/PlayerTestAssemblyProvider.cs:17–20` 在 `SubsystemRegistration` 回调中执行 `m_LoadedAssemblies?.Clear()`。列表被清空，但静态引用仍然非 null。
2. 同文件 `:35–42` 的 `LoadAssemblies()` 在 `m_LoadedAssemblies != null` 时直接返回。禁用 domain reload 后，只要之前已建立过缓存，再次进入 PlayMode 就会留下一个非 null 的空列表，并跳过实际加载。
3. `UnityEngine.TestRunner/TestRunner/PlaymodeTestsController.cs:141–149` 从这个 provider 取程序集，传给 `m_Runner.Load(...)`，随后才应用测试名等筛选。空程序集输入在名称筛选之前已发生，改 fixture、regex 或方法名无法修复。
4. `UnityEngine.TestRunner/NUnitExtensions/Runner/UnityTestAssemblyRunner.cs` 的 `Load()` 按传入程序集长度创建相应平台数组；`UnityEngine.TestRunner/NUnitExtensions/UnityTestAssemblyBuilder.cs:127` 将该数组的 `MergeFlags()` 作为根套 platform。零程序集与已记录的空根套、platform=0 相符。
5. 编辑器端 `UnityEditor.TestRunner/Api/TestRunnerApi.cs` 的 `RetrieveTestList()` 走 `EditorLoadedTestAssemblyProvider`、`CachingTestListProvider` 和 `TestListCache`，并不使用上述运行时 provider 的静态列表。因此编辑器发现正常与运行时为空可以同时成立；单独列出类型也不能证明运行器实际收到了程序集。

执行筛选本身未发现本次症状的解释：CLI `Vendor/com.zh1zh1.csharpconsole/Runtime/Service/Commands/Handlers/TestRunnerCommandActions.cs` 正常将参数传入 `Filter.testNames` / `Filter.groupNames`；框架 `RuntimeTestRunnerFilter.BuildNUnitFilter()` 正常构造 FullName/regex 和 PlayMode 条件。`PreparePlayModeRunTask`、`EnterPlayModeTask`、`RestoreProjectSettingsTask` 没有临时恢复 domain reload 的逻辑。

以上是高度吻合且可由源码直接推导的原因；本复核没有读取实时静态字段，未把它表述为独立完成的运行时修复验证。

## 本轮临时处理与验证边界

主代理选择保留项目设置和包代码，通过正常脚本重新编译触发脚本域重载，重建静态缓存。主代理随后报告编译 generation 从 19 变为 20，使用相同准确 18 方法筛选的新测试运行持续超过先前空套的一秒结束时间，截至本记录写入时仍在运行。该现象支持缓存诊断，但**仍须以新运行完成后的非零执行计数和结果判定通过**，不能提前报告 18/18。

这属于临时恢复：后续再次进入 PlayMode 仍可能触发包内相同的 Clear/非 null 早退问题。未来若单独修复框架，最小修复方向是将 reset 改为 `m_LoadedAssemblies = null`，使下次构造 provider 重新加载；正常 domain reload 也是可行隔离手段。本轮没有采取上述包或配置改动。

CLI 结果文案还有一个独立可信度问题：`TestRunnerCommandActions.cs:228–241` 只根据 failed 是否大于零决定失败或 `All tests passed`，没有排除 total=0。因此本轮人工明确按执行计数审核，之前的全部零项结果统一记为“未执行到目标测试”，不计成功或回归通过。

本记录不包含新运行完成结果、实机视觉复核或用户体验认可；这些由后续证据补充。
