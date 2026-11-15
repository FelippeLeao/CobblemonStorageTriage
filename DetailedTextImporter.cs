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
                Slot = isPartyExport ? index : (index % 30),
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
                else if (line.StartsWith("Shiny:"))
                {
                    mon.Shiny = line["Shiny:".Length..].Trim().Equals("Yes", StringComparison.OrdinalIgnoreCase);
                }
                else if (line.StartsWith("Alpha:"))
                {
                    mon.IsAlpha = line["Alpha:".Length..].Trim().Equals("Yes", StringComparison.OrdinalIgnoreCase);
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
                    mon.HasGigantamaxFactor = line.Contains("Gigantamax Factor: Yes", StringComparison.OrdinalIgnoreCase);
                }
                else if (line.StartsWith("Caught Ball:"))
                {
                    mon.CaughtBall = line["Caught Ball:".Length..].Trim();
                }
                else if (line.StartsWith("Earned Marks:"))
                {
                    mon.EarnedMarks = line["Earned Marks:".Length..].Trim();
                }
                else if (line.StartsWith("EVs:"))
                {
                    // Format: "EVs: 248 HP / 16 Atk / 246 Def / 0 SpA / 0 SpD / 0 Spe (Total: 510/510)"
                    var evMatch = Regex.Match(line, @"\(Total:\s*(\d+)/");
                    if (evMatch.Success && int.TryParse(evMatch.Groups[1].Value, out int totalEvs))
                        mon.TotalEvs = totalEvs;
                }
                else if (line.StartsWith("Effective IVs:"))
                {
                    mon.EffectiveIvs = ParseStatSpread(line["Effective IVs:".Length..]);
                }
                else if (line.StartsWith("Base IVs:"))
                {
                    mon.BaseIvs = ParseStatSpread(line["Base IVs:".Length..]);
                }
                else if (line.StartsWith("Aspects:"))
                {
                    mon.HasSkin = line.Contains("skin", StringComparison.OrdinalIgnoreCase);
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