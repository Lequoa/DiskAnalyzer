namespace DiskAnalyzer
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("╔══════════════════════════════════════════════════════╗");
            Console.WriteLine("║           DISK USAGE ANALYZER  v1.0                 ║");
            Console.WriteLine("╚══════════════════════════════════════════════════════╝");
            Console.ResetColor();
            Console.WriteLine();

            string targetPath = DetermineTargetPath(args);

            if (!Directory.Exists(targetPath) && !File.Exists(targetPath))
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[ERROR] Path not found: {targetPath}");
                Console.ResetColor();
                Environment.Exit(1);
            }

            var analyzer = new DiskAnalyzerEngine();
            analyzer.AnalyzeDisk(targetPath);
        }

        static string DetermineTargetPath(string[] args)
        {
            if (args.Length > 0 && !string.IsNullOrWhiteSpace(args[0]))
                return args[0];

            // Default: analyze all drives or prompt user
            Console.WriteLine("No path specified. Options:");
            Console.WriteLine("  [1] Analyze a specific directory");
            Console.WriteLine("  [2] Analyze all available drives");
            Console.Write("\nYour choice (1 or 2): ");

            string choice = Console.ReadLine()?.Trim() ?? "2";

            if (choice == "1")
            {
                Console.Write("Enter directory path: ");
                return Console.ReadLine()?.Trim() ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            }

            return "C:\\";
            // signals "all drives" mode
        }
    }
}
