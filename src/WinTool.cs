// 系统小工具 - 单文件 Windows 小工具（需管理员权限）
// 功能：系统更新 / Windows 防火墙 / Defender 实时保护 / 电源模式 / 快速启动
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace WinTool
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            L.Load();
            Application.ThreadException += delegate(object sender, System.Threading.ThreadExceptionEventArgs e)
            {
                try
                {
                    MessageBox.Show(L.T("操作出现异常：") + e.Exception.Message, "Aegis System Suite",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                catch { }
            };
            if (args.Length >= 1 && args[0] == "--check") return SelfTest.Check();
            if (args.Length >= 1 && args[0] == "--compat") return SelfTest.Compat();
            if (args.Length >= 1 && args[0] == "--trust-cert") return SelfTest.TrustCert(true);
            if (args.Length >= 1 && args[0] == "--untrust-cert") return SelfTest.TrustCert(false);
            if (args.Length >= 1 && args[0] == "--uninstall") return SelfTest.Uninstall();
            if (args.Length >= 2 && args[0] == "--preview-pause") return SelfTest.PreviewPause(args[1]);
            if (args.Length >= 1 && args[0] == "--rogue-test") { Console.WriteLine(Sys.RogueCleanerPath ?? "null"); return 0; }
            if (args.Length >= 2 && args[0] == "--preview-power") return SelfTest.PreviewPower(args[1]);
            if (args.Length >= 2 && args[0] == "--preview-windbg") return SelfTest.PreviewWindbg(args[1]);
            if (args.Length >= 2 && args[0] == "--preview-accounts") return SelfTest.PreviewAccounts(args[1]);
            if (args.Length >= 2 && args[0] == "--preview-apps") return SelfTest.PreviewApps(args[1], args.Length >= 3 ? args[2] : "en");
            if (args.Length >= 1 && args[0] == "--check-links")
            {
                int from = 0;
                if (args.Length >= 2) int.TryParse(args[1], out from);
                return SelfTest.CheckLinks(from);
            }
            if (args.Length >= 2 && args[0] == "--preview")
            {
                for (int ai = 0; ai < args.Length; ai++)
                {
                    if (args[ai] == "en") L.En = true;
                    if (args[ai] == "switch") SelfTest.SwitchAfter = true;
                    if (args[ai] == "collapse") SelfTest.CollapseAfter = true;
                    if (args[ai] == "adv") MainForm.StartAdvanced = true;
                    if (args[ai] == "zh") L.En = false;
                }
                bool demo = args.Length >= 3 && args[2] == "demo";
                int wait = demo ? 300 : 2500;
                if (args.Length >= 4) int.TryParse(args[3], out wait);
                return SelfTest.Preview(args[1], demo, wait);
            }
            Application.Run(new MainForm());
            return 0;
        }
    }

    // ---------------------------------------------------------------- 多语言
    // 用中文原文作 key：L.T("已开启") 在英文模式下返回 "On"，找不到时回退中文。
    internal static class L
    {
        public static bool En;
        private static readonly Dictionary<string, string> Map = new Dictionary<string, string>();

        private static void A(string zh, string en) { Map[zh] = en; }

        static L()
        {
            // 品牌
            A("Aegis System Suite", "Aegis System Suite");

            // 面板 / 分组
            A("快捷开关", "Quick Switches");
            A("快捷入口", "Quick Access");
            A("蓝屏转储", "Crash Dump");
            A("蓝屏工具", "Crash Tools");
            A("本机信息", "System Info");
            A("设置", "Settings");

            // 开关
            A("系统更新", "System Update");
            A("Windows 自动更新服务", "Windows auto-update service");
            A("Windows 防火墙", "Windows Firewall");
            A("域 / 专用 / 公用 网络", "Domain / Private / Public");
            A("实时保护", "Real-time Protection");
            A("Windows Defender 实时防护", "Defender real-time protection");
            A("电源模式", "Power Mode");
            A("节能 / 平衡 / 高性能", "Saver / Balanced / High performance");
            A("节能", "Saver");
            A("平衡", "Balanced");
            A("高性能", "High");
            A("快速启动", "Fast Startup");
            A("关机后加快下次开机", "Faster next boot");
            A("文件扩展名", "File Extensions");
            A("全盘索引", "Search Index");
            A("已开启", "On");
            A("已关闭", "Off");
            A("未知", "Unknown");

            // 入口按钮
            A("高级设置", "Advanced");
            A("屏幕设置", "Display");
            A("主题设置", "Themes");
            A("环境变量", "Env Vars");
            A("篡改防护", "Tamper");
            A("声音设置", "Sound");
            A("电脑管理", "Comp. Mgmt");
            A("组策略", "Group Policy");
            A("注册表", "Registry");
            A("自启动", "Startup");
            A("虚拟内存", "Pagefile");
            A("此电脑", "This PC");
            A("小转储", "Small dump");
            A("完整转储", "Full dump");
            A("安装 WinDbg", "Install WinDbg");
            A("已打开 Microsoft Store 的 WinDbg 页面，点「获取」即可安装",
              "Opened the WinDbg page in Microsoft Store; click Get to install");
            A("已在浏览器打开 WinDbg 的商店页面", "Opened the WinDbg store page in your browser");
            A("打不开 Microsoft Store，可以改用官方下载页", "Microsoft Store did not open; try the official download page");
            A("已打开 WinDbg 官方下载页（.msix 安装包）", "Opened the official WinDbg download page (.msix)");
            A("无法打开浏览器", "Cannot open the browser");
            A("安装 WinDbg", "Install WinDbg");
            A("WinDbg 是商店应用（MSIX），以管理员身份跑 winget 常会失败，这里给两条更稳的路：",
              "WinDbg is a Store app (MSIX); winget usually fails when run elevated, so here are two safer paths:");
            A("打开 Microsoft Store", "Open Microsoft Store");
            A("官方下载页（.msix）", "Official download (.msix)");
            A("我已装好，刷新", "I installed it — refresh");
            A("还没装", "Still not detected");
            A("已检测到 WinDbg", "WinDbg detected");
            A("WinDbg 已装", "WinDbg ready");

            // 入口 tooltip
            A("系统属性 → 高级：性能、虚拟内存、启动和故障恢复", "System Properties → Advanced: performance, pagefile, startup and recovery");
            A("显示设置：分辨率、缩放、多显示器", "Display settings: resolution, scaling, multi-monitor");
            A("个性化：主题、颜色、桌面图标", "Personalization: theme, colors, desktop icons");
            A("用户变量 / 系统变量编辑窗口", "Edit user / system environment variables");
            A("Windows 安全中心 → 病毒和威胁防护设置", "Windows Security → Virus & threat protection settings");
            A("声音 → 播放设备（经典声音对话框）", "Sound → playback devices (classic dialog)");
            A("计算机管理：设备管理器 / 磁盘管理 / 服务", "Computer Management: Device Manager / Disk Management / Services");
            A("本地组策略编辑器（家庭版没有 gpedit.msc）", "Local Group Policy Editor (not in Home editions)");
            A("注册表编辑器", "Registry Editor");
            A("用记事本打开 hosts 文件（管理员保存）", "Open hosts in Notepad (saved with admin rights)");
            A("设置 → 应用 → 启动：管理开机自启程序", "Settings → Apps → Startup: manage auto-start apps");
            A("性能选项 → 高级 → 更改：页面文件大小", "Performance Options → Advanced → Change: pagefile size");
            A("以管理员身份打开命令提示符", "Open Command Prompt as administrator");
            A("打开文件资源管理器 → 此电脑", "Open File Explorer → This PC");
            A("打开小内存转储所在目录（不存在会自动创建）", "Open the Minidump folder (created if missing)");
            A("定位 C:\\Windows\\MEMORY.dmp：存在则选中，不存在则打开所在目录", "Locate C:\\Windows\\MEMORY.dmp, or open its folder");
            A("未安装时打开安装向导；已安装则直接启动 WinDbg", "Runs winget install Microsoft.WinDbg if missing, else opens WinDbg");
            A("设为「小内存转储（256KB）」——日常排查蓝屏推荐", "Set Small memory dump (256KB) — recommended for BSOD checks");
            A("设为「完整内存转储」——需要完整内存镜像时用，文件很大", "Set Complete memory dump — large file, for full memory images");
            A("资源管理器显示 / 隐藏文件扩展名（写 HKCU 注册表并通知资源管理器刷新）", "Show / hide file extensions (HKCU + explorer refresh)");
            A("Windows Search 全盘索引（WSearch 服务）；关闭后开始菜单与资源管理器搜索会失效", "Windows Search indexing (WSearch). Turning it off breaks Start menu / Explorer search");

            // 信息栏
            A("主板", "Motherboard");
            A("内存", "Memory");
            A("硬盘", "Disk");
            A("功耗", "Power");
            A("负载", "Load");
            A("整机功耗：来自 Power Meter 计数器，只有部分笔记本 / 品牌机提供", "Whole-system power from the Power Meter counter (some laptops / OEM PCs)");
            A("CPU 封装功耗：Intel RAPL（rapl_package0_pkg）", "CPU package power via Intel RAPL");
            A("内存功耗：Intel RAPL DRAM 域（rapl_package0_dram）", "DRAM power via Intel RAPL");
            A("硬盘没有标准功耗传感器，通常显示 —", "Disks have no standard power sensor, so this is usually —");
            A("主板没有负载指标", "Motherboards have no load metric");
            A("CPU 使用率：GetSystemTimes 差分", "CPU usage from GetSystemTimes deltas");
            A("内存占用率：GlobalMemoryStatusEx", "Memory usage from GlobalMemoryStatusEx");
            A("磁盘活动率：PhysicalDisk % Disk Time", "Disk activity from PhysicalDisk % Disk Time");
            A("主板：主板型号（Win32_BaseBoard）", "Motherboard model (Win32_BaseBoard)");
            A("处理器：型号 / 核心 / 线程（Win32_Processor）", "CPU model / cores / threads (Win32_Processor)");
            A("内存：总容量 / 类型 / 频率 / 条数（Win32_PhysicalMemory）", "Memory size / type / speed / sticks (Win32_PhysicalMemory)");
            A("硬盘：物理磁盘型号与容量（Win32_DiskDrive）", "Physical disk model and size (Win32_DiskDrive)");
            A("系统版本：", "OS version: ");

            // 转储状态
            A("小内存转储（256KB）", "Small memory dump (256KB)");
            A("完整内存转储", "Complete memory dump");
            A("内核内存转储", "Kernel memory dump");
            A("自动内存转储", "Automatic memory dump");
            A("无转储（蓝屏不生成日志）", "No dump (nothing written on BSOD)");
            A("转储：检测中…", "Dump: detecting…");
            A("已按推荐方式配置转储，蓝屏后会生成日志文件", "Dump is configured correctly; a log will be written after a BSOD");
            A("当前转储配置可能生成不了日志，点「小转储」或「完整转储」可一键修正", "This dump configuration may not produce logs — click Small/Full dump to fix");

            // 状态栏
            A(L.T("正在读取当前状态…"), "Reading current state…");
            A("就绪 · 已以管理员身份运行", "Ready · running as administrator");
            A("就绪 · 注意：当前没有管理员权限", "Ready · warning: not running as administrator");
            A("当前不是管理员权限，部分操作可能失败", "Not running as administrator; some actions may fail");
            A("示例状态（预览）", "Sample state (preview)");
            A("刷新状态", "Refresh");
            A("实时保护不可用：", "Real-time protection unavailable: ");
            A("未检测到 Windows Defender", "Windows Defender not detected");
            A("未检测到 Defender", "Defender not detected");

            // 操作结果
            A("系统更新已启用，下次检查时恢复", "System Update re-enabled; updates resume at the next check");
            A("系统更新已禁止（服务已停止并禁用）", "System Update disabled (service stopped and disabled)");
            A("wuauserv 服务启动类型写入被拒绝", "could not change the wuauserv start type");
            A("策略项 AUOptions 未能清除，可能被组策略锁定", "AUOptions policy could not be cleared (group policy may lock it)");
            A("启用失败：注册表写入被系统拒绝", "Enable failed: registry write denied");
            A("禁止失败：可能被系统保护策略拒绝", "Disable failed: blocked by system protection");
            A("若之后被 Windows 自动恢复，请再点一次", "If Windows restores it later, click again");
            A("防火墙已开启（所有网络配置文件）", "Firewall enabled (all profiles)");
            A("防火墙已关闭（所有网络配置文件）", "Firewall disabled (all profiles)");
            A("防火墙设置未生效，可能被组策略锁定", "Firewall change did not take effect (group policy?)");
            A("实时保护已开启", "Real-time protection enabled");
            A("实时保护已关闭", "Real-time protection disabled");
            A("已通过注册表设置，重启后完全生效", "Set via registry; fully effective after reboot");
            A("无法关闭：Windows“篡改防护”已开启，请在 安全中心 → 病毒和威胁防护 → 管理设置 中关闭“篡改防护”后重试", "Cannot disable: Tamper Protection is on. Turn it off in Windows Security → Virus & threat protection → Manage settings");
            A("无法关闭实时保护，系统拒绝了该操作", "Could not disable real-time protection (operation denied)");
            A("无法开启实时保护", "Could not enable real-time protection");
            A("无法读取 Defender 状态：", "Cannot read Defender status: ");
            A("电源模式已是“", "Power mode is already “");
            A("电源模式已切换为“", "Power mode switched to “");
            A("电源模式已切换为“高性能”（新建方案）", "Power mode switched to “High” (new scheme)");
            A("自定义方案", "Custom scheme");
            A("快速启动已开启，下次关机后生效", "Fast Startup enabled; effective after the next shutdown");
            A("快速启动已关闭，下次关机后生效", "Fast Startup disabled; effective after the next shutdown");
            A("快速启动设置未生效", "Fast Startup setting did not take effect");
            A("系统休眠未启用，快速启动可能无法生效", "Hibernation is off, so Fast Startup may not work");
            A("已显示文件扩展名", "File extensions shown");
            A("已隐藏文件扩展名", "File extensions hidden");
            A("全盘索引已开启（Windows Search 服务已启动）", "Search indexing enabled (Windows Search started)");
            A("全盘索引已关闭（开始菜单 / 资源管理器搜索将不可用）", "Search indexing disabled (Start menu / Explorer search unavailable)");
            A("开启失败：WSearch 服务启动类型写入被拒绝", "Enable failed: WSearch start type denied");
            A("关闭失败：服务被系统保护，无法禁用", "Disable failed: service protected by the system");
            A("服务正在启动，稍等几秒生效", "Service is starting; give it a few seconds");
            A("服务正在停止，几秒后彻底关闭", "Service is stopping; fully off in a few seconds");
            A("已设为「小内存转储（256KB）」，路径 ", "Set to Small memory dump (256KB), path ");
            A("已设为「完整内存转储」，蓝屏后生成 ", "Set to Complete memory dump; written to ");
            A("完整转储体积≈物理内存，页面文件需足够大", "A full dump is about RAM size; the pagefile must be large enough");
            A("Minidump 目录创建失败，蓝屏日志可能写不进来", "Could not create the Minidump folder; crash logs may not be written");
            A("设置未生效：", "Setting did not take effect: ");
            A("写入失败：", "Write failed: ");
            A("写入注册表失败：", "Registry write failed: ");
            A("无法打开注册表项 HKLM\\", "Cannot open HKLM\\");
            A("无法打开注册表项 HKCU\\", "Cannot open HKCU\\");
            A("找不到 hosts 文件：", "hosts file not found: ");
            A("已用记事本打开 hosts（管理员权限保存）", "Opened hosts in Notepad (saved with admin rights)");
            A("已打开 hosts 文件", "Opened the hosts file");
            A("无法打开 hosts 文件", "Cannot open the hosts file");
            A("已打开「启动应用」设置", "Opened Startup Apps settings");
            A("已打开「启动」文件夹", "Opened the Startup folder");
            A("无法打开自启动项设置", "Cannot open startup settings");
            A("已打开「性能选项」，请点“高级 → 更改”设置虚拟内存", "Opened Performance Options; use Advanced → Change for the pagefile");
            A("已打开「系统属性 → 高级」", "Opened System Properties → Advanced");
            A("无法打开虚拟内存设置", "Cannot open pagefile settings");
            A("已以管理员身份打开命令提示符", "Command Prompt opened as administrator");
            A("无法打开命令提示符", "Cannot open Command Prompt");
            A("已打开「计算机管理」", "Opened Computer Management");
            A("无法打开「计算机管理」（找不到 compmgmt.msc）", "Cannot open Computer Management (compmgmt.msc missing)");
            A("已打开「本地组策略编辑器」", "Opened Local Group Policy Editor");
            A("无法打开「本地组策略编辑器」", "Cannot open Local Group Policy Editor");
            A("当前系统没有「组策略编辑器」：Windows 家庭版不包含 gpedit.msc", "No Group Policy Editor on this system (Windows Home lacks gpedit.msc)");
            A("已打开「注册表编辑器」", "Opened Registry Editor");
            A("无法打开「注册表编辑器」", "Cannot open Registry Editor");
            A("已打开「高级系统设置」", "Opened Advanced System Settings");
            A("无法打开「高级系统设置」", "Cannot open Advanced System Settings");
            A("已打开「环境变量」", "Opened Environment Variables");
            A("已打开「系统属性」，请在“高级”中点击“环境变量”", "Opened System Properties; click Environment Variables under Advanced");
            A("无法打开「环境变量」", "Cannot open Environment Variables");
            A("已打开「声音」设置（播放设备）", "Opened Sound settings (playback)");
            A("无法打开「声音」设置", "Cannot open Sound settings");
            A("已打开「此电脑」", "Opened This PC");
            A("无法打开「此电脑」", "Cannot open This PC");
            A("已打开 WinDbg", "Opened WinDbg");
            A("没找到 WinDbg 可执行文件，请从开始菜单打开", "WinDbg executable not found; open it from the Start menu");
            A("已在控制台运行 winget install Microsoft.WinDbg，等它装完即可", "Running winget install Microsoft.WinDbg in a console window");
            A("无法启动 winget，请确认系统里有“应用安装程序”", "Cannot start winget; make sure App Installer is available");
            A("已在资源管理器中定位 MEMORY.dmp", "Located MEMORY.dmp in Explorer");
            A("MEMORY.dmp 还没生成，已打开其所在目录 ", "MEMORY.dmp not created yet; opened its folder ");
            A("无法打开转储所在目录", "Cannot open the dump folder");
            A("目录不存在且无法创建：", "Folder missing and cannot be created: ");
            A("无法打开 ", "Cannot open ");

            // 预览/杂项
            A("操作失败：", "Operation failed: ");
            A("打开失败：", "Open failed: ");
            A("读取状态失败：", "Failed to read state: ");
            A("操作出现异常：", "Unexpected error: ");
            A(L.T("正在打开「{0}」…"), "Opening “{0}”…");
            A("已打开「{0}」", "Opened “{0}”");
            A("无法打开「{0}」，请手动进入系统设置", "Cannot open “{0}”; open it manually from Settings");
            A("转储：{0} → {1}", "Dump: {0} → {1}");
            A("Minidump {0} 个 · MEMORY.dmp {1} · WinDbg {2}", "Minidump {0} file(s) · MEMORY.dmp {1} · WinDbg {2}");
            A("有", "found");
            A("无", "none");
            A("已装", "installed");
            A("未装", "missing");
            A("{0} · {1} 核 {2} 线程", "{0} · {1} cores / {2} threads");
            A(" · {0} 条", " · ×{0}");
            A("CPU 封装功耗：Intel RAPL（rapl_package0_pkg）", "CPU package power via Intel RAPL (rapl_package0_pkg)");
            A("提示：未检测到 Windows Defender（可能已安装其他杀软）", "Note: Windows Defender not detected (another AV may be installed)");
            A("系统盘 ", "System drive ");
            A("切换到中文", "Switch to Chinese");
            A("电源模式已是“{0}”", "Power mode is already “{0}”");
            A("电源模式已切换为“{0}”", "Power mode switched to “{0}”");
            A("已打开 {0}（{1} 个 .dmp）", "Opened {0} ({1} dmp file(s))");
            A("切换到英文", "Switch to English");
            A("系统", "System");
            A("虚拟机", "Hyper-V");
            A("系统激活", "Activation");
            A("暂停系统更新", "Pause updates");
            A("暂停 Windows 更新", "Pause Windows Update");
            A("选择时长；到期后自动恢复。“永久”会禁用更新服务。", "Choose a duration. Updates resume automatically; “Permanent” disables the service.");
            A("1 天", "1 day");
            A("7 天", "7 days");
            A("30 天", "30 days");
            A("180 天", "180 days");
            A("永久禁用", "Permanent");
            A("取消", "Cancel");
            A("已永久禁用（服务已停止）", "Permanently disabled (service stopped)");
            A("已暂停 {0} 天（到期自动恢复）", "Paused for {0} days (auto-resume)");
            A("更新已开启", "Updates enabled");
            A("收起", "Hide");
            A("软件管理", "Software");
            A("账户管理", "Accounts");
            A("电源设置", "Power");
            A("高级模式：关", "Advanced: off");
            A("证书信任", "Certificate trust");
            A("需要管理员权限：请右键以管理员身份运行", "Administrator rights required: run as administrator");
            A("找不到内置证书", "Built-in certificate not found");
            A("已把签名证书加入本机受信任根，签名校验会显示为有效。\r\n\r\n证书：{0}\r\n指纹：{1}",
              "Signing certificate added to this PC's trusted root; signature checks will now pass.\r\n\r\nSubject: {0}\r\nThumbprint: {1}");
            A("信任证书失败：", "Failed to trust the certificate: ");
            A("移除证书失败：", "Failed to remove the certificate: ");
            A("已移除证书信任", "Certificate trust removed");
            A("高级模式：开", "Advanced: on");
            A("高级模式", "Advanced mode");
            A("解锁后才可以关闭防火墙 / 实时保护 / 系统更新", "Unlock to disable firewall / real-time protection / updates");
            A("开启高级模式后，可以关闭防火墙、实时保护、系统更新等安全功能。\r\n这些操作会降低系统安全性，确定开启？",
              "Advanced mode allows turning off the firewall, real-time protection and Windows Update.\r\nThis lowers system security. Continue?");
            A("已进入高级模式：危险开关已解锁", "Advanced mode on: risky switches unlocked");
            A("已退出高级模式，危险开关已重新锁定", "Advanced mode off: risky switches locked again");
            A("关闭系统更新需要先开启高级模式（左上角）", "Enable advanced mode (top-left) to turn updates off");
            A("关闭防火墙需要先开启高级模式（左上角）", "Enable advanced mode (top-left) to turn the firewall off");
            A("关闭实时保护需要先开启高级模式（左上角）", "Enable advanced mode (top-left) to turn real-time protection off");
            A("休眠 / 关闭屏幕 / 锁屏时间，显示当前状态并可改挡位",
              "Sleep / screen-off / lock timeouts with current state and presets");
            A("休眠", "Sleep");
            A("关闭屏幕", "Screen off");
            A("锁屏", "Lock");
            A("从不", "Never");
            A(" 秒", " s");
            A(" 分钟", " min");
            A(" 小时", " h");
            A(" 小时 ", " h ");
            A("当前：休眠 {0} · 关闭屏幕 {1} · 锁屏 {2}", "Now: sleep {0} · screen off {1} · lock {2}");
            A("休眠时间", "Sleep timeout");
            A("关闭屏幕时间", "Screen-off timeout");
            A("已设为 ", " set to ");
            A("设置未生效：", "Setting did not take effect: ");
            A("锁屏设置未生效，可能被组策略锁定", "Lock setting did not apply (policy may override)");
            A("锁屏时间已设为 ", "Lock timeout set to ");
            A("无法写入桌面设置", "Cannot write desktop settings");
            A("立即锁屏", "Lock now");
            A("已锁屏", "Screen locked");
            A("选择挡位后立即生效（交流 / 电池同时设置）。",
              "Presets apply immediately (AC and battery).");
            A("休眠：系统进入睡眠，整机低功耗；\r\n关闭屏幕：显示器断电，系统继续运行；\r\n锁屏：闲置后锁定并要求重新登录（安全屏保 + 机器闲置上限）。",
              "Sleep: system suspends to low power.\r\nScreen off: display powers down, system keeps running.\r\nLock: locks after idle and requires sign-in (secure screensaver + inactivity limit).");
            A("切换用户", "Switch user");
            A("查看本机账户、密码状态，支持新增 / 删除 / 改密码", "View local accounts and password state; add / delete / change");
            A("断开当前会话，退到登录界面选择其他账户", "Disconnect this session and pick another account at the sign-in screen");
            A("当前登录：{0}", "Signed in as: {0}");
            A("当前登录：{0} · 共 {1} 个账户（管理员 {2}）", "Signed in as {0} · {1} accounts ({2} admin)");
            A("用户名", "User name");
            A("类型", "Type");
            A("状态", "State");
            A("密码", "Password");
            A("最后登录", "Last sign-in");
            A("说明", "Description");
            A("管理员", "Administrator");
            A("标准用户", "Standard user");
            A("已启用", "Enabled");
            A("已禁用", "Disabled");
            A("未设置密码", "No password set");
            A("已设置 · ", "Set · ");
            A("已设置 · 允许空密码", "Set · blank allowed");
            A("已设置 · 免密码登录", "Set · no password prompt");
            A("从未登录", "Never");
            A("当前登录", "Current session");
            A("当前登录 · ", "Current session · ");
            A("正在读取账户…", "Reading accounts…");
            A("新增账户", "Add account");
            A("修改密码", "Change password");
            A("启用 / 禁用", "Enable / disable");
            A("删除账户", "Delete account");
            A("权限不足，需要管理员权限", "Access denied: administrator rights required");
            A("找不到该账户", "Account not found");
            A("账户已存在", "Account already exists");
            A("密码不符合系统策略（长度 / 复杂度）", "Password does not meet the policy (length / complexity)");
            A("密码过长", "Password too long");
            A("用户名或密码不正确", "Incorrect user name or password");
            A("找不到管理员组", "Administrators group not found");
            A("操作失败，错误码 ", "Operation failed, error code ");
            A("已删除账户：", "Account deleted: ");
            A("密码已更新：", "Password updated: ");
            A("账户已启用：", "Account enabled: ");
            A("账户已禁用：", "Account disabled: ");
            A("这是最后一个管理员账户，删除后将无人能管理系统，已阻止。",
              "This is the last administrator account; deleting it would leave no one able to manage the system.");
            A("将永久删除账户「{0}」及其配置文件关联，操作不可撤销。",
              "This permanently deletes account “{0}” and its profile link. This cannot be undone.");
            A("请输入用户名以确认：", "Type the user name to confirm:");
            A("删除", "Delete");
            A("用户名不匹配", "User name does not match");
            A("请先选中一个账户", "Select an account first");
            A("确定删除账户「{0}」？此操作不可撤销。", "Delete account “{0}”? This cannot be undone.");
            A("切换用户会断开当前会话并退到登录界面，未保存的工作可能丢失。继续？",
              "Switching users disconnects this session and returns to the sign-in screen. Unsaved work may be lost. Continue?");
            A("提示：删除/禁用账户、修改密码需要管理员权限；「切换用户」会退到登录界面。",
              "Tip: deleting/disabling accounts and changing passwords need administrator rights.");
            A("用户名不能为空", "User name cannot be empty");
            A("不能删除当前正在使用的账户", "Cannot delete the account you are signed in with");
            A("不能禁用当前正在使用的账户", "Cannot disable the account you are signed in with");
            A("账户已创建，但加入管理员组失败：", "Account created, but adding to Administrators failed: ");
            A("已创建管理员账户：", "Administrator account created: ");
            A("已创建标准账户：", "Standard account created: ");
            A("已断开当前会话，请在登录界面选择要切换的账户",
              "Session disconnected; choose the account you want at the sign-in screen");
            A("切换失败：", "Switch failed: ");
            A("命令执行失败（退出码 ", "Command failed (exit code ");
            A("加入管理员组", "Add to Administrators");
            A("创建", "Create");
            A("确定", "OK");
            A("新密码", "New password");
            A("确认密码", "Confirm password");
            A("账户：{0}", "Account: {0}");
            A("请输入用户名", "Enter a user name");
            A("两次输入的密码不一致", "The two passwords do not match");
            A("密码不能为空", "Password cannot be empty");
            A("正在读取账户时出错", "Failed to read accounts");
            A("显卡", "GPU");
            A("显卡功耗：AMD 走 ADL 传感器，NVIDIA 走 nvidia-smi", "GPU power: ADL sensor on AMD, nvidia-smi on NVIDIA");
            A("显卡功耗：AMD ADL 传感器读取，当前温度 {0} °C", "GPU power via ADL sensor; current {0} °C");
            A("硬盘功耗为估算值：2 W 基础 + 活动率折算（硬盘没有功耗传感器）",
              "Disk power is an estimate: 2 W base + activity (no power sensor on drives)");
            A("未检测到独立显卡", "No discrete GPU detected");
            A("显卡功耗：只有 NVIDIA（nvidia-smi）能直接读取，AMD / Intel 暂无通用接口",
              "GPU power: readable only on NVIDIA (nvidia-smi); no generic API for AMD / Intel");
            A("显卡占用率：GPU Engine 计数器里的最大值", "GPU usage: max of the GPU Engine counters");
            A("显卡：型号 / 显存（Win32_VideoController）", "GPU: model / VRAM (Win32_VideoController)");
            A("检查已安装软件", "Installed apps");
            A("管理软件", "Manage apps");
            A("卸载残留", "Leftovers");
            A("已安装软件", "Installed software");
            A("分类", "Type");
            A("软件名", "Name");
            A("软件包地址", "Install path");
            A("用户存储地址", "User data");
            A("相关进程", "Processes");
            A("系统自带", "Windows built-in");
            A("系统软件", "System software");
            A("第三方", "Third-party");
            A("全部", "All");
            A("搜索", "Search");
            A("刷新", "Refresh");
            A("关闭", "Close");
            A("正在扫描…", "Scanning…");
            A("正在扫描已安装软件…", "Scanning installed software…");
            A("共 {0} 项 · 系统自带 {1} · 系统软件 {2} · 第三方 {3}",
              "{0} items · built-in {1} · system {2} · third-party {3}");
            A("当前显示 {0} 项 · 双击一行可打开安装目录",
              "Showing {0} · double-click a row to open its folder");
            A("已打开「应用和功能」", "Opened Apps & features");
            A("已打开「程序和功能」", "Opened Programs and Features");
            A("无法打开软件管理界面", "Cannot open the app management page");
            A("已调出 RogueCleaner（流氓软件克星）", "RogueCleaner launched");
            A("没找到 RogueCleaner，请把它放到程序目录下", "RogueCleaner not found; place it next to the app");
            A("无法启动 RogueCleaner", "Cannot start RogueCleaner");
            A("列出所有已安装软件，按系统自带 / 系统软件 / 第三方分类",
              "List installed software grouped as built-in / system / third-party");
            A("打开系统自带的应用和功能（卸载 / 修改）", "Open Apps & features (uninstall / modify)");
            A("调出 RogueCleaner（流氓软件克星）清理残留", "Launch RogueCleaner to clean leftovers");
            A("版本 v2.0 · 构建 2026-11-18（新版才有「收起/展开」按钮）",
              "v2.0 · build 2026-11-18 (the Hide/Show button exists only in newer builds)");
            A("版本 v2.0 · 构建 2026-11-18", "v2.0 · build 2026-11-18");
            A("展开", "Show");
            A("收起 / 展开全部快捷入口", "Hide / show all quick-access entries");
            A("打开 WinDbg", "Open WinDbg");
            A("WinDbg：检测中…", "WinDbg: checking…");
            A("WinDbg：未安装", "WinDbg: not installed");
            A("WinDbg：已安装", "WinDbg: installed");
            A("WinDbg：已安装 {0}", "WinDbg: installed {0}");
            A("系统更新已暂停 {0} 天，到期自动恢复", "Updates paused for {0} days");
            A("正在暂停更新 {0} 天…", "Pausing updates for {0} days…");
            A("就绪 · 系统更新已暂停 {0} 天", "Ready · updates paused ({0} days left)");
            A("暂停设置未生效：", "Pause did not take effect: ");
            A("暂停天数无效", "Invalid pause duration");
            A("系统更新已恢复", "Updates resumed");
            A("已打开「Hyper-V 管理器」", "Opened Hyper-V Manager");
            A("未安装 Hyper-V，已打开「启用或关闭 Windows 功能」", "Hyper-V is not installed; opened Windows Features");
            A("无法打开虚拟机管理", "Cannot open Hyper-V Manager");
            A("已打开「激活」设置", "Opened Activation settings");
            A("已打开 Windows 激活窗口", "Opened the Windows activation dialog");
            A("无法打开激活设置", "Cannot open activation settings");
            A("激活状态：检测中…", "Activation: checking…");
            A("激活状态：已激活", "Activation: activated");
            A("激活状态：未激活", "Activation: not activated");
            A("激活状态：宽限期", "Activation: grace period");
            A("激活状态：未知", "Activation: unknown");
            A("主板功耗 ≈ CPU 封装 + 内存（本机没有整机功耗传感器）", "Board power ≈ CPU package + DRAM (no whole-system sensor here)");
            A("确定要卸载 Aegis System Suite？", "Uninstall Aegis System Suite?");
            A("卸载", "Uninstall");
            A("已卸载。若目录仍有残留，请稍后手动删除：", "Uninstalled. If files remain, delete this folder manually: ");
            A("当前系统没有 Windows Search（WSearch）服务", "Windows Search (WSearch) service is not available on this system");
            A("系统里没有 winget（应用安装程序），请先从 Microsoft Store 安装", "winget (App Installer) is missing; install it from the Microsoft Store");
        }

        public static string T(string zh)
        {
            if (!En || string.IsNullOrEmpty(zh)) return zh;
            string en;
            return Map.TryGetValue(zh, out en) ? en : zh;
        }

        public static string F(string pattern, params object[] args)
        {
            return string.Format(CultureInfo.InvariantCulture, T(pattern), args);
        }

        private const string Key = @"Software\AegisSystemSuite";

        public static void Load()
        {
            try
            {
                int? v = Reg.ReadDwordHkcu(Key, "Lang");
                En = v.HasValue && v.Value == 1;
            }
            catch { }
        }

        public static void Save()
        {
            try
            {
                string e;
                Reg.WriteDwordHkcu(Key, "Lang", En ? 1 : 0, out e);
            }
            catch { }
        }
    }

    // ---------------------------------------------------------------- 外部命令
    internal static class Cmd
    {
        public static string Run(string file, string arguments, int timeoutMs, out int exitCode, bool utf8 = false)
        {
            exitCode = -1;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(file, arguments);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                if (utf8)
                {
                    psi.StandardOutputEncoding = Encoding.UTF8;
                    psi.StandardErrorEncoding = Encoding.UTF8;
                }

                using (Process p = new Process())
                {
                    p.StartInfo = psi;
                    StringBuilder sb = new StringBuilder();
                    p.OutputDataReceived += delegate(object s, DataReceivedEventArgs e)
                    {
                        if (e.Data != null) sb.AppendLine(e.Data);
                    };
                    p.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e)
                    {
                        if (e.Data != null) sb.AppendLine(e.Data);
                    };
                    p.Start();
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();

                    if (!p.WaitForExit(timeoutMs))
                    {
                        try { p.Kill(); } catch { }
                        exitCode = -2;
                        return "TIMEOUT";
                    }
                    p.WaitForExit();
                    exitCode = p.ExitCode;
                    return sb.ToString();
                }
            }
            catch (Exception ex)
            {
                exitCode = -3;
                return "ERROR: " + ex.Message;
            }
        }

        public static string SystemTool(string name)
        {
            string dir = Environment.GetFolderPath(Environment.SpecialFolder.System);
            string p = Path.Combine(dir, name);
            if (File.Exists(p)) return p;
            string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string p2 = Path.Combine(win, name);
            if (File.Exists(p2)) return p2;
            return name;   // 交给 PATH 解析
        }

        public static string PowerShell
        {
            get
            {
                string dir = Environment.GetFolderPath(Environment.SpecialFolder.System);
                string p = Path.Combine(dir, @"WindowsPowerShell\v1.0\powershell.exe");
                return File.Exists(p) ? p : "powershell.exe";
            }
        }
    }

    // ---------------------------------------------------------------- 注册表
    internal static class Reg
    {
        private static RegistryKey BaseKey()
        {
            RegistryView view = RegistryView.Default;
            if (Environment.Is64BitOperatingSystem) view = RegistryView.Registry64;
            return RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view);
        }

        public static int? ReadDword(string subKey, string name)
        {
            try
            {
                using (RegistryKey b = BaseKey())
                {
                    using (RegistryKey k = b.OpenSubKey(subKey, false))
                    {
                        if (k == null) return null;
                        object v = k.GetValue(name, null);
                        if (v == null) return null;
                        try { return Convert.ToInt32(v, CultureInfo.InvariantCulture); }
                        catch { return null; }
                    }
                }
            }
            catch { return null; }
        }

        public static string ReadString(string subKey, string name)
        {
            try
            {
                using (RegistryKey b = BaseKey())
                {
                    using (RegistryKey k = b.OpenSubKey(subKey, false))
                    {
                        if (k == null) return null;
                        object v = k.GetValue(name, null);
                        return v == null ? null : v.ToString();
                    }
                }
            }
            catch { return null; }
        }

        public static bool WriteDword(string subKey, string name, int value, out string error)
        {
            error = null;
            try
            {
                using (RegistryKey b = BaseKey())
                {
                    using (RegistryKey k = b.CreateSubKey(subKey, true))
                    {
                        if (k == null)
                        {
                            error = "无法打开注册表项 HKLM\\" + subKey;
                            return false;
                        }
                        k.SetValue(name, value, RegistryValueKind.DWord);
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public static int? ReadDwordHkcu(string subKey, string name)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(subKey, false))
                {
                    if (k == null) return null;
                    object v = k.GetValue(name, null);
                    if (v == null) return null;
                    try { return Convert.ToInt32(v, CultureInfo.InvariantCulture); }
                    catch { return null; }
                }
            }
            catch { return null; }
        }

        public static bool WriteDwordHkcu(string subKey, string name, int value, out string error)
        {
            error = null;
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(subKey, true))
                {
                    if (k == null)
                    {
                        error = "无法打开注册表项 HKCU\\" + subKey;
                        return false;
                    }
                    k.SetValue(name, value, RegistryValueKind.DWord);
                }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public static bool WriteString(string subKey, string name, string value, out string error)
        {
            error = null;
            try
            {
                using (RegistryKey b = BaseKey())
                {
                    using (RegistryKey k = b.CreateSubKey(subKey, true))
                    {
                        if (k == null)
                        {
                            error = "无法打开注册表项 HKLM\\" + subKey;
                            return false;
                        }
                        k.SetValue(name, value, RegistryValueKind.String);
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public static bool WriteExpandString(string subKey, string name, string value, out string error)
        {
            error = null;
            try
            {
                using (RegistryKey b = BaseKey())
                {
                    using (RegistryKey k = b.CreateSubKey(subKey, true))
                    {
                        if (k == null)
                        {
                            error = "无法打开注册表项 HKLM\\" + subKey;
                            return false;
                        }
                        k.SetValue(name, value, RegistryValueKind.ExpandString);
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public static bool DeleteValue(string subKey, string name, out string error)        {
            error = null;
            try
            {
                using (RegistryKey b = BaseKey())
                {
                    using (RegistryKey k = b.OpenSubKey(subKey, true))
                    {
                        if (k == null) return true;          // 项不存在 → 目标状态已达成
                        if (k.GetValue(name, null) == null) return true;
                        k.DeleteValue(name, false);
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }
    }

    // 内置自签名证书的本机信任管理（安装/移除到 LocalMachine 的根 + 受信任发布者）
    internal static class CertTrust
    {
        public static System.Security.Cryptography.X509Certificates.X509Certificate2 Load()
        {
            byte[] raw = null;
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("cert.cer"))
            {
                if (s == null) return null;
                using (MemoryStream ms = new MemoryStream())
                {
                    s.CopyTo(ms);
                    raw = ms.ToArray();
                }
            }
            return new System.Security.Cryptography.X509Certificates.X509Certificate2(raw);
        }

        public static bool Install(out string message)
        {
            message = "";
            try
            {
                System.Security.Cryptography.X509Certificates.X509Certificate2 cert = Load();
                if (cert == null) { message = L.T("找不到内置证书"); return false; }
                foreach (System.Security.Cryptography.X509Certificates.StoreName sn in new
                    System.Security.Cryptography.X509Certificates.StoreName[] {
                        System.Security.Cryptography.X509Certificates.StoreName.Root,
                        System.Security.Cryptography.X509Certificates.StoreName.TrustedPublisher })
                {
                    using (System.Security.Cryptography.X509Certificates.X509Store store =
                        new System.Security.Cryptography.X509Certificates.X509Store(
                            sn, System.Security.Cryptography.X509Certificates.StoreLocation.LocalMachine))
                    {
                        store.Open(System.Security.Cryptography.X509Certificates.OpenFlags.ReadWrite);
                        store.Add(cert);
                        store.Close();
                    }
                }
                message = L.F("已把签名证书加入本机受信任根，签名校验会显示为有效。\r\n\r\n证书：{0}\r\n指纹：{1}",
                    cert.Subject, cert.Thumbprint);
                return true;
            }
            catch (Exception ex)
            {
                message = L.T("信任证书失败：") + ex.Message;
                return false;
            }
        }

        public static bool Remove(out string message)
        {
            message = "";
            try
            {
                System.Security.Cryptography.X509Certificates.X509Certificate2 cert = Load();
                if (cert == null) { message = L.T("找不到内置证书"); return false; }
                foreach (System.Security.Cryptography.X509Certificates.StoreName sn in new
                    System.Security.Cryptography.X509Certificates.StoreName[] {
                        System.Security.Cryptography.X509Certificates.StoreName.Root,
                        System.Security.Cryptography.X509Certificates.StoreName.TrustedPublisher })
                {
                    using (System.Security.Cryptography.X509Certificates.X509Store store =
                        new System.Security.Cryptography.X509Certificates.X509Store(
                            sn, System.Security.Cryptography.X509Certificates.StoreLocation.LocalMachine))
                    {
                        store.Open(System.Security.Cryptography.X509Certificates.OpenFlags.ReadWrite);
                        store.Remove(cert);
                        store.Close();
                    }
                }
                message = L.T("已移除证书信任");
                return true;
            }
            catch (Exception ex)
            {
                message = L.T("移除证书失败：") + ex.Message;
                return false;
            }
        }
    }

    internal sealed class OpResult
    {
        public bool Ok;
        public string Message = "";
        public string Warning = "";

        public OpResult() { }

        public OpResult(bool ok, string message)
        {
            Ok = ok;
            Message = message;
        }

        public static OpResult Success(string message)
        {
            return new OpResult(true, message);
        }

        public static OpResult Fail(string message)
        {
            return new OpResult(false, message);
        }
    }

    internal sealed class SysState
    {
        public bool UpdateEnabled = true;
        public bool FirewallOn = true;
        public bool RtpKnown;
        public bool Rtp;
        public bool RtpTamper;
        public string RtpNote = "";
        public int PowerIndex = -1;
        public string PowerName = "";
        public bool FastStartup;
        public bool ShowFileExt;
        public bool IndexOn = true;
        public bool WinDbg;
        public DumpInfo Dump;
        public int Activation = -1;
        public int UpdatePauseDays;
        public string Warning = "";
    }

    internal sealed class HardwareInfo
    {
        public string Board = "";
        public string Cpu = "";
        public string Memory = "";
        public string Disk = "";
        public string Gpu = "";
        public string Os = "";
    }

    internal sealed class LiveStats
    {
        public int Cpu = -1;
        public int Mem = -1;
        public int Disk = -1;
        public double CpuW = -1;     // CPU 封装功耗
        public double RamW = -1;     // 内存（RAPL DRAM 域）功耗
        public double SysW = -1;     // 整机功耗（Power Meter）
        public double BoardW = -1;   // 主板行显示值：整机功耗，取不到时 ≈ CPU+DRAM
        public bool BoardApprox;
        public int Gpu = -1;         // 显卡占用率
        public double GpuW = -1;     // 显卡功耗（AMD ADL / NVIDIA nvidia-smi）
        public int GpuTemp = -1;     // 显卡温度（AMD ADL）
        public string Note = "";
    }

    internal sealed class DumpInfo
    {
        public int Type = 7;
        public string TypeName = "";
        public string MiniDir = "";
        public string DumpFile = "";
        public bool Configured;
        public int MiniCount;
        public bool MemoryDumpExists;
    }

    // 实时功耗 / 负载：
    //   功耗 = Windows 性能计数器（Power Meter 整机 / Energy Meter 的 RAPL CPU·DRAM 域）
    //   负载 = GetSystemTimes 差分（CPU）、GlobalMemoryStatusEx（内存）、PhysicalDisk % Disk Time（磁盘）
    internal static class Live
    {
        private static PerformanceCounter _pcSys;
        private static PerformanceCounter _pcPkg;
        private static PerformanceCounter _pcDram;
        private static PerformanceCounter _pcDisk;
        private static PerformanceCounterCategory _gpuCat;
        private static PerformanceCounter[] _gpuPcs;
        private static int _gpuStamp;
        private static bool _gpuTried;
        private static bool _nvsmiTried;
        private static bool _nvsmiOk;
        private static bool _tried;
        private static ulong _pi, _pk, _pu;
        private static bool _hasPrev;

        public static void Init()
        {
            InitCounters();
            CpuPercent();          // 建立第一次采样基线
        }

        public static LiveStats Sample()
        {
            LiveStats s = new LiveStats();
            s.Cpu = CpuPercent();
            s.Mem = Sys.MemoryPercent();
            s.Disk = DiskPercent();
            InitCounters();
            s.SysW = ReadWatts(_pcSys);
            s.CpuW = ReadWatts(_pcPkg);
            s.RamW = ReadWatts(_pcDram);
            int ap, au, at;
            Adl.Read(out ap, out au, out at);
            s.GpuTemp = at;
            s.Gpu = au >= 0 ? au : GpuPercent();
            s.GpuW = ap > 0 ? (double)ap : GpuWatts();
            if (s.SysW > 0)
            {
                s.BoardW = s.SysW;
            }
            else if (s.CpuW > 0)
            {
                s.BoardW = s.CpuW + (s.RamW > 0 ? s.RamW : 0);
                s.BoardApprox = true;
            }
            return s;
        }

        // 显卡占用：显卡 3D 引擎的使用率（GPU Engine 计数器，多个进程求和后封顶 100%）
        private static int GpuPercent()
        {
            if (!_gpuTried)
            {
                _gpuTried = true;
                try { _gpuCat = new PerformanceCounterCategory("GPU Engine"); }
                catch { _gpuCat = null; }
            }
            if (_gpuCat == null) return -1;
            try
            {
                if (_gpuPcs == null || Environment.TickCount - _gpuStamp > 15000)
                {
                    _gpuStamp = Environment.TickCount;
                    if (_gpuPcs != null)
                    {
                        foreach (PerformanceCounter old in _gpuPcs)
                        {
                            try { old.Dispose(); } catch { }
                        }
                    }
                    string[] names = _gpuCat.GetInstanceNames();
                    List<PerformanceCounter> list = new List<PerformanceCounter>();
                    for (int i = 0; i < names.Length && list.Count < 40; i++)
                    {
                        if (names[i].IndexOf("engtype_3D", StringComparison.OrdinalIgnoreCase) < 0) continue;
                        try { list.Add(new PerformanceCounter("GPU Engine", "Utilization Percentage", names[i], true)); }
                        catch { }
                    }
                    if (list.Count == 0)
                    {
                        for (int i = 0; i < names.Length && list.Count < 20; i++)
                        {
                            try { list.Add(new PerformanceCounter("GPU Engine", "Utilization Percentage", names[i], true)); }
                            catch { }
                        }
                    }
                    _gpuPcs = list.ToArray();
                }
                float sum = 0;
                foreach (PerformanceCounter pc in _gpuPcs)
                {
                    try { sum += pc.NextValue(); } catch { }
                }
                if (sum < 0) sum = 0;
                if (sum > 100) sum = 100;
                return (int)Math.Round(sum);
            }
            catch { return -1; }
        }

        // 显卡功耗：nvidia-smi 能读到的才有；AMD/Intel 没有通用接口
        private static double GpuWatts()
        {
            if (!_nvsmiTried)
            {
                _nvsmiTried = true;
                try
                {
                    string p = Cmd.SystemTool("nvidia-smi.exe");
                    _nvsmiOk = !string.IsNullOrEmpty(p) && File.Exists(p);
                }
                catch { _nvsmiOk = false; }
            }
            if (!_nvsmiOk) return -1;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("nvidia-smi.exe",
                    "--query-gpu=power.draw --format=csv,noheader,nounits");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                using (Process p = Process.Start(psi))
                {
                    string o = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(1500);
                    if (!string.IsNullOrEmpty(o))
                    {
                        string first = o.Trim().Split('\n')[0].Trim();
                        double w;
                        if (double.TryParse(first, NumberStyles.Float, CultureInfo.InvariantCulture, out w)) return w;
                    }
                }
            }
            catch { }
            return -1;
        }

        private static void InitCounters()
        {
            if (_tried) return;
            _tried = true;
            _pcSys = FindCounter("Power Meter", "Power", null);
            _pcPkg = FindCounter("Energy Meter", "Power", "_pkg");
            _pcDram = FindCounter("Energy Meter", "Power", "_dram");
            _pcDisk = FindCounter("PhysicalDisk", "% Disk Time", "_Total");
            if (_pcDisk == null) _pcDisk = FindCounter("PhysicalDisk", "% Disk Time", null);
        }

        // suffix 为 null 时取第一个实例
        private static PerformanceCounter FindCounter(string category, string counter, string suffix)
        {
            try
            {
                PerformanceCounterCategory cat = new PerformanceCounterCategory(category);
                string[] names = cat.GetInstanceNames();
                if (names == null || names.Length == 0) return null;
                string pick = null;
                for (int i = 0; i < names.Length; i++)
                {
                    if (suffix == null) { pick = names[i]; break; }
                    if (names[i].EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) { pick = names[i]; break; }
                }
                if (pick == null) return null;
                PerformanceCounter pc = new PerformanceCounter(category, counter, pick, true);
                pc.NextValue();
                return pc;
            }
            catch { return null; }
        }

        private static double ReadWatts(PerformanceCounter pc)
        {
            if (pc == null) return -1;
            try
            {
                double v = pc.NextValue();
                if (v <= 0.5) return -1;
                double w = v > 500.0 ? v / 1000.0 : v;   // 多数计数器单位是 mW
                if (w <= 0 || w >= 2000) return -1;
                return w;
            }
            catch { return -1; }
        }

        private static int DiskPercent()
        {
            if (_pcDisk == null) return -1;
            try
            {
                double v = _pcDisk.NextValue();
                if (v < 0) v = 0;
                if (v > 100) v = 100;
                return (int)Math.Round(v);
            }
            catch { return -1; }
        }

        private static int CpuPercent()
        {
            try
            {
                FileTime idle, kernel, user;
                if (!GetSystemTimes(out idle, out kernel, out user)) return -1;
                ulong i = idle.ToU64(), k = kernel.ToU64(), u = user.ToU64();
                if (!_hasPrev)
                {
                    _pi = i; _pk = k; _pu = u;
                    _hasPrev = true;
                    return -1;
                }
                ulong di = i - _pi, dk = k - _pk, du = u - _pu;
                _pi = i; _pk = k; _pu = u;
                double total = dk + du;
                if (total <= 0) return -1;
                double busy = total - di;
                if (busy < 0) busy = 0;
                int pct = (int)Math.Round(busy * 100.0 / total);
                if (pct < 0) pct = 0;
                if (pct > 100) pct = 100;
                return pct;
            }
            catch { return -1; }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct FileTime
        {
            public uint Low;
            public uint High;
            public ulong ToU64() { return ((ulong)High << 32) | Low; }
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetSystemTimes(out FileTime idle, out FileTime kernel, out FileTime user);
    }

    // ---------------------------------------------------------------- 系统设置
    internal static class Sys
    {
        public static readonly Guid Saver = new Guid("a1841308-3541-4fab-bc81-f71556f20b4a");
        public static readonly Guid Balanced = new Guid("381b4222-f694-41f0-9685-ff5bb260df2e");
        public static readonly Guid HighPerf = new Guid("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c");

        private const string AuKey = @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU";
        private const string DefRtpKey = @"SOFTWARE\Microsoft\Windows Defender\Real-Time Protection";
        private const string DefPolicyKey = @"SOFTWARE\Policies\Microsoft\Windows Defender";
        private const string FwBase = @"SYSTEM\CurrentControlSet\Services\SharedAccess\Parameters\FirewallPolicy";
        private const string PowerKey = @"SYSTEM\CurrentControlSet\Control\Session Manager\Power";
        private const string CrashKey = @"SYSTEM\CurrentControlSet\Control\CrashControl";
        private const string UxKey = @"SOFTWARE\Microsoft\WindowsUpdate\UX\Settings";

        public static bool IsAdmin
        {
            get
            {
                try
                {
                    using (WindowsIdentity id = WindowsIdentity.GetCurrent())
                    {
                        return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
                    }
                }
                catch { return false; }
            }
        }

        // ---- 服务 ----
        private static int? ServiceStart(string name)
        {
            return Reg.ReadDword(@"SYSTEM\CurrentControlSet\Services\" + name, "Start");
        }

        private static bool SetServiceStart(string name, int start)
        {
            string e;
            return Reg.WriteDword(@"SYSTEM\CurrentControlSet\Services\" + name, "Start", start, out e);
        }

        private static void StopService(string name)
        {
            int ec;
            Cmd.Run(Cmd.SystemTool("sc.exe"), "stop " + name, 15000, out ec);
        }

        private static void StartService(string name)
        {
            int ec;
            Cmd.Run(Cmd.SystemTool("sc.exe"), "start " + name, 15000, out ec);
        }

        // ---- 1. 系统更新 ----
        public static bool UpdateDisabled
        {
            get
            {
                int start = ServiceStart("wuauserv").GetValueOrDefault(3);
                int policy = Reg.ReadDword(AuKey, "NoAutoUpdate").GetValueOrDefault(0);
                return start == 4 || policy == 1;
            }
        }

        public static bool UpdatesPaused
        {
            get
            {
                string s = Reg.ReadString(UxKey, "PauseUpdatesExpiryTime");
                if (string.IsNullOrEmpty(s)) return false;
                DateTime dt;
                if (!DateTime.TryParse(s, CultureInfo.InvariantCulture,
                        DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out dt)) return false;
                return dt > DateTime.UtcNow;
            }
        }

        public static int UpdatePauseDaysLeft
        {
            get
            {
                string s = Reg.ReadString(UxKey, "PauseUpdatesExpiryTime");
                if (string.IsNullOrEmpty(s)) return 0;
                DateTime dt;
                if (!DateTime.TryParse(s, CultureInfo.InvariantCulture,
                        DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out dt)) return 0;
                double d = (dt - DateTime.UtcNow).TotalDays;
                return d > 0 ? (int)Math.Ceiling(d) : 0;
            }
        }

        // 暂停更新 N 天：写 UX 设置 + 放开服务，到期自动恢复
        public static OpResult PauseUpdates(int days)
        {
            if (days <= 0) return OpResult.Fail(L.T("暂停天数无效"));
            DateTime now = DateTime.UtcNow;
            DateTime end = now.AddDays(days);
            const string fmt = "yyyy-MM-dd'T'HH:mm:ss'Z'";
            string sNow = now.ToString(fmt, CultureInfo.InvariantCulture);
            string sEnd = end.ToString(fmt, CultureInfo.InvariantCulture);
            string e;
            bool ok = Reg.WriteString(UxKey, "PauseUpdatesExpiryTime", sEnd, out e);
            ok &= Reg.WriteString(UxKey, "PauseFeatureUpdatesStartTime", sNow, out e);
            ok &= Reg.WriteString(UxKey, "PauseFeatureUpdatesEndTime", sEnd, out e);
            ok &= Reg.WriteString(UxKey, "PauseQualityUpdatesStartTime", sNow, out e);
            ok &= Reg.WriteString(UxKey, "PauseQualityUpdatesEndTime", sEnd, out e);
            Reg.WriteDword(UxKey, "FlightSettingsMaxPauseDays", 3650, out e);
            SetServiceStart("wuauserv", 3);
            Reg.DeleteValue(AuKey, "NoAutoUpdate", out e);
            Reg.DeleteValue(AuKey, "AUOptions", out e);

            if (UpdatesPaused)
                return OpResult.Success(L.F("系统更新已暂停 {0} 天，到期自动恢复", days));
            return OpResult.Fail(L.T("暂停设置未生效：") + e);
        }

        public static OpResult ResumeUpdates()
        {
            string e;
            Reg.DeleteValue(UxKey, "PauseUpdatesExpiryTime", out e);
            Reg.DeleteValue(UxKey, "PauseFeatureUpdatesStartTime", out e);
            Reg.DeleteValue(UxKey, "PauseFeatureUpdatesEndTime", out e);
            Reg.DeleteValue(UxKey, "PauseQualityUpdatesStartTime", out e);
            Reg.DeleteValue(UxKey, "PauseQualityUpdatesEndTime", out e);
            Reg.DeleteValue(AuKey, "NoAutoUpdate", out e);
            Reg.DeleteValue(AuKey, "AUOptions", out e);
            SetServiceStart("wuauserv", 3);
            StartService("wuauserv");
            return OpResult.Success(L.T("系统更新已恢复"));
        }

        public static OpResult SetUpdate(bool enable)
        {
            if (enable)
            {
                bool ok1 = SetServiceStart("wuauserv", 3);
                SetServiceStart("UsoSvc", 2);
                string e;
                Reg.DeleteValue(AuKey, "NoAutoUpdate", out e);
                Reg.DeleteValue(AuKey, "AUOptions", out e);
                Reg.DeleteValue(UxKey, "PauseUpdatesExpiryTime", out e);
                Reg.DeleteValue(UxKey, "PauseFeatureUpdatesStartTime", out e);
                Reg.DeleteValue(UxKey, "PauseFeatureUpdatesEndTime", out e);
                Reg.DeleteValue(UxKey, "PauseQualityUpdatesStartTime", out e);
                Reg.DeleteValue(UxKey, "PauseQualityUpdatesEndTime", out e);
                if (!UpdateDisabled)
                {
                    OpResult r = OpResult.Success(L.T("系统更新已启用，下次检查时恢复"));
                    if (!ok1) r.Warning = "wuauserv 服务启动类型写入被拒绝";
                    else if (Reg.ReadDword(AuKey, "AUOptions").GetValueOrDefault(0) == 1)
                        r.Warning = "策略项 AUOptions 未能清除，可能被组策略锁定";
                    return r;
                }
                return OpResult.Fail(L.T("启用失败：注册表写入被系统拒绝") + (ok1 ? "" : "（wuauserv 服务项）"));
            }
            else
            {
                StopService("wuauserv");
                StopService("UsoSvc");
                SetServiceStart("wuauserv", 4);
                SetServiceStart("UsoSvc", 4);
                string e;
                Reg.WriteDword(AuKey, "NoAutoUpdate", 1, out e);
                Reg.WriteDword(AuKey, "AUOptions", 1, out e);
                if (UpdateDisabled)
                {
                    OpResult r = OpResult.Success(L.T("系统更新已禁止（服务已停止并禁用）"));
                    r.Warning = "若之后被 Windows 自动恢复，请再点一次";
                    return r;
                }
                return OpResult.Fail(L.T("禁止失败：可能被系统保护策略拒绝"));
            }
        }

        // ---- 2. 防火墙 ----
        public static bool FirewallOn
        {
            get
            {
                int dom = Reg.ReadDword(FwBase + @"\DomainProfile", "EnableFirewall").GetValueOrDefault(1);
                int std = Reg.ReadDword(FwBase + @"\StandardProfile", "EnableFirewall").GetValueOrDefault(1);
                int pub = Reg.ReadDword(FwBase + @"\PublicProfile", "EnableFirewall").GetValueOrDefault(1);
                return dom == 1 || std == 1 || pub == 1;
            }
        }

        public static OpResult SetFirewall(bool on)
        {
            int ec;
            Cmd.Run(Cmd.SystemTool("netsh.exe"), "advfirewall set allprofiles state " + (on ? "on" : "off"), 30000, out ec);
            if (FirewallOn == on)
                return OpResult.Success(L.T(on ? "防火墙已开启（所有网络配置文件）" : "防火墙已关闭（所有网络配置文件）"));

            // 备用通道：PowerShell 网络策略模块
            string ps = "Set-NetFirewallProfile -All -Enabled " + (on ? "True" : "False");
            Cmd.Run(Cmd.PowerShell, "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"" + ps + "\"", 30000, out ec);
            if (FirewallOn == on)
                return OpResult.Success(on ? "防火墙已开启（所有网络配置文件）" : "防火墙已关闭（所有网络配置文件）");

            return OpResult.Fail(L.T("防火墙设置未生效，可能被组策略锁定"));
        }

        // ---- 3. Defender 实时保护 ----
        private static bool? QueryRtp(out bool tamper, out string note)
        {
            tamper = false;
            note = "";
            string script = "try{$s=Get-MpComputerStatus -ErrorAction Stop;'RTP='+$s.RealTimeProtectionEnabled;'TP='+$s.IsTamperProtected}catch{'RTP=ERR:'+$_.Exception.Message}";
            string args = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"" + script + "\"";
            int ec;
            string outp = Cmd.Run(Cmd.PowerShell, args, 30000, out ec);
            bool? rtp = null;
            string[] lines = outp.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string t = lines[i].Trim();
                if (t == "RTP=True") rtp = true;
                else if (t == "RTP=False") rtp = false;
                else if (t.StartsWith("RTP=ERR"))
                {
                    note = t.Substring(4).Trim();
                    if (note.Length > 90) note = note.Substring(0, 90);
                }
                else if (t == "TP=True") tamper = true;
                else if (t == "TP=False") tamper = false;
            }
            if (rtp == null && note.Length == 0) note = "未检测到 Defender";
            return rtp;
        }

        public static bool? QueryRtpPublic(out bool tamper, out string note)
        {
            return QueryRtp(out tamper, out note);
        }

        public static OpResult SetRtp(bool enable)
        {
            bool tamper;
            string note;
            bool? before = QueryRtp(out tamper, out note);
            if (before == enable)
                return OpResult.Success(L.T(enable ? "实时保护已开启" : "实时保护已关闭"));
            if (!before.HasValue)
                return OpResult.Fail(L.T("无法读取 Defender 状态：") + note);

            string ps = enable
                ? "Set-MpPreference -DisableRealtimeMonitoring $false"
                : "Set-MpPreference -DisableRealtimeMonitoring $true";
            int ec;
            string outp = Cmd.Run(Cmd.PowerShell, "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"" + ps + "\"", 30000, out ec);

            bool? after = QueryRtp(out tamper, out note);
            if (after == enable)
                return OpResult.Success(enable ? "实时保护已开启" : "实时保护已关闭");

            // 备用通道：注册表
            string e;
            if (enable)
            {
                Reg.DeleteValue(DefRtpKey, "DisableRealtimeMonitoring", out e);
                Reg.DeleteValue(DefPolicyKey, "DisableAntiSpyware", out e);
            }
            else
            {
                Reg.WriteDword(DefRtpKey, "DisableRealtimeMonitoring", 1, out e);
                Reg.WriteDword(DefPolicyKey, "DisableAntiSpyware", 1, out e);
            }
            bool? after2 = QueryRtp(out tamper, out note);
            if (after2 == enable)
            {
                OpResult r = OpResult.Success(L.T(enable ? "实时保护已开启" : "实时保护已关闭"));
                r.Warning = "已通过注册表设置，重启后完全生效";
                return r;
            }

            if (!enable && tamper)
                return OpResult.Fail(L.T("无法关闭：Windows“篡改防护”已开启，请在 安全中心 → 病毒和威胁防护 → 管理设置 中关闭“篡改防护”后重试"));
            if (!enable)
                return OpResult.Fail(L.T("无法关闭实时保护，系统拒绝了该操作") + Brief(outp));
            return OpResult.Fail(L.T("无法开启实时保护") + Brief(outp));
        }

        private static string Brief(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Replace("\r", " ").Replace("\n", " ").Trim();
            if (s.StartsWith("TIMEOUT")) return "（命令超时）";
            if (s.Length > 80) s = s.Substring(0, 80) + "…";
            return s.Length == 0 ? "" : "：" + s;
        }

        // ---- 4. 电源模式 ----
        private const string GuidPattern = "[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}";

        public static Guid? ActiveScheme()
        {
            int ec;
            string outp = Cmd.Run(Cmd.SystemTool("powercfg.exe"), "/getactivescheme", 15000, out ec);
            Match m = Regex.Match(outp, GuidPattern);
            if (ec == 0 && m.Success) return new Guid(m.Value);
            return null;
        }

        public static OpResult SetPower(int index)
        {
            Guid target;
            string label;
            if (index == 0) { target = Saver; label = "节能"; }
            else if (index == 1) { target = Balanced; label = "平衡"; }
            else { target = HighPerf; label = "高性能"; }

            Guid? active = ActiveScheme();
            if (active == target)
                return OpResult.Success(L.F("电源模式已是“{0}”", L.T(label)));
            int ec;
            string outp = Cmd.Run(Cmd.SystemTool("powercfg.exe"), "/setactive " + target.ToString("D"), 20000, out ec);
            if (ActiveScheme() == target)
                return OpResult.Success(L.F("电源模式已切换为“{0}”", L.T(label)));

            if (index == 2)
            {
                // 高性能方案可能被隐藏：复制一份再激活
                string dup = Cmd.Run(Cmd.SystemTool("powercfg.exe"), "/duplicatescheme " + HighPerf.ToString("D"), 20000, out ec);
                Match m = Regex.Match(dup, GuidPattern);
                Guid? dupGuid = m.Success ? (Guid?)new Guid(m.Value) : null;
                if (dupGuid.HasValue)
                {
                    Cmd.Run(Cmd.SystemTool("powercfg.exe"), "/setactive " + dupGuid.Value.ToString("D"), 20000, out ec);
                    if (ActiveScheme() == dupGuid.Value)
                        return OpResult.Success(L.T("电源模式已切换为“高性能”（新建方案）"));
                }
                Cmd.Run(Cmd.SystemTool("powercfg.exe"), "/setactive SCHEME_MAX", 20000, out ec);
                Guid? now = ActiveScheme();
                if (now.HasValue && (now.Value == HighPerf || (dupGuid.HasValue && now.Value == dupGuid.Value)))
                    return OpResult.Success(L.T("电源模式已切换为“高性能”"));
            }

            return OpResult.Fail(L.T("切换失败") + Brief(outp));
        }

        public static int PowerIndex(Guid? g)
        {
            if (!g.HasValue) return -1;
            if (g.Value == Saver) return 0;
            if (g.Value == Balanced) return 1;
            if (g.Value == HighPerf) return 2;
            return -1;
        }

        public static string PowerName(Guid? g)
        {
            if (!g.HasValue) return "未知";
            int i = PowerIndex(g);
            if (i == 0) return "节能";
            if (i == 1) return "平衡";
            if (i == 2) return "高性能";
            return "自定义方案";
        }

        // ---- 5. 快速启动 ----
        public static bool FastStartup
        {
            get { return Reg.ReadDword(PowerKey, "HiberbootEnabled").GetValueOrDefault(0) == 1; }
        }

        public static bool HibernateEnabled
        {
            get { return Reg.ReadDword(@"SYSTEM\CurrentControlSet\Control\Power", "HibernateEnabled").GetValueOrDefault(0) == 1; }
        }

        public static OpResult SetFastStartup(bool on)
        {
            string e;
            if (on)
            {
                int ec;
                Cmd.Run(Cmd.SystemTool("powercfg.exe"), "/hibernate on", 20000, out ec);
                if (!Reg.WriteDword(PowerKey, "HiberbootEnabled", 1, out e))
                    return OpResult.Fail(L.T("写入失败：") + e);
                if (!FastStartup) return OpResult.Fail(L.T("快速启动设置未生效"));
                OpResult r = OpResult.Success(L.T("快速启动已开启，下次关机后生效"));
                if (!HibernateEnabled) r.Warning = "系统休眠未启用，快速启动可能无法生效";
                return r;
            }
            else
            {
                if (!Reg.WriteDword(PowerKey, "HiberbootEnabled", 0, out e))
                    return OpResult.Fail("写入失败：" + e);
                if (FastStartup) return OpResult.Fail(L.T("快速启动设置未生效"));
                return OpResult.Success(L.T("快速启动已关闭，下次关机后生效"));
            }
        }

        // ---- 快捷入口（跳转系统设置页） ----
        private static bool StartDetached(string file, string args, bool shellExecute)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(file);
                if (!string.IsNullOrEmpty(args)) psi.Arguments = args;
                psi.UseShellExecute = shellExecute;
                psi.CreateNoWindow = !shellExecute;
                psi.WindowStyle = ProcessWindowStyle.Normal;
                Process p = Process.Start(psi);
                if (p != null) p.Dispose();
                return true;
            }
            catch { return false; }
        }

        private static bool TryUri(string uri)
        {
            // 本程序以管理员身份运行，UWP/设置页直接激活容易被系统拒绝：
            // 先交给资源管理器（中权限）转发，失败再直接 ShellExecute。
            if (StartDetached(Cmd.SystemTool("explorer.exe"), "\"" + uri + "\"", false)) return true;
            return StartDetached(uri, null, true);
        }

        public static OpResult OpenUri(string uri, string label)
        {
            if (TryUri(uri)) return OpResult.Success(L.F("已打开「{0}」", L.T(label)));
            return OpResult.Fail(L.F("无法打开「{0}」，请手动进入系统设置", L.T(label)));
        }

        public static OpResult OpenAdvancedSystem()
        {
            string exe = Cmd.SystemTool("SystemPropertiesAdvanced.exe");
            if (StartDetached(exe, null, true))
                return OpResult.Success(L.T("已打开「高级系统设置」"));
            if (StartDetached(exe, null, false))
                return OpResult.Success(L.T("已打开「高级系统设置」"));
            if (StartDetached(Cmd.SystemTool("rundll32.exe"), "shell32.dll,Control_RunDLL sysdm.cpl,,3", false))
                return OpResult.Success(L.T("已打开「高级系统设置」"));
            return OpResult.Fail(L.T("无法打开「高级系统设置」"));
        }

        public static OpResult OpenDisplay()
        {
            return OpenUri("ms-settings:display", "屏幕设置");
        }

        public static OpResult OpenThemes()
        {
            return OpenUri("ms-settings:themes", "主题设置");
        }

        public static OpResult OpenEnvironmentVariables()
        {
            if (StartDetached(Cmd.SystemTool("rundll32.exe"), "sysdm.cpl,EditEnvironmentVariables", false))
                return OpResult.Success(L.T("已打开「环境变量」"));
            if (StartDetached(Cmd.SystemTool("SystemPropertiesAdvanced.exe"), null, false))
                return OpResult.Success(L.T("已打开「系统属性」，请在“高级”中点击“环境变量”"));
            return OpResult.Fail(L.T("无法打开「环境变量」"));
        }

        public static OpResult OpenTamperProtection()
        {
            string[] uris = new string[] { "windowsdefender://threatsettings", "windowsdefender://threat", "ms-settings:windowsdefender" };
            for (int i = 0; i < uris.Length; i++)
            {
                if (TryUri(uris[i]))
                    return OpResult.Success(L.T("已打开「Windows 安全中心 → 病毒和威胁防护设置」"));
            }
            return OpResult.Fail(L.T("无法打开 Windows 安全中心，请从开始菜单手动进入"));
        }

        public static OpResult OpenComputerManagement()
        {
            string msc = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "compmgmt.msc");
            if (File.Exists(msc) && StartDetached(msc, null, true))
                return OpResult.Success(L.T("已打开「计算机管理」"));
            if (File.Exists(msc) && StartDetached(Cmd.SystemTool("mmc.exe"), "\"" + msc + "\"", false))
                return OpResult.Success(L.T("已打开「计算机管理」"));
            return OpResult.Fail(L.T("无法打开「计算机管理」（找不到 compmgmt.msc）"));
        }

        public static OpResult OpenGroupPolicy()
        {
            string msc = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "gpedit.msc");
            if (!File.Exists(msc))
                return OpResult.Fail(L.T("当前系统没有「组策略编辑器」：Windows 家庭版不包含 gpedit.msc"));
            if (StartDetached(msc, null, true))
                return OpResult.Success(L.T("已打开「本地组策略编辑器」"));
            if (StartDetached(Cmd.SystemTool("mmc.exe"), "\"" + msc + "\"", false))
                return OpResult.Success(L.T("已打开「本地组策略编辑器」"));
            return OpResult.Fail(L.T("无法打开「本地组策略编辑器」"));
        }

        public static OpResult OpenRegistryEditor()
        {
            string exe = Cmd.SystemTool("regedit.exe");
            if (StartDetached(exe, null, false))
                return OpResult.Success(L.T("已打开「注册表编辑器」"));
            if (StartDetached(exe, null, true))
                return OpResult.Success(L.T("已打开「注册表编辑器」"));
            return OpResult.Fail(L.T("无法打开「注册表编辑器」"));
        }

        public static OpResult OpenHostsFile()
        {
            string hosts = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"drivers\etc\hosts");
            if (!File.Exists(hosts))
                return OpResult.Fail(L.T("找不到 hosts 文件：") + hosts);
            if (StartDetached(Cmd.SystemTool("notepad.exe"), "\"" + hosts + "\"", false))
                return OpResult.Success(L.T("已用记事本打开 hosts（管理员权限保存）"));
            if (StartDetached(hosts, null, true))
                return OpResult.Success(L.T("已打开 hosts 文件"));
            return OpResult.Fail(L.T("无法打开 hosts 文件"));
        }

        public static OpResult OpenSoundSettings()
        {
            if (StartDetached(Cmd.SystemTool("rundll32.exe"), "shell32.dll,Control_RunDLL mmsys.cpl,,0", false))
                return OpResult.Success(L.T("已打开「声音」设置（播放设备）"));
            if (StartDetached(Cmd.SystemTool("control.exe"), "mmsys.cpl", false))
                return OpResult.Success(L.T("已打开「声音」设置（播放设备）"));
            return OpResult.Fail(L.T("无法打开「声音」设置"));
        }

        public static OpResult OpenThisPc()
        {
            // 交给 shell 打开，避免每次多出一个 explorer 进程
            if (StartDetached("shell:MyComputerFolder", null, true))
                return OpResult.Success(L.T("已打开「此电脑」"));
            if (StartDetached(Cmd.SystemTool("explorer.exe"), "shell:MyComputerFolder", false))
                return OpResult.Success(L.T("已打开「此电脑」"));
            return OpResult.Fail(L.T("无法打开「此电脑」"));
        }

        // ---- 6. 文件扩展名显示 ----
        private const string ExplorerAdvanced = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";

        public static bool ShowFileExt
        {
            get { return Reg.ReadDwordHkcu(ExplorerAdvanced, "HideFileExt").GetValueOrDefault(1) == 0; }
        }

        public static OpResult SetShowFileExt(bool show)
        {
            string e;
            if (!Reg.WriteDwordHkcu(ExplorerAdvanced, "HideFileExt", show ? 0 : 1, out e))
                return OpResult.Fail(L.T("写入注册表失败：") + e);
            NotifyExplorer();
            return OpResult.Success(L.T(show ? "已显示文件扩展名" : "已隐藏文件扩展名"));
        }

        [DllImport("shell32.dll")]
        private static extern void SHChangeNotify(int eventId, uint flags, IntPtr item1, IntPtr item2);

        private static void NotifyExplorer()
        {
            try { SHChangeNotify(0x08000000, 0x0000, IntPtr.Zero, IntPtr.Zero); }   // SHCNE_ASSOCCHANGED
            catch { }
        }

        // ---- 7. 全盘索引（Windows Search） ----
        public static bool IndexOn
        {
            get { return Reg.ReadDword(@"SYSTEM\CurrentControlSet\Services\WSearch", "Start").GetValueOrDefault(2) != 4; }
        }

        public static OpResult SetIndexing(bool enable)
        {
            if (ServiceStart("WSearch") == null)
                return OpResult.Fail(L.T("当前系统没有 Windows Search（WSearch）服务"));

            if (enable)
            {
                SetServiceStart("WSearch", 2);
                StartService("WSearch");
                if (!IndexOn) return OpResult.Fail(L.T("开启失败：WSearch 服务启动类型写入被拒绝"));
                OpResult r = OpResult.Success(L.T("全盘索引已开启（Windows Search 服务已启动）"));
                if (!ServiceStateIs("WSearch", "RUNNING", 4000)) r.Warning = L.T("服务正在启动，稍等几秒生效");
                return r;
            }
            StopService("WSearch");
            SetServiceStart("WSearch", 4);
            if (IndexOn) return OpResult.Fail(L.T("关闭失败：服务被系统保护，无法禁用"));
            OpResult rr = OpResult.Success(L.T("全盘索引已关闭（开始菜单 / 资源管理器搜索将不可用）"));
            if (!ServiceStateIs("WSearch", "STOPPED", 5000)) rr.Warning = L.T("服务正在停止，几秒后彻底关闭");
            return rr;
        }

        private static bool ServiceStateIs(string name, string token, int waitMs)
        {
            int waited = 0;
            while (waited <= waitMs)
            {
                int ec;
                string o = Cmd.Run(Cmd.SystemTool("sc.exe"), "query " + name, 10000, out ec);
                if (o.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0) return true;
                System.Threading.Thread.Sleep(300);
                waited += 300;
            }
            return false;
        }

        // ---- 8. 其它入口 ----
        public static OpResult OpenStartupApps()
        {
            if (TryUri("ms-settings:startupapps"))
                return OpResult.Success(L.T("已打开「启动应用」设置"));
            if (StartDetached("shell:startup", null, true))
                return OpResult.Success(L.T("已打开「启动」文件夹"));
            return OpResult.Fail(L.T("无法打开自启动项设置"));
        }

        public static OpResult OpenVirtualMemory()
        {
            string exe = Cmd.SystemTool("SystemPropertiesPerformance.exe");
            if (StartDetached(exe, null, true))
                return OpResult.Success(L.T("已打开「性能选项」，请点“高级 → 更改”设置虚拟内存"));
            if (StartDetached(exe, null, false))
                return OpResult.Success(L.T("已打开「性能选项」，请点“高级 → 更改”设置虚拟内存"));
            if (StartDetached(Cmd.SystemTool("SystemPropertiesAdvanced.exe"), null, true))
                return OpResult.Success(L.T("已打开「系统属性 → 高级」"));
            return OpResult.Fail(L.T("无法打开虚拟内存设置"));
        }

        public static void RemoveDefenderExclusion(string dir)
        {
            string q = dir.Replace("'", "''");
            int ec;
            Cmd.Run(Cmd.PowerShell,
                "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"try{Remove-MpPreference -ExclusionPath '" + q + "';Remove-MpPreference -ExclusionProcess 'AegisSystemSuite.exe'}catch{}\"",
                30000, out ec);
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(
                    @"SOFTWARE\Microsoft\Windows Defender\Exclusions\Paths", true))
                {
                    if (k != null && k.GetValue(dir, null) != null) k.DeleteValue(dir, false);
                }
            }
            catch { }
        }

        public static OpResult OpenAppSettings()
        {
            if (TryUri("ms-settings:appsfeatures"))
                return OpResult.Success(L.T("已打开「应用和功能」"));
            if (StartDetached(Cmd.SystemTool("control.exe"), "/name Microsoft.ProgramsAndFeatures", false))
                return OpResult.Success(L.T("已打开「程序和功能」"));
            return OpResult.Fail(L.T("无法打开软件管理界面"));
        }

        // 卸载残留：调出 RogueCleaner（流氓软件克星）
        public static OpResult OpenRogueCleaner()
        {
            string exe = ResolveRogueCleaner();
            if (string.IsNullOrEmpty(exe))
                return OpResult.Fail(L.T("没找到 RogueCleaner，请把它放到程序目录下"));
            if (StartDetached(exe, null, true))
                return OpResult.Success(L.T("已调出 RogueCleaner（流氓软件克星）"));
            return OpResult.Fail(L.T("无法启动 RogueCleaner"));
        }

        public static string RogueCleanerPath { get { return ResolveRogueCleaner(); } }

        private static string ResolveRogueCleaner()
        {
            string dir = Application.StartupPath;
            try
            {
                string[] near = Directory.GetFiles(dir, "RogueCleaner*.exe");
                if (near.Length > 0) return near[0];
                string sub = Path.Combine(dir, "RogueCleaner");
                if (Directory.Exists(sub))
                {
                    string[] inner = Directory.GetFiles(sub, "*.exe");
                    if (inner.Length > 0) return inner[0];
                }
            }
            catch { }

            try
            {
                string target = Path.Combine(
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AegisSystemSuite"),
                    "RogueCleaner.exe");
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("rogue.bin"))
                {
                    if (s == null) return File.Exists(target) ? target : null;
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    if (!File.Exists(target) || new FileInfo(target).Length != s.Length)
                    {
                        using (FileStream fs = File.Create(target)) s.CopyTo(fs);
                    }
                }
                return File.Exists(target) ? target : null;
            }
            catch { return null; }
        }

        public static OpResult OpenHyperV()
        {
            string msc = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "virtmgmt.msc");
            if (File.Exists(msc) && StartDetached(msc, null, true))
                return OpResult.Success(L.T("已打开「Hyper-V 管理器」"));
            if (StartDetached(Cmd.SystemTool("optionalfeatures.exe"), null, false))
                return OpResult.Success(L.T("未安装 Hyper-V，已打开「启用或关闭 Windows 功能」"));
            return OpResult.Fail(L.T("无法打开虚拟机管理"));
        }

        public static OpResult OpenActivation()
        {
            if (TryUri("ms-settings:activation"))
                return OpResult.Success(L.T("已打开「激活」设置"));
            if (StartDetached(Cmd.SystemTool("slui.exe"), null, false))
                return OpResult.Success(L.T("已打开 Windows 激活窗口"));
            return OpResult.Fail(L.T("无法打开激活设置"));
        }

        // 返回 1=已激活, 0=未激活, 2/3/5/6=宽限期, -1=未知
        public static int QueryActivation()
        {
            try
            {
                int ec;
                string script = "try{$p=Get-CimInstance SoftwareLicensingProduct -Filter 'PartialProductKey is not null' -ErrorAction Stop|Select-Object -First 1;'LIC='+$p.LicenseStatus}catch{'LIC=-1'}";
                string outp = Cmd.Run(Cmd.PowerShell,
                    "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"" + script + "\"", 20000, out ec);
                Match m = Regex.Match(outp, @"LIC=(-?\d+)");
                if (m.Success)
                {
                    int v;
                    if (int.TryParse(m.Groups[1].Value, out v)) return v;
                }
            }
            catch { }
            return -1;
        }

        public static OpResult OpenAdminCmd()
        {
            if (StartDetached(Cmd.SystemTool("cmd.exe"), "/k cd /d \"%USERPROFILE%\"", true))
                return OpResult.Success(L.T("已以管理员身份打开命令提示符"));
            return OpResult.Fail(L.T("无法打开命令提示符"));
        }

        // ---- 9. 蓝屏转储 ----
        public static DumpInfo ReadDump()
        {
            DumpInfo d = new DumpInfo();
            try
            {
                d.Type = Reg.ReadDword(CrashKey, "CrashDumpEnabled").GetValueOrDefault(7);
                string mini = Reg.ReadString(CrashKey, "MinidumpDir");
                string dump = Reg.ReadString(CrashKey, "DumpFile");
                if (string.IsNullOrEmpty(mini)) mini = @"%SystemRoot%\Minidump";
                if (string.IsNullOrEmpty(dump)) dump = @"%SystemRoot%\MEMORY.dmp";
                d.MiniDir = Environment.ExpandEnvironmentVariables(mini);
                d.DumpFile = Environment.ExpandEnvironmentVariables(dump);
                d.TypeName = DumpTypeName(d.Type);
                bool miniOk = d.MiniDir.TrimEnd('\\').EndsWith("Minidump", StringComparison.OrdinalIgnoreCase);
                bool fileOk = d.DumpFile.TrimEnd('\\').EndsWith("MEMORY.dmp", StringComparison.OrdinalIgnoreCase);
                d.Configured = (d.Type == 3 || d.Type == 1) && miniOk && fileOk;
                try { if (Directory.Exists(d.MiniDir)) d.MiniCount = Directory.GetFiles(d.MiniDir, "*.dmp").Length; }
                catch { }
                try { d.MemoryDumpExists = File.Exists(d.DumpFile); }
                catch { }
            }
            catch { }
            return d;
        }

        private static string DumpTypeName(int t)
        {
            switch (t)
            {
                case 0: return "无转储（蓝屏不生成日志）";
                case 1: return "完整内存转储";
                case 2: return "内核内存转储";
                case 3: return "小内存转储（256KB）";
                case 7: return "自动内存转储";
                default: return "转储类型 " + t;
            }
        }

        // full = true 设完整内存转储，false 设小内存转储（256KB，日常推荐）
        public static OpResult SetDumpType(bool full)
        {
            int type = full ? 1 : 3;
            string e1, e2, e3;
            Reg.WriteDword(CrashKey, "CrashDumpEnabled", type, out e1);
            Reg.WriteExpandString(CrashKey, "MinidumpDir", @"%SystemRoot%\Minidump", out e2);
            Reg.WriteExpandString(CrashKey, "DumpFile", @"%SystemRoot%\MEMORY.dmp", out e3);

            DumpInfo d = ReadDump();
            try
            {
                if (!Directory.Exists(d.MiniDir)) Directory.CreateDirectory(d.MiniDir);
            }
            catch { }

            if (d.Type != type) return OpResult.Fail(L.T("设置未生效：") + e1);

            if (full)
            {
                OpResult rf = OpResult.Success(L.T("已设为「完整内存转储」，蓝屏后生成 ") + d.DumpFile);
                rf.Warning = "完整转储体积≈物理内存，页面文件需足够大";
                return rf;
            }
            OpResult r = OpResult.Success(L.T("已设为「小内存转储（256KB）」，路径 ") + d.MiniDir);
            if (!Directory.Exists(d.MiniDir)) r.Warning = "Minidump 目录创建失败，蓝屏日志可能写不进来";
            return r;
        }

        public static OpResult OpenMinidumpDir()
        {
            DumpInfo d = ReadDump();
            try
            {
                if (!Directory.Exists(d.MiniDir)) Directory.CreateDirectory(d.MiniDir);
            }
            catch { }
            if (!Directory.Exists(d.MiniDir)) return OpResult.Fail(L.T("目录不存在且无法创建：") + d.MiniDir);
            if (StartDetached(Cmd.SystemTool("explorer.exe"), "\"" + d.MiniDir + "\"", false))
                return OpResult.Success(L.F("已打开 {0}（{1} 个 .dmp）", d.MiniDir, d.MiniCount));
            return OpResult.Fail(L.T("无法打开 ") + d.MiniDir);
        }

        public static OpResult OpenMemoryDump()
        {
            DumpInfo d = ReadDump();
            if (File.Exists(d.DumpFile))
            {
                if (StartDetached(Cmd.SystemTool("explorer.exe"), "/select,\"" + d.DumpFile + "\"", false))
                    return OpResult.Success(L.T("已在资源管理器中定位 MEMORY.dmp"));
            }
            string dir = Path.GetDirectoryName(d.DumpFile);
            if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir) &&
                StartDetached(Cmd.SystemTool("explorer.exe"), "\"" + dir + "\"", false))
                return OpResult.Success(L.T("MEMORY.dmp 还没生成，已打开其所在目录 ") + dir);
            return OpResult.Fail(L.T("无法打开转储所在目录"));
        }

        // ---- 10. WinDbg ----
        // 商店版是 MSIX（包名 Microsoft.WinDbg），安装目录在 WindowsApps 下且受 ACL 限制，
        // 只看文件很容易误判成「未安装」，所以用 Get-AppxPackage 查包 + 文件系统双通道。
        private static string _appxCache = null;
        private static string _appxVersion = "";

        public static void ResetWinDbgCache()
        {
            _appxCache = null;
            _appxVersion = "";
        }

        private static void QueryAppxWinDbg()
        {
            if (_appxCache != null) return;
            _appxCache = "";
            try
            {
                int ec;
                string script = "[Console]::OutputEncoding=[Text.Encoding]::UTF8;" +
                                "$p=Get-AppxPackage -Name Microsoft.WinDbg -ErrorAction SilentlyContinue|Select-Object -First 1;" +
                                "if($p){'APX='+$p.Version+'|'+$p.InstallLocation}else{'APX=none'}";
                string outp = Cmd.Run(Cmd.PowerShell,
                    "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"" + script + "\"", 20000, out ec);
                foreach (string raw in outp.Split('\n'))
                {
                    string t = raw.Trim();
                    if (!t.StartsWith("APX=")) continue;
                    string body = t.Substring(4).Trim();
                    if (body == "none" || body.Length == 0) return;
                    string[] parts = body.Split('|');
                    _appxVersion = parts[0].Trim();
                    if (parts.Length > 1) _appxCache = parts[1].Trim().TrimEnd('\\');
                }
            }
            catch { }
        }

        public static bool WinDbgInstalled
        {
            get
            {
                if (!string.IsNullOrEmpty(FindWinDbg())) return true;
                QueryAppxWinDbg();
                return !string.IsNullOrEmpty(_appxCache);
            }
        }

        public static string WinDbgVersion
        {
            get
            {
                string exe = FindWinDbg();
                if (!string.IsNullOrEmpty(exe))
                {
                    try
                    {
                        FileVersionInfo v = FileVersionInfo.GetVersionInfo(exe);
                        if (!string.IsNullOrEmpty(v.FileVersion)) return v.FileVersion;
                        if (!string.IsNullOrEmpty(v.ProductVersion)) return v.ProductVersion;
                    }
                    catch { }
                }
                QueryAppxWinDbg();
                return _appxVersion;
            }
        }

        private static string WinDbgPackageRoot()
        {
            try
            {
                string path = @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages";
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(path, false))
                {
                    if (k == null) return null;
                    string[] names = k.GetSubKeyNames();
                    for (int i = 0; i < names.Length; i++)
                    {
                        if (names[i].StartsWith("Microsoft.WinDbg_", StringComparison.OrdinalIgnoreCase))
                        {
                            using (RegistryKey p = k.OpenSubKey(names[i], false))
                            {
                                if (p == null) return "";
                                object v = p.GetValue("PackageRootFolder", null);
                                return v == null ? "" : v.ToString();
                            }
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        private static string FindWinDbg()
        {
            try
            {
                string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
                string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                string[] kits = new string[]
                {
                    Path.Combine(pf86, @"Windows Kits\10\Debuggers\x64\windbg.exe"),
                    Path.Combine(pf, @"Windows Kits\10\Debuggers\x64\windbg.exe")
                };
                for (int i = 0; i < kits.Length; i++)
                {
                    if (File.Exists(kits[i])) return kits[i];
                }
            }
            catch { }

            string root = WinDbgPackageRoot();
            if (!string.IsNullOrEmpty(root) && Directory.Exists(root))
            {
                try
                {
                    string[] found = Directory.GetFiles(root, "WinDbg*.exe", SearchOption.AllDirectories);
                    if (found.Length > 0) return found[0];
                }
                catch { }
            }
            return null;
        }

        public static OpResult OpenWinDbg()
        {
            string exe = FindWinDbg();
            if (!string.IsNullOrEmpty(exe) && StartDetached(exe, null, true))
                return OpResult.Success(L.T("已打开 WinDbg"));
            if (StartDetached("explorer.exe", "\"shell:AppsFolder\\Microsoft.WinDbg_8wekyb3d8bbwe!App\"", false))
                return OpResult.Success(L.T("已打开 WinDbg"));
            return OpResult.Fail(L.T("没找到 WinDbg 可执行文件，请从开始菜单打开"));
        }

        // 商店版 WinDbg 是 MSIX；用管理员身份跑 winget 装商店应用经常失败（包无法注册到当前用户），
        // 因此改成「打开 Microsoft Store 产品页」+「官方 MSIX 下载页」两条路，装完点刷新即可。
        public static OpResult OpenWinDbgStore()
        {
            if (TryUri("ms-windows-store://pdp/?ProductId=9PGJGD53TN86"))
                return OpResult.Success(L.T("已打开 Microsoft Store 的 WinDbg 页面，点「获取」即可安装"));
            if (TryUri("https://apps.microsoft.com/detail/9PGJGD53TN86"))
                return OpResult.Success(L.T("已在浏览器打开 WinDbg 的商店页面"));
            return OpResult.Fail(L.T("打不开 Microsoft Store，可以改用官方下载页"));
        }

        public static OpResult OpenWinDbgDownload()
        {
            if (TryUri("https://aka.ms/windbg/download"))
                return OpResult.Success(L.T("已打开 WinDbg 官方下载页（.msix 安装包）"));
            return OpResult.Fail(L.T("无法打开浏览器"));
        }

        // ---- 本机配置（主板 / CPU / 内存 / 硬盘） ----
        private const string HardwareScript =
            "[Console]::OutputEncoding=[Text.Encoding]::UTF8;" +
            "try{$bb=Get-CimInstance Win32_BaseBoard -ErrorAction Stop}catch{};" +
            "try{$cpu=Get-CimInstance Win32_Processor -ErrorAction Stop|Select-Object -First 1}catch{};" +
            "try{$mem=@(Get-CimInstance Win32_PhysicalMemory -ErrorAction Stop)}catch{$mem=@()};" +
            "try{$dsk=@(Get-CimInstance Win32_DiskDrive -ErrorAction Stop|Where-Object{$_.Size -gt 0})}catch{$dsk=@()};" +
            "try{$sd=Get-Partition -DriveLetter $env:SystemDrive[0] -ErrorAction Stop|Get-Disk -ErrorAction Stop;$sys=$sd.FriendlyName}catch{$sys=''};" +
            "try{$gpu=Get-CimInstance Win32_VideoController -ErrorAction Stop|Where-Object{$_.Name -notmatch 'Basic Display|Remote|Mirror'}|Select-Object -First 1}catch{};" +
            "'BOARD='+(($bb.Manufacturer)+'|'+($bb.Product));" +
            "'CPU='+(($cpu.Name)+'|'+($cpu.NumberOfCores)+'|'+($cpu.NumberOfLogicalProcessors));" +
            "'MEM='+((($mem|Measure-Object -Property Capacity -Sum).Sum))+'|'+(($mem|Select-Object -First 1).Speed)+'|'+($mem.Count)+'|'+(($mem|Select-Object -First 1).SMBIOSMemoryType);" +
            "'DISK='+((($dsk|ForEach-Object{$_.Model+'|'+$_.Size}) -join ';'));" +
            "'SYSDSK='+($sys);" +
            "'GPU='+(($gpu.Name)+'|'+($gpu.AdapterRAM))";

        public static HardwareInfo CollectHardware()
        {
            HardwareInfo h = new HardwareInfo();
            string board = "", cpu = "", mem = "", disk = "", sysdsk = "", gpu = "";
            try
            {
                int ec;
                string outp = Cmd.Run(Cmd.PowerShell,
                    "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"" + HardwareScript + "\"",
                    45000, out ec, true);
                string[] lines = outp.Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    string t = lines[i].Trim();
                    if (t.StartsWith("BOARD=")) board = t.Substring(6);
                    else if (t.StartsWith("CPU=")) cpu = t.Substring(4);
                    else if (t.StartsWith("MEM=")) mem = t.Substring(4);
                    else if (t.StartsWith("DISK=")) disk = t.Substring(5);
                    else if (t.StartsWith("SYSDSK=")) sysdsk = t.Substring(7);
                    else if (t.StartsWith("GPU=")) gpu = t.Substring(4);
                }
            }
            catch { }

            h.Board = FormatBoard(board);
            h.Cpu = FormatCpu(cpu);
            h.Memory = FormatMemory(mem);
            h.Disk = FormatDisk(disk, sysdsk);
            h.Gpu = FormatGpu(gpu);
            h.Os = ReadOsName();

            // PowerShell 不可用时的兜底
            if (h.Cpu.Length == 0)
            {
                string c = Reg.ReadString(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString");
                h.Cpu = string.IsNullOrEmpty(c) ? "" : Collapse(c);
            }
            if (h.Memory.Length == 0)
            {
                ulong total;
                if (TryTotalMemory(out total)) h.Memory = FmtRam(total);
            }
            if (h.Disk.Length == 0)
            {
                try
                {
                    string root = Path.GetPathRoot(Environment.SystemDirectory);
                    DriveInfo d = new DriveInfo(root);
                    if (d.IsReady) h.Disk = L.T("系统盘 ") + FmtCapacity((ulong)d.TotalSize);
                }
                catch { }
            }
            if (h.Board.Length == 0) h.Board = "未知";
            if (h.Cpu.Length == 0) h.Cpu = "未知";
            if (h.Memory.Length == 0) h.Memory = "未知";
            if (h.Disk.Length == 0) h.Disk = "未知";
            return h;
        }

        private static string FormatGpu(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            string[] p = raw.Split('|');
            string name = p[0].Trim();
            if (name.Length == 0) return "";

            long vram = GpuVramBytes(name);
            if (vram <= 0 && p.Length > 1)
            {
                long wmi;
                // WMI 的 AdapterRAM 是 32 位，超过 4 GB 会被截断，只在数值偏小时采用
                if (long.TryParse(p[1].Trim(), out wmi) && wmi > 0 && wmi < 3900000000L) vram = wmi;
            }
            if (vram > 0)
            {
                double gb = vram / 1024.0 / 1024.0 / 1024.0;
                if (gb >= 0.25) name += "（" + gb.ToString("0.#", CultureInfo.InvariantCulture) + " GB）";
            }
            return name;
        }

        private static long GpuVramBytes(string gpuName)
        {
            long best = 0;
            try
            {
                string basePath = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";
                using (RegistryKey b = Registry.LocalMachine.OpenSubKey(basePath))
                {
                    if (b == null) return 0;
                    foreach (string sub in b.GetSubKeyNames())
                    {
                        if (sub.Length != 4) continue;
                        using (RegistryKey k = b.OpenSubKey(sub))
                        {
                            if (k == null) continue;
                            string desc = k.GetValue("DriverDesc") as string ?? "";
                            if (desc.Length > 0 &&
                                desc.IndexOf(gpuName, StringComparison.OrdinalIgnoreCase) < 0 &&
                                gpuName.IndexOf(desc, StringComparison.OrdinalIgnoreCase) < 0) continue;
                            object v = k.GetValue("HardwareInformation.qwMemorySize");
                            long q = 0;
                            if (v is long) q = (long)v;
                            else if (v is int) q = (int)v;
                            if (q > best) best = q;
                        }
                    }
                }
            }
            catch { }
            return best;
        }

        private static string FormatBoard(string raw)
        {
            string[] p = raw.Split('|');
            string man = p.Length > 0 ? CleanVendor(p[0]) : "";
            string prod = p.Length > 1 ? CleanVendor(p[1]) : "";
            // 厂商名通常很长（"Micro-Star International Co., Ltd."），只取品牌首词
            int sp = man.IndexOf(' ');
            if (sp > 2) man = man.Substring(0, sp).TrimEnd(',', '.', ' ');
            if (prod.Length == 0) return man;
            if (man.Length == 0) return prod;
            if (prod.IndexOf(man, StringComparison.OrdinalIgnoreCase) >= 0) return prod;
            return man + " " + prod;
        }

        private static string CleanVendor(string s)
        {
            s = Collapse(s);
            string[] junk = new string[]
            {
                "to be filled by o.e.m.", "to be filled by oem", "system product name",
                "default string", "not applicable", "not specified", "unknown", "none", "o.e.m."
            };
            string l = s.ToLowerInvariant();
            for (int i = 0; i < junk.Length; i++)
            {
                if (l == junk[i]) return "";
            }
            return s;
        }

        private static string Collapse(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return Regex.Replace(s, "\\s+", " ").Trim();
        }

        private static string FormatCpu(string raw)
        {
            string[] p = raw.Split('|');
            string name = p.Length > 0 ? Collapse(p[0]) : "";
            if (name.Length == 0) return "";
            name = Regex.Replace(name, @"\((R|TM)\)", "", RegexOptions.IgnoreCase);
            name = Regex.Replace(name, @"\s+CPU\s*@.*$", "", RegexOptions.IgnoreCase);
            name = Regex.Replace(name, @"\s*@\s*[\d.]+\s*(GHz|MHz)", "", RegexOptions.IgnoreCase);
            name = Regex.Replace(name, @"\s+with\s+.*$", "", RegexOptions.IgnoreCase);
            name = Regex.Replace(name, @"\s+\d+-Core\s+Processor", "", RegexOptions.IgnoreCase);
            name = Collapse(name);
            int cores = 0, threads = 0;
            if (p.Length > 1) int.TryParse(p[1], out cores);
            if (p.Length > 2) int.TryParse(p[2], out threads);
            if (cores > 0 && threads > 0)
                return L.F("{0} · {1} 核 {2} 线程", name, cores, threads);
            return name;
        }

        private static string FormatMemory(string raw)
        {
            string[] p = raw.Split('|');
            ulong total = 0;
            if (p.Length > 0) ulong.TryParse(p[0], out total);
            if (total == 0) return "";
            int speed = 0, count = 0, type = 0;
            if (p.Length > 1) int.TryParse(p[1], out speed);
            if (p.Length > 2) int.TryParse(p[2], out count);
            if (p.Length > 3) int.TryParse(p[3], out type);

            StringBuilder sb = new StringBuilder();
            sb.Append(FmtRam(total));
            string t = MemTypeName(type);
            if (t.Length > 0) sb.Append(" ").Append(t);
            if (speed > 0) sb.Append("-").Append(speed);
            if (count > 0) sb.Append(L.F(" · {0} 条", count));
            return sb.ToString();
        }

        private static string MemTypeName(int t)
        {
            switch (t)
            {
                case 20: return "DDR";
                case 24: return "DDR3";
                case 26: return "DDR4";
                case 34: return "DDR5";
                case 28: return "LPDDR2";
                case 29: return "LPDDR3";
                case 30: return "LPDDR4";
                case 35: return "LPDDR5";
                default: return "";
            }
        }

        private static string FormatDisk(string raw, string sysName)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            string[] items = raw.Split(';');
            List<string> models = new List<string>();
            List<string> displays = new List<string>();
            for (int i = 0; i < items.Length; i++)
            {
                string it = items[i].Trim();
                if (it.Length == 0) continue;
                string[] p = it.Split('|');
                string model = p.Length > 0 ? Collapse(p[0]) : "";
                // 去掉 WMI 型号后缀的噪声
                model = Regex.Replace(model, @"\s+(USB|SCSI|ATA|NVMe)\s+Device$", "", RegexOptions.IgnoreCase);
                ulong size = 0;
                if (p.Length > 1) ulong.TryParse(p[1], out size);
                if (model.Length == 0 && size == 0) continue;
                string s = model;
                if (size > 0) s = (s.Length > 0 ? s + " " : "") + FmtCapacity(size);
                models.Add(model);
                displays.Add(s);
            }

            // 系统盘排到最前，卡片上优先显示
            if (models.Count > 1 && !string.IsNullOrEmpty(sysName))
            {
                int idx = -1;
                for (int i = 0; i < models.Count; i++)
                {
                    if (models[i].Length == 0) continue;
                    if (models[i].IndexOf(sysName, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        sysName.IndexOf(models[i], StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        idx = i;
                        break;
                    }
                }
                if (idx > 0)
                {
                    string m = models[idx]; models.RemoveAt(idx); models.Insert(0, m);
                    string d = displays[idx]; displays.RemoveAt(idx); displays.Insert(0, d);
                }
            }
            return string.Join(" + ", displays.ToArray());
        }

        private static string Num(double v)
        {
            if (Math.Abs(v - Math.Round(v)) < 0.15) return Math.Round(v).ToString("0", CultureInfo.InvariantCulture);
            return v.ToString("0.#", CultureInfo.InvariantCulture);
        }

        private static string FmtRam(ulong bytes)
        {
            return Num(bytes / 1073741824.0) + " GB";
        }

        private static string FmtCapacity(ulong bytes)
        {
            double gb = bytes / 1073741824.0;
            if (gb >= 1000.0) return Num(gb / 1024.0) + " TB";
            return Num(gb) + " GB";
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MemStatusEx
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GlobalMemoryStatusEx(ref MemStatusEx buffer);

        private static string ReadOsName()
        {
            try
            {
                const string key = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";
                string name = Reg.ReadString(key, "ProductName");
                string ver = Reg.ReadString(key, "DisplayVersion");
                string build = Reg.ReadString(key, "CurrentBuildNumber");
                if (string.IsNullOrEmpty(name)) return "";
                int b = 0;
                int.TryParse(build, out b);
                if (b >= 22000) name = Regex.Replace(name, "Windows 10", "Windows 11", RegexOptions.IgnoreCase);
                return string.IsNullOrEmpty(ver) ? name : name + " " + ver;
            }
            catch { return ""; }
        }

        private static bool TryTotalMemory(out ulong total)
        {
            total = 0;
            try
            {
                MemStatusEx m = new MemStatusEx();
                m.dwLength = (uint)Marshal.SizeOf(typeof(MemStatusEx));
                if (GlobalMemoryStatusEx(ref m))
                {
                    total = m.ullTotalPhys;
                    return total > 0;
                }
            }
            catch { }
            return false;
        }

        public static int MemoryPercent()
        {
            try
            {
                MemStatusEx m = new MemStatusEx();
                m.dwLength = (uint)Marshal.SizeOf(typeof(MemStatusEx));
                if (GlobalMemoryStatusEx(ref m)) return (int)m.dwMemoryLoad;
            }
            catch { }
            return -1;
        }

        // ---- 汇总读取 ----
        public static SysState Collect()
        {
            SysState s = new SysState();
            s.UpdatePauseDays = UpdatePauseDaysLeft;
            s.UpdateEnabled = !UpdateDisabled && !UpdatesPaused;
            s.FirewallOn = FirewallOn;
            s.FastStartup = FastStartup;
            s.ShowFileExt = ShowFileExt;
            s.IndexOn = IndexOn;
            s.WinDbg = WinDbgInstalled;
            s.Dump = ReadDump();
            s.Activation = QueryActivation();
            Guid? g = ActiveScheme();
            s.PowerIndex = PowerIndex(g);
            s.PowerName = PowerName(g);

            bool tamper;
            string note;
            bool? rtp = QueryRtp(out tamper, out note);
            if (rtp.HasValue)
            {
                s.RtpKnown = true;
                s.Rtp = rtp.Value;
                s.RtpTamper = tamper;
            }
            else
            {
                s.RtpNote = note;
            }
            if (!IsAdmin) s.Warning = L.T("当前不是管理员权限，部分操作可能失败");
            return s;
        }
    }

    // ---------------------------------------------------------------- 控件
    internal sealed class ToggleSwitch : Control
    {
        private bool _checked;
        private bool _hover;
        private float _pos;
        private Timer _timer;

        public ToggleSwitch()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            Size = new Size(46, 24);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value) return;
                _checked = value;
                if (_timer == null)
                {
                    _timer = new Timer();
                    _timer.Interval = 15;
                    _timer.Tick += OnTick;
                }
                _timer.Start();
                Invalidate();
                EventHandler h = CheckedChanged;
                if (h != null) h(this, EventArgs.Empty);
            }
        }

        public void SetCheckedSilent(bool value)
        {
            _checked = value;
            _pos = value ? 1f : 0f;
            Invalidate();
        }

        public event EventHandler CheckedChanged;

        private void OnTick(object sender, EventArgs e)
        {
            float target = _checked ? 1f : 0f;
            _pos += (target - _pos) * 0.35f;
            if (Math.Abs(target - _pos) < 0.01f)
            {
                _pos = target;
                _timer.Stop();
            }
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && Enabled)
            {
                Focus();
                Checked = !Checked;
            }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Space || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter))
            {
                Checked = !Checked;
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _timer != null)
            {
                _timer.Dispose();
                _timer = null;
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Parent != null ? Parent.BackColor : Color.White);

            float w = Width - 1f;
            float h = Height - 1f;
            float radius = h / 2f;

            Color off = Enabled ? Color.FromArgb(202, 202, 202) : Color.FromArgb(230, 230, 230);
            Color on = Enabled ? Color.FromArgb(0, 103, 192) : Color.FromArgb(158, 192, 224);
            if (_hover && Enabled)
            {
                off = Color.FromArgb(184, 184, 184);
                on = Color.FromArgb(0, 90, 168);
            }
            Color track = Blend(off, on, _pos);

            using (GraphicsPath path = RoundRect(new RectangleF(0.5f, 0.5f, w, h), radius))
            using (SolidBrush b = new SolidBrush(track))
            {
                g.FillPath(b, path);
                if (Focused && Enabled)
                {
                    using (Pen p = new Pen(Color.FromArgb(110, 0, 0, 0), 1f))
                        g.DrawPath(p, path);
                }
            }

            float kd = h - 5f;
            float travel = w - 5f - kd;
            float kx = 2.5f + travel * _pos;
            RectangleF knob = new RectangleF(kx, 2.5f, kd, kd);

            using (SolidBrush sh = new SolidBrush(Color.FromArgb(32, 0, 0, 0)))
                g.FillEllipse(sh, knob.X, knob.Y + 1f, kd, kd);
            using (SolidBrush kb = new SolidBrush(Color.White))
                g.FillEllipse(kb, knob);
            using (Pen pen = new Pen(Color.FromArgb(24, 0, 0, 0), 1f))
                g.DrawEllipse(pen, knob);
        }

        private static Color Blend(Color a, Color b, float t)
        {
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;
            return Color.FromArgb(
                (int)Math.Round(a.R + (b.R - a.R) * t),
                (int)Math.Round(a.G + (b.G - a.G) * t),
                (int)Math.Round(a.B + (b.B - a.B) * t));
        }

        internal static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            GraphicsPath p = new GraphicsPath();
            float d = radius * 2f;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180f, 90f);
            p.AddArc(r.Right - d, r.Y, d, d, 270f, 90f);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0f, 90f);
            p.AddArc(r.X, r.Bottom - d, d, d, 90f, 90f);
            p.CloseFigure();
            return p;
        }
    }

    internal sealed class Segmented : Control
    {
        private readonly string[] _items;
        private int _selected = -1;
        private int _hover = -1;

        public Segmented() : this(new string[] { "Saver", "Balanced", "High" })
        {
        }

        public Segmented(string[] items)
        {
            _items = items;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            Size = new Size(items.Length * 66, 32);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public int SelectedIndex
        {
            get { return _selected; }
            set
            {
                if (_selected == value) return;
                _selected = value;
                Invalidate();
            }
        }

        public event EventHandler SelectionChanged;

        private int HitTest(int x)
        {
            if (x < 0 || x >= Width) return -1;
            int idx = (int)(x * _items.Length / (float)Width);
            if (idx < 0) idx = 0;
            if (idx >= _items.Length) idx = _items.Length - 1;
            return idx;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int idx = HitTest(e.X);
            if (idx != _hover)
            {
                _hover = idx;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = -1;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || !Enabled) return;
            int idx = HitTest(e.X);
            if (idx < 0 || idx == _selected) return;
            _selected = idx;
            Invalidate();
            EventHandler h = SelectionChanged;
            if (h != null) h(this, EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Color.White);

            RectangleF outer = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath p = ToggleSwitch.RoundRect(outer, 9f))
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(241, 243, 246)))
                    g.FillPath(b, p);
                using (Pen pen = new Pen(Color.FromArgb(221, 224, 229), 1f))
                    g.DrawPath(pen, p);
            }

            float pad = 3f;
            RectangleF area = new RectangleF(pad, pad, Width - pad * 2f, Height - pad * 2f);
            float sw = area.Width / _items.Length;

            for (int i = 0; i < _items.Length; i++)
            {
                RectangleF seg = new RectangleF(area.X + i * sw + 1.5f, area.Y, sw - 3f, area.Height);
                bool sel = i == _selected;
                if (sel)
                {
                    using (GraphicsPath p = ToggleSwitch.RoundRect(seg, 7f))
                    using (SolidBrush b = new SolidBrush(Enabled ? Color.FromArgb(0, 103, 192) : Color.FromArgb(160, 193, 224)))
                        g.FillPath(b, p);
                }
                else if (i == _hover && Enabled)
                {
                    using (GraphicsPath p = ToggleSwitch.RoundRect(seg, 7f))
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(232, 234, 238)))
                        g.FillPath(b, p);
                }

                Color txt = sel ? Color.White : (Enabled ? Color.FromArgb(72, 72, 72) : Color.FromArgb(160, 160, 160));
                TextRenderer.DrawText(g, _items[i], Font, Rectangle.Round(seg), txt,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            }
        }
    }

    // ---------------------------------------------------------------- 快捷入口按钮
    internal sealed class Chip : Control
    {
        private bool _hover;
        private bool _down;

        public Chip()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            Size = new Size(64, 40);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnTextChanged(EventArgs e)
        {
            Invalidate();
            base.OnTextChanged(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && Enabled)
            {
                _down = true;
                Focus();
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_down)
            {
                _down = false;
                Invalidate();
            }
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Space || keyData == Keys.Enter || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter))
            {
                OnClick(EventArgs.Empty);
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Color.White);

            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Color fill;
            Color border;
            Color text;
            if (!Enabled)
            {
                fill = Color.FromArgb(250, 250, 251);
                border = Color.FromArgb(238, 239, 242);
                text = Color.FromArgb(170, 170, 170);
            }
            else if (_down)
            {
                fill = Color.FromArgb(224, 238, 250);
                border = Color.FromArgb(150, 190, 230);
                text = Color.FromArgb(0, 80, 150);
            }
            else if (_hover)
            {
                fill = Color.FromArgb(240, 247, 254);
                border = Color.FromArgb(150, 190, 230);
                text = Color.FromArgb(0, 90, 168);
            }
            else
            {
                fill = Color.FromArgb(247, 248, 250);
                border = Color.FromArgb(228, 230, 234);
                text = Color.FromArgb(58, 58, 58);
            }

            using (GraphicsPath p = ToggleSwitch.RoundRect(r, 8f))
            {
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, p);
                using (Pen pen = new Pen(border, 1f)) g.DrawPath(pen, p);
            }

            bool wide = Width > 120;
            if (wide)
            {
                Rectangle tr = new Rectangle((int)r.X + 16, (int)r.Y, (int)r.Width - 46, (int)r.Height);
                TextRenderer.DrawText(g, Text, Font, tr, text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
                using (Pen pen = new Pen(Color.FromArgb(160, text), 1.6f))
                {
                    float cx = Width - 22f;
                    float cy = Height / 2f;
                    g.DrawLine(pen, cx - 3f, cy - 4.5f, cx + 2f, cy);
                    g.DrawLine(pen, cx + 2f, cy, cx - 3f, cy + 4.5f);
                }
            }
            else
            {
                TextRenderer.DrawText(g, Text, Font, Rectangle.Round(r), text,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            }

            if (Focused && Enabled)
            {
                using (Pen pen = new Pen(Color.FromArgb(80, 0, 103, 192)))
                {
                    pen.DashStyle = DashStyle.Dot;
                    g.DrawRectangle(pen, Rectangle.Round(new RectangleF(3f, 3f, Width - 7f, Height - 7f)));
                }
            }
        }
    }

    // ---------------------------------------------------------------- 暂停时长选择
    internal sealed class UpdatePauseForm : Form
    {
        public int Days = -1;

        public UpdatePauseForm()
        {
            Text = L.T("暂停系统更新");
            ClientSize = new Size(372, 196);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.White;
            Font = new Font("Microsoft YaHei UI", 9f);

            Label title = new Label();
            title.Text = L.T("暂停 Windows 更新");
            title.Font = new Font("Microsoft YaHei UI", 11f, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(26, 26, 26);
            title.AutoSize = true;
            title.Location = new Point(20, 14);
            Controls.Add(title);

            Label sub = new Label();
            sub.Text = L.T("选择时长；到期后自动恢复。“永久”会禁用更新服务。");
            sub.Font = new Font("Microsoft YaHei UI", 8f);
            sub.ForeColor = Color.FromArgb(112, 112, 112);
            sub.AutoSize = false;
            sub.Size = new Size(332, 34);
            sub.Location = new Point(20, 44);
            Controls.Add(sub);

            int[] days = new int[] { 1, 7, 30, 180 };
            string[] labels = new string[] { L.T("1 天"), L.T("7 天"), L.T("30 天"), L.T("180 天") };
            for (int i = 0; i < days.Length; i++)
            {
                Button b = new Button();
                b.Text = labels[i];
                b.Size = new Size(70, 30);
                b.Location = new Point(20 + i * 80, 92);
                int d = days[i];
                b.Click += delegate
                {
                    Days = d;
                    DialogResult = DialogResult.OK;
                    Close();
                };
                Controls.Add(b);
            }

            Button perm = new Button();
            perm.Text = L.T("永久禁用");
            perm.Size = new Size(130, 30);
            perm.Location = new Point(20, 138);
            perm.Click += delegate
            {
                Days = 0;
                DialogResult = DialogResult.OK;
                Close();
            };
            Controls.Add(perm);

            Button cancel = new Button();
            cancel.Text = L.T("取消");
            cancel.Size = new Size(90, 30);
            cancel.Location = new Point(262, 138);
            cancel.Click += delegate
            {
                Days = -1;
                DialogResult = DialogResult.Cancel;
                Close();
            };
            Controls.Add(cancel);
        }
    }

    // ---------------------------------------------------------------- 圆角胶囊
    internal sealed class Pill : Control
    {
        public Color Fill = Color.FromArgb(243, 244, 246);
        public Color BorderColor = Color.FromArgb(226, 229, 234);
        public Color TextColor = Color.FromArgb(110, 110, 110);
        private bool _hover;

        public Pill()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Size = new Size(104, 26);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Color fill = Fill;
            if (_hover)
            {
                fill = Color.FromArgb(
                    Math.Max(0, Fill.R - 12),
                    Math.Max(0, Fill.G - 12),
                    Math.Max(0, Fill.B - 12));
            }
            using (GraphicsPath path = ToggleSwitch.RoundRect(r, Height / 2f))
            {
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, path);
                if (BorderColor.A > 0)
                {
                    using (Pen pen = new Pen(BorderColor, 1f)) g.DrawPath(pen, path);
                }
            }
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, TextColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
        }
    }

    // ---------------------------------------------------------------- 主窗口
    internal sealed class MainForm : Form
    {
        private static readonly Color Ink = Color.FromArgb(26, 26, 26);
        private static readonly Color Muted = Color.FromArgb(112, 112, 112);
        private static readonly Color Accent = Color.FromArgb(0, 103, 192);
        private static readonly Color OkColor = Color.FromArgb(16, 124, 16);
        private static readonly Color ErrColor = Color.FromArgb(196, 43, 28);
        private static readonly Color LineColor = Color.FromArgb(238, 238, 238);
        private static readonly Color PowerColor = Color.FromArgb(170, 90, 0);
        private static readonly Color LoadColor = Color.FromArgb(11, 99, 168);

        private const int PadLeft = 24;
        private const int PadRight = 24;

        private ToggleSwitch _tgUpdate;
        private ToggleSwitch _tgFirewall;
        private ToggleSwitch _tgRtp;
        private ToggleSwitch _tgFast;
        private ToggleSwitch _tgExt;
        private ToggleSwitch _tgIndex;
        private Segmented _segPower;
        private Label _lblStatus;
        private Label _lnkRefresh;

        private Label _stUpdate;
        private Label _stFirewall;
        private Label _stRtp;
        private Label _stFast;
        private Chip[] _chips;
        private ToolTip _tips;
        private Label[] _hwDesc;
        private Label[] _hwPower;
        private Label[] _hwLoad;
        private Timer _liveTimer;
        private Label _lblDumpType;
        private Label _lblDumpFiles;
        private Label _lblOs;
        private Label _lblActivation;
        private Label _lblUpdateDetail;
        private Label _lblWinDbg;
        private Panel _entriesHost;
        private Panel _sysHost;
        private Chip _chipEntries;
        private Panel _swHost;
        private Panel _accHost;
        private bool _entriesExpanded = true;
        private bool _advanced;
        public static bool StartAdvanced;
        private Pill _lnkAdvanced;
        private Chip _langChip;

        private bool _busy;
        private bool _rtpKnown;
        private bool _loaded;
        private bool _demo;

        public MainForm()
        {
            SuspendLayout();

            Text = "Aegis System Suite v2.0";
            Font = UiFont(9f, FontStyle.Regular);
            BackColor = Color.White;
            ForeColor = Ink;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(780, 776);
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96f, 96f);
            DoubleBuffered = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { }

            InitTips();

            _liveTimer = new Timer();
            _liveTimer.Interval = 1000;
            _liveTimer.Tick += Live_Tick;

            _advanced = StartAdvanced;
            BuildUi();

            ResumeLayout(false);

            // 小屏（768p）适配：窗口放不下时改为可滚动，避免底部被屏幕裁掉
            try
            {
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                if (ClientSize.Height > wa.Height - 80)
                {
                    AutoScroll = true;
                    ClientSize = new Size(ClientSize.Width, Math.Max(400, wa.Height - 90));
                }
            }
            catch { }
        }

        private void InitTips()
        {
            _tips = new ToolTip();
            _tips.InitialDelay = 300;
            _tips.AutoPopDelay = 8000;
            _tips.ReshowDelay = 100;
        }

        private void RebuildUi()
        {
            SuspendLayout();
            _liveTimer.Stop();
            for (int i = Controls.Count - 1; i >= 0; i--)
            {
                Control c = Controls[i];
                Controls.RemoveAt(i);
                c.Dispose();
            }
            if (_tips != null) _tips.Dispose();
            InitTips();
            BuildUi();
            ResumeLayout(true);
            _loaded = false;
            _busy = false;
            Cursor = Cursors.Default;
            if (_demo)
            {
                ApplyDemo();
                LoadHardware();
            }
            else
            {
                LoadHardware();
                RefreshState();
            }
            _liveTimer.Start();
        }

        private void SetLanguage(bool en)
        {
            if (L.En == en) return;
            L.En = en;
            L.Save();
            RebuildUi();
        }

        private void BuildUi()
        {
            int width = ClientSize.Width;

            // ---------------- 顶部标题 ----------------
            Label title = new Label();
            title.Text = "Aegis System Suite";
            title.Font = UiFont(15f, FontStyle.Bold);
            title.ForeColor = Ink;
            title.AutoSize = true;
            Controls.Add(title);

            Label ver = new Label();
            ver.Text = "v2.0";
            ver.Font = UiFont(9f, FontStyle.Regular);
            ver.ForeColor = Muted;
            ver.AutoSize = true;
            Controls.Add(ver);

            int tw = TextRenderer.MeasureText(title.Text, title.Font).Width;
            int vw = TextRenderer.MeasureText(ver.Text, ver.Font).Width;
            int titleLeft = (width - (tw + 8 + vw)) / 2;
            title.Location = new Point(titleLeft, 8);
            ver.Location = new Point(titleLeft + tw + 8, 20);
            _tips.SetToolTip(title, L.T("版本 v2.0 · 构建 2026-11-18（新版才有「收起/展开」按钮）"));
            _tips.SetToolTip(ver, L.T("版本 v2.0 · 构建 2026-11-18"));

            _lnkAdvanced = new Pill();
            _lnkAdvanced.Font = UiFont(8.5f, FontStyle.Regular);
            _lnkAdvanced.Size = new Size(104, 26);
            _lnkAdvanced.Location = new Point(20, 12);
            _tips.SetToolTip(_lnkAdvanced, L.T("解锁后才可以关闭防火墙 / 实时保护 / 系统更新"));
            _lnkAdvanced.Click += Advanced_Click;
            Controls.Add(_lnkAdvanced);
            RefreshAdvancedLink();

            _langChip = new Chip();
            _langChip.Text = L.En ? "中文" : "EN";
            _langChip.Font = UiFont(8.5f, FontStyle.Regular);
            _langChip.Size = new Size(64, 26);
            _langChip.Location = new Point(width - 24 - 64, 13);
            _tips.SetToolTip(_langChip, L.En ? L.T("切换到中文") : L.T("切换到英文"));
            _langChip.Click += delegate { SetLanguage(!L.En); };
            Controls.Add(_langChip);

            // ---------------- 左栏：快捷开关 ----------------
            Panel left = MakeCard(20, 56, 366, 532);
            left.Controls.Add(MakePanelTitle("快捷开关", left.Width));

            Panel leftScroll = new Panel();
            leftScroll.Location = new Point(10, 38);
            leftScroll.Size = new Size(left.Width - 20, left.Height - 48);
            leftScroll.BackColor = Color.White;
            leftScroll.AutoScroll = true;
            left.Controls.Add(leftScroll);

            _stUpdate = StateLabel();
            _stFirewall = StateLabel();
            _stRtp = StateLabel();
            _stFast = StateLabel();

            _tgUpdate = new ToggleSwitch();
            _tgFirewall = new ToggleSwitch();
            _tgRtp = new ToggleSwitch();
            _tgFast = new ToggleSwitch();

            _tgUpdate.CheckedChanged += Update_Toggled;
            _tgFirewall.CheckedChanged += Firewall_Toggled;
            _tgRtp.CheckedChanged += Rtp_Toggled;
            _tgFast.CheckedChanged += Fast_Toggled;

            int rowW = 328;
            int y = 0;
            _lblUpdateDetail = AddUpdateRow(leftScroll, y, rowW, "系统更新", "Windows 自动更新服务", _tgUpdate, _stUpdate); y += 48;
            AddSwitchRow(leftScroll, y, rowW, "Windows 防火墙", "域 / 专用 / 公用 网络", _tgFirewall, _stFirewall); y += 44;
            AddSwitchRow(leftScroll, y, rowW, "实时保护", "Windows Defender 实时防护", _tgRtp, _stRtp); y += 44;

            Panel powerRow = MakePowerRow(rowW);
            powerRow.Location = new Point(0, y);
            leftScroll.Controls.Add(powerRow);
            y += 64;

            AddSwitchRow(leftScroll, y, rowW, "快速启动", "关机后加快下次开机", _tgFast, _stFast); y += 44;

            Panel pairRow = MakePairRow(rowW);
            pairRow.Location = new Point(0, y);
            leftScroll.Controls.Add(pairRow);
            y += 48;

            // 蓝屏转储（设置类放左栏）
            Label dumpSec = new Label();
            dumpSec.Text = L.T("蓝屏转储");
            dumpSec.Font = UiFont(8.5f, FontStyle.Regular);
            dumpSec.ForeColor = Muted;
            dumpSec.AutoSize = true;
            dumpSec.Location = new Point(2, y + 4);
            leftScroll.Controls.Add(dumpSec);
            y += 22;

            _lblDumpType = new Label();
            _lblDumpType.Location = new Point(2, y);
            _lblDumpType.Size = new Size(rowW - 4, 17);
            _lblDumpType.Font = UiFont(8.5f, FontStyle.Regular);
            _lblDumpType.ForeColor = Ink;
            _lblDumpType.AutoEllipsis = true;
            _lblDumpType.Text = L.T("转储：检测中…");
            leftScroll.Controls.Add(_lblDumpType);
            y += 18;

            _lblDumpFiles = new Label();
            _lblDumpFiles.Location = new Point(2, y);
            _lblDumpFiles.Size = new Size(rowW - 4, 16);
            _lblDumpFiles.Font = UiFont(8f, FontStyle.Regular);
            _lblDumpFiles.ForeColor = Muted;
            _lblDumpFiles.AutoEllipsis = true;
            _lblDumpFiles.Text = "—";
            leftScroll.Controls.Add(_lblDumpFiles);
            y += 24;

            _chips = new Chip[26];
            _chips[17] = MakeWideChip(leftScroll, "小转储", "设为「小内存转储（256KB）」——日常排查蓝屏推荐", 0, y, 160, DumpSmall_Click);
            _chips[18] = MakeWideChip(leftScroll, "完整转储", "设为「完整内存转储」——需要完整内存镜像时用，文件很大", 168, y, 160, DumpFull_Click);
            y += 38;

            Label toolSec = new Label();
            toolSec.Text = L.T("蓝屏工具");
            toolSec.Font = UiFont(8.5f, FontStyle.Regular);
            toolSec.ForeColor = Muted;
            toolSec.AutoSize = true;
            toolSec.Location = new Point(2, y);
            leftScroll.Controls.Add(toolSec);
            y += 18;

            _chips[14] = MakeTapChip(leftScroll, "Minidump", "打开小内存转储所在目录（不存在会自动创建）", 0, y,
                delegate { DoLink(Sys.OpenMinidumpDir, "Minidump 目录"); });
            _chips[15] = MakeTapChip(leftScroll, "MEMORY", "定位 C:\\Windows\\MEMORY.dmp：存在则选中，不存在则打开所在目录", 1, y,
                delegate { DoLink(Sys.OpenMemoryDump, "MEMORY.dmp"); });
            _chips[16] = MakeTapChip(leftScroll, "WinDbg", "未安装时运行 winget install Microsoft.WinDbg；已安装则打开 WinDbg", 2, y,
                WinDbg_Click);
            y += 38;

            _lblWinDbg = new Label();
            _lblWinDbg.Location = new Point(2, y);
            _lblWinDbg.Size = new Size(rowW - 4, 16);
            _lblWinDbg.Font = UiFont(8f, FontStyle.Regular);
            _lblWinDbg.ForeColor = Muted;
            _lblWinDbg.AutoEllipsis = true;
            _lblWinDbg.Text = L.T("WinDbg：检测中…");
            leftScroll.Controls.Add(_lblWinDbg);

            // ---------------- 右栏：快捷入口 ----------------
            Panel right = MakeCard(398, 56, 362, 532);
            Label rightTitle = MakePanelTitle("快捷入口", right.Width);
            right.Controls.Add(rightTitle);

            Panel rightScroll = new Panel();
            rightScroll.Location = new Point(10, 38);
            rightScroll.Size = new Size(right.Width - 20, right.Height - 48);
            rightScroll.BackColor = Color.White;
            rightScroll.AutoScroll = true;
            right.Controls.Add(rightScroll);

            _entriesHost = new Panel();
            _entriesHost.Location = new Point(0, 0);
            _entriesHost.Size = new Size(right.Width - 20, 194);
            _entriesHost.BackColor = Color.White;
            rightScroll.Controls.Add(_entriesHost);

            _chips[0] = MakeChip(_entriesHost, "高级设置", "系统属性 → 高级：性能、虚拟内存、启动和故障恢复", 0, 0, Sys.OpenAdvancedSystem);
            _chips[1] = MakeChip(_entriesHost, "屏幕设置", "显示设置：分辨率、缩放、多显示器", 1, 0, Sys.OpenDisplay);
            _chips[2] = MakeChip(_entriesHost, "主题设置", "个性化：主题、颜色、桌面图标", 2, 0, Sys.OpenThemes);
            _chips[3] = MakeChip(_entriesHost, "环境变量", "用户变量 / 系统变量编辑窗口", 0, 1, Sys.OpenEnvironmentVariables);
            _chips[4] = MakeChip(_entriesHost, "篡改防护", "Windows 安全中心 → 病毒和威胁防护设置", 1, 1, Sys.OpenTamperProtection);
            _chips[5] = MakeChip(_entriesHost, "声音设置", "声音 → 播放设备（经典声音对话框）", 2, 1, Sys.OpenSoundSettings);
            _chips[6] = MakeChip(_entriesHost, "电脑管理", "计算机管理：设备管理器 / 磁盘管理 / 服务", 0, 2, Sys.OpenComputerManagement);
            _chips[7] = MakeChip(_entriesHost, "组策略", "本地组策略编辑器（家庭版没有 gpedit.msc）", 1, 2, Sys.OpenGroupPolicy);
            _chips[8] = MakeChip(_entriesHost, "注册表", "注册表编辑器", 2, 2, Sys.OpenRegistryEditor);
            _chips[9] = MakeChip(_entriesHost, "hosts", "用记事本打开 hosts 文件（管理员保存）", 0, 3, Sys.OpenHostsFile);
            _chips[10] = MakeChip(_entriesHost, "自启动", "设置 → 应用 → 启动：管理开机自启程序", 1, 3, Sys.OpenStartupApps);
            _chips[11] = MakeChip(_entriesHost, "虚拟内存", "性能选项 → 高级 → 更改：页面文件大小", 2, 3, Sys.OpenVirtualMemory);
            _chips[12] = MakeChip(_entriesHost, "CMD", "以管理员身份打开命令提示符", 0, 4, Sys.OpenAdminCmd);
            _chips[13] = MakeChip(_entriesHost, "此电脑", "打开文件资源管理器 → 此电脑", 1, 4, Sys.OpenThisPc);

            _sysHost = new Panel();
            _sysHost.Location = new Point(0, 204);
            _sysHost.Size = new Size(right.Width - 20, 84);
            _sysHost.BackColor = Color.White;
            rightScroll.Controls.Add(_sysHost);

            Label sysSec = new Label();
            sysSec.Text = L.T("系统");
            sysSec.Font = UiFont(8.5f, FontStyle.Regular);
            sysSec.ForeColor = Muted;
            sysSec.AutoSize = true;
            sysSec.Location = new Point(2, 0);
            _sysHost.Controls.Add(sysSec);

            _chips[19] = MakeTapChip(_sysHost, "虚拟机", "打开 Hyper-V 管理器；未安装时打开「启用或关闭 Windows 功能」", 0, 22,
                delegate { DoLink(Sys.OpenHyperV, "虚拟机"); });
            _chips[20] = MakeTapChip(_sysHost, "系统激活", "查看并打开 Windows 激活设置", 1, 22,
                delegate { DoLink(Sys.OpenActivation, "系统激活"); });

            _swHost = new Panel();
            _swHost.Location = new Point(0, 296);
            _swHost.Size = new Size(right.Width - 20, 72);
            _swHost.BackColor = Color.White;
            rightScroll.Controls.Add(_swHost);

            Label swSec = new Label();
            swSec.Text = L.T("软件管理");
            swSec.Font = UiFont(8.5f, FontStyle.Regular);
            swSec.ForeColor = Muted;
            swSec.AutoSize = true;
            swSec.Location = new Point(2, 0);
            _swHost.Controls.Add(swSec);

            _chips[21] = MakeTapChip(_swHost, "检查已安装软件", "列出所有已安装软件，按系统自带 / 系统软件 / 第三方分类", 0, 22,
                delegate { CheckApps_Click(null, EventArgs.Empty); });
            _chips[22] = MakeTapChip(_swHost, "管理软件", "打开系统自带的应用和功能（卸载 / 修改）", 1, 22,
                delegate { DoLink(Sys.OpenAppSettings, "管理软件"); });
            _chips[23] = MakeTapChip(_swHost, "卸载残留", "调出 RogueCleaner（流氓软件克星）清理残留", 2, 22,
                delegate { DoLink(Sys.OpenRogueCleaner, "卸载残留"); });

            _accHost = new Panel();
            _accHost.Location = new Point(0, 376);
            _accHost.Size = new Size(right.Width - 20, 72);
            _accHost.BackColor = Color.White;
            rightScroll.Controls.Add(_accHost);

            Label accSec = new Label();
            accSec.Text = L.T("账户管理");
            accSec.Font = UiFont(8.5f, FontStyle.Regular);
            accSec.ForeColor = Muted;
            accSec.AutoSize = true;
            accSec.Location = new Point(2, 0);
            _accHost.Controls.Add(accSec);

            _chips[24] = MakeTapChip(_accHost, "账户管理", "查看本机账户、密码状态，支持新增 / 删除 / 改密码", 0, 22,
                delegate { Accounts_Click(null, EventArgs.Empty); });
            _chips[25] = MakeTapChip(_accHost, "切换用户", "断开当前会话，退到登录界面选择其他账户", 1, 22,
                SwitchUser_Click);

            _lblActivation = new Label();
            _lblActivation.Location = new Point(2, 62);
            _lblActivation.Size = new Size(320, 16);
            _lblActivation.Font = UiFont(8f, FontStyle.Regular);
            _lblActivation.ForeColor = Muted;
            _lblActivation.AutoEllipsis = true;
            _lblActivation.Text = L.T("激活状态：检测中…");
            _sysHost.Controls.Add(_lblActivation);

            _chipEntries = new Chip();
            _chipEntries.Text = L.T(_entriesExpanded ? "收起" : "展开");
            _chipEntries.Font = UiFont(8f, FontStyle.Regular);
            _chipEntries.Size = new Size(56, 24);
            int titleHalf = TextRenderer.MeasureText(L.T("快捷入口"), UiFont(10.5f, FontStyle.Regular)).Width / 2;
            _chipEntries.Location = new Point(right.Width / 2 + titleHalf + 12, 9);
            _tips.SetToolTip(_chipEntries, L.T("收起 / 展开全部快捷入口"));
            _chipEntries.Click += delegate { ToggleEntries(); };
            right.Controls.Add(_chipEntries);
            _chipEntries.BringToFront();

            ApplyEntriesState();

            // ---------------- 底部：本机信息 ----------------
            Panel info = MakeCard(20, 596, 740, 146);

            Label infoTitle = new Label();
            infoTitle.Text = L.T("本机信息");
            infoTitle.Font = UiFont(8.5f, FontStyle.Regular);
            infoTitle.ForeColor = Muted;
            infoTitle.AutoSize = true;
            infoTitle.Location = new Point(14, 4);
            info.Controls.Add(infoTitle);

            _lblOs = new Label();
            _lblOs.AutoSize = false;
            _lblOs.Size = new Size(300, 16);
            _lblOs.Location = new Point(infoTitle.Right + 10, 4);
            _lblOs.TextAlign = ContentAlignment.MiddleLeft;
            _lblOs.Font = UiFont(8f, FontStyle.Regular);
            _lblOs.ForeColor = Muted;
            _lblOs.AutoEllipsis = true;
            _lblOs.Text = "";
            info.Controls.Add(_lblOs);

            _lnkRefresh = new Label();
            _lnkRefresh.Text = L.T("刷新状态");
            _lnkRefresh.Font = UiFont(8.5f, FontStyle.Regular);
            _lnkRefresh.ForeColor = Accent;
            _lnkRefresh.AutoSize = true;
            _lnkRefresh.Cursor = Cursors.Hand;
            _lnkRefresh.Location = new Point(696, 748);
            _lnkRefresh.MouseEnter += delegate { _lnkRefresh.ForeColor = Color.FromArgb(0, 78, 148); };
            _lnkRefresh.MouseLeave += delegate { _lnkRefresh.ForeColor = Accent; };
            _lnkRefresh.Click += delegate { ReloadHardwareIfNeeded(); RefreshState(); };
            Controls.Add(_lnkRefresh);

            Label hPower = new Label();
            hPower.Text = L.T("功耗");
            hPower.Font = UiFont(7.5f, FontStyle.Regular);
            hPower.ForeColor = Muted;
            hPower.BackColor = Color.White;
            hPower.TextAlign = ContentAlignment.MiddleRight;
            hPower.Size = new Size(66, 14);
            hPower.Location = new Point(596, 5);
            info.Controls.Add(hPower);

            Label hLoad = new Label();
            hLoad.Text = L.T("负载");
            hLoad.Font = UiFont(7.5f, FontStyle.Regular);
            hLoad.ForeColor = Muted;
            hLoad.BackColor = Color.White;
            hLoad.TextAlign = ContentAlignment.MiddleRight;
            hLoad.Size = new Size(46, 14);
            hLoad.Location = new Point(678, 5);
            info.Controls.Add(hLoad);

            string[] hwNames = new string[] { "主板", "CPU", "内存", "硬盘", "显卡" };
            _hwDesc = new Label[5];
            _hwPower = new Label[5];
            _hwLoad = new Label[5];
            for (int i = 0; i < hwNames.Length; i++)
            {
                Label n = new Label();
                n.Text = L.T(hwNames[i]);
                n.Font = UiFont(8f, FontStyle.Regular);
                n.ForeColor = Muted;
                n.BackColor = Color.White;
                n.AutoSize = false;
                n.TextAlign = ContentAlignment.MiddleLeft;
                n.Size = new Size(86, 18);
                n.Location = new Point(14, 26 + i * 22);
                info.Controls.Add(n);

                Label v = new Label();
                v.Text = "读取中…";
                v.Font = UiFont(8.5f, FontStyle.Regular);
                v.ForeColor = Ink;
                v.BackColor = Color.White;
                v.AutoSize = false;
                v.AutoEllipsis = true;
                v.TextAlign = ContentAlignment.MiddleLeft;
                v.Size = new Size(486, 18);
                v.Location = new Point(102, 26 + i * 22);
                info.Controls.Add(v);
                _hwDesc[i] = v;

                Label pw = new Label();
                pw.Text = "—";
                pw.Font = UiFont(8.5f, FontStyle.Regular);
                pw.ForeColor = PowerColor;
                pw.BackColor = Color.White;
                pw.AutoSize = false;
                pw.TextAlign = ContentAlignment.MiddleRight;
                pw.Size = new Size(66, 18);
                pw.Location = new Point(596, 26 + i * 22);
                info.Controls.Add(pw);
                _hwPower[i] = pw;

                Label ld = new Label();
                ld.Text = "—";
                ld.Font = UiFont(8.5f, FontStyle.Regular);
                ld.ForeColor = LoadColor;
                ld.BackColor = Color.White;
                ld.AutoSize = false;
                ld.TextAlign = ContentAlignment.MiddleRight;
                ld.Size = new Size(46, 18);
                ld.Location = new Point(678, 26 + i * 22);
                info.Controls.Add(ld);
                _hwLoad[i] = ld;
            }

            _tips.SetToolTip(_hwPower[0], L.T("整机功耗：来自 Power Meter 计数器，只有部分笔记本 / 品牌机提供"));
            _tips.SetToolTip(_hwPower[1], L.T("CPU 封装功耗：Intel RAPL（rapl_package0_pkg）"));
            _tips.SetToolTip(_hwPower[2], L.T("内存功耗：Intel RAPL DRAM 域（rapl_package0_dram）"));
            _tips.SetToolTip(_hwPower[3], L.T("硬盘功耗为估算值：2 W 基础 + 活动率折算（硬盘没有功耗传感器）"));
            _tips.SetToolTip(_hwLoad[0], L.T("主板没有负载指标"));
            _tips.SetToolTip(_hwLoad[1], L.T("CPU 使用率：GetSystemTimes 差分"));
            _tips.SetToolTip(_hwLoad[2], L.T("内存占用率：GlobalMemoryStatusEx"));
            _tips.SetToolTip(_hwLoad[3], L.T("磁盘活动率：PhysicalDisk % Disk Time"));
            _tips.SetToolTip(_hwPower[4], L.T("显卡功耗：AMD 走 ADL 传感器，NVIDIA 走 nvidia-smi"));
            _tips.SetToolTip(_hwLoad[4], L.T("显卡占用率：GPU Engine 计数器里的最大值"));

            // ---------------- 底部状态条 ----------------
            _lblStatus = new Label();
            _lblStatus.Location = new Point(24, 750);
            _lblStatus.Size = new Size(640, 22);
            _lblStatus.Font = UiFont(8f, FontStyle.Regular);
            _lblStatus.ForeColor = Muted;
            _lblStatus.Text = L.T("正在读取当前状态…");
            _lblStatus.AutoEllipsis = false;
            Controls.Add(_lblStatus);
        }

        private Panel MakeCard(int x, int y, int w, int h)
        {
            Panel p = new Panel();
            p.Location = new Point(x, y);
            p.Size = new Size(w, h);
            p.BackColor = Color.White;
            p.Paint += CardPaint;
            Controls.Add(p);
            return p;
        }

        private void CardPaint(object sender, PaintEventArgs e)
        {
            Panel p = (Panel)sender;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF r = new RectangleF(0.5f, 0.5f, p.Width - 1f, p.Height - 1f);
            using (GraphicsPath path = ToggleSwitch.RoundRect(r, 12f))
            using (SolidBrush b = new SolidBrush(Color.White))
            {
                e.Graphics.FillPath(b, path);
            }
            using (GraphicsPath path = ToggleSwitch.RoundRect(r, 12f))
            using (Pen pen = new Pen(Color.FromArgb(225, 228, 232), 1f))
            {
                e.Graphics.DrawPath(pen, path);
            }
        }

        private Label MakePanelTitle(string text, int w)
        {
            Label l = new Label();
            l.Text = L.T(text);
            l.Font = UiFont(10.5f, FontStyle.Regular);
            l.ForeColor = Ink;
            l.BackColor = Color.White;
            l.AutoSize = false;
            l.TextAlign = ContentAlignment.MiddleCenter;
            l.Size = new Size(w, 22);
            l.Location = new Point(0, 10);
            return l;
        }

        private Label AddUpdateRow(Panel host, int top, int w, string title, string desc, ToggleSwitch tg, Label state)
        {
            Panel row = new Panel();
            row.Location = new Point(0, top);
            row.Size = new Size(w, 48);
            row.BackColor = Color.White;

            Label t = new Label();
            t.Text = L.T(title);
            t.Font = UiFont(9.5f, FontStyle.Regular);
            t.ForeColor = Ink;
            t.BackColor = Color.White;
            t.AutoSize = true;
            t.Location = new Point(2, 2);

            Label d = new Label();
            d.Text = L.T(desc);
            d.Font = UiFont(7.5f, FontStyle.Regular);
            d.ForeColor = Muted;
            d.BackColor = Color.White;
            d.AutoSize = true;
            d.Location = new Point(3, 19);

            Label det = new Label();
            det.Text = "";
            det.Font = UiFont(7.5f, FontStyle.Regular);
            det.ForeColor = Accent;
            det.BackColor = Color.White;
            det.AutoSize = true;
            det.Location = new Point(3, 31);

            tg.Location = new Point(w - 8 - tg.Width, 12);
            state.Location = new Point(w - 8 - tg.Width - state.Width - 6, 14);

            Panel line = new Panel();
            line.BackColor = LineColor;
            line.Location = new Point(2, 47);
            line.Size = new Size(w - 4, 1);

            row.Controls.Add(t);
            row.Controls.Add(d);
            row.Controls.Add(det);
            row.Controls.Add(state);
            row.Controls.Add(tg);
            row.Controls.Add(line);
            host.Controls.Add(row);
            return det;
        }

        private void AddSwitchRow(Panel host, int top, int w, string title, string desc, ToggleSwitch tg, Label state)
        {
            Panel row = new Panel();
            row.Location = new Point(0, top);
            row.Size = new Size(w, 44);
            row.BackColor = Color.White;

            Label t = new Label();
            t.Text = L.T(title);
            t.Font = UiFont(9.5f, FontStyle.Regular);
            t.ForeColor = Ink;
            t.BackColor = Color.White;
            t.AutoSize = true;
            t.Location = new Point(2, 8);

            Label d = new Label();
            d.Text = L.T(desc);
            d.Font = UiFont(7.5f, FontStyle.Regular);
            d.ForeColor = Muted;
            d.BackColor = Color.White;
            d.AutoSize = true;
            d.Location = new Point(3, 24);

            tg.Location = new Point(w - 8 - tg.Width, 10);
            state.Location = new Point(w - 8 - tg.Width - state.Width - 6, 12);

            Panel line = new Panel();
            line.BackColor = LineColor;
            line.Location = new Point(2, 43);
            line.Size = new Size(w - 4, 1);

            row.Controls.Add(t);
            row.Controls.Add(d);
            row.Controls.Add(state);
            row.Controls.Add(tg);
            row.Controls.Add(line);
            host.Controls.Add(row);
        }

        private Panel MakePowerRow(int w)
        {
            Panel row = new Panel();
            row.Size = new Size(w, 64);
            row.BackColor = Color.White;

            Label t = new Label();
            t.Text = L.T("电源模式");
            t.Font = UiFont(9.5f, FontStyle.Regular);
            t.ForeColor = Ink;
            t.BackColor = Color.White;
            t.AutoSize = true;
            t.Location = new Point(2, 5);

            Button d = new Button();
            d.Text = L.T("电源设置");
            d.Font = UiFont(8.5f, FontStyle.Regular);
            d.Size = new Size(100, 28);
            d.Location = new Point(3, 30);
            d.FlatStyle = FlatStyle.System;
            _tips.SetToolTip(d, L.T("休眠 / 关闭屏幕 / 锁屏时间：查看当前状态并改挡位"));
            d.Click += Power_Click;

            _segPower = new Segmented(new string[] { L.T("节能"), L.T("平衡"), L.T("高性能") });
            _segPower.Location = new Point(w - 8 - _segPower.Width, 18);
            _segPower.SelectionChanged += Power_Changed;

            Panel line = new Panel();
            line.BackColor = LineColor;
            line.Location = new Point(2, 63);
            line.Size = new Size(w - 4, 1);

            row.Controls.Add(t);
            row.Controls.Add(d);
            row.Controls.Add(_segPower);
            row.Controls.Add(line);
            return row;
        }

        private Panel MakePairRow(int w)
        {
            Panel row = new Panel();
            row.Size = new Size(w, 48);
            row.BackColor = Color.White;

            Label a = new Label();
            a.Text = L.T("文件扩展名");
            a.Font = UiFont(9.5f, FontStyle.Regular);
            a.ForeColor = Ink;
            a.BackColor = Color.White;
            a.AutoSize = true;
            a.Location = new Point(2, 8);

            _tgExt = new ToggleSwitch();
            _tgExt.Location = new Point(w / 2 - 8 - 46, 10);
            _tgExt.CheckedChanged += Ext_Toggled;

            Label b = new Label();
            b.Text = L.T("全盘索引");
            b.Font = UiFont(9.5f, FontStyle.Regular);
            b.ForeColor = Ink;
            b.BackColor = Color.White;
            b.AutoSize = true;
            b.Location = new Point(w / 2 + 12, 8);

            _tgIndex = new ToggleSwitch();
            _tgIndex.Location = new Point(w - 8 - 46, 10);
            _tgIndex.CheckedChanged += Index_Toggled;

            Panel sep = new Panel();
            sep.BackColor = LineColor;
            sep.Location = new Point(w / 2, 8);
            sep.Size = new Size(1, 26);

            Panel line = new Panel();
            line.BackColor = LineColor;
            line.Location = new Point(2, 47);
            line.Size = new Size(w - 4, 1);

            row.Controls.Add(a);
            row.Controls.Add(_tgExt);
            row.Controls.Add(sep);
            row.Controls.Add(b);
            row.Controls.Add(_tgIndex);
            row.Controls.Add(line);

            _tips.SetToolTip(_tgExt, L.T("资源管理器显示 / 隐藏文件扩展名（写 HKCU 注册表并通知资源管理器刷新）"));
            _tips.SetToolTip(_tgIndex, L.T("Windows Search 全盘索引（WSearch 服务）；关闭后开始菜单与资源管理器搜索会失效"));
            return row;
        }

        private Chip MakeChip(Panel host, string text, string tip, int col, int row, Func<OpResult> action)
        {
            Chip c = new Chip();
            c.Text = L.T(text);
            c.Size = new Size(104, 34);
            c.Location = new Point(col * 112, row * 40);
            _tips.SetToolTip(c, L.T(tip));
            c.Click += delegate { DoLink(action, text); };
            host.Controls.Add(c);
            return c;
        }

        private Chip MakeTapChip(Panel host, string text, string tip, int col, int y, EventHandler onClick)
        {
            Chip c = new Chip();
            c.Text = L.T(text);
            c.Size = new Size(104, 34);
            c.Location = new Point(col * 112, y);
            _tips.SetToolTip(c, L.T(tip));
            c.Click += onClick;
            host.Controls.Add(c);
            return c;
        }

        private Chip MakeWideChip(Panel host, string text, string tip, int x, int y, int w, EventHandler onClick)
        {
            Chip c = new Chip();
            c.Text = L.T(text);
            c.Size = new Size(w, 34);
            c.Location = new Point(x, y);
            _tips.SetToolTip(c, L.T(tip));
            c.Click += onClick;
            host.Controls.Add(c);
            return c;
        }

        public void ToggleEntriesForTest()
        {
            ToggleEntries();
        }

        public void ToggleLanguage()
        {
            SetLanguage(!L.En);
        }

        public void UseDemoState()
        {
            _demo = true;
        }

        private static Font UiFont(float size, FontStyle style)
        {
            string[] names = new string[] { "Microsoft YaHei UI", "Microsoft YaHei", "Segoe UI" };
            for (int i = 0; i < names.Length; i++)
            {
                try
                {
                    using (FontFamily ff = new FontFamily(names[i]))
                    {
                        if (ff.Name.Length > 0) return new Font(names[i], size, style, GraphicsUnit.Point);
                    }
                }
                catch { }
            }
            return new Font(FontFamily.GenericSansSerif, size, style, GraphicsUnit.Point);
        }

        private Label StateLabel()
        {
            Label l = new Label();
            l.Text = "";
            l.Font = UiFont(8.5f, FontStyle.Regular);
            l.ForeColor = Muted;
            l.AutoSize = false;
            l.TextAlign = ContentAlignment.MiddleRight;
            l.Size = new Size(56, 20);
            return l;
        }

        private async void DoLink(Func<OpResult> action, string label)
        {
            if (_busy) return;
            SetStatus(L.F(L.T("正在打开「{0}」…"), L.T(label)), Muted);
            OpResult r;
            try
            {
                r = await Task.Run(action);
            }
            catch (Exception ex)
            {
                r = OpResult.Fail(L.T("打开失败：") + ex.Message);
            }
            if (!Alive) return;
            string msg = r.Message;
            if (!string.IsNullOrEmpty(r.Warning)) msg = msg + "（" + r.Warning + "）";
            SetStatus(msg, r.Ok ? Accent : ErrColor);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Task.Run(new Action(Live.Init));
            _liveTimer.Start();
            if (_demo)
            {
                ApplyDemo();
                LoadHardware();
                return;
            }
            LoadHardware();
            RefreshState();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _liveTimer.Stop();
            base.OnFormClosed(e);
        }

        private void Live_Tick(object sender, EventArgs e)
        {
            if (!Alive)
            {
                _liveTimer.Stop();
                return;
            }
            LiveStats st = Live.Sample();

            SetPower(0, st.BoardW, st.BoardApprox);
            SetPower(1, st.CpuW, false);
            SetPower(2, st.RamW, false);
            SetPower(3, 2.0 + (st.Disk > 0 ? st.Disk * 0.03 : 0), true);
            SetPower(4, st.GpuW, false);
            _tips.SetToolTip(_hwPower[0], st.BoardApprox
                ? L.T("主板功耗 ≈ CPU 封装 + 内存（本机没有整机功耗传感器）")
                : L.T("整机功耗：来自 Power Meter 计数器，只有部分笔记本 / 品牌机提供"));

            _hwLoad[0].Text = "—";
            _hwLoad[1].Text = Pct(st.Cpu);
            _hwLoad[2].Text = Pct(st.Mem);
            _hwLoad[3].Text = Pct(st.Disk);
            _hwLoad[4].Text = Pct(st.Gpu);
            _tips.SetToolTip(_hwPower[4], st.GpuTemp > 0
                ? L.F("显卡功耗：AMD ADL 传感器读取，当前温度 {0} °C", st.GpuTemp)
                : L.T("显卡功耗：AMD 走 ADL 传感器，NVIDIA 走 nvidia-smi"));
        }

        private void SetPower(int i, double w, bool approx)
        {
            _hwPower[i].Text = w > 0
                ? (approx ? "≈" : "") + w.ToString("0.0", CultureInfo.InvariantCulture) + " W"
                : "—";
        }

        private static string Pct(int v)
        {
            return v >= 0 ? v + "%" : "—";
        }

        private void ReloadHardwareIfNeeded()
        {
            for (int i = 0; i < _hwDesc.Length; i++)
            {
                if (_hwDesc[i].Text.StartsWith("读取中"))
                {
                    LoadHardware();
                    return;
                }
            }
        }

        private async void LoadHardware()
        {
            HardwareInfo h;
            try
            {
                h = await Task.Run(new Func<HardwareInfo>(Sys.CollectHardware));
            }
            catch { return; }
            if (!Alive) return;
            ApplyHardware(h);
        }

        private void ApplyHardware(HardwareInfo h)
        {
            if (_lblOs != null)
            {
                _lblOs.Text = h.Os;
                _tips.SetToolTip(_lblOs, L.T("系统版本：") + h.Os);
            }
            string[] vals = new string[] { h.Board, h.Cpu, h.Memory, h.Disk, h.Gpu.Length > 0 ? h.Gpu : L.T("未检测到独立显卡") };
            string[] tips = new string[]
            {
                "主板：主板型号（Win32_BaseBoard）",
                "处理器：型号 / 核心 / 线程（Win32_Processor）",
                "内存：总容量 / 类型 / 频率 / 条数（Win32_PhysicalMemory）",
                "硬盘：物理磁盘型号与容量（Win32_DiskDrive）",
                "显卡：型号 / 显存（Win32_VideoController）"
            };
            for (int i = 0; i < _hwDesc.Length && i < vals.Length; i++)
            {
                _hwDesc[i].Text = vals[i];
                _tips.SetToolTip(_hwDesc[i], tips[i] + "\n" + vals[i]);
            }
        }

        private void ApplyDemo()
        {
            _loaded = true;
            _rtpKnown = true;
            SetStateSilently(true, false, true, false, 1);
            _tgExt.SetCheckedSilent(Sys.ShowFileExt);
            _tgIndex.SetCheckedSilent(Sys.IndexOn);
            _tgUpdate.SetCheckedSilent(!(Sys.UpdateDisabled || Sys.UpdatesPaused));
            _stUpdate.Text = L.T(_tgUpdate.Checked ? "已开启" : "已关闭");
            RefreshUpdateDetail();
            ApplyDump(Sys.ReadDump(), Sys.WinDbgInstalled);
            ApplyActivation(Sys.QueryActivation());
            _lblStatus.Text = L.T("示例状态（预览）");
        }

        private void SetStateSilently(bool upd, bool fw, bool rtp, bool fast, int powerIndex)
        {
            _tgUpdate.SetCheckedSilent(upd);
            _tgFirewall.SetCheckedSilent(fw);
            _tgRtp.SetCheckedSilent(rtp);
            _tgFast.SetCheckedSilent(fast);
            _segPower.SelectedIndex = powerIndex;
            _stUpdate.Text = L.T(upd ? "已开启" : "已关闭");
            _stFirewall.Text = L.T(fw ? "已开启" : "已关闭");
            _stRtp.Text = L.T(rtp ? "已开启" : "已关闭");
            _stFast.Text = L.T(fast ? "已开启" : "已关闭");
        }

        private async void RefreshState()
        {
            if (_busy) return;
            if (_demo)
            {
                ApplyDemo();
                return;
            }
            BeginBusy(L.T("正在读取当前状态…"));
            try
            {
                SysState st = await Task.Run(new Func<SysState>(Sys.Collect));
                if (!Alive) return;
                Apply(st);
                if (!st.RtpKnown)
                    SetStatus(L.T("实时保护不可用：") + (string.IsNullOrEmpty(st.RtpNote) ? L.T("未检测到 Windows Defender") : st.RtpNote), Muted);
                else if (st.Warning.Length > 0)
                    SetStatus(st.Warning, ErrColor);
                else if (st.UpdatePauseDays > 0)
                    SetStatus(L.F("就绪 · 系统更新已暂停 {0} 天", st.UpdatePauseDays), Muted);
                else
                    SetStatus(Sys.IsAdmin ? L.T("就绪 · 已以管理员身份运行") : L.T("就绪 · 注意：当前没有管理员权限"), Muted);
            }
            catch (Exception ex)
            {
                SetStatus(L.T("读取状态失败：") + ex.Message, ErrColor);
            }
            EndBusy();
            _loaded = true;
        }

        private void Apply(SysState st)
        {
            _tgUpdate.SetCheckedSilent(st.UpdateEnabled);
            _tgFirewall.SetCheckedSilent(st.FirewallOn);
            _tgFast.SetCheckedSilent(st.FastStartup);
            _tgExt.SetCheckedSilent(st.ShowFileExt);
            _tgIndex.SetCheckedSilent(st.IndexOn);
            _segPower.SelectedIndex = st.PowerIndex;
            ApplyDump(st.Dump, st.WinDbg);

            ApplyActivation(st.Activation);
            RefreshUpdateDetail();

            _rtpKnown = st.RtpKnown;
            if (st.RtpKnown)
            {
                _tgRtp.SetCheckedSilent(st.Rtp);
                _stRtp.Text = st.Rtp ? L.T("已开启") : L.T("已关闭");
            }
            else
            {
                _stRtp.Text = L.T("未知");
            }

            _stUpdate.Text = st.UpdateEnabled ? L.T("已开启") : L.T("已关闭");
            _stFirewall.Text = st.FirewallOn ? L.T("已开启") : L.T("已关闭");
            _stFast.Text = st.FastStartup ? L.T("已开启") : L.T("已关闭");
        }

        private void BeginBusy(string message)
        {
            _busy = true;
            Cursor = Cursors.WaitCursor;
            _tgUpdate.Enabled = false;
            _tgFirewall.Enabled = false;
            _tgRtp.Enabled = false;
            _tgFast.Enabled = false;
            _tgExt.Enabled = false;
            _tgIndex.Enabled = false;
            _segPower.Enabled = false;
            if (_chips != null)
            {
                for (int i = 0; i < _chips.Length; i++) _chips[i].Enabled = false;
            }
            SetStatus(message, Muted);
        }

        private void EndBusy()
        {
            _busy = false;
            Cursor = Cursors.Default;
            _tgUpdate.Enabled = true;
            _tgFirewall.Enabled = true;
            _tgRtp.Enabled = _rtpKnown;
            _tgFast.Enabled = true;
            _tgExt.Enabled = true;
            _tgIndex.Enabled = true;
            _segPower.Enabled = true;
            if (_chips != null)
            {
                for (int i = 0; i < _chips.Length; i++) _chips[i].Enabled = true;
            }
        }

        private void Advanced_Click(object sender, EventArgs e)
        {
            if (_advanced)
            {
                _advanced = false;
                RefreshAdvancedLink();
                SetStatus(L.T("已退出高级模式，危险开关已重新锁定"), Muted);
                return;
            }
            if (MessageBox.Show(this,
                    L.T("开启高级模式后，可以关闭防火墙、实时保护、系统更新等安全功能。\r\n这些操作会降低系统安全性，确定开启？"),
                    L.T("高级模式"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;
            _advanced = true;
            RefreshAdvancedLink();
            SetStatus(L.T("已进入高级模式：危险开关已解锁"), Accent);
        }

        private void RefreshAdvancedLink()
        {
            if (_lnkAdvanced == null) return;
            _lnkAdvanced.Text = L.T(_advanced ? "高级模式：开" : "高级模式：关");
            if (_advanced)
            {
                _lnkAdvanced.Fill = Color.FromArgb(196, 43, 28);
                _lnkAdvanced.BorderColor = Color.FromArgb(196, 43, 28);
                _lnkAdvanced.TextColor = Color.White;
                _lnkAdvanced.Font = UiFont(8.5f, FontStyle.Bold);
            }
            else
            {
                _lnkAdvanced.Fill = Color.FromArgb(244, 245, 247);
                _lnkAdvanced.BorderColor = Color.FromArgb(226, 229, 234);
                _lnkAdvanced.TextColor = Color.FromArgb(96, 96, 96);
                _lnkAdvanced.Font = UiFont(8.5f, FontStyle.Regular);
            }
            _lnkAdvanced.Invalidate();
        }

        private void ToggleEntries()
        {
            _entriesExpanded = !_entriesExpanded;
            ApplyEntriesState();
        }

        private void ApplyEntriesState()
        {
            if (_entriesHost != null) _entriesHost.Visible = _entriesExpanded;
            if (_sysHost != null) _sysHost.Top = _entriesExpanded ? 204 : 26;
            if (_swHost != null) _swHost.Top = _entriesExpanded ? 296 : 122;
            if (_accHost != null) _accHost.Top = _entriesExpanded ? 376 : 202;
            if (_chipEntries != null) _chipEntries.Text = L.T(_entriesExpanded ? "收起" : "展开");
        }

        private void Power_Click(object sender, EventArgs e)
        {
            using (PowerForm f = new PowerForm())
            {
                f.ShowDialog(this);
            }
        }

        private void Accounts_Click(object sender, EventArgs e)
        {
            using (AccountsForm f = new AccountsForm())
            {
                f.ShowDialog(this);
            }
        }

        private void SwitchUser_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show(this, L.T("切换用户会断开当前会话并退到登录界面，未保存的工作可能丢失。继续？"),
                    L.T("切换用户"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            OpResult r = Accounts.SwitchUser();
            SetStatus(r.Message, r.Ok ? Accent : ErrColor);
        }

        private void CheckApps_Click(object sender, EventArgs e)
        {
            using (InstalledAppsForm f = new InstalledAppsForm())
            {
                f.ShowDialog(this);
            }
        }

        private void RefreshUpdateDetail()
        {
            if (_lblUpdateDetail == null) return;
            if (Sys.UpdateDisabled)
            {
                _lblUpdateDetail.Text = L.T("已永久禁用（服务已停止）");
                _lblUpdateDetail.ForeColor = ErrColor;
            }
            else if (Sys.UpdatesPaused)
            {
                _lblUpdateDetail.Text = L.F("已暂停 {0} 天（到期自动恢复）", Sys.UpdatePauseDaysLeft);
                _lblUpdateDetail.ForeColor = PowerColor;
            }
            else
            {
                _lblUpdateDetail.Text = L.T("更新已开启");
                _lblUpdateDetail.ForeColor = OkColor;
            }
        }

        private void ApplyActivation(int act)
        {
            if (_lblActivation == null) return;
            if (act == 1)
            {
                _lblActivation.Text = L.T("激活状态：已激活");
                _lblActivation.ForeColor = OkColor;
            }
            else if (act == 0)
            {
                _lblActivation.Text = L.T("激活状态：未激活");
                _lblActivation.ForeColor = ErrColor;
            }
            else if (act > 1)
            {
                _lblActivation.Text = L.T("激活状态：宽限期");
                _lblActivation.ForeColor = ErrColor;
            }
            else
            {
                _lblActivation.Text = L.T("激活状态：未知");
                _lblActivation.ForeColor = Muted;
            }
        }

        private void ApplyDump(DumpInfo d, bool winDbg)
        {
            if (d == null) return;
            string path = d.Type == 1 ? d.DumpFile : d.MiniDir;
            _lblDumpType.Text = L.F("转储：{0} → {1}", L.T(d.TypeName), path);
            _lblDumpType.ForeColor = d.Configured ? Ink : ErrColor;
            _tips.SetToolTip(_lblDumpType, L.T(d.Configured
                ? "已按推荐方式配置转储，蓝屏后会生成日志文件"
                : "当前转储配置可能生成不了日志，点「小转储」或「完整转储」可一键修正"));

            _lblDumpFiles.Text = L.F("Minidump {0} 个 · MEMORY.dmp {1} · WinDbg {2}",
                d.MiniCount, L.T(d.MemoryDumpExists ? "有" : "无"), L.T(winDbg ? "已装" : "未装"));
            _chips[16].Text = L.T(winDbg ? "打开 WinDbg" : "安装 WinDbg");
            if (_lblWinDbg != null)
            {
                string ver = winDbg ? Sys.WinDbgVersion : "";
                _lblWinDbg.Text = winDbg
                    ? (string.IsNullOrEmpty(ver) ? L.T("WinDbg：已安装") : L.F("WinDbg：已安装 {0}", ver))
                    : L.T("WinDbg：未安装");
                _lblWinDbg.ForeColor = winDbg ? OkColor : Muted;
            }
        }

        private async void DumpSmall_Click(object sender, EventArgs e)
        {
            await ApplyDumpType(false);
        }

        private async void DumpFull_Click(object sender, EventArgs e)
        {
            await ApplyDumpType(true);
        }

        private async Task ApplyDumpType(bool full)
        {
            if (_busy) return;
            BeginBusy(full ? L.T("正在设为完整内存转储…") : L.T("正在设为小内存转储…"));
            OpResult r;
            try
            {
                bool wantFull = full;
                r = await Task.Run(new Func<OpResult>(delegate { return Sys.SetDumpType(wantFull); }));
            }
            catch (Exception ex)
            {
                r = OpResult.Fail(L.T("操作失败：") + ex.Message);
            }
            if (!Alive) return;
            EndBusy();
            Report(r);
            ApplyDump(Sys.ReadDump(), Sys.WinDbgInstalled);
        }

        private void WinDbg_Click(object sender, EventArgs e)
        {
            if (_busy) return;
            OpResult r;
            try
            {
                if (Sys.WinDbgInstalled)
                {
                    r = Sys.OpenWinDbg();
                }
                else
                {
                    using (WinDbgInstallForm f = new WinDbgInstallForm())
                    {
                        f.ShowDialog(this);
                    }
                    Sys.ResetWinDbgCache();
                    RefreshState();
                    return;
                }
            }
            catch (Exception ex)
            {
                r = OpResult.Fail(L.T("操作失败：") + ex.Message);
            }
            SetStatus(r.Message, r.Ok ? Accent : ErrColor);
        }

        private void SetStatus(string text, Color color)
        {
            _lblStatus.ForeColor = color;
            _lblStatus.Text = text;
        }

        private bool Alive
        {
            get { return !IsDisposed && !Disposing; }
        }

        private void Report(OpResult r)
        {
            string msg = r.Message;
            if (!string.IsNullOrEmpty(r.Warning)) msg = msg + "（" + r.Warning + "）";
            SetStatus(msg, r.Ok ? OkColor : ErrColor);
        }

        // ---- 各开关 ----
        private async void Update_Toggled(object sender, EventArgs e)
        {
            if (_busy || !_loaded) return;
            bool on = _tgUpdate.Checked;
            int days = 0;

            if (!on && !_advanced)
            {
                _tgUpdate.SetCheckedSilent(true);
                SetStatus(L.T("关闭系统更新需要先开启高级模式（左上角）"), ErrColor);
                return;
            }

            if (!on)
            {
                using (UpdatePauseForm f = new UpdatePauseForm())
                {
                    if (f.ShowDialog(this) != DialogResult.OK)
                    {
                        _tgUpdate.SetCheckedSilent(true);
                        return;
                    }
                    days = f.Days;
                }
            }

            BeginBusy(on ? L.T("正在启用系统更新…")
                         : (days == 0 ? L.T("正在禁止系统更新…") : L.F("正在暂停更新 {0} 天…", days)));
            OpResult r;
            try
            {
                int d = days;
                bool en = on;
                r = await Task.Run(new Func<OpResult>(delegate
                {
                    return en ? Sys.SetUpdate(true) : (d == 0 ? Sys.SetUpdate(false) : Sys.PauseUpdates(d));
                }));
            }
            catch (Exception ex)
            {
                r = OpResult.Fail(L.T("操作失败：") + ex.Message);
            }
            if (!Alive) return;
            _tgUpdate.SetCheckedSilent(!(Sys.UpdateDisabled || Sys.UpdatesPaused));
            _stUpdate.Text = L.T(_tgUpdate.Checked ? "已开启" : "已关闭");
            RefreshUpdateDetail();
            EndBusy();
            Report(r);
        }

        private async void Firewall_Toggled(object sender, EventArgs e)
        {
            if (_busy || !_loaded) return;
            bool on = _tgFirewall.Checked;
            if (!on && !_advanced)
            {
                _tgFirewall.SetCheckedSilent(true);
                SetStatus(L.T("关闭防火墙需要先开启高级模式（左上角）"), ErrColor);
                return;
            }
            BeginBusy(on ? L.T("正在开启防火墙…") : L.T("正在关闭防火墙…"));
            OpResult r;
            try
            {
                r = await Task.Run(new Func<OpResult>(delegate { return Sys.SetFirewall(on); }));
            }
            catch (Exception ex)
            {
                r = OpResult.Fail(L.T("操作失败：") + ex.Message);
            }
            if (!Alive) return;
            _tgFirewall.SetCheckedSilent(Sys.FirewallOn);
            _stFirewall.Text = Sys.FirewallOn ? "已开启" : "已关闭";
            EndBusy();
            Report(r);
        }

        private async void Rtp_Toggled(object sender, EventArgs e)
        {
            if (_busy || !_loaded) return;
            bool on = _tgRtp.Checked;
            if (!on && !_advanced)
            {
                _tgRtp.SetCheckedSilent(true);
                SetStatus(L.T("关闭实时保护需要先开启高级模式（左上角）"), ErrColor);
                return;
            }
            BeginBusy(on ? L.T("正在开启实时保护…") : L.T("正在关闭实时保护…"));
            OpResult r;
            try
            {
                r = await Task.Run(new Func<OpResult>(delegate { return Sys.SetRtp(on); }));
            }
            catch (Exception ex)
            {
                r = OpResult.Fail(L.T("操作失败：") + ex.Message);
            }
            if (!Alive) return;

            bool tamper;
            string note;
            bool? now = null;
            try { now = Sys.QueryRtpPublic(out tamper, out note); }
            catch { }
            if (now.HasValue)
            {
                _rtpKnown = true;
                _tgRtp.SetCheckedSilent(now.Value);
                _stRtp.Text = now.Value ? "已开启" : "已关闭";
            }
            EndBusy();
            Report(r);
        }

        private async void Fast_Toggled(object sender, EventArgs e)
        {
            if (_busy || !_loaded) return;
            bool on = _tgFast.Checked;
            BeginBusy(on ? L.T("正在开启快速启动…") : L.T("正在关闭快速启动…"));
            OpResult r;
            try
            {
                r = await Task.Run(new Func<OpResult>(delegate { return Sys.SetFastStartup(on); }));
            }
            catch (Exception ex)
            {
                r = OpResult.Fail(L.T("操作失败：") + ex.Message);
            }
            if (!Alive) return;
            _tgFast.SetCheckedSilent(Sys.FastStartup);
            _stFast.Text = Sys.FastStartup ? "已开启" : "已关闭";
            EndBusy();
            Report(r);
        }

        private async void Ext_Toggled(object sender, EventArgs e)
        {
            if (_busy || !_loaded) return;
            bool on = _tgExt.Checked;
            BeginBusy(on ? L.T("正在显示文件扩展名…") : L.T("正在隐藏文件扩展名…"));
            OpResult r;
            try
            {
                r = await Task.Run(new Func<OpResult>(delegate { return Sys.SetShowFileExt(on); }));
            }
            catch (Exception ex)
            {
                r = OpResult.Fail(L.T("操作失败：") + ex.Message);
            }
            if (!Alive) return;
            _tgExt.SetCheckedSilent(Sys.ShowFileExt);
            EndBusy();
            Report(r);
        }

        private async void Index_Toggled(object sender, EventArgs e)
        {
            if (_busy || !_loaded) return;
            bool on = _tgIndex.Checked;
            BeginBusy(on ? L.T("正在开启全盘索引…") : L.T("正在关闭全盘索引…"));
            OpResult r;
            try
            {
                r = await Task.Run(new Func<OpResult>(delegate { return Sys.SetIndexing(on); }));
            }
            catch (Exception ex)
            {
                r = OpResult.Fail(L.T("操作失败：") + ex.Message);
            }
            if (!Alive) return;
            _tgIndex.SetCheckedSilent(Sys.IndexOn);
            EndBusy();
            Report(r);
        }

        private async void Power_Changed(object sender, EventArgs e)
        {
            if (_busy || !_loaded) return;
            int idx = _segPower.SelectedIndex;
            if (idx < 0) return;
            BeginBusy(L.T("正在切换电源模式…"));
            OpResult r;
            try
            {
                r = await Task.Run(new Func<OpResult>(delegate { return Sys.SetPower(idx); }));
            }
            catch (Exception ex)
            {
                r = OpResult.Fail(L.T("操作失败：") + ex.Message);
            }
            if (!Alive) return;
            Guid? now = Sys.ActiveScheme();
            int nowIdx = Sys.PowerIndex(now);
            if (nowIdx >= 0) _segPower.SelectedIndex = nowIdx;
            EndBusy();
            Report(r);
        }
    }

    // ---------------------------------------------------------------- 自检
    // ---------------------------------------------------------------- WinDbg 安装向导
    internal sealed class WinDbgInstallForm : Form
    {
        private Label _status;

        private static Font AppFont(float size, FontStyle style)
        {
            string[] names = new string[] { "Microsoft YaHei UI", "Microsoft YaHei", "Segoe UI" };
            foreach (string n in names)
            {
                Font f = new Font(n, size, style);
                if (string.Equals(f.Name, n, StringComparison.OrdinalIgnoreCase)) return f;
                f.Dispose();
            }
            return new Font(FontFamily.GenericSansSerif, size, style);
        }

        public WinDbgInstallForm()
        {
            Text = L.T("安装 WinDbg");
            ClientSize = new Size(540, 306);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.White;
            Font = AppFont(9f, FontStyle.Regular);

            Label title = new Label();
            title.Text = L.T("安装 WinDbg");
            title.Font = AppFont(13f, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(26, 26, 26);
            title.AutoSize = true;
            title.Location = new Point(20, 16);
            Controls.Add(title);

            Label desc = new Label();
            desc.Text = L.T("WinDbg 是商店应用（MSIX），以管理员身份跑 winget 常会失败，这里给两条更稳的路：");
            desc.Font = AppFont(8.5f, FontStyle.Regular);
            desc.ForeColor = Color.FromArgb(110, 110, 110);
            desc.Location = new Point(22, 52);
            desc.Size = new Size(496, 42);
            Controls.Add(desc);

            Button store = new Button();
            store.Text = L.T("打开 Microsoft Store");
            store.Location = new Point(22, 108);
            store.Size = new Size(240, 38);
            store.Click += delegate
            {
                OpResult r = Sys.OpenWinDbgStore();
                _status.Text = r.Message;
            };
            Controls.Add(store);

            Button download = new Button();
            download.Text = L.T("官方下载页（.msix）");
            download.Location = new Point(278, 108);
            download.Size = new Size(240, 38);
            download.Click += delegate
            {
                OpResult r = Sys.OpenWinDbgDownload();
                _status.Text = r.Message;
            };
            Controls.Add(download);

            Button refresh = new Button();
            refresh.Text = L.T("我已装好，刷新");
            refresh.Location = new Point(22, 160);
            refresh.Size = new Size(240, 38);
            refresh.Click += delegate
            {
                Sys.ResetWinDbgCache();
                if (Sys.WinDbgInstalled)
                {
                    MessageBox.Show(this, L.T("已检测到 WinDbg"), L.T("安装 WinDbg"),
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    DialogResult = DialogResult.OK;
                    Close();
                }
                else
                {
                    _status.Text = L.T("还没装");
                }
            };
            Controls.Add(refresh);

            Button close = new Button();
            close.Text = L.T("关闭");
            close.Location = new Point(278, 160);
            close.Size = new Size(240, 38);
            close.Click += delegate { Close(); };
            Controls.Add(close);

            _status = new Label();
            _status.Font = AppFont(8f, FontStyle.Regular);
            _status.ForeColor = Color.FromArgb(110, 110, 110);
            _status.Location = new Point(22, 214);
            _status.Size = new Size(496, 40);
            _status.Text = L.T("装完后回到本窗口点「我已装好，刷新」，右下角状态会自动更新。");
            Controls.Add(_status);

            AcceptButton = close;
            CancelButton = close;
        }
    }

    internal static class SelfTest
    {
        // 卸载：删快捷方式、卸载注册表项、Defender 排除项，最后自删目录
        public static int Uninstall()
        {
            string dir = Application.StartupPath.TrimEnd('\\');
            if (MessageBox.Show(L.T("确定要卸载 Aegis System Suite？") + "\r\n\r\n" + dir,
                    L.T("卸载"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return 1;

            try
            {
                string lnk1 = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Aegis System Suite.lnk");
                string lnk2 = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Aegis System Suite.lnk");
                if (File.Exists(lnk1)) File.Delete(lnk1);
                if (File.Exists(lnk2)) File.Delete(lnk2);
            }
            catch { }

            try
            {
                Registry.LocalMachine.DeleteSubKeyTree(
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\AegisSystemSuite", false);
            }
            catch { }

            try { Sys.RemoveDefenderExclusion(dir); }
            catch { }

            try
            {
                string certMsg;
                CertTrust.Remove(out certMsg);
            }
            catch { }

            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe",
                    "/c ping -n 3 127.0.0.1 >nul & rmdir /s /q \"" + dir + "\"");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                Process.Start(psi);
            }
            catch { }

            MessageBox.Show(L.T("已卸载。若目录仍有残留，请稍后手动删除：") + "\r\n" + dir,
                L.T("卸载"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            return 0;
        }

        // 把内置的自签名证书装进本机受信任根，让签名在本机校验为“有效”
        public static int TrustCert(bool install)
        {
            if (!Sys.IsAdmin)
            {
                MessageBox.Show(L.T("需要管理员权限：请右键以管理员身份运行"), L.T("证书信任"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return 1;
            }
            string msg;
            bool ok = install ? CertTrust.Install(out msg) : CertTrust.Remove(out msg);
            MessageBox.Show(msg, L.T("证书信任"), MessageBoxButtons.OK,
                ok ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            return ok ? 0 : 1;
        }

        public static int TrustCertLegacy(bool install)
        {
            if (!Sys.IsAdmin)
            {
                Console.WriteLine("需要管理员权限");
                return 1;
            }
            try
            {
                byte[] raw = null;
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("cert.cer"))
                {
                    if (s == null) { Console.WriteLine("找不到内置证书"); return 1; }
                    using (MemoryStream ms = new MemoryStream()) { s.CopyTo(ms); raw = ms.ToArray(); }
                }
                System.Security.Cryptography.X509Certificates.X509Certificate2 cert =
                    new System.Security.Cryptography.X509Certificates.X509Certificate2(raw);

                if (install)
                {
                    using (System.Security.Cryptography.X509Certificates.X509Store store =
                        new System.Security.Cryptography.X509Certificates.X509Store(
                            System.Security.Cryptography.X509Certificates.StoreName.Root,
                            System.Security.Cryptography.X509Certificates.StoreLocation.LocalMachine))
                    {
                        store.Open(System.Security.Cryptography.X509Certificates.OpenFlags.ReadWrite);
                        store.Add(cert);
                        store.Close();
                    }
                    using (System.Security.Cryptography.X509Certificates.X509Store store2 =
                        new System.Security.Cryptography.X509Certificates.X509Store(
                            System.Security.Cryptography.X509Certificates.StoreName.TrustedPublisher,
                            System.Security.Cryptography.X509Certificates.StoreLocation.LocalMachine))
                    {
                        store2.Open(System.Security.Cryptography.X509Certificates.OpenFlags.ReadWrite);
                        store2.Add(cert);
                        store2.Close();
                    }
                    Console.WriteLine("已信任: " + cert.Subject + " (" + cert.Thumbprint + ")");
                    return 0;
                }

                foreach (System.Security.Cryptography.X509Certificates.StoreName sn in new
                    System.Security.Cryptography.X509Certificates.StoreName[] {
                        System.Security.Cryptography.X509Certificates.StoreName.Root,
                        System.Security.Cryptography.X509Certificates.StoreName.TrustedPublisher })
                {
                    using (System.Security.Cryptography.X509Certificates.X509Store store =
                        new System.Security.Cryptography.X509Certificates.X509Store(
                            sn, System.Security.Cryptography.X509Certificates.StoreLocation.LocalMachine))
                    {
                        store.Open(System.Security.Cryptography.X509Certificates.OpenFlags.ReadWrite);
                        store.Remove(cert);
                        store.Close();
                    }
                }
                Console.WriteLine("已移除信任: " + cert.Subject);
                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine("失败: " + ex.Message);
                return 1;
            }
        }

        // 环境兼容性自检：判断这台机器能不能完整跑起来
        public static int Compat()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("OS=" + Environment.OSVersion.VersionString);
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (k != null)
                    {
                        sb.AppendLine("OS_NAME=" + (k.GetValue("ProductName") as string ?? ""));
                        sb.AppendLine("OS_DISPLAY=" + (k.GetValue("DisplayVersion") as string ?? ""));
                        sb.AppendLine("OS_BUILD=" + (k.GetValue("CurrentBuild") as string ?? ""));
                        sb.AppendLine("UBR=" + (k.GetValue("UBR") ?? ""));
                    }
                }
            }
            catch { }
            sb.AppendLine("ARCH=" + (Environment.Is64BitOperatingSystem ? "x64" : "x86") +
                          " process=" + (Environment.Is64BitProcess ? "x64" : "x86"));
            sb.AppendLine("CLR=" + Environment.Version);
            sb.AppendLine("DOTNET_RELEASE=" + (Reg.ReadDword(@"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full", "Release") ?? 0));
            sb.AppendLine("ADMIN=" + Sys.IsAdmin);
            sb.AppendLine("PS=" + (Cmd.PowerShell ?? ""));
            sb.AppendLine("SCREEN=" + Screen.PrimaryScreen.Bounds.Width + "x" + Screen.PrimaryScreen.Bounds.Height +
                          " work=" + Screen.PrimaryScreen.WorkingArea.Height +
                          " need=" + ClientSizeSafe());

            string[] tools = new string[] { "powercfg.exe", "tsdiscon.exe", "net.exe", "optionalfeatures.exe",
                                            "regedit.exe", "slui.exe", "compmgmt.msc", "notepad.exe", "cmd.exe" };
            foreach (string t in tools)
                sb.AppendLine("TOOL." + t + "=" + (Cmd.SystemTool(t) ?? "missing"));

            sb.AppendLine("DEFENDER=" + (DefenderPresent() ? "yes" : "no"));
            sb.AppendLine("ADL=" + (File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "atiadlxx.dll")) ? "yes" : "no"));
            sb.AppendLine("WINDOWS_SEARCH=" + (Reg.ReadDword(@"SYSTEM\CurrentControlSet\Services\WSearch", "Start").HasValue ? "yes" : "no"));
            sb.AppendLine("HYPERV=" + (File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "virtmgmt.msc")) ? "yes" : "no"));
            sb.AppendLine("GPEDIT=" + (File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "gpedit.msc")) ? "yes" : "no"));
            sb.AppendLine("MINIDUMP_DIR=" + (Directory.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Minidump")) ? "exists" : "missing"));
            Console.Write(sb.ToString());
            return 0;
        }

        private static int ClientSizeSafe()
        {
            return 776;
        }

        private static bool DefenderPresent()
        {
            try
            {
                string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                    @"Windows Defender\MpCmdRun.exe");
                return File.Exists(d);
            }
            catch { return false; }
        }

        public static int Check()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("ADMIN=" + Sys.IsAdmin);
            sb.AppendLine("UPDATE_DISABLED=" + Sys.UpdateDisabled);
            sb.AppendLine("FIREWALL_ON=" + Sys.FirewallOn);
            sb.AppendLine("FAST=" + Sys.FastStartup);
            sb.AppendLine("HIBERNATE=" + Sys.HibernateEnabled);
            sb.AppendLine("EXT_SHOWN=" + Sys.ShowFileExt);
            sb.AppendLine("INDEX_ON=" + Sys.IndexOn);

            DumpInfo di = Sys.ReadDump();
            sb.AppendLine("DUMP_TYPE=" + di.Type + " (" + di.TypeName + ")");
            sb.AppendLine("DUMP_OK=" + di.Configured);
            sb.AppendLine("DUMP_MINI=" + di.MiniDir);
            sb.AppendLine("DUMP_FILE=" + di.DumpFile);
            sb.AppendLine("DUMP_COUNT=" + di.MiniCount);
            sb.AppendLine("DUMP_MEMEXISTS=" + di.MemoryDumpExists);
            sb.AppendLine("WINDBG=" + Sys.WinDbgInstalled);
            sb.AppendLine("ACTIVATION=" + Sys.QueryActivation());
            sb.AppendLine("UPD_PAUSED=" + Sys.UpdatesPaused);
            sb.AppendLine("UPD_PAUSE_DAYS=" + Sys.UpdatePauseDaysLeft);

            Guid? g = Sys.ActiveScheme();
            sb.AppendLine("POWER=" + (g.HasValue ? g.Value.ToString("D") : "null"));
            sb.AppendLine("POWER_INDEX=" + Sys.PowerIndex(g));
            sb.AppendLine("POWER_NAME=" + Sys.PowerName(g));

            HardwareInfo hw = Sys.CollectHardware();
            sb.AppendLine("HW_BOARD=" + hw.Board);
            sb.AppendLine("HW_CPU=" + hw.Cpu);
            sb.AppendLine("HW_MEM=" + hw.Memory);
            sb.AppendLine("HW_DISK=" + hw.Disk);
            sb.AppendLine("HW_GPU=" + hw.Gpu);

            int ap, au, at;
            Adl.Read(out ap, out au, out at);
            sb.AppendLine("ADL_POWER=" + ap + " ADL_USAGE=" + au + " ADL_TEMP=" + at);
            sb.AppendLine("ADL_RAW=" + Adl.LastRaw);
            sb.AppendLine("SLEEP_SECS=" + PowerSettings.SleepSecs);
            sb.AppendLine("MONITOR_SECS=" + PowerSettings.MonitorSecs);
            sb.AppendLine("LOCK_SECS=" + PowerSettings.LockSecs);
            sb.AppendLine("ACCOUNTS=" + Accounts.List().Count);
            sb.AppendLine("APPS=" + AppScanner.Collect().Count);

            bool tamper;
            string note;
            bool? rtp = Sys.QueryRtpPublic(out tamper, out note);
            sb.AppendLine("RTP=" + (rtp.HasValue ? rtp.Value.ToString() : "null"));
            sb.AppendLine("TP=" + tamper);
            sb.AppendLine("RTP_NOTE=" + note);

            int ec;
            string o = Cmd.Run(Cmd.SystemTool("netsh.exe"), "advfirewall show allprofiles state", 20000, out ec);
            sb.AppendLine("NETSH_EXIT=" + ec + " LEN=" + o.Length);
            o = Cmd.Run(Cmd.SystemTool("sc.exe"), "query wuauserv", 20000, out ec);
            sb.AppendLine("SC_EXIT=" + ec + " LEN=" + o.Length);

            Live.Init();
            System.Threading.Thread.Sleep(1200);
            LiveStats ls = Live.Sample();
            sb.AppendLine("LIVE_CPU=" + ls.Cpu);
            sb.AppendLine("LIVE_MEM=" + ls.Mem);
            sb.AppendLine("LIVE_DISK=" + ls.Disk);
            sb.AppendLine("LIVE_CPU_W=" + ls.CpuW);
            sb.AppendLine("LIVE_RAM_W=" + ls.RamW);
            sb.AppendLine("LIVE_SYS_W=" + ls.SysW);

            Console.Write(sb.ToString());
            try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "wintool_check.txt"), sb.ToString(), Encoding.UTF8); }
            catch { }
            return 0;
        }

        // 依次打开入口，记录新出现的窗口，再关掉它们（用于验证跳转是否有效）
        public static int CheckLinks(int from)
        {
            string[] labels = new string[] { "advanced", "display", "themes", "env", "tamper",
                                             "compmgmt", "gpedit", "regedit", "hosts", "sound",
                                             "startup", "vmem", "cmd" };
            Func<OpResult>[] actions = new Func<OpResult>[]
            {
                Sys.OpenAdvancedSystem,
                Sys.OpenDisplay,
                Sys.OpenThemes,
                Sys.OpenEnvironmentVariables,
                Sys.OpenTamperProtection,
                Sys.OpenComputerManagement,
                Sys.OpenGroupPolicy,
                Sys.OpenRegistryEditor,
                Sys.OpenHostsFile,
                Sys.OpenSoundSettings,
                Sys.OpenStartupApps,
                Sys.OpenVirtualMemory,
                Sys.OpenAdminCmd
            };

            HashSet<int> known = new HashSet<int>();
            foreach (Process p in Process.GetProcesses())
            {
                try { known.Add(p.Id); }
                catch { }
                p.Dispose();
            }

            StringBuilder sb = new StringBuilder();
            if (from < 0) from = 0;
            for (int i = from; i < actions.Length; i++)
            {
                OpResult r = actions[i]();
                System.Threading.Thread.Sleep(1800);

                List<int> added = new List<int>();
                StringBuilder info = new StringBuilder();
                foreach (Process p in Process.GetProcesses())
                {
                    int id = -1;
                    try { id = p.Id; }
                    catch { p.Dispose(); continue; }
                    if (known.Contains(id))
                    {
                        p.Dispose();
                        continue;
                    }
                    known.Add(id);
                    added.Add(id);
                    string name = "";
                    string title = "";
                    try { name = p.ProcessName; } catch { }
                    try { title = p.MainWindowTitle; } catch { }
                    p.Dispose();
                    info.Append(" ").Append(name).Append("#").Append(id);
                    if (title.Length > 0) info.Append("{").Append(title).Append("}");
                }
                sb.AppendLine(labels[i] + " ok=" + r.Ok + " msg=" + r.Message + " new:" + info);

                System.Threading.Thread.Sleep(500);
                for (int k = 0; k < added.Count; k++)
                {
                    try
                    {
                        using (Process p = Process.GetProcessById(added[k]))
                        {
                            string n = p.ProcessName;
                            if (n == "SystemSettings" || n == "SecHealthUI" || n == "rundll32" ||
                                n == "SystemPropertiesAdvanced" || n == "SystemPropertiesPerformance" ||
                                n == "SystemSettingsAdminFlows" || n == "control" || n == "mmc" ||
                                n == "regedit" || n == "notepad" || n == "cmd")
                            {
                                p.Kill();
                            }
                        }
                    }
                    catch { }
                }
            }

            Console.Write(sb.ToString());
            return 0;
        }

        public static int Preview(string path, bool demo)
        {
            return Preview(path, demo, demo ? 300 : 2500);
        }

        public static bool SwitchAfter;
        public static bool CollapseAfter;

        public static int PreviewWindbg(string path)
        {
            try
            {
                WinDbgInstallForm f = new WinDbgInstallForm();
                f.StartPosition = FormStartPosition.Manual;
                f.Location = new Point(-5000, -5000);
                f.ShowInTaskbar = false;
                f.Show();
                Application.DoEvents();
                System.Threading.Thread.Sleep(600);
                Application.DoEvents();
                using (Bitmap bmp = new Bitmap(f.Width, f.Height))
                {
                    f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
                    bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
                }
                f.Close();
                Console.WriteLine("preview written: " + path);
                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine("preview failed: " + ex.Message);
                return 1;
            }
        }

        public static int PreviewPower(string path)
        {
            try
            {
                PowerForm f = new PowerForm();
                f.StartPosition = FormStartPosition.Manual;
                f.Location = new Point(-5000, -5000);
                f.ShowInTaskbar = false;
                f.Show();
                Application.DoEvents();
                System.Threading.Thread.Sleep(1200);
                Application.DoEvents();
                using (Bitmap bmp = new Bitmap(f.Width, f.Height))
                {
                    f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
                    bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
                }
                f.Close();
                Console.WriteLine("preview written: " + path);
                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine("preview failed: " + ex.Message);
                return 1;
            }
        }

        public static int PreviewAccounts(string path)
        {
            try
            {
                AccountsForm f = new AccountsForm();
                f.StartPosition = FormStartPosition.Manual;
                f.Location = new Point(-5000, -5000);
                f.ShowInTaskbar = false;
                f.Show();
                Application.DoEvents();
                System.Threading.Thread.Sleep(4000);
                Application.DoEvents();
                using (Bitmap bmp = new Bitmap(f.Width, f.Height))
                {
                    f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
                    bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
                }
                f.Close();
                Console.WriteLine("preview written: " + path);
                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine("preview failed: " + ex.Message);
                return 1;
            }
        }

        public static int PreviewApps(string path, string lang)
        {
            try
            {
                if (lang == "en") L.En = true;
                InstalledAppsForm f = new InstalledAppsForm();
                f.StartPosition = FormStartPosition.Manual;
                f.Location = new Point(-5000, -5000);
                f.ShowInTaskbar = false;
                f.Show();
                Application.DoEvents();
                System.Threading.Thread.Sleep(4500);
                Application.DoEvents();
                using (Bitmap bmp = new Bitmap(f.Width, f.Height))
                {
                    f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
                    bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
                }
                f.Close();
                Console.WriteLine("preview written: " + path + " (" + f.Width + "x" + f.Height + ")");
                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine("preview failed: " + ex.Message);
                return 1;
            }
        }

        public static int PreviewPause(string path)
        {
            try
            {
                UpdatePauseForm f = new UpdatePauseForm();
                f.StartPosition = FormStartPosition.Manual;
                f.Location = new Point(-4000, -4000);
                f.ShowInTaskbar = false;
                f.Show();
                Application.DoEvents();
                System.Threading.Thread.Sleep(300);
                Application.DoEvents();
                using (Bitmap bmp = new Bitmap(f.Width, f.Height))
                {
                    f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
                    bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
                }
                f.Close();
                Console.WriteLine("preview written: " + path);
                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine("preview failed: " + ex.Message);
                return 1;
            }
        }

        public static int Preview(string path, bool demo, int waitMs)
        {
            try
            {
                MainForm f = new MainForm();
                f.StartPosition = FormStartPosition.Manual;
                f.Location = new Point(-4000, -4000);
                f.ShowInTaskbar = false;
                if (demo) f.UseDemoState();
                f.Show();
                Application.DoEvents();
                System.Threading.Thread.Sleep(waitMs);
                Application.DoEvents();
                if (CollapseAfter)
                {
                    CollapseAfter = false;
                    f.ToggleEntriesForTest();
                    System.Threading.Thread.Sleep(waitMs);
                    Application.DoEvents();
                }
                if (SwitchAfter)
                {
                    SwitchAfter = false;
                    f.ToggleLanguage();
                    System.Threading.Thread.Sleep(waitMs);
                    Application.DoEvents();
                }
                using (Bitmap bmp = new Bitmap(f.Width, f.Height))
                {
                    f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
                    bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
                }
                f.Close();
                Console.WriteLine("preview written: " + path + " (" + f.Width + "x" + f.Height + ")");
                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine("preview failed: " + ex.Message);
                return 1;
            }
        }
    }
}
