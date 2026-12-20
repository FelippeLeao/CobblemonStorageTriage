using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CobblemonStorageTriage
{
    public class Program
    {
        public static void Main(string[] args)
        {
            string workspaceFolder = @"C:\CobblemonTriage";
            string outputCsv = Path.Combine(workspaceFolder, "triage_results.csv");

            // 1. Create the folder on startup if it doesn't already exist
            Directory.CreateDirectory(workspaceFolder);
            Console.WriteLine("=== Cobblemon Storage Triage by Leaum1 ===");
            Console.WriteLine($"Workspace folder ready at: {workspaceFolder}\n");

            string[] txtFiles = Array.Empty<string>();

            // 2. Prompt the user and wait until at least one .txt file is present
            while (txtFiles.Length == 0)
            {
                Console.WriteLine("Please paste your Cobblemon export .txt file(s) into C:\\CobblemonTriage.");
                Console.Write("Press [ENTER] once the file(s) are in place to begin the import...");
                System.Diagnostics.Process.Start("explorer.exe", workspaceFolder);
                Console.ReadLine();                

                txtFiles = Directory.GetFiles(workspaceFolder, "*.txt");

                if (txtFiles.Length == 0)
                {
                    Console.WriteLine("\n[Warning] No .txt files were found in C:\\CobblemonTriage. Let's try again.\n");
                }
            }

            // 3. Import all .txt files found in the folder
            var allMons = new List<CobblemonInstance>();

            foreach (string file in txtFiles)
            {
                string fileName = Path.GetFileName(file);
                // Automatically treat files with "party" in their name as active party exports
                bool isParty = fileName.Contains("party", StringComparison.OrdinalIgnoreCase);

                Console.WriteLine($"Importing '{fileName}' (Party Mode: {isParty})...");
                var parsedMons = DetailedTextImporter.ImportFromFile(file, isPartyExport: isParty);
                allMons.AddRange(parsedMons);
            }

            // 4. Run Triage & Export CSV
            var (keep, review, release) = TriageEngine.TriagePokemon(allMons, maxSpeciesDuplicates: 6);

            Console.WriteLine("\n--- Triage Summary ---");
            Console.WriteLine($"Total Pokémon Analyzed: {allMons.Count}");
            Console.WriteLine($"Keep:    {keep.Count}");
            Console.WriteLine($"Review:  {review.Count}");
            Console.WriteLine($"Release: {release.Count}");
            Console.WriteLine($"\nBox 0 means your party!");

            foreach (var mon in keep.Concat(review).Concat(release))
            {
                Console.WriteLine($"Box:{mon.Box} Slot:{mon.Slot} [{mon.Verdict}] {mon.Species.ToUpper()} (Lv.{mon.Level} | {mon.PerfectIvCount}IV | {mon.TotalEvs} EVs) -> {mon.Reason}");
            }

        option:
            Console.WriteLine("\n\nPlease type a valid option.");
            Console.WriteLine("\n\nExport results to a .csv? (y) for yes, (n) for no.");

            string option = Console.ReadLine();

            if (string.IsNullOrEmpty(option))
            {
                goto option;
            }
            else if (option.Contains("y") || option.Contains("Y"))
            {
                Console.WriteLine($"\nOption selected: Yes\n\nExporting...");
                var allEvaluated = keep.Concat(review).Concat(release);
                TriageEngine.ExportVerdictsCsv(allEvaluated, outputCsv);
                Console.WriteLine($"\n\nExported triage results to: {outputCsv}\n");
                System.Diagnostics.Process.Start("explorer.exe", workspaceFolder);
            }
            else if (option.Contains("n") || option.Contains("N"))
            {
                Console.WriteLine($"\nOption selected: No\n");
            }
            else
            {
                goto option;
            }
            Console.WriteLine($"\nCobblemonTriage will shut down. Thank you for using it!\n\n");
            Console.WriteLine("Press any key to exit...");
            Console.ReadKey();

        }
    }
}