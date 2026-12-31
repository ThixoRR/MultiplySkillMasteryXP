using System;
using StardewValley;
using StardewValley.Menus;

namespace MultiplySkillMasteryXP.Services
{
    internal readonly struct SkillProgressInfo
    {
        public int SkillId { get; }
        public int BaseLevel { get; }
        public int NextLevel { get; }
        public bool IsMaxLevel { get; }
        public int CurrentTotalXp { get; }
        public int MaxTotalXp { get; }
        public int LevelProgressXp { get; }
        public int LevelRequiredXp { get; }
        public int RemainingXp { get; }
        public double FractionalRemainder { get; }
        public float ProgressRatio { get; }

        public SkillProgressInfo(
            int skillId,
            int baseLevel,
            int nextLevel,
            bool isMaxLevel,
            int currentTotalXp,
            int maxTotalXp,
            int levelProgressXp,
            int levelRequiredXp,
            int remainingXp,
            double fractionalRemainder,
            float progressRatio
        )
        {
            this.SkillId = skillId;
            this.BaseLevel = baseLevel;
            this.NextLevel = nextLevel;
            this.IsMaxLevel = isMaxLevel;
            this.CurrentTotalXp = currentTotalXp;
            this.MaxTotalXp = maxTotalXp;
            this.LevelProgressXp = levelProgressXp;
            this.LevelRequiredXp = levelRequiredXp;
            this.RemainingXp = remainingXp;
            this.FractionalRemainder = fractionalRemainder;
            this.ProgressRatio = progressRatio;
        }
    }

    internal readonly struct MasteryProgressInfo
    {
        public bool IsUnlocked { get; }
        public int CompletedSkillsCount { get; }
        public int RemainingSkillXpToUnlock { get; }
        public int CurrentLevel { get; }
        public int NextLevel { get; }
        public bool IsMaxLevel { get; }
        public long CurrentTotalXp { get; }
        public long MaxTotalXp { get; }
        public long LevelProgressXp { get; }
        public long LevelRequiredXp { get; }
        public long RemainingXp { get; }
        public double FractionalRemainder { get; }

        public MasteryProgressInfo(
            bool isUnlocked,
            int completedSkillsCount,
            int remainingSkillXpToUnlock,
            int currentLevel,
            int nextLevel,
            bool isMaxLevel,
            long currentTotalXp,
            long maxTotalXp,
            long levelProgressXp,
            long levelRequiredXp,
            long remainingXp,
            double fractionalRemainder
        )
        {
            this.IsUnlocked = isUnlocked;
            this.CompletedSkillsCount = completedSkillsCount;
            this.RemainingSkillXpToUnlock = remainingSkillXpToUnlock;
            this.CurrentLevel = currentLevel;
            this.NextLevel = nextLevel;
            this.IsMaxLevel = isMaxLevel;
            this.CurrentTotalXp = currentTotalXp;
            this.MaxTotalXp = maxTotalXp;
            this.LevelProgressXp = levelProgressXp;
            this.LevelRequiredXp = levelRequiredXp;
            this.RemainingXp = remainingXp;
            this.FractionalRemainder = fractionalRemainder;
        }
    }

    /// <summary>Computes skill and Mastery XP progress toward the next level using Stardew Valley 1.6 thresholds.</summary>
    internal static class ExperienceProgressCalculator
    {
        public const int MaxSkillLevel = 10;
        public const int MaxMasteryLevel = 5;

        public static int GetBaseSkillLevel(Farmer player, int skillId)
        {
            return skillId switch
            {
                Farmer.farmingSkill => player.farmingLevel.Value,
                Farmer.fishingSkill => player.fishingLevel.Value,
                Farmer.foragingSkill => player.foragingLevel.Value,
                Farmer.miningSkill => player.miningLevel.Value,
                Farmer.combatSkill => player.combatLevel.Value,
                _ => 0
            };
        }

        public static SkillProgressInfo GetSkillProgress(Farmer player, int skillId, double remainder)
        {
            int baseLevel = Math.Clamp(GetBaseSkillLevel(player, skillId), 0, MaxSkillLevel);
            int currentXp = skillId >= 0 && skillId < player.experiencePoints.Count
                ? Math.Max(0, player.experiencePoints[skillId])
                : 0;

            return ComputeSkillProgress(skillId, baseLevel, currentXp, remainder);
        }

