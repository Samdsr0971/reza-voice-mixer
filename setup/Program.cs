using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace RezaMixerSetup
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SetupForm());
        }
    }

    internal sealed class SetupForm : Form
    {
        private static readonly Color Bg = Color.FromArgb(18, 18, 20);
        private static readonly Color Card = Color.FromArgb(30, 30, 34);
        private static readonly Color Gold = Color.FromArgb(212, 175, 55);
        private static readonly Color TextMain = Color.FromArgb(240, 235, 220);
        private static readonly Color TextDim = Color.FromArgb(170, 165, 150);
        private static readonly Color Green = Color.FromArgb(90, 200, 120);

        private bool fa; // false = English (default), true = Persian
        private bool driverInstalledNow;
        private bool finished;

        private Label title, subtitle, stepCable, stepMixer, stepShortcut, status, credit;
        private Button installBtn, langBtn, donateBtn, launchBtn, restartBtn, closeBtn;

        public SetupForm()
        {
            Text = "Reza Voice Mixer Setup";
            try { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            ClientSize = new Size(560, 470);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Bg;
            Font = new Font("Segoe UI", 10f);

            title = MakeLabel("REZA MIXER", 26f, Gold, true, 24, 18, 400, 42);
            subtitle = MakeLabel("", 10f, TextDim, false, 26, 62, 500, 22);

            var card = new Panel { Location = new Point(24, 96), Size = new Size(512, 128), BackColor = Card };
            Controls.Add(card);
            stepCable = MakeLabel("", 11f, TextMain, false, 18, 14, 480, 26, card);
            stepMixer = MakeLabel("", 11f, TextMain, false, 18, 50, 480, 26, card);
            stepShortcut = MakeLabel("", 11f, TextMain, false, 18, 86, 480, 26, card);

            status = MakeLabel("", 10f, TextDim, false, 26, 234, 508, 64);

            installBtn = MakeButton("", 24, 306, 250, 48, true);
            installBtn.Click += async (s, e) => await InstallAsync();

            launchBtn = MakeButton("", 286, 306, 250, 48, false);
            launchBtn.Enabled = false;
            launchBtn.Click += (s, e) => LaunchMixer();

            restartBtn = MakeButton("", 24, 364, 250, 40, false);
            restartBtn.Visible = false;
            restartBtn.Click += (s, e) =>
                Process.Start(new ProcessStartInfo("shutdown", "/r /t 5") { UseShellExecute = false });

            closeBtn = MakeButton("", 286, 364, 250, 40, false);
            closeBtn.Click += (s, e) => Close();

            langBtn = MakeButton("فارسی", 446, 18, 90, 34, false);
            langBtn.Click += (s, e) => { fa = !fa; ApplyTexts(); };

            donateBtn = MakeButton("", 24, 416, 250, 36, false);
            donateBtn.Click += (s, e) => OpenUrl("https://vb-audio.com/Cable/");

            credit = MakeLabel("", 9f, TextDim, false, 286, 424, 250, 20);
            credit.TextAlign = ContentAlignment.MiddleRight;

            ApplyTexts();
        }

        private Label MakeLabel(string text, float size, Color color, bool bold,
            int x, int y, int w, int h, Control parent = null)
        {
            var l = new Label
            {
                Text = text,
                Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = color,
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = Color.Transparent
            };
            (parent ?? this).Controls.Add(l);
            return l;
        }

        private Button MakeButton(string text, int x, int y, int w, int h, bool gold)
        {
            var b = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                BackColor = gold ? Gold : Card,
                ForeColor = gold ? Color.Black : Gold,
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderColor = Gold;
            b.FlatAppearance.BorderSize = 1;
            Controls.Add(b);
            return b;
        }

        private string T(string en, string faText) => fa ? faText : en;

        private void ApplyTexts()
        {
            RightToLeft = fa ? RightToLeft.Yes : RightToLeft.No;
            langBtn.Text = fa ? "English" : "فارسی";
            subtitle.Text = T("One file installs everything: the mixer + VB-CABLE driver.",
                              "یک فایل همه‌چیز را نصب می‌کند: میکسر + درایور VB-CABLE.");
            SetStep(stepCable, StepState(stepCable),
                T("VB-CABLE virtual audio driver", "درایور صدای مجازی VB-CABLE"));
            SetStep(stepMixer, StepState(stepMixer),
                T("Reza Voice Mixer app", "برنامه Reza Voice Mixer"));
            SetStep(stepShortcut, StepState(stepShortcut),
                T("Desktop + Start Menu shortcuts", "میانبر روی دسکتاپ و منوی استارت"));
            installBtn.Text = finished
                ? T("Installed ✓", "نصب شد ✓")
                : T("INSTALL", "نصب کن");
            launchBtn.Text = T("Launch Reza Mixer", "اجرای Reza Mixer");
            restartBtn.Text = T("Restart now", "الان ری‌استارت کن");
            closeBtn.Text = driverInstalledNow && finished
                ? T("Restart later (close)", "بعداً ری‌استارت می‌کنم (بستن)")
                : T("Close", "بستن");
            donateBtn.Text = T("VB-CABLE by VB-Audio — donate", "VB-CABLE از VB-Audio — حمایت مالی");
            credit.Text = T("by Samdsr0971", "ساخته Samdsr0971");
            if (status.Text.Length == 0)
                status.Text = T(
                    "VB-CABLE is donationware by VB-Audio (www.vb-cable.com), included here as-is. " +
                    "Press INSTALL and approve the Windows admin prompt.",
                    "‏VB-CABLE نرم‌افزار حمایتی (donationware) از VB-Audio است (www.vb-cable.com) و اینجا بدون تغییر آمده. " +
                    "دکمه نصب را بزن و اجازه ادمین ویندوز را تأیید کن.");
        }

        // 0 = pending, 1 = working, 2 = done, 3 = skipped/failed note
        private int StepState(Label l) => l.Tag is int i ? i : 0;

        private void SetStep(Label l, int state, string text = null)
        {
            l.Tag = state;
            string mark = state == 2 ? "✓ " : state == 1 ? "… " : "○ ";
            string body = text ?? (l.Text.Length > 2 ? l.Text.Substring(2) : l.Text);
            l.Text = mark + body;
            l.ForeColor = state == 2 ? Green : TextMain;
        }

        private void SetStatus(string en, string faText) => status.Text = T(en, faText);

        private async Task InstallAsync()
        {
            installBtn.Enabled = false;
            try
            {
                // 1) VB-CABLE driver
                SetStep(stepCable, 1);
                if (CablePresent())
                {
                    SetStep(stepCable, 2);
                    SetStatus("VB-CABLE is already installed — skipping the driver step.",
                              "‏VB-CABLE از قبل نصب است؛ مرحله درایور رد شد.");
                }
                else
                {
                    SetStatus("Extracting the official VB-CABLE package… In the VB-Audio window, click \"Install Driver\".",
                              "در حال باز کردن پکیج رسمی VB-CABLE… در پنجره VB-Audio روی «Install Driver» کلیک کن.");
                    await Task.Run(() => InstallDriver());
                    driverInstalledNow = true;
                    SetStep(stepCable, 2);
                    SetStatus("Driver installed. A Windows restart is needed to finish it — you can restart after setup.",
                              "درایور نصب شد. برای کامل شدنش ری‌استارت ویندوز لازم است؛ بعد از نصب می‌توانی ری‌استارت کنی.");
                }

                // 2) Mixer app
                SetStep(stepMixer, 1);
                string exePath = await Task.Run(() => InstallMixer());
                SetStep(stepMixer, 2);

                // 3) Shortcuts
                SetStep(stepShortcut, 1);
                await Task.Run(() => CreateShortcuts(exePath));
                SetStep(stepShortcut, 2);

                finished = true;
                launchBtn.Enabled = true;
                restartBtn.Visible = driverInstalledNow;
                SetStatus(driverInstalledNow
                        ? "Done! Restart Windows once, then open Reza Mixer and press START. In Discord set Input Device = CABLE Output."
                        : "Done! Open Reza Mixer, press START, and in Discord set Input Device = CABLE Output.",
                    driverInstalledNow
                        ? "تمام شد! یک بار ویندوز را ری‌استارت کن، بعد Reza Mixer را باز کن و START را بزن. در دیسکورد ورودی را روی CABLE Output بگذار."
                        : "تمام شد! Reza Mixer را باز کن، START را بزن و در دیسکورد ورودی را روی CABLE Output بگذار.");
                ApplyTexts();
            }
            catch (Exception ex)
            {
                SetStatus("Something failed: " + ex.Message +
                          "  You can also get VB-CABLE from the official site with the button below.",
                          "یک مرحله ناموفق بود: " + ex.Message +
                          "  ‏VB-CABLE را می‌توانی از سایت رسمی هم بگیری (دکمه پایین).");
                installBtn.Enabled = true;
            }
        }

        private static bool CablePresent()
        {
            return EndpointExists("Render", "CABLE Input") &&
                   EndpointExists("Capture", "CABLE Output");
        }

        private static bool EndpointExists(string kind, string friendlyName)
        {
            try
            {
                using (var root = Registry.LocalMachine.OpenSubKey(
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\" + kind))
                {
                    if (root == null) return false;
                    foreach (string id in root.GetSubKeyNames())
                    {
                        using (var dev = root.OpenSubKey(id))
                        using (var props = dev?.OpenSubKey("Properties"))
                        {
                            if (props == null) continue;
                            object state = dev.GetValue("DeviceState");
                            if (state is int s && s != 1) continue; // 1 = active
                            string name = props.GetValue("{a45c254e-df1c-4efd-8020-67d146a850e0},2") as string;
                            if (name != null &&
                                name.IndexOf(friendlyName, StringComparison.OrdinalIgnoreCase) >= 0)
                                return true;
                        }
                    }
                }
            }
            catch { /* treat as not present; driver setup will sort it out */ }
            return false;
        }

        private static void InstallDriver()
        {
            string dir = Path.Combine(Path.GetTempPath(), "RezaMixerSetup", "VBCABLE");
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);

            string zipPath = Path.Combine(dir, "VBCABLE_Driver_Pack45.zip");
            ExtractResource("VBCABLE_Driver_Pack45.zip", zipPath);
            ZipFile.ExtractToDirectory(zipPath, dir);

            string setup = Path.Combine(dir, "VBCABLE_Setup_x64.exe");
            if (!File.Exists(setup))
                throw new FileNotFoundException("VBCABLE_Setup_x64.exe not found in the official package.");

            // We already run as administrator (manifest), so the driver
            // setup inherits elevation.
            var psi = new ProcessStartInfo(setup)
            {
                UseShellExecute = true,
                WorkingDirectory = dir
            };
            using (var p = Process.Start(psi))
            {
                if (p == null) throw new InvalidOperationException("Could not start the VB-CABLE setup.");
                p.WaitForExit();
            }
        }

        private static string InstallDir =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                         "RezaVoiceMixer");

        private static string InstallMixer()
        {
            Directory.CreateDirectory(InstallDir);
            string exePath = Path.Combine(InstallDir, "RezaVoiceMixer.exe");
            ExtractResource("RezaVoiceMixer.exe", exePath);
            return exePath;
        }

        private static void ExtractResource(string logicalName, string targetPath)
        {
            var asm = Assembly.GetExecutingAssembly();
            using (var src = asm.GetManifestResourceStream(logicalName))
            {
                if (src == null)
                    throw new InvalidOperationException("Embedded file missing: " + logicalName);
                using (var dst = new FileStream(targetPath, FileMode.Create, FileAccess.Write))
                    src.CopyTo(dst);
            }
        }

        private static void CreateShortcuts(string exePath)
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string startMenu = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs");
            MakeShortcut(Path.Combine(desktop, "Reza Voice Mixer.lnk"), exePath);
            MakeShortcut(Path.Combine(startMenu, "Reza Voice Mixer.lnk"), exePath);
        }

        private static void MakeShortcut(string linkPath, string targetPath)
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            dynamic shell = Activator.CreateInstance(shellType);
            dynamic link = shell.CreateShortcut(linkPath);
            link.TargetPath = targetPath;
            link.WorkingDirectory = Path.GetDirectoryName(targetPath);
            link.Description = "Reza Voice Mixer — by Samdsr0971";
            link.Save();
        }

        private void LaunchMixer()
        {
            string exePath = Path.Combine(InstallDir, "RezaVoiceMixer.exe");
            if (File.Exists(exePath))
                Process.Start(new ProcessStartInfo(exePath) { UseShellExecute = true });
        }

        private static void OpenUrl(string url) =>
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
    }
}
