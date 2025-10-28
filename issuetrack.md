# Issue Track

## 2025-10-28 控制台 Ctrl+C 无法退出
- **问题描述**：通过 PowerShell/命令行启动 WPF 启动器时，按下 Ctrl+C 无法终止进程。主窗口虽然隐藏，但进程仍常驻，导致调试与自动化测试受阻。
- **原因分析**：应用采用 WinExe 输出类型，默认不会附着到父控制台；未调用 `AttachConsole` 导致无法收到终止信号，现有的 `Console.CancelKeyPress` 事件不生效。
- **解决方案**：启动时调用 `ConsoleHost.TryAttachToParentConsole()`，显式将 WinExe 进程附着到父控制台。并在 `ConsoleHost` 中通过 P/Invoke `AttachConsole` 与 `DefaultDllImportSearchPaths` 确保安全。结合已存在的终止事件挂钩，可正确响应 Ctrl+C 并执行 `Shutdown()`。
