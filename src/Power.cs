// 电源设置：休眠 / 关闭屏幕 / 锁屏 的挡位与当前状态
using System;
using System.Drawing;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

namespace WinTool
{
    internal static class PowerSettings
    {
        public const int Never = 0;

        private const string SubSleep = "SUB_SLEEP";
        private const string SubVideo = "SUB_VIDEO";
        private const string StandbyIdle = "STANDBYIDLE";
        private const string MonitorIdle = "VIDEOIDLE";
        private const string HibernateIdle = "HIBERNATEIDLE";

        // powercfg 是控制台程序，输出用 OEM 代码页；GUI 进程默认按 UTF-8 解码会变乱码，
        // 这里显式指定 OEM 编码，保证能匹配到“当前交流电源设置索引”这类本地化文字。
        private static bool Cfg(string args, out string output)
        {
            output = "";
            try
            {
                System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo(
                    Cmd.SystemTool("powercfg.exe"), args);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                try
                {
                    psi.StandardOutputEncoding = System.Text.Encoding.GetEncoding(
                        System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage);
                    psi.StandardErrorEncoding = psi.StandardOutputEncoding;
                }
                catch { }

                using (System.Diagnostics.Process p = new System.Diagnostics.Process())
                {
                    p.StartInfo = psi;
                    System.Text.StringBuilder sb = new System.Text.StringBuilder();
                    p.OutputDataReceived += delegate(object o, System.Diagnostics.DataReceivedEventArgs e)
                    {
                        if (e.Data != null) sb.AppendLine(e.Data);
                    };
                    p.ErrorDataReceived += delegate(object o, System.Diagnostics.DataReceivedEventArgs e)
                    {
                        if (e.Data != null) sb.AppendLine(e.Data);
                    };
                    p.Start();
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();
                    if (!p.WaitForExit(15000))
                    {
                        try { p.Kill(); } catch { }
                        return false;
                    }
                    p.WaitForExit();
                    output = sb.ToString();
                    return p.ExitCode == 0;
                }
            }
            catch { return false; }
        }

