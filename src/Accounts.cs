// 本机账户管理：查看 / 新增 / 删除 / 改密码 / 启用禁用 / 切换用户
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WinTool
{
    internal sealed class LocalUser
    {
        public string Name = "";
        public string FullName = "";
        public bool Enabled;
        public bool PasswordRequired;
        public DateTime? PwdLastSet;
        public DateTime? LastLogon;
        public string Description = "";
        public bool Admin;
    }

    // 用 netapi32 直接改密码 / 建账户，避免密码出现在进程命令行里
    internal static class NetApi
    {
        [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
        private static extern int NetUserAdd(string servername, int level, IntPtr buf, out int parmErr);

        [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
        private static extern int NetUserSetInfo(string servername, string username, int level, IntPtr buf, out int parmErr);

        [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
        private static extern int NetUserDel(string servername, string username);

        [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
        private static extern int NetLocalGroupAddMembers(string servername, string groupname, int level, IntPtr buf, int totalentries);

        private const int UserPrivUser = 1;
        private const int UfScript = 0x0001;
        private const int UfAccountDisable = 0x0002;

        public static string ErrorText(int code)
        {
            switch (code)
            {
                case 0: return "OK";
                case 5: return L.T("权限不足，需要管理员权限");
                case 2221: return L.T("找不到该账户");
                case 2224: return L.T("账户已存在");
                case 2245: return L.T("密码不符合系统策略（长度 / 复杂度）");
                case 2246: return L.T("密码过长");
                case 1326: return L.T("用户名或密码不正确");
                case 1355: return L.T("找不到管理员组");
                default: return L.T("操作失败，错误码 ") + code;
            }
        }

        public static int SetPassword(string name, string pwd)
        {
            IntPtr pwdPtr = Marshal.StringToHGlobalUni(pwd);
            IntPtr buf = Marshal.AllocHGlobal(IntPtr.Size);
            try
            {
                Marshal.WriteIntPtr(buf, 0, pwdPtr);
                int pe;
                return NetUserSetInfo(null, name, 1003, buf, out pe);
            }
            finally
            {
                Marshal.FreeHGlobal(buf);
                Marshal.FreeHGlobal(pwdPtr);
            }
        }

        public static int SetEnabled(string name, bool enabled)
        {
            IntPtr buf = Marshal.AllocHGlobal(4);
            try
            {
                Marshal.WriteInt32(buf, 0, enabled ? 0 : UfAccountDisable);
                int pe;
                return NetUserSetInfo(null, name, 1008, buf, out pe);
            }
            finally
            {
                Marshal.FreeHGlobal(buf);
            }
        }

        public static int AddUser(string name, string pwd)
        {
            IntPtr namePtr = Marshal.StringToHGlobalUni(name);
            IntPtr pwdPtr = Marshal.StringToHGlobalUni(pwd ?? "");
            IntPtr buf = Marshal.AllocHGlobal(56);
            try
            {
                for (int i = 0; i < 56; i++) Marshal.WriteByte(buf, i, 0);
                Marshal.WriteIntPtr(buf, 0, namePtr);
                Marshal.WriteIntPtr(buf, 8, pwdPtr);
                Marshal.WriteInt32(buf, 16, 0);
                Marshal.WriteInt32(buf, 20, UserPrivUser);
                Marshal.WriteIntPtr(buf, 24, IntPtr.Zero);
                Marshal.WriteIntPtr(buf, 32, IntPtr.Zero);
                Marshal.WriteInt32(buf, 40, UfScript);
                Marshal.WriteIntPtr(buf, 48, IntPtr.Zero);
                int pe;
                return NetUserAdd(null, 1, buf, out pe);
            }
            finally
            {
                Marshal.FreeHGlobal(buf);
                Marshal.FreeHGlobal(namePtr);
                Marshal.FreeHGlobal(pwdPtr);
            }
        }

        public static int AddToAdministrators(string name)
        {
            IntPtr nm = Marshal.StringToHGlobalUni(name);
            IntPtr buf = Marshal.AllocHGlobal(IntPtr.Size);
            try
            {
                Marshal.WriteIntPtr(buf, 0, nm);
                return NetLocalGroupAddMembers(null, "Administrators", 3, buf, 1);
            }
            finally
            {
                Marshal.FreeHGlobal(buf);
                Marshal.FreeHGlobal(nm);
            }
        }

        public static int DeleteUser(string name)
        {
            return NetUserDel(null, name);
        }
    }

    internal static class Accounts
    {
        public static string CurrentName
        {
            get { try { return Environment.UserName; } catch { return ""; } }
        }

        private const string ListScript =
            "[Console]::OutputEncoding=[Text.Encoding]::UTF8;" +
            "$ErrorActionPreference='SilentlyContinue';" +
            "$admins=@();try{$admins=@(Get-LocalGroup -SID 'S-1-5-32-544'|Get-LocalGroupMember|ForEach-Object{($_.Name -split '\\\\')[-1]})}catch{};" +
            "try{$us=@(Get-LocalUser)}catch{$us=@()};" +
            "foreach($u in $us){$pl='';if($u.PasswordLastSet){$pl=$u.PasswordLastSet.ToString('yyyy-MM-dd HH:mm')};" +
            "$ll='';if($u.LastLogon){$ll=$u.LastLogon.ToString('yyyy-MM-dd HH:mm')};" +
            "$isA=0;if($admins -contains $u.Name){$isA=1};" +
            "'U|'+$u.Name+'|'+$u.FullName+'|'+$u.Enabled+'|'+$u.PasswordRequired+'|'+$pl+'|'+$ll+'|'+$u.Description+'|'+$isA}";

        public static List<LocalUser> List()
        {
            List<LocalUser> list = new List<LocalUser>();
            try
            {
                int ec;
                string outp = Cmd.Run(Cmd.PowerShell,
                    "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"" + ListScript + "\"",
                    30000, out ec, true);
                foreach (string raw in outp.Split('\n'))
                {
                    string line = raw.Trim();
                    if (!line.StartsWith("U|")) continue;
                    string[] p = line.Split('|');
                    if (p.Length < 9) continue;
                    LocalUser u = new LocalUser();
                    u.Name = p[1].Trim();
                    u.FullName = p[2].Trim();
                    u.Enabled = p[3].Trim().Equals("True", StringComparison.OrdinalIgnoreCase);
                    u.PasswordRequired = p[4].Trim().Equals("True", StringComparison.OrdinalIgnoreCase);
                    u.PwdLastSet = ParseDate(p[5].Trim());
                    u.LastLogon = ParseDate(p[6].Trim());
                    u.Description = p[7].Trim();
                    u.Admin = p[8].Trim() == "1";
                    if (u.Name.Length > 0) list.Add(u);
                }
            }
            catch { }
            list.Sort(delegate(LocalUser a, LocalUser b)
            {
                return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
            });
            return list;
        }

        private static DateTime? ParseDate(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            DateTime d;
            if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) return d;
            return null;
        }

        private static OpResult RunNet(string args)
        {
            int ec;
            string outp = Cmd.Run(Cmd.SystemTool("net.exe"), args, 20000, out ec, true);
            string text = (outp ?? "").Trim();
            if (ec == 0) return OpResult.Success(text);
            return OpResult.Fail(text.Length > 0 ? text : L.T("命令执行失败（退出码 ") + ec + "）");
        }

        public static OpResult AddUser(string name, string password, bool admin)
        {
            if (string.IsNullOrEmpty(name)) return OpResult.Fail(L.T("用户名不能为空"));
            int rc = NetApi.AddUser(name, password);
            if (rc != 0) return OpResult.Fail(NetApi.ErrorText(rc));
            if (!admin) return OpResult.Success(L.T("已创建标准账户：") + name);
            int rc2 = NetApi.AddToAdministrators(name);
            if (rc2 != 0) return OpResult.Fail(L.T("账户已创建，但加入管理员组失败：") + NetApi.ErrorText(rc2));
            return OpResult.Success(L.T("已创建管理员账户：") + name);
        }

        public static OpResult DeleteUser(string name)
        {
            if (string.Equals(name, CurrentName, StringComparison.OrdinalIgnoreCase))
                return OpResult.Fail(L.T("不能删除当前正在使用的账户"));
            int rc = NetApi.DeleteUser(name);
            return rc == 0 ? OpResult.Success(L.T("已删除账户：") + name) : OpResult.Fail(NetApi.ErrorText(rc));
        }

        public static OpResult SetPassword(string name, string password)
        {
            if (string.IsNullOrEmpty(password)) return OpResult.Fail(L.T("密码不能为空"));
            int rc = NetApi.SetPassword(name, password);
            return rc == 0 ? OpResult.Success(L.T("密码已更新：") + name) : OpResult.Fail(NetApi.ErrorText(rc));
        }

        public static OpResult SetEnabled(string name, bool enabled)
        {
            if (!enabled && string.Equals(name, CurrentName, StringComparison.OrdinalIgnoreCase))
                return OpResult.Fail(L.T("不能禁用当前正在使用的账户"));
            int rc = NetApi.SetEnabled(name, enabled);
            if (rc != 0) return OpResult.Fail(NetApi.ErrorText(rc));
            return OpResult.Success(L.T(enabled ? "账户已启用：" : "账户已禁用：") + name);
        }

        public static OpResult SwitchUser()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(Cmd.SystemTool("tsdiscon.exe"));
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                using (Process p = Process.Start(psi))
                {
                    p.WaitForExit(5000);
                }
                return OpResult.Success(L.T("已断开当前会话，请在登录界面选择要切换的账户"));
            }
            catch (Exception ex)
            {
                return OpResult.Fail(L.T("切换失败：") + ex.Message);
            }
        }
    }

    internal sealed class AccountsForm : Form
    {
        private DataGridView _grid;
        private Label _status;
        private Label _sub;
        private List<LocalUser> _users = new List<LocalUser>();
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

        public AccountsForm()
        {
            Text = L.T("账户管理");
            ClientSize = new Size(940, 560);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.White;
            Font = AppFont(9f, FontStyle.Regular);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;

            Label title = new Label();
            title.Text = L.T("账户管理");
            title.Font = AppFont(14f, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(26, 26, 26);
            title.AutoSize = true;
            title.Location = new Point(20, 14);
            Controls.Add(title);

            _sub = new Label();
            _sub.Text = L.F("当前登录：{0}", Accounts.CurrentName);
            _sub.Font = AppFont(8.5f, FontStyle.Regular);
            _sub.ForeColor = Color.FromArgb(112, 112, 112);
            _sub.AutoSize = true;
            _sub.Location = new Point(22, 46);
            Controls.Add(_sub);

            _grid = new DataGridView();
            _grid.Location = new Point(20, 74);
            _grid.Size = new Size(900, 380);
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
            Controls.Add(_grid);

            AddCol(L.T("用户名"), 140);
            AddCol(L.T("类型"), 90);
            AddCol(L.T("状态"), 80);
            AddCol(L.T("密码"), 170);
            AddCol(L.T("最后登录"), 140);
            AddCol(L.T("说明"), 280);

            int y = 470;
            AddButton(L.T("新增账户"), 20, y, 100, Add_Click);
            AddButton(L.T("修改密码"), 128, y, 100, Pwd_Click);
            AddButton(L.T("启用 / 禁用"), 236, y, 100, Toggle_Click);
            AddButton(L.T("删除账户"), 344, y, 100, Delete_Click);
            AddButton(L.T("切换用户"), 452, y, 100, Switch_Click);
            AddButton(L.T("刷新"), 640, y, 90, delegate { LoadUsers(); });
            AddButton(L.T("关闭"), 830, y, 90, delegate { Close(); });

            _status = new Label();
            _status.Font = AppFont(8f, FontStyle.Regular);
            _status.ForeColor = Color.FromArgb(112, 112, 112);
            _status.AutoEllipsis = true;
            _status.Location = new Point(22, 512);
            _status.Size = new Size(890, 20);
            _status.Text = L.T("正在读取账户…");
            Controls.Add(_status);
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

        private void AddButton(string text, int x, int y, int w, EventHandler onClick)
        {
            Button b = new Button();
            b.Text = text;
            b.Location = new Point(x, y);
            b.Size = new Size(w, 32);
            b.Click += onClick;
            Controls.Add(b);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            LoadUsers();
        }

        private void LoadUsers()
        {
            if (_loading) return;
            _loading = true;
            _status.Text = L.T("正在读取账户…");
            Task<List<LocalUser>> t = Task.Run(new Func<List<LocalUser>>(Accounts.List));
            t.ContinueWith(delegate(Task<List<LocalUser>> task)
            {
                List<LocalUser> res;
                try { res = task.Exception == null ? task.Result : new List<LocalUser>(); }
                catch { res = new List<LocalUser>(); }
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        _users = res;
                        _loading = false;
                        Rebuild();
                    });
                }
                catch { }
            });
        }

        private void Rebuild()
        {
            _grid.Rows.Clear();
            string cur = Accounts.CurrentName;
            int admins = 0;
            foreach (LocalUser u in _users) if (u.Admin) admins++;

            foreach (LocalUser u in _users)
            {
                string type = u.Admin ? L.T("管理员") : L.T("标准用户");
                string state = u.Enabled ? L.T("已启用") : L.T("已禁用");
                string pwd = !u.PwdLastSet.HasValue ? L.T("未设置密码")
                    : (u.PasswordRequired ? L.T("已设置 · ") + u.PwdLastSet.Value.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
                                          : L.T("已设置 · 免密码登录"));
                string last = u.LastLogon.HasValue ? u.LastLogon.Value.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) : L.T("从未登录");
                string desc = u.Description;
                if (string.Equals(u.Name, cur, StringComparison.OrdinalIgnoreCase))
                {
                    if (desc.Length > 0) desc = L.T("当前登录 · ") + desc;
                    else desc = L.T("当前登录");
                }
                int idx = _grid.Rows.Add(u.Name, type, state, pwd, last, desc);
                if (string.Equals(u.Name, cur, StringComparison.OrdinalIgnoreCase))
                    _grid.Rows[idx].DefaultCellStyle.BackColor = Color.FromArgb(232, 242, 252);
                else if (!u.Enabled)
                    _grid.Rows[idx].DefaultCellStyle.ForeColor = Color.FromArgb(150, 150, 150);
            }
            _sub.Text = L.F("当前登录：{0} · 共 {1} 个账户（管理员 {2}）", cur, _users.Count, admins);
            _status.Text = L.T("提示：删除/禁用账户、修改密码需要管理员权限；「切换用户」会退到登录界面。");
        }

        private LocalUser Selected()
        {
            if (_grid.SelectedRows.Count == 0) return null;
            string name = Convert.ToString(_grid.SelectedRows[0].Cells[0].Value);
            foreach (LocalUser u in _users)
                if (string.Equals(u.Name, name, StringComparison.OrdinalIgnoreCase)) return u;
            return null;
        }

        private void Add_Click(object sender, EventArgs e)
        {
            using (NewUserForm f = new NewUserForm())
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
                Cursor = Cursors.WaitCursor;
                OpResult r = Accounts.AddUser(f.UserName, f.Password, f.IsAdmin);
                Cursor = Cursors.Default;
                _status.Text = r.Message;
                if (r.Ok) LoadUsers();
                else MessageBox.Show(this, r.Message, L.T("新增账户"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void Pwd_Click(object sender, EventArgs e)
        {
            LocalUser u = Selected();
            if (u == null) { _status.Text = L.T("请先选中一个账户"); return; }
            using (PasswordForm f = new PasswordForm(u.Name))
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
                OpResult r = Accounts.SetPassword(u.Name, f.Password);
                _status.Text = r.Message;
                if (r.Ok) LoadUsers();
                else MessageBox.Show(this, r.Message, L.T("修改密码"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void Toggle_Click(object sender, EventArgs e)
        {
            LocalUser u = Selected();
            if (u == null) { _status.Text = L.T("请先选中一个账户"); return; }
            OpResult r = Accounts.SetEnabled(u.Name, !u.Enabled);
            _status.Text = r.Message;
            if (r.Ok) LoadUsers();
            else MessageBox.Show(this, r.Message, L.T("启用 / 禁用"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void Delete_Click(object sender, EventArgs e)
        {
            LocalUser u = Selected();
            if (u == null) { _status.Text = L.T("请先选中一个账户"); return; }
            if (u.Admin)
            {
                int admins = 0;
                foreach (LocalUser x in _users) if (x.Admin) admins++;
                if (admins <= 1)
                {
                    MessageBox.Show(this, L.T("这是最后一个管理员账户，删除后将无人能管理系统，已阻止。"),
                        L.T("删除账户"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            using (DeleteConfirmForm f = new DeleteConfirmForm(u.Name))
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
            }
            OpResult r = Accounts.DeleteUser(u.Name);
            _status.Text = r.Message;
            if (r.Ok) LoadUsers();
            else MessageBox.Show(this, r.Message, L.T("删除账户"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void Switch_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show(this, L.T("切换用户会断开当前会话并退到登录界面，未保存的工作可能丢失。继续？"),
                    L.T("切换用户"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            OpResult r = Accounts.SwitchUser();
            _status.Text = r.Message;
            if (!r.Ok) MessageBox.Show(this, r.Message, L.T("切换用户"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    internal sealed class DeleteConfirmForm : Form
    {
        private TextBox _box;
        private readonly string _name;

        public DeleteConfirmForm(string name)
        {
            _name = name;
            Text = L.T("删除账户");
            ClientSize = new Size(400, 190);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.White;
            Font = new Font("Microsoft YaHei UI", 9f);

            Label l1 = new Label();
            l1.Text = L.F("将永久删除账户「{0}」及其配置文件关联，操作不可撤销。", name);
            l1.Location = new Point(20, 18);
            l1.Size = new Size(360, 40);
            l1.ForeColor = Color.FromArgb(160, 40, 30);
            Controls.Add(l1);

            Label l2 = new Label();
            l2.Text = L.T("请输入用户名以确认：");
            l2.AutoSize = true;
            l2.Location = new Point(20, 66);
            Controls.Add(l2);

            _box = new TextBox();
            _box.Location = new Point(20, 90);
            _box.Size = new Size(360, 24);
            Controls.Add(_box);

            Button ok = new Button();
            ok.Text = L.T("删除");
            ok.Location = new Point(200, 136);
            ok.Size = new Size(80, 30);
            ok.Click += Ok_Click;
            Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = L.T("取消");
            cancel.Location = new Point(290, 136);
            cancel.Size = new Size(80, 30);
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(cancel);

            AcceptButton = ok;
            CancelButton = cancel;
            Shown += delegate { _box.Focus(); };
        }

        private void Ok_Click(object sender, EventArgs e)
        {
            if (!string.Equals(_box.Text.Trim(), _name, StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(this, L.T("用户名不匹配"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    internal sealed class NewUserForm : Form
    {
        private TextBox _name;
        private TextBox _pwd;
        private TextBox _pwd2;
        private CheckBox _admin;

        public string UserName { get { return _name.Text.Trim(); } }
        public string Password { get { return _pwd.Text; } }
        public bool IsAdmin { get { return _admin.Checked; } }

        public NewUserForm()
        {
            Text = L.T("新增账户");
            ClientSize = new Size(400, 250);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.White;
            Font = new Font("Microsoft YaHei UI", 9f);

            Label l1 = new Label(); l1.Text = L.T("用户名"); l1.AutoSize = true; l1.Location = new Point(24, 24); Controls.Add(l1);
            _name = new TextBox(); _name.Location = new Point(100, 20); _name.Size = new Size(260, 24); Controls.Add(_name);

            Label l2 = new Label(); l2.Text = L.T("密码"); l2.AutoSize = true; l2.Location = new Point(24, 64); Controls.Add(l2);
            _pwd = new TextBox(); _pwd.Location = new Point(100, 60); _pwd.Size = new Size(260, 24); _pwd.UseSystemPasswordChar = true; Controls.Add(_pwd);

            Label l3 = new Label(); l3.Text = L.T("确认密码"); l3.AutoSize = true; l3.Location = new Point(24, 104); Controls.Add(l3);
            _pwd2 = new TextBox(); _pwd2.Location = new Point(100, 100); _pwd2.Size = new Size(260, 24); _pwd2.UseSystemPasswordChar = true; Controls.Add(_pwd2);

            _admin = new CheckBox(); _admin.Text = L.T("加入管理员组"); _admin.AutoSize = true; _admin.Location = new Point(100, 136); Controls.Add(_admin);

            Button ok = new Button(); ok.Text = L.T("创建"); ok.Location = new Point(190, 190); ok.Size = new Size(80, 30);
            ok.Click += Ok_Click;
            Controls.Add(ok);
            Button cancel = new Button(); cancel.Text = L.T("取消"); cancel.Location = new Point(280, 190); cancel.Size = new Size(80, 30);
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(cancel);

            AcceptButton = ok;
            CancelButton = cancel;
        }

        private void Ok_Click(object sender, EventArgs e)
        {
            if (UserName.Length == 0)
            {
                MessageBox.Show(this, L.T("请输入用户名"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (Password != _pwd2.Text)
            {
                MessageBox.Show(this, L.T("两次输入的密码不一致"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    internal sealed class PasswordForm : Form
    {
        private TextBox _pwd;
        private TextBox _pwd2;

        public string Password { get { return _pwd.Text; } }

        public PasswordForm(string user)
        {
            Text = L.T("修改密码");
            ClientSize = new Size(400, 200);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.White;
            Font = new Font("Microsoft YaHei UI", 9f);

            Label l0 = new Label();
            l0.Text = L.F("账户：{0}", user);
            l0.AutoSize = true;
            l0.Location = new Point(24, 18);
            l0.ForeColor = Color.FromArgb(90, 90, 90);
            Controls.Add(l0);

            Label l1 = new Label(); l1.Text = L.T("新密码"); l1.AutoSize = true; l1.Location = new Point(24, 56); Controls.Add(l1);
            _pwd = new TextBox(); _pwd.Location = new Point(100, 52); _pwd.Size = new Size(260, 24); _pwd.UseSystemPasswordChar = true; Controls.Add(_pwd);

            Label l2 = new Label(); l2.Text = L.T("确认密码"); l2.AutoSize = true; l2.Location = new Point(24, 96); Controls.Add(l2);
            _pwd2 = new TextBox(); _pwd2.Location = new Point(100, 92); _pwd2.Size = new Size(260, 24); _pwd2.UseSystemPasswordChar = true; Controls.Add(_pwd2);

            Button ok = new Button(); ok.Text = L.T("确定"); ok.Location = new Point(190, 144); ok.Size = new Size(80, 30);
            ok.Click += Ok_Click;
            Controls.Add(ok);
            Button cancel = new Button(); cancel.Text = L.T("取消"); cancel.Location = new Point(280, 144); cancel.Size = new Size(80, 30);
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(cancel);

            AcceptButton = ok;
            CancelButton = cancel;
        }

        private void Ok_Click(object sender, EventArgs e)
        {
            if (Password.Length == 0)
            {
                MessageBox.Show(this, L.T("密码不能为空"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (Password != _pwd2.Text)
            {
                MessageBox.Show(this, L.T("两次输入的密码不一致"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
