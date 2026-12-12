using System.Text.Json.Serialization;

namespace AchillesCosmos;

/// <summary>Portable artwork and layout. Sizes and offsets use WPF device-independent units.</summary>
public sealed record Skin
{
    internal static bool IsAtmosphere(string pattern) => pattern is "Terminal" or "Neon" or "Cosmos";
    public string Name { get; set; } = "月光";
    public string StartColor { get; set; } = "#1B2451";
    public string EndColor { get; set; } = "#414480";
    public string AccentColor { get; set; } = "#FFD580";
    public string TextColor { get; set; } = "#FFF8EC";
    public string FontFamily { get; set; } = "Microsoft YaHei UI";
    public string Caption { get; set; } = "";
    public string Decoration { get; set; } = "";
    public string Background { get; set; } = "";
    public string Pattern { get; set; } = "Stars";
    public string Credit { get; set; } = "";
    public double Detail { get; set; } = 1;
    public bool Ornament { get; set; } = true;
    public string Side { get; set; } = "Right";
    public double FontSize { get; set; } = 15;
    public double Radius { get; set; } = 12;
    public double Padding { get; set; } = 5;
    public double Ribbon { get; set; } = 30;
    public double Opacity { get; set; } = 1;
    public double ArtSize { get; set; } = 88;
    public double ArtX { get; set; }
    public double ArtY { get; set; }
    public double Rotation { get; set; }
    public double BackgroundOpacity { get; set; } = 0.75;
    public double Speed { get; set; } = 1;
    public bool ShowWord { get; set; } = true;
    public bool Marker { get; set; } = true;
    public bool Flip { get; set; }
    public bool Bold { get; set; }

    public const double DefaultCompanionSize = 120;
    public string CompanionImage { get; set; } = "";
    public double CompanionSize { get; set; } = DefaultCompanionSize;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool CompanionInverted { get; set; }

    /// <summary>Vertical center of the ribbon crop, from top (0) to bottom (1). Null keeps the original rendering.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? SceneHorizon { get; set; }
    public string RibbonBackground { get; set; } = "";
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool SplitScene { get; set; }
    /// <summary>Optional crop for the main image while joined. Null follows SceneHorizon.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? MainHorizon { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public double CompanionX { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public double CompanionY { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool CompanionFlip { get; set; }
    public double ArtOpacity { get; set; } = 1;
    public double CompanionOpacity { get; set; } = 1;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? SceneSplit { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? SceneAngle { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? SceneFocus { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? MainFocus { get; set; }
    public double SceneZoom { get; set; } = 1;
    public double MainZoom { get; set; } = 1;
}
