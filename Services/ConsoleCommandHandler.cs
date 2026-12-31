using System;
using System.Globalization;
using MultiplySkillMasteryXP.Patches;
using StardewModdingAPI;
using StardewModdingAPI.Utilities;
using StardewValley;

namespace MultiplySkillMasteryXP.Services
{
    /// <summary>Handles SMAPI console commands for inspecting and updating Multiply Skill & Mastery XP settings.</summary>
    internal sealed class ConsoleCommandHandler
    {
        private readonly IModHelper Helper;
        private readonly IMonitor Monitor;
        private readonly ConfigManager ConfigManager;
        private readonly PerScreen<ExperienceAccumulator> Accumulator;

        public ConsoleCommandHandler(
            IModHelper helper,
            IMonitor monitor,
            ConfigManager configManager,
            PerScreen<ExperienceAccumulator> accumulator
        )
        {
            this.Helper = helper;
            this.Monitor = monitor;
            this.ConfigManager = configManager;
            this.Accumulator = accumulator;
        }

        public void Register()
        {
            this.Helper.ConsoleCommands.Add(
                "expm_status",
                "Shows the current Multiply Skill & Mastery XP configuration, multiplayer sync state, and current skill/Mastery XP.",
                this.OnStatusCommand
            );
            this.Helper.ConsoleCommands.Add(
                "expm_set",
                "Updates multipliers or toggles. Usage: expm_set <value> | expm_set <farming|fishing|foraging|mining|combat|mastery> <value|on|off> | expm_set books <on|off> | expm_set year [1|2|3 <val> | <y1> <y2> <y3>] | expm_set global",
                this.OnSetCommand
            );
            this.Helper.ConsoleCommands.Add(
                "expm_reload",
                "Reloads config.json from disk and syncs to connected farmhands if hosting.",
                this.OnReloadCommand
            );
        }

        private void OnStatusCommand(string command, string[] args)
        {
            this.ConfigManager.LogCurrentStatus(LogLevel.Info);

            if (!Context.IsWorldReady || Game1.player is null)
                return;

            Farmer player = Game1.player;
            ExperienceAccumulator acc = this.Accumulator.Value;

            string FormatSkillProgress(string label, int skillId)
            {
                SkillProgressInfo info = ExperienceProgressCalculator.GetSkillProgress(player, skillId, acc.GetSkillRemainder(skillId));
                string remText = info.FractionalRemainder > 0.001d
                    ? $"+{info.FractionalRemainder.ToString("0.##", CultureInfo.InvariantCulture)}"
                    : string.Empty;

                return info.IsMaxLevel
                    ? $"{label} Lv.{info.BaseLevel} ({info.CurrentTotalXp}{remText} XP, max)"
                    : $"{label} Lv.{info.BaseLevel} ({info.CurrentTotalXp}{remText} XP, {info.RemainingXp} to Lv.{info.NextLevel})";
            }

            MasteryProgressInfo mastery = ExperienceProgressCalculator.GetMasteryProgress(
                player,
                Game1.stats.Get(ExperiencePatches.MasteryExpStatKey),
                acc.GetMasteryRemainder()
            );
            string masteryRemText = mastery.FractionalRemainder > 0.001d
                ? $"+{mastery.FractionalRemainder.ToString("0.##", CultureInfo.InvariantCulture)}"
                : string.Empty;
            string masteryState = !mastery.IsUnlocked
                ? $"locked ({mastery.CompletedSkillsCount}/5 skills at Lv.10, {mastery.RemainingSkillXpToUnlock} skill XP left)"
                : mastery.IsMaxLevel
                    ? $"Lv.{mastery.CurrentLevel}/5 ({mastery.CurrentTotalXp}{masteryRemText} XP, max)"
                    : $"Lv.{mastery.CurrentLevel}/5 ({mastery.CurrentTotalXp}{masteryRemText} XP, {mastery.RemainingXp} to Lv.{mastery.NextLevel})";

            this.Monitor.Log(
                $"Player progress — {FormatSkillProgress("Farming", Farmer.farmingSkill)}, " +
                $"{FormatSkillProgress("Fishing", Farmer.fishingSkill)}, " +
                $"{FormatSkillProgress("Foraging", Farmer.foragingSkill)}, " +
                $"{FormatSkillProgress("Mining", Farmer.miningSkill)}, " +
                $"{FormatSkillProgress("Combat", Farmer.combatSkill)} | Mastery: {masteryState}.",
                LogLevel.Info
            );
        }

