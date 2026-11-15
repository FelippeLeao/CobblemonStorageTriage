using System;
using System.Linq;
using System.Reflection.Metadata.Ecma335;
using System.Threading.Tasks;

namespace CobblemonStorageTriage
{
    public class Program
    {
        public static void Main(string[] args)
        {
            string filePathParty = "party_export_all.txt";
            string filePathPC = "pc_export_all.txt";

            // Set isPartyExport to false when scanning PC box exports
            var mons1 = DetailedTextImporter.ImportFromFile(filePathParty, isPartyExport: true);
            var mons = DetailedTextImporter.ImportFromFile(filePathPC, isPartyExport: false);

            var (keep, review, release) = TriageEngine.TriagePokemon(mons, maxSpeciesDuplicates: 1);

            Console.WriteLine($"Total Pokémon Analyzed: {mons.Count}");
            Console.WriteLine($"Keep:    {keep.Count}");
            Console.WriteLine($"Review:  {review.Count}");
            Console.WriteLine($"Release: {release.Count}\n");

            foreach (var mon in keep.Concat(review).Concat(release))
            {
                Console.WriteLine($"Box:{mon.Box} Slot:{mon.Slot} [{mon.Verdict}] {mon.Species.ToUpper()} (Lv.{mon.Level} | {mon.PerfectIvCount}IV | {mon.TotalEvs} EVs) -> {mon.Reason}");
            }

            option:
            Console.WriteLine("\n\nExport results to a .csv? (y) for yes, (n) for no.");

            string option = Console.ReadLine();

            if (string.IsNullOrEmpty(option))
            {
                Console.WriteLine("Please type a valid option.");
                goto option;
            }else if (option.Contains("y")){
                var allEvaluated = keep.Concat(review).Concat(release);
                string outputCsv = @"C:\CobblemonTriage\triage_results.csv";

                TriageEngine.ExportVerdictsCsv(allEvaluated, outputCsv);
                Console.WriteLine($"\nExported triage results to '{outputCsv}'.");
            }

        }
    }
}