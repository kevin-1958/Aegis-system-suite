// 已安装软件扫描与展示（软件管理板块的“检查已安装软件”）
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace WinTool
{
    internal sealed class AppItem
    {
        public string Name;
        public string InstallPath;
        public string UserData;
        public string Processes;
        public int Category;   // 0=系统自带 1=系统软件 2=第三方
    }

    internal static class AppScanner
    {
        private static readonly string[] SysKeywords = new string[]
        {
            "driver", "驱动", "intel", "nvidia", "amd", "realtek", "qualcomm", "broadcom",
            "chipset", "graphics", "audio", "bluetooth", "wifi", "wireless", "lan", "ethernet",
            "java", "jdk", "jre", "runtime", "redistributable", "visual c++", ".net", "directx",
            "sql server", "mysql", "postgres", "mongodb", "redis", "oracle", "sqlite",
            "python", "node.js", "git", "cuda", "vulkan", "framework", "sdk", "toolkit",
            "调音", "声卡", "网卡", "显卡", "固件", "bios", "uefi"
        };

        public static List<AppItem> Collect()
        {
            List<AppItem> list = new List<AppItem>();
            Dictionary<string, string> procs = ProcessMap();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            try
            {
                using (RegistryKey hklm64 = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                using (RegistryKey hklm32 = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32))
                using (RegistryKey hkcu = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Default))
                {
                    string sub = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";
                    ReadKey(hklm64, sub, list, procs, seen);
                    ReadKey(hklm32, sub, list, procs, seen);
                    ReadKey(hkcu, sub, list, procs, seen);
                }
            }
            catch { }

            list.Sort(delegate(AppItem a, AppItem b)
            {
                int c = a.Category.CompareTo(b.Category);
                if (c != 0) return c;
                return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
            });
            return list;
        }

        private static void ReadKey(RegistryKey hive, string path, List<AppItem> list,
            Dictionary<string, string> procs, HashSet<string> seen)
        {
            try
            {
                using (RegistryKey k = hive.OpenSubKey(path))
                {
                    if (k == null) return;
                    foreach (string sub in k.GetSubKeyNames())
                    {
                        using (RegistryKey e = k.OpenSubKey(sub))
                        {
                            if (e == null) continue;
                            string name = (e.GetValue("DisplayName") as string ?? "").Trim();
                            if (name.Length == 0) continue;
                            if (!string.IsNullOrEmpty(e.GetValue("ParentKeyName") as string)) continue;

                            string rt = (e.GetValue("ReleaseType") as string ?? "").Trim();
                            if (rt.Equals("Security Update", StringComparison.OrdinalIgnoreCase) ||
                                rt.Equals("Update", StringComparison.OrdinalIgnoreCase) ||
                                rt.Equals("Hotfix", StringComparison.OrdinalIgnoreCase) ||
                                rt.Equals("ServicePack", StringComparison.OrdinalIgnoreCase)) continue;
                            if (name.StartsWith("Update for ", StringComparison.OrdinalIgnoreCase)) continue;
                            if (name.StartsWith("Security Update", StringComparison.OrdinalIgnoreCase)) continue;
                            if (name.StartsWith("KB") && name.Length <= 12) continue;

                            int sysComp = 0;
                            object sc = e.GetValue("SystemComponent");
                            if (sc is int) sysComp = (int)sc;

                            string publisher = (e.GetValue("Publisher") as string ?? "").Trim();
                            string loc = (e.GetValue("InstallLocation") as string ?? "").Trim().Trim('"');
                            string icon = (e.GetValue("DisplayIcon") as string ?? "").Trim();
                            string uninst = (e.GetValue("UninstallString") as string ?? "").Trim();

                            string dir = loc;
                            if (dir.Length == 0) dir = DirFromIcon(icon);
                            if (dir.Length == 0) dir = DirFromCommand(uninst);
                            dir = CleanDir(dir);

                            string key = name.ToLowerInvariant() + "|" + dir.ToLowerInvariant();
                            if (!seen.Add(key)) continue;

                            AppItem it = new AppItem();
                            it.Name = name;
                            it.InstallPath = dir.Length > 0 ? dir : "—";
                            it.UserData = GuessUserData(name, publisher);
                            it.Processes = RelatedProcesses(dir, procs);
                            it.Category = Classify(name, publisher, sysComp);
                            list.Add(it);
                        }
                    }
                }
            }
            catch { }
        }

        private static string CleanDir(string dir)
        {
            if (string.IsNullOrEmpty(dir)) return "";
            string d = dir.Trim().Trim('"');
            try
            {
                string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
                if (d.StartsWith(win, StringComparison.OrdinalIgnoreCase) &&
                    (d.Length == win.Length || d[win.Length] == '\\'))
                    return "";
            }
            catch { }
            return d;
        }

        private static string DirFromIcon(string icon)
        {
            if (string.IsNullOrEmpty(icon)) return "";
            string p = icon;
            int comma = p.LastIndexOf(',');
            if (comma > 2 && p.Length - comma <= 4) p = p.Substring(0, comma);
            p = p.Trim().Trim('"');
            try
            {
                p = Environment.ExpandEnvironmentVariables(p);
                if (File.Exists(p)) return Path.GetDirectoryName(p);
                if (Directory.Exists(p)) return p;
            }
            catch { }
            return "";
        }

        private static string DirFromCommand(string cmd)
        {
            if (string.IsNullOrEmpty(cmd)) return "";
            string p = cmd.Trim();
            try
            {
                if (p.StartsWith("\""))
                {
                    int q = p.IndexOf('"', 1);
                    if (q > 1) p = p.Substring(1, q - 1);
                }
                else
                {
                    int sp = p.IndexOf(' ');
                    if (sp > 0) p = p.Substring(0, sp);
                }
                p = Environment.ExpandEnvironmentVariables(p);
                if (File.Exists(p)) return Path.GetDirectoryName(p);
                if (Directory.Exists(p)) return p;
            }
            catch { }
            return "";
        }

        private static string GuessUserData(string name, string publisher)
        {
            try
            {
                string[] bases = new string[]
                {
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData)
                };
                List<string> cands = new List<string>();
                if (!string.IsNullOrEmpty(publisher)) cands.Add(publisher);
                cands.Add(name);
                int sp = name.IndexOf(' ');
                if (sp > 2) cands.Add(name.Substring(0, sp));

                foreach (string b in bases)
                {
                    if (string.IsNullOrEmpty(b)) continue;
                    foreach (string c in cands)
                    {
                        string n = c.Trim();
                        if (n.Length < 2 || n.Length > 60) continue;
                        try
                        {
                            string p = Path.Combine(b, n);
                            if (Directory.Exists(p)) return p;
                        }
                        catch { }
                    }
                }
            }
            catch { }
            return "—";
        }

        private static string RelatedProcesses(string dir, Dictionary<string, string> procs)
        {
            if (string.IsNullOrEmpty(dir)) return "—";
            List<string> hits = new List<string>();
            foreach (KeyValuePair<string, string> kv in procs)
            {
                if (kv.Key.StartsWith(dir, StringComparison.OrdinalIgnoreCase))
                {
                    if (!hits.Contains(kv.Value)) hits.Add(kv.Value);
                    if (hits.Count >= 4) break;
                }
            }
            return hits.Count == 0 ? "—" : string.Join(", ", hits.ToArray());
        }

        private static Dictionary<string, string> ProcessMap()
        {
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Process[] ps = null;
            try { ps = Process.GetProcesses(); }
            catch { return map; }
            foreach (Process p in ps)
            {
                try
                {
                    string f = p.MainModule.FileName;
                    if (!string.IsNullOrEmpty(f)) map[f] = p.ProcessName + ".exe";
                }
                catch { }
                finally
                {
                    try { p.Dispose(); } catch { }
                }
            }
            return map;
        }

        private static int Classify(string name, string publisher, int sysComp)
        {
            string n = name.ToLowerInvariant();
            string p = (publisher ?? "").ToLowerInvariant();

            // 运行时 / 数据库 / Java 这类先判为“系统软件”，即使带 SystemComponent 标记
            foreach (string k in SysKeywords)
            {
                if (n.IndexOf(k, StringComparison.Ordinal) >= 0 || p.IndexOf(k, StringComparison.Ordinal) >= 0)
                    return 1;
            }
            if (sysComp == 1) return 0;
            if (n.StartsWith("windows ") || n.StartsWith("microsoft windows")) return 0;
            if (n.StartsWith("microsoft edge") || n.StartsWith("microsoft visual c++ 2") && false) return 0;

            foreach (string k in SysKeywords)
            {
                if (n.IndexOf(k, StringComparison.Ordinal) >= 0 || p.IndexOf(k, StringComparison.Ordinal) >= 0)
                    return 1;
            }

            if (n.StartsWith("microsoft edge")) return 0;
            return 2;
        }
    }

    internal sealed class InstalledAppsForm : Form
    {
        private DataGridView _grid;
        private TextBox _search;
        private Label _status;
        private Label _sub;
        private Button _bAll;
        private Button _bBuiltin;
        private Button _bSystem;
        private Button _bThird;

        private List<AppItem> _items = new List<AppItem>();
        private int _filter = -1;
        private bool _loading;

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

        public InstalledAppsForm()
        {
            Text = L.T("已安装软件");
            ClientSize = new Size(1000, 660);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.White;
            Font = AppFont(9f, FontStyle.Regular);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = true;

            Label title = new Label();
            title.Text = L.T("已安装软件");
            title.Font = AppFont(14f, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(26, 26, 26);
            title.AutoSize = true;
            title.Location = new Point(20, 14);
            Controls.Add(title);

            _sub = new Label();
            _sub.Text = L.T("正在扫描…");
            _sub.Font = AppFont(8.5f, FontStyle.Regular);
            _sub.ForeColor = Color.FromArgb(112, 112, 112);
            _sub.AutoSize = true;
            _sub.Location = new Point(22, 46);
            Controls.Add(_sub);

            Label sl = new Label();
            sl.Text = L.T("搜索");
            sl.Font = AppFont(8.5f, FontStyle.Regular);
            sl.ForeColor = Color.FromArgb(90, 90, 90);
            sl.AutoSize = true;
            sl.Location = new Point(22, 80);
            Controls.Add(sl);

            _search = new TextBox();
            _search.Location = new Point(62, 76);
            _search.Size = new Size(240, 24);
            _search.TextChanged += delegate { Rebuild(); };
            Controls.Add(_search);

            _bAll = MakeFilter(L.T("全部"), 330, delegate { SetFilter(-1); });
            _bBuiltin = MakeFilter(L.T("系统自带"), 420, delegate { SetFilter(0); });
            _bSystem = MakeFilter(L.T("系统软件"), 520, delegate { SetFilter(1); });
            _bThird = MakeFilter(L.T("第三方"), 620, delegate { SetFilter(2); });
            Controls.Add(_bAll);
            Controls.Add(_bBuiltin);
            Controls.Add(_bSystem);
            Controls.Add(_bThird);

            _grid = new DataGridView();
            _grid.Location = new Point(20, 110);
            _grid.Size = new Size(960, 460);
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.ReadOnly = true;
            _grid.RowHeadersVisible = false;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.MultiSelect = false;
            _grid.BackgroundColor = Color.White;
            _grid.BorderStyle = BorderStyle.FixedSingle;
            _grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            _grid.GridColor = Color.FromArgb(238, 238, 238);
            _grid.EnableHeadersVisualStyles = false;
            _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(247, 248, 250);
            _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(70, 70, 70);
            _grid.ColumnHeadersDefaultCellStyle.Font = AppFont(8.5f, FontStyle.Bold);
            _grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(247, 248, 250);
            _grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.FromArgb(70, 70, 70);
            _grid.ColumnHeadersHeight = 30;
            _grid.DefaultCellStyle.Font = AppFont(8.5f, FontStyle.Regular);
            _grid.DefaultCellStyle.ForeColor = Color.FromArgb(40, 40, 40);
            _grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(224, 238, 250);
            _grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(20, 20, 20);
            _grid.RowTemplate.Height = 24;
            _grid.CellDoubleClick += Grid_DoubleClick;
            Controls.Add(_grid);

            AddCol(L.T("分类"), 76);
            AddCol(L.T("软件名"), 232);
            AddCol(L.T("软件包地址"), 294);
            AddCol(L.T("用户存储地址"), 232);
            AddCol(L.T("相关进程"), 126);

            _status = new Label();
            _status.Text = L.T("正在扫描已安装软件…");
            _status.Font = AppFont(8f, FontStyle.Regular);
            _status.ForeColor = Color.FromArgb(112, 112, 112);
            _status.AutoEllipsis = true;
            _status.Location = new Point(22, 590);
            _status.Size = new Size(660, 20);
            Controls.Add(_status);

            Button refresh = new Button();
            refresh.Text = L.T("刷新");
            refresh.Location = new Point(740, 584);
            refresh.Size = new Size(100, 32);
            refresh.Click += delegate { LoadApps(); };
            Controls.Add(refresh);

            Button close = new Button();
            close.Text = L.T("关闭");
            close.Location = new Point(870, 584);
            close.Size = new Size(110, 32);
            close.Click += delegate { Close(); };
            Controls.Add(close);
        }

        private Button MakeFilter(string text, int x, EventHandler onClick)
        {
            Button b = new Button();
            b.Text = text;
            b.Location = new Point(x, 74);
            b.Size = new Size(88, 28);
            b.FlatStyle = FlatStyle.System;
            b.Click += onClick;
            return b;
        }

        private void AddCol(string name, int width)
        {
            DataGridViewTextBoxColumn c = new DataGridViewTextBoxColumn();
            c.HeaderText = name;
            c.Width = width;
            c.SortMode = DataGridViewColumnSortMode.NotSortable;
            c.Resizable = DataGridViewTriState.False;
            _grid.Columns.Add(c);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            LoadApps();
        }

        private void LoadApps()
        {
            if (_loading) return;
            _loading = true;
            _status.Text = L.T("正在扫描已安装软件…");
            Task<List<AppItem>> t = Task.Run(new Func<List<AppItem>>(AppScanner.Collect));
            t.ContinueWith(delegate(Task<List<AppItem>> task)
            {
                List<AppItem> res;
                try { res = task.Exception == null ? task.Result : new List<AppItem>(); }
                catch { res = new List<AppItem>(); }
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        _items = res;
                        _loading = false;
                        Rebuild();
                    });
                }
                catch { }
            });
        }

        private void SetFilter(int f)
        {
            _filter = f;
            _bAll.Enabled = true;
            Rebuild();
        }

        private void Rebuild()
        {
            if (_grid == null) return;
            _grid.SuspendLayout();
            _grid.Rows.Clear();

            int a = 0, b = 0, c = 0;
            foreach (AppItem it in _items)
            {
                if (it.Category == 0) a++;
                else if (it.Category == 1) b++;
                else c++;
            }

            string q = _search.Text.Trim();
            int shown = 0;
            foreach (AppItem it in _items)
            {
                if (_filter >= 0 && it.Category != _filter) continue;
                if (q.Length > 0 && it.Name.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) < 0) continue;
                int idx = _grid.Rows.Add(CatName(it.Category), it.Name, it.InstallPath, it.UserData, it.Processes);
                DataGridViewRow row = _grid.Rows[idx];
                row.DefaultCellStyle.BackColor = CatBack(it.Category);
                shown++;
            }

            _grid.ResumeLayout();
            _sub.Text = L.F("共 {0} 项 · 系统自带 {1} · 系统软件 {2} · 第三方 {3}", _items.Count, a, b, c);
            _status.Text = L.F("当前显示 {0} 项 · 双击一行可打开安装目录", shown);
        }

        private static string CatName(int c)
        {
            if (c == 0) return L.T("系统自带");
            if (c == 1) return L.T("系统软件");
            return L.T("第三方");
        }

        private static Color CatBack(int c)
        {
            if (c == 0) return Color.FromArgb(248, 249, 251);
            if (c == 1) return Color.FromArgb(240, 246, 253);
            return Color.White;
        }

        private void Grid_DoubleClick(object sender, EventArgs e)
        {
            try
            {
                if (_grid.SelectedRows.Count == 0) return;
                object v = _grid.SelectedRows[0].Cells[2].Value;
                string p = v == null ? "" : Convert.ToString(v);
                if (p.Length > 0 && p != "—" && Directory.Exists(p))
                    Process.Start("explorer.exe", "\"" + p + "\"");
            }
            catch { }
        }
    }
}
