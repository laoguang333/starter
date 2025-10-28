
## 编写约定

- 所有代理在回复交互、编写文档或撰写代码注释时，必须使用中文。
- 本文档及相关文件需以 UTF-8（无 BOM）编码保存；不要使用Powershell读写文件，而是使用wsl来查看和编辑文件，避免出现乱码。构建可以使用build.py脚本。
- 行尾统一使用 Unix 风格换行符 `\n`。

## 架构概览

- 启动流程：`App` 在 `OnStartup` 中同步加载 `ConfigManager`，生成 `UserConfig`，再按顺序装配 `HistoryStore`、`SearchHub`、`HotkeyService`、`TrayService`，最后交给 `AppBootstrapper` 完成同步初始化，并在启动时同步应用开机自启与热键配置。
- 核心服务：`ConfigManager` 负责 JSON 配置读写，`HistoryStore` 负责历史记录占位实现，`SearchHub` 聚合多个 `SourceAdapter`（包含 `LocalIndexAdapter`、`EverythingAdapter` 与 `WebSearchAdapter`），`RankingService` 基于历史权重与来源加权排序，`CommandRouter` 解析命令前缀与参数。
- 平台集成：`HotkeyService` 通过隐藏消息窗口注册系统热键（默认 `Alt+Space`），`TrayService` 驻留托盘并暴露菜单事件，`AutoLaunchHelper` 通过 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 管理开机自启，`ResultLauncher` 使用 `Process.Start` 启动文件或 URL 并回写历史。
- 界面层：`LauncherViewModel` 控制查询、结果列表与 UI 交互，支持键盘上下移动选中项、回车/双击触发启动；`MainWindow` 为无边框置顶窗口，包含圆角搜索框、动态结果列表及空态提示，失焦自动隐藏。

## 主要代码骨架

- `Bootstrap/AppBootstrapper`：负责调用 `HistoryStore.Initialize`、`TrayService.Initialize`、`HotkeyService.Register` 与 `SearchHub.InitializeAsync`。
- `Configuration/*`：`ConfigPaths` 统一定义配置和数据库路径，`ConfigManager` 负责 JSON 序列化与默认配置生成，`UserConfig` 描述窗口、热键、搜索与启动选项。
- `History/HistoryStore`：当前使用内存字典占位，后续替换为 SQLite；提供 `RecordLaunch` 与 `CaptureSnapshot`。
- `Search/*`：`SearchEntry`、`SearchRequest`、`RankingService`、`CommandRouter`、`SearchHub` 以及 `Search/Local`、`Search/Everything`、`Search/Web` 下的适配器，实现可扩展的搜索数据源聚合。
- `Search/Local`：`LocalIndexLoader` 在启动阶段同步缓存桌面/公共桌面/开始菜单目录（支持 JSON 配置覆写），`LocalIndexAdapter` 基于缓存执行多维度匹配并输出本地结果。
- `Platform/*`：`HotkeyService`（Win32 全局热键注册与配置监听）、`TrayService`、`AutoLaunchHelper`（注册表 Run 项）、`ResultLauncher` 等平台能力。
- `Ui/LauncherViewModel`：异步触发 `SearchHub` 查询并更新 `Results` 集合，维护 `SelectedResult`、`HasResults` 与输入态标记，配合 UI 完成上下导航与空态展示。
- `launcher-cli`：提供命令行入口（search/reindex）验证搜索与索引逻辑，方便在无 UI 场景调试。
- `build.py`：跨平台 Python 工具脚本，封装 `dotnet build` 及 `launcher-cli` 的常用子命令。

## 命令扩展设计

- `CommandRouter` 解析前缀并回传 `CommandDescriptor`，同时保留原始输入与命令参数。
- `SearchHub` 始终使用原始输入派发给所有搜索源，同时为命中命令的适配器传入 `CommandPrefix` 与命令参数，再由 `WebSearchAdapter` 等命令型适配器生成额外条目。
- `RankingService` 通过来源加权（桌面/开始菜单、Web、Everything 等）保证显式命令结果优先级，同时不影响本地与 Everything 的检索。
- 新增命令扩展时仅需注册 `CommandDescriptor` 并实现对应适配器，无需修改核心搜索流程，可继续扩展内部动作（如 `settings`、`recent`）或更多网页搜索。

## 后续待办

- 完成 SQLite 历史数据库结构、迁移策略以及与排序的结合。
- 根据体验目标完善 UI 动效、候选项导航、失焦延时隐藏等细节。
- 设计搜索懒加载/分页方案（滚动追加、Everything 按偏移增量查询），避免一次查询受 `MaxResults` 限制。
- 发现问题及时补充 `issuetrack.md`，记录原因与解决方案(新问题添加在开头），便于后续回溯。
- 扩充 `build.py`/`launcher-cli` 的子命令，逐步覆盖更多后台能力的快速验证。

## 开发脚本

- 构建：`python build.py build [-c Release] [--no-restore]`
- CLI 搜索：`python build.py cli search <关键词...>`
- CLI 重建索引：`python build.py cli reindex [--print N]`
- 透传自定义参数：`python build.py cli raw <launcher-cli 参数>`

脚本会自动在 Windows 与 WSL/类 Unix 环境定位 `dotnet` 可执行文件，无需额外配置。
