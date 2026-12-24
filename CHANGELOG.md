# 更改日志

本文件记录 BetterJoy Direct 从上游基线开始的用户可见变化。`Direct 0.7.0` 起的公开版本同时使用对应 GitHub 标签；更早条目保留为开发里程碑。

上游基线：Davidobot/BetterJoy `b6715638a3ed1084f8968e8cafebbc6fe2ed0096`。

## [Unreleased]

- 界面语言默认跟随 Windows 显示语言（`UiLanguage=auto`）：中文系统显示中文，其他语言显示英文。仍可用语言按钮或 `UiLanguage` 手动指定，手动选择优先。
- 界面文字移到 `BetterJoyForCemu/Strings/*.resx`（每种语言一个文件，嵌入程序，无额外依赖）。新增语言只需添加一个 `.resx` 文件；缺少的文本回退到英文。现有语言：简体中文、繁體中文、English、Español、Português (Brasil)、Français、Deutsch、Italiano、Русский、日本語、한국어；语言按钮改为下拉框。英文“Gentle locate”按钮改为“Locate”。

- The interface language now follows the Windows display language by default (`UiLanguage=auto`): Chinese systems get Chinese, every other language gets English. The language button or the `UiLanguage` setting still overrides it, and an explicit choice always wins.
- UI text now lives in `BetterJoyForCemu/Strings/*.resx` (one file per language, embedded in the exe, no extra dependency). Adding a language only needs one more `.resx` file; missing texts fall back to English. Bundled languages: English, 简体中文, 繁體中文, Español, Português (Brasil), Français, Deutsch, Italiano, Русский, 日本語, 한국어; the language button is now a drop-down. The English “Gentle locate” button is now “Locate”.

## [Direct 0.7.5] - 2026-12-06

- 修复部分 Switch Pro 手柄在校准异常时，虚拟 Xbox 摇杆静置却偏到半程的问题。正常的摇杆和陀螺仪校准继续生效。
- 改善部分 Switch 模式 USB 接收器的连接兼容性，修复输入计数器不变时的误重连。持续收到有效输入但读不到校准的 USB 接收器仍可使用按键和摇杆，此时陀螺仪停用。
- 连接诊断记录设备、报告计数和校准回退原因。

- Fixed a half-range virtual stick offset on some Switch Pro controllers with invalid stick calibration. Valid stick and motion calibration remain active.
- Improved compatibility with some Switch-mode USB receivers, including spurious reconnects when the input counter stays fixed. A USB receiver that streams valid input without returning calibration supports buttons and sticks in fallback mode, with motion disabled.
- Connection diagnostics now report device information, input counters, and calibration fallback reasons.

## [Direct 0.7.4] - 2026-10-20

### 界面

- 作者卡片明确显示“作者”和“B站：蓝大丶”，版本号独立显示，GitHub 下方提供视频入口；支持中英文界面。
- 底部增加“更新说明”入口，无需发现新版本即可查看更新步骤。

### 更新说明

- 更新弹窗、中英文 README 和随包指南统一说明：完全退出后可直接解压覆盖原目录；备份和新文件夹为可选方案。明确提示 `.config` 可能恢复默认，独立 `settings` 会保留。

## [Direct 0.7.3] - 2026-10-20

### 新增

- 右上角显示 Direct 作者、统一的产品版本和 GitHub 仓库链接，并提供异步“检查更新”；正常启动可自动检查一次，底部开关支持保存。
- GitHub 正式 Release 更新提醒附带下载、备份配置、解压和迁移说明；网络失败可重试，关闭窗口会取消请求，诊断/预览不触发自动检查。
- 产品版本统一标识为 `0.7.3`，修正程序集与文件版本仍为上游 `1.0.0.0` 的不一致；54 项更新回归与真实公开 API 请求通过。

- 主界面加入 Nintendo（按字母）/ Xbox（按位置）布局切换，立即应用到所有已连接手柄并保存；沿用 `SwapAB` / `SwapXY`，保留已有混合自定义配置。
- 连接诊断按手柄记录有效 HID 报告间隔、同步输出提交和震动写入耗时，并附带震动与 Motion Server 设置。随包 `Capture-Diagnostics.cmd` 提供 30 秒采集入口。

