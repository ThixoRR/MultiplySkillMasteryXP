namespace MultiplySkillMasteryXP
{
    public sealed class ModConfig
    {
        /// <summary>
        /// Global multiplier applied to enabled skills and Mastery when both <see cref="UseYearScaling"/> and <see cref="UseSkillMultipliers"/> are false (between 0.25 and 10.0).
        /// </summary>
        public float ExperienceMultiplier { get; set; } = 2.0f;

        /// <summary>When true, Skill Books, Book of Stars, and re-read books also receive experience multipliers. Off by default.</summary>
        public bool MultiplySkillBooks { get; set; } = false;

        /// <summary>When true, draws XP progress bars and hover tooltips (remaining XP, total XP, and active multiplier) on the Skills menu, including Mastery.</summary>
        public bool ShowSkillsPageXpInfo { get; set; } = true;

        /// <summary>When true (and <see cref="UseYearScaling"/> is false), each enabled skill and Mastery uses its own multiplier instead of <see cref="ExperienceMultiplier"/>.</summary>
        public bool UseSkillMultipliers { get; set; } = false;

        /// <summary>When true, uses year-based multipliers (<see cref="Year1Multiplier"/>, <see cref="Year2Multiplier"/>, <see cref="Year3PlusMultiplier"/>) instead of global/per-skill multipliers.</summary>
        public bool UseYearScaling { get; set; } = false;

        /// <summary>Multiplier used during Year 1 when <see cref="UseYearScaling"/> is true (between 0.25 and 10.0).</summary>
        public float Year1Multiplier { get; set; } = 2.5f;

        /// <summary>Multiplier used during Year 2 when <see cref="UseYearScaling"/> is true (between 0.25 and 10.0).</summary>
        public float Year2Multiplier { get; set; } = 1.75f;

        /// <summary>Multiplier used during Year 3 and beyond when <see cref="UseYearScaling"/> is true (between 0.25 and 10.0).</summary>
        public float Year3PlusMultiplier { get; set; } = 1.0f;

        /// <summary>Applies the multiplier to Farming skill experience.</summary>
        public bool IncludeFarming { get; set; } = true;

        /// <summary>Multiplier for Farming when <see cref="UseSkillMultipliers"/> is true (between 0.25 and 10.0).</summary>
        public float FarmingMultiplier { get; set; } = 2.0f;

        /// <summary>Applies the multiplier to Fishing skill experience.</summary>
        public bool IncludeFishing { get; set; } = true;

        /// <summary>Multiplier for Fishing when <see cref="UseSkillMultipliers"/> is true (between 0.25 and 10.0).</summary>
        public float FishingMultiplier { get; set; } = 2.0f;

        /// <summary>Applies the multiplier to Foraging skill experience.</summary>
        public bool IncludeForaging { get; set; } = true;

        /// <summary>Multiplier for Foraging when <see cref="UseSkillMultipliers"/> is true (between 0.25 and 10.0).</summary>
        public float ForagingMultiplier { get; set; } = 2.0f;

        /// <summary>Applies the multiplier to Mining skill experience.</summary>
        public bool IncludeMining { get; set; } = true;

        /// <summary>Multiplier for Mining when <see cref="UseSkillMultipliers"/> is true (between 0.25 and 10.0).</summary>
        public float MiningMultiplier { get; set; } = 2.0f;

        /// <summary>Applies the multiplier to Combat skill experience.</summary>
        public bool IncludeCombat { get; set; } = true;

        /// <summary>Multiplier for Combat when <see cref="UseSkillMultipliers"/> is true (between 0.25 and 10.0).</summary>
        public float CombatMultiplier { get; set; } = 2.0f;

        /// <summary>Applies the multiplier to Mastery experience once all five core skills reach Level 10.</summary>
        public bool IncludeMastery { get; set; } = true;

        /// <summary>Multiplier for Mastery experience when <see cref="UseSkillMultipliers"/> is true (between 0.25 and 10.0).</summary>
        public float MasteryMultiplier { get; set; } = 2.0f;
    }
}
