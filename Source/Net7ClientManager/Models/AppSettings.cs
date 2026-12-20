namespace Net7ClientManager.Models;

public sealed class AppSettings
{
    public const int MaximumExtraLoginDelayMilliseconds = 30000;

    private static readonly SlotResolutionPreset[] defaultSlotResolutionPresets =
    [
        new() { Name = "640×480", Width = 640, Height = 480 },
        new() { Name = "720×480", Width = 720, Height = 480 },
        new() { Name = "720×576", Width = 720, Height = 576 },
        new() { Name = "800×600", Width = 800, Height = 600 },
        new() { Name = "1024×768", Width = 1024, Height = 768 },
        new() { Name = "1152×864", Width = 1152, Height = 864 },
        new() { Name = "1176×664", Width = 1176, Height = 664 },
        new() { Name = "1280×720", Width = 1280, Height = 720 },
        new() { Name = "1280×768", Width = 1280, Height = 768 },
        new() { Name = "1280×800", Width = 1280, Height = 800 },
        new() { Name = "1280×960", Width = 1280, Height = 960 },
        new() { Name = "1280×1024", Width = 1280, Height = 1024 },
        new() { Name = "1360×768", Width = 1360, Height = 768 },
        new() { Name = "1366×768", Width = 1366, Height = 768 },
        new() { Name = "1440×1080", Width = 1440, Height = 1080 },
        new() { Name = "1600×900", Width = 1600, Height = 900 },
        new() { Name = "1600×1024", Width = 1600, Height = 1024 },
        new() { Name = "1600×1200", Width = 1600, Height = 1200 },
        new() { Name = "1680×1050", Width = 1680, Height = 1050 },
        new() { Name = "1920×1080", Width = 1920, Height = 1080 },
        new() { Name = "1920×1200", Width = 1920, Height = 1200 },
        new() { Name = "1920×1440", Width = 1920, Height = 1440 },
        new() { Name = "2048×1536", Width = 2048, Height = 1536 },
        new() { Name = "2560×1440", Width = 2560, Height = 1440 },
        new() { Name = "2560×1600", Width = 2560, Height = 1600 },
        new() { Name = "3840×2160", Width = 3840, Height = 2160 },
        new() { Name = "1920×2160", Width = 1920, Height = 2160 },
        new() { Name = "1440×900", Width = 1440, Height = 900 },
];
    public bool StartMinimizedToTray { get; init; }

    public bool AutoDockNewClients { get; init; } = true;

    public bool AutoAssignNewClients { get; init; } = true;

    public string? PathToNet7Launcher { get; set; }

    // Added to the automatic login and character selection waits, for
    // computers on which the built-in timing is too fast.
    public int ExtraLoginDelayMilliseconds { get; set; }

    public Guid? CurrentProfileId { get; set; }

    public List<LayoutProfile> Profiles { get; init; } = [];

    public bool HasProfiles => this.Profiles.Count > 0;

    public string DefaultSlotResolutionPresetName { get; set; } = "1920×1080";

    public List<SlotResolutionPreset> SlotResolutionPresets { get; set; } = [];

    public MainWindowSettings MainWindow { get; set; } = new();

    public QuickLaunchSettings QuickLaunch { get; set; } = new();

    public FleetCommandSettings FleetCommands { get; set; } = new();

    public NavigationPlannerSettings NavigationPlanner { get; set; } = new();

    public GalaxyAtlasSettings GalaxyAtlas { get; set; } = new();

    public WorldFindSettings WorldFind { get; set; } = new();

    public AddonCenterSettings AddonCenter { get; set; } = new();

    public ForgeContributionSettings ForgeContributions { get; set; } = new();

    public PilotArchiveSettings PilotArchive { get; set; } = new();

    public HistorySettings History { get; set; } = new();

    public GameItemToolTipSettings GameItemToolTips { get; set; } = new();

