using System;
using System.Globalization;
using System.Text;
using MultiplySkillMasteryXP.Patches;
using MultiplySkillMasteryXP.Services;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.Menus;

namespace MultiplySkillMasteryXP.UI
{
    /// <summary>Renders mini XP progress bars and builds hover tooltips for skills and Mastery on Stardew Valley's SkillsPage.</summary>
    internal sealed class SkillsPageXpOverlay
    {
        private const int SkillBarsWidth = 400;
        private const int MiniBarHeight = 10;
        private const int MiniBarYOffset = 44;

        private static readonly Color BarBorderColor = new(60, 60, 25);
        private static readonly Color BarBackgroundColor = new(173, 129, 79);
        private static readonly Color BarFillColor = new(0, 113, 62);
        private static readonly Color BarHighlightColor = new(60, 180, 80);

        private readonly IModHelper Helper;
        private readonly ConfigManager ConfigManager;
        private readonly PerScreen<ExperienceAccumulator> Accumulator;

        public SkillsPageXpOverlay(
            IModHelper helper,
            ConfigManager configManager,
            PerScreen<ExperienceAccumulator> accumulator
        )
        {
            this.Helper = helper;
            this.ConfigManager = configManager;
            this.Accumulator = accumulator;
        }

        public bool IsEnabled => this.ConfigManager.LocalConfig.ShowSkillsPageXpInfo;

        public void ApplyHoverTooltip(
            SkillsPage page,
            int mouseX,
            int mouseY,
            int professionImage,
            ref string hoverText,
            ref string hoverTitle
        )
        {
            if (!this.IsEnabled || Game1.player is null)
                return;

            // Keep vanilla Level 5 / Level 10 profession tooltips untouched when hovered.
            if (professionImage >= 0)
                return;

            int rowRightEdge = page.xPositionOnScreen + page.width - 48;
            foreach (ClickableTextureComponent area in page.skillAreas)
            {
                if (!int.TryParse(area.name, out int skillId) || skillId < 0 || skillId > 4)
                    continue;

                int rowWidth = Math.Max(area.bounds.Width, rowRightEdge - area.bounds.X);
                var rowBounds = new Rectangle(area.bounds.X, area.bounds.Y - 4, rowWidth, 58);
                if (!rowBounds.Contains(mouseX, mouseY))
                    continue;

                string skillXpBlock = this.BuildSkillTooltipBlock(Game1.player, skillId);
                hoverTitle = Farmer.getSkillDisplayNameFromIndex(skillId);

                string baseText = !string.IsNullOrEmpty(hoverText) ? hoverText : area.hoverText;
                hoverText = string.IsNullOrEmpty(baseText)
                    ? skillXpBlock
                    : $"{baseText}{Environment.NewLine}{Environment.NewLine}{skillXpBlock}";
                return;
            }

            if (!string.IsNullOrEmpty(hoverText))
                return;

            var masteryBounds = new Rectangle(
                page.xPositionOnScreen + 252,
                page.yPositionOnScreen + 480,
                Math.Max(100, page.width - 300),
                56
            );

            if (masteryBounds.Contains(mouseX, mouseY))
            {
                string masteryTitle = Game1.content.LoadString("Strings\\1_6_Strings:Mastery").TrimEnd(':');
                hoverTitle = string.IsNullOrWhiteSpace(masteryTitle) ? "Mastery" : masteryTitle;
                hoverText = this.BuildMasteryTooltipBlock(Game1.player);
            }
        }

        public void DrawMiniProgressBars(SkillsPage page, SpriteBatch spriteBatch)
        {
            if (!this.IsEnabled || Game1.player is null)
                return;

            int barsX = GetSkillBarsX(page);
            Rectangle? activeProfessionPopup = GetHoveredProfessionPopupBounds(page);
            ExperienceAccumulator accumulator = this.Accumulator.Value;

            foreach (ClickableTextureComponent area in page.skillAreas)
            {
                if (!int.TryParse(area.name, out int skillId) || skillId < 0 || skillId > 4)
                    continue;

                SkillProgressInfo progress = ExperienceProgressCalculator.GetSkillProgress(
                    Game1.player,
                    skillId,
                    accumulator.GetSkillRemainder(skillId)
                );

                if (progress.IsMaxLevel)
                    continue;

                var barRect = new Rectangle(barsX, area.bounds.Y + MiniBarYOffset, SkillBarsWidth, MiniBarHeight);
                if (activeProfessionPopup.HasValue && activeProfessionPopup.Value.Intersects(barRect))
                    continue;

                DrawStardewProgressBar(spriteBatch, barRect, progress.ProgressRatio);
            }
        }

