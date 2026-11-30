# 任务计划：fix-profile-display-name

## 1. 上下文与问题
界面顶部“配置方案”下拉框（`cboProfiles`）存在多个配置项时，所有选项均显示为 `GostConnector.Models.GostProfile`，无法区分不同的配置方案。

根因如下：
1. `UI/MainForm.cs` 中 `LoadProfilesToUi()` 通过 `cboProfiles.Items.Add(p)` 添加 `GostProfile` 实例，但 `cboProfiles` 初始化时未设置 `DisplayMember`。
2. `Models/GostProfile.cs` 未重写 `ToString()`，WinForms 默认调用 `Object.ToString()` 返回完整类名。

## 2. 执行计划
- **步骤 1**：在 `Models/GostProfile.cs` 中重写 `ToString()`，返回 `Name`（空或空白时兜底为 `"未命名配置"`）。
- **步骤 2**：在 `UI/MainForm.cs` 中为 `cboProfiles` 初始化增加 `DisplayMember = "Name"`。
- **步骤 3**：使用 MSBuild 编译 `GostConnector.csproj`（`Release|x64`），同步产物并验证显示结果。
- **步骤 4**：对照计划进行评审，并将评审结果写入 `./review/fix-profile-display-name.md`。
