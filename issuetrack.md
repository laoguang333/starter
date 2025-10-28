# Issue Track

## 2025-10-28 控制台 Ctrl+C 无法退出
- **问题描述**：通过 PowerShell/命令行启动 WPF 启动器时，按下 Ctrl+C 无法终止进程。主窗口虽然隐藏，但进程仍常驻，导致调试与自动化测试受阻。
- **原因分析**：应用采用 WinExe 输出类型，默认不会附着到父控制台；未调用 `AttachConsole` 导致无法收到终止信号，现有的 `Console.CancelKeyPress` 事件不生效。
- **解决方案**：启动时调用 `ConsoleHost.TryAttachToParentConsole()`，显式将 WinExe 进程附着到父控制台。并在 `ConsoleHost` 中通过 P/Invoke `AttachConsole` 与 `DefaultDllImportSearchPaths` 确保安全。结合已存在的终止事件挂钩，可正确响应 Ctrl+C 并执行 `Shutdown()`。

## 2025-10-28 UI 搜索无响应（重复 MainWindow）
- **问题描述**：主界面输入关键字无任何搜索结果，Live Visual Tree 显示两个 `MainWindow` 实例。
- **原因分析**：`App.xaml` 中保留 `StartupUri="MainWindow.xaml"`，WPF 框架在 `OnStartup` 前自动创建窗口，而 `OnStartup` 又手动创建第二个窗口并绑定 ViewModel，最终展示的是没有 DataContext 的那一份。
- **解决方案**：移除 `StartupUri`，完全由 `App.OnStartup` 管理窗口生命周期，确保只存在唯一 `MainWindow` 并正确绑定 ViewModel。