        private string BuildSkillTooltipBlock(Farmer player, int skillId)
        {
            ExperienceAccumulator accumulator = this.Accumulator.Value;
            SkillProgressInfo progress = ExperienceProgressCalculator.GetSkillProgress(
                player,
                skillId,
                accumulator.GetSkillRemainder(skillId)
            );

            ModConfig active = this.ConfigManager.ActiveConfig;
            bool included = IsSkillIncluded(active, skillId);
            float effectiveMult = ConfigManager.GetEffectiveSkillMultiplier(active, skillId);
            string multDisplay = included
                ? ConfigManager.FormatMultiplier(effectiveMult)
                : this.Helper.Translation.Get("skills.tooltip.multiplierVanilla").ToString();

            var sb = new StringBuilder();
            if (progress.IsMaxLevel)
            {
                sb.AppendLine(
                    this.Helper.Translation.Get(
                        "skills.tooltip.maxLevel",
                        new { xp = FormatXp(progress.CurrentTotalXp, progress.FractionalRemainder) }
                    ).ToString()
                );
            }
            else
            {
                sb.AppendLine(
                    this.Helper.Translation.Get(
                        "skills.tooltip.nextLevel",
                        new
                        {
                            level = progress.NextLevel,
                            current = FormatXp(progress.LevelProgressXp, progress.FractionalRemainder),
                            needed = FormatNumber(progress.LevelRequiredXp)
                        }
                    ).ToString()
                );
                sb.AppendLine(
                    this.Helper.Translation.Get(
                        "skills.tooltip.remaining",
                        new { remaining = FormatNumber(progress.RemainingXp) }
                    ).ToString()
                );
                sb.AppendLine(
                    this.Helper.Translation.Get(
                        "skills.tooltip.total",
                        new
                        {
                            current = FormatNumber(progress.CurrentTotalXp),
                            max = FormatNumber(progress.MaxTotalXp)
                        }
                    ).ToString()
                );
            }

            sb.Append(
                this.Helper.Translation.Get(
                    "skills.tooltip.multiplier",
                    new { multiplier = multDisplay }
                ).ToString()
            );

            return sb.ToString();
        }

        private string BuildMasteryTooltipBlock(Farmer player)
        {
            long masteryXp = Game1.stats.Get(ExperiencePatches.MasteryExpStatKey);
            double remainder = this.Accumulator.Value.GetMasteryRemainder();
            MasteryProgressInfo progress = ExperienceProgressCalculator.GetMasteryProgress(player, masteryXp, remainder);

            ModConfig active = this.ConfigManager.ActiveConfig;
            float effectiveMult = ConfigManager.GetEffectiveMasteryMultiplier(active);
            string multDisplay = active.IncludeMastery
                ? ConfigManager.FormatMultiplier(effectiveMult)
                : this.Helper.Translation.Get("skills.tooltip.multiplierVanilla").ToString();

            var sb = new StringBuilder();
            if (!progress.IsUnlocked)
            {
                sb.AppendLine(
                    this.Helper.Translation.Get(
                        "skills.tooltip.masteryLocked",
                        new { completed = progress.CompletedSkillsCount }
                    ).ToString()
                );
                sb.AppendLine(
                    this.Helper.Translation.Get(
                        "skills.tooltip.masteryUnlockRemaining",
                        new { remaining = FormatNumber(progress.RemainingSkillXpToUnlock) }
                    ).ToString()
                );
            }
            else if (progress.IsMaxLevel)
            {
                sb.AppendLine(
                    this.Helper.Translation.Get(
                        "skills.tooltip.maxLevel",
                        new { xp = FormatXp(progress.CurrentTotalXp, progress.FractionalRemainder) }
                    ).ToString()
                );
            }
            else
            {
                sb.AppendLine(
                    this.Helper.Translation.Get(
                        "skills.tooltip.nextLevel",
                        new
                        {
                            level = progress.NextLevel,
                            current = FormatXp(progress.LevelProgressXp, progress.FractionalRemainder),
                            needed = FormatNumber(progress.LevelRequiredXp)
                        }
                    ).ToString()
                );
                sb.AppendLine(
                    this.Helper.Translation.Get(
                        "skills.tooltip.remaining",
                        new { remaining = FormatNumber(progress.RemainingXp) }
                    ).ToString()
                );
                sb.AppendLine(
                    this.Helper.Translation.Get(
                        "skills.tooltip.total",
                        new
                        {
                            current = FormatNumber(progress.CurrentTotalXp),
                            max = FormatNumber(progress.MaxTotalXp)
                        }
                    ).ToString()
                );
            }

            sb.Append(
                this.Helper.Translation.Get(
                    "skills.tooltip.multiplier",
                    new { multiplier = multDisplay }
                ).ToString()
            );

            return sb.ToString();
        }

