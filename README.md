<div align="center">
  <img src="src/Tessalume.App/Assets/Tessalume.png" width="80" alt="">
  <h1>Tessalume · 万棱流光</h1>
  <p>为 Windows 版 Codex Desktop 换上角色主题，单独调整每一处画面。</p>
  <p><strong><a href="https://github.com/lyc1uckYoo/tessalume/releases/latest/download/Tessalume.exe">下载 Windows x64 便携版</a></strong> · <a href="https://github.com/lyc1uckYoo/tessalume/releases/latest">发布文件与校验值</a> · <a href="CHANGELOG.md">更新记录</a> · <a href="https://github.com/lyc1uckYoo/tessalume/issues/new?template=bug-report.yml">反馈问题</a></p>
</div>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset=".github/assets/screenshots/tessalume-dark.png">
  <img src=".github/assets/screenshots/tessalume-light.png" alt="Tessalume 首页，当前选中爱弥斯 · 星海远航。底部可切换主题、恢复默认或应用到 Codex。">
</picture>

首页会记住你上次点选的角色。想看另一款主题，直接点底部缩略图即可。**只有点击「应用主题」才会把首页选择应用到 Codex**，所以你可以让首页停在爱弥斯，继续在 Codex 里使用安娜。

## 第一次使用

1. 准备好 Windows x64 和 Codex Desktop。把 [Tessalume.exe](https://github.com/lyc1uckYoo/tessalume/releases/latest/download/Tessalume.exe) 放进一个可写的独立文件夹，双击运行。无需安装 .NET 或下载源码。
2. 首次打开默认展示**爱弥斯 · 星海远航**。安娜、心、穗穗也已内置，四款主题都可以离线使用。上图展示的是已补充下载主题的图库。
3. 选择主题，点击右下角的「应用主题」。如果提示需要重启 Codex，请先保存更改，确认没有不能中断的任务，再继续。

想回到原来的界面，点「恢复默认」即可。主题包、收藏和个人图片会保留。

## 找到喜欢的主题

| 想做的事 | 在哪里操作 |
| --- | --- |
| 下载其他角色 | 点左栏「下载」或首页的「＋」，查看预览和文件大小，单独下载或选「全部下载」。取消后已装好的主题会保留。 |
| 腾出磁盘空间 | 在首页选择主题，点「删除主题」。以后可从「下载」重新获取。内置主题还可以在「诊断」中离线恢复。 |
| 在另一台电脑离线安装 | 从[发布页](https://github.com/lyc1uckYoo/tessalume/releases/latest)取同版本的 <code>theme-*.zip</code>，复制到目标电脑，在「下载」页点「导入 ZIP」。 |
| 快速切换 | 点卡片上的爱心收藏主题。打开左栏「浮窗」，按住主题名称即可拖动，位置会自动保存。 |
| 恢复上一次使用的主题 | 恢复默认后，可从浮窗切回上次实际应用的主题。浏览其他卡片不会覆盖这条记录。 |

## 把画面调到合适的位置

比如你喜欢当前主题的侧栏，只想换一张暗色聊天背景。

1. 在「工作台」选择「聊天背景」和「暗色」，确认顶部显示要编辑的主题。
2. 点「从图库选择图片」或「从本机选择」。也可以把图片拖到画布上。个人图片保留原始文件内容，不需要手动转成 WebP。
3. 拖动取景、滚轮缩放，按住「查看原图」对照。背景干扰阅读时，调整明暗或文字阅读遮罩。
4. 想保留图片重新取景，选「恢复推荐参数」。想连图片一起换回去，选「还原图片与效果」。其他位置和亮色设置不受影响。

首页横幅、左栏、聊天背景和角色卡片可以分别调整，可用位置取决于主题。常换图片可以先在「图库」批量导入、搜索和收藏。想改变聊天正文、侧栏字号、消息间距或动画强度，打开「偏好」。

## 宠物与启动

- **宠物**　进入「宠物」预览动作并安装，再到 Codex 的 **Settings → Pets** 选择。宠物由 Codex 显示。修复和卸载在 Tessalume 中完成。
- **开机启动**　在「设置 → 应用行为」中开启「登录 Windows 后自动启动」。开机启动和自动检查更新可以分别设置。

## 更新、备份和迁移

应用内可在「设置」检查更新。可用时优先下载增量包，页面兼容规则也能单独更新。手动升级前退出 Tessalume，在原文件夹替换 EXE，保留旁边的目录。

| 位置 | 内容 |
| --- | --- |
| <code>themes/</code> | 本机已安装的主题 |
| <code>data/</code> | 收藏、偏好、图片与调整记录等个人数据 |
| <code>data/logs/</code> | 用于排查问题的本机日志 |

换电脑前，打开「设置 → 备份用户数据」。需要连同导入的主题一起搬走时，勾选「包含用户主题」。将备份复制到新电脑，再点「恢复备份」。备份可能包含个人图片、本机路径和脚本，请妥善保管。

## 遇到问题

<details>
<summary>Codex 已经打开，为什么还提示重启？</summary>

Tessalume 需要连接本机 Codex 页面才能应用主题。打开「诊断」查看进程、连接端口和兼容性状态。若 Codex 由 Codex++ 启动，会自动尝试其默认端口 9229。使用其他端口时，在「Codex 连接偏好」填写端口并点「保存并检查」，留空可恢复自动发现。

</details>

<details>
<summary>下载失败或主题没有出现在首页</summary>

先检查程序所在文件夹是否可写、磁盘空间是否充足，以及能否访问 GitHub Releases。官方包会校验大小、SHA-256 和主题 ID。校验失败时请重新下载，或从对应版本的发布页获取 ZIP 后导入。手动放入主题目录后，可在下载页刷新本地主题库。

</details>

<details>
<summary>Codex 更新后出现错位或样式缺失</summary>

先在「设置」检查软件及兼容规则更新，再重新应用主题。仍有问题时可以先恢复默认，随后[提交问题](https://github.com/lyc1uckYoo/tessalume/issues/new?template=bug-report.yml)。请附上 Codex 与 Tessalume 版本、主题名称、亮暗模式、显示缩放比例和复现步骤。截图请遮住对话、账号和本机路径。

</details>

## 安全与隐私

Tessalume 通过本机回环连接应用主题，不改写 Codex 安装文件。下载官方主题、检查更新和获取兼容包需要访问 GitHub。诊断日志保存在本机，不会自动上传。

高级主题可以包含在 Codex 页面运行的 JavaScript，只导入可信来源的主题。程序目前没有商业代码签名，建议从本仓库发布页下载，并用 PowerShell 核对同一版本的 <code>SHA256SUMS.txt</code>。

~~~powershell
Get-FileHash .\Tessalume.exe -Algorithm SHA256
~~~

## 从源码构建

在 Windows x64 上准备 Git、PowerShell 7、[.NET 8 SDK](global.json)、Node.js 和 Python 3，在仓库根目录运行以下命令。

~~~powershell
python -m pip install Pillow
.\一键构建EXE.ps1 -FullValidation -NoLaunch
~~~

构建会完整覆盖 <code>dist/portable-win-x64/</code>，请勿将日常数据放在该目录。可选主题包生成在 <code>dist/theme-packs/</code>。构建会复用未变化的图片缓存，需要保留主题原始图片格式时可加 <code>-KeepOriginalImages</code>。

[主题开发](THEMING.md) · [安全说明](SECURITY.md) · [第三方组件](THIRD-PARTY-NOTICES.md) · [MIT 许可证](LICENSE)

程序源码采用 MIT 许可证。涉及第三方作品的名称、角色形象及美术素材归原权利人所有，源码许可证不授予这些素材的再使用权。
