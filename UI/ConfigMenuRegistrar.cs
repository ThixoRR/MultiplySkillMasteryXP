using System;
using MultiplySkillMasteryXP.Services;
using StardewModdingAPI;

namespace MultiplySkillMasteryXP.UI
{
    /// <summary>Registers Multiply Skill & Mastery XP options in Generic Mod Config Menu and tracks live draft toggle states.</summary>
    internal sealed class ConfigMenuRegistrar
    {
        private readonly IModHelper Helper;
        private readonly IManifest Manifest;
        private readonly IMonitor Monitor;
        private readonly ConfigManager ConfigManager;

        // Live draft toggle state used inside GMCM to enable/lock sliders immediately before saving.
        private bool DraftMultiplySkillBooks;
        private bool DraftShowSkillsPageXpInfo;
        private bool DraftUseSkillMultipliers;
        private bool DraftUseYearScaling;
        private bool DraftIncludeFarming;
        private bool DraftIncludeFishing;
        private bool DraftIncludeForaging;
        private bool DraftIncludeMining;
        private bool DraftIncludeCombat;
        private bool DraftIncludeMastery;

        public ConfigMenuRegistrar(
            IModHelper helper,
            IManifest manifest,
            IMonitor monitor,
            ConfigManager configManager
        )
        {
            this.Helper = helper;
            this.Manifest = manifest;
            this.Monitor = monitor;
            this.ConfigManager = configManager;
        }

