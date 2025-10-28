
## 编写约定

- 所有代理在回复交互、编写文档或撰写代码注释时，必须使用中文。
- 本文档及相关文件需以 UTF-8（无 BOM）编码保存；不要使用Powershell读写文件，而是使用wsl来查看和编辑文件，避免出现乱码。构建可以使用build.py脚本。
- 行尾统一使用 Unix 风格换行符 `\n`。

## 架构概览

- 启动流程：`App` 在 `OnStartup` 中同步加载 `ConfigManager`，生成 `UserConfig`，再按顺序装配 `HistoryStore`、`SearchHub`、`HotkeyService`、`TrayService`，最后交给 `AppBootstrapper` 完成同步初始化。
- 核心服务：`ConfigManager` 负责 JSON 配置读写，`HistoryStore` 负责历史记录持久化占位实现，`SearchHub` 聚合多个 `SourceAdapter`（现已包含 `LocalIndexAdapter` 与 `EverythingAdapter`），`RankingService` 基于历史权重进行排序，`CommandRouter` 预留命令前缀扩展位。
- 平台集成：`HotkeyService` 封装全局热键注册（后续补 Win32 调用），`TrayService` 驻留托盘并暴露菜单事件，`AutoLaunchHelper` 预留开机自启开关。
- 界面层：`LauncherViewModel` 控制查询、结果列表与 UI 交互，支持键盘上下移动选中项；`MainWindow` 为无边框置顶窗口，包含圆角搜索框、动态结果列表及空态提示，失焦自动隐藏。

## 主要代码骨架

- `Bootstrap/AppBootstrapper`：负责调用 `HistoryStore.Initialize`、`TrayService.Initialize`、`HotkeyService.Register` 与 `SearchHub.InitializeAsync`。
- `Configuration/*`：`ConfigPaths` 统一定义配置和数据库路径，`ConfigManager` 负责 JSON 序列化与默认配置生成，`UserConfig` 描述窗口、热键、搜索与启动选项。
- `History/HistoryStore`：当前使用内存字典占位，后续替换为 SQLite；提供 `RecordLaunch` 与 `CaptureSnapshot`。
- `Search/*`：`SearchEntry`、`SearchRequest`、`RankingService`、`CommandRouter`、`SearchHub` 以及 `Search/Local` 下的本地索引实现与 `Search/Everything` 占位，实现可扩展的搜索数据源聚合。
- `Search/Local`：`LocalIndexLoader` 在启动阶段同步缓存桌面/公共桌面/开始菜单目录（支持 JSON 配置覆写），`LocalIndexAdapter` 基于缓存执行多维度匹配并输出本地结果。
- `Platform/*`：`HotkeyService`（监控配置更新并重注册）、`TrayService`、`AutoLaunchHelper` 初步搭建平台能力。
- `Ui/LauncherViewModel`：异步触发 `SearchHub` 查询并更新 `Results` 集合，维护 `SelectedResult`、`HasResults` 与输入态标记，配合 UI 完成上下导航与空态展示。
- `launcher-cli`：提供命令行入口（search/reindex）验证搜索与索引逻辑，方便在无 UI 场景调试。
- `build.py`：跨平台 Python 工具脚本，封装 `dotnet build` 及 `launcher-cli` 的常用子命令。

## 后续待办

- 接入 Everything SDK 的真实调用与结果映射。
- 完成 SQLite 历史数据库结构、迁移策略以及与排序的结合。
- 实现 Win32 全局热键、托盘菜单、开机自启等平台能力。
- 为命令前缀和多搜索源设计注册机制，并补充基础命令（例如 `g` 跳转网络搜索）。
- 根据体验目标完善 UI 动效、候选项导航、失焦延时隐藏等细节。
- 发现问题及时补充 `issuetrack.md`，记录原因与解决方案(新问题添加在开头），便于后续回溯。
- 扩充 `build.py`/`launcher-cli` 的子命令，逐步覆盖更多后台能力的快速验证。

## 开发脚本

- 构建：`python build.py build [-c Release] [--no-restore]`
- CLI 搜索：`python build.py cli search <关键词...>`
- CLI 重建索引：`python build.py cli reindex [--print N]`
- 透传自定义参数：`python build.py cli raw <launcher-cli 参数>`

脚本会自动在 Windows 与 WSL/类 Unix 环境定位 `dotnet` 可执行文件，无需额外配置。
