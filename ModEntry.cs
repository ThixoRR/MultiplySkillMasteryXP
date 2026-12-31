using System;
using MultiplySkillMasteryXP.Patches;
using MultiplySkillMasteryXP.Services;
using MultiplySkillMasteryXP.UI;
using HarmonyLib;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;

namespace MultiplySkillMasteryXP
{
    public sealed class ModEntry : Mod
    {
        private readonly PerScreen<ExperienceAccumulator> Accumulator = new(() => new ExperienceAccumulator());
        private ConfigManager ConfigManager = null!;
        private ConfigMenuRegistrar ConfigMenuRegistrar = null!;

        public override void Entry(IModHelper helper)
        {
            this.ConfigManager = new ConfigManager(helper, this.ModManifest, this.Monitor);
            this.ConfigManager.LoadLocalConfig();

            var harmony = new Harmony(this.ModManifest.UniqueID);
            if (!ExperiencePatches.Apply(harmony, this.ConfigManager, this.Accumulator, this.Monitor))
                return;

            var skillsPageOverlay = new SkillsPageXpOverlay(helper, this.ConfigManager, this.Accumulator);
            SkillsPagePatches.Apply(harmony, skillsPageOverlay, this.Monitor);

            this.ConfigMenuRegistrar = new ConfigMenuRegistrar(helper, this.ModManifest, this.Monitor, this.ConfigManager);
            this.ConfigManager.ConfigChanged += this.ConfigMenuRegistrar.SyncDraftTogglesFromConfig;

            var commandHandler = new ConsoleCommandHandler(helper, this.Monitor, this.ConfigManager, this.Accumulator);
            commandHandler.Register();

            helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
            helper.Events.GameLoop.SaveLoaded += this.OnSaveLoaded;
            helper.Events.GameLoop.DayStarted += this.OnDayStarted;
            helper.Events.GameLoop.ReturnedToTitle += this.OnReturnedToTitle;
            helper.Events.Multiplayer.PeerConnected += this.OnPeerConnected;
            helper.Events.Multiplayer.ModMessageReceived += this.OnModMessageReceived;

            this.ConfigManager.LogCurrentStatus(LogLevel.Info);
        }

        private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
        {
            this.ConfigMenuRegistrar.Register();
        }

        private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
        {
            this.Accumulator.Value.Reset();
            this.ConfigManager.HandleSaveLoaded();
        }

        private void OnDayStarted(object? sender, DayStartedEventArgs e)
        {
            ModConfig active = this.ConfigManager.ActiveConfig;
            if (!active.UseYearScaling || Game1.dayOfMonth != 1 || Game1.season != Season.Spring)
                return;

            if (Game1.year != 2 && Game1.year != 3)
                return;

            float previous = ConfigManager.GetYearMultiplier(active, Game1.year - 1);
            float current = ConfigManager.GetYearMultiplier(active, Game1.year);
            if (Math.Abs(previous - current) < 0.0001f)
                return;

            string formattedMultiplier = ConfigManager.FormatMultiplier(current);
            string hudText = this.Helper.Translation.Get(
                "hud.yearChanged",
                new { year = Game1.year, multiplier = formattedMultiplier }
            ).ToString();

            var message = new HUDMessage(hudText) { noIcon = true, timeLeft = 2500f };
            Game1.addHUDMessage(message);
            this.Monitor.Log($"Year {Game1.year} started: year-scaling experience multiplier updated to {formattedMultiplier}.", LogLevel.Info);
        }

        private void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
        {
            this.Accumulator.ResetAllScreens();
            this.ConfigManager.HandleReturnedToTitle();
        }

        private void OnPeerConnected(object? sender, PeerConnectedEventArgs e)
        {
            this.ConfigManager.HandlePeerConnected(e);
        }

        private void OnModMessageReceived(object? sender, ModMessageReceivedEventArgs e)
        {
            this.ConfigManager.HandleModMessageReceived(e);
        }
    }
}
