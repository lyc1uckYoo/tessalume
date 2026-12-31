# 开发与验证

`Tessalume.Core` 独立于 WPF。`Tessalume.App/Features` 放功能页面和服务，`Shell` 负责窗口生命周期、导航和跨功能协调。Codex 页面适配见[兼容包说明](../src/Tessalume.App/Compatibility/README.md)。

在仓库根目录运行完整回归或单独生成首页截图。

```powershell
dotnet run --project tests/Tessalume.Tests -c Release -- --full
dotnet run --project tests/Tessalume.Tests -c Release -- --theme-library-snapshots "$PWD/artifacts/light.png" "$PWD/artifacts/dark.png"
```

更多专项测试和截图参数见 [TestSuite.Runner.cs](Tessalume.Tests/TestSuite.Runner.cs)。正式打包前按[构建说明](../README.md#从源码构建)执行一键构建。

## 浏览器回归

- 分屏和原生控件使用 `python tools/test-runtime-surfaces.py --output artifacts/qa/split-view`。需要 Chrome 或 Edge 和 Python 的 `websocket-client`。
- 模型菜单性能使用 `python tests/menu-performance.py`。先构建优化主题并安装 Python Playwright，需要 Edge 和 PowerShell 7。比较同一台机器上的结果。

两项检查均使用隔离浏览器页面。
