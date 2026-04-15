using System.Globalization;
using System.Text;

namespace BatteryPowerLogger;

internal static class CsvLogReader
{
    public static List<BatterySample> LoadRecentSamples(string logDirectory, TimeSpan range)
    {
        List<BatterySample> samples = new();
        if (!Directory.Exists(logDirectory))
            return samples;

        DateTime threshold = DateTime.Now - range;
        foreach (string path in Directory.GetFiles(logDirectory, "battery-power-*.csv"))
        {
            foreach (BatterySample? sample in ReadFile(path, threshold))
            {
                if (sample != null)
                    samples.Add(sample);
            }
        }

        samples.Sort((a, b) => a.TimestampLocal.CompareTo(b.TimestampLocal));
        return samples;
    }

    private static IEnumerable<BatterySample?> ReadFile(string path, DateTime threshold)
    {
        string[] lines;
        try
        {
            lines = File.ReadAllLines(path, Encoding.UTF8);
        }
        catch
        {
            yield break;
        }

        for (int i = 1; i < lines.Length; i++)
        {
            string line = lines[i];
            if (string.IsNullOrWhiteSpace(line))
                continue;

            string[] parts = SplitCsvLine(line);
            if (parts.Length < 6)
                continue;

            if (!DateTime.TryParseExact(parts[0], "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime timestamp))
                continue;

            if (timestamp < threshold)
                continue;

            float? displayPower = null;
            if (!string.IsNullOrWhiteSpace(parts[3]) &&
                float.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float displayParsed))
            {
                displayPower = displayParsed;
            }

            if (!float.TryParse(parts[4], NumberStyles.Float, CultureInfo.InvariantCulture, out float signedPower))
                continue;

            yield return new BatterySample(timestamp, parts[1], parts[2], displayPower, signedPower, parts[5]);
        }
    }

    private static string[] SplitCsvLine(string line)
    {
        List<string> parts = new();
        StringBuilder current = new();
        bool inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (c == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (c == ',' && !inQuotes)
            {
                parts.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }

        parts.Add(current.ToString());
        return parts.ToArray();
    }
}
