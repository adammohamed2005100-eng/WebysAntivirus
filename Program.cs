using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal static class WebysAntivirus
{
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AllocConsole();

    [STAThread]
    private static void Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--run")
        {
            RunElevatedAction(args);
            return;
        }

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new CareForm());
    }

    private static void RunElevatedAction(string[] args)
    {
        AllocConsole();
        Console.Title = "Weby's Antivirus - Repair in progress";
        Console.WriteLine("Weby's Antivirus");
        Console.WriteLine("This window shows the repair selected by the computer owner.");
        Console.WriteLine();

        string executable = null;
        string arguments = null;
        string label = "Selected repair";
        string action = args.Length > 1 ? args[1] : "";

        if (action == "defender")
        {
            executable = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "WindowsPowerShell\\v1.0\\powershell.exe");
            arguments = "-NoProfile -Command \"Start-MpScan -ScanType QuickScan\"";
            label = "Microsoft Defender quick scan";
        }
        else if (action == "drive-check" && args.Length > 2 && IsDriveLetter(args[2]))
        {
            executable = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "chkdsk.exe");
            arguments = args[2] + ":";
            label = "Read-only drive check for " + args[2] + ":";
        }
        else if (action == "drive-repair" && args.Length > 2 && IsDriveLetter(args[2]))
        {
            executable = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "chkdsk.exe");
            arguments = args[2] + ": /f";
            label = "File system repair for " + args[2] + ":";
        }
        else if (action == "sfc")
        {
            executable = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "sfc.exe");
            arguments = "/scannow";
            label = "Windows system file repair";
        }
        else if (action == "dism")
        {
            executable = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "dism.exe");
            arguments = "/Online /Cleanup-Image /RestoreHealth";
            label = "Windows image repair";
        }

        if (executable == null)
        {
            Console.WriteLine("The requested action was not recognized. No changes were made.");
            Console.WriteLine("Press Enter to close.");
            Console.ReadLine();
            return;
        }

        Console.WriteLine("Action: " + label);
        Console.WriteLine("Command: " + Path.GetFileName(executable) + " " + arguments);
        Console.WriteLine("Keep this window open until the operation finishes.");
        Console.WriteLine();

        try
        {
            ProcessStartInfo start = new ProcessStartInfo();
            start.FileName = executable;
            start.Arguments = arguments;
            start.UseShellExecute = false;
            Process process = Process.Start(start);
            process.WaitForExit();
            Console.WriteLine();
            Console.WriteLine("Finished with exit code " + process.ExitCode + ".");
        }
        catch (Exception ex)
        {
            Console.WriteLine("Could not complete the action: " + ex.Message);
        }

        Console.WriteLine("Press Enter to close this window.");
        Console.ReadLine();
    }

    private static bool IsDriveLetter(string value)
    {
        return value != null && value.Length == 1 && Char.IsLetter(value[0]);
    }

    private sealed class CareForm : Form
    {
        private ComboBox drivePicker;
        private TextBox status;

        public CareForm()
        {
            Text = "Weby's Antivirus";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(720, 600);
            MinimumSize = new Size(650, 630);
            BackColor = Color.FromArgb(246, 248, 251);
            Font = new Font("Segoe UI", 10F);

            Label brand = new Label();
            brand.Text = "WEBY'S ANTIVIRUS";
            brand.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            brand.ForeColor = Color.FromArgb(24, 91, 125);
            brand.Location = new Point(28, 22);
            brand.AutoSize = true;
            Controls.Add(brand);

            Label title = new Label();
            title.Text = "Computer Care";
            title.Font = new Font("Segoe UI Semibold", 23F, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(28, 39, 51);
            title.Location = new Point(26, 48);
            title.AutoSize = true;
            Controls.Add(title);

            Label intro = new Label();
            intro.Text = "Run a trusted scan or choose a Windows repair. You stay in control.";
            intro.ForeColor = Color.FromArgb(76, 88, 101);
            intro.Location = new Point(30, 98);
            intro.Size = new Size(650, 28);
            Controls.Add(intro);

            Label driveLabel = new Label();
            driveLabel.Text = "Drive for disk check or repair:";
            driveLabel.Location = new Point(30, 142);
            driveLabel.AutoSize = true;
            Controls.Add(driveLabel);

            drivePicker = new ComboBox();
            drivePicker.DropDownStyle = ComboBoxStyle.DropDownList;
            drivePicker.Location = new Point(240, 138);
            drivePicker.Width = 180;
            RefreshDrives();
            Controls.Add(drivePicker);

            AddAction("Microsoft Defender quick scan", "Uses Microsoft Defender. It may quarantine detected threats according to Windows security settings.", 182, delegate { ConfirmAndLaunch("defender", null, "Start a Microsoft Defender quick scan? Defender may quarantine threats using the current Windows security settings."); });
            AddAction("Check selected drive (read-only)", "Checks the selected drive for file system errors without requesting a repair.", 254, delegate { ConfirmAndLaunch("drive-check", SelectedDrive(), "Check drive " + SelectedDrive() + ": in read-only mode? No repairs will be requested."); });
            AddAction("Repair selected drive", "May change file system data. Windows may ask to schedule the repair for the next restart.", 326, delegate { ConfirmAndLaunch("drive-repair", SelectedDrive(), "Repair the file system on drive " + SelectedDrive() + ":? This can change disk data. Back up important files first. Windows may ask to schedule the repair for restart."); });
            AddAction("Repair Windows system files", "Runs System File Checker to find and repair protected Windows files.", 398, delegate { ConfirmAndLaunch("sfc", null, "Run System File Checker to repair protected Windows files? This changes Windows system files and requires administrator approval."); });
            AddAction("Repair Windows image", "Runs Microsoft's DISM repair command. It may use Windows Update and can take a while.", 470, delegate { ConfirmAndLaunch("dism", null, "Run the Windows image repair? This changes Windows system components, may use Windows Update, and requires administrator approval."); });

            status = new TextBox();
            status.Multiline = true;
            status.ReadOnly = true;
            status.BorderStyle = BorderStyle.None;
            status.BackColor = BackColor;
            status.ForeColor = Color.FromArgb(76, 88, 101);
            status.Location = new Point(440, 140);
            status.Size = new Size(240, 70);
            status.Text = "Repairs start only after you confirm. Windows will show its administrator approval prompt for changes that need it.";
            Controls.Add(status);

            Label footer = new Label();
            footer.Text = "Weby's Antivirus  •  Powered by Webys Websites  •  Local tools only";
            footer.ForeColor = Color.FromArgb(98, 108, 119);
            footer.Location = new Point(30, 566);
            footer.AutoSize = true;
            Controls.Add(footer);
        }

        private void AddAction(string title, string description, int top, Action action)
        {
            Button button = new Button();
            button.Text = title;
            button.TextAlign = ContentAlignment.MiddleLeft;
            button.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            button.ForeColor = Color.FromArgb(28, 39, 51);
            button.BackColor = Color.White;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderColor = Color.FromArgb(216, 224, 231);
            button.Location = new Point(30, top);
            button.Size = new Size(390, 34);
            button.Click += delegate { action(); };
            Controls.Add(button);

            Label detail = new Label();
            detail.Text = description;
            detail.Location = new Point(42, top + 35);
            detail.Size = new Size(390, 31);
            detail.Font = new Font("Segoe UI", 8.5F);
            detail.ForeColor = Color.FromArgb(76, 88, 101);
            Controls.Add(detail);
        }

        private void RefreshDrives()
        {
            drivePicker.Items.Clear();
            foreach (DriveInfo drive in DriveInfo.GetDrives())
            {
                try
                {
                    if (drive.IsReady && drive.Name.Length >= 2)
                        drivePicker.Items.Add(Char.ToUpperInvariant(drive.Name[0]).ToString());
                }
                catch { }
            }
            if (drivePicker.Items.Count > 0) drivePicker.SelectedIndex = 0;
        }

        private string SelectedDrive()
        {
            return drivePicker.SelectedItem == null ? "C" : drivePicker.SelectedItem.ToString();
        }

        private void ConfirmAndLaunch(string action, string drive, string question)
        {
            if ((action == "drive-check" || action == "drive-repair") && drivePicker.SelectedItem == null)
            {
                MessageBox.Show(this, "No ready drive is available. Connect a drive and reopen the app.", "No drive selected", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            DialogResult answer = MessageBox.Show(this, question, "Confirm computer repair", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes) return;

            try
            {
                ProcessStartInfo start = new ProcessStartInfo();
                start.FileName = Application.ExecutablePath;
                start.Arguments = "--run " + action + (drive == null ? "" : " " + drive);
                start.UseShellExecute = true;
                start.Verb = "runas";
                Process.Start(start);
                status.Text = "Windows opened a separate repair window. Follow its progress and keep the window open until it finishes.";
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                if (ex.NativeErrorCode == 1223)
                    status.Text = "Administrator approval was declined. No repair was started.";
                else
                    status.Text = "Windows could not start that repair. No change was made by this app.";
            }
            catch (Exception)
            {
                status.Text = "Windows could not start that repair. No change was made by this app.";
            }
        }
    }
}
