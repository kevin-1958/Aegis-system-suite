# Aegis System Suite · 系统工具箱

> 单文件 Windows 系统工具箱：开关、入口、实时监控、蓝屏排查、软件与账户管理，全部收在一屏里。默认中文，可一键切英文。

![界面预览](docs/screenshots/预览.png)

**平台** Windows 10 1507+ / Windows 11 · **运行库** .NET Framework 4.5+（系统自带）· **体积** 单文件约 700 KB · **依赖** 无第三方 DLL

> ⚠️ 本项目包含「关闭防火墙 / 实时保护 / 系统更新」这类**降低系统安全性**的能力。仅在你自己的、或已获授权的设备上使用。详见 [SECURITY.md](SECURITY.md)。

---

## 目录

- [功能](#功能)
- [截图](#截图)
- [快速开始](#快速开始)
- [安全设计](#安全设计)
- [兼容性](#兼容性)
- [构建](#构建)
- [技术细节](#技术细节)
- [代码签名](#代码签名)
- [测试](#测试)
- [已知限制](#已知限制)
- [免责声明](#免责声明)
- [许可](#许可)

---

## 功能

### 左栏 · 快捷开关

| 开关 | 说明 | 实现 |
| --- | --- | --- |
| 系统更新 | 恢复 / 按 1、7、30、180 天暂停 / 永久禁用 | `wuauserv`、`UsoSvc` 启动类型 + `NoAutoUpdate` 策略；暂停写 `WindowsUpdate\UX\Settings` 的 `PauseUpdatesExpiryTime` 等键，到期由系统自动恢复 |
| Windows 防火墙 | 域 / 专用 / 公用 三档一起开关 | `netsh advfirewall` 优先，失败回退 PowerShell |
| 实时保护 | Defender 实时监控开关 | `Set-MpPreference`，失败回退注册表 `DisableRealtimeMonitoring` |
| 电源模式 | 节能 / 平衡 / 高性能 分段切换 | `powercfg /setactive`，方案缺失时自动复制 |
| 快速启动 | 休眠文件 + `HiberbootEnabled` | `powercfg /hibernate on` + 注册表 |
| 文件扩展名 | 资源管理器显示后缀 | `HKCU\...\Advanced` 的 `HideFileExt` + `SHChangeNotify` |
| 全盘索引 | Windows Search（WSearch）开关 | 服务启动类型 + 轮询 `sc query` 确认状态 |

系统更新那一行下方还有一行**实时状态**：`更新已开启` / `已暂停 N 天（到期自动恢复）` / `已永久禁用（服务已停止）`，绿 / 琥珀 / 红三色区分。

### 左栏 · 电源模式

「电源模式」标题下方是 **电源设置** 按钮，打开三行挡位：

| 行 | 挡位 |
| --- | --- |
| 休眠 | 从不 / 5 / 10 / 30 分钟 / 1 / 2 小时 |
| 关闭屏幕 | 从不 / 1 / 5 / 10 / 30 分钟 / 1 小时 |
| 锁屏 | 从不 / 1 / 5 / 10 / 30 分钟 / 1 小时 |

选中项加粗变蓝，顶部实时显示当前值。另附「立即锁屏」。

### 左栏 · 蓝屏板块

- 转储状态：类型（小 / 完整 / 内核 / 自动）、Minidump 路径、MEMORY.dmp 是否存在、文件数量
- 一键切换 `小转储（256KB）` 或 `完整转储`，写入 `CrashControl` 并回读校验
- `Minidump` / `MEMORY` 按钮直接定位文件或目录
- `WinDbg`：已安装则直接打开；未安装会弹出安装向导（Microsoft Store 产品页 / 官方 `.msix` 下载页 / 我已装好刷新），按钮下方常显安装状态与版本号
  > 商店版 WinDbg 是 MSIX 包，**以管理员身份运行 `winget install` 经常装不上**（包无法注册到当前用户），所以改成「商店页 + 官方 msix」两条路，装完点一次刷新即可；检测同时走 `Get-AppxPackage` 与 `Windows Kits` 文件路径，避免 WindowsApps 目录 ACL 限制导致误判为未安装。

### 右栏 · 快捷入口（14 项 + 可收起）

高级设置、屏幕设置、主题设置、环境变量、篡改防护、声音设置、电脑管理、组策略、注册表、hosts、自启动、虚拟内存、CMD、此电脑。

标题右侧的「收起 / 展开」可把整块入口折叠，折叠后「系统」分组自动上移。

### 右栏 · 系统

虚拟机（Hyper-V，未装则打开「启用或关闭 Windows 功能」）、系统激活（显示激活状态并打开激活设置）。

### 右栏 · 软件管理

| 按钮 | 行为 |
| --- | --- |
| 检查已安装软件 | 打开列表窗口：分类 / 软件名 / 软件包地址 / 用户存储地址 / 相关进程，自动分「系统自带 / 系统软件 / 第三方」，支持筛选、搜索、双击打开安装目录 |
| 管理软件 | `ms-settings:appsfeatures`，失败回退控制面板「程序和功能」 |
| 卸载残留 | 调出 RogueCleaner（可选组件，见 [构建](#构建)） |

### 右栏 · 账户管理

列出本机账户（用户名 / 类型 / 状态 / 密码状态 / 最后登录 / 说明），当前账户高亮。
支持新增（可加入管理员组）、改密码、启用/禁用、删除、切换用户（`tsdiscon`）。
**新增/改密码走 `netapi32.dll`（`NetUserAdd` / `NetUserSetInfo`），密码不会出现在命令行里**；删除需手输账户名，且禁止删除最后一个管理员。

### 底部 · 本机信息 + 实时数据

主板、CPU、内存、硬盘、显卡，每行带功耗与负载：

| 行 | 功耗来源 | 负载来源 |
| --- | --- | --- |
| 主板 | 整机 `Power Meter`；没有则 `≈` CPU 封装 + 内存 | 无指标 |
| CPU | Intel RAPL `Energy Meter`（`rapl_package0_pkg`） | `GetSystemTimes` 差分 |
| 内存 | RAPL DRAM 域（`rapl_package0_dram`） | `GlobalMemoryStatusEx` |
| 硬盘 | 估算：2 W + 活动率 × 3 W（无传感器，带 `≈`） | `PhysicalDisk % Disk Time` |
| 显卡 | AMD 走 ADL 传感器；NVIDIA 走 `nvidia-smi` | 优先 ADL 占用率，回退 `GPU Engine` 计数器 |

### 高级模式

左上角常驻徽章：灰色「高级模式：关」为默认；点开后变红底白字。**关闭时不允许关闭防火墙 / 实时保护 / 系统更新**，只拦“关”不拦“开”；仅本次会话有效，重启回到锁定。

### 中英切换

标题右侧 `EN` / `中文`，即时重建界面并记住选择（`HKCU\Software\AegisSystemSuite\Lang`）。品牌名保持英文。

---

## 截图

| 中文 | English |
| --- | --- |
| ![中文界面](docs/screenshots/预览.png) | ![English UI](docs/screenshots/预览-en.png) |

| 已安装软件 | 账户管理 |
| --- | --- |
| ![已安装软件](docs/screenshots/已安装软件.png) | ![账户管理](docs/screenshots/账户管理.png) |

| 电源设置 | 高级模式 |
| --- | --- |
| ![电源设置](docs/screenshots/电源设置.png) | ![高级模式](docs/screenshots/高级模式.png) |

| 安装程序 | 更新暂停时长 |
| --- | --- |
| ![安装程序](docs/screenshots/安装界面.png) | ![暂停时长](docs/screenshots/暂停时长.png) |

| WinDbg 安装向导 |
| --- |
| ![WinDbg 安装向导](docs/screenshots/WinDbg安装.png) |

---

## 快速开始

### 方式一：安装包（推荐）

1. 运行 `AegisSetup.exe`（会请求管理员权限）
2. 选择安装目录（默认 `C:\Program Files\Aegis System Suite`）
3. 三个可选项：桌面快捷方式、加入 Defender 排除项、**把签名证书加入本机受信任根**
4. 装完在「设置 → 应用」里可见，`AegisSystemSuite.exe --uninstall` 或系统卸载入口可完整移除（含证书、快捷方式、卸载项）

### 方式二：绿色版

直接运行 `系统小工具.exe`。若想让签名显示为「有效」，先运行一次 `信任证书.cmd`（会弹 UAC）。

### 从源码构建

见 [构建](#构建)。

---

## 安全设计

| 设计 | 目的 |
| --- | --- |
| **高级模式门禁** | 危险开关默认锁定，解锁需二次确认 |
| **密码不进命令行** | 账户密码走 `netapi32.dll` 内存调用，不落进程命令行 |
| **最后管理员保护** | 删除前校验管理员数量，禁止删到无人可管 |
| **删除二次确认** | 必须手动输入账户名 |
| **ADL 交叉校验** | 功耗 0–600 W、温度 10–110 ℃、空闲不得 >250 W，任何一项异常就丢弃并显示 `—` |
| **状态回读** | 每个开关执行后重新读取真实状态再回报，不做“假成功” |
| **无后台服务** | 不驻留进程、不写自启动，退出即净 |
| **证书可选信任** | 自签名证书不静默安装，安装器勾选项或手动脚本显式触发 |

---

## 兼容性

| 项目 | 要求 |
| --- | --- |
| 系统 | Windows 10 1507+ / Windows 11 全版本（x64 与 x86 均可，AnyCPU） |
| 运行库 | .NET Framework 4.5+（Win10 起系统自带，无需安装） |
| 权限 | 管理员（清单 `requireAdministrator`） |
| 组件 | PowerShell 5.1、WMI/CIM、`powercfg` / `net.exe` / `tsdiscon` 等系统工具 |
| 屏幕 | 768p 及以上；高度不足时主窗口自动改为可滚动 |
| 高 DPI | 清单声明 `dpiAware`，按系统缩放比放大 |

环境自检（不弹窗）：

```powershell
系统小工具.exe --compat
```

输出系统版本/内部版本号、位数、CLR 与 .NET Release、是否管理员、PowerShell 路径、屏幕工作区、9 个系统工具、Defender / ADL / WSearch / Hyper-V / gpedit / Minidump 可用性。缺哪个就降级哪个功能。

---

## 构建

### 依赖

- Windows 10 / 11
- .NET Framework 4.8（自带 `csc.exe`，无需 Visual Studio）
- PowerShell 5.1

### 一键构建

```powershell
.\编译.cmd            # 等价于 powershell -ExecutionPolicy Bypass -File build.ps1
.\编译.cmd -Sign      # 编译并签名（先签主程序，再打包，再签安装包）
```

只编测试版（用于离屏渲染）：

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1 -Test
```

### 可选组件：RogueCleaner

「卸载残留」按钮会调用第三方工具 **RogueCleaner（流氓软件克星）**。该程序**不随仓库分发**，请自行获取后放到：

```
M_app\RogueCleaner*.exe
```

构建时自动内嵌（资源名 `rogue.bin`）；没有也能正常编译，只是该按钮会提示“没找到 RogueCleaner”。

### 编译产物

| 文件 | 说明 |
| --- | --- |
| `系统小工具.exe` | 主程序（含可选的内嵌 RogueCleaner） |
| `AegisSetup.exe` | 安装包（内嵌主程序 + 证书公钥） |

---

## 技术细节

### 源码结构

| 文件 | 规模 | 职责 |
| --- | --- | --- |
| `src/WinTool.cs` | ~4.7k 行 | 主窗体、自定义控件（`ToggleSwitch` / `Segmented` / `Chip` / `Pill`）、系统操作（`Sys`）、实时采样（`Live`）、注册表封装（`Reg`）、多语言（`L`）、自检（`SelfTest`）、证书信任（`CertTrust`）、卸载 |
| `src/Apps.cs` | ~600 行 | 已安装软件扫描（`AppScanner`）与列表窗口（`InstalledAppsForm`） |
| `src/Accounts.cs` | ~700 行 | 账户读写（`Accounts` / `NetApi`）与账户窗口、新增/改密/删除确认对话框 |
| `src/Adl.cs` | ~120 行 | AMD ADL2 PMLog 传感器（功耗 / 占用 / 温度） |
| `src/Power.cs` | ~450 行 | 电源设置读写（`PowerSettings`）+ 三行挡位窗口（`PowerForm`） |
| `src/Setup.cs` | ~470 行 | 安装程序：释放文件、快捷方式、卸载项、Defender 排除项、证书信任 |
| `src/*.manifest` | — | `requireAdministrator` + `dpiAware` + Win7–Win11 `supportedOS` |

### 关键实现

**单文件、零依赖**：全部用 .NET Framework 自带的 WinForms + `csc.exe` 编译，无 NuGet、无需 Visual Studio。`/target:winexe` + `/platform:anycpu`，64 位系统上以 64 位运行，保证 HKLM 写入落在 64 位注册表视图。

**自定义控件**：`ToggleSwitch`、`Segmented`、`Chip`、`Pill` 均为 `Control` 派生 + `OnPaint` 自绘（`GraphicsPath` 圆角 + `TextRenderer` 文字）。踩过两个坑：`Controls.Add` 的添加顺序决定 z-order（后加的在底层，会被先加的全宽 Label 盖住）；`DrawToBitmap` 的绘制顺序与真实窗口不同，离屏预览会掩盖 z-order 问题——因此布局改动一律用真实窗口截图验收。

**实时采样**：1 秒定时器。`GetSystemTimes` 差分算 CPU、`GlobalMemoryStatusEx` 算内存、`PhysicalDisk % Disk Time` 算磁盘、RAPL 计数器读 CPU/内存功耗、ADL 读显卡。任何采样失败返回 `-1`，界面统一显示 `—`，不伪造数据。

**powercfg 输出解码**：`powercfg` 是控制台程序，输出走 OEM 代码页；GUI 进程里 `ProcessStartInfo.StandardOutputEncoding` 默认 UTF-8，直接读会乱码，正则匹配“当前交流电源设置索引”永远失败。解决：显式按 `CultureInfo.TextInfo.OEMCodePage` 解码，且只认“当前交流”那一行（否则会匹配到“可能的最小值 0x00000000”）。

**ADL 传感器**：`atiadlxx.dll` 的 `ADL2_Main_Control_Create` + `ADL2_New_QueryPMLogData_Get`，返回 256 组 `{supported, value}`（结构体首部有 4 字节 `iSize`）。索引 23 = 功耗 W、19 = 占用率 %、8 = 温度 ℃，用 `winsat dwm` 造 GPU 负载实测标定（空闲 8 W / 满载 137 W）。索引可能随驱动变化，读取后做交叉校验，不通过即丢弃。

**账户操作**：`netapi32.dll` 的 `NetUserAdd`（`USER_INFO_1`）、`NetUserSetInfo`（level 1003 改密码 / 1008 启停）、`NetUserDel`、`NetLocalGroupAddMembers`。列表读 `Get-LocalUser` 的对象属性（与系统语言无关），管理员判定用 SID `S-1-5-32-544` 的组成员。

**安装器**：`/resource:` 把主程序与证书公钥内嵌进 `AegisSetup.exe`，安装时释放；Defender 排除项先写后放文件；证书写入 `LocalMachine` 的 Root + TrustedPublisher，`--uninstall` 时移除。

### 数据来源速查

| 数据 | 来源 |
| --- | --- |
| 更新 / 补丁策略 | `HKLM\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings`、`...\Auto Update`、服务启动类型 |
| 防火墙 | `netsh advfirewall show allprofiles` |
| 实时保护 | `Get-MpComputerStatus` / `Get-MpPreference` |
| 电源模式 | `powercfg /getactivescheme` |
| 休眠 / 关屏 | `powercfg /q SCHEME_CURRENT SUB_SLEEP|SUB_VIDEO ...` |
| 锁屏 | `HKCU\Control Panel\Desktop` + `InactivityTimeoutSecs` |
| 转储 | `HKLM\SYSTEM\CurrentControlSet\Control\CrashControl` |
| 激活 | `SoftwareLicensingProduct.LicenseStatus` |
| 已装软件 | HKLM(64/32) + HKCU 的 `...\Uninstall`，过滤 KB / Update / SystemComponent |
| 账户 | `Get-LocalUser` + `Get-LocalGroupMember`（SID 544） |
| 硬件 | `Win32_BaseBoard` / `Win32_Processor` / `Win32_PhysicalMemory` / `Win32_DiskDrive` / `Win32_VideoController` |
| 显存 | `HKLM\SYSTEM\CurrentControlSet\Control\Class\{4d36e968-...}\000x\HardwareInformation.qwMemorySize`（WMI 的 `AdapterRAM` 是 32 位，>4 GB 截断） |

---

## 代码签名

`签名.ps1` 支持 `-Thumbprint` 或 `-Pfx`（+`-Password`），带 DigiCert 时间戳、失败自动重试 4 次，并按 `-Subject`（默认 `*Aegis*`）筛选证书，避免误用机器上其他签名证书。

`编译.cmd -Sign` 的顺序：**编主程序 → 签主程序 → 打包安装包 → 签安装包**，安装包内嵌的也是已签名副本。

### 自签名证书如何“跨设备有效”

- 证书公钥（`src/AegisCodeSigning.cer`，834 字节）内嵌进主程序和安装包；
- 安装程序默认勾选 **「把签名证书加入本机受信任根」**，写入 `LocalMachine` 的 Root + TrustedPublisher，卸载时移除；
- 绿色版可用 `信任证书.cmd` / `取消信任.cmd`，或 `--trust-cert` / `--untrust-cert`。

效果：同一份已签名文件，换台电脑装完即 `Valid`；不装证书的机器显示“未知发布者”。

> 想让所有人开箱即 `Valid` 且无 SmartScreen 提示，需要 OV / EV 代码签名证书或 Microsoft Azure Trusted Signing——代码已接好，换证书重跑 `编译.cmd -Sign -Thumbprint <指纹>`。

---

## 测试

```powershell
.\测试.cmd        # 等价于 powershell -File build\run_tests.ps1
```

62 项检查：编译、`--check` 的 24 个状态键、RogueCleaner 解包、4 种界面渲染 + 3 个对话框、安装包解包一致性（payload 与主程序 SHA256 相同）、清单与体积、源码/文档存在性、中英文案抽样。

其他自检命令：

```powershell
系统小工具.exe --check        # 各功能模块的实时状态
系统小工具.exe --compat       # 环境能力矩阵
系统小工具.exe --preview out.png demo 6000 zh   # 离屏渲染界面
```

---

## 已知限制

- **无自动更新**：程序自身不联网升级；从网络下载后可能被 SmartScreen 拦（自签名无法完全避免）。
- **杀软行为拦截**：安装器会加 Defender 排除项、装根证书、释放内嵌 exe，这套组合在 360 / 火绒 / 卡巴等 HIPS 较严的产品上可能被问询。Defender 静态扫描（签名 1.463.359.0）实测无检出。
- **硬盘功耗是估算值**（2 W + 活动率×3 W），硬盘不向系统暴露功耗传感器。
- **已安装软件不含 UWP / 商店应用**：只覆盖注册表里的桌面程序。
- **ADL 传感器索引**依赖驱动版本，已加交叉校验，极端情况下可能读不到而显示 `—`。
- **AC 与电池同时设置**，不区分场景。

---

## 免责声明

- 本项目与 Microsoft 无关，属个人工具。
- 程序具备关闭系统安全功能（防火墙、实时保护、更新）的能力，**请仅在自己拥有或已获授权的设备上使用**。
- 因使用本工具造成的系统异常、数据丢失、安全风险，由使用者自行承担。
- 「卸载残留」调用的 RogueCleaner 为第三方程序，不随仓库分发，其行为与本项目无关。

---

## 许可

[MIT](LICENSE)
