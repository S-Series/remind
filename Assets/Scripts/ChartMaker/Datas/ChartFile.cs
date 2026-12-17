using System;

[Serializable]
public sealed class ChartFile
{
    public int FormatVersion { get; internal set; }
    public bool HasBaseBpm { get; internal set; }
    public double BaseBpm { get; internal set; }
    public bool HasMusicStartCorrectionMs { get; internal set; }
    public double MusicStartCorrectionMs { get; internal set; }
    public string MusicId { get; internal set; }
    public string DifficultyId { get; internal set; }
    public int Level { get; internal set; }
    public string Author { get; internal set; }
    public string ExtraName { get; internal set; }
    public string JacketFile { get; internal set; }
    public string EffectiveJacketFile => string.IsNullOrEmpty(JacketFile)
        ? (string.IsNullOrWhiteSpace(DifficultyId) ? "default" : DifficultyId) + ".jpg"
        : JacketFile;
    public string GimmickId { get; internal set; }
    public string EffectRevision { get; internal set; }
    public ChartHolder[] chartDatas = Array.Empty<ChartHolder>();
    /// <summary>Unscored notes by group, stored apart from the chart rows.</summary>
    public ChartFileExtraGroup[] ExtraGroups = Array.Empty<ChartFileExtraGroup>();
}

/// <summary>One named group of extra notes. Its rows hold notes only.</summary>
[Serializable]
public sealed class ChartFileExtraGroup
{
    public string Name;
    public bool StartsHidden;
    public ChartHolder[] chartDatas = Array.Empty<ChartHolder>();
}