        private void OnSetCommand(string command, string[] args)
        {
            if (this.ConfigManager.RejectIfFarmhandControlled())
                return;

            ModConfig local = this.ConfigManager.LocalConfig;

            if (args.Length == 1 && args[0].Equals("global", StringComparison.OrdinalIgnoreCase))
            {
                local.UseSkillMultipliers = false;
                local.UseYearScaling = false;
                this.ConfigManager.SaveAndBroadcastLocalConfig();
                this.ConfigManager.LogCurrentStatus(LogLevel.Info);
                return;
            }

            if (args.Length == 1 && args[0].Equals("year", StringComparison.OrdinalIgnoreCase))
            {
                local.UseYearScaling = true;
                local.UseSkillMultipliers = false;
                this.ConfigManager.SaveAndBroadcastLocalConfig();
                this.ConfigManager.LogCurrentStatus(LogLevel.Info);
                return;
            }

            if (args.Length == 1 && TryParseMultiplier(args[0], out float globalValue))
            {
                local.ExperienceMultiplier = ConfigManager.ClampMultiplier(globalValue);
                local.UseSkillMultipliers = false;
                local.UseYearScaling = false;
                this.ConfigManager.SaveAndBroadcastLocalConfig();
                this.ConfigManager.LogCurrentStatus(LogLevel.Info);
                return;
            }

            if (args.Length == 2 && args[0].Equals("books", StringComparison.OrdinalIgnoreCase) && TryParseBool(args[1], out bool booksEnabled))
            {
                local.MultiplySkillBooks = booksEnabled;
                this.ConfigManager.SaveAndBroadcastLocalConfig();
                this.ConfigManager.LogCurrentStatus(LogLevel.Info);
                return;
            }

            if (args.Length == 3 && args[0].Equals("year", StringComparison.OrdinalIgnoreCase) && TryParseMultiplier(args[2], out float yearValue))
            {
                float clamped = ConfigManager.ClampMultiplier(yearValue);
                switch (args[1].ToLowerInvariant())
                {
                    case "1":
                    case "y1":
                        local.Year1Multiplier = clamped;
                        break;
                    case "2":
                    case "y2":
                        local.Year2Multiplier = clamped;
                        break;
                    case "3":
                    case "3+":
                    case "y3":
                    case "y3+":
                        local.Year3PlusMultiplier = clamped;
                        break;
                    default:
                        this.Monitor.Log("Unknown year tier. Use '1', '2', or '3'.", LogLevel.Warn);
                        return;
                }

                local.UseYearScaling = true;
                local.UseSkillMultipliers = false;
                this.ConfigManager.SaveAndBroadcastLocalConfig();
                this.ConfigManager.LogCurrentStatus(LogLevel.Info);
                return;
            }

            if (args.Length == 4 && args[0].Equals("year", StringComparison.OrdinalIgnoreCase) &&
                TryParseMultiplier(args[1], out float y1) &&
                TryParseMultiplier(args[2], out float y2) &&
                TryParseMultiplier(args[3], out float y3))
            {
                local.Year1Multiplier = ConfigManager.ClampMultiplier(y1);
                local.Year2Multiplier = ConfigManager.ClampMultiplier(y2);
                local.Year3PlusMultiplier = ConfigManager.ClampMultiplier(y3);
                local.UseYearScaling = true;
                local.UseSkillMultipliers = false;
                this.ConfigManager.SaveAndBroadcastLocalConfig();
                this.ConfigManager.LogCurrentStatus(LogLevel.Info);
                return;
            }

            if (args.Length == 2 && TryParseBool(args[1], out bool toggleValue))
            {
                switch (args[0].ToLowerInvariant())
                {
                    case "farming":
                        local.IncludeFarming = toggleValue;
                        break;
                    case "fishing":
                        local.IncludeFishing = toggleValue;
                        break;
                    case "foraging":
                        local.IncludeForaging = toggleValue;
                        break;
                    case "mining":
                        local.IncludeMining = toggleValue;
                        break;
                    case "combat":
                        local.IncludeCombat = toggleValue;
                        break;
                    case "mastery":
                        local.IncludeMastery = toggleValue;
                        break;
                    default:
                        this.Monitor.Log("Unknown target. Use 'farming', 'fishing', 'foraging', 'mining', 'combat', 'mastery', or 'books'.", LogLevel.Warn);
                        return;
                }

                this.ConfigManager.SaveAndBroadcastLocalConfig();
                this.ConfigManager.LogCurrentStatus(LogLevel.Info);
                return;
            }

            if (args.Length == 2 && TryParseMultiplier(args[1], out float skillValue))
            {
                float clamped = ConfigManager.ClampMultiplier(skillValue);
                switch (args[0].ToLowerInvariant())
                {
                    case "farming":
                        local.FarmingMultiplier = clamped;
                        break;
                    case "fishing":
                        local.FishingMultiplier = clamped;
                        break;
                    case "foraging":
                        local.ForagingMultiplier = clamped;
                        break;
                    case "mining":
                        local.MiningMultiplier = clamped;
                        break;
                    case "combat":
                        local.CombatMultiplier = clamped;
                        break;
                    case "mastery":
                        local.MasteryMultiplier = clamped;
                        break;
                    default:
                        this.Monitor.Log("Unknown target. Use 'farming', 'fishing', 'foraging', 'mining', 'combat', or 'mastery'.", LogLevel.Warn);
                        return;
                }

                local.UseSkillMultipliers = true;
                local.UseYearScaling = false;
                this.ConfigManager.SaveAndBroadcastLocalConfig();
                this.ConfigManager.LogCurrentStatus(LogLevel.Info);
                return;
            }

            this.Monitor.Log(
                $"Usage: expm_set <{ConfigManager.MinMultiplier:0.##}-{ConfigManager.MaxMultiplier:0.##}> | expm_set <farming|fishing|foraging|mining|combat|mastery> <val|on|off> | expm_set books <on|off> | expm_set year [1|2|3 <val> | <y1> <y2> <y3>] | expm_set global",
                LogLevel.Info
            );
        }

        private void OnReloadCommand(string command, string[] args)
        {
            if (this.ConfigManager.RejectIfFarmhandControlled())
                return;

            this.ConfigManager.ReloadLocalConfig();
            this.Monitor.Log("Reloaded config.json from disk.", LogLevel.Info);
            this.ConfigManager.LogCurrentStatus(LogLevel.Info);
        }

        private static bool TryParseMultiplier(string raw, out float value)
        {
            string normalized = raw.Trim().TrimStart('x', 'X').Replace(',', '.');
            return float.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                && float.IsFinite(value);
        }

        private static bool TryParseBool(string raw, out bool value)
        {
            switch (raw.Trim().ToLowerInvariant())
            {
                case "on":
                case "true":
                case "yes":
                case "1":
                    value = true;
                    return true;
                case "off":
                case "false":
                case "no":
                case "0":
                    value = false;
                    return true;
                default:
                    value = false;
                    return false;
            }
        }
    }
}
