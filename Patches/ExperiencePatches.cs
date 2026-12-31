using System;
using MultiplySkillMasteryXP.Services;
using HarmonyLib;
using StardewModdingAPI;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.Menus;
using SObject = StardewValley.Object;

namespace MultiplySkillMasteryXP.Patches
{
    /// <summary>Harmony patches that scale skill and Mastery experience gains while optionally preserving vanilla Skill Book XP.</summary>
    internal static class ExperiencePatches
    {
        public const string MasteryExpStatKey = "MasteryExp";

        private static ConfigManager? Config;
        private static PerScreen<ExperienceAccumulator>? Accumulator;
        private static IMonitor? Monitor;

        [ThreadStatic]
        private static int BookReadDepth;

        [ThreadStatic]
        private static int? PendingMasteryOverride;

        /// <summary>Applies all Harmony patches required for experience scaling. Returns false if core methods could not be resolved.</summary>
        public static bool Apply(
            Harmony harmony,
            ConfigManager configManager,
            PerScreen<ExperienceAccumulator> accumulator,
            IMonitor monitor
        )
        {
            Config = configManager;
            Accumulator = accumulator;
            Monitor = monitor;

            var gainExperienceMethod = AccessTools.Method(
                typeof(Farmer),
                nameof(Farmer.gainExperience),
                new[] { typeof(int), typeof(int) }
            );
            var statsIncrementMethod = AccessTools.Method(
                typeof(Stats),
                nameof(Stats.Increment),
                new[] { typeof(string), typeof(int) }
            );

            if (gainExperienceMethod is null || statsIncrementMethod is null)
            {
                monitor.Log(
                    "Could not find StardewValley.Farmer.gainExperience(int, int) or StardewValley.Stats.Increment(string, int). Experience multiplier will not be active.",
                    LogLevel.Error
                );
                return false;
            }

            harmony.Patch(
                original: gainExperienceMethod,
                prefix: new HarmonyMethod(typeof(ExperiencePatches), nameof(GainExperience_Prefix)),
                finalizer: new HarmonyMethod(typeof(ExperiencePatches), nameof(GainExperience_Finalizer))
            );
            harmony.Patch(
                original: statsIncrementMethod,
                prefix: new HarmonyMethod(typeof(ExperiencePatches), nameof(StatsIncrement_Prefix))
            );

            var readBookMethod = AccessTools.Method(
                typeof(SObject),
                "readBook",
                new[] { typeof(GameLocation) }
            );
            if (readBookMethod is not null)
            {
                harmony.Patch(
                    original: readBookMethod,
                    prefix: new HarmonyMethod(typeof(ExperiencePatches), nameof(ReadBook_Prefix)),
                    finalizer: new HarmonyMethod(typeof(ExperiencePatches), nameof(ReadBook_Finalizer))
                );
            }
            else
            {
                monitor.Log(
                    "Could not find StardewValley.Object.readBook(GameLocation). The MultiplySkillBooks toggle will not be able to distinguish book XP from normal XP.",
                    LogLevel.Warn
                );
            }

            return true;
        }

        private static void ReadBook_Prefix()
        {
            BookReadDepth++;
        }

        private static void ReadBook_Finalizer()
        {
            if (BookReadDepth > 0)
                BookReadDepth--;
        }

        private static bool GainExperience_Prefix(Farmer __instance, int which, ref int howMuch)
        {
            try
            {
                if (Config is null || Accumulator is null || __instance is null || which == Farmer.luckSkill || which < 0 || which > 4 || howMuch <= 0)
                    return true;

                // Only apply multipliers on the owning player's local client so server-forwarded XP is never double-multiplied.
                if (!__instance.IsLocalPlayer)
                    return true;

                ModConfig config = Config.ActiveConfig;
                if (BookReadDepth > 0 && !config.MultiplySkillBooks)
                    return true;

                int rawHowMuch = howMuch;
                float skillMultiplier = ConfigManager.GetEffectiveSkillMultiplier(config, which);
                ExperienceAccumulator accumulator = Accumulator.Value;
                int scaledSkillXp = accumulator.ScaleSkillExperience(which, rawHowMuch, skillMultiplier);

                bool masteryUnlocked = __instance.Level >= 25;
                int? scaledMasteryXp = null;
                if (masteryUnlocked)
                {
                    float masteryMultiplier = ConfigManager.GetEffectiveMasteryMultiplier(config);
                    scaledMasteryXp = accumulator.ScaleMasteryExperience(which, rawHowMuch, masteryMultiplier);
                }

                if (scaledSkillXp <= 0)
                {
                    if (masteryUnlocked && scaledMasteryXp is > 0)
                        ApplyMasteryExperienceDirectly(scaledMasteryXp.Value);

                    return false;
                }

                howMuch = scaledSkillXp;
                if (masteryUnlocked && scaledMasteryXp.HasValue)
                    PendingMasteryOverride = scaledMasteryXp.Value;

                return true;
            }
            catch (Exception ex)
            {
                PendingMasteryOverride = null;
                Monitor?.LogOnce($"Error calculating multiplied experience for skill {which}: {ex}", LogLevel.Error);
                return true;
            }
        }

        private static void GainExperience_Finalizer()
        {
            PendingMasteryOverride = null;
        }

        private static bool StatsIncrement_Prefix(Stats __instance, string key, ref int amount, ref uint __result)
        {
            if (!PendingMasteryOverride.HasValue || key != MasteryExpStatKey)
                return true;

            int overrideAmount = PendingMasteryOverride.Value;
            PendingMasteryOverride = null;

            if (overrideAmount <= 0)
            {
                __result = __instance.Get(key);
                return false;
            }

            amount = overrideAmount;
            return true;
        }

        private static void ApplyMasteryExperienceDirectly(int amount)
        {
            if (amount <= 0)
                return;

            int oldMasteryLevel = MasteryTrackerMenu.getCurrentMasteryLevel();
            Game1.stats.Increment(MasteryExpStatKey, amount);
            if (MasteryTrackerMenu.getCurrentMasteryLevel() > oldMasteryLevel)
            {
                Game1.showGlobalMessage(Game1.content.LoadString("Strings\\1_6_Strings:Mastery_newlevel"));
                Game1.playSound("newArtifact");
            }
        }
    }
}
