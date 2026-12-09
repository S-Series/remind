using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using REmind.Charting;

/// <summary>Single-file chart persistence with .bak recovery.</summary>
public static class ChartEffectFileStore
{
    public static void ValidateFileId(string value, string name)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 80)
            throw new FormatException(name + " must contain 1-80 letters, numbers, '_' or '-'.");
        foreach (char character in value)
            if (!(character >= 'a' && character <= 'z') && !(character >= 'A' && character <= 'Z') &&
                !(character >= '0' && character <= '9') && character != '_' && character != '-')
                throw new FormatException(name + " must use letters, numbers, '_' or '-'.");
    }

    public static ChartFile Load(string chartPath, out bool recovered, out string chartText)
    {
        string path = Path.GetFullPath(chartPath);
        List<string> failures = new List<string>();
        foreach (string chartCandidate in new[] { path, path + ".bak" })
        {
            if (!File.Exists(chartCandidate)) continue;
            try
            {
                // Parse also enforces the registered Effect parameter contract, so a
                // semantically invalid current file falls through to its backup.
                string text = File.ReadAllText(chartCandidate, Encoding.UTF8);
                ChartFile chart = ChartFileCodec.Parse(text);
                string filenameId = SongChartFiles.GetDifficultyIdFromFileName(
                    Path.GetFileName(path)) ?? Path.GetFileNameWithoutExtension(path);
                ValidateFileId(filenameId, "chart filename");
                if (!string.IsNullOrWhiteSpace(chart.DifficultyId) &&
                    SongChartFiles.GetDifficultyIdFromFileName(Path.GetFileName(path)) != null &&
                    !string.Equals(chart.DifficultyId, filenameId, StringComparison.Ordinal))
                    throw new FormatException("Legacy chart difficultyId does not match its filename.");
                chart.DifficultyId = filenameId;
                recovered = chartCandidate != path;
                chartText = text;
                return chart;
            }
            catch (Exception exception) { failures.Add(chartCandidate + ": " + exception.Message); }
        }
        throw new IOException("Could not load a valid chart or backup. " + string.Join("\n", failures));
    }

    public static void Save(string chartPath, string chartText)
    {
        string path = Path.GetFullPath(chartPath);
        ChartFileCodec.Parse(chartText);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string chartTemp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            WriteDurably(chartTemp, chartText);

            // Preserve the last loadable chart, not an already corrupt current file.
            if (ChartFileCodec.IsCurrentJsonFile(path) ||
                ChartFileCodec.IsCurrentJsonFile(path + ".bak"))
            {
                Load(path, out _, out string previousChart);
                ReplaceText(path + ".bak", previousChart);
            }
            else if (File.Exists(path))
                ReplaceText(path + ".bak", File.ReadAllText(path, Encoding.UTF8));

            Replace(chartTemp, path);
        }
        finally
        {
            if (File.Exists(chartTemp)) File.Delete(chartTemp);
        }
    }

    private static void ReplaceText(string path, string text)
    {
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try { WriteDurably(temporary, text); Replace(temporary, path); }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    private static void WriteDurably(string path, string text)
    {
        byte[] bytes = new UTF8Encoding(false).GetBytes(text);
        using FileStream stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        stream.Write(bytes, 0, bytes.Length);
        stream.Flush(true);
    }

    private static void Replace(string temporary, string path)
    {
        if (File.Exists(path)) File.Replace(temporary, path, null);
        else File.Move(temporary, path);
    }
}
