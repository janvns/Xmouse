using Xmouse.Core.Actions;
using Xmouse.Core.Configuration;
using Xmouse.Core.Geometry;
using Xmouse.Core.Gestures;
using Xmouse.Core.Rules;
using Xmouse.Core.Scrolling;

var tests = new List<(string Name, Action Test)>
{
    ("right gesture recognizes right stroke", RecognizesRightStroke),
    ("right gesture recognizes down-right sequence", RecognizesDownRightSequence),
    ("default gesture sensitivity is tuned for short strokes", DefaultGestureSensitivityIsTunedForShortStrokes),
    ("settings migration lowers old gesture thresholds", SettingsMigrationLowersOldGestureThresholds),
    ("default settings include gesture actions", DefaultSettingsIncludeGestureActions),
    ("scroll calculator respects dead zone", ScrollCalculatorRespectsDeadZone),
    ("screen region normalizes drag corners", ScreenRegionNormalizesDragCorners),
    ("screen region converts to outward pixel bounds", ScreenRegionConvertsToOutwardPixelBounds),
    ("token expander supports selected text and url text", TokenExpanderSupportsSelectedText),
    ("app rule matcher normalizes exe names", AppRuleMatcherNormalizesExeNames)
};

var failed = 0;
foreach (var (name, test) in tests)
{
    try
    {
        test();
        Console.WriteLine($"PASS {name}");
    }
    catch (Exception exception)
    {
        failed++;
        Console.WriteLine($"FAIL {name}: {exception.Message}");
    }
}

if (failed > 0)
{
    Environment.ExitCode = 1;
}

static void RecognizesRightStroke()
{
    var recognizer = new GestureRecognizer(new GestureSettings());
    var result = recognizer.Recognize([
        new GesturePoint(100, 100, 0),
        new GesturePoint(160, 102, 16),
        new GesturePoint(220, 103, 32)
    ]);

    Assert(result.IsGesture, "Expected a gesture.");
    AssertEqual("R", result.Pattern);
}

static void RecognizesDownRightSequence()
{
    var recognizer = new GestureRecognizer(new GestureSettings
    {
        SegmentDistancePixels = 20,
        MinimumDistancePixels = 40
    });

    var result = recognizer.Recognize([
        new GesturePoint(100, 100, 0),
        new GesturePoint(100, 170, 16),
        new GesturePoint(170, 170, 32)
    ]);

    Assert(result.IsGesture, "Expected a gesture.");
    AssertEqual("DR", result.Pattern);
}

static void DefaultGestureSensitivityIsTunedForShortStrokes()
{
    var settings = AppSettings.CreateDefault();

    AssertEqual(24, settings.Gestures.MinimumDistancePixels);
    AssertEqual(12, settings.Gestures.SegmentDistancePixels);
    AssertEqual(10, settings.Gestures.TrailActivationDistancePixels);
}

static void SettingsMigrationLowersOldGestureThresholds()
{
    var settings = AppSettings.CreateDefault();
    settings.SchemaVersion = 1;
    settings.Gestures.MinimumDistancePixels = 42;
    settings.Gestures.SegmentDistancePixels = 26;

    settings.ApplyMigrations();

    AssertEqual(AppSettings.CurrentSchemaVersion, settings.SchemaVersion);
    AssertEqual(24, settings.Gestures.MinimumDistancePixels);
    AssertEqual(12, settings.Gestures.SegmentDistancePixels);
}

static void DefaultSettingsIncludeGestureActions()
{
    var settings = AppSettings.CreateDefault();
    var rightAction = settings.Gestures.Bindings.SingleOrDefault(binding => binding.Pattern == "R")?.Action;

    if (rightAction is null)
    {
        throw new InvalidOperationException("Expected default R action.");
    }

    AssertEqual(ActionKind.Shortcut, rightAction.Kind);
    AssertEqual("Alt+Right", rightAction.Shortcut);
}

static void ScrollCalculatorRespectsDeadZone()
{
    var calculator = new ScrollCalculator(new ScrollSettings { DeadZonePixels = 20 });
    var frame = calculator.Calculate(100, 100, 108, 108);

    Assert(!frame.ShouldScroll, "Expected no scroll inside dead zone.");
}

static void ScreenRegionNormalizesDragCorners()
{
    var region = ScreenRegion.FromPoints(500, 300, 120, 640);

    AssertEqual(120, region.Left);
    AssertEqual(300, region.Top);
    AssertEqual(500, region.Right);
    AssertEqual(640, region.Bottom);
    AssertEqual(380, region.Width);
    AssertEqual(340, region.Height);
}

static void ScreenRegionConvertsToOutwardPixelBounds()
{
    var pixels = new ScreenRegion(12.8, 20.2, 50.1, 88.9).ToPixelRegion();

    AssertEqual(12, pixels.Left);
    AssertEqual(20, pixels.Top);
    AssertEqual(51, pixels.Right);
    AssertEqual(89, pixels.Bottom);
    AssertEqual(39, pixels.Width);
    AssertEqual(69, pixels.Height);
}

static void TokenExpanderSupportsSelectedText()
{
    var context = new ActionContext(SelectedText: "hello world");
    var expanded = TokenExpander.Expand("q={selectedText:url}&raw={selectedText}", context);

    AssertEqual("q=hello%20world&raw=hello world", expanded);
}

static void AppRuleMatcherNormalizesExeNames()
{
    var settings = new AppSettings();
    settings.AppRules.Add(new AppRule
    {
        ProcessName = "chrome",
        DisableGestures = true
    });

    var match = new AppRuleMatcher(settings).Match("chrome.exe");
    Assert(match.DisableGestures, "Expected chrome.exe to match chrome rule.");
}

static void Assert(bool condition, string message)
{
    if (!condition)
    {
        throw new InvalidOperationException(message);
    }
}

static void AssertEqual<T>(T expected, T actual)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
    {
        throw new InvalidOperationException($"Expected {expected}, got {actual}.");
    }
}