        public void Register()
        {
            var configMenu = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
            if (configMenu is null)
                return;

            this.SyncDraftTogglesFromConfig();

            var globalSlider = new ConditionalMultiplierSlider(
                getSavedValue: () => this.ConfigManager.ActiveConfig.ExperienceMultiplier,
                setSavedValue: value =>
                {
                    if (!this.ConfigManager.IsHostSynced)
                        this.ConfigManager.LocalConfig.ExperienceMultiplier = ConfigManager.ClampMultiplier(value);
                },
                isEnabled: () => !this.ConfigManager.IsHostSynced && !this.DraftUseYearScaling && !this.DraftUseSkillMultipliers,
                formatValue: ConfigManager.FormatMultiplier,
                min: ConfigManager.MinMultiplier,
                max: ConfigManager.MaxMultiplier,
                step: ConfigManager.MultiplierStep
            );

            var booksCheckbox = new ConditionalCheckbox(
                getDraftValue: () => this.DraftMultiplySkillBooks,
                setDraftValue: value => this.DraftMultiplySkillBooks = value,
                syncDraftFromSaved: () => this.DraftMultiplySkillBooks = this.ConfigManager.ActiveConfig.MultiplySkillBooks,
                commitDraftToSaved: () =>
                {
                    if (!this.ConfigManager.IsHostSynced)
                        this.ConfigManager.LocalConfig.MultiplySkillBooks = this.DraftMultiplySkillBooks;
                },
                isEnabled: () => !this.ConfigManager.IsHostSynced
            );

            var skillsPageXpCheckbox = new ConditionalCheckbox(
                getDraftValue: () => this.DraftShowSkillsPageXpInfo,
                setDraftValue: value => this.DraftShowSkillsPageXpInfo = value,
                syncDraftFromSaved: () => this.DraftShowSkillsPageXpInfo = this.ConfigManager.LocalConfig.ShowSkillsPageXpInfo,
                commitDraftToSaved: () =>
                {
                    if (!this.ConfigManager.IsHostSynced)
                        this.ConfigManager.LocalConfig.ShowSkillsPageXpInfo = this.DraftShowSkillsPageXpInfo;
                },
                isEnabled: () => !this.ConfigManager.IsHostSynced
            );

            var yearScalingCheckbox = new ConditionalCheckbox(
                getDraftValue: () => this.DraftUseYearScaling,
                setDraftValue: value =>
                {
                    this.DraftUseYearScaling = value;
                    if (value)
                        this.DraftUseSkillMultipliers = false;
                },
                syncDraftFromSaved: () => this.DraftUseYearScaling = this.ConfigManager.ActiveConfig.UseYearScaling,
                commitDraftToSaved: () =>
                {
                    if (!this.ConfigManager.IsHostSynced)
                        this.ConfigManager.LocalConfig.UseYearScaling = this.DraftUseYearScaling;
                },
                isEnabled: () => !this.ConfigManager.IsHostSynced
            );

            var year1Slider = new ConditionalMultiplierSlider(
                getSavedValue: () => this.ConfigManager.ActiveConfig.Year1Multiplier,
                setSavedValue: value =>
                {
                    if (!this.ConfigManager.IsHostSynced)
                        this.ConfigManager.LocalConfig.Year1Multiplier = ConfigManager.ClampMultiplier(value);
                },
                isEnabled: () => !this.ConfigManager.IsHostSynced && this.DraftUseYearScaling,
                formatValue: ConfigManager.FormatMultiplier,
                min: ConfigManager.MinMultiplier,
                max: ConfigManager.MaxMultiplier,
                step: ConfigManager.MultiplierStep
            );

            var year2Slider = new ConditionalMultiplierSlider(
                getSavedValue: () => this.ConfigManager.ActiveConfig.Year2Multiplier,
                setSavedValue: value =>
                {
                    if (!this.ConfigManager.IsHostSynced)
                        this.ConfigManager.LocalConfig.Year2Multiplier = ConfigManager.ClampMultiplier(value);
                },
                isEnabled: () => !this.ConfigManager.IsHostSynced && this.DraftUseYearScaling,
                formatValue: ConfigManager.FormatMultiplier,
                min: ConfigManager.MinMultiplier,
                max: ConfigManager.MaxMultiplier,
                step: ConfigManager.MultiplierStep
            );

            var year3PlusSlider = new ConditionalMultiplierSlider(
                getSavedValue: () => this.ConfigManager.ActiveConfig.Year3PlusMultiplier,
                setSavedValue: value =>
                {
                    if (!this.ConfigManager.IsHostSynced)
                        this.ConfigManager.LocalConfig.Year3PlusMultiplier = ConfigManager.ClampMultiplier(value);
                },
                isEnabled: () => !this.ConfigManager.IsHostSynced && this.DraftUseYearScaling,
                formatValue: ConfigManager.FormatMultiplier,
                min: ConfigManager.MinMultiplier,
                max: ConfigManager.MaxMultiplier,
                step: ConfigManager.MultiplierStep
            );

            var skillModeCheckbox = new ConditionalCheckbox(
                getDraftValue: () => this.DraftUseSkillMultipliers,
                setDraftValue: value =>
                {
                    this.DraftUseSkillMultipliers = value;
                    if (value)
                        this.DraftUseYearScaling = false;
                },
                syncDraftFromSaved: () => this.DraftUseSkillMultipliers = this.ConfigManager.ActiveConfig.UseSkillMultipliers,
                commitDraftToSaved: () =>
                {
                    if (!this.ConfigManager.IsHostSynced)
                        this.ConfigManager.LocalConfig.UseSkillMultipliers = this.DraftUseSkillMultipliers;
                },
                isEnabled: () => !this.ConfigManager.IsHostSynced
            );

            var farmingCheckbox = this.CreateSkillToggleCheckbox(
                () => this.DraftIncludeFarming,
                v => this.DraftIncludeFarming = v,
                () => this.ConfigManager.ActiveConfig.IncludeFarming,
                v => this.ConfigManager.LocalConfig.IncludeFarming = v
            );
            var farmingSlider = this.CreateSkillMultiplierSlider(
                () => this.ConfigManager.ActiveConfig.FarmingMultiplier,
                v => this.ConfigManager.LocalConfig.FarmingMultiplier = v,
                () => this.DraftIncludeFarming
            );

            var fishingCheckbox = this.CreateSkillToggleCheckbox(
                () => this.DraftIncludeFishing,
                v => this.DraftIncludeFishing = v,
                () => this.ConfigManager.ActiveConfig.IncludeFishing,
                v => this.ConfigManager.LocalConfig.IncludeFishing = v
            );
            var fishingSlider = this.CreateSkillMultiplierSlider(
                () => this.ConfigManager.ActiveConfig.FishingMultiplier,
                v => this.ConfigManager.LocalConfig.FishingMultiplier = v,
                () => this.DraftIncludeFishing
            );

            var foragingCheckbox = this.CreateSkillToggleCheckbox(
                () => this.DraftIncludeForaging,
                v => this.DraftIncludeForaging = v,
                () => this.ConfigManager.ActiveConfig.IncludeForaging,
                v => this.ConfigManager.LocalConfig.IncludeForaging = v
            );
            var foragingSlider = this.CreateSkillMultiplierSlider(
                () => this.ConfigManager.ActiveConfig.ForagingMultiplier,
                v => this.ConfigManager.LocalConfig.ForagingMultiplier = v,
                () => this.DraftIncludeForaging
            );

            var miningCheckbox = this.CreateSkillToggleCheckbox(
                () => this.DraftIncludeMining,
                v => this.DraftIncludeMining = v,
                () => this.ConfigManager.ActiveConfig.IncludeMining,
                v => this.ConfigManager.LocalConfig.IncludeMining = v
            );
            var miningSlider = this.CreateSkillMultiplierSlider(
                () => this.ConfigManager.ActiveConfig.MiningMultiplier,
                v => this.ConfigManager.LocalConfig.MiningMultiplier = v,
                () => this.DraftIncludeMining
            );

            var combatCheckbox = this.CreateSkillToggleCheckbox(
                () => this.DraftIncludeCombat,
                v => this.DraftIncludeCombat = v,
                () => this.ConfigManager.ActiveConfig.IncludeCombat,
                v => this.ConfigManager.LocalConfig.IncludeCombat = v
            );
            var combatSlider = this.CreateSkillMultiplierSlider(
                () => this.ConfigManager.ActiveConfig.CombatMultiplier,
                v => this.ConfigManager.LocalConfig.CombatMultiplier = v,
                () => this.DraftIncludeCombat
            );

            var masteryCheckbox = this.CreateSkillToggleCheckbox(
                () => this.DraftIncludeMastery,
                v => this.DraftIncludeMastery = v,
                () => this.ConfigManager.ActiveConfig.IncludeMastery,
                v => this.ConfigManager.LocalConfig.IncludeMastery = v
            );
            var masterySlider = this.CreateSkillMultiplierSlider(
                () => this.ConfigManager.ActiveConfig.MasteryMultiplier,
                v => this.ConfigManager.LocalConfig.MasteryMultiplier = v,
                () => this.DraftIncludeMastery
            );

            configMenu.Register(
                mod: this.Manifest,
                reset: () => this.ConfigManager.ResetLocalConfig(),
                save: () =>
                {
                    if (this.ConfigManager.IsHostSynced)
                    {
                        this.Monitor.Log(
                            "Settings are synced from the multiplayer host during this session. Local config.json was not modified.",
                            LogLevel.Info
                        );
                        return;
                    }

                    this.ConfigManager.SaveAndBroadcastLocalConfig();
                }
            );

            configMenu.AddSectionTitle(
                mod: this.Manifest,
                text: () => this.ConfigManager.IsHostSynced
                    ? this.Helper.Translation.Get("config.section.general.farmhand").ToString()
                    : this.Helper.Translation.Get("config.section.general").ToString(),
                tooltip: () => this.ConfigManager.IsHostSynced
                    ? this.Helper.Translation.Get("config.section.general.farmhand.tooltip").ToString()
                    : string.Empty
            );

            this.RegisterConditionalSlider(
                configMenu,
                globalSlider,
                name: () => this.Helper.Translation.Get("config.multiplier.name").ToString(),
                tooltip: () => this.Helper.Translation.Get("config.multiplier.tooltip").ToString(),
                onMenuOpenedExtra: this.SyncDraftTogglesFromConfig
            );

            this.RegisterConditionalCheckbox(
                configMenu,
                booksCheckbox,
                name: () => this.Helper.Translation.Get("config.multiplySkillBooks.name").ToString(),
                tooltip: () => this.Helper.Translation.Get("config.multiplySkillBooks.tooltip").ToString()
            );

            this.RegisterConditionalCheckbox(
                configMenu,
                skillsPageXpCheckbox,
                name: () => this.Helper.Translation.Get("config.showSkillsPageXpInfo.name").ToString(),
                tooltip: () => this.Helper.Translation.Get("config.showSkillsPageXpInfo.tooltip").ToString()
            );

            configMenu.AddSectionTitle(
                mod: this.Manifest,
                text: () => this.Helper.Translation.Get("config.section.yearScaling").ToString()
            );

            this.RegisterConditionalCheckbox(
                configMenu,
                yearScalingCheckbox,
                name: () => this.Helper.Translation.Get("config.useYearScaling.name").ToString(),
                tooltip: () => this.Helper.Translation.Get("config.useYearScaling.tooltip").ToString()
            );

            this.RegisterConditionalSlider(
                configMenu,
                year1Slider,
                name: () => this.Helper.Translation.Get("config.year1Multiplier.name").ToString(),
                tooltip: () => this.Helper.Translation.Get("config.year1Multiplier.tooltip").ToString()
            );

            this.RegisterConditionalSlider(
                configMenu,
                year2Slider,
                name: () => this.Helper.Translation.Get("config.year2Multiplier.name").ToString(),
                tooltip: () => this.Helper.Translation.Get("config.year2Multiplier.tooltip").ToString()
            );

            this.RegisterConditionalSlider(
                configMenu,
                year3PlusSlider,
                name: () => this.Helper.Translation.Get("config.year3PlusMultiplier.name").ToString(),
                tooltip: () => this.Helper.Translation.Get("config.year3PlusMultiplier.tooltip").ToString()
            );

            configMenu.AddSectionTitle(
                mod: this.Manifest,
                text: () => this.Helper.Translation.Get("config.section.skills").ToString()
            );

            this.RegisterConditionalCheckbox(
                configMenu,
                skillModeCheckbox,
                name: () => this.Helper.Translation.Get("config.useSkillMultipliers.name").ToString(),
                tooltip: () => this.Helper.Translation.Get("config.useSkillMultipliers.tooltip").ToString()
            );

            this.RegisterSkillPair(
                configMenu,
                farmingCheckbox,
                farmingSlider,
                () => this.Helper.Translation.Get("config.farming.name").ToString(),
                () => this.Helper.Translation.Get("config.farming.tooltip").ToString(),
                () => this.Helper.Translation.Get("config.farmingMultiplier.name").ToString(),
                () => this.Helper.Translation.Get("config.farmingMultiplier.tooltip").ToString()
            );
            this.RegisterSkillPair(
                configMenu,
                fishingCheckbox,
                fishingSlider,
                () => this.Helper.Translation.Get("config.fishing.name").ToString(),
                () => this.Helper.Translation.Get("config.fishing.tooltip").ToString(),
                () => this.Helper.Translation.Get("config.fishingMultiplier.name").ToString(),
                () => this.Helper.Translation.Get("config.fishingMultiplier.tooltip").ToString()
            );
            this.RegisterSkillPair(
                configMenu,
                foragingCheckbox,
                foragingSlider,
                () => this.Helper.Translation.Get("config.foraging.name").ToString(),
                () => this.Helper.Translation.Get("config.foraging.tooltip").ToString(),
                () => this.Helper.Translation.Get("config.foragingMultiplier.name").ToString(),
                () => this.Helper.Translation.Get("config.foragingMultiplier.tooltip").ToString()
            );
            this.RegisterSkillPair(
                configMenu,
                miningCheckbox,
                miningSlider,
                () => this.Helper.Translation.Get("config.mining.name").ToString(),
                () => this.Helper.Translation.Get("config.mining.tooltip").ToString(),
                () => this.Helper.Translation.Get("config.miningMultiplier.name").ToString(),
                () => this.Helper.Translation.Get("config.miningMultiplier.tooltip").ToString()
            );
            this.RegisterSkillPair(
                configMenu,
                combatCheckbox,
                combatSlider,
                () => this.Helper.Translation.Get("config.combat.name").ToString(),
                () => this.Helper.Translation.Get("config.combat.tooltip").ToString(),
                () => this.Helper.Translation.Get("config.combatMultiplier.name").ToString(),
                () => this.Helper.Translation.Get("config.combatMultiplier.tooltip").ToString()
            );
            this.RegisterSkillPair(
                configMenu,
                masteryCheckbox,
                masterySlider,
                () => this.Helper.Translation.Get("config.mastery.name").ToString(),
                () => this.Helper.Translation.Get("config.mastery.tooltip").ToString(),
                () => this.Helper.Translation.Get("config.masteryMultiplier.name").ToString(),
                () => this.Helper.Translation.Get("config.masteryMultiplier.tooltip").ToString()
            );
        }