### 修复

- 震动反馈改为线程安全的最新状态交换，避免回调与轮询并发操作队列，并让停止指令替换待发送的陈旧震动；相同状态不再重复写入。
- 此处修复的是可复现的队列行为；双 Pro 蓝牙卡顿尚未完成实体硬件验证，不宣称解决所有适配器或上游延迟问题。

### 验证

- 405 项输入、布局、并发震动与计时检查通过；59 组双语文案、即时切换与保存、缩放和托盘行为检查通过；连续 3 轮虚拟 Xbox 生命周期通过。
- 震动回归先在旧实现上失败（停止指令被历史状态阻挡），新版通过。中英文默认尺寸预览已检查，紧凑窗口布局由 UI 回归验证。

## [Direct 0.7.2] - 2026-10-19

### 修复

- USB 手柄在 BetterJoy Direct 启动前已经连接时，初始化会跳过队列中先到达的普通 `0x30` 输入帧；若持续收到有效输入帧，则复用已建立的 USB 会话，不再反复重置。
- 已知 Nintendo VID/PID 即使没有 HID 序列号也会进入枚举；传输类型结合蓝牙路径、Nintendo 的 USB 标识和序列号形态判断。
- 中立输入门只检查共享字节的真实按钮位 `0x3F`，忽略 USB Pro 在空闲帧中持续设置的 `0x80` 有线状态位；USB 手柄不再永久停留在“未就绪”。
- USB 写入按 Windows `hidapi` 的正返回值判定成功，兼容其返回完整 64 字节 HID 报告长度的行为；`0x04` 启动流命令不再错误等待并不存在的 `0x81` 响应，真实失败、读取失败和握手超时仍会报告具体命令及 HID 错误。

### 验证

- 输入回归扩展到 363 项，覆盖空序列号、蓝牙路径优先级、非标准 USB 序列号、2/64 字节写入返回值、已建立输入流阈值、USB `0x80` 状态位、普通输入帧、错误命令号和短响应。
- Windows x64 构建、38 项界面/行为检查和连续 3 轮虚拟 Xbox 生命周期检查通过。
- 实体 Switch Pro USB 诊断确认枚举、已建立会话复用、`IMU_DATA_OK`、中立门就绪和虚拟 XInput 槽位 0；10 秒内处理包从 165 增至 2346，未出现掉线循环。自动动作采样未记录逐键、逐轴变化；随后用户已完成手动测试并确认发布。

## [Direct 0.7.1] - 2026-09-28

### 改进

- Windows x64 发布包加入上游提供、由 Nefarius Software Solutions e.U. 签名的 ViGEmBus `1.17.333.0` x64 安装程序及双语说明，并在构建时校验固定 SHA-256。
- 启动时检测不到 ViGEmBus 会先显示双语说明；只有用户确认后才启动交互式安装程序和 Windows UAC，绝不静默安装。
- 安装成功后立即重试驱动连接；需要重启、安装失败、UAC 取消和安装包缺失均有明确反馈。
- 缺驱动时禁止重新创建虚拟 Xbox/DS4 输出，避免配对切换路径触发空引用。

### 文档与验证

- 中英文 README、功能文档和随包说明同步记录驱动版本、维护状态、权限边界、安装步骤与 SHA-256。
- UI 回归扩展到 38 组双语文案，并增加安装路径解析以及随包 MSI 签名、哈希与归档完整性检查。
- 当前机器已安装 ViGEmBus，因此未实际执行“无驱动机器首次安装”和 UAC 交互流程。

## [Direct 0.7] - 2026-09-08

### 简化

- 删除容易误解的“启用自定义键鼠绑定”开关和现代界面的“按键映射”入口。
- 删除旧键盘/鼠标事件发射、全局键鼠监听和 `EnableDesktopInput` 配置；普通按键与摇杆始终保持标准 Xbox/XInput 输出。
- 陀螺仪鼠标成为独立模式，无需额外开关；Steam 的 Capture→F12、Home→Shift+Tab 快捷键继续由独立开关控制。

### 验证

