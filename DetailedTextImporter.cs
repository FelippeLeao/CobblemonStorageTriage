using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace CobblemonStorageTriage
{
    public static class DetailedTextImporter
    {
        public static List<CobblemonInstance> ImportFromFile(string filePath, bool isPartyExport = false)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException($"Export file not found: {filePath}");

            string content = File.ReadAllText(filePath, Encoding.UTF8);
            return ParseDetailedExport(content, isPartyExport);
        }

        public static List<CobblemonInstance> ParseDetailedExport(string content, bool isPartyExport = false)
        {
            var list = new List<CobblemonInstance>();

            // Split blocks whenever a header banner (====\nName\n====) appears
            var blockMatches = Regex.Matches(
                content,
                @"={20,}\r?\n(?<header>[^\r\n]+)\r?\n={20,}\r?\n(?<body>[\s\S]*?)(?=\r?\n={20,}\r?\n[^\r\n]+\r?\n={20,}|\z)"
            );

            int index = 0;
            foreach (Match match in blockMatches)
            {
                string body = match.Groups["body"].Value;
                var instance = ParseSingleBlock(body, index++, isPartyExport);
                list.Add(instance);
            }

            return list;
        }

        private static CobblemonInstance ParseSingleBlock(string body, int index, bool isPartyExport)
        {
            var mon = new CobblemonInstance
            {
                Box = isPartyExport ? 0 : (index / 30) + 1,
                Slot = isPartyExport ? index : (index % 30) + 1,
                IsParty = isPartyExport
            };

            var lines = body.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries)
                            .Select(l => l.Trim());

            foreach (var line in lines)
            {
                if (line.StartsWith("---")) continue;

                if (line.StartsWith("UUID:"))
                {
                    mon.Uuid = line["UUID:".Length..].Trim();
                }else if(line.StartsWith("Pokedex:"))
                {
                    mon.dexNumber = line["Pokedex: #".Length..].Trim();
                }
                else if (line.StartsWith("Species:"))
                {
                    // Format: "Species: Donphan (Form: Normal, Showdown: Donphan)"
                    var spMatch = Regex.Match(line, @"^Species:\s*(?<sp>[^(]+)\s*\(Form:\s*(?<form>[^,]+)");
                    if (spMatch.Success)
                    {
                        mon.Species = spMatch.Groups["sp"].Value.Trim().ToLowerInvariant();
                        mon.Form = spMatch.Groups["form"].Value.Trim();
                    }
                    else
                    {
                        mon.Species = line["Species:".Length..].Trim().ToLowerInvariant();
                    }
                }
                else if (line.StartsWith("Level:"))
                {
                    // Format: "Level: 100 (Experience: 1000000, ...)"
                    var lvlMatch = Regex.Match(line, @"^Level:\s*(\d+)");
                    if (lvlMatch.Success && int.TryParse(lvlMatch.Groups[1].Value, out int lvl))
                        mon.Level = lvl;
                }
                else if (line.StartsWith("Gender:"))
                {
                    mon.Gender = line["Gender:".Length..].Trim().ToLowerInvariant();
                }
                else if (line.StartsWith("Shiny:"))
                {
                    mon.Shiny = line["Shiny:".Length..].Trim().Equals("Yes", StringComparison.OrdinalIgnoreCase);
                }
                else if (line.StartsWith("Alpha:"))
                {
                    mon.IsAlpha = line["Alpha:".Length..].Trim().Equals("Yes", StringComparison.OrdinalIgnoreCase);
                }
                else if (line.StartsWith("Skin:"))
                {
                    mon.HasSkin = line["Skin:".Length..].Trim().Equals("Yes", StringComparison.OrdinalIgnoreCase);
                }
                else if (line.StartsWith("Skin type:")) 
                { 
                    mon.SkinType = line["Skin type:".Length..].Trim().ToLowerInvariant();
                }
                else if (line.StartsWith("Unbreedable:"))
                {
                    mon.IsUnbreedable = line["Unbreedable:".Length..].Trim().Equals("Yes", StringComparison.OrdinalIgnoreCase);
                }
                else if (line.StartsWith("Fertility status:"))
                {
                    mon.FertilityStatus = line["Fertility status:".Length..].Trim().ToLowerInvariant();
                }
                else if (line.StartsWith("Size:"))
                {
                    mon.Size = line["Size:".Length..].Trim().ToLowerInvariant();
                    mon.SizeUnit = mon.Size.Substring(0, 3).Trim();
                    if (mon.SizeUnit.Contains("("))
                    {
                        string fixFormat = mon.SizeUnit;
                        fixFormat = fixFormat.Replace("(","");
                        fixFormat = fixFormat.Trim();
                        mon.SizeUnit = fixFormat;
                    }
                    mon.SizeModifierList = new List<string>();
                    //Sample Size variable data:
                    // M (Effective Scale: 1.00x, Scale Modifier: 1.00x, Base Scale: 0.90x)
                    // XL (Effective Scale: 2.00x, Scale Modifier: 2.00x, Base Scale: 1.00x)
                    int firstParenthesisIndex = mon.Size.IndexOf('(');
                    string modifiers = mon.Size.Substring(firstParenthesisIndex+1);
                    modifiers = modifiers[..^1]; //removes the last parenthesis.
                    mon.SizeModifierList = modifiers.Split(',').ToList();
                    mon.SizeModifiers = modifiers;
                    for (int i = 0; i < mon.SizeModifierList.Count; i++)
                    {
                        if (i > 0)
                        {
                            mon.SizeModifierList[i] = mon.SizeModifierList[i].Substring(1);
                        }                        
                    }
                    
                    for (int i = 0; i < mon.SizeModifierList.Count; i++)
                    {
                        string modifier_text = "";
                        if (i==0)
                        {
                            modifier_text = mon.SizeModifierList[i];
                            modifier_text = modifier_text.Replace("effective scale: ", "");
                            modifier_text = modifier_text.Replace("x", "");
                            mon.effective_scale = modifier_text;
                        }else if (i == 1)
                        {
                            modifier_text = mon.SizeModifierList[i];
                            modifier_text = modifier_text.Replace("scale modifier: ", "");
                            modifier_text = modifier_text.Replace("x", "");
                            mon.scale_modifier = modifier_text;
                        }
                        else if(i == 2)
                        {
                            modifier_text = mon.SizeModifierList[i];
                            modifier_text = modifier_text.Replace("base scale: ", "");
                            modifier_text = modifier_text.Replace("x", "");
                            mon.base_scale = modifier_text;
                        }
                    }

                }
                else if (line.StartsWith("Tera Type:"))
                {
                    mon.TeraType = line["Tera Type:".Length..].Trim().ToLowerInvariant();
                }
                else if (line.StartsWith("Hidden Power Type:"))
                {
                    mon.HiddenPowerType = line["Hidden Power Type:".Length..].Trim().ToLowerInvariant();
                }
                else if (line.StartsWith("Ability:"))
                {
                    // Format: "Ability: Multiscale [Hidden Ability]" or "Ability: Sturdy"
                    string rawAbility = line["Ability:".Length..].Trim();
                    if (rawAbility.Contains("[Hidden Ability]", StringComparison.OrdinalIgnoreCase))
                    {
                        mon.HasHiddenAbility = true;
                        rawAbility = rawAbility.Replace("[Hidden Ability]", "", StringComparison.OrdinalIgnoreCase).Trim();
                    }
                    mon.Ability = rawAbility;
                }
                else if (line.StartsWith("Possible Species Abilities:"))
                {
                    mon.PossibleSpeciesAbilities = line["Possible Species Abilities:".Length..].Trim().ToLowerInvariant();
                }
                else if (line.StartsWith("Nature:"))
                {
                    // Format: "Nature: Impish (+Def / -SpA)"
                    string rawNature = line["Nature:".Length..].Trim();
                    mon.Nature = rawNature.Split('(')[0].Trim().ToLowerInvariant();
                }
                else if (line.StartsWith("Original Nature:"))
                {
                    // Format: "Original Nature: Quirky | Minted Nature: Impish"
                    var origMatch = Regex.Match(line, @"Original Nature:\s*([^|]+)");
                    if (origMatch.Success)
                    {
                        mon.OriginalNature = origMatch.Groups[1].Value.Trim().ToLowerInvariant();
                    }
                }
                else if (line.StartsWith("Dynamax Level:"))
                {
                    // Format: "Dynamax Level: 0/10 | Gigantamax Factor: Yes"
                    string DynamaxInfo = line["Dynamax Level:".Length..];
                    int firstPipeIndex = DynamaxInfo.IndexOf("|");
                    DynamaxInfo = DynamaxInfo.Substring(0, firstPipeIndex - 1).Trim().ToLowerInvariant();
                    mon.DynamaxFactor = DynamaxInfo;
                    mon.HasDynamaxFactor = !(DynamaxInfo.Contains("0/10", StringComparison.OrdinalIgnoreCase));
                    mon.HasGigantamaxFactor = line.Contains("Gigantamax Factor: Yes", StringComparison.OrdinalIgnoreCase);
                }
                else if (line.StartsWith("Held Item:"))
                {
                    string item = line["Held Item:".Length..];
                    int firstParenthesisIndex = item.IndexOf('(');
                    item = item.Substring(0, firstParenthesisIndex - 1).Trim().ToLowerInvariant();
                    mon.HeldItem = item;
                    mon.HasHeldItem = !(item.Equals("None", StringComparison.OrdinalIgnoreCase));
                }
                else if (line.StartsWith("Caught Ball:"))
                {
                    mon.CaughtBall = line["Caught Ball:".Length..].Trim();
                }
                else if (line.StartsWith("Original Trainer:"))
                {
                    mon.OriginalTrainer = line["Original Trainer:".Length..].Trim();
                }
                else if (line.StartsWith("Tradeable:"))
                {
                    mon.IsTradeable = line.Contains("Tradeable: Yes", StringComparison.OrdinalIgnoreCase);
                }
                else if (line.StartsWith("Earned Marks:"))
                {
                    mon.EarnedMarks = line["Earned Marks:".Length..].Trim();
                }
                else if (line.StartsWith("EVs:"))
                {
                    mon.trueEvs = line["EVs:".Length..];

                    // Format: "EVs: 248 HP / 16 Atk / 246 Def / 0 SpA / 0 SpD / 0 Spe (Total: 510/510)"
                    var evMatch = Regex.Match(line, @"\(Total:\s*(\d+)/");
                    if (evMatch.Success && int.TryParse(evMatch.Groups[1].Value, out int totalEvs))
                        mon.TotalEvs = totalEvs;

                    ResolveEvs(mon);
                }
                else if (line.StartsWith("Effective IVs:"))
                {
                    mon.EffectiveIvs = ParseStatSpread(line["Effective IVs:".Length..]);
                }
                else if (line.StartsWith("Base IVs:"))
                {
                    mon.trueIvs = line["IVs:".Length..];
                    mon.BaseIvs = ParseStatSpread(line["Base IVs:".Length..]);
                    ResolveIvs(mon);
                }
                else if (line.StartsWith("Aspects:"))
                {
                    mon.Aspects = line;
                }

                //Implement
                //IsInPasture

            }

            resolveFertileStatus(mon);

            return mon;
        }

        private static void ResolveIvs(CobblemonInstance mon)
        {
            var ivs = new List<int>();
            //" IVs: 31 HP / 25 Atk / 31 Def / 31 SpA / 1 SpD / 10 Spe (Total: 129/186)"
            var ivStringList = new List<string>();
            ivStringList = mon.trueIvs.Split("/").ToList();
            ivStringList.RemoveAt(6);

            for (int i = 0; i < ivStringList.Count; i++)
            {
                var tempStringList = new List<string>();
                tempStringList = ivStringList[i].Split(" ").ToList();
                if (i == 0)
                {
                    ivs.Add(int.Parse(tempStringList[2]));
                }
                else
                {
                    ivs.Add(int.Parse(tempStringList[1]));
                }
            }

            mon.hp_iv  = ivs[0];
            mon.atk_iv = ivs[1];
            mon.def_iv = ivs[2];
            mon.spa_iv = ivs[3];
            mon.spd_iv = ivs[4];
            mon.spe_iv = ivs[5];
        }

        private static void ResolveEvs(CobblemonInstance mon)
        {
            var evs = new List<int>();
            // Format: "EVs: 248 HP / 16 Atk / 246 Def / 0 SpA / 0 SpD / 0 Spe (Total: 510/510)"
            var evStringList = new List<string>();
            evStringList = mon.trueEvs.Split("/").ToList();
            evStringList.RemoveAt(6);

            for (int i = 0; i < evStringList.Count; i++)
            {
                var tempStringList = new List<string>();
                tempStringList = evStringList[i].Split(" ").ToList();
                evs.Add(int.Parse(tempStringList[1]));
            }

            mon.hp_ev = evs[0];
            mon.atk_ev = evs[1];
            mon.def_ev = evs[2];
            mon.spa_ev = evs[3];
            mon.spd_ev = evs[4];
            mon.spe_ev = evs[5];
        }

        private static CobblemonInstance resolveFertileStatus(CobblemonInstance mon)
        {

            if (mon.HasSkin)
            {
                if (mon.Species.Equals("blastoise") && mon.SkinType.Equals("skin-digitalexpedition"))
                {
                    if (mon.PerfectIvCount == 6)
                    {
                        mon.IsUnbreedable = false;
                        mon.FertilityStatus = "Breedable";
                    }
                    else
                    {
                        mon.IsUnbreedable = true;
                        mon.FertilityStatus = "Unbreedable";
                    }

                    //Skin manaphy and phione are always unbreedable? i think so. it needs to be verified. if they aren't, this needs
                    //to be implemented.
                }
                else
                {
                    mon.IsUnbreedable = true;
                    mon.FertilityStatus = "Unbreedable";
                }
            }
            else
            {
                if (TriageEngine.LegendarySpecies.Contains(mon.Species))
                {
                    if (mon.Species == "Phione" ||  mon.Species == "Manaphy")
                    {
                        mon.IsUnbreedable = false;
                        mon.FertilityStatus = "Breedable";
                    }
                    mon.IsUnbreedable = true;
                    mon.FertilityStatus = "Unbreedable";

                    //EVERYTHING BELOW IS A MEASURE WHILE POKEMANIA DOES NOT RETURN BREED STATUS VIA LEAUM'S COBBLE EXPORTER PROPERLY
                }else
                {
                    mon.IsUnbreedable = false;
                    mon.FertilityStatus = "Breedable";
                }
            }


            return mon;
        }

        private static Dictionary<string, int> ParseStatSpread(string statLine)
        {
            // Strips "(Total: 182/186)" and parses "31 HP / 31 Atk / 31 Def / 27 SpA / 31 SpD / 31 Spe"
            string cleanPart = statLine.Split('(')[0];
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["HP"] = "hp",
                ["Atk"] = "attack",
                ["Def"] = "defence",
                ["SpA"] = "special_attack",
                ["SpD"] = "special_defence",
                ["Spe"] = "speed"
            };

            var result = new Dictionary<string, int>
            {
                ["hp"] = 0,
                ["attack"] = 0,
                ["defence"] = 0,
                ["special_attack"] = 0,
                ["special_defence"] = 0,
                ["speed"] = 0
            };

            foreach (var segment in cleanPart.Split('/'))
            {
                var m = Regex.Match(segment.Trim(), @"^(\d+)\s+(HP|Atk|Def|SpA|SpD|Spe)$", RegexOptions.IgnoreCase);
                if (m.Success && int.TryParse(m.Groups[1].Value, out int val))
                {
                    if (map.TryGetValue(m.Groups[2].Value, out string key))
                        result[key] = val;
                }
            }

            return result;
        }
    }
}