        public void SyncDraftTogglesFromConfig()
        {
            ModConfig active = this.ConfigManager.ActiveConfig;
            this.DraftMultiplySkillBooks = active.MultiplySkillBooks;
            this.DraftShowSkillsPageXpInfo = this.ConfigManager.LocalConfig.ShowSkillsPageXpInfo;
            this.DraftUseSkillMultipliers = active.UseSkillMultipliers;
            this.DraftUseYearScaling = active.UseYearScaling;
            this.DraftIncludeFarming = active.IncludeFarming;
            this.DraftIncludeFishing = active.IncludeFishing;
            this.DraftIncludeForaging = active.IncludeForaging;
            this.DraftIncludeMining = active.IncludeMining;
            this.DraftIncludeCombat = active.IncludeCombat;
            this.DraftIncludeMastery = active.IncludeMastery;
        }

        private ConditionalCheckbox CreateSkillToggleCheckbox(
            Func<bool> getDraft,
            Action<bool> setDraft,
            Func<bool> getSaved,
            Action<bool> setLocal
        )
        {
            return new ConditionalCheckbox(
                getDraftValue: getDraft,
                setDraftValue: setDraft,
                syncDraftFromSaved: () => setDraft(getSaved()),
                commitDraftToSaved: () =>
                {
                    if (!this.ConfigManager.IsHostSynced)
                        setLocal(getDraft());
                },
                isEnabled: () => !this.ConfigManager.IsHostSynced
            );
        }

