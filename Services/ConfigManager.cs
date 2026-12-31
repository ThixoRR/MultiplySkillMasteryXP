using System;
using System.Globalization;
using System.Linq;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace MultiplySkillMasteryXP.Services
{
    /// <summary>Manages mod configuration, multiplier resolution, validation, and host-to-farmhand multiplayer sync.</summary>
    internal sealed class ConfigManager
    {
        public const float MinMultiplier = 0.25f;
        public const float MaxMultiplier = 10.0f;
        public const float MultiplierStep = 0.25f;

        private const string SyncConfigMessageType = "SyncConfig";
        private const string RequestConfigMessageType = "RequestConfig";

        private readonly IModHelper Helper;
        private readonly IManifest Manifest;
        private readonly IMonitor Monitor;

        private ModConfig? SyncedHostConfig;

        /// <summary>Raised whenever the active configuration changes (reload, reset, save, host sync, or return to title).</summary>
        public event Action? ConfigChanged;

        /// <summary>The local player's <c>config.json</c> instance.</summary>
        public ModConfig LocalConfig { get; private set; } = new();

        /// <summary>Whether the current session is a farmhand using configuration synced from the multiplayer host.</summary>
        public bool IsHostSynced =>
            Context.IsWorldReady && !Context.IsMainPlayer && this.SyncedHostConfig is not null;

        /// <summary>The effective configuration used for experience calculations and read-only UI display.</summary>
        public ModConfig ActiveConfig =>
            this.IsHostSynced ? this.SyncedHostConfig! : this.LocalConfig;

        public ConfigManager(IModHelper helper, IManifest manifest, IMonitor monitor)
        {
            this.Helper = helper;
            this.Manifest = manifest;
            this.Monitor = monitor;
        }

        public void LoadLocalConfig()
        {
            this.LocalConfig = this.Helper.ReadConfig<ModConfig>();
            NormalizeConfig(this.LocalConfig);
        }

        public void ResetLocalConfig()
        {
            if (this.IsHostSynced)
                return;

            this.LocalConfig = new ModConfig();
            this.ConfigChanged?.Invoke();
        }

        public void SaveAndBroadcastLocalConfig()
        {
            NormalizeConfig(this.LocalConfig);
            this.Helper.WriteConfig(this.LocalConfig);
            this.ConfigChanged?.Invoke();
            this.BroadcastConfigToFarmhands();
        }

        public void ReloadLocalConfig()
        {
            this.LocalConfig = this.Helper.ReadConfig<ModConfig>();
            NormalizeConfig(this.LocalConfig);
            this.ConfigChanged?.Invoke();
            this.BroadcastConfigToFarmhands();
        }

        public bool RejectIfFarmhandControlled()
        {
            if (!this.IsHostSynced)
                return false;

            this.Monitor.Log(
                "Cannot modify settings while connected as a farmhand; experience multipliers are synced from the multiplayer host.",
                LogLevel.Warn
            );
            return true;
        }

        public void HandleSaveLoaded()
        {
            if (Context.IsMainPlayer || Context.IsSplitScreen)
            {
                if (Context.IsMainPlayer)
                    this.SyncedHostConfig = null;

                return;
            }

            // Farmhand fallback: request config from the host in case PeerConnected fired before this client was ready.
            if (this.SyncedHostConfig is not null)
                return;

            long hostId = Game1.MasterPlayer.UniqueMultiplayerID;
            IMultiplayerPeer? hostPeer = this.Helper.Multiplayer.GetConnectedPlayer(hostId);
            if (hostPeer?.GetMod(this.Manifest.UniqueID) is not null)
            {
                this.Helper.Multiplayer.SendMessage(
                    message: true,
                    messageType: RequestConfigMessageType,
                    modIDs: new[] { this.Manifest.UniqueID },
                    playerIDs: new[] { hostId }
                );
            }
            else
            {
                this.Monitor.Log(
                    "Connected to a host without Multiply Skill & Mastery XP. Your experience gains will use your local config.json.",
                    LogLevel.Info
                );
            }
        }

        public void HandleReturnedToTitle()
        {
            bool wasSynced = this.SyncedHostConfig is not null;
            this.SyncedHostConfig = null;
            this.ConfigChanged?.Invoke();

            if (wasSynced)
                this.Monitor.Log("Returned to title screen; restored your local config.json settings.", LogLevel.Info);
        }

        public void HandlePeerConnected(PeerConnectedEventArgs e)
        {
            if (!Context.IsMainPlayer || e.Peer.IsSplitScreen)
                return;

            if (e.Peer.GetMod(this.Manifest.UniqueID) is not null)
            {
                this.SendConfigToPeers(new[] { e.Peer.PlayerID });
                this.Monitor.Log($"Synced experience configuration to connected farmhand (ID: {e.Peer.PlayerID}).", LogLevel.Info);
            }
            else
            {
                this.Monitor.Log(
                    $"Farmhand (ID: {e.Peer.PlayerID}) joined without Multiply Skill & Mastery XP. Their experience gains will stay vanilla unless they also install this mod.",
                    LogLevel.Info
                );
            }
        }

        public void HandleModMessageReceived(ModMessageReceivedEventArgs e)
        {
            if (e.FromModID != this.Manifest.UniqueID)
                return;

            if (e.Type == RequestConfigMessageType && Context.IsMainPlayer)
            {
                this.SendConfigToPeers(new[] { e.FromPlayerID });
                return;
            }

            if (e.Type == SyncConfigMessageType && !Context.IsMainPlayer)
            {
                IMultiplayerPeer? senderPeer = this.Helper.Multiplayer.GetConnectedPlayer(e.FromPlayerID);
                bool isFromHost =
                    senderPeer?.IsHost == true ||
                    (Game1.MasterPlayer is not null && e.FromPlayerID == Game1.MasterPlayer.UniqueMultiplayerID);

                if (!isFromHost)
                    return;

                SyncedConfigPayload? payload = e.ReadAs<SyncedConfigPayload>();
                if (payload is null)
                    return;

                ModConfig incoming = payload.ToModConfig();
                NormalizeConfig(incoming);
                this.SyncedHostConfig = incoming;
                this.ConfigChanged?.Invoke();

                this.Monitor.Log("Synced experience configuration from multiplayer host. Local config.json is unchanged.", LogLevel.Info);
                this.LogCurrentStatus(LogLevel.Info);
            }
        }

        public void LogCurrentStatus(LogLevel level)
        {
            ModConfig active = this.ActiveConfig;
            string source = this.GetConfigSourceLabel();
            string booksLabel = active.MultiplySkillBooks ? "on" : "off";

            if (active.UseYearScaling)
            {
                int currentYear = GetCurrentGameYear();
                float currentMult = GetYearMultiplier(active, currentYear);
                this.Monitor.Log(
                    $"Active ({source}, year scaling — Year {currentYear}: {FormatMultiplier(currentMult)}) " +
                    $"[Y1: {FormatMultiplier(active.Year1Multiplier)}, Y2: {FormatMultiplier(active.Year2Multiplier)}, Y3+: {FormatMultiplier(active.Year3PlusMultiplier)}] " +
                    $"(Farming: {active.IncludeFarming}, Fishing: {active.IncludeFishing}, Foraging: {active.IncludeForaging}, Mining: {active.IncludeMining}, Combat: {active.IncludeCombat}, Mastery: {active.IncludeMastery}) | Books: {booksLabel}.",
                    level
                );
            }
            else if (active.UseSkillMultipliers)
            {
                this.Monitor.Log(
                    $"Active ({source}, per-skill mode) — " +
                    $"Farming: {(active.IncludeFarming ? FormatMultiplier(active.FarmingMultiplier) : "off")}, " +
                    $"Fishing: {(active.IncludeFishing ? FormatMultiplier(active.FishingMultiplier) : "off")}, " +
                    $"Foraging: {(active.IncludeForaging ? FormatMultiplier(active.ForagingMultiplier) : "off")}, " +
                    $"Mining: {(active.IncludeMining ? FormatMultiplier(active.MiningMultiplier) : "off")}, " +
                    $"Combat: {(active.IncludeCombat ? FormatMultiplier(active.CombatMultiplier) : "off")}, " +
                    $"Mastery: {(active.IncludeMastery ? FormatMultiplier(active.MasteryMultiplier) : "off")} | Books: {booksLabel}.",
                    level
                );
            }
            else
            {
                this.Monitor.Log(
                    $"Active ({source}, global mode) — Multiplier: {FormatMultiplier(active.ExperienceMultiplier)} " +
                    $"(Farming: {active.IncludeFarming}, Fishing: {active.IncludeFishing}, Foraging: {active.IncludeForaging}, Mining: {active.IncludeMining}, Combat: {active.IncludeCombat}, Mastery: {active.IncludeMastery}) | Books: {booksLabel}.",
                    level
                );
            }
        }

        public static float GetEffectiveSkillMultiplier(ModConfig config, int whichSkill)
        {
            bool enabled = whichSkill switch
            {
                Farmer.farmingSkill => config.IncludeFarming,
                Farmer.fishingSkill => config.IncludeFishing,
                Farmer.foragingSkill => config.IncludeForaging,
                Farmer.miningSkill => config.IncludeMining,
                Farmer.combatSkill => config.IncludeCombat,
                _ => false
            };

            if (!enabled)
                return 1.0f;

            if (config.UseYearScaling)
                return GetYearMultiplier(config, GetCurrentGameYear());

            if (!config.UseSkillMultipliers)
                return config.ExperienceMultiplier;

            return whichSkill switch
            {
                Farmer.farmingSkill => config.FarmingMultiplier,
                Farmer.fishingSkill => config.FishingMultiplier,
                Farmer.foragingSkill => config.ForagingMultiplier,
                Farmer.miningSkill => config.MiningMultiplier,
                Farmer.combatSkill => config.CombatMultiplier,
                _ => 1.0f
            };
        }

        public static float GetEffectiveMasteryMultiplier(ModConfig config)
        {
            if (!config.IncludeMastery)
                return 1.0f;

            if (config.UseYearScaling)
                return GetYearMultiplier(config, GetCurrentGameYear());

            return config.UseSkillMultipliers
                ? config.MasteryMultiplier
                : config.ExperienceMultiplier;
        }

        public static int GetCurrentGameYear()
        {
            return Context.IsWorldReady ? Math.Max(1, Game1.year) : 1;
        }

        public static float GetYearMultiplier(ModConfig config, int year)
        {
            return year switch
            {
                <= 1 => config.Year1Multiplier,
                2 => config.Year2Multiplier,
                _ => config.Year3PlusMultiplier
            };
        }

        public static void NormalizeConfig(ModConfig config)
        {
            if (config.UseYearScaling && config.UseSkillMultipliers)
                config.UseSkillMultipliers = false;

            config.ExperienceMultiplier = ClampMultiplier(config.ExperienceMultiplier);
            config.Year1Multiplier = ClampMultiplier(config.Year1Multiplier);
            config.Year2Multiplier = ClampMultiplier(config.Year2Multiplier);
            config.Year3PlusMultiplier = ClampMultiplier(config.Year3PlusMultiplier);
            config.FarmingMultiplier = ClampMultiplier(config.FarmingMultiplier);
            config.FishingMultiplier = ClampMultiplier(config.FishingMultiplier);
            config.ForagingMultiplier = ClampMultiplier(config.ForagingMultiplier);
            config.MiningMultiplier = ClampMultiplier(config.MiningMultiplier);
            config.CombatMultiplier = ClampMultiplier(config.CombatMultiplier);
            config.MasteryMultiplier = ClampMultiplier(config.MasteryMultiplier);
        }

        public static float ClampMultiplier(float value)
        {
            if (!float.IsFinite(value))
                return 1.0f;

            return Math.Clamp(value, MinMultiplier, MaxMultiplier);
        }

        public static string FormatMultiplier(float value)
        {
            return $"x{value.ToString("0.##", CultureInfo.InvariantCulture)}";
        }

        private void BroadcastConfigToFarmhands()
        {
            if (!Context.IsWorldReady || !Context.IsMainPlayer || !Context.IsMultiplayer)
                return;

            long[] recipients = this.Helper.Multiplayer
                .GetConnectedPlayers()
                .Where(p => !p.IsSplitScreen && p.GetMod(this.Manifest.UniqueID) is not null)
                .Select(p => p.PlayerID)
                .ToArray();

            if (recipients.Length == 0)
                return;

            this.SendConfigToPeers(recipients);
            this.Monitor.Log($"Broadcast updated experience configuration to {recipients.Length} connected farmhand(s).", LogLevel.Info);
        }

        private void SendConfigToPeers(long[] playerIds)
        {
            this.Helper.Multiplayer.SendMessage(
                message: SyncedConfigPayload.FromConfig(this.LocalConfig),
                messageType: SyncConfigMessageType,
                modIDs: new[] { this.Manifest.UniqueID },
                playerIDs: playerIds
            );
        }

        private string GetConfigSourceLabel()
        {
            if (this.IsHostSynced)
                return "synced from host";

            if (Context.IsWorldReady && Context.IsMainPlayer && Context.IsMultiplayer)
            {
                int syncedPeers = this.Helper.Multiplayer
                    .GetConnectedPlayers()
                    .Count(p => !p.IsSplitScreen && p.GetMod(this.Manifest.UniqueID) is not null);

                return syncedPeers > 0 ? $"host, {syncedPeers} farmhand(s) synced" : "host";
            }

            return "local";
        }

        /// <summary>Serializable payload transmitted from host to farmhands.</summary>
        private sealed class SyncedConfigPayload
        {
            public float ExperienceMultiplier { get; set; } = 2.0f;
            public bool MultiplySkillBooks { get; set; }
            public bool UseSkillMultipliers { get; set; }
            public bool UseYearScaling { get; set; }
            public float Year1Multiplier { get; set; } = 2.5f;
            public float Year2Multiplier { get; set; } = 1.75f;
            public float Year3PlusMultiplier { get; set; } = 1.0f;
            public bool IncludeFarming { get; set; } = true;
            public float FarmingMultiplier { get; set; } = 2.0f;
            public bool IncludeFishing { get; set; } = true;
            public float FishingMultiplier { get; set; } = 2.0f;
            public bool IncludeForaging { get; set; } = true;
            public float ForagingMultiplier { get; set; } = 2.0f;
            public bool IncludeMining { get; set; } = true;
            public float MiningMultiplier { get; set; } = 2.0f;
            public bool IncludeCombat { get; set; } = true;
            public float CombatMultiplier { get; set; } = 2.0f;
            public bool IncludeMastery { get; set; } = true;
            public float MasteryMultiplier { get; set; } = 2.0f;

            public static SyncedConfigPayload FromConfig(ModConfig config)
            {
                return new SyncedConfigPayload
                {
                    ExperienceMultiplier = config.ExperienceMultiplier,
                    MultiplySkillBooks = config.MultiplySkillBooks,
                    UseSkillMultipliers = config.UseSkillMultipliers,
                    UseYearScaling = config.UseYearScaling,
                    Year1Multiplier = config.Year1Multiplier,
                    Year2Multiplier = config.Year2Multiplier,
                    Year3PlusMultiplier = config.Year3PlusMultiplier,
                    IncludeFarming = config.IncludeFarming,
                    FarmingMultiplier = config.FarmingMultiplier,
                    IncludeFishing = config.IncludeFishing,
                    FishingMultiplier = config.FishingMultiplier,
                    IncludeForaging = config.IncludeForaging,
                    ForagingMultiplier = config.ForagingMultiplier,
                    IncludeMining = config.IncludeMining,
                    MiningMultiplier = config.MiningMultiplier,
                    IncludeCombat = config.IncludeCombat,
                    CombatMultiplier = config.CombatMultiplier,
                    IncludeMastery = config.IncludeMastery,
                    MasteryMultiplier = config.MasteryMultiplier
                };
            }

            public ModConfig ToModConfig()
            {
                return new ModConfig
                {
                    ExperienceMultiplier = this.ExperienceMultiplier,
                    MultiplySkillBooks = this.MultiplySkillBooks,
                    UseSkillMultipliers = this.UseSkillMultipliers,
                    UseYearScaling = this.UseYearScaling,
                    Year1Multiplier = this.Year1Multiplier,
                    Year2Multiplier = this.Year2Multiplier,
                    Year3PlusMultiplier = this.Year3PlusMultiplier,
                    IncludeFarming = this.IncludeFarming,
                    FarmingMultiplier = this.FarmingMultiplier,
                    IncludeFishing = this.IncludeFishing,
                    FishingMultiplier = this.FishingMultiplier,
                    IncludeForaging = this.IncludeForaging,
                    ForagingMultiplier = this.ForagingMultiplier,
                    IncludeMining = this.IncludeMining,
                    MiningMultiplier = this.MiningMultiplier,
                    IncludeCombat = this.IncludeCombat,
                    CombatMultiplier = this.CombatMultiplier,
                    IncludeMastery = this.IncludeMastery,
                    MasteryMultiplier = this.MasteryMultiplier
                };
            }
        }
    }
}
