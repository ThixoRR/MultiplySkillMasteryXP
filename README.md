# Multiply Skill & Mastery XP

A lightweight **SMAPI** mod for **Stardew Valley 1.6+** that multiplies the **experience (XP)** gained from activities for all five core skills and **Mastery** (configurable from `x0.25` to `x10` — globally, per skill/Mastery, or by year progression), supporting both faster progression (`> x1`) and harder challenge playthroughs (`< x1`).

## Features

- **Flexible multipliers (`x0.25` – `x10`):** Defaults to `x2.0`, adjustable in `0.25` steps via **Generic Mod Config Menu (GMCM)**, `config.json`, or SMAPI console commands.
- **Three scaling modes (with live-locked GMCM sliders):**
  - **Global mode:** one multiplier for all enabled skills and Mastery.
  - **Per-skill mode:** independent multipliers for **Farming**, **Fishing**, **Foraging**, **Mining**, **Combat**, and **Mastery**.
  - **Year progression mode (optional):** automatic scaling by save year (**Year 1** default `x2.5`, **Year 2** default `x1.75`, **Year 3+** default `x1.0`), with an automatic HUD notification on Spring 1 of Year 2 and Year 3.
- **Clean Mastery handling (no double-stacking):** Once all five skills reach Level 10, Mastery XP is calculated independently from raw activity XP while preserving Stardew Valley 1.6's vanilla 50% contribution rate for Farming — setting Mining to `x2` and Mastery to `x3` grants `x3` Mastery XP, never `x6`.
- **Fractional XP accumulator:** Decimal remainders are buffered per skill and for Mastery (split-screen safe), so small XP gains with fractional multipliers (such as `1 XP × 0.25` or `3 XP × 1.5`) never lose experience to integer rounding.
- **Optional skill books toggle (off by default):** Choose whether Skill Books, Book of Stars, and re-read books keep their vanilla XP (`MultiplySkillBooks: false`) or use your active multipliers (`MultiplySkillBooks: true`).
- **Skills tab XP progress (on by default):** Draws subtle Stardew-styled progress bars under non-max skills on the Skills menu and adds hover tooltips on every skill row and the Mastery bar (both unlocked and locked `???`) showing current progress, remaining XP to the next level, total XP, and the active multiplier (`ShowSkillsPageXpInfo: true`).
- **Multiplayer Co-op Sync (Host → Farmhands):** When farmhands also have this mod installed, the host automatically syncs active settings on join and whenever changed live (via GMCM or console commands). Farmhands' local `config.json` is never modified, and GMCM shows read-only host values while connected.
- **Console commands:** Inspect and tweak settings live without restarting:
  - `expm_status` — show active mode, multipliers, multiplayer sync state, and current skill/Mastery XP progress (including buffered decimal remainders).
  - `expm_set <value>` / `expm_set <farming|fishing|foraging|mining|combat|mastery> <value|on|off>` / `expm_set books <on|off>` / `expm_set year [1|2|3 <val> | <y1> <y2> <y3>]` / `expm_set global` — update multipliers, toggles, and modes on the fly.
  - `expm_reload` — reload `config.json` from disk live (and sync to connected farmhands if hosting).
- **Full game localization:** Includes translations for all 12 official Stardew Valley languages (`default`/`en`, `es`, `pt`, `fr`, `de`, `it`, `ja`, `ko`, `ru`, `zh`, `tr`, `hu`).

## Example `config.json`

```json
{
  "ExperienceMultiplier": 2.0,
  "MultiplySkillBooks": false,
  "ShowSkillsPageXpInfo": true,
  "UseSkillMultipliers": false,
  "UseYearScaling": false,
  "Year1Multiplier": 2.5,
  "Year2Multiplier": 1.75,
  "Year3PlusMultiplier": 1.0,
  "IncludeFarming": true,
  "FarmingMultiplier": 2.0,
  "IncludeFishing": true,
  "FishingMultiplier": 2.0,
  "IncludeForaging": true,
  "ForagingMultiplier": 2.0,
  "IncludeMining": true,
  "MiningMultiplier": 2.0,
  "IncludeCombat": true,
  "CombatMultiplier": 2.0,
  "IncludeMastery": true,
  "MasteryMultiplier": 2.0
}
```

## Requirements

- [Stardew Valley](https://www.stardewvalley.net/) 1.6.14+
- [SMAPI](https://smapi.io/) 4.0.0+
- *(Optional)* [Generic Mod Config Menu](https://www.nexusmods.com/stardewvalley/mods/5098) for in-game configuration

## Building from source

1. Install the **.NET 6.0+ SDK** and SMAPI.
2. Clone this repository and open a terminal inside the project folder.
3. Run:
   ```bash
   dotnet build
   ```
   `Pathoschild.Stardew.ModBuildConfig` automatically detects your Stardew Valley installation, builds the `.dll`, and deploys the mod (including `i18n/`) into your `Mods` folder.

## Changelog

See [CHANGELOG.md](CHANGELOG.md).

## Development Note

This mod is developed using an AI-assisted workflow, with all features, releases, and in-game behavior directed, reviewed, and tested by the author.

## License

MIT License — see [LICENSE](LICENSE).