        private static int Query(string sub, string setting)
        {
            string outp;
            if (!Cfg("/q SCHEME_CURRENT " + sub + " " + setting, out outp)) return -1;

            // powercfg 输出里还有“最小值 / 最大值 / 增量”，必须只取“当前交流设置”那一行
            string[] lines = outp.Split('\n');
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < lines.Length; i++)
                {
                    string t = lines[i].Trim();
                    if (t.Length == 0) continue;
                    if (pass == 0)
                    {
                        bool ac = t.IndexOf("交流", StringComparison.Ordinal) >= 0 ||
                                  t.IndexOf("Current AC", StringComparison.OrdinalIgnoreCase) >= 0;
                        if (!ac) continue;
                    }
                    else
                    {
                        if (t.IndexOf("最低", StringComparison.Ordinal) >= 0 ||
                            t.IndexOf("最大", StringComparison.Ordinal) >= 0 ||
                            t.IndexOf("增量", StringComparison.Ordinal) >= 0 ||
                            t.IndexOf("Minimum", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            t.IndexOf("Maximum", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            t.IndexOf("Increment", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                    }
                    Match m = Regex.Match(t, "0x([0-9A-Fa-f]{8})");
                    if (!m.Success) continue;
                    try
                    {
                        int v = Convert.ToInt32(m.Groups[1].Value, 16);
                        if (v >= 0 && v <= 86400 * 7) return v;
                    }
                    catch { }
                }
            }
            return -1;
        }

        public static int SleepSecs { get { return Query(SubSleep, StandbyIdle); } }
        public static int MonitorSecs { get { return Query(SubVideo, MonitorIdle); } }
        public static int HibernateSecs { get { return Query(SubSleep, HibernateIdle); } }

        public static OpResult SetSleep(int secs)
        {
            return Apply(SubSleep, StandbyIdle, secs, L.T("休眠时间"));
        }

        public static OpResult SetMonitor(int secs)
        {
            return Apply(SubVideo, MonitorIdle, secs, L.T("关闭屏幕时间"));
        }

        private static OpResult Apply(string sub, string setting, int secs, string what)
        {
            string outp;
            Cfg("/setacvalueindex SCHEME_CURRENT " + sub + " " + setting + " " + secs, out outp);
            Cfg("/setdcvalueindex SCHEME_CURRENT " + sub + " " + setting + " " + secs, out outp);
            Cfg("/setactive SCHEME_CURRENT", out outp);
            int now = Query(sub, setting);
            if (now != secs)
                return OpResult.Fail(L.T("设置未生效：") + what + "（当前 " + FormatSecs(now) + "）");
            return OpResult.Success(what + L.T("已设为 ") + FormatSecs(secs));
        }

        // ---- 锁屏：安全屏保 + 机器闲置上限 ----
        public static int LockSecs
        {
            get
            {
                try
                {
                    using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop"))
                    {
                        if (k == null) return 0;
                        string active = k.GetValue("ScreenSaveActive") as string;
                        if (active != "1") return 0;
                        string v = k.GetValue("ScreenSaveTimeOut") as string;
                        int secs;
                        if (int.TryParse(v, out secs)) return secs;
                    }
                }
                catch { }
                return 0;
            }
        }

        public static bool LockSecure
        {
            get
            {
                try
                {
                    using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop"))
                    {
                        if (k == null) return false;
                        return (k.GetValue("ScreenSaverIsSecure") as string) == "1";
                    }
                }
                catch { return false; }
            }
        }

        public static OpResult SetLock(int secs)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop", true))
                {
                    if (k == null) return OpResult.Fail(L.T("无法写入桌面设置"));
                    k.SetValue("ScreenSaveActive", secs > 0 ? "1" : "0", RegistryValueKind.String);
                    k.SetValue("ScreenSaverIsSecure", secs > 0 ? "1" : "0", RegistryValueKind.String);
                    k.SetValue("ScreenSaveTimeOut", secs.ToString(CultureInfo.InvariantCulture), RegistryValueKind.String);
                    if (secs > 0) k.SetValue("SCRNSAVE.EXE", "scrnsave.scr", RegistryValueKind.String);
                }
                try
                {
                    using (RegistryKey k2 = Registry.LocalMachine.CreateSubKey(
                        @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System"))
                    {
                        if (k2 != null && secs > 0) k2.SetValue("InactivityTimeoutSecs", secs, RegistryValueKind.DWord);
                    }
                }
                catch { }
                if (LockSecs != secs)
                    return OpResult.Fail(L.T("锁屏设置未生效，可能被组策略锁定"));
                return OpResult.Success(L.T("锁屏时间已设为 ") + FormatSecs(secs));
            }
            catch (Exception ex)
            {
                return OpResult.Fail(L.T("操作失败：") + ex.Message);
            }
        }

        public static OpResult LockNow()
        {
            try
            {
                System.Diagnostics.Process.Start("rundll32.exe", "user32.dll,LockWorkStation");
                return OpResult.Success(L.T("已锁屏"));
            }
            catch (Exception ex)
            {
                return OpResult.Fail(L.T("操作失败：") + ex.Message);
            }
        }

        public static string FormatSecs(int secs)
        {
            if (secs < 0) return "—";
            if (secs == 0) return L.T("从不");
            if (secs < 60) return secs + L.T(" 秒");
            int m = secs / 60;
            if (m < 60) return m + L.T(" 分钟");
            int h = m / 60;
            if (m % 60 == 0) return h + L.T(" 小时");
            return h + L.T(" 小时 ") + (m % 60) + L.T(" 分钟");
        }
    }

    // 不画键盘焦点虚线框的按钮（焦点提示对这套界面反而干扰）
    internal sealed class PlainButton : Button
    {
        protected override bool ShowFocusCues { get { return false; } }
    }

    internal sealed class PowerForm : Form
    {
        private Label _sub;
        private Label _status;
        private readonly Button[][] _rows;
        private static readonly int[] SleepSlots = new int[] { 0, 300, 600, 1800, 3600, 7200 };
        private static readonly int[] MonitorSlots = new int[] { 0, 60, 300, 600, 1800, 3600 };
        private static readonly int[] LockSlots = new int[] { 0, 60, 300, 600, 1800, 3600 };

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

        public PowerForm()
        {
            Text = L.T("电源设置");
            ClientSize = new Size(640, 380);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.White;
            Font = AppFont(9f, FontStyle.Regular);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;

            Label title = new Label();
            title.Text = L.T("电源设置");
            title.Font = AppFont(14f, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(26, 26, 26);
            title.AutoSize = true;
            title.Location = new Point(20, 14);
            Controls.Add(title);

            _sub = new Label();
            _sub.Font = AppFont(8.5f, FontStyle.Regular);
            _sub.ForeColor = Color.FromArgb(112, 112, 112);
            _sub.AutoSize = true;
            _sub.Location = new Point(22, 46);
            Controls.Add(_sub);

            _rows = new Button[3][];
            _rows[0] = BuildRow(0, L.T("休眠"), SleepSlots, PowerSettings.SetSleep);
            _rows[1] = BuildRow(1, L.T("关闭屏幕"), MonitorSlots, PowerSettings.SetMonitor);
            _rows[2] = BuildRow(2, L.T("锁屏"), LockSlots, PowerSettings.SetLock);

            Label hint = new Label();
            hint.Font = AppFont(8f, FontStyle.Regular);
            hint.ForeColor = Color.FromArgb(120, 120, 120);
            hint.Location = new Point(22, 236);
            hint.Size = new Size(596, 54);
            hint.Text = L.T("休眠：系统进入睡眠，整机低功耗；\r\n关闭屏幕：显示器断电，系统继续运行；\r\n锁屏：闲置后锁定并要求重新登录（安全屏保 + 机器闲置上限）。");
            Controls.Add(hint);

            _status = new Label();
            _status.Font = AppFont(8f, FontStyle.Regular);
            _status.ForeColor = Color.FromArgb(112, 112, 112);
            _status.AutoEllipsis = true;
            _status.Location = new Point(22, 346);
            _status.Size = new Size(596, 18);
            Controls.Add(_status);

            Button lockNow = new PlainButton();
            lockNow.Text = L.T("立即锁屏");
            lockNow.Location = new Point(396, 300);
            lockNow.Size = new Size(100, 30);
            lockNow.Click += delegate
            {
                OpResult r = PowerSettings.LockNow();
                _status.Text = r.Message;
            };
            Controls.Add(lockNow);

            Button close = new PlainButton();
            close.Text = L.T("关闭");
            close.Location = new Point(510, 300);
            close.Size = new Size(110, 30);
            close.Click += delegate { Close(); };
            Controls.Add(close);

            AcceptButton = close;
            RefreshState();
        }

        private Button[] BuildRow(int index, string label, int[] slots, Func<int, OpResult> apply)
        {
            int top = 86 + index * 48;

            Label l = new Label();
            l.Text = label;
            l.Font = AppFont(9f, FontStyle.Regular);
            l.AutoSize = false;
            l.Size = new Size(80, 26);
            l.TextAlign = ContentAlignment.MiddleLeft;
            l.Location = new Point(22, top + 1);
            Controls.Add(l);

            Button[] btns = new Button[slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                Button b = new PlainButton();
                b.Text = PowerSettings.FormatSecs(slots[i]);
                b.Size = new Size(84, 28);
                b.Location = new Point(104 + i * 88, top);
                int secs = slots[i];
                b.Click += delegate
                {
                    Cursor = Cursors.WaitCursor;
                    OpResult r = apply(secs);
                    Cursor = Cursors.Default;
                    _status.Text = r.Message;
                    if (!r.Ok) MessageBox.Show(this, r.Message, L.T("电源设置"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    RefreshState();
                };
                Controls.Add(b);
                btns[i] = b;
            }
            return btns;
        }

        private void RefreshState()
        {
            int sleep = PowerSettings.SleepSecs;
            int monitor = PowerSettings.MonitorSecs;
            int lockSecs = PowerSettings.LockSecs;
            _sub.Text = L.F("当前：休眠 {0} · 关闭屏幕 {1} · 锁屏 {2}",
                PowerSettings.FormatSecs(sleep), PowerSettings.FormatSecs(monitor),
                lockSecs > 0 ? PowerSettings.FormatSecs(lockSecs) : L.T("从不"));

            Highlight(_rows[0], SleepSlots, sleep);
            Highlight(_rows[1], MonitorSlots, monitor);
            Highlight(_rows[2], LockSlots, lockSecs);
            if (_status.Text.Length == 0)
                _status.Text = L.T("选择挡位后立即生效（交流 / 电池同时设置）。");
        }

        private void Highlight(Button[] btns, int[] slots, int current)
        {
            for (int i = 0; i < btns.Length && i < slots.Length; i++)
            {
                bool on = slots[i] == current;
                btns[i].Font = AppFont(9f, on ? FontStyle.Bold : FontStyle.Regular);
                btns[i].ForeColor = on ? Color.FromArgb(0, 90, 168) : Color.FromArgb(40, 40, 40);
            }
        }
    }
}
