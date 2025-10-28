
## 编写约定

- 所有代理在回复交互、编写文档或撰写代码注释时，必须使用中文。
- 本文档及相关文件需以 UTF-8（无 BOM）编码保存；不要使用Powershell读写文件，而是使用wsl来查看和编辑文件，避免出现乱码。构建在Powershell中用dotnet build构建。
- 行尾统一使用 Unix 风格换行符 `\n`。

## 架构概览

- 启动流程：`App` 在 `OnStartup` 中同步加载 `ConfigManager`，生成 `UserConfig`，再按顺序装配 `HistoryStore`、`SearchHub`、`HotkeyService`、`TrayService`，最后交给 `AppBootstrapper` 完成同步初始化。
- 核心服务：`ConfigManager` 负责 JSON 配置读写，`HistoryStore` 负责历史记录持久化占位实现，`SearchHub` 聚合各 `SourceAdapter`（首期接入 `EverythingAdapter`），`RankingService` 基于历史权重进行排序，`CommandRouter` 预留命令前缀扩展位。
- 平台集成：`HotkeyService` 封装全局热键注册（后续补 Win32 调用），`TrayService` 驻留托盘并暴露菜单事件，`AutoLaunchHelper` 预留开机自启开关。
- 界面层：`LauncherViewModel` 控制查询、结果列表与 UI 交互，`MainWindow` 提供输入框和结果列表样式，窗口失焦自动隐藏。

## 主要代码骨架

- `Bootstrap/AppBootstrapper`：负责调用 `HistoryStore.Initialize`、`TrayService.Initialize`、`HotkeyService.Register` 与 `SearchHub.InitializeAsync`。
- `Configuration/*`：`ConfigPaths` 统一定义配置和数据库路径，`ConfigManager` 负责 JSON 序列化与默认配置生成，`UserConfig` 描述窗口、热键、搜索与启动选项。
- `History/HistoryStore`：当前使用内存字典占位，后续替换为 SQLite；提供 `RecordLaunch` 与 `CaptureSnapshot`。
- `Search/*`：`SearchEntry`、`SearchRequest`、`RankingService`、`CommandRouter`、`SearchHub`、`EverythingAdapter` 构成搜索管线，预留后续接入多数据源和命令路由。
- `Platform/*`：`HotkeyService`（监控配置更新并重注册）、`TrayService`、`AutoLaunchHelper` 初步搭建平台能力。
- `Ui/LauncherViewModel`：异步触发 `SearchHub` 查询并更新 `Results` 集合，`MainWindow` 绑定界面元素。

## 后续待办

- 接入 Everything SDK 的真实调用与结果映射。
- 完成 SQLite 历史数据库结构、迁移策略以及与排序的结合。
- 实现 Win32 全局热键、托盘菜单、开机自启等平台能力。
- 为命令前缀和多搜索源设计注册机制，并补充基础命令（例如 `g` 跳转网络搜索）。
- 根据体验目标完善 UI 动效、候选项导航、失焦延时隐藏等细节。
