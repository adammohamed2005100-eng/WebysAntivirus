// SPDX-License-Identifier: GPL-2.0-only
using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using WebysAntivirus;

internal static class WebysAntivirusApp
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new SecurityCenter());
    }

    private sealed class SecurityCenter : Form
    {
        private readonly Color dark = Color.FromArgb(19, 28, 43);
        private readonly Panel sidebar;
        private readonly Panel content;
        private Label themeButton;
        private readonly ScanEngine engine = new ScanEngine(AppContext.BaseDirectory);
        private readonly string preferencePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WebysAntivirus", "preferences.txt");
        private bool darkMode;
        private CancellationTokenSource scanCancellation;
        private ScanSummary lastScan;
        private string lastScanFolder = "No scan yet";
        private Label globalStatus;

        public SecurityCenter()
        {
            Text = "Weby's Antivirus | Security Center";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(950, 650);
            Size = new Size(1120, 760);
            Font = new Font("Segoe UI", 10F);
            darkMode = ReadPreference();

            sidebar = new Panel { Dock = DockStyle.Left, Width = 220, Padding = new Padding(18, 20, 14, 16) };
            content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(30, 25, 30, 20), AutoScroll = true };
            Controls.Add(content);
            Controls.Add(sidebar);
            BuildSidebar();
            ApplyTheme();
            ShowDashboard();
        }

        private void BuildSidebar()
        {
            Label brand = new Label { Text = "WEBY'S\nSECURITY", Font = new Font("Segoe UI", 18F, FontStyle.Bold), AutoSize = true, Location = new Point(18, 20) };
            sidebar.Controls.Add(brand);
            Label tagline = new Label { Text = "Computer care suite", Font = new Font("Segoe UI", 9F), AutoSize = true, Location = new Point(20, 76) };
            sidebar.Controls.Add(tagline);
            int y = 125;
            AddNav("Overview", ShowDashboard, ref y);
            AddNav("Scan", ShowScan, ref y);
            AddNav("Password Manager", ShowPasswordManager, ref y);
            AddNav("Reports", ShowReports, ref y);
            AddNav("Quarantine", ShowQuarantine, ref y);
            AddNav("Protection", ShowProtection, ref y);
            AddNav("Settings", ShowSettings, ref y);
            themeButton = new Label { Text = "◐  Switch appearance", AutoSize = false, Height = 38, Width = 185, Location = new Point(15, 535), Cursor = Cursors.Hand, TextAlign = ContentAlignment.MiddleLeft };
            themeButton.Click += delegate { darkMode = !darkMode; SavePreference(); ApplyTheme(); };
            sidebar.Controls.Add(themeButton);
            Label footer = new Label { Text = "CLAMAV SCANNER\nOn-demand • local scan", AutoSize = false, Height = 48, Width = 185, Location = new Point(17, 590), Font = new Font("Segoe UI", 8.5F) };
            sidebar.Controls.Add(footer);
        }

        private void AddNav(string label, Action open, ref int y)
        {
            Button button = new Button { Text = "   " + label, TextAlign = ContentAlignment.MiddleLeft, FlatStyle = FlatStyle.Flat, Size = new Size(185, 42), Location = new Point(10, y), Cursor = Cursors.Hand };
            button.FlatAppearance.BorderSize = 0;
            button.Click += delegate { open(); };
            sidebar.Controls.Add(button);
            y += 48;
        }

        private void ApplyTheme()
        {
            Color background = darkMode ? Color.FromArgb(24, 34, 50) : Color.FromArgb(245, 248, 251);
            Color foreground = darkMode ? Color.FromArgb(235, 241, 248) : Color.FromArgb(31, 43, 58);
            Color sidebarBack = darkMode ? dark : Color.White;
            BackColor = background;
            sidebar.BackColor = sidebarBack;
            content.BackColor = background;
            foreach (Control c in sidebar.Controls)
            {
                c.ForeColor = darkMode ? Color.FromArgb(229, 237, 246) : Color.FromArgb(35, 52, 70);
                if (c is Button b)
                {
                    b.BackColor = sidebarBack;
                    b.FlatAppearance.MouseOverBackColor = darkMode ? Color.FromArgb(39, 55, 76) : Color.FromArgb(233, 242, 248);
                }
            }
            themeButton.Text = darkMode ? "☀  Switch to light mode" : "◐  Switch to dark mode";
            if (globalStatus != null) globalStatus.ForeColor = darkMode ? Color.FromArgb(181, 197, 216) : Color.FromArgb(83, 99, 116);
            foreach (Control c in content.Controls) ThemeControl(c, foreground, background);
        }

        private void ThemeControl(Control control, Color foreground, Color background)
        {
            if (control.Tag as string == "card") control.BackColor = darkMode ? Color.FromArgb(34, 47, 66) : Color.White;
            else if (control is Label) control.BackColor = Color.Transparent;
            else if (control is TextBox || control is ListView || control is ProgressBar) { }
            else control.BackColor = background;
            if (!(control is Button)) control.ForeColor = foreground;
            foreach (Control child in control.Controls) ThemeControl(child, foreground, background);
        }

        private void ClearPage(string title, string subtitle)
        {
            content.Controls.Clear();
            Label heading = new Label { Text = title, Font = new Font("Segoe UI", 25F, FontStyle.Bold), AutoSize = true, Location = new Point(30, 20) };
            Label sub = new Label { Text = subtitle, Font = new Font("Segoe UI", 10F), AutoSize = true, Location = new Point(32, 66) };
            content.Controls.Add(heading);
            content.Controls.Add(sub);
            globalStatus = sub;
        }

        private Panel Card(string title, string body, int x, int y, int width, int height)
        {
            Panel panel = new Panel { Location = new Point(x, y), Size = new Size(width, height), Padding = new Padding(18), Tag = "card" };
            Label head = new Label { Text = title, Font = new Font("Segoe UI", 13F, FontStyle.Bold), AutoSize = true, Location = new Point(18, 15) };
            Label text = new Label { Text = body, AutoSize = false, Location = new Point(18, 47), Size = new Size(width - 36, height - 58), Font = new Font("Segoe UI", 9.5F) };
            panel.Controls.Add(head);
            panel.Controls.Add(text);
            content.Controls.Add(panel);
            return panel;
        }

        private Button ActionButton(string label, int x, int y, int width, Action action)
        {
            Button button = new Button { Text = label, Location = new Point(x, y), Size = new Size(width, 42), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
            button.Click += delegate { action(); };
            content.Controls.Add(button);
            return button;
        }

        private void ShowDashboard()
        {
            ClearPage("Security Center", "A simple local security workspace for Weby's Antivirus.");
            Card("Protection status", "Real-time monitoring is not included. Only folders you select are scanned.", 30, 110, 455, 135);
            string engineStatus = engine.HasSignatures
                ? "ClamAV engine bundled • signatures updated " + engine.SignaturesUpdatedAt.Value.ToLocalTime().ToString("g") + "\nSignatures come from ClamAV's official update service."
                : "ClamAV engine bundled • signatures not downloaded yet\nThe first update needs an internet connection.";
            Card("Detection engine", engineStatus, 510, 110, 455, 135);
            Card("Last scan", lastScan == null ? "No scan has been run yet." : lastScan.FilesScanned + " files scanned • " + lastScan.Findings.Count + " test detection(s) • " + lastScan.Duration.TotalSeconds.ToString("0.0") + " seconds\n" + lastScanFolder, 30, 270, 455, 125);
            Card("Your files stay on this PC", "The scanner reads selected folders locally. It does not upload file contents or launch Windows security commands.", 510, 270, 455, 125);
            ActionButton("Choose a folder to scan", 30, 430, 230, ChooseScanFolder);
            ActionButton("Open scan workspace", 275, 430, 210, ShowScan);
            ActionButton("Open Password Manager", 510, 430, 230, ShowPasswordManager);
            ApplyTheme();
        }

        private void ShowPasswordManager()
        {
            using (PasswordManagerForm form = new PasswordManagerForm(darkMode)) form.ShowDialog(this);
        }

        private void ShowScan()
        {
            ClearPage("Scan", "Choose a folder. Scanning is read-only and runs inside this app.");
            Card("Local ClamAV scanning", "The bundled ClamAV engine scans files on this PC. Only signature databases are downloaded; scanned files are not uploaded. The first scan needs internet access to fetch signatures.", 30, 105, 920, 100);
            Label folderLabel = new Label { Text = "Selected folder: none", Location = new Point(35, 230), AutoSize = true, Name = "folderLabel" };
            content.Controls.Add(folderLabel);
            ActionButton("Choose folder", 30, 260, 150, ChooseScanFolder);
            Button start = ActionButton("Start scan", 195, 260, 130, delegate { StartScan(folderLabel.Text.Replace("Selected folder: ", "")); });
            Button update = ActionButton("Update signatures", 340, 260, 160, UpdateSignatures);
            Button cancel = ActionButton("Cancel scan", 515, 260, 130, delegate { scanCancellation?.Cancel(); });
            cancel.Enabled = false;
            start.Name = "startScan";
            update.Name = "updateSignatures";
            cancel.Name = "cancelScan";
            ProgressBar progress = new ProgressBar { Location = new Point(30, 318), Size = new Size(920, 18), Name = "scanProgress", Style = ProgressBarStyle.Marquee, MarqueeAnimationSpeed = 25, Visible = false };
            content.Controls.Add(progress);
            Label state = new Label { Text = engine.HasSignatures ? "Ready • ClamAV signatures are available." : "Ready • Update signatures before the first scan.", Location = new Point(30, 345), Size = new Size(920, 23), Name = "scanState" };
            content.Controls.Add(state);
            ListView results = new ListView { Location = new Point(30, 380), Size = new Size(920, 230), View = View.Details, FullRowSelect = true, GridLines = true, Name = "scanResults" };
            results.Columns.Add("Detection", 360);
            results.Columns.Add("Severity", 120);
            results.Columns.Add("File", 420);
            content.Controls.Add(results);
            ApplyTheme();
        }

        private void ChooseScanFolder()
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog { Description = "Choose a folder to scan locally", ShowNewFolderButton = false })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                Label folder = FindInContent<Label>("folderLabel");
                if (folder != null) folder.Text = "Selected folder: " + dialog.SelectedPath;
                else
                {
                    ShowScan();
                    folder = FindInContent<Label>("folderLabel");
                    if (folder != null) folder.Text = "Selected folder: " + dialog.SelectedPath;
                }
            }
        }

        private async void StartScan(string folder)
        {
            if (String.IsNullOrWhiteSpace(folder) || folder == "none" || !Directory.Exists(folder))
            {
                MessageBox.Show(this, "Choose a folder that exists before starting a scan.", "Choose a folder", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            Button start = FindInContent<Button>("startScan");
            Button updateButton = FindInContent<Button>("updateSignatures");
            Button cancel = FindInContent<Button>("cancelScan");
            ProgressBar progress = FindInContent<ProgressBar>("scanProgress");
            Label state = FindInContent<Label>("scanState");
            ListView results = FindInContent<ListView>("scanResults");
            if (start == null || updateButton == null || cancel == null || progress == null || state == null || results == null) return;
            scanCancellation = new CancellationTokenSource();
            start.Enabled = false;
            updateButton.Enabled = false;
            cancel.Enabled = true;
            progress.Visible = true;
            results.Items.Clear();
            state.Text = "Scanning selected folder locally…";
            IProgress<string> scanProgressReporter = new Progress<string>(path => state.Text = path);
            try
            {
                lastScan = await engine.ScanDirectoryAsync(folder, scanProgressReporter, scanCancellation.Token);
                lastScanFolder = folder;
                foreach (ScanFinding finding in lastScan.Findings)
                {
                    ListViewItem item = new ListViewItem(finding.Detection);
                    item.SubItems.Add(finding.Severity);
                    item.SubItems.Add(finding.Path);
                    item.ToolTipText = "ClamAV signature: " + finding.Detection + "\nFiles are not changed automatically.";
                    results.Items.Add(item);
                }
                state.Text = "Finished • " + lastScan.FilesScanned + " files scanned • " + lastScan.FilesSkipped + " skipped • " + lastScan.Findings.Count + " detection(s).";
                if (!String.IsNullOrWhiteSpace(lastScan.UpdateWarning)) state.Text = lastScan.UpdateWarning + " " + state.Text;
            }
            catch (OperationCanceledException) { state.Text = "Scan cancelled. No files were changed."; }
            catch (Exception ex) { state.Text = "Scan could not finish: " + ex.Message; }
            finally
            {
                start.Enabled = true;
                updateButton.Enabled = true;
                cancel.Enabled = false;
                progress.Visible = false;
                scanCancellation.Dispose();
                scanCancellation = null;
            }
        }

        private async void UpdateSignatures()
        {
            Button start = FindInContent<Button>("startScan");
            Button update = FindInContent<Button>("updateSignatures");
            Button cancel = FindInContent<Button>("cancelScan");
            ProgressBar progress = FindInContent<ProgressBar>("scanProgress");
            Label state = FindInContent<Label>("scanState");
            if (start == null || update == null || cancel == null || progress == null || state == null) return;
            start.Enabled = false;
            update.Enabled = false;
            cancel.Enabled = false;
            progress.Visible = true;
            state.Text = "Preparing signature update…";
            try
            {
                IProgress<string> updateStatus = new Progress<string>(message => state.Text = message);
                await engine.UpdateDefinitionsAsync(updateStatus, true, CancellationToken.None);
                state.Text = "ClamAV signatures are up to date • " + engine.SignaturesUpdatedAt?.ToLocalTime().ToString("g");
            }
            catch (Exception ex)
            {
                state.Text = "Signature update failed: " + ex.Message;
            }
            finally
            {
                start.Enabled = true;
                update.Enabled = true;
                progress.Visible = false;
            }
        }

        private T FindInContent<T>(string name) where T : Control
        {
            foreach (Control c in content.Controls)
            {
                if (c.Name == name && c is T match) return match;
                foreach (Control child in c.Controls)
                    if (child.Name == name && child is T nested) return nested;
            }
            return null;
        }

        private void ShowReports()
        {
            ClearPage("Reports", "A transparent summary of scans run in this session.");
            string summary = lastScan == null ? "No report is available yet. Run a scan to create one." :
                "Folder: " + lastScanFolder + "\nFiles scanned: " + lastScan.FilesScanned + "\nSkipped: " + lastScan.FilesSkipped + "\nClamAV detections: " + lastScan.Findings.Count + "\nSignature database: " + (lastScan.SignaturesUpdatedAt.HasValue ? lastScan.SignaturesUpdatedAt.Value.ToLocalTime().ToString("g") : "not available") + "\nDuration: " + lastScan.Duration.TotalSeconds.ToString("0.0") + " seconds";
            Card("Latest scan", summary, 30, 110, 920, 190);
            Card("Coverage note", "ClamAV provides signature-based detection, but no antivirus finds everything. This app does not offer real-time monitoring or automatic quarantine.", 30, 330, 920, 125);
            ApplyTheme();
        }

        private void ShowQuarantine()
        {
            ClearPage("Quarantine", "Manage isolated items in a future release.");
            Card("No files have been quarantined", "This release is scan-only. It never deletes, moves, repairs, or changes scanned files. Review any result and use a trusted security product for threat removal.", 30, 110, 920, 150);
            ApplyTheme();
        }

        private void ShowProtection()
        {
            ClearPage("Protection", "Background shields and scheduled scans are not included in this release.");
            Card("On-demand scan", "Available now. You select a folder and start the local read-only scan.", 30, 110, 445, 130);
            Card("Real-time file shield", "Not implemented. The app does not monitor file activity or start with Windows.", 500, 110, 450, 130);
            Card("Web and network protection", "Not implemented. This app does not filter web traffic or change network settings.", 30, 270, 445, 130);
            Card("Automatic remediation", "Not included. Files are never changed automatically by this app.", 500, 270, 450, 130);
            ApplyTheme();
        }

        private void ShowSettings()
        {
            ClearPage("Settings", "Privacy and appearance settings.");
            Card("Privacy", "Scanning stays on this device. File contents are not uploaded. ClamAV signatures are downloaded from the official update network.", 30, 110, 920, 130);
            Card("Appearance", darkMode ? "Dark mode is active. Use the switch at the bottom of the navigation panel to change to light mode." : "Light mode is active. Use the switch at the bottom of the navigation panel to change to dark mode.", 30, 270, 920, 100);
            ApplyTheme();
        }

        private bool ReadPreference()
        {
            try { return File.Exists(preferencePath) && File.ReadAllText(preferencePath).Trim() == "dark"; }
            catch { return false; }
        }

        private void SavePreference()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(preferencePath));
                File.WriteAllText(preferencePath, darkMode ? "dark" : "light");
            }
            catch { }
        }
    }
}