        private ConditionalMultiplierSlider CreateSkillMultiplierSlider(
            Func<float> getSaved,
            Action<float> setLocal,
            Func<bool> isSkillIncluded
        )
        {
            return new ConditionalMultiplierSlider(
                getSavedValue: getSaved,
                setSavedValue: value =>
                {
                    if (!this.ConfigManager.IsHostSynced)
                        setLocal(ConfigManager.ClampMultiplier(value));
                },
                isEnabled: () => !this.ConfigManager.IsHostSynced && !this.DraftUseYearScaling && this.DraftUseSkillMultipliers && isSkillIncluded(),
                formatValue: ConfigManager.FormatMultiplier,
                min: ConfigManager.MinMultiplier,
                max: ConfigManager.MaxMultiplier,
                step: ConfigManager.MultiplierStep
            );
        }

        private void RegisterSkillPair(
            IGenericModConfigMenuApi configMenu,
            ConditionalCheckbox checkbox,
            ConditionalMultiplierSlider slider,
            Func<string> toggleName,
            Func<string> toggleTooltip,
            Func<string> sliderName,
            Func<string> sliderTooltip
        )
        {
            this.RegisterConditionalCheckbox(configMenu, checkbox, toggleName, toggleTooltip);
            this.RegisterConditionalSlider(configMenu, slider, sliderName, sliderTooltip);
        }

        private void RegisterConditionalSlider(
            IGenericModConfigMenuApi configMenu,
            ConditionalMultiplierSlider slider,
            Func<string> name,
            Func<string> tooltip,
            Action? onMenuOpenedExtra = null
        )
        {
            configMenu.AddComplexOption(
                mod: this.Manifest,
                name: name,
                tooltip: tooltip,
                draw: slider.Draw,
                beforeMenuOpened: () =>
                {
                    onMenuOpenedExtra?.Invoke();
                    slider.OnMenuOpened();
                },
                beforeSave: slider.OnBeforeSave,
                afterReset: slider.OnAfterReset,
                beforeMenuClosed: slider.OnMenuClosed
            );
        }

        private void RegisterConditionalCheckbox(
            IGenericModConfigMenuApi configMenu,
            ConditionalCheckbox checkbox,
            Func<string> name,
            Func<string> tooltip
        )
        {
            configMenu.AddComplexOption(
                mod: this.Manifest,
                name: name,
                tooltip: tooltip,
                draw: checkbox.Draw,
                beforeMenuOpened: checkbox.OnMenuOpened,
                beforeSave: checkbox.OnBeforeSave,
                afterReset: checkbox.OnAfterReset
            );
        }
    }
}
