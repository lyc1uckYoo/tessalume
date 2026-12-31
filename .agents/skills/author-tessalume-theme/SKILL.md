---
name: author-tessalume-theme
description: 制作、原位优化和验收 Tessalume 旗舰角色主题。用于新主题、换图、工作台构图、聊天与小组件修复、动效重做、Template 1.0 模板维护、主题构建和实机回归。
---

# Tessalume 主题制作

先读项目 AGENTS.md 和[视觉验收表](references/flagship-completeness.md)。实现前查[结构与旧主题修复](references/template-v1.md)和[运行时契约](references/theme-contract.md)。用户本次指定的范围、形态、保留项和审核方式优先。

## 先选路径

- **仅模拟**：只交决策、编号分配、组件方案、待审核项和验收计划。标明未核实信息与停止点，不画图、不建主题、不应用、不构建。
- **新主题**：先研究，再按验收表编号出图。默认 11 张，明确要求三卡亮暗分图时用 14 张。双形态本身不触发分卡。逐张记录通过、重画、待审，保留通过编号。全部图片确认后才建包。用户已授权直接画、批量或直接使用时按授权执行，不重复请示。
- **旧主题**：先按源码列保留清单，定位选择器、运行时部件及实际覆盖链。全面优化逐行过表，局部修复只改点名项并回归相邻状态。保护已验收图、分卡模式、裁切、专属 DOM/SVG 和动效。禁止脚手架覆盖、复制其他角色换皮或顺手重置默认值。
- **模板维护**：修改 assets/theme-template 与对应工具，用 sync_template_example.py 同步 examples，运行 test_template.py。安装 Playwright 和 Chrome 时先设 `$env:TESSALUME_TEST_BROWSER="chrome"` 启用计算样式回归。仅用临时夹具回归，不批量改存量主题。示例应被草稿检查拒绝。用存量包验证兼容性，模板维护完成后按仓库规则构建，无需注入草稿。

## 实施

仓库先核对 git branch --show-current 为 main，保护未提交内容，不建分支或 PR。根目录有 TESSALUME_CREATOR_WORKSPACE.md 时用独立创作者模式，无需 Git、应用源码与 EXE。

在工作区根目录执行，替换尖括号参数。仅新建运行 scaffold，明确分卡才追加 --split-cards。

```powershell
$s = ".agents/skills/author-tessalume-theme/scripts"
$t = "themes/<目录>"
python "$s/scaffold_theme.py" --repo-root . --directory <目录> --id <标识> --name "<名称>" --namespace <小写前缀>
```

下列实施步骤用于新建。局修只执行相关项，不为补齐全套而扩大范围。

1. 接入原图和预览，替换示例文案、通用组件与关键帧，清除占位资源和草稿标记。保留 templateVersion 1.0 及必要格式标记，省略作者、主题版本和构图版本。
2. 六个主图槽在 artwork-defaults.json 引用同名原图。构图、遮罩、滤镜、相对图片动效只写数据。保留卡片、记忆卡和 display 的可选设置。CSS 按 01–13 原位修改，避免末尾补丁覆盖。
3. 使用 renderTemplateV1 与 mountCanonicalTheme 各一次，保留语义部件、优先级及两个定位助手。冻结几何归运行时，不在主题重复实现路由、计时、观察器和清理。

## 验收与交付

改默认值前及每次构建、打包、构建后启动前，按项目规则核对并回写开发版保存的视觉差异。一键构建扫描全部主题，先只读确认待回写范围，再按主题、模式、区域合并，复查无遗漏。回写失败保留现场，禁止先清空输出或导入私人路径。创作者模式不接触本机设置。

```powershell
node --check "$t/theme.js"
python "$s/sync_template_geometry.py" --check $t
python "$s/validate_theme_contract.py" --repo-root . $t
```

检查全部 JSON、CSS 括号、关键选择器、资源和预览。失败先修复。--check-defaults 只给建议。创作者交付通过校验的主题文件夹供导入。源码仓库继续：

```powershell
python "$s/preview_theme.py" $t --output "$env:TEMP/theme-wide"
python "$s/preview_theme.py" $t --width 990 --height 780 --output "$env:TEMP/theme-narrow"
.\一键构建EXE.ps1
python "$s/validate_theme_contract.py" --repo-root . --check-portable $t
```

仅预览可信本地主题。按表检查截图和 metrics.json 的 controls、titleMarks、stop、portraits。无原生边框的夹具专门暴露样式依赖，结合描边、阴影与实机判断。完整本地构建内置所有本地主题，禁止手工同步 dist。按用户偏好打开当前项目开发版及浮窗，避免干扰主屏，勿启动旧安装或修改 Windows 自启动。重新应用并确认本次独有资源、DOM 或计算样式，再做实机检查。静态、夹具、构建、实机分开报告，说明未测项。当次未获明确授权不推送。
