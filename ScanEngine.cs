// SPDX-License-Identifier: GPL-2.0-only
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace WebysAntivirus
{
    internal sealed class ScanFinding
    {
        public string Path { get; set; }
        public string Name { get; set; }
        public string Detection { get; set; }
        public string Severity { get; set; }
        public string Sha256 { get; set; }
        public DateTime FoundAt { get; set; }
    }

    internal sealed class ScanSummary
    {
        public int FilesScanned { get; set; }
        public int FilesSkipped { get; set; }
        public TimeSpan Duration { get; set; }
        public string UpdateWarning { get; set; }
        public DateTime? SignaturesUpdatedAt { get; set; }
        public List<ScanFinding> Findings { get; } = new List<ScanFinding>();
    }

    /// <summary>
    /// Runs the bundled ClamAV Windows engine locally. Files are scanned read-only;
    /// only signature databases are downloaded from ClamAV's official update service.
    /// </summary>
    internal sealed class ScanEngine
    {
        private static readonly TimeSpan UpdateInterval = TimeSpan.FromHours(6);
        private readonly string bundleDirectory;
        public string DatabaseDirectory { get; }

        public ScanEngine(string appDirectory)
        {
            bundleDirectory = Path.Combine(appDirectory, "clamav");
            DatabaseDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WebysAntivirus", "ClamAV", "database");
        }

        public bool HasSignatures
        {
            get { return Directory.Exists(DatabaseDirectory) && (Directory.GetFiles(DatabaseDirectory, "*.cvd").Length > 0 || Directory.GetFiles(DatabaseDirectory, "*.cld").Length > 0); }
        }

        public DateTime? SignaturesUpdatedAt
        {
            get
            {
                if (!Directory.Exists(DatabaseDirectory)) return null;
                DateTime latest = DateTime.MinValue;
                foreach (string file in Directory.GetFiles(DatabaseDirectory))
                {
                    string extension = Path.GetExtension(file);
                    if (extension.Equals(".cvd", StringComparison.OrdinalIgnoreCase) || extension.Equals(".cld", StringComparison.OrdinalIgnoreCase))
                        latest = File.GetLastWriteTime(file) > latest ? File.GetLastWriteTime(file) : latest;
                }
                return latest == DateTime.MinValue ? (DateTime?)null : latest;
            }
        }

        public async Task UpdateDefinitionsAsync(IProgress<string> progress, bool force, CancellationToken cancellationToken)
        {
            DateTime? lastUpdate = SignaturesUpdatedAt;
            if (!force && HasSignatures && lastUpdate.HasValue && DateTime.Now - lastUpdate.Value < UpdateInterval)
            {
                progress?.Report("ClamAV signatures are recent; update check skipped.");
                return;
            }

            string freshclam = FindTool("freshclam.exe");
            Directory.CreateDirectory(DatabaseDirectory);
            string config = Path.Combine(DatabaseDirectory, "freshclam.conf");
            string normalizedDatabase = DatabaseDirectory.Replace('\\', '/');
            File.WriteAllText(config,
                "DatabaseDirectory \"" + normalizedDatabase + "\"\n" +
                "DatabaseMirror database.clamav.net\n" +
                "ConnectTimeout 30\n" +
                "ReceiveTimeout 60\n" +
                "TestDatabases yes\n");

            progress?.Report("Connecting to ClamAV's official signature update service…");
            ProcessResult result = await RunToolAsync(freshclam, new[] { "--config-file=" + config }, cancellationToken).ConfigureAwait(false);
            if (result.ExitCode != 0)
            {
                string details = String.IsNullOrWhiteSpace(result.StandardError) ? result.StandardOutput : result.StandardError;
                throw new InvalidOperationException("ClamAV signature update failed. " + TrimDetails(details));
            }
            if (!HasSignatures)
                throw new InvalidOperationException("ClamAV completed an update, but no signature databases were found.");
        }

        public async Task<ScanSummary> ScanDirectoryAsync(string root, IProgress<string> progress, CancellationToken cancellationToken)
        {
            if (String.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
                throw new DirectoryNotFoundException("Choose a folder that exists and can be read.");

            DateTime started = DateTime.UtcNow;
            ScanSummary summary = new ScanSummary();
            bool hadSignatures = HasSignatures;
            try
            {
                await UpdateDefinitionsAsync(progress, false, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                if (!hadSignatures) throw;
                summary.UpdateWarning = "Could not reach the update service; scanned with the signatures already on this PC. " + ex.Message;
            }

            if (!HasSignatures)
                throw new InvalidOperationException("ClamAV signatures are not installed yet. Connect to the internet and update signatures before scanning.");

            string clamscan = FindTool("clamscan.exe");
            progress?.Report("ClamAV is scanning the selected folder locally…");
            ProcessResult scan = await RunToolAsync(clamscan, new[]
            {
                "--database=" + DatabaseDirectory,
                "--recursive",
                "--infected",
                "--stdout",
                root
            }, cancellationToken).ConfigureAwait(false);

            if (scan.ExitCode > 1)
                throw new InvalidOperationException("ClamAV could not complete the scan. " + TrimDetails(scan.StandardError + Environment.NewLine + scan.StandardOutput));

            ParseOutput(scan.StandardOutput + Environment.NewLine + scan.StandardError, summary);
            summary.Duration = DateTime.UtcNow - started;
            summary.SignaturesUpdatedAt = SignaturesUpdatedAt;
            return summary;
        }

        private string FindTool(string fileName)
        {
            if (!Directory.Exists(bundleDirectory))
                throw new FileNotFoundException("The bundled ClamAV engine is missing. Reinstall Weby's Antivirus from its complete Windows ZIP package.");
            foreach (string file in Directory.EnumerateFiles(bundleDirectory, fileName, SearchOption.AllDirectories))
                return file;
            throw new FileNotFoundException("The bundled ClamAV component " + fileName + " is missing. Reinstall the complete Windows ZIP package.");
        }

        private static async Task<ProcessResult> RunToolAsync(string executable, IEnumerable<string> arguments, CancellationToken cancellationToken)
        {
            ProcessStartInfo start = new ProcessStartInfo
            {
                FileName = executable,
                WorkingDirectory = Path.GetDirectoryName(executable),
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            foreach (string argument in arguments) start.ArgumentList.Add(argument);

            using (Process process = new Process { StartInfo = start })
            {
                if (!process.Start()) throw new InvalidOperationException("Windows could not start the bundled ClamAV component.");
                Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
                Task<string> errorTask = process.StandardError.ReadToEndAsync();
                try
                {
                    await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    try { if (!process.HasExited) process.Kill(true); }
                    catch (InvalidOperationException) { }
                    await process.WaitForExitAsync().ConfigureAwait(false);
                    throw;
                }
                return new ProcessResult
                {
                    ExitCode = process.ExitCode,
                    StandardOutput = await outputTask.ConfigureAwait(false),
                    StandardError = await errorTask.ConfigureAwait(false)
                };
            }
        }

        private static void ParseOutput(string output, ScanSummary summary)
        {
            foreach (string rawLine in output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string line = rawLine.Trim();
                Match finding = Regex.Match(line, "^(?<path>.*): (?<name>.+) FOUND$", RegexOptions.CultureInvariant);
                if (finding.Success)
                {
                    string path = finding.Groups["path"].Value;
                    summary.Findings.Add(new ScanFinding
                    {
                        Path = path,
                        Name = Path.GetFileName(path),
                        Detection = finding.Groups["name"].Value,
                        Severity = "ClamAV detection",
                        FoundAt = DateTime.Now
                    });
                    continue;
                }

                Match count = Regex.Match(line, "^Scanned files: (?<count>\\d+)$", RegexOptions.CultureInvariant);
                if (count.Success && Int32.TryParse(count.Groups["count"].Value, out int filesScanned))
                    summary.FilesScanned = filesScanned;

                Match skipped = Regex.Match(line, "^Inaccessible files: (?<count>\\d+)$", RegexOptions.CultureInvariant);
                if (skipped.Success && Int32.TryParse(skipped.Groups["count"].Value, out int filesSkipped))
                    summary.FilesSkipped = filesSkipped;
            }
        }

        private static string TrimDetails(string details)
        {
            string value = (details ?? String.Empty).Trim();
            if (value.Length > 1200) value = value.Substring(0, 1200) + "…";
            return String.IsNullOrWhiteSpace(value) ? "No additional details were provided." : value;
        }

        private sealed class ProcessResult
        {
            public int ExitCode { get; set; }
            public string StandardOutput { get; set; }
            public string StandardError { get; set; }
        }
    }
}

