using System;
using MultiplySkillMasteryXP.UI;
using HarmonyLib;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace MultiplySkillMasteryXP.Patches
{
    /// <summary>Harmony patches for StardewValley.Menus.SkillsPage to render XP progress bars and hover tooltips.</summary>
    internal static class SkillsPagePatches
    {
        private static SkillsPageXpOverlay? Overlay;
        private static IMonitor? Monitor;

        public static void Apply(Harmony harmony, SkillsPageXpOverlay overlay, IMonitor monitor)
        {
            Overlay = overlay;
            Monitor = monitor;

            var performHoverMethod = AccessTools.Method(
                typeof(SkillsPage),
                nameof(SkillsPage.performHoverAction),
                new[] { typeof(int), typeof(int) }
            );
            var drawMethod = AccessTools.Method(
                typeof(SkillsPage),
                nameof(SkillsPage.draw),
                new[] { typeof(SpriteBatch) }
            );

            if (performHoverMethod is null || drawMethod is null)
            {
                monitor.Log(
                    "Could not find SkillsPage.performHoverAction or SkillsPage.draw. Skills menu XP progress overlay will be disabled.",
                    LogLevel.Warn
                );
                return;
            }

            harmony.Patch(
                original: performHoverMethod,
                postfix: new HarmonyMethod(typeof(SkillsPagePatches), nameof(PerformHoverAction_Postfix))
            );
            harmony.Patch(
                original: drawMethod,
                prefix: new HarmonyMethod(typeof(SkillsPagePatches), nameof(Draw_Prefix)),
                postfix: new HarmonyMethod(typeof(SkillsPagePatches), nameof(Draw_Postfix))
            );
        }

        private static void PerformHoverAction_Postfix(
            SkillsPage __instance,
            int x,
            int y,
            int ___professionImage,
            ref string ___hoverText,
            ref string ___hoverTitle
        )
        {
            try
            {
                Overlay?.ApplyHoverTooltip(__instance, x, y, ___professionImage, ref ___hoverText, ref ___hoverTitle);
            }
            catch (Exception ex)
            {
                Monitor?.LogOnce($"Error updating SkillsPage XP hover tooltip: {ex}", LogLevel.Error);
            }
        }

        private static void Draw_Prefix(ref string ___hoverText, out string __state)
        {
            if (Overlay?.IsEnabled == true && !string.IsNullOrEmpty(___hoverText))
            {
                // Defer vanilla tooltip rendering until after our mini XP bars draw so tooltips always stay on top.
                __state = ___hoverText;
                ___hoverText = string.Empty;
            }
            else
            {
                __state = string.Empty;
            }
        }

        private static void Draw_Postfix(
            SkillsPage __instance,
            SpriteBatch b,
            ref string ___hoverText,
            string ___hoverTitle,
            string __state
        )
        {
            if (!string.IsNullOrEmpty(__state))
                ___hoverText = __state;

            try
            {
                Overlay?.DrawMiniProgressBars(__instance, b);
            }
            catch (Exception ex)
            {
                Monitor?.LogOnce($"Error drawing SkillsPage XP progress bars: {ex}", LogLevel.Error);
            }

            if (!string.IsNullOrEmpty(__state))
            {
                IClickableMenu.drawHoverText(
                    b,
                    ___hoverText,
                    Game1.smallFont,
                    0,
                    0,
                    -1,
                    ___hoverTitle.Length > 0 ? ___hoverTitle : null
                );
            }
        }
    }
}
