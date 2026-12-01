// SPDX-License-Identifier: GPL-2.0-only
using System;
using System.Collections.Generic;
using System.IO;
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
        public List<ScanFinding> Findings { get; } = new List<ScanFinding>();
    }

    /// <summary>
    /// A small, local, read-only scanning engine. It deliberately does not launch
    /// operating-system utilities, modify files, or claim broad malware coverage.
    /// </summary>
    internal sealed class ScanEngine
    {
        private static readonly byte[] Eicar = System.Text.Encoding.ASCII.GetBytes(
            "X5O!P%@AP[4\\PZX54(P^)7CC)7}$EICAR-STANDARD-ANTIVIRUS-TEST-FILE!$H+H*");
        private const int BufferSize = 64 * 1024;

        public Task<ScanSummary> ScanDirectoryAsync(string root, IProgress<string> progress, CancellationToken cancellationToken)
        {
            return Task.Run(() => ScanDirectory(root, progress, cancellationToken), cancellationToken);
        }

        private ScanSummary ScanDirectory(string root, IProgress<string> progress, CancellationToken cancellationToken)
        {
            if (String.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
                throw new DirectoryNotFoundException("Choose a folder that exists and can be read.");

            DateTime started = DateTime.UtcNow;
            ScanSummary summary = new ScanSummary();
            Stack<string> pending = new Stack<string>();
            pending.Push(root);
            byte[] buffer = new byte[BufferSize];

            while (pending.Count > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string directory = pending.Pop();
                try
                {
                    foreach (string child in Directory.EnumerateDirectories(directory))
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        try
                        {
                            if ((File.GetAttributes(child) & FileAttributes.ReparsePoint) == 0)
                                pending.Push(child);
                            else
                                summary.FilesSkipped++;
                        }
                        catch (IOException) { summary.FilesSkipped++; }
                        catch (UnauthorizedAccessException) { summary.FilesSkipped++; }
                    }
                }
                catch (IOException) { summary.FilesSkipped++; continue; }
                catch (UnauthorizedAccessException) { summary.FilesSkipped++; continue; }

                IEnumerable<string> files;
                try { files = Directory.EnumerateFiles(directory); }
                catch (IOException) { summary.FilesSkipped++; continue; }
                catch (UnauthorizedAccessException) { summary.FilesSkipped++; continue; }

                foreach (string file in files)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    progress?.Report(file);
                    try
                    {
                        if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0)
                        {
                            summary.FilesSkipped++;
                            continue;
                        }

                        using (FileStream stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, BufferSize, FileOptions.SequentialScan))
                        using (System.Security.Cryptography.SHA256 sha = System.Security.Cryptography.SHA256.Create())
                        {
                            int carry = 0;
                            int read;
                            bool matched = false;
                            while ((read = stream.Read(buffer, carry, buffer.Length - carry)) > 0)
                            {
                                cancellationToken.ThrowIfCancellationRequested();
                                int available = carry + read;
                                sha.TransformBlock(buffer, carry, read, buffer, carry);
                                if (Contains(buffer, available, Eicar)) matched = true;
                                carry = Math.Min(Eicar.Length - 1, available);
                                if (carry > 0) Buffer.BlockCopy(buffer, available - carry, buffer, 0, carry);
                            }
                            sha.TransformFinalBlock(new byte[0], 0, 0);
                            summary.FilesScanned++;
                            if (matched)
                            {
                                summary.Findings.Add(new ScanFinding
                                {
                                    Path = file,
                                    Name = System.IO.Path.GetFileName(file),
                                    Detection = "EICAR-Test-File (standard antivirus test pattern)",
                                    Severity = "Test file",
                                    Sha256 = BitConverter.ToString(sha.Hash).Replace("-", "").ToLowerInvariant(),
                                    FoundAt = DateTime.Now
                                });
                            }
                        }
                    }
                    catch (OperationCanceledException) { throw; }
                    catch (IOException) { summary.FilesSkipped++; }
                    catch (UnauthorizedAccessException) { summary.FilesSkipped++; }
                    catch (System.Security.SecurityException) { summary.FilesSkipped++; }
                }
            }

            summary.Duration = DateTime.UtcNow - started;
            return summary;
        }

        private static bool Contains(byte[] buffer, int length, byte[] pattern)
        {
            int last = length - pattern.Length;
            for (int i = 0; i <= last; i++)
            {
                int j = 0;
                while (j < pattern.Length && buffer[i + j] == pattern[j]) j++;
                if (j == pattern.Length) return true;
            }
            return false;
        }
    }
}

