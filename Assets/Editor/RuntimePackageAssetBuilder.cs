using System;
using System.IO;
using System.Text;
using REmind.Charting;
using UnityEditor;
using UnityEngine;

public static class RuntimePackageAssetBuilder
{
    private const string ISongChart = "Assets/Data/Music/i/Hard.rd";
    private const string SourceChart =
        "Assets/Tests/Fixtures/EffectGameplaySample.rd";
    private const string Output =
        "Assets/Tests/Fixtures/rmp/EffectGameplaySample.rmp.json";

    [MenuItem("REmind/Build Demo Runtime Package")]
    public static void BuildDemoPackage()
    {
        string root = Directory.GetParent(Application.dataPath).FullName;
        string package = ChartMakerRuntimePackageExporter.Export(
            File.ReadAllText(Path.Combine(root, SourceChart)));
        Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(root, Output)));
        File.WriteAllText(Path.Combine(root, Output), package,
            new UTF8Encoding(false));
        AssetDatabase.ImportAsset(Output, ImportAssetOptions.ForceUpdate);
    }

    [MenuItem("REmind/Build Playable Sample Package")]
    public static void BuildPlayableSamplePackage()
    {
        BuildISongPackage();
    }

    [MenuItem("REmind/Build I Song Runtime Package")]
    public static void BuildISongPackage()
    {
        string root = Directory.GetParent(Application.dataPath).FullName;
        string chartPath = Path.GetFullPath(Path.Combine(root, ISongChart));
        ChartEffectFileStore.Load(chartPath, out _, out string chartText);
        string package = ChartMakerRuntimePackageExporter.Export(chartText, "hard");
        string outputPath = ChartMakerRuntimePackageExporter
            .DefaultOutputPath(chartPath);
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
        File.WriteAllText(outputPath, package, new UTF8Encoding(false));
        string assetPath = outputPath.Substring(root.Length + 1).Replace('\\', '/');
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        Debug.Log("I song runtime package exported: " + assetPath);
    }
}
