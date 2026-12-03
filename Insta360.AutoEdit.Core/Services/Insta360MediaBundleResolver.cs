using System.Text.RegularExpressions;
using Insta360.AutoEdit.Core.Models;

namespace Insta360.AutoEdit.Core.Services;

public sealed partial class Insta360MediaBundleResolver
{
    public bool IsInsta360Part(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return IsSupportedPart(Insta360FileNamePattern().Match(Path.GetFileName(path)));
    }

    public IReadOnlyList<Insta360MediaBundle> ResolveDirectory(string directoryPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directoryPath);

        return ResolveFiles(Directory.EnumerateFiles(directoryPath));
    }

    /// <summary>
    /// Selecting any known X3 part imports its recording from the same directory.
    /// Other recordings in that directory are not selected.
    /// </summary>
    public IReadOnlyList<string> ExpandRecordingFiles(IEnumerable<string> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var selected = new HashSet<string>(paths.Select(Path.GetFullPath), StringComparer.OrdinalIgnoreCase);
        var selectedGroups = ResolveFiles(selected);
        var keys = selectedGroups.Select(group => group.RecordingKey)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var directories = selectedGroups.Select(group => Path.GetDirectoryName(group.RecordingKey)!)
            .Distinct(StringComparer.OrdinalIgnoreCase);
        foreach (string directory in directories)
        {
            foreach (var bundle in ResolveDirectory(directory))
            {
                if (keys.Contains(bundle.RecordingKey))
                {
                    selected.UnionWith(bundle.AllPaths);
                }
            }
        }

        return selected.OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public IReadOnlyList<Insta360MediaBundle> ResolveFiles(IEnumerable<string> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);

        var groups = new Dictionary<string, BundleBuilder>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in paths)
        {
            var fullPath = Path.GetFullPath(path);
            var match = Insta360FileNamePattern().Match(Path.GetFileName(fullPath));
            if (!IsSupportedPart(match))
            {
                continue;
            }

            var clipId = $"{match.Groups["date"].Value}_{match.Groups["time"].Value}_{match.Groups["sequence"].Value}";
            string recordingKey = Path.Combine(Path.GetDirectoryName(fullPath)!, clipId);
            if (!groups.TryGetValue(recordingKey, out var bundle))
            {
                bundle = new BundleBuilder();
                groups.Add(recordingKey, bundle);
            }

            var kind = match.Groups["kind"].Value;
            var channel = match.Groups["channel"].Value;
            if (kind.Equals("LRV", StringComparison.OrdinalIgnoreCase))
            {
                bundle.ProxyPath ??= fullPath;
            }
            else if (channel is "00" or "10")
            {
                bundle.Originals[channel] = fullPath;
            }
        }

        return groups
            .OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => new Insta360MediaBundle(
                Path.GetFileName(pair.Key),
                pair.Value.ProxyPath,
                pair.Value.Originals.OrderBy(item => item.Key, StringComparer.Ordinal).Select(item => item.Value).ToArray()))
            .ToArray();
    }

    [GeneratedRegex(
        "^(?<kind>LRV|VID)_(?<date>[0-9]{8})_(?<time>[0-9]{6})_(?<channel>[0-9]{2})_(?<sequence>[0-9]+)\\.(?<extension>lrv|insv)$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Insta360FileNamePattern();

    private static bool IsSupportedPart(Match match) => match.Success &&
        (match.Groups["kind"].Value.Equals("LRV", StringComparison.OrdinalIgnoreCase)
            ? match.Groups["extension"].Value.Equals("lrv", StringComparison.OrdinalIgnoreCase) &&
              match.Groups["channel"].Value is "01" or "11"
            : match.Groups["extension"].Value.Equals("insv", StringComparison.OrdinalIgnoreCase) &&
              match.Groups["channel"].Value is "00" or "10");

    private sealed class BundleBuilder
    {
        public string? ProxyPath { get; set; }

        public SortedDictionary<string, string> Originals { get; } = new(StringComparer.Ordinal);
    }
}
