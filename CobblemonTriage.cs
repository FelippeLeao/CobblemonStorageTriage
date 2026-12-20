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
        public string dexNumber { get; set; } = string.Empty;
        public string Species { get; set; } = "unknown";
        public string Gender { get; set; } = string.Empty;
        public string Size { get; set; } = string.Empty;
        public string SizeUnit { get; set; } = string.Empty;
        public List<string> SizeModifierList { get; set; } = new();
        public string SizeModifiers { get; set; } = string.Empty;
        public string effective_scale { get; set; } = string.Empty;
        public string scale_modifier { get; set; } = string.Empty;
        public string base_scale { get; set; } = string.Empty;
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
        public int hp_iv { get; set; } = -1;
        public int atk_iv { get; set; } = -1;
        public int def_iv { get; set; } = -1;
        public int spa_iv { get; set; } = -1;
        public int spd_iv { get; set; } = -1;
        public int spe_iv { get; set; } = -1;
        public int hp_ev { get; set; } = -1;
        public int atk_ev { get; set; } = -1;
        public int def_ev { get; set; } = -1;
        public int spa_ev { get; set; } = -1;
        public int spd_ev { get; set; } = -1;
        public int spe_ev { get; set; } = -1;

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
        public static readonly HashSet<string> LegendarySpecies = new(StringComparer.OrdinalIgnoreCase)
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
            int maxSpeciesDuplicates = 6)
        {

            int totalPools = 0;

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
                    reviewList.Add(mon);
                    continue;
                }

                // Rule 2: Verify if it has special skins assigned to it.
                if (mon.HasSkin)
                {
                    mon.Verdict = "KEEP";
                    mon.Reason = "Special Skin Pokémon";
                    keepList.Add(mon);
                    continue;
                }

                // Rule 3: Verify if it is a special event Pokémon.
                if (mon.CaughtBall.Equals("Cherish Ball"))
                {
                    mon.Verdict = "KEEP";
                    mon.Reason = "Special Event Pokémon";
                    keepList.Add(mon);
                    continue;
                }

                // Rule 4: Top Tier Base IVs (5IV / 6IV)
                if (mon.PerfectIvCount >= 5)
                {
                    mon.Verdict = "KEEP";
                    mon.Reason = $"High Stat Anchor ({mon.PerfectIvCount}x31 Base IV)";
                    keepList.Add(mon);
                    continue;
                }

                // Rule 5: Specialized 0-IV rolls (Trick Room or Anti-Foul Play)
                var ivs = mon.BaseIvs.Count > 0 ? mon.BaseIvs : mon.EffectiveIvs;
                if ((ivs.GetValueOrDefault("speed") == 0 || ivs.GetValueOrDefault("attack") == 0) && mon.PerfectIvCount >= 3)
                {
                    mon.Verdict = "KEEP";
                    mon.Reason = $"Specialized IV Set (0 Speed/Atk + {mon.PerfectIvCount}x31)";
                    keepList.Add(mon);
                    continue;
                }

                // Rule 6: Battle-Ready / Fully EV Trained
                if (mon.TotalEvs >= 500)
                {
                    mon.Verdict = "KEEP";
                    mon.Reason = $"EV Trained ({mon.TotalEvs}/510 EVs)";
                    keepList.Add(mon);
                    continue;
                }


                // Rule 7: Verify if it is a Legendary/Mythical/Paradox/Ultrabeast
                if (IsProtectedSpecies(mon.Species))
                {
                    mon.Verdict = "KEEP";
                    mon.Reason = "Legendary/Mythical/Paradox/Ultrabeast";
                    keepList.Add(mon);
                    continue;
                }

                // Rule 8: Verify if it has G-Max or D-Max factor.
                if (mon.HasGigantamaxFactor)
                {
                    mon.Verdict = "KEEP";
                    mon.Reason = "Has Gigantamax Factor";
                    keepList.Add(mon);
                    continue;
                }
                else if (mon.HasDynamaxFactor)
                {
                    mon.Verdict = "KEEP";
                    mon.Reason = "Has Dynamax Factor";
                    keepList.Add(mon);
                    continue;
                }

                // Rule 9: Rare Variants
                //Disabled Shiny as "rare" because it is easy to get those in Pokemania.
                //Instead, verify if it is a shiny and F3+ Ivs.
                if (mon.Shiny && mon.PerfectIvCount >= 3)
                {
                    mon.Verdict = "KEEP";
                    mon.Reason = $"Shiny F{mon.PerfectIvCount} Pokémon";
                    keepList.Add(mon);
                    continue;
                }

                // Rule 10: Hidden Ability Holders (valuable for breeding pass-down)
                if (mon.HasHiddenAbility)
                {
                    mon.Verdict = "KEEP";
                    mon.Reason = $"Hidden Ability ({mon.Ability})";
                    keepList.Add(mon);
                    continue;
                }

                // Rule 11: Breeding Ditto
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

                // Rule 12: Alpha Specimens
                if (mon.IsAlpha)
                {
                    mon.Verdict = "REVIEW";
                    mon.Reason = "Alpha Specimen";
                    reviewList.Add(mon);
                    continue;
                }

                // Rule 13: Earned Marks
                if (!string.IsNullOrWhiteSpace(mon.EarnedMarks) && !mon.EarnedMarks.Equals("None", StringComparison.OrdinalIgnoreCase))
                {
                    mon.Verdict = "REVIEW";
                    mon.Reason = $"Earned Mark ({mon.EarnedMarks})";
                    reviewList.Add(mon);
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

            CalcularTotalPools(speciesPool,ref totalPools);

            Console.WriteLine($"O total avaliado antes da triagem de réplicas é de: {totalPools} Species Pools de {pokemonList.Count} ");

            // TO FIX - Duplicate Resolution
            foreach (var (speciesKey, candidates) in speciesPool)
            {

                if (!IsProtectedSpecies(candidates.First().Species))
                {
                    var ranked = candidates
                        //redo this. classify by gender and ivs (specialized by role.)
                        //create "trade/sell" list
                        //.OrderByDescending(m => m.HasBeneficialOriginalNature)
                        .OrderByDescending(m => m.PerfectIvCount)
                        //.ThenByDescending(m => m.TotalIvSum)
                        //.ThenByDescending(m => m.Level)
                        .ToList();

                    int toAnalyze = -1;

                    List <CobblemonInstance> checkRanks = ranked;

                    //var dexReps = ranked.Take(maxSpeciesDuplicates);
                    //var surplus = ranked.Skip(maxSpeciesDuplicates);

                    //List <CobblemonInstance> revReps = ResolveBestPokemon(ref checkRanks);
                    List<CobblemonInstance> revReps = ResolveTopOrder(ref checkRanks, ref toAnalyze);

                    List<CobblemonInstance> dexReps = new List<CobblemonInstance>();

                    //Implement -> "in case of only males or females, bestPairLimit is only 1.
                    int bestPairLimit = 2;
                    if (toAnalyze == 2)
                    {
                        bool flagHasFemale = false;
                        bool flagHasMale = false;

                        foreach (CobblemonInstance pokemon in revReps)
                        {
                            if (pokemon.Gender.Equals("male"))
                            {
                                flagHasMale = true;
                            }

                            if (pokemon.Gender.Equals("female"))
                            {
                                flagHasFemale = true;
                            }

                            if (flagHasFemale && flagHasMale)
                            {
                                break;
                            }
                        }

                        if (flagHasFemale ^ flagHasMale)
                        {
                            bestPairLimit = 1;
                        }

                    }
                    else
                    {
                        //genderless
                        bestPairLimit = 1;
                    }

                    for (int i = 0; i < revReps.Count; i++)
                    {
                        if (bestPairLimit > 0)
                        {
                            dexReps.Add(revReps[i]);
                            revReps.Remove(revReps[i]);
                            bestPairLimit--;
                            i = -1;
                        }
                        else
                        {
                            break;
                        }
                    }    
                
                    var surplus = checkRanks;
                    //var surplus = ResolveSurplusPokemon(ref checkRanks);


                    foreach (var rep in dexReps)
                    {
                        rep.Verdict = "KEEP";
                        rep.Reason = $"Living Dex Best {rep.Gender} Specimen";
                        keepList.Add(rep);
                    }

                    foreach (var rep in revReps)
                    {
                        rep.Verdict = "REVIEW";
                        rep.Reason = $"TOP Species Specimen";
                        reviewList.Add(rep);
                    }

                    foreach (var candidate in surplus)
                    {
                        if (candidate.PerfectIvCount > 3 && !(candidate.IsUnbreedable) && candidate.Level < 75)
                        {
                            candidate.Verdict = "REVIEW";
                            candidate.Reason = $"Breedject or old alpha F{candidate.PerfectIvCount} Pokémon";
                            reviewList.Add(candidate);

                        } else if (candidate.Level == 75 && candidate.PerfectIvCount >= 3 && !(candidate.IsUnbreedable))
                        {
                            //Raid Pokemon
                            candidate.Verdict = "REVIEW";
                            candidate.Reason = $"Breedable F{candidate.PerfectIvCount} Raid Pokémon";
                            reviewList.Add(candidate);
                        }
                        else if (candidate.PerfectIvCount >= 3 && !(candidate.IsUnbreedable))
                        {
                            candidate.Verdict = "REVIEW";
                            candidate.Reason = $"Viable Breeder (F{candidate.PerfectIvCount})";
                            reviewList.Add(candidate);
                        }
                        else if (candidate.IsUnbreedable)
                        {
                            candidate.Verdict = "RELEASE";
                            candidate.Reason = $"Unbreedable (F{candidate.PerfectIvCount})";
                            releaseList.Add(candidate);
                        }
                        else
                        {
                            candidate.Verdict = "RELEASE";
                            candidate.Reason = $"Redundant Duplicate (F{candidate.PerfectIvCount})";
                            releaseList.Add(candidate);
                        }
                    }
                }

            }

            return (keepList, reviewList, releaseList);
        }

        private static List<CobblemonInstance> ResolveTopOrder(ref List<CobblemonInstance> ranked, ref int toAnalyze)
        {

            //female - male order resolution

            List<CobblemonInstance> orderedList = new List<CobblemonInstance>();
            List<CobblemonInstance> topPokemonList = new List<CobblemonInstance>();

            string lastGender = "male";

            ResolveGenderCapture(ranked.First().Gender, ref toAnalyze);

            int limitTopOrder = toAnalyze * 3;

                if (toAnalyze == 1)
                {
                    //Genderless order
                    for (int i = 0; i < ranked.Count; i++)
                    {
                        if(topPokemonList.Count < limitTopOrder)
                        {
                            topPokemonList.Add(ranked.First());
                            ranked.Remove(ranked.First());
                            i = -1;
                        }
                        else 
                        {
                            orderedList.Add(ranked.First());
                            ranked.Remove(ranked.First());
                        }
                    }
                }
                else
                {

                    bool flagTopPokemonListFull = false;

                    // Female / Male order
                    for (int i = 0; i < ranked.Count; i++)
                    {

                        //If didnt fill topPokemonList yet
                        if (!flagTopPokemonListFull)
                        {
                            if (ranked[i].Gender != lastGender)
                            {
                                lastGender = ranked[i].Gender;
                                topPokemonList.Add(ranked[i]);
                                ranked.Remove(ranked[i]);
                                i = -1;
                        }
                        }
                        else
                        {
                            orderedList.Add(ranked.First());
                            ranked.Remove(ranked.First());
                        }

                        flagTopPokemonListFull = (topPokemonList.Count == limitTopOrder);

                    }

                    if (flagTopPokemonListFull == false)
                    {
                        for (int i = 0; i < ranked.Count; i++)
                        {

                            //If didnt fill topPokemonList yet
                            if (!flagTopPokemonListFull)
                            {
                                topPokemonList.Add(ranked[i]);
                                ranked.Remove(ranked[i]);
                                i = -1;
                            }
                            else
                            {
                                orderedList.Add(ranked.First());
                                ranked.Remove(ranked.First());
                                i = -1;
                            }

                            flagTopPokemonListFull = (topPokemonList.Count == limitTopOrder);

                        }
                    }
                }

            ranked = orderedList;

            return topPokemonList;
        }

        private static void CalcularTotalPools(
            Dictionary<string, List<CobblemonInstance>> speciesPool, ref int totalPools)
        {
            foreach (var item in speciesPool)
            {
                totalPools += item.Value.Count;
            }
        }

        //private static List<CobblemonInstance> ResolveBestPokemon(ref List<CobblemonInstance> ranked)
        //{
        //    // Implementation for resolving best Pokémon

        //    int toAnalyze = -1;

        //    ResolveGenderCapture(ranked.First().Gender, ref toAnalyze);

        //    var resultBestPokemon = new List<CobblemonInstance>();
        //    var resultF6Pkmn = new List<CobblemonInstance>();
        //    var result0AtkPkmn = new List<CobblemonInstance>();
        //    var result0SpePkmn = new List<CobblemonInstance>();
        //    var resultRemainingPkmn = new List<CobblemonInstance>();
        //    var resultRemainingCouples = new List<CobblemonInstance>();
        //    List<string> gendersCaught = new List<string>();
        //    int totalPokemon = toAnalyze * 3; //3 is the number of protected pokemon, being 1st f6, 2nd f5 0atk and 3rd f5 0spe.
        //    List<int> indexesToRemove = new List<int>();

        //    //F6
        //    foreach (var mon in ranked)
        //    {
        //        if ((!mon.HasSkin) && (!mon.IsUnbreedable) && mon.FertilityStatus.Equals("Breedable"))
        //        {
        //            //Captures Breedable F6 Specimen or Couple
        //            if (mon.PerfectIvCount == 6)
        //            {
        //                if (!(gendersCaught.Contains(mon.Gender)))
        //                {
        //                    resultBestPokemon.Add(mon);
        //                    resultF6Pkmn.Add(mon);
        //                    indexesToRemove.Add(ranked.IndexOf(mon));
        //                    gendersCaught.Add(mon.Gender);
        //                    totalPokemon -= 1;
        //                }

        //                if (toAnalyze == 1)
        //                {
        //                    if (gendersCaught.Count == 1)
        //                    {}
        //                        break;
        //                    }
        //                }
        //                else
        //                {
        //                    if (gendersCaught.Count == 2)
        //                    {
        //                        break;
        //                    }
        //                }

        //            }

        //        }


        //    //Retira os pokémon selecionados.
        //    foreach (CobblemonInstance pokemon in resultF6Pkmn)
        //    {
        //        ranked.Remove(pokemon);
        //    }

        //    //reset genders to check
        //    gendersCaught = new List<string>();

        //    //F5 0Atk
        //    foreach (var mon in ranked)
        //    {
        //        if ((!mon.HasSkin) && (!mon.IsUnbreedable) && mon.FertilityStatus.Equals("Breedable"))
        //        {
        //            //Captures Breedable F5 0atk Specimen or Couple
        //            if (mon.atk_iv == 0)
        //            {
        //                if (!(gendersCaught.Contains(mon.Gender)))
        //                {
        //                    resultBestPokemon.Add(mon);
        //                    result0AtkPkmn.Add(mon);
        //                    indexesToRemove.Add(ranked.IndexOf(mon));
        //                    gendersCaught.Add(mon.Gender);
        //                    totalPokemon -= 1;
        //                }

        //                if (toAnalyze == 1)
        //                {
        //                    if (gendersCaught.Count == 1)
        //                    {
        //                        break;
        //                    }
        //                }
        //                else
        //                {
        //                    if (gendersCaught.Count == 2)
        //                    {
        //                        break;
        //                    }
        //                }
        //            }

        //        }
        //    }

        //    //Retira os pokémon selecionados.
        //    foreach (CobblemonInstance pokemon in result0AtkPkmn)
        //    {
        //        ranked.Remove(pokemon);
        //    }

        //    //reset genders to check
        //    gendersCaught = new List<string>();

        //    //F5 0Spe
        //    foreach (var mon in ranked)
        //    {
        //        if ((!mon.HasSkin) && (!mon.IsUnbreedable) && mon.FertilityStatus.Equals("Breedable"))
        //        {
        //            //Captures Breedable F5 0spe Couple
        //            if (mon.spe_iv == 0)
        //            {
        //                if (!(gendersCaught.Contains(mon.Gender)))
        //                {
        //                    resultBestPokemon.Add(mon);
        //                    result0SpePkmn.Add(mon);
        //                    indexesToRemove.Add(ranked.IndexOf(mon));
        //                    gendersCaught.Add(mon.Gender);
        //                    totalPokemon -= 1;
        //                }

        //                if (toAnalyze == 1)
        //                {
        //                    if (gendersCaught.Count == 1)
        //                    {
        //                        break;
        //                    }
        //                }
        //                else
        //                {
        //                    if (gendersCaught.Count == 2)
        //                    {
        //                        break;
        //                    }
        //                }
        //            }

        //        }
        //    }

        //    //Retira os pokémon selecionados.
        //    foreach (CobblemonInstance pokemon in result0SpePkmn)
        //    {
        //        ranked.Remove(pokemon);
        //    }

        //    //reset genders to check
        //    gendersCaught = new List<string>();

        //    //Se não pegar 3 ou 6, Pega os melhores faltantes
        //    if (resultBestPokemon.Count != totalPokemon)
        //    {
        //        totalPokemon -= resultBestPokemon.Count;

        //        if (toAnalyze == 2)
        //        {
        //            int countMale = 0;
        //            int countFemale = 0;
        //            int remainingCouples = 0;

        //            foreach (CobblemonInstance pokemon in resultBestPokemon)
        //            {
        //                if (pokemon.Gender == "Male")
        //                {
        //                    countMale++;
        //                }
        //                else
        //                {
        //                    countFemale++;
        //                }

        //            }

        //            remainingCouples = (int)(totalPokemon / 2);

        //            if (countMale > countFemale)
        //            {
        //                //hasMoreMales = true;
        //                gendersCaught.Add("Male");
        //            }
        //            else if(countFemale > countMale)
        //            {
        //                //hasMoreFemales = true;
        //                gendersCaught.Add("Female");
        //            }

        //            //Insere o Pokémon do gênero "Faltante"
        //            foreach (var mon in ranked)
        //            {
        //                if ((!mon.HasSkin) && (!mon.IsUnbreedable) && mon.FertilityStatus.Equals("Breedable"))
        //                {
        //                    {
        //                        if (!(gendersCaught.Contains(mon.Gender)))
        //                        {
        //                            resultBestPokemon.Add(mon);
        //                            resultRemainingPkmn.Add(mon);
        //                            indexesToRemove.Add(ranked.IndexOf(mon));
        //                            gendersCaught.Add(mon.Gender);
        //                            totalPokemon -= 1;
        //                        }

        //                        if (gendersCaught.Count == 2)
        //                        {
        //                            break;
        //                        }

        //                    }
        //                }

        //            }

        //            //Retira os pokémon selecionados.
        //            foreach (CobblemonInstance pokemon in resultRemainingPkmn)
        //            {
        //                ranked.Remove(pokemon);
        //            }

        //            //for each couple
        //            for (int i = 0; i < remainingCouples; i++)
        //            {
        //                //reset genders to check
        //                gendersCaught = new List<string>();

        //                foreach (var mon in ranked)
        //                {
        //                    if ((!mon.HasSkin) && (!mon.IsUnbreedable) && mon.FertilityStatus.Equals("Breedable"))
        //                    {
        //                        {
        //                            if (!(gendersCaught.Contains(mon.Gender)))
        //                            {
        //                                resultBestPokemon.Add(mon);
        //                                resultRemainingCouples.Add(mon);
        //                                indexesToRemove.Add(ranked.IndexOf(mon));
        //                                gendersCaught.Add(mon.Gender);
        //                                totalPokemon -= 1;
        //                            }

        //                            if (gendersCaught.Count == 2)
        //                            {
        //                                break;
        //                            }

        //                        }
        //                    }

        //                }

        //                //Retira os pokémon selecionados.
        //                foreach (CobblemonInstance pokemon in resultRemainingCouples)
        //                {
        //                    ranked.Remove(pokemon);
        //                }

        //            }

        //        }
        //        else
        //        {
        //            foreach (var mon in ranked)
        //            {
        //                if ((!mon.HasSkin) && (!mon.IsUnbreedable) && mon.FertilityStatus.Equals("Breedable"))
        //                {
        //                    {
        //                        if (!(gendersCaught.Contains(mon.Gender)))
        //                        {
        //                            resultBestPokemon.Add(mon);
        //                            resultRemainingPkmn.Add(mon);
        //                            indexesToRemove.Add(ranked.IndexOf(mon));
        //                            gendersCaught.Add(mon.Gender);
        //                            totalPokemon -= 1;
        //                        }

        //                        if (resultRemainingPkmn.Count == totalPokemon)
        //                        {
        //                            break;
        //                        }

        //                    }
        //                }

        //            }                    

        //            //Retira os pokémon selecionados.
        //            foreach (CobblemonInstance pokemon in resultRemainingPkmn)
        //            {
        //                ranked.Remove(pokemon);
        //            }

        //        }

        //    }

        //    return resultBestPokemon;
        //}

        private static void ResolveGenderCapture(string gender, ref int toAnalyze)
        {
            if (gender.Equals("Genderless"))
            {
                toAnalyze = 1;
            }
            else
            {
                toAnalyze = 2;
            }
        }

        //private static List<CobblemonInstance> ResolveNichePokemon(ref List<CobblemonInstance> ranked)
        //{
        //    // Implementation for resolving niche Pokémon
        //    var resultNichePokemon = new List<CobblemonInstance>();

        //    //foreach (var mon in ranked)
        //    //{
        //    //    // Placeholder implementation - replace with actual logic
        //    //}

        //    return resultNichePokemon;
        //}

        //private static List<CobblemonInstance> ResolveSurplusPokemon(ref List<CobblemonInstance> ranked)
        //{
        //    // Implementation for resolving surplus Pokémon
        //    var resultSurplusPokemon = new List<CobblemonInstance>();

        //    //foreach (var mon in ranked)
        //    //{
        //    //    // Placeholder implementation - replace with actual logic
        //    //}

        //    return resultSurplusPokemon;
        //}

        public static void ExportVerdictsCsv(IEnumerable<CobblemonInstance> records, string outputPath)
        {
            var sb = new StringBuilder();

            // Header row
            sb.AppendLine("Box,Slot,UUID,Dex Number,Species,Form,Level,Gender,IsUnbreedable,FertilityStatus,Tradeable,Ability,HasHiddenAbility,IsShiny,IsAlpha,Original Nature,Minted Nature,Size,SizeUnit,SizeModifiers,Effective Scale,Scale Modifier,Base Scale,TeraType,HiddenPowerType,HasDynamaxFactor,DynamaxFactor,HasGigantamaxFactor,HasHiddenAbility,PossibleSpeciesAbilities,HasSkin,SkinType,HasHeldItem,HeldItem,IsInPasture,PerfectIvCount,BaseIvs,hpIv,atkIv,defIv,spaIv,spdIv,speIv,IvTotal,BaseEvs,hpEv,atkEv,defEv,spaEv,spdEv,speEv,EvTotal,CaughtBall,EarnedMarks,OriginalTrainer,Aspects,IsTradeable,Verdict,Reason");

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
                    EscapeCsv(r.dexNumber),
                    EscapeCsv(Capitalize(r.Species)),
                    EscapeCsv(r.Form),
                    r.Level,
                    EscapeCsv(Capitalize(r.Gender)),
                    r.IsUnbreedable,
                    EscapeCsv(Capitalize(r.FertilityStatus)),
                    r.IsTradeable,
                    EscapeCsv(r.Ability),
                    r.HasHiddenAbility,
                    r.Shiny,
                    r.IsAlpha,
                    EscapeCsv(r.OriginalNature),
                    EscapeCsv(r.Nature),
                    EscapeCsv(r.Size),
                    EscapeCsv(r.SizeUnit),
                    EscapeCsv(r.SizeModifiers),
                    EscapeCsv(r.effective_scale),
                    EscapeCsv(r.scale_modifier),
                    EscapeCsv(r.base_scale),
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
                    r.hp_iv,
                    r.atk_iv,
                    r.def_iv,
                    r.spa_iv,
                    r.spd_iv,
                    r.spe_iv,
                    r.TotalIvSum,
                    r.trueEvs,
                    r.hp_ev,
                    r.atk_ev,
                    r.def_ev,
                    r.spa_ev,
                    r.spd_ev,
                    r.spe_ev,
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