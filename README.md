# Tessalume · 万棱流光

在 Windows 上为 Codex Desktop 换一套角色主题。你可以分别设置亮色和暗色的聊天背景、侧栏和卡片，也可以用悬浮窗快速切换主题或恢复 Codex 默认外观。

**[下载 Tessalume.exe](https://github.com/lyc1uckYoo/tessalume/releases/latest/download/Tessalume.exe)** · [发布页与校验文件](https://github.com/lyc1uckYoo/tessalume/releases/latest) · [更新记录](CHANGELOG.md) · [反馈问题](https://github.com/lyc1uckYoo/tessalume/issues/new?template=bug-report.yml)

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="themes/aemeath-star-voyage/assets/hero-dark.png">
  <img alt="爱弥斯 · 星海远航，随系统亮暗模式展示首页横幅原画" src="themes/aemeath-star-voyage/assets/hero-light.png">
</picture>

## 第一次使用

1. 准备 **Windows x64** 和 **Codex Desktop**。将 `Tessalume.exe` 放到一个可写的独立文件夹，双击运行。无需另装 .NET。
2. 打开「主题画廊」，选择随程序提供的 **爱弥斯 · 星海远航**，点击「应用主题到 Codex」。首次启动不会自动改变 Codex 外观。
3. 想换其他角色时，打开「获取主题」。可以先看预览和下载大小，再点「下载」，也可以用「全部下载」补齐缺少的主题。

**v2.4.0** 更新了爱弥斯的亮暗首页、聊天背景、侧栏和角色卡片，并修复了长会话下打开模型与推理强度菜单时的[卡顿问题](https://github.com/lyc1uckYoo/tessalume/issues/6)。

## 按需下载，离线使用

<picture>
  <source media="(prefers-color-scheme: dark)" srcset=".github/assets/screenshots/tessalume-dark.png">
  <img alt="获取主题页面，包含主题预览、下载大小、单独下载与全部下载" src=".github/assets/screenshots/tessalume-light.png">
</picture>

| 想做什么 | 操作 |
|---|---|
| 节省空间 | 在「主题画廊」删除暂时不用的主题。以后可重新下载，爱弥斯可直接离线恢复。 |
| 取消下载 | 点击「取消」。已经安装的主题会保留，下次「全部下载」会跳过它们。 |
| 在离线电脑上使用 | 从同版本发布页下载需要的 `theme-*.zip`，复制到目标电脑，在「获取主题」中导入 ZIP。已安装的主题可以离线应用。 |
| 快速切换 | 收藏常用主题，使用悬浮窗切换。按住浮窗的主题名称拖动，重新打开时会恢复上次的位置。 |
| 恢复原界面 | 使用「恢复默认」停止应用主题，无需删除主题包。 |

程序会核对官方下载包的大小、SHA-256 和主题 ID。手动导入的高级主题包含会在 Codex 页面运行的 JavaScript，请只导入可信来源的文件夹或 ZIP。

## 换图与阅读设置

- **角色图库** 支持搜索、收藏和批量导入。选择图片后指定主题、使用位置和亮暗模式，预览满意再应用。导入会保留原始文件，无需手动转成 WebP。
- **图像工作台** 支持拖放换图、拖动取景、滚轮缩放、滤镜和遮罩。可调整首页横幅、侧栏、聊天背景、左侧角色卡、右侧主副卡和记忆卡。可用位置取决于主题。
- **显示偏好** 可按主题调整动效、正文字号和界面密度。只想撤销某一处换图时，选择「恢复此位置原图」，其他位置和另一种亮暗模式会保留。

## Codex 宠物

首次打开「宠物画廊」时准备宠物资源。可预览飞行雪绒、菲比啾比和清宵的动作，安装后到 Codex 的 **Settings → Pets** 中选择。安装、修复和卸载只处理当前用户的受管宠物，覆盖前会备份。宠物由 Codex 显示，无需独立桌宠进程。

## 升级与备份

- **从旧版本升级** 时，退出 Tessalume，在原目录替换 EXE。旧主题不会自动删除。想释放空间，可以在画廊里逐个删除。
- 程序旁边的 `themes/` 保存已安装主题，`data/` 保存配置与个人图片。换电脑前可用「更新与数据」备份，按需勾选包含导入主题。
- v2.4.0 移除了创作项目中心和工作区导出。升级时会备份旧版配置，外部项目文件不会被删除。已有主题仍可导入使用，主题格式见 [THEMING.md](THEMING.md)。
- 更新优先使用可用的增量包，校验失败时回退到完整 EXE。页面适配也可通过独立兼容补丁更新。

## 本机优先与安全边界

- 主题应用只连接本机 `127.0.0.1` / `::1` 回环端口。
- 不修改 WindowsApps、`app.asar`、Codex 安装目录或 Codex 用户数据。
- 不读取、复制或上传 Codex 对话、日志、账号和设备信息。
- 只有获取官方主题、检查软件更新与官方兼容包时会访问本仓库的 GitHub 服务。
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

官方主题包输出在 `dist/theme-packs/`，正式发布时与 EXE 一同上传到对应版本的 GitHub Release。本地构建优先读取相邻目录的包，校验与在线下载相同。

默认构建会将适合转换的内置 PNG 打包为 WebP，并生成主题卡片缩略图。需要保留原始格式和字节时，在构建命令末尾添加 `-KeepOriginalImages`。工作台导入的个人图片始终保留原始字节，扩展名按实际格式确定。

添加 `-FullValidation -NoLaunch` 可运行完整测试与主题包安装验证，并跳过启动。构建会覆盖便携输出，请将日常数据保存在独立目录。EXE 位于 `dist/portable-win-x64/`。

项目采用模块化单体结构：WPF 功能视图位于 `src/Tessalume.App/Features/`，主题、宠物、兼容、备份和更新核心位于 `src/Tessalume.Core/`，页面运行时位于 `src/Tessalume.App/Compatibility/Runtime/`，完整回归位于 `tests/`。

主题包契约见 [THEMING.md](THEMING.md)，版本变化见 [CHANGELOG.md](CHANGELOG.md)，隐私与安全边界见 [SECURITY.md](SECURITY.md)。

## 许可证

Tessalume 程序源码使用 [MIT License](LICENSE)，第三方软件组件见 [THIRD-PARTY-NOTICES](THIRD-PARTY-NOTICES.md)。内置主题与宠物涉及的第三方作品名称、角色形象和美术素材仍归原权利人所有，不因本项目许可证获得再授权。
