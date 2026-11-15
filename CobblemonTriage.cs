using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace CobblemonStorageTriage
{
    public class CobblemonInstance
    {
        public int Box { get; set; }
        public int Slot { get; set; }
        public string Uuid { get; set; } = string.Empty;
        public string Species { get; set; } = "unknown";
        public string Form { get; set; } = "Normal";
        public int Level { get; set; } = 1;
        public string Nature { get; set; } = string.Empty;
        public string OriginalNature { get; set; } = string.Empty;
        public string Ability { get; set; } = string.Empty;
        public bool HasHiddenAbility { get; set; }
        public bool Shiny { get; set; }
        public bool HasSkin { get; set; }
        public bool IsAlpha { get; set; }
        public bool HasGigantamaxFactor { get; set; }
        public Dictionary<string, int> BaseIvs { get; set; } = new();
        public Dictionary<string, int> EffectiveIvs { get; set; } = new();
        public int TotalMaxIVs { get; set; }
        public int TotalEvs { get; set; }
        public string CaughtBall { get; set; } = "poke_ball";
        public string EarnedMarks { get; set; } = "None";
        public bool IsParty { get; set; }
        public bool IsInPasture { get; set; }

        public string Verdict { get; set; } = "PENDING";
        public string Reason { get; set; } = string.Empty;

        // Uses BaseIvs for breeding potential, falling back to EffectiveIvs if BaseIvs wasn't populated
        private Dictionary<string, int> ActiveIvSource => BaseIvs.Count > 0 ? BaseIvs : EffectiveIvs;

        public int PerfectIvCount => ActiveIvSource.Values.Count(v => v == 31);
        public int TotalIvSum => ActiveIvSource.Values.Sum();

        private static readonly HashSet<string> DesirableNatures = new(StringComparer.OrdinalIgnoreCase)
        {
            "adamant", "jolly", "modest", "timid",
            "bold", "calm", "impish", "careful", "quiet", "brave"
        };

        public bool HasBeneficialNature => DesirableNatures.Contains(Nature);
        public bool HasBeneficialOriginalNature => DesirableNatures.Contains(
            string.IsNullOrEmpty(OriginalNature) ? Nature : OriginalNature);
    }

    public class TriageEngine
    {
        private static readonly HashSet<string> LegendarySpecies = new(StringComparer.OrdinalIgnoreCase)
        {
            // --- Generation 1 ---
            "articuno", "zapdos", "moltres", "mewtwo", "mew",

            // --- Generation 2 ---
            "raikou", "entei", "suicune", "lugia", "ho-oh", "celebi",

            // --- Generation 3 ---
            "regirock", "regice", "registeel", "latias", "latios",
            "kyogre", "groudon", "rayquaza", "jirachi", "deoxys",

            // --- Generation 4 ---
            "uxie", "mesprit", "azelf", "dialga", "palkia", "heatran",
            "regigigas", "giratina", "cresselia", "phione", "manaphy",
            "darkrai", "shaymin", "arceus",

            // --- Generation 5 ---
            "victini", "cobalion", "terrakion", "virizion", "tornadus",
            "thundurus", "reshiram", "zekrom", "landorus", "kyurem",
            "keldeo", "meloetta", "genesect",

            // --- Generation 6 ---
            "xerneas", "yveltal", "zygarde", "diancie", "hoopa", "volcanion",

            // --- Generation 7 (Legendaries, Mythicals & Ultra Beasts) ---
            "type: null", "silvally", "tapu koko", "tapu lele", "tapu bulu", "tapu fini",
            "cosmog", "cosmoem", "solgaleo", "lunala", "necrozma",
            "magearna", "marshadow", "zeraora", "meltan", "melmetal",
            "nihilego", "buzzwole", "pheromosa", "xurkitree", "celesteela",
            "kartana", "guzzlord", "poipole", "naganadel", "stakataka", "blacephalon",

            // --- Generation 8 ---
            "zacian", "zamazenta", "eternatus", "kubfu", "urshifu",
            "zarude", "regieleki", "regidrago", "glastrier", "spectrier",
            "calyrex", "enamorus",

            // --- Generation 9 (Legendaries & Mythicals) ---
            "wo-chien", "chien-pao", "ting-lu", "chi-yu",
            "koraidon", "miraidon", "okidogi", "munkidori", "fezandipiti",
            "ogerpon", "terapagos", "pecharunt",

            // --- Generation 9 (Paradox Pokémon) ---
            "great tusk", "scream tail", "brute bonnet", "flutter mane",
            "slither wing", "sandy shocks", "roaring moon", "walking wake",
            "gouging fire", "raging bolt",
            "iron treads", "iron bundle", "iron hands", "iron jugulis",
            "iron moth", "iron thorns", "iron valiant", "iron leaves",
            "iron boulder", "iron crown"
        };

        private static bool IsProtectedSpecies(string species)
        {
            if (LegendarySpecies.Contains(species))
                return true;

            // Fallback check for hyphenated or spaceless IDs (e.g., "great-tusk" -> "great tusk")
            string normalized = species.Replace("-", " ");
            return LegendarySpecies.Contains(normalized);
        }

        public static (List<CobblemonInstance> Keep, List<CobblemonInstance> Review, List<CobblemonInstance> Release) TriagePokemon(
            List<CobblemonInstance> pokemonList,
            int maxSpeciesDuplicates = 1)
        {
            var keepList = new List<CobblemonInstance>();
            var reviewList = new List<CobblemonInstance>();
            var releaseList = new List<CobblemonInstance>();

            var speciesPool = new Dictionary<string, List<CobblemonInstance>>(StringComparer.OrdinalIgnoreCase);

            foreach (var mon in pokemonList)
            {
                // Rule 1: Active Party or Pasture protection
                if (mon.IsParty)
                {
                    mon.Verdict = "KEEP";
                    mon.Reason = "Active Party Member";
                    keepList.Add(mon);
                    continue;
                }
                if (mon.IsInPasture)
                {
                    mon.Verdict = "KEEP";
                    mon.Reason = "Active Pasture Worker/Breeder";
                    keepList.Add(mon);
                    continue;
                }

                // Rule 2: Rare Variants (Shiny, Alpha, Gigantamax, Legendaries, Marked)

                //Disabled Shiny as "rare" because it is easy to get those.
                //if (mon.Shiny)
                //{
                //    mon.Verdict = "KEEP";
                //    mon.Reason = "Shiny Pokémon";
                //    keepList.Add(mon);
                //    continue;
                //}

                // Verify if it has special skins assigned to it.
                if (mon.HasSkin)
                {
                    mon.Verdict = "KEEP";
                    mon.Reason = "Special Skin Pokémon";
                    keepList.Add(mon);
                    continue;
                }

                if (mon.IsAlpha)
                {
                    mon.Verdict = "KEEP";
                    mon.Reason = "Alpha Specimen";
                    keepList.Add(mon);
                    continue;
                }
                if (mon.HasGigantamaxFactor)
                {
                    mon.Verdict = "KEEP";
                    mon.Reason = "Gigantamax Factor";
                    keepList.Add(mon);
                    continue;
                }
                if (!string.IsNullOrWhiteSpace(mon.EarnedMarks) && !mon.EarnedMarks.Equals("None", StringComparison.OrdinalIgnoreCase))
                {
                    mon.Verdict = "KEEP";
                    mon.Reason = $"Earned Mark ({mon.EarnedMarks})";
                    keepList.Add(mon);
                    continue;
                }
                if (IsProtectedSpecies(mon.Species))
                {
                    mon.Verdict = "KEEP";
                    mon.Reason = "Legendary/Mythical/Paradox";
                    keepList.Add(mon);
                    continue;
                }

                // Rule 3: Battle-Ready / Fully EV Trained
                if (mon.TotalEvs >= 500)
                {
                    mon.Verdict = "KEEP";
                    mon.Reason = $"EV Trained ({mon.TotalEvs}/510 EVs)";
                    keepList.Add(mon);
                    continue;
                }

                // Rule 4: Hidden Ability Holders (valuable for breeding pass-down)
                if (mon.HasHiddenAbility)
                {
                    mon.Verdict = "KEEP";
                    mon.Reason = $"Hidden Ability ({mon.Ability})";
                    keepList.Add(mon);
                    continue;
                }

                // Rule 5: Breeding Ditto (checks OriginalNature since Mints don't pass via Everstone)
                if (mon.Species.Equals("ditto", StringComparison.OrdinalIgnoreCase))
                {
                    if (mon.PerfectIvCount >= 4 || mon.HasBeneficialOriginalNature)
                    {
                        mon.Verdict = "KEEP";
                        mon.Reason = $"Breeder Ditto ({mon.PerfectIvCount}IV, Orig: {mon.OriginalNature})";
                        keepList.Add(mon);
                    }
                    else
                    {
                        mon.Verdict = "RELEASE";
                        mon.Reason = "Subpar Ditto";
                        releaseList.Add(mon);
                    }
                    continue;
                }

                // Rule 6: Top Tier Base IVs (5IV / 6IV)
                if (mon.PerfectIvCount >= 5)
                {
                    mon.Verdict = "KEEP";
                    mon.Reason = $"High Stat Anchor ({mon.PerfectIvCount}x31 Base IV)";
                    keepList.Add(mon);
                    continue;
                }

                // Rule 7: Specialized 0-IV rolls (Trick Room or Anti-Foul Play)
                var ivs = mon.BaseIvs.Count > 0 ? mon.BaseIvs : mon.EffectiveIvs;
                if ((ivs.GetValueOrDefault("speed") == 0 || ivs.GetValueOrDefault("attack") == 0) && mon.PerfectIvCount >= 3)
                {
                    mon.Verdict = "KEEP";
                    mon.Reason = $"Specialized IV Set (0 Speed/Atk + {mon.PerfectIvCount}x31)";
                    keepList.Add(mon);
                    continue;
                }

                // Group by Species + Form so regional variants aren't merged
                string poolKey = $"{mon.Species}_{mon.Form}";
                if (!speciesPool.ContainsKey(poolKey))
                {
                    speciesPool[poolKey] = new List<CobblemonInstance>();
                }
                speciesPool[poolKey].Add(mon);
            }

            // Rule 8: Duplicate Resolution
            foreach (var (speciesKey, candidates) in speciesPool)
            {
                var ranked = candidates
                    .OrderByDescending(m => m.HasBeneficialOriginalNature)
                    .OrderByDescending(m => m.PerfectIvCount)
                    .ThenByDescending(m => m.TotalIvSum)
                    .ThenByDescending(m => m.Level)
                    .ToList();

                var dexReps = ranked.Take(maxSpeciesDuplicates);
                var surplus = ranked.Skip(maxSpeciesDuplicates);

                foreach (var rep in dexReps)
                {
                    rep.Verdict = "KEEP";
                    rep.Reason = "Living Dex Best Specimen";
                    keepList.Add(rep);
                }

                foreach (var candidate in surplus)
                {
                    if (candidate.PerfectIvCount >= 3 && candidate.HasBeneficialOriginalNature)
                    {
                        candidate.Verdict = "REVIEW";
                        candidate.Reason = $"Viable Breeder ({candidate.PerfectIvCount}IV, Orig: {candidate.OriginalNature})";
                        reviewList.Add(candidate);
                    }
                    else
                    {
                        candidate.Verdict = "RELEASE";
                        candidate.Reason = $"Redundant Duplicate ({candidate.TotalIvSum} IV sum)";
                        releaseList.Add(candidate);
                    }
                }
            }

            return (keepList, reviewList, releaseList);
        }

        public static void ExportVerdictsCsv(IEnumerable<CobblemonInstance> records, string outputPath)
        {
            var sb = new StringBuilder();

            // Header row
            sb.AppendLine("Box,Slot,UUID,Species,Form,Level,Active_Nature,Original_Nature,Ability,Hidden_Ability,Shiny,Alpha,Gigantamax,31_IV_Count,Total_IV_Sum,Total_EVs,Ball,Earned_Marks,Verdict,Reason");

            string Capitalize(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s[1..];

            string EscapeCsv(string s)
            {
                if (string.IsNullOrEmpty(s)) return string.Empty;
                if (s.Contains(',') || s.Contains('"') || s.Contains('\n'))
                {
                    return $"\"{s.Replace("\"", "\"\"")}\"";
                }
                return s;
            }

            foreach (var r in records)
            {
                string boxStr = r.IsParty ? "Party" : r.Box.ToString();
                string origNature = string.IsNullOrEmpty(r.OriginalNature) ? r.Nature : r.OriginalNature;

                sb.AppendLine(string.Join(",",
                    boxStr,
                    r.Slot,
                    EscapeCsv(r.Uuid),
                    EscapeCsv(Capitalize(r.Species)),
                    EscapeCsv(r.Form),
                    r.Level,
                    EscapeCsv(Capitalize(r.Nature)),
                    EscapeCsv(Capitalize(origNature)),
                    EscapeCsv(r.Ability),
                    r.HasHiddenAbility,
                    r.Shiny,
                    r.IsAlpha,
                    r.HasGigantamaxFactor,
                    r.PerfectIvCount,
                    r.TotalIvSum,
                    r.TotalEvs,
                    EscapeCsv(r.CaughtBall),
                    EscapeCsv(r.EarnedMarks),
                    r.Verdict,
                    EscapeCsv(r.Reason)
                ));
            }

            File.WriteAllText(outputPath, sb.ToString(), Encoding.UTF8);
        }

    }
}