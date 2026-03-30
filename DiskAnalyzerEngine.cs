using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DiskAnalyzer
{
    internal class DiskAnalyzerEngine
    {
        private const double TARGET_COVERAGE = 0.8; // Target coverage percentage (80%)
        private int _scannedCount = 0;
        private int _errorCount = 0;

        public void AnalyzeDisk(string rootPath)
        {
            if (string.IsNullOrEmpty(rootPath))
            {
                // Analyze the entire disk
                AnalyzeAllDrives();
                return;
            }

            // Analyze the specified directory
            AnalyzePath(rootPath);
        }

        private void AnalyzeAllDrives()
        {
            var drives = DriveInfo.GetDrives().Where(d => d.IsReady).ToList();

            Console.WriteLine($"Found {drives.Count} ready drive(s):\n");

            foreach (var drive in drives)
            {
                PrintDriveInfo(drive);
                Console.WriteLine();

                Console.Write($"  Scan '{drive.RootDirectory.FullName}' for top files? (y/n): ");
                if (Console.ReadLine()?.Trim().ToLower() == "y")
                {
                    AnalyzePath(drive.RootDirectory.FullName);
                    Console.WriteLine();
                }
            }
        }

        private void PrintDriveInfo(DriveInfo drive)
        {
            long total = drive.TotalSize;
            long free = drive.AvailableFreeSpace;
            long used = total - free;
            double usedPct = (double)used / total * 100;

            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"  Drive: {drive.Name}  ({drive.DriveType})");
            Console.ResetColor();
            Console.WriteLine($"  Label      : {(string.IsNullOrEmpty(drive.VolumeLabel) ? "(no label)" : drive.VolumeLabel)}");
            Console.WriteLine($"  Format     : {drive.DriveFormat}");
            Console.WriteLine($"  Total Size : {FormatBytes(total)}");
            Console.WriteLine($"  Used Space : {FormatBytes(used)}  ({usedPct:F1}%)");
            Console.WriteLine($"  Free Space : {FormatBytes(free)}");
            PrintUsageBar(usedPct);
        }

        private void AnalyzePath(string rootPath)
        {
            _scannedCount = 0; _errorCount = 0;

            try
            {
                var allEntries = new List<FileEntry>();

                ScanDirectory(rootPath, allEntries);

                Console.WriteLine($"\r  Scanned {_scannedCount:N0} items ({_errorCount} skipped due to access errors).   ");
                Console.WriteLine();

                if (allEntries.Count == 0)
                {
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine("  No accessible files found.");
                    Console.ResetColor();
                    return;
                }

                long totalScanned = allEntries.Sum(e => e.Size);
                var sorted = allEntries.OrderByDescending(e => e.Size).ToList();

                PrintTopContributors(sorted, totalScanned);
                PrintSummaryByExtension(sorted, totalScanned);
                PrintSummaryByDirectory(rootPath, sorted, totalScanned);
            }
            catch (Exception ex)
            {
                _errorCount++;
                Console.WriteLine($"Error analyzing directory '{rootPath}': {ex.Message}");
            }
        }

        private void ScanDirectory(string path, List<FileEntry> allEntries)
        {
            try
            {
                var entries = Directory.GetFileSystemEntries(path);

                foreach (var entry in entries)
                {
                    try
                    {
                        var fileInfo = new FileInfo(entry);

                        allEntries.Add(new FileEntry
                        {
                            Path = entry,
                            Name = fileInfo.Name,
                            Size = fileInfo.Length,
                            Extension = fileInfo.Extension,
                            IsDirectory = fileInfo.Attributes.HasFlag(FileAttributes.Directory)
                        });

                        _scannedCount++;

                        if (_scannedCount % 500 == 0)
                            Console.Write($"\r  Scanned {_scannedCount:N0} items...   ");

                    }
                    catch { _errorCount++; }
                }

                foreach (var entry in entries)
                {
                    ScanDirectory(entry, allEntries);
                }
            }
            catch { _errorCount++; }
        }

        private void PrintTopContributors(List<FileEntry> sorted, long totalBytes)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("  ┌─────────────────────────────────────────────────────────────────┐");
            Console.WriteLine("  │         FILES ACCOUNTING FOR TOP 80% OF DISK USAGE             │");
            Console.WriteLine("  └─────────────────────────────────────────────────────────────────┘");
            Console.ResetColor();

            long cumulative = 0;
            int rank = 1;
            var contributors = new List<FileEntry>();

            foreach (var entry in sorted)
            {
                if ((double)cumulative / totalBytes >= TARGET_COVERAGE)
                    break;
                contributors.Add(entry);
                cumulative += entry.Size;
                rank++;
            }

            double coveragePct = (double)cumulative / totalBytes * 100;

            Console.WriteLine($"\n  Total scanned size : {FormatBytes(totalBytes)}");
            Console.WriteLine($"  Files shown        : {contributors.Count:N0} of {sorted.Count:N0}");
            Console.WriteLine($"  Coverage           : {FormatBytes(cumulative)} ({coveragePct:F1}%)\n");

            // Header row
            Console.ForegroundColor = ConsoleColor.DarkCyan;
            Console.WriteLine($"  {"Rank",-5} {"Size",-12} {"% Total",-9} {"Cumulative",-11} {"File",-50}");
            Console.WriteLine($"  {new string('─', 5)} {new string('─', 12)} {new string('─', 9)} {new string('─', 11)} {new string('─', 50)}");
            Console.ResetColor();

            cumulative = 0;
            rank = 1;
            foreach (var entry in contributors)
            {
                cumulative += entry.Size;
                double pct = (double)entry.Size / totalBytes * 100;
                double cumPct = (double)cumulative / totalBytes * 100;

                // Color-code by rank
                Console.ForegroundColor = rank <= 10 ? ConsoleColor.Red :
                                          rank <= 30 ? ConsoleColor.Yellow :
                                          ConsoleColor.White;

                string shortPath = TruncatePath(entry.Path, 50);
                Console.WriteLine($"  {rank,-5} {FormatBytes(entry.Size),-12} {pct,7:F2}%  {cumPct,9:F2}%  {shortPath}");
                rank++;
            }

            Console.ResetColor();
            Console.WriteLine();
        }

        private void PrintSummaryByExtension(List<FileEntry> sorted, long totalBytes)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("  ┌─────────────────────────────────────────────────────────────────┐");
            Console.WriteLine("  │              USAGE BY FILE EXTENSION (TOP 15)                   │");
            Console.WriteLine("  └─────────────────────────────────────────────────────────────────┘");
            Console.ResetColor();

            var byExt = sorted
                .GroupBy(e => string.IsNullOrEmpty(e.Extension) ? "(no ext)" : e.Extension)
                .Select(g => new { Ext = g.Key, Size = g.Sum(x => x.Size), Count = g.Count() })
                .OrderByDescending(x => x.Size)
                .Take(15)
                .ToList();

            Console.ForegroundColor = ConsoleColor.DarkCyan;
            Console.WriteLine($"\n  {"Extension",-14} {"Total Size",-14} {"% Disk",-10} {"Files",-8}");
            Console.WriteLine($"  {new string('─', 14)} {new string('─', 14)} {new string('─', 10)} {new string('─', 8)}");
            Console.ResetColor();

            foreach (var row in byExt)
            {
                double pct = (double)row.Size / totalBytes * 100;
                Console.WriteLine($"  {row.Ext,-14} {FormatBytes(row.Size),-14} {pct,8:F2}%  {row.Count,-8:N0}");
            }

            Console.WriteLine();
        }

        private void PrintSummaryByDirectory(string rootPath, List<FileEntry> sorted, long totalBytes)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("  ┌─────────────────────────────────────────────────────────────────┐");
            Console.WriteLine("  │              USAGE BY TOP-LEVEL SUBDIRECTORY                    │");
            Console.WriteLine("  └─────────────────────────────────────────────────────────────────┘");
            Console.ResetColor();

            // Group by immediate subdirectory under rootPath
            var byDir = sorted
                .GroupBy(e => GetTopLevelSubdir(rootPath, e.Path))
                .Select(g => new { Dir = g.Key, Size = g.Sum(x => x.Size), Count = g.Count() })
                .OrderByDescending(x => x.Size)
                .Take(20)
                .ToList();

            Console.ForegroundColor = ConsoleColor.DarkCyan;
            Console.WriteLine($"\n  {"Directory",-45} {"Total Size",-14} {"% Total",-10} {"Files"}");
            Console.WriteLine($"  {new string('─', 45)} {new string('─', 14)} {new string('─', 10)} {new string('─', 8)}");
            Console.ResetColor();

            foreach (var row in byDir)
            {
                double pct = (double)row.Size / totalBytes * 100;
                string shortDir = TruncatePath(row.Dir, 45);
                Console.WriteLine($"  {shortDir,-45} {FormatBytes(row.Size),-14} {pct,8:F2}%  {row.Count:N0}");
            }

            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine("  Analysis complete.\n");
            Console.ResetColor();
        }

        // ─── Helpers ──────────────────────────────────────────────────────────────

        private string GetTopLevelSubdir(string root, string filePath)
        {
            try
            {
                // Normalize separators
                root = root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string relative = filePath.Substring(root.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                int sep = relative.IndexOfAny(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar });
                string topLevel = sep > 0 ? relative.Substring(0, sep) : relative;
                return Path.Combine(root, topLevel);
            }
            catch { return root; }
        }

        private static void PrintUsageBar(double usedPct, int width = 40)
        {
            int filled = (int)(usedPct / 100 * width);
            Console.Write("  Usage: [");
            Console.ForegroundColor = usedPct > 90 ? ConsoleColor.Red :
                                      usedPct > 70 ? ConsoleColor.Yellow :
                                      ConsoleColor.Green;
            Console.Write(new string('█', filled));
            Console.ResetColor();
            Console.Write(new string('░', width - filled));
            Console.WriteLine($"] {usedPct:F1}%");
        }

        public static string FormatBytes(long bytes)
        {
            string[] units = { "B", "KB", "MB", "GB", "TB" };
            double value = bytes;
            int idx = 0;
            while (value >= 1024 && idx < units.Length - 1) { value /= 1024; idx++; }
            return $"{value:F2} {units[idx]}";
        }

        private static string TruncatePath(string path, int maxLen)
        {
            if (path.Length <= maxLen) return path;
            return "…" + path.Substring(path.Length - maxLen + 1);
        }

    }
}
