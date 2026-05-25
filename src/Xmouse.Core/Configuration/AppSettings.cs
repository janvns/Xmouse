using Xmouse.Core.Actions;

namespace Xmouse.Core.Configuration;

public sealed class AppSettings
{
    public const int CurrentSchemaVersion = 2;

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;

    public FeatureSettings Features { get; set; } = new();

    public GestureSettings Gestures { get; set; } = new();

    public ScrollSettings Scroll { get; set; } = new();

    public TextPopupSettings TextPopup { get; set; } = new();

    public SideButtonSettings SideButtons { get; set; } = new();

    public ScriptSettings Scripts { get; set; } = new();

    public ThemeSettings Theme { get; set; } = new();

    public List<AppRule> AppRules { get; set; } = [];

    public static AppSettings CreateDefault()
    {
        var settings = new AppSettings();

        settings.Gestures.Bindings.Add(new GestureBinding("L", ActionDefinition.ShortcutAction("Back", "Alt+Left")));
        settings.Gestures.Bindings.Add(new GestureBinding("R", ActionDefinition.ShortcutAction("Forward", "Alt+Right")));
        settings.Gestures.Bindings.Add(new GestureBinding("U", ActionDefinition.ShortcutAction("New tab", "Ctrl+T")));
        settings.Gestures.Bindings.Add(new GestureBinding("D", ActionDefinition.ShortcutAction("Close tab/window", "Ctrl+W")));
        settings.Gestures.Bindings.Add(new GestureBinding("DR", ActionDefinition.ShortcutAction("Show desktop", "Win+D")));

        settings.TextPopup.Actions.Add(new TextPopupAction(ActionDefinition.ShortcutAction("Copy", "Ctrl+C")));
        settings.TextPopup.Actions.Add(new TextPopupAction(new ActionDefinition
        {
            Name = "Search",
            Kind = ActionKind.SearchSelectedText,
            Url = "https://www.bing.com/search?q={selectedText:url}"
        }));

        settings.SideButtons.XButton1Action = ActionDefinition.ShortcutAction("Back", "Alt+Left");
        settings.SideButtons.XButton2Action = ActionDefinition.ShortcutAction("Forward", "Alt+Right");

        settings.AppRules.Add(new AppRule
        {
            ProcessName = "msedge",
            DisableGlobalScroll = true
        });
        settings.AppRules.Add(new AppRule
        {
            ProcessName = "chrome",
            DisableGlobalScroll = true
        });

        return settings;
    }

    public void ApplyMigrations()
    {
        if (SchemaVersion < 2)
        {
            if (Gestures.MinimumDistancePixels == 42)
            {
                Gestures.MinimumDistancePixels = 24;
            }

            if (Gestures.SegmentDistancePixels == 26)
            {
                Gestures.SegmentDistancePixels = 12;
            }
        }

        SchemaVersion = CurrentSchemaVersion;
    }
}
