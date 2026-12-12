using System.Text.Json;
using SongRecognizer.Models;

namespace SongRecognizer.Services;

internal static class AppDataDirectory
{
    private const string LegacyDataFolderName = "MousaiWinUI";
    private static readonly string CurrentPath = Initialize();

    public static string Path => CurrentPath;

    private static string Initialize()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var currentPath = System.IO.Path.Combine(localAppData, "SongRecognizer");
        var legacyPath = System.IO.Path.Combine(localAppData, LegacyDataFolderName);

        if (Directory.Exists(legacyPath))
        {
            MigrateLegacyData(legacyPath, currentPath);
        }

        Directory.CreateDirectory(currentPath);
        return currentPath;
    }

    private static void MigrateLegacyData(string legacyPath, string currentPath)
    {
        foreach (var directory in Directory.EnumerateDirectories(legacyPath, "*", SearchOption.AllDirectories))
        {
            var relativeDirectory = System.IO.Path.GetRelativePath(legacyPath, directory);
            Directory.CreateDirectory(System.IO.Path.Combine(currentPath, relativeDirectory));
        }

        foreach (var file in Directory.EnumerateFiles(legacyPath, "*", SearchOption.AllDirectories))
        {
            var relativeFile = System.IO.Path.GetRelativePath(legacyPath, file);
            var destination = System.IO.Path.Combine(currentPath, relativeFile);
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(destination)!);
            if (!File.Exists(destination))
            {
                File.Copy(file, destination);
            }
        }

        var queueManifest = System.IO.Path.Combine(currentPath, "Queue", "queue.json");
        if (!File.Exists(queueManifest))
        {
            return;
        }

        try
        {
            var queue = JsonSerializer.Deserialize<List<QueuedRecording>>(File.ReadAllText(queueManifest));
            if (queue is null)
            {
                return;
            }

            foreach (var recording in queue)
            {
                if (!System.IO.Path.IsPathRooted(recording.AudioFilePath))
                {
                    continue;
                }

                var fullPath = System.IO.Path.GetFullPath(recording.AudioFilePath);
                var legacyPrefix = legacyPath.EndsWith(System.IO.Path.DirectorySeparatorChar)
                    ? legacyPath
                    : legacyPath + System.IO.Path.DirectorySeparatorChar;
                if (fullPath.StartsWith(legacyPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    var relativePath = System.IO.Path.GetRelativePath(legacyPath, fullPath);
                    var migratedPath = System.IO.Path.Combine(currentPath, relativePath);
                    if (File.Exists(migratedPath))
                    {
                        recording.AudioFilePath = migratedPath;
                    }
                }
            }

            var json = JsonSerializer.Serialize(queue, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(queueManifest, json);
        }
        catch (JsonException)
        {
            // Leave malformed queue data untouched so it can be recovered later.
        }
    }
}
