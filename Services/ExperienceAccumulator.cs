using System;
using StardewValley;

namespace MultiplySkillMasteryXP.Services
{
    /// <summary>Calculates scaled integer experience while preserving fractional remainders per skill and for Mastery.</summary>
    internal sealed class ExperienceAccumulator
    {
        private const int SkillCount = 5;
        private const double RoundingEpsilon = 1e-9;

        private readonly double[] SkillRemainders = new double[SkillCount];
        private double MasteryRemainder;

        /// <summary>Applies <paramref name="multiplier"/> to a raw skill experience gain and returns the whole points to award now.</summary>
        public int ScaleSkillExperience(int whichSkill, int rawAmount, float multiplier)
        {
            if (rawAmount <= 0 || whichSkill < 0 || whichSkill >= SkillCount)
                return Math.Max(0, rawAmount);

            return ScaleWithRemainder(rawAmount, multiplier, ref this.SkillRemainders[whichSkill]);
        }

        /// <summary>
        /// Computes vanilla base Mastery XP (Farming contributes 50%, minimum 1; other skills contribute 100%)
        /// and scales it independently using <paramref name="multiplier"/> while preserving fractional remainders.
        /// </summary>
        public int ScaleMasteryExperience(int whichSkill, int rawSkillAmount, float multiplier)
        {
            if (rawSkillAmount <= 0)
                return 0;

            int vanillaBaseMastery = GetVanillaBaseMasteryExperience(whichSkill, rawSkillAmount);
            return ScaleWithRemainder(vanillaBaseMastery, multiplier, ref this.MasteryRemainder);
        }

        /// <summary>Gets the current buffered fractional remainder for a skill.</summary>
        public double GetSkillRemainder(int whichSkill)
        {
            return whichSkill >= 0 && whichSkill < SkillCount ? this.SkillRemainders[whichSkill] : 0d;
        }

        /// <summary>Gets the current buffered fractional remainder for Mastery.</summary>
        public double GetMasteryRemainder()
        {
            return this.MasteryRemainder;
        }

        /// <summary>Clears all buffered fractional remainders (called when loading a save or returning to title).</summary>
        public void Reset()
        {
            Array.Clear(this.SkillRemainders, 0, this.SkillRemainders.Length);
            this.MasteryRemainder = 0d;
        }

        /// <summary>Matches Stardew Valley 1.6's vanilla Mastery XP contribution formula from <c>Farmer.gainExperience</c>.</summary>
        public static int GetVanillaBaseMasteryExperience(int whichSkill, int rawSkillAmount)
        {
            if (rawSkillAmount <= 0)
                return 0;

            return Math.Max(1, whichSkill == Farmer.farmingSkill ? rawSkillAmount / 2 : rawSkillAmount);
        }

        private static int ScaleWithRemainder(int rawAmount, float multiplier, ref double remainder)
        {
            if (rawAmount <= 0)
                return 0;

            if (!float.IsFinite(multiplier) || multiplier <= 0f)
                return 0;

            if (Math.Abs(multiplier - 1.0f) < 0.0001f && remainder <= RoundingEpsilon)
                return rawAmount;

            double total = rawAmount * (double)multiplier + remainder;
            double floored = Math.Floor(total + RoundingEpsilon);
            int whole = floored >= int.MaxValue ? int.MaxValue : (int)Math.Max(0d, floored);

            double nextRemainder = total - whole;
            remainder = nextRemainder > RoundingEpsilon ? nextRemainder : 0d;
            return whole;
        }
    }
}
