# Tessalume 旗舰主题模板 1.0

在仓库根目录运行以下命令。脚手架使用共享模板 1.0，主题只需定义角色专属的素材、文案、配色和动效。

## 在源码仓库中创建

```powershell
python .agents/skills/author-tessalume-theme/scripts/scaffold_theme.py `
  --repo-root . `
  --directory my-theme `
  --id creator.my-theme `
  --name "My Theme" `
  --namespace myt
```

默认 11 张，三张人物卡共享。仅明确要求三卡分图才加 `--split-cards`，得到 14 张的资源映射和暗色样式。先按[验收表](../.agents/skills/author-tessalume-theme/references/flagship-completeness.md)编号审图。

## 配置主题

1. 替换 `assets/placeholder.svg`，并在 `manifest.json` 中为亮暗横幅、侧栏、
   聊天背景、记忆卡和三张角色卡分别声明资源。
2. 修改 `manifest.json` 的角色文案。
3. 在 `artwork-defaults.json` 中填写首页横幅、左栏图片、聊天背景的亮暗六槽
   推荐构图、效果、遮罩和可选相对动效；每槽继续引用 manifest 中同名原图。
4. 在 `skin.css` 的固定章节中修改配色、文字、角色纹样、卡片和独立装饰动效。
   不得在 CSS 中引用六张可调图片或写入其裁切、滤镜、透明度、遮罩与图片动画。
5. 不要改动 `data-theme-role`、`data-theme-part`、主次优先级或
   `templateVersion: "1.0"`。
6. 不要把共享几何复制回 `skin.css`；尺寸与位置由运行时的
   `theme-template-v1.css` 统一提供。
7. 一键构建会回写本地开发版已保存的构图和效果。主题无需填写作者和版本号。

## 校验

```powershell
python .agents/skills/author-tessalume-theme/scripts/sync_template_geometry.py `
  --check themes/my-theme

python .agents/skills/author-tessalume-theme/scripts/validate_theme_contract.py `
  --repo-root . themes/my-theme
```

主题只能使用包内已声明资源，不要加入远程图片、网络请求或本机绝对路径。

完整结构与尺寸表见
`.agents/skills/author-tessalume-theme/references/template-v1.md`。

## 加载与分发

- 每个主题放在 `themes/` 的一个直接子目录，入口和资源路径由 [manifest.json](manifest.json) 声明。使用本地相对路径，单个资源上限为 25 MiB，资源合计上限为 100 MiB。
- 主题使用 `advanced` 类型。在 `mount` 中调用一次 `context.mountCanonicalTheme(...)`。共享运行时负责路由、页面标记、布局和清理。额外资源通过 `context.addCleanup` 登记释放。
- [构图文件](artwork-defaults.json) 分别保存亮暗模式的推荐值。任务卡和记忆卡可以单独调整。检查[清单格式](../schemas/theme-manifest-v2.schema.json)和[构图格式](../schemas/theme-artwork-defaults-v1.schema.json)时，保留模板声明及数据格式标记。
- 本地开发版包含所有源码主题。发布版首装爱弥斯、安娜、心和穗穗，其他主题按需下载。导入单个主题时可使用完整目录或 ZIP，清单放在压缩包根目录或唯一的一级目录内。