    public GameBuffOverlaySettings GameBuffOverlay { get; set; } = new();

    public GameSettingsEditorSettings GameSettingsEditor { get; set; } = new();

    public SocialSettings Social { get; set; } = new();

    public ChatCompanionSettings ChatCompanion { get; set; } = new();

    public Dictionary<string, SavedWindowPlacement> WindowPlacements
    { get; set; } = new(StringComparer.Ordinal);

    public LayoutProfile? GetCurrentProfile()
    {
        if (this.CurrentProfileId == null)
        {
            return null;
        }

        return this.Profiles.FirstOrDefault(
            profile => profile.Id == this.CurrentProfileId.Value);
    }

    public LayoutProfile CreateProfile(string name)
    {
        var profile = new LayoutProfile
        {
            Name = string.IsNullOrWhiteSpace(name)
                ? "Default"
                : name.Trim(),
        };

        this.Profiles.Add(profile);
        this.CurrentProfileId = profile.Id;

        return profile;
    }

    public void EnsureDefaults()
    {
        this.ExtraLoginDelayMilliseconds = Math.Clamp(
            this.ExtraLoginDelayMilliseconds,
            0,
            MaximumExtraLoginDelayMilliseconds);
        this.MainWindow ??= new MainWindowSettings();
        this.QuickLaunch ??= new QuickLaunchSettings();
        this.FleetCommands ??= new FleetCommandSettings();
        this.FleetCommands.EnsureDefaults();
        this.ForgeContributions ??= new ForgeContributionSettings();
        this.PilotArchive ??= new PilotArchiveSettings();
        this.PilotArchive.EnsureDefaults();
        this.History ??= new HistorySettings();
        this.GameItemToolTips ??= new GameItemToolTipSettings();
        this.GameItemToolTips.EnsureDefaults();
        this.GameBuffOverlay ??= new GameBuffOverlaySettings();
        this.GameSettingsEditor ??= new GameSettingsEditorSettings();
        this.Social ??= new SocialSettings();
        this.Social.EnsureDefaults();
        this.ChatCompanion ??= new ChatCompanionSettings();
        this.ChatCompanion.EnsureDefaults();
        this.WindowPlacements ??= new Dictionary<string, SavedWindowPlacement>(
            StringComparer.Ordinal);
        this.AddonCenter ??= new AddonCenterSettings();
        this.AddonCenter.UnassignedEnabledAddonIds ??= [];
        this.AddonCenter.UnassignedAddonWindowPlacements ??= [];
        this.ForgeContributions.EnsureDefaults();
        this.WorldFind ??= new WorldFindSettings();
        this.WorldFind.ColumnWidths ??= new Dictionary<string, int>(
            StringComparer.Ordinal);

        if (this.CurrentProfileId != null &&
            this.Profiles.TrueForAll(
                profile => profile.Id != this.CurrentProfileId.Value))
        {
            this.CurrentProfileId = null;
        }

        foreach (var slot in this.Profiles.SelectMany(profile => profile.Slots))
        {
            if (slot.GameResolutionWidth <= 0 ||
                slot.GameResolutionHeight <= 0)
            {
                slot.GameResolutionWidth = slot.Bounds.Width;
                slot.GameResolutionHeight = slot.Bounds.Height;
            }

            var titleBarMode = slot.EffectiveTitleBarMode;

            if (!Enum.IsDefined(titleBarMode))
            {
                titleBarMode = ClientTitleBarMode.Always;
            }

            slot.TitleBarMode = titleBarMode;
            slot.ShowTitleBar = titleBarMode == ClientTitleBarMode.Always;
            slot.TitleBarHoverDelaySeconds = Math.Clamp(
                slot.TitleBarHoverDelaySeconds,
                0.10m,
                5.00m);

            if (!Enum.IsDefined(slot.NavigationPresentationMode))
            {
                slot.NavigationPresentationMode =
                    NavigationPresentationMode.Companion;
            }

            if (!Enum.IsDefined(slot.MissionWikiPresentationMode))
            {
                slot.MissionWikiPresentationMode =
                    MissionWikiPresentationMode.InGame;
            }

            slot.MissionWikiLeftPaneRatio = Math.Clamp(
                slot.MissionWikiLeftPaneRatio,
                0.30,
                0.62);
            slot.MissionWikiListPaneRatio = Math.Clamp(
                slot.MissionWikiListPaneRatio,
                0.18,
                0.60);
            slot.MissionWikiDetailsPaneRatio = Math.Clamp(
                slot.MissionWikiDetailsPaneRatio,
                0.18,
                0.60);

            if (slot.MissionWikiListPaneRatio +
                slot.MissionWikiDetailsPaneRatio > 0.82)
            {
                slot.MissionWikiDetailsPaneRatio =
                    0.82 - slot.MissionWikiListPaneRatio;
            }
        }

        foreach (var defaultPreset in defaultSlotResolutionPresets)
        {
            var existingPreset = this.SlotResolutionPresets.FirstOrDefault(preset =>
                preset.Width == defaultPreset.Width &&
                preset.Height == defaultPreset.Height);

            if (existingPreset == null)
            {
                this.SlotResolutionPresets.Add(new SlotResolutionPreset
                {
                    Name = defaultPreset.Name,
                    Width = defaultPreset.Width,
                    Height = defaultPreset.Height,
                });

                continue;
            }

            existingPreset.Name = defaultPreset.Name;
        }

        var defaultPresetOrder = defaultSlotResolutionPresets
            .Select((preset, index) => new
            {
                Key = (preset.Width, preset.Height),
                Index = index,
            })
            .ToDictionary(item => item.Key, item => item.Index);

        this.SlotResolutionPresets = [.. this.SlotResolutionPresets
        .Select((preset, index) => new
        {
            Preset = preset,
            OriginalIndex = index,
            DefaultIndex = defaultPresetOrder.GetValueOrDefault((preset.Width, preset.Height), int.MaxValue),
        })
        .OrderBy(item => item.DefaultIndex)
        .ThenBy(item => item.OriginalIndex)
        .Select(item => item.Preset)];

        if (string.IsNullOrWhiteSpace(this.DefaultSlotResolutionPresetName)
            || string.Equals(
                this.DefaultSlotResolutionPresetName,
                "1280×720",
                StringComparison.Ordinal)
            || this.SlotResolutionPresets.TrueForAll(preset => !string.Equals(preset.Name, this.DefaultSlotResolutionPresetName, StringComparison.Ordinal)))
        {
            var preferredDefault = this.SlotResolutionPresets.FirstOrDefault(preset =>
                                       string.Equals(preset.Name, "1920×1080", StringComparison.Ordinal))
                                   ?? this.SlotResolutionPresets[0];

            this.DefaultSlotResolutionPresetName = preferredDefault.Name;
        }

        var quickLaunchHostPreset = this.SlotResolutionPresets.FirstOrDefault(preset =>
            string.Equals(
                preset.Name,
                this.QuickLaunch.HostResolutionPresetName,
                StringComparison.Ordinal))
            ?? this.SlotResolutionPresets.FirstOrDefault(preset =>
                string.Equals(
                    preset.Name,
                    this.DefaultSlotResolutionPresetName,
                    StringComparison.Ordinal))
            ?? this.SlotResolutionPresets[0];

        this.QuickLaunch.HostResolutionPresetName = quickLaunchHostPreset.Name;

        if (this.QuickLaunch.GameResolutionWidth <= 0 ||
            this.QuickLaunch.GameResolutionHeight <= 0)
        {
            this.QuickLaunch.GameResolutionWidth = quickLaunchHostPreset.Width;
            this.QuickLaunch.GameResolutionHeight = quickLaunchHostPreset.Height;
        }
    }
}