- 输入回归确认旧运行时选项和键鼠发射方法已不存在，旧 `key_` / `mse_` 绑定不会覆盖 Steam 快捷键。
- 界面回归确认旧开关与映射按钮均未暴露，同时保留 Steam 和陀螺仪运行时切换。

## [Direct 0.6] - 2026-09-08

### 修复

- 默认客户区恢复为 `900×700`；真正需要恢复的是内部组件比例，而不是窗体宽高比。
- 标题、状态、手柄卡片、操作栏、快捷设置和底栏按原 `980×820` 界面约 85% 等比缩放。手柄卡片不再被压扁，操作区不再占用两行高度。

### 验证

- 界面回归改为约束内部区域之间的比例，并继续验证默认尺寸、缩放范围和托盘恢复顺序。
- 中英文 `900×700` 默认界面离屏渲染经过视觉检查。

## [Direct 0.5] - 2026-09-08

### 修复

- 默认客户区调整为 `860×720`，恢复与原 `980×820` 基本一致的纵横比，同时继续允许窗口缩放。
- 修复 Steam 快捷键开启时 Capture/Home 自定义键鼠映射被整体跳过的问题。有效的自定义映射现在按键级覆盖对应 Steam 默认键；关闭手柄键鼠映射时仍保留 F12/Shift+Tab。
- 修正陀螺仪映射摇杆的默认 Y 轴方向，并新增高级配置 `GyroStickInvertY` 供需要反转视角的游戏使用。

### 说明

- 陀螺仪转 XInput 摇杆仍受约 66 Hz 输出、游戏摇杆死区和视角加速度限制。低延迟需求可使用原始 IMU 模式；本地 Steam 游戏优先考虑 Steam Input 的原生 gyro-to-mouse。

### 验证

- 输入回归增加自定义映射优先级和陀螺仪 Y 方向检查。
- 界面回归增加原始纵横比约束。

## [Direct 0.4] - 2026-09-07

### 改进

- 默认客户区由 `980×820` 缩小为 `900×700`，最小窗口调整为 `760×620`；固定区域同步压缩，并允许操作按钮在窄窗口换行。
- 窗体统一使用可缩放边框、`GrowOnly` 自动尺寸策略和双缓冲。
- 精简托盘恢复路径：普通启动不再重复调用显示流程，恢复时不再重复设置边框和图标，并删除两个从未调用的 Win32 声明及无用引用。

### 修复

- 修复托盘恢复时先显示最小化窗体、再切换正常状态导致的白屏和二次布局。现在先准备窗口状态与任务栏属性，再显示、置前和激活。
- 修复原最小高度与默认高度仅相差 20 像素，造成窗口几乎无法向下缩小的问题。
- 紧凑布局保留完整中英文指南和操作按钮文字。

### 验证

- 新增窗口缩放范围与托盘首次可见状态回归；测试会确认窗口首次显示时已经处于正常状态并进入任务栏。
- 中英文 `900×700` 默认界面离屏渲染经过视觉检查。

## [Direct 0.3] - 2026-09-07

### 新增


- 主界面新增“手柄键鼠映射”开关。该开关只控制手柄生成的键盘、鼠标事件，不会禁用真实键盘或鼠标；切换后立即生效并保存。
- 主界面新增独立的“Steam 快捷键”开关，默认开启：Switch Pro Capture 发送 `F12`，Home 发送 `Shift+Tab`。
- Home/Capture 快捷键只在按下沿触发；长按不会连发。成对 Joy-Con 由左侧发送 Capture、右侧发送 Home，避免重复且保留两个物理按键。
- 主界面新增陀螺仪模式选择：关闭、映射左摇杆、映射右摇杆、映射鼠标。模式支持运行时切换并保存。
- 新增 `docs/FEATURES.zh-CN.md`，集中说明数据链路、功能、配置、限制和排错方式。

### 修复