        public static SkillProgressInfo ComputeSkillProgress(int skillId, int baseLevel, int currentXp, double remainder)
        {
            int clampedLevel = Math.Clamp(baseLevel, 0, MaxSkillLevel);
            int safeXp = Math.Max(0, currentXp);
            int maxTotalXp = Farmer.getBaseExperienceForLevel(MaxSkillLevel);

            if (clampedLevel >= MaxSkillLevel)
            {
                return new SkillProgressInfo(
                    skillId: skillId,
                    baseLevel: MaxSkillLevel,
                    nextLevel: MaxSkillLevel,
                    isMaxLevel: true,
                    currentTotalXp: safeXp,
                    maxTotalXp: maxTotalXp,
                    levelProgressXp: maxTotalXp,
                    levelRequiredXp: maxTotalXp,
                    remainingXp: 0,
                    fractionalRemainder: remainder,
                    progressRatio: 1f
                );
            }

            int currentFloor = clampedLevel <= 0 ? 0 : Farmer.getBaseExperienceForLevel(clampedLevel);
            int nextThreshold = Farmer.getBaseExperienceForLevel(clampedLevel + 1);
            int levelRequired = Math.Max(1, nextThreshold - currentFloor);
            int levelProgress = Math.Clamp(safeXp - currentFloor, 0, levelRequired);
            int remaining = Math.Max(0, nextThreshold - safeXp);
            float ratio = Math.Clamp((float)levelProgress / levelRequired, 0f, 1f);

            return new SkillProgressInfo(
                skillId: skillId,
                baseLevel: clampedLevel,
                nextLevel: clampedLevel + 1,
                isMaxLevel: false,
                currentTotalXp: safeXp,
                maxTotalXp: maxTotalXp,
                levelProgressXp: levelProgress,
                levelRequiredXp: levelRequired,
                remainingXp: remaining,
                fractionalRemainder: remainder,
                progressRatio: ratio
            );
        }

        public static MasteryProgressInfo GetMasteryProgress(Farmer player, long masteryXp, double remainder)
        {
            int maxSkillXp = Farmer.getBaseExperienceForLevel(MaxSkillLevel);
            int completedSkills = 0;
            int remainingSkillXp = 0;

            for (int skillId = 0; skillId < 5; skillId++)
            {
                int level = GetBaseSkillLevel(player, skillId);
                if (level >= MaxSkillLevel)
                {
                    completedSkills++;
                }
                else
                {
                    int xp = skillId < player.experiencePoints.Count ? Math.Max(0, player.experiencePoints[skillId]) : 0;
                    remainingSkillXp += Math.Max(0, maxSkillXp - xp);
                }
            }

            bool unlocked = player.Level >= 25 || masteryXp > 0;
            return ComputeMasteryProgress(unlocked, completedSkills, remainingSkillXp, masteryXp, remainder);
        }

        public static MasteryProgressInfo ComputeMasteryProgress(
            bool isUnlocked,
            int completedSkillsCount,
            int remainingSkillXpToUnlock,
            long masteryXp,
            double remainder
        )
        {
            long safeXp = Math.Max(0L, masteryXp);
            long maxTotalXp = MasteryTrackerMenu.getMasteryExpNeededForLevel(MaxMasteryLevel);

            if (!isUnlocked)
            {
                return new MasteryProgressInfo(
                    isUnlocked: false,
                    completedSkillsCount: Math.Clamp(completedSkillsCount, 0, 5),
                    remainingSkillXpToUnlock: Math.Max(0, remainingSkillXpToUnlock),
                    currentLevel: 0,
                    nextLevel: 1,
                    isMaxLevel: false,
                    currentTotalXp: 0,
                    maxTotalXp: maxTotalXp,
                    levelProgressXp: 0,
                    levelRequiredXp: MasteryTrackerMenu.getMasteryExpNeededForLevel(1),
                    remainingXp: MasteryTrackerMenu.getMasteryExpNeededForLevel(1),
                    fractionalRemainder: remainder
                );
            }

            int masteryLevel = 0;
            for (int level = 1; level <= MaxMasteryLevel; level++)
            {
                if (safeXp >= MasteryTrackerMenu.getMasteryExpNeededForLevel(level))
                    masteryLevel++;
            }

            if (masteryLevel >= MaxMasteryLevel)
            {
                return new MasteryProgressInfo(
                    isUnlocked: true,
                    completedSkillsCount: 5,
                    remainingSkillXpToUnlock: 0,
                    currentLevel: MaxMasteryLevel,
                    nextLevel: MaxMasteryLevel,
                    isMaxLevel: true,
                    currentTotalXp: safeXp,
                    maxTotalXp: maxTotalXp,
                    levelProgressXp: maxTotalXp,
                    levelRequiredXp: maxTotalXp,
                    remainingXp: 0,
                    fractionalRemainder: remainder
                );
            }

            long currentFloor = MasteryTrackerMenu.getMasteryExpNeededForLevel(masteryLevel);
            long nextThreshold = MasteryTrackerMenu.getMasteryExpNeededForLevel(masteryLevel + 1);
            long levelRequired = Math.Max(1L, nextThreshold - currentFloor);
            long levelProgress = Math.Clamp(safeXp - currentFloor, 0L, levelRequired);
            long remaining = Math.Max(0L, nextThreshold - safeXp);

            return new MasteryProgressInfo(
                isUnlocked: true,
                completedSkillsCount: Math.Clamp(completedSkillsCount, 0, 5),
                remainingSkillXpToUnlock: 0,
                currentLevel: masteryLevel,
                nextLevel: masteryLevel + 1,
                isMaxLevel: false,
                currentTotalXp: safeXp,
                maxTotalXp: maxTotalXp,
                levelProgressXp: levelProgress,
                levelRequiredXp: levelRequired,
                remainingXp: remaining,
                fractionalRemainder: remainder
            );
        }
    }
}
