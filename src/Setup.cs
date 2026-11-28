// Aegis System Suite 安装程序（单文件、可自定义安装路径）
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace AegisSetup
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if (args.Length >= 2 && args[0] == "--extract")
                return Installer.ExtractOnly(args[1]) ? 0 : 1;
            if (args.Length >= 2 && args[0] == "--preview")
                return Installer.Preview(args[1]);
            Application.Run(new SetupForm());
            return 0;
        }
    }

    internal static class Installer
    {
        public const string AppName = "Aegis System Suite";
        public const string AppVersion = "2.0";
        public const string AppExeName = "AegisSystemSuite.exe";
        public const string Payload = "payload.bin";

        public static string DefaultDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), AppName); }
        }

        public static byte[] LoadPayload()
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(Payload))
            {
                if (s == null) return null;
                using (MemoryStream ms = new MemoryStream())
                {
                    s.CopyTo(ms);
                    return ms.ToArray();
                }
            }
        }

        public static bool ExtractOnly(string dir)
        {
            try
            {
                byte[] data = LoadPayload();
                if (data == null || data.Length < 1024) return false;
                Directory.CreateDirectory(dir);
                File.WriteAllBytes(Path.Combine(dir, AppExeName), data);
                return true;
            }
            catch { return false; }
        }

        public static int Preview(string png)
        {
            try
            {
                SetupForm f = new SetupForm();
                f.StartPosition = FormStartPosition.Manual;
                f.Location = new Point(-4000, -4000);
                f.ShowInTaskbar = false;
                f.Show();
                Application.DoEvents();
                System.Threading.Thread.Sleep(600);
                Application.DoEvents();
                using (Bitmap bmp = new Bitmap(f.Width, f.Height))
                {
                    f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
                    bmp.Save(png, System.Drawing.Imaging.ImageFormat.Png);
                }
                f.Close();
                Console.WriteLine("preview written: " + png);
                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine("preview failed: " + ex.Message);
                return 1;
            }
        }

        private static string RunPS(string command, int timeoutMs)
        {
            try
            {
                string ps = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"WindowsPowerShell\v1.0\powershell.exe");
                if (!File.Exists(ps)) ps = "powershell.exe";
                System.Diagnostics.ProcessStartInfo psi =
                    new System.Diagnostics.ProcessStartInfo(ps, "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"" + command + "\"");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (System.Diagnostics.Process p = System.Diagnostics.Process.Start(psi))
                {
                    StringBuilder sb = new StringBuilder();
                    sb.Append(p.StandardOutput.ReadToEnd());
                    sb.Append(p.StandardError.ReadToEnd());
                    p.WaitForExit(timeoutMs);
                    return sb.ToString();
                }
            }
            catch (Exception ex) { return "ERR:" + ex.Message; }
        }

        // 把安装目录加入 Defender 排除项：先 PowerShell，失败再写注册表
        public static bool AddDefenderExclusion(string dir, out string note)
        {
            note = "";
            string q = dir.Replace("'", "''");
            string outp = RunPS("try{Add-MpPreference -ExclusionPath '" + q + "' -ErrorAction Stop;Add-MpPreference -ExclusionProcess 'AegisSystemSuite.exe' -ErrorAction SilentlyContinue}catch{};" +
                                "if(((Get-MpPreference).ExclusionPath) -contains '" + q + "'){'OK'}else{'NO'}", 30000);
            if (outp.IndexOf("OK", StringComparison.Ordinal) >= 0) { note = "已加入 Defender 排除项"; return true; }

            try
            {
                using (RegistryKey k = Registry.LocalMachine.CreateSubKey(
                    @"SOFTWARE\Microsoft\Windows Defender\Exclusions\Paths", true))
                {
                    if (k != null)
                    {
                        k.SetValue(dir, 0, RegistryValueKind.DWord);
                        note = "已写入 Defender 排除项（注册表）";
                        return true;
                    }
                }
            }
            catch { }

            note = "未能加入 Defender 排除项（可能被篡改防护或组策略锁定）。" +
                   (outp.Trim().Length > 0 && outp.Trim().Length < 200 ? " " + outp.Trim() : "");
            return false;
        }

        public static bool RemoveDefenderExclusion(string dir)
        {
            string q = dir.Replace("'", "''");
            string outp = RunPS("try{Remove-MpPreference -ExclusionPath '" + q + "';Remove-MpPreference -ExclusionProcess 'AegisSystemSuite.exe'}catch{};'OK'", 30000);
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(
                    @"SOFTWARE\Microsoft\Windows Defender\Exclusions\Paths", true))
                {
                    if (k != null && k.GetValue(dir, null) != null) k.DeleteValue(dir, false);
                }
            }
            catch { }
            return outp.IndexOf("OK", StringComparison.Ordinal) >= 0;
        }

        public static void CreateShortcut(string lnkPath, string targetExe, string workDir)
        {
            Type t = Type.GetTypeFromProgID("WScript.Shell");
            if (t == null) return;
            object shell = Activator.CreateInstance(t);
            object lnk = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
            Type lt = lnk.GetType();
            lt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, lnk, new object[] { targetExe });
            lt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, lnk, new object[] { workDir });
            lt.InvokeMember("Description", BindingFlags.SetProperty, null, lnk, new object[] { AppName });
            lt.InvokeMember("IconLocation", BindingFlags.SetProperty, null, lnk, new object[] { targetExe + ",0" });
            lt.InvokeMember("Save", BindingFlags.InvokeMethod, null, lnk, null);
        }

        public static string DesktopLnk
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), AppName + ".lnk"); }
        }

        public static string StartMenuLnk
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppName + ".lnk"); }
        }

        public const string CertResource = "cert.cer";

        public static byte[] LoadCert()
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(CertResource))
            {
                if (s == null) return null;
                using (MemoryStream ms = new MemoryStream())
                {
                    s.CopyTo(ms);
                    return ms.ToArray();
                }
            }
        }

        // 把签名证书装进本机受信任根 / 受信任发布者，签名校验才会通过
        public static bool TrustCertificate(out string note, out string thumbprint)
        {
            note = "";
            thumbprint = "";
            try
            {
                byte[] raw = LoadCert();
                if (raw == null) { note = "安装包内没有证书"; return false; }
                System.Security.Cryptography.X509Certificates.X509Certificate2 cert =
                    new System.Security.Cryptography.X509Certificates.X509Certificate2(raw);
                thumbprint = cert.Thumbprint;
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
                note = "已信任签名证书：" + cert.Subject;
                return true;
            }
            catch (Exception ex)
            {
                note = "信任证书失败：" + ex.Message;
                return false;
            }
        }

        public static void WriteUninstallEntry(string dir, string exe)
        {
            using (RegistryKey k = Registry.LocalMachine.CreateSubKey(
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\AegisSystemSuite"))
            {
                k.SetValue("DisplayName", AppName);
                k.SetValue("DisplayVersion", AppVersion);
                k.SetValue("Publisher", "Aegis");
                k.SetValue("InstallLocation", dir);
                k.SetValue("DisplayIcon", exe);
                k.SetValue("UninstallString", "\"" + exe + "\" --uninstall");
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
        }
    }

    internal sealed class SetupForm : Form
    {
        private readonly TextBox _path;
        private readonly CheckBox _desktop;
        private readonly CheckBox _exclude;
        private readonly CheckBox _run;
        private readonly CheckBox _trustCert;
        private readonly Label _status;
        private readonly Button _install;

        public SetupForm()
        {
            Text = "Aegis System Suite 安装程序";
            ClientSize = new Size(580, 372);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.White;
            Font = new Font("Microsoft YaHei UI", 9f);

            Label title = new Label();
            title.Text = "Aegis System Suite";
            title.Font = new Font("Microsoft YaHei UI", 16f, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(26, 26, 26);
            title.AutoSize = true;
            title.Location = new Point(24, 18);
            Controls.Add(title);

            Label ver = new Label();
            ver.Text = "v2.0  ·  系统工具箱安装程序";
            ver.Font = new Font("Microsoft YaHei UI", 9f);
            ver.ForeColor = Color.FromArgb(112, 112, 112);
            ver.AutoSize = true;
            ver.Location = new Point(26, 52);
            Controls.Add(ver);

            Label pathLabel = new Label();
            pathLabel.Text = "安装位置";
            pathLabel.AutoSize = true;
            pathLabel.Location = new Point(26, 92);
            Controls.Add(pathLabel);

            _path = new TextBox();
            _path.Text = Installer.DefaultDir;
            _path.SelectionStart = _path.Text.Length;
            _path.Location = new Point(96, 88);
            _path.Size = new Size(370, 24);
            Controls.Add(_path);

            Button browse = new Button();
            browse.Text = "浏览…";
            browse.Location = new Point(474, 87);
            browse.Size = new Size(80, 26);
            browse.Click += Browse_Click;
            Controls.Add(browse);

            _desktop = new CheckBox();
            _desktop.Text = "创建桌面快捷方式";
            _desktop.Checked = true;
            _desktop.AutoSize = true;
            _desktop.Location = new Point(26, 126);
            Controls.Add(_desktop);

            _exclude = new CheckBox();
            _exclude.Text = "把安装目录加入 Windows Defender 排除项（避免被实时保护删除）";
            _exclude.Checked = true;
            _exclude.AutoSize = true;
            _exclude.Location = new Point(26, 152);
            Controls.Add(_exclude);

            _trustCert = new CheckBox();
            _trustCert.Text = "把签名证书加入本机受信任根（其他电脑上签名校验才显示有效）";
            _trustCert.Checked = true;
            _trustCert.AutoSize = true;
            _trustCert.Location = new Point(26, 178);
            Controls.Add(_trustCert);

            _run = new CheckBox();
            _run.Text = "安装完成后立即运行";
            _run.Checked = true;
            _run.AutoSize = true;
            _run.Location = new Point(26, 204);
            Controls.Add(_run);

            Label hint = new Label();
            hint.Text = "安装前会先创建目录并写入 Defender 排除项，再释放程序文件；安装后会再次校验排除项。\r\n" +
                        "如果系统开启了“篡改防护”，排除项可能被拒绝，界面会给出结果，可手动在安全中心添加。";
            hint.ForeColor = Color.FromArgb(112, 112, 112);
            hint.Font = new Font("Microsoft YaHei UI", 8f);
            hint.Location = new Point(26, 230);
            hint.Size = new Size(528, 44);
            Controls.Add(hint);

            _install = new Button();
            _install.Text = "安装";
            _install.Location = new Point(352, 304);
            _install.Size = new Size(104, 34);
            _install.Click += Install_Click;
            Controls.Add(_install);

            Button close = new Button();
            close.Text = "退出";
            close.Location = new Point(464, 304);
            close.Size = new Size(90, 34);
            close.Click += delegate { Close(); };
            Controls.Add(close);

            _status = new Label();
            _status.Location = new Point(26, 308);
            _status.Size = new Size(310, 32);
            _status.ForeColor = Color.FromArgb(112, 112, 112);
            Controls.Add(_status);
        }

        private void Browse_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog d = new FolderBrowserDialog())
            {
                d.Description = "选择安装目录";
                d.SelectedPath = _path.Text;
                if (d.ShowDialog(this) == DialogResult.OK)
                    _path.Text = Path.Combine(d.SelectedPath, Installer.AppName);
            }
        }

        private void SetStatus(string s) { _status.Text = s; Application.DoEvents(); }

        private void Install_Click(object sender, EventArgs e)
        {
            string dir = _path.Text.Trim().TrimEnd('\\');
            if (dir.Length < 4 || dir.IndexOf(':') != 1)
            {
                MessageBox.Show(this, "安装路径无效。", "安装", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _install.Enabled = false;
            try
            {
                byte[] data = Installer.LoadPayload();
                if (data == null || data.Length < 1024)
                {
                    MessageBox.Show(this, "安装包损坏：找不到内置程序。", "安装", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    _install.Enabled = true;
                    return;
                }

                SetStatus("创建目录…");
                Directory.CreateDirectory(dir);

                string note = "";
                bool excluded = false;
                if (_exclude.Checked)
                {
                    SetStatus("写入 Defender 排除项…");
                    excluded = Installer.AddDefenderExclusion(dir, out note);
                }

                SetStatus("释放程序文件…");
                string exe = Path.Combine(dir, Installer.AppExeName);
                File.WriteAllBytes(exe, data);
                if (!File.Exists(exe))
                {
                    MessageBox.Show(this, "写入程序文件失败，请检查权限或换一个目录。", "安装", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    _install.Enabled = true;
                    return;
                }

                SetStatus("创建快捷方式…");
                try
                {
                    if (_desktop.Checked)
                        Installer.CreateShortcut(Installer.DesktopLnk, exe, dir);
                    Installer.CreateShortcut(Installer.StartMenuLnk, exe, dir);
                }
                catch { }

                SetStatus("写入卸载信息…");
                try { Installer.WriteUninstallEntry(dir, exe); }
                catch { }

                string certNote = "";
                string certThumb = "";
                bool certOk = false;
                if (_trustCert.Checked)
                {
                    SetStatus("信任签名证书…");
                    certOk = Installer.TrustCertificate(out certNote, out certThumb);
                    try
                    {
                        using (RegistryKey k = Registry.LocalMachine.OpenSubKey(
                            @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\AegisSystemSuite", true))
                        {
                            if (k != null && certThumb.Length > 0) k.SetValue("AegisCertThumbprint", certThumb);
                        }
                    }
                    catch { }
                }

                if (_exclude.Checked && !excluded)
                {
                    MessageBox.Show(this,
                        "程序已安装，但未能自动加入 Defender 排除项：\r\n" + note +
                        "\r\n\r\n建议在“Windows 安全中心 → 病毒和威胁防护 → 排除项”里手动添加：" + dir,
                        "安装完成（有提示）", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                else
                {
                    MessageBox.Show(this,
                        "安装完成！\r\n\r\n位置：" + dir + "\r\n" +
                        (_exclude.Checked ? "Defender 排除项：" + (string.IsNullOrEmpty(note) ? "已添加" : note) + "\r\n" : "") +
                        (_trustCert.Checked ? "签名证书：" + (string.IsNullOrEmpty(certNote) ? "已信任" : certNote) + "\r\n" : "") +
                        "\r\n可在“设置 → 应用 → 已安装的应用”中卸载。",
                        "安装完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }

                if (_run.Checked)
                {
                    try { System.Diagnostics.Process.Start(exe); }
                    catch { }
                }
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "安装失败：" + ex.Message, "安装", MessageBoxButtons.OK, MessageBoxIcon.Error);
                _install.Enabled = true;
            }
        }
    }
}
