using System;
using System.Drawing;
using System.IO;
using System.Linq;
using ThreatSense;

var tests = new (string Name, Action Body)[]
{
    ("monster affix data loads", MonsterAffixDataLoads),
    ("PoE2 data manifest loads", Poe2DataManifestLoads),
    ("Amanamu mod variants are present", AmanamuVariantsArePresent),
    ("effect rule data loads", EffectRuleDataLoads),
    ("Abyss lightless rule retains canonical paths", AbyssLightlessRuleRetainsCanonicalPaths),
    ("Amanamu state prefers immune buff", AmanamuStatePrefersImmuneBuff),
    ("Amanamu state classifies cloud distance", AmanamuStateClassifiesCloudDistance),
    ("Amanamu state rejects invalid geometry", AmanamuStateRejectsInvalidGeometry),
    ("invalid color fails closed to yellow", InvalidColorFailsClosed),
    ("missing data fails closed", MissingDataFailsClosed)
};

var failures = 0;
foreach (var test in tests)
{
    try
    {
        test.Body();
        Console.WriteLine($"PASS {test.Name}");
    }
    catch (Exception ex)
    {
        failures++;
        Console.WriteLine($"FAIL {test.Name}");
        Console.WriteLine($"  {ex.Message}");
    }
}

if (failures > 0)
    throw new InvalidOperationException($"{failures} ThreatSense data test(s) failed.");

Console.WriteLine($"{tests.Length} ThreatSense data tests passed.");

static string FindThreatSenseRoot()
{
    var directory = new DirectoryInfo(AppContext.BaseDirectory);
    while (directory != null)
    {
        if (File.Exists(Path.Combine(directory.FullName, "data", "monster_affixes.json")) &&
            File.Exists(Path.Combine(directory.FullName, "data", "effect_rules.json")))
            return directory.FullName;

        directory = directory.Parent;
    }

    throw new DirectoryNotFoundException("Could not find ThreatSense data files from test output path.");
}

static void MonsterAffixDataLoads()
{
    var entries = ThreatSenseData.LoadMonsterAffixes(FindThreatSenseRoot(), out var message);
    AssertTrue(entries.Count > 2000, $"expected the full PoE2 affix dataset, got {entries.Count}");
    AssertContains(message, "Loaded", "load message");
}

static void Poe2DataManifestLoads()
{
    var manifest = ThreatSenseData.LoadManifest(FindThreatSenseRoot(), out var message);
    AssertTrue(manifest != null && manifest.IsPoE2, "data manifest must identify poe2");
    AssertContains(manifest!.ValidatedAgainstPatch, "0.5.4", "validated patch");
    AssertContains(message, "Data manifest", "manifest message");
}

static void AmanamuVariantsArePresent()
{
    var entries = ThreatSenseData.LoadMonsterAffixes(FindThreatSenseRoot(), out _);
    AssertTrue(entries.Any(x => x.Id == "MonsterAbyssLightlessFaction1"), "monster Amanamu mod missing");
    AssertTrue(entries.Any(x => x.Id == "PlayerMonsterAbyssLightlessFaction1"), "player Amanamu mod missing");
}

static void EffectRuleDataLoads()
{
    var entries = ThreatSenseData.LoadEffectRules(FindThreatSenseRoot(), out var message);
    AssertTrue(entries.Count >= 20, $"expected bundled effect rules, got {entries.Count}");
    AssertTrue(entries.All(x => x.PathContains != null), "effect rule path lists must be non-null");
    AssertContains(message, "Loaded", "load message");
}

static void AbyssLightlessRuleRetainsCanonicalPaths()
{
    var entries = ThreatSenseData.LoadEffectRules(FindThreatSenseRoot(), out _);
    var rule = entries.SingleOrDefault(x => x.Id == "amanamus_void");
    AssertTrue(rule != null, "amanamus_void rule missing");
    AssertTrue(rule!.PathContains.Any(x => x.Contains("abyss_lightless_well", StringComparison.OrdinalIgnoreCase)), "canonical lightless-well path missing");
    AssertTrue(rule.PathContains.Any(x => x.Contains("LightlessWell", StringComparison.OrdinalIgnoreCase)), "LightlessWell path missing");
}

static void InvalidColorFailsClosed()
{
    var definition = new EffectRuleDefinition { Color = "not-a-color" };
    AssertEqual(Color.Yellow.ToArgb(), definition.ParsedColor.ToArgb(), "invalid color fallback");
}

static void AmanamuStatePrefersImmuneBuff()
{
    var state = AmanamuStateRules.Resolve(true, true, float.NaN, float.NaN, float.NaN);
    AssertEqual(AmanamuVoidState.Inside, state, "immune-buff state");
}

static void AmanamuStateClassifiesCloudDistance()
{
    AssertEqual(
        AmanamuVoidState.Inside,
        AmanamuStateRules.Resolve(false, false, 105, 100, 5),
        "inside threshold");
    AssertEqual(
        AmanamuVoidState.Outside,
        AmanamuStateRules.Resolve(false, false, 106, 100, 5),
        "outside threshold");
}

static void AmanamuStateRejectsInvalidGeometry()
{
    AssertEqual(
        AmanamuVoidState.Unknown,
        AmanamuStateRules.Resolve(false, false, float.NaN, 100, 5),
        "missing cloud distance");
    AssertEqual(
        AmanamuVoidState.Unknown,
        AmanamuStateRules.Resolve(false, false, -1, 100, 5),
        "negative cloud distance");
    AssertEqual(
        AmanamuVoidState.Unknown,
        AmanamuStateRules.Resolve(false, false, 10, float.PositiveInfinity, 5),
        "invalid cloud radius");
}

static void MissingDataFailsClosed()
{
    var missingRoot = Path.Combine(Path.GetTempPath(), "ThreatSense-missing-" + Guid.NewGuid().ToString("N"));
    var entries = ThreatSenseData.LoadEffectRules(missingRoot, out var message);
    AssertEqual(0, entries.Count, "missing data should return an empty set");
    AssertContains(message, "Failed", "missing-data message");
}

static void AssertTrue(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}

static void AssertEqual<T>(T expected, T actual, string label)
{
    if (!Equals(expected, actual))
        throw new InvalidOperationException($"{label}: expected '{expected}', got '{actual}'.");
}

static void AssertContains(string value, string expectedPart, string label)
{
    if (!value.Contains(expectedPart, StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException($"{label}: expected '{value}' to contain '{expectedPart}'.");
}