- 修复 Home 只能输出 Xbox Guide、旧按键映射又无法表达组合键，导致无法可靠发送 Steam 默认 `Shift+Tab` 的问题。
- Steam 快捷键与普通手柄键鼠映射分离，截图和叠加层无需开启可能引起光标漂移的陀螺仪鼠标/旧桌面映射。
- Steam 快捷键开启时抑制虚拟 Xbox Guide，避免一次 Home 同时触发 Guide 和 `Shift+Tab`。
- 把 `GyroToJoyOrMouse` 从手柄创建时的固定值改为运行时选项，已连接手柄可以直接改变陀螺仪输出方式。
- 状态文案明确区分“真实键鼠”和“手柄键鼠映射”。

### 验证

- 341 项输入回归覆盖 HID 报文边界、重连释放门、摇杆校准、快捷键默认值、按下沿去重、Guide 抑制，以及成对 Joy-Con 的左侧 Capture / 右侧 Home 所有权。
- 35 组双语 UI 文案与运行时语言、桌面映射、Steam 快捷键、陀螺仪控件回归通过。
- 中英文界面离屏渲染经过视觉检查。

## [Direct 0.2] - 2026-09-06

### 新增


- 新增现代主界面：四个手柄卡片、蓝牙入口、Xbox 输入测试、连接日志、高级设置和直连指南。
- 新增 `English / 中文` 一键切换，主界面和托盘即时更新并保存语言选择。
- 新增可配置的定位震动参数和功能回归测试。

### 修复

- 定位震动由强度 `1.0`、持续 `300 ms` 调整为强度 `0.18`、持续 `120 ms`，频率调整为 `80/160 Hz`。
- 定位按钮增加防重入，连续点击不会叠加异步震动。
- 定位强度限制在 `0.05–0.25`，持续时间限制在 `60–180 ms`，异常配置不会恢复成过强震动。

### 验证

- 27 组中英文文案、双向切换及语言持久化回归通过。
- 中英文界面完成离屏渲染检查。

## [Direct 0.1] - 2026-09-05

### 新增


- 保留 Switch Pro USB/蓝牙 HID 输入，通过 ViGEmBus 在 Windows 中输出 Xbox 360 / XInput 设备，无需启动 Steam。
- 新增便携 x64 构建、固定版本 Roslyn/NuGet 恢复、自动化输入测试、虚拟 Xbox 输出测试和硬件诊断入口。
- 新增连接诊断记录和发布包完整性校验。
- 增加默认关闭的 BetterJoy 桌面输出边界，阻止旧 `settings` 中的截图、陀螺仪鼠标等映射绕过保护。

### 修复

- HID 输入只接受长度与布局匹配的 `0x30` 报文，拒绝短包、命令响应、重复时间戳和错误 report ID。
- 重连后先等待有效输入稳定并确认所有按键释放，避免唤醒时按下的 Capture/Home 被当作新操作。
- 校准 SPI 响应校验 report ID、确认位、地址和长度；失败后记录原因并等待下次扫描重试。
- 无效摇杆/IMU 校准不再产生随机轴值；没有有效输入超过 1.5 秒时，虚拟手柄立即归零并进入断线处理。
- 断开时等待采集线程结束后再关闭 HID，重连时避免重复订阅按钮事件。
- 修复 ViGEm 新设备首次全零报告可能保留 Windows 旧轴值的问题：XInput 槽位可读后发送一个低于标准死区的最小轴变化，再立即归零。
- ViGEmBus 不可用时不再继续创建虚拟输出对象，错误会进入连接日志。

### 验证

- 自动输入回归覆盖所有 256 个 report ID、短包、重复时间戳与回绕、唤醒释放、摇杆死区和无效校准。
- 虚拟 Xbox 输出连续 3 轮创建、移动、归零、断开通过。
- 实体 Switch Pro 蓝牙测试记录 704 个 XInput 样本、1 次物理断线和成功自动重连；末帧四轴归零且没有输出错误。

[Direct 0.5]: docs/FEATURES.zh-CN.md
[Direct 0.6]: docs/FEATURES.zh-CN.md
[Direct 0.7]: docs/FEATURES.zh-CN.md
[Direct 0.4]: docs/FEATURES.zh-CN.md
[Direct 0.3]: docs/FEATURES.zh-CN.md
[Direct 0.2]: docs/FEATURES.zh-CN.md
[Direct 0.1]: docs/direct-mode-decision.md