        private static int GetSkillBarsX(SkillsPage page)
        {
            return LocalizedContentManager.CurrentLanguageCode is LocalizedContentManager.LanguageCode.ru or LocalizedContentManager.LanguageCode.it
                ? page.xPositionOnScreen + page.width - 448 - 48
                : page.xPositionOnScreen + IClickableMenu.borderWidth + IClickableMenu.spaceToClearTopBorder + 256 - 8;
        }

        private static Rectangle? GetHoveredProfessionPopupBounds(SkillsPage page)
        {
            foreach (ClickableTextureComponent bar in page.skillBars)
            {
                if (bar.scale == 0f)
                    return new Rectangle(bar.bounds.X - 24, bar.bounds.Y - 32, 96, 96);
            }

            return null;
        }

        private static void DrawStardewProgressBar(SpriteBatch spriteBatch, Rectangle bounds, float ratio)
        {
            // Subtle drop shadow
            spriteBatch.Draw(
                Game1.staminaRect,
                new Rectangle(bounds.X - 1, bounds.Y + 2, bounds.Width + 2, bounds.Height),
                Color.Black * 0.25f
            );

            // Dark brown border
            spriteBatch.Draw(Game1.staminaRect, bounds, BarBorderColor);

            // Inner track
            var inner = new Rectangle(bounds.X + 2, bounds.Y + 2, bounds.Width - 4, bounds.Height - 4);
            spriteBatch.Draw(Game1.staminaRect, inner, BarBackgroundColor);

            int fillWidth = (int)Math.Round(inner.Width * Math.Clamp(ratio, 0f, 1f));
            if (fillWidth <= 0)
                return;

            // Main green fill (matching Stardew 1.6's Mastery bar palette)
            spriteBatch.Draw(
                Game1.staminaRect,
                new Rectangle(inner.X, inner.Y, fillWidth, inner.Height),
                BarFillColor
            );

            // Top highlight strip for a crisp Stardew bevel look
            spriteBatch.Draw(
                Game1.staminaRect,
                new Rectangle(inner.X, inner.Y, fillWidth, Math.Min(2, inner.Height)),
                BarHighlightColor
            );
        }

        private static bool IsSkillIncluded(ModConfig config, int skillId)
        {
            return skillId switch
            {
                Farmer.farmingSkill => config.IncludeFarming,
                Farmer.fishingSkill => config.IncludeFishing,
                Farmer.foragingSkill => config.IncludeForaging,
                Farmer.miningSkill => config.IncludeMining,
                Farmer.combatSkill => config.IncludeCombat,
                _ => false
            };
        }

        private static string FormatNumber(long value)
        {
            return value.ToString("#,##0", CultureInfo.InvariantCulture);
        }

        private static string FormatXp(long wholeXp, double remainder)
        {
            string baseText = FormatNumber(wholeXp);
            if (remainder <= 0.001d)
                return baseText;

            return $"{baseText} (+{remainder.ToString("0.##", CultureInfo.InvariantCulture)})";
        }
    }
}
