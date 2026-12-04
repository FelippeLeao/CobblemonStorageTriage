using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace CobblemonStorageTriage
{
    public class CobblemonInstance
    {
        public int Box { get; set; }
        public int Slot { get; set; }
        public string Uuid { get; set; } = string.Empty;
        public string Species { get; set; } = "unknown";
        public string Gender { get; set; } = string.Empty;
        public string Size { get; set; } = string.Empty;
        public string SizeUnit { get; set; } = string.Empty;
        public List<string> SizeModifierList { get; set; } = new();
        public string SizeModifiers { get; set; } = string.Empty;
        public string TeraType { get; set; } = string.Empty;
        public string HiddenPowerType { get; set; } = string.Empty;
        public string Form { get; set; } = "Normal";
        public int Level { get; set; } = 1;
        public string Nature { get; set; } = string.Empty;
        public string OriginalNature { get; set; } = string.Empty;
        public string Ability { get; set; } = string.Empty;
        public bool HasHiddenAbility { get; set; }
        public string PossibleSpeciesAbilities { get; set; } = string.Empty;
        public bool Shiny { get; set; }
        public bool IsAlpha { get; set; }
        public bool HasSkin { get; set; }
        public string SkinType { get; set; } = string.Empty;
        public bool IsUnbreedable { get; set; }
        public string FertilityStatus { get; set; } = string.Empty;
        public bool HasHeldItem { get; set; }
        public string HeldItem { get; set; } = string.Empty;
        public bool HasDynamaxFactor { get; set; }
        public string DynamaxFactor { get; set; } = string.Empty;
        public bool HasGigantamaxFactor { get; set; }
        public string OriginalTrainer { get; set; } = string.Empty;
        public bool IsTradeable { get; set; }
        public Dictionary<string, int> BaseIvs { get; set; } = new();
        public Dictionary<string, int> EffectiveIvs { get; set; } = new();
        //public string PokemonSpeciesPossibleRoles { get; set; }
        public int TotalEvs { get; set; }
        public string CaughtBall { get; set; } = "Unknown Ball...";
        public string EarnedMarks { get; set; } = "None";

        public string trueIvs { get; set; } = string.Empty;
        public string trueEvs { get; set; } = string.Empty;
        public string Aspects { get; set; } = string.Empty;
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
            var tradeSellList = new List<CobblemonInstance>();

            var speciesPool = new Dictionary<string, List<CobblemonInstance>>(StringComparer.OrdinalIgnoreCase);

            foreach (var mon in pokemonList)
            {
                // Rule 1: Pasture protection

                if (mon.IsInPasture)
                {
                    mon.Verdict = "REVIEW";
                    mon.Reason = "Active Pasture Worker/Breeder";
                    keepList.Add(mon);
                    continue;
                }

                // Verify if it has special skins assigned to it.
                if (mon.HasSkin)
                {
                    mon.Verdict = "KEEP";
                    mon.Reason = "Special Skin Pokémon";
                    keepList.Add(mon);
                    continue;
                }

                // Top Tier Base IVs (5IV / 6IV)
                if (mon.PerfectIvCount >= 5)
                {
                    mon.Verdict = "KEEP";
                    mon.Reason = $"High Stat Anchor ({mon.PerfectIvCount}x31 Base IV)";
                    keepList.Add(mon);
                    continue;
                }

                // Specialized 0-IV rolls (Trick Room or Anti-Foul Play)
                var ivs = mon.BaseIvs.Count > 0 ? mon.BaseIvs : mon.EffectiveIvs;
                if ((ivs.GetValueOrDefault("speed") == 0 || ivs.GetValueOrDefault("attack") == 0) && mon.PerfectIvCount >= 3)
                {
                    mon.Verdict = "KEEP";
                    mon.Reason = $"Specialized IV Set (0 Speed/Atk + {mon.PerfectIvCount}x31)";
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


                // Verify if it is a Legendary/Mythical/Paradox
                if (IsProtectedSpecies(mon.Species))
                {
                    mon.Verdict = "KEEP";
                    mon.Reason = "Legendary/Mythical/Paradox";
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

                // Rare Variants

                //Disabled Shiny as "rare" because it is easy to get those in Pokemania.
                //Instead, verify if it is a shiny and F3+ Ivs.
                if (mon.Shiny && mon.PerfectIvCount >= 3)
                {
                    mon.Verdict = "KEEP";
                    mon.Reason = $"Shiny F{mon.PerfectIvCount} Pokémon";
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
                    // Specialized 0-IV rolls (Trick Room or Anti-Foul Play)
                    var ivsList = mon.BaseIvs.Count > 0 ? mon.BaseIvs : mon.EffectiveIvs;
                    if (mon.PerfectIvCount >= 1 || ivsList.GetValueOrDefault("speed") == 0 || ivsList.GetValueOrDefault("attack") == 0)
                    {
                        string zeroIvRollsString = "";
                        if (ivsList.GetValueOrDefault("speed") == 0 || ivsList.GetValueOrDefault("attack") == 0)
                        {
                            zeroIvRollsString += " with 1 or more specialized 0IV rolls.";
                        }
                        mon.Verdict = "KEEP";
                        mon.Reason = $"Breeder Ditto (F{mon.PerfectIvCount}{zeroIvRollsString})";
                        keepList.Add(mon);
                    }
                    else
                    {
                        mon.Verdict = "RELEASE";
                        mon.Reason = "Bad Ditto";
                        releaseList.Add(mon);
                    }
                    continue;
                }

                if (mon.IsAlpha)
                {
                    mon.Verdict = "REVIEW";
                    mon.Reason = "Alpha Specimen";
                    keepList.Add(mon);
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(mon.EarnedMarks) && !mon.EarnedMarks.Equals("None", StringComparison.OrdinalIgnoreCase))
                {
                    mon.Verdict = "REVIEW";
                    mon.Reason = $"Earned Mark ({mon.EarnedMarks})";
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
                    if (candidate.PerfectIvCount >= 3 && !(candidate.IsUnbreedable))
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
            sb.AppendLine("Box,Slot,UUID,Species,Form,Level,Gender,IsUnbreedable,FertilityStatus,Ability,HasHiddenAbility,IsShiny,IsAlpha,Size,SizeUnit,SizeModifiers,TeraType,HiddenPowerType,HasDynamaxFactor,DynamaxFactor,HasGigantamaxFactor,HasHiddenAbility,PossibleSpeciesAbilities,HasSkin,SkinType,HasHeldItem,HeldItem,IsInPasture,PerfectIvCount,BaseIvs,IvTotal,BaseEvs,EvTotal,CaughtBall,EarnedMarks,OriginalTrainer,Aspects,IsTradeable,Verdict,Reason");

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
                //string origNature = string.IsNullOrEmpty(r.OriginalNature) ? r.Nature : r.OriginalNature;

                sb.AppendLine(string.Join(",",
                    boxStr,
                    r.Slot,
                    EscapeCsv(r.Uuid),
                    EscapeCsv(Capitalize(r.Species)),
                    EscapeCsv(r.Form),
                    r.Level,
                    EscapeCsv(Capitalize(r.Gender)),
                    r.IsUnbreedable,
                    EscapeCsv(Capitalize(r.FertilityStatus)),
                    EscapeCsv(r.Ability),
                    r.HasHiddenAbility,
                    r.Shiny,
                    r.IsAlpha,
                    EscapeCsv(r.Size),
                    EscapeCsv(r.SizeUnit),
                    EscapeCsv(r.SizeModifiers),
                    EscapeCsv(r.TeraType),
                    EscapeCsv(r.HiddenPowerType),
                    r.HasDynamaxFactor,
                    EscapeCsv(r.DynamaxFactor),
                    r.HasGigantamaxFactor,
                    r.HasHiddenAbility,
                    EscapeCsv(r.PossibleSpeciesAbilities),
                    r.HasSkin,
                    EscapeCsv(r.SkinType),
                    r.HasHeldItem,
                    EscapeCsv(r.HeldItem),
                    r.IsInPasture,
                    r.PerfectIvCount,
                    r.trueIvs,
                    r.TotalIvSum,
                    r.trueEvs,
                    r.TotalEvs,
                    EscapeCsv(r.CaughtBall),
                    EscapeCsv(r.EarnedMarks),
                    EscapeCsv(r.OriginalTrainer),
                    EscapeCsv(r.Aspects),
                    r.IsTradeable,
                    EscapeCsv(r.Verdict),
                    EscapeCsv(r.Reason)
                ));

    }

    File.WriteAllText(outputPath, sb.ToString(), Encoding.UTF8);
        }

    }
}