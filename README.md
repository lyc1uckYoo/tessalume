# Tessalume · 万棱流光

**把 Codex Desktop 变成属于你的主题工作空间。**

Tessalume 是一款开源、便携、以本机为中心的 Windows 主题与伴侣工作室。它可以统一管理 Codex 的完整角色主题、主题图片、阅读体验与官方 Pets 资产，也能让你直接借助 Codex 创建、体检和导出自己的主题。

![Release](https://img.shields.io/github/v/release/lyc1uckYoo/tessalume?style=flat-square&color=6C5CE7)
![Platform](https://img.shields.io/badge/platform-Windows%20x64-2563EB?style=flat-square)
![Local first](https://img.shields.io/badge/data-local%20first-0F9D87?style=flat-square)
![License](https://img.shields.io/badge/license-MIT-F59E0B?style=flat-square)

[下载最新版本](https://github.com/lyc1uckYoo/tessalume/releases/latest) · [查看更新记录](CHANGELOG.md) · [制作主题](THEMING.md) · [反馈问题](https://github.com/lyc1uckYoo/tessalume/issues/new?template=bug-report.yml)

<picture>
  <source media="(prefers-color-scheme: dark)" srcset=".github/assets/screenshots/tessalume-dark.png">
  <source media="(prefers-color-scheme: light)" srcset=".github/assets/screenshots/tessalume-light.png">
  <img alt="Tessalume 主题画廊" src=".github/assets/screenshots/tessalume-light.png">
</picture>

## 一个软件，完成整套主题体验

内置角色主题均支持亮色与暗色。你可以搜索、筛选、收藏和预览主题，再一键应用到 Codex。按住浮窗的主题名称即可拖动，重新打开时会恢复上次的位置。

| 能力 | 你可以做什么 |
|---|---|
| **主题画廊** | 管理完整角色主题，查看亮暗预览、主题信息和状态，快速收藏、导入与切换。 |
| **图像工作台 3.0** | 调整页面背景与角色卡片的构图、滤镜和遮罩，亮暗模式分别保存。 |
| **角色图库** | 按角色进入相册，浏览完整原图、搜索、收藏和批量导入，再预览并替换到七个指定位置。 |
| **显示偏好** | 按主题调整动效强度、正文字号与界面密度，让阅读更稳定舒适。 |
| **Codex 宠物画廊** | 浏览飞行雪绒、菲比啾比与清宵，按真实 Codex 图集预览全部动作，并安全安装、修复、恢复或卸载官方 Pets 资产。 |
| **创作项目中心** | 用 Codex 创建主题，再完成项目体检、运行验收、问题修复提示和最终导出。 |
| **兼容与恢复** | 通过小型兼容补丁适配页面变化；完整更新支持 SHA-256、健康检查与上一版本恢复。 |

所有主题和设置都保存在程序所在目录。Tessalume 不修改 Codex 安装文件，不读取聊天内容，也不会替你发送 Codex 任务。

## 个性化不再需要手改 CSS

图像工作台按主题保存裁切、亮度、遮罩与变换。拖入一张图片即可替换，原图文件会完整保留。角色图库支持七个换图位置：**首页横幅、左栏图片、聊天背景、左侧角色卡、记忆卡、右侧副卡、右侧主卡**。每个位置的亮色和暗色分别设置，可以使用主题原图或自己的图片；主题未提供的卡片位置不会开放替换。

编辑器支持真实页面尺寸、拖动与滚轮缩放、精确 CSS 长度、适合/填充/居中、原图对比、亮度/对比度/饱和度/透明度、叠色、渐变、暗角、混合模式和可读性保护。修改可撤销，参数恢复只作用于选定范围。

角色图库可以从侧栏、主题详情或图像工作台进入，按 **角色 → 相册 → 图片详情** 浏览。角色封面卡展示独立相册，搜索、收藏和导入集中在紧凑顶栏。进入相册后，首页、左栏、聊天图片分列显示，角色卡片在下方独立排列；缩略图按原图比例完整显示，也可按使用位置筛选。点击图片后，在详情选择目标主题、使用位置和亮暗模式，查看已使用图、预览并调整构图；逐级返回会保留筛选、页码和浏览位置。

原文件保持质量，浏览时只解码当前页的缩略图；点击“应用”后才保存，每张图按目标分别记住构图，也可进入工作台精细调节。“恢复此位置原图”只恢复当前主题、当前位置和当前亮暗模式的原图与推荐构图，保存状态与预览随即更新；应用和恢复均支持撤销。

主题原图不可删除。自己导入的图片可在详情页点击“删除”，确认“从图库删除”后从相册和收藏中移除，刷新或重启后不会重新出现。已应用的位置和撤销继续可用，导入前的原始文件保留；重新导入同一图片可让它回到图库。删空相册后仍保留该角色的名称和导入入口。

图库和个人图片保存在便携目录的 `data/personalization/`，随用户数据一起备份；已有个人图片会自动登记，旧版备份恢复也会保留新图库。页面场景使用示例内容，标准尺寸预览不依赖 Codex 连接。

<picture>
  <source media="(prefers-color-scheme: dark)" srcset=".github/assets/screenshots/tessalume-personalization-dark.png">
  <source media="(prefers-color-scheme: light)" srcset=".github/assets/screenshots/tessalume-personalization-light.png">
  <img alt="Tessalume 图像工作台" src=".github/assets/screenshots/tessalume-personalization-light.png">
</picture>

## Codex 宠物画廊，仍然保持本机边界

宠物画廊目前内置“飞行雪绒”“菲比啾比”和“清宵”三位伙伴，集中展示封面、版本、资源状态和配套主题，并支持搜索与重新检查。进入详情后，可以按照真实 Codex v2 图集与动作时序逐项预览待机、移动、交互、任务状态、16 向转身和动态九宫格；资源文件变化后，画廊会安全刷新并保留最后一次可用预览。

只有通过完整清单、尺寸和 SHA-256 校验的发布包才会开放安装。Tessalume 只管理当前用户 `.codex\pets` 中的官方 Pets 文件，覆盖前保留备份，并提供更新、修复、恢复和受管卸载。仓库中的 `pet-projects/` 同时保留可继续交给 Codex 修改的宠物源工程；重新构建发布资源后，在画廊刷新即可验收。

Tessalume 不会启动独立桌宠进程，不读取 Codex 对话、账号或日志；安装后仍由你在 Codex 的 Settings → Pets 中完成选择。

<picture>
  <source media="(prefers-color-scheme: dark)" srcset=".github/assets/screenshots/tessalume-pets-dark.png">
  <source media="(prefers-color-scheme: light)" srcset=".github/assets/screenshots/tessalume-pets-light.png">
  <img alt="Tessalume Codex 宠物画廊" src=".github/assets/screenshots/tessalume-pets-light.png">
</picture>

## 让 Codex 帮你制作自己的皮肤

创作项目中心提供 **开始 → 制作 → 修复 → 验收 → 导出** 五个清晰页面；其中制作流程继续细分为角色研究、素材生成、六槽图像推荐值、契约校验、亮暗验收和导出发布六个阶段。你可以在 Codex 中打开准备好的工作区，然后直接描述作品和角色：

> 请使用 `$author-tessalume-theme` 为《鸣潮》的椿制作一套 Tessalume 主题；先完成角色研究和 11 张素材计划，等我确认后再生成、校验并交付可导入的主题。

Tessalume 会检查结构、素材、Template 1.0 契约、六槽图像推荐值、CSS 单一职责、亮暗模式和响应式布局；错误或未完成验收会阻止导出分享包，并能生成只针对当前问题的 Codex 修复提示词。

![Tessalume 创作项目中心](.github/assets/screenshots/tessalume-creator.png)

## 三步开始使用

1. 从 [Releases](https://github.com/lyc1uckYoo/tessalume/releases/latest) 下载 `Tessalume.exe` 和 `SHA256SUMS.txt`。
2. 把 EXE 放进一个可写的独立文件夹；升级时直接替换原目录中的旧 EXE。
3. 运行程序，在主题画廊选择主题并点击“应用主题到 Codex”。

程序是 Windows x64 自包含单文件，不需要另外安装 .NET。首次启动会在 EXE 旁创建 `Compatibility/`、`Templates/`、`data/`、`themes/` 和宠物资源目录。

## 更新不会重置你的主题和设置

- 自动更新只替换 `Tessalume.exe`，不会删除 `data/`、`themes/`、个人图片、宠物备份或创作项目。
- 下载完成后必须通过 SHA-256 校验；新版本还要提交启动健康确认，否则自动恢复旧版。
- 更新前会保存上一版 EXE 与旧版可读取的配置快照，成功后仍保留一个手动恢复点。
- 从 2.1.1 开始，后续版本会优先下载上一正式版到新版本的增量包；基线或校验不匹配时自动改用完整 EXE。
- 即使浏览器将程序保存为 `Tessalume (1).exe` 或你手动改名，更新、重启和上一版本恢复仍会作用于当前这个 EXE。
- Codex 页面结构的小变化可以通过独立兼容包修复，不必重新下载完整软件。

从 2.0.2 升级到 2.1.0 或更新版本时，Schema 5 配置会先原样备份，再迁移为 Schema 7。已经使用 2.1.0 或更新版本的用户无需再次迁移；收藏、最近主题、亮暗图像参数、本地图片路径、动效/字号/密度、创作草稿和工作区记录都会保留，已经移出产品的旧方案字段不会继续写回。

## 本机优先与安全边界

- 主题应用只连接本机 `127.0.0.1` / `::1` 回环端口。
- 不修改 WindowsApps、`app.asar`、Codex 安装目录或 Codex 用户数据。
- 不读取、复制或上传 Codex 对话、日志、账号和设备信息。
- 只有检查软件更新与官方兼容包时会访问本仓库的 GitHub 服务。
- 导入主题与宠物资产时会校验文件清单、路径、体积和哈希；高级主题仍应只使用来源明确的脚本。

### 与 Codex++ 共存

Tessalume 会先查找已经运行的 Codex 页面，再决定是否自行启动 Codex。自动发现包含 Codex++ 默认使用的 `127.0.0.1:9229`，因此由 Codex++ 启动的窗口可以继续保留插件和用户脚本，同时由 Tessalume 应用主题。若其他宿主使用不同端口，可在“运行与诊断 → Codex 连接偏好”填写优先端口；留空即可恢复自动发现。

## 系统要求与当前边界

- Windows x64 与 Windows 版 Codex Desktop；当前没有 macOS、Linux 或 ARM64 构建。
- EXE 暂无商业代码签名，首次下载可能触发 Microsoft Defender SmartScreen；请只从本仓库下载并核对 SHA-256。
- 主题运行依赖 Codex Desktop 的本机调试端口；异常时请先打开“运行与诊断”查看当前端口或设置其他本机宿主的优先端口。

## 从源码构建

需要 Git、Node.js、.NET 8 SDK，以及用于主题图片优化的 Python 和 Pillow：

```powershell
powershell -ExecutionPolicy Bypass -File ".\一键构建EXE.ps1"
```

默认构建会将适合转换的内置 PNG 打包为 WebP，并生成主题卡片缩略图。需要保留原始格式和字节时，在构建命令末尾添加 `-KeepOriginalImages`。工作台导入的个人图片始终保留原始字节，扩展名按实际格式确定。

脚本会完成还原、格式检查、自动化测试、主题资源优化和 Windows x64 单文件发布，产物位于 `dist/portable-win-x64/`。

项目采用模块化单体结构：WPF 功能视图位于 `src/Tessalume.App/Features/`，主题、宠物、兼容、备份和更新核心位于 `src/Tessalume.Core/`，页面运行时位于 `src/Tessalume.App/Compatibility/Runtime/`，完整回归位于 `tests/`。

主题包契约见 [THEMING.md](THEMING.md)，版本变化见 [CHANGELOG.md](CHANGELOG.md)，隐私与安全边界见 [SECURITY.md](SECURITY.md)。

## 许可证

Tessalume 程序源码使用 [MIT License](LICENSE)，第三方软件组件见 [THIRD-PARTY-NOTICES](THIRD-PARTY-NOTICES.md)。内置主题与宠物涉及的第三方作品名称、角色形象和美术素材仍归原权利人所有，不因本项目许可证获得再授权。
