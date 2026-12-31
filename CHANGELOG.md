# Changelog

## 1.0.0

- Initial release for Stardew Valley 1.6+ and SMAPI 4.0.0+.
- Added configurable experience multipliers (`x0.25` to `x10.0` in `0.25` steps, default `x2.0`) with three modes: Global, Per-skill/Mastery, and Year progression (`Year 1`, `Year 2`, `Year 3+`).
- Added independent Mastery XP scaling without double-stacking with skill multipliers, preserving Stardew Valley 1.6's vanilla 50% Farming contribution rate.
- Added per-skill and Mastery fractional XP accumulator (split-screen safe) so decimal gains are never lost to rounding.
- Added optional `MultiplySkillBooks` toggle (disabled by default) covering Skill Books, Book of Stars, and re-read books.
- Added Skills menu XP progress bars and hover tooltips (`ShowSkillsPageXpInfo`, enabled by default) showing current level progress, remaining XP to the next level, total XP, and active multipliers for all five skills and Mastery (both unlocked and locked).
- Added Generic Mod Config Menu (GMCM) integration with live-locking conditional sliders and checkboxes.
- Added Multiplayer Co-op sync (Host → Farmhands) with read-only host settings in GMCM for farmhands.
- Added SMAPI console commands (`expm_status`, `expm_set`, `expm_reload`).
- Added translations for all 12 official Stardew Valley languages (`en`, `es`, `pt`, `fr`, `de`, `it`, `ja`, `ko`, `ru`, `zh`, `tr`, `hu`).
