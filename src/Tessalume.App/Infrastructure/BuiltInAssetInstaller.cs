using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

namespace Tessalume.App.Infrastructure;

internal static class BuiltInAssetInstaller
{
    private const string ThemePrefix = "Tessalume.BuiltInThemes/";
    private const string PetPrefix = "Tessalume.BuiltInPets/";
    private const string CompatibilityPrefix = "Tessalume.Compatibility/";
    private const string DeletedThemesFileName = "deleted-built-in-themes.txt";

    private static IReadOnlyDictionary<string, string> ResourceFolderThemeIds { get; } =
        DiscoverBuiltInThemes();

    public static IReadOnlySet<string> ThemeIds { get; } = ResourceFolderThemeIds.Values
        .ToHashSet(StringComparer.OrdinalIgnoreCase);

    public static bool IsBuiltInTheme(string? themeId) =>
        themeId is not null && ThemeIds.Contains(themeId);

    public static void EnsureInstalled(PortableLayout layout)
    {
        var assembly = typeof(BuiltInAssetInstaller).Assembly;
        var deletedThemeIds = LoadDeletedThemeIds(layout);
        foreach (var resourceName in assembly.GetManifestResourceNames())
        {
            if (resourceName.StartsWith(ThemePrefix, StringComparison.Ordinal))
            {
                var relativeName = resourceName[ThemePrefix.Length..];
                var resourceFolder = GetThemeResourceFolder(relativeName);
                var themeId = ResourceFolderThemeIds.GetValueOrDefault(resourceFolder, resourceFolder);
                if (deletedThemeIds.Contains(themeId))
                {
                    continue;
                }

                ExtractResource(
                    assembly,
                    resourceName,
                    ThemePrefix,
                    layout.ThemesDirectory);
            }
            else if (resourceName.StartsWith(CompatibilityPrefix, StringComparison.Ordinal))
            {
                ExtractResource(
                    assembly,
                    resourceName,
                    CompatibilityPrefix,
                    Path.Combine(layout.RootDirectory, "Compatibility"));
            }
        }
        CompatibilityRuntimeComposer.EnsureComposed(Path.Combine(layout.RootDirectory, "Compatibility"));
    }

    public static void EnsureCompatibilityInstalled(PortableLayout layout)
    {
        var assembly = typeof(BuiltInAssetInstaller).Assembly;
        var destination = Path.Combine(layout.RootDirectory, "Compatibility");
        foreach (var resourceName in assembly.GetManifestResourceNames()
                     .Where(name => name.StartsWith(CompatibilityPrefix, StringComparison.Ordinal)))
        {
            ExtractResource(
                assembly,
                resourceName,
                CompatibilityPrefix,
                destination);
        }
        CompatibilityRuntimeComposer.EnsureComposed(destination);
    }

    public static void EnsurePetsInstalled(PortableLayout layout)
    {
        var assembly = typeof(BuiltInAssetInstaller).Assembly;
        foreach (var resourceName in assembly.GetManifestResourceNames()
                     .Where(name => name.StartsWith(PetPrefix, StringComparison.Ordinal)))
        {
            ExtractPetResource(assembly, resourceName, layout);
        }
    }

    public static void MarkDeleted(PortableLayout layout, string themeId)
    {
        if (!IsBuiltInTheme(themeId)) return;

        var deletedThemeIds = LoadDeletedThemeIds(layout);
        if (!deletedThemeIds.Add(themeId)) return;

        var path = Path.Combine(layout.DataDirectory, DeletedThemesFileName);
        File.WriteAllLines(path, deletedThemeIds.Order(StringComparer.OrdinalIgnoreCase));
    }

    public static void RestoreTheme(PortableLayout layout, string themeId)
    {
        var folder = ResourceFolderThemeIds.Single(pair =>
            string.Equals(pair.Value, themeId, StringComparison.OrdinalIgnoreCase)).Key;
        var assembly = typeof(BuiltInAssetInstaller).Assembly;
        var prefix = ThemePrefix + folder + "/";
        var staging = Path.Combine(layout.ThemesDirectory, $".restore-{Guid.NewGuid():N}");
        Directory.CreateDirectory(staging);
        try
        {
            foreach (var name in assembly.GetManifestResourceNames())
            {
                if (name.StartsWith(prefix, StringComparison.Ordinal))
                    ExtractResource(assembly, name, prefix, staging);
            }
            Directory.Move(staging, Path.Combine(layout.ThemesDirectory, folder));
        }
        finally
        {
            if (Directory.Exists(staging)) Directory.Delete(staging, true);
        }

        var deleted = LoadDeletedThemeIds(layout);
        if (deleted.Remove(themeId))
            File.WriteAllLines(Path.Combine(layout.DataDirectory, DeletedThemesFileName), deleted);
    }

    public static int RestoreDeletedThemes(PortableLayout layout)
    {
        var deletedThemeIds = LoadDeletedThemeIds(layout);
        deletedThemeIds.IntersectWith(ThemeIds);
        if (deletedThemeIds.Count == 0)
        {
            EnsureInstalled(layout);
            return 0;
        }

        var path = Path.Combine(layout.DataDirectory, DeletedThemesFileName);
        if (File.Exists(path))
        {
            File.Delete(path);
        }
        EnsureInstalled(layout);
        return deletedThemeIds.Count;
    }

    private static HashSet<string> LoadDeletedThemeIds(PortableLayout layout)
    {
        var path = Path.Combine(layout.DataDirectory, DeletedThemesFileName);
        return File.Exists(path)
            ? File.ReadAllLines(path)
                .Select(line => line.Trim())
                .Where(line => line.Length > 0)
                .ToHashSet(StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    }

    private static Dictionary<string, string> DiscoverBuiltInThemes()
    {
        var assembly = typeof(BuiltInAssetInstaller).Assembly;
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var resourceName in assembly.GetManifestResourceNames())
        {
            if (!resourceName.StartsWith(ThemePrefix, StringComparison.Ordinal) ||
                !resourceName.EndsWith("/manifest.json", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var relativeName = resourceName[ThemePrefix.Length..];
            var resourceFolder = GetThemeResourceFolder(relativeName);
            using var resource = assembly.GetManifestResourceStream(resourceName)
                ?? throw new InvalidDataException($"Missing embedded theme manifest: {resourceName}");
            using var document = JsonDocument.Parse(resource);
            if (!document.RootElement.TryGetProperty("id", out var idElement) ||
                string.IsNullOrWhiteSpace(idElement.GetString()))
            {
                throw new InvalidDataException($"Embedded theme manifest has no id: {resourceName}");
            }

            var themeId = idElement.GetString()!;
            if (!result.TryAdd(resourceFolder, themeId))
            {
                throw new InvalidDataException($"Duplicate embedded theme folder: {resourceFolder}");
            }
        }

        return result;
    }

    private static string GetThemeResourceFolder(string relativeName)
    {
        var segments = relativeName.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return segments[0];
    }

    private static void ExtractPetResource(
        Assembly assembly,
        string resourceName,
        PortableLayout layout)
    {
        var portableRoot = Path.GetFullPath(layout.RootDirectory);
        var destinationRoot = Path.GetFullPath(layout.PetsDirectory);
        EnsureContained(portableRoot, destinationRoot);
        EnsurePetDirectoryTree(portableRoot, destinationRoot);

        var relativePath = resourceName[PetPrefix.Length..]
            .Replace('/', Path.DirectorySeparatorChar);
        var destinationPath = Path.GetFullPath(Path.Combine(destinationRoot, relativePath));
        EnsureContained(destinationRoot, destinationPath);
        var destinationDirectory = Path.GetDirectoryName(destinationPath)
            ?? throw new InvalidDataException("Embedded pet asset has no destination directory.");
        EnsurePetDirectoryTree(portableRoot, destinationDirectory);
        EnsurePetPathHasNoReparsePoints(portableRoot, destinationPath);
        EnsurePetTemporaryEntriesAreSafe(portableRoot, destinationDirectory, Path.GetFileName(destinationPath));

        using var resource = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidDataException($"Missing embedded pet resource: {resourceName}");
        if (FileMatches(destinationPath, resource))
        {
            return;
        }

        resource.Position = 0;
        string? temporaryPath = null;
        try
        {
            for (var attempt = 0; attempt < 10; attempt++)
            {
                var candidate = Path.Combine(
                    destinationDirectory,
                    $".{Path.GetFileName(destinationPath)}.{RandomNumberGenerator.GetHexString(16)}.tmp");
                EnsureContained(destinationRoot, candidate);
                EnsurePetPathHasNoReparsePoints(portableRoot, candidate);
                FileStream output;
                try
                {
                    output = new FileStream(
                        candidate,
                        FileMode.CreateNew,
                        FileAccess.Write,
                        FileShare.None,
                        64 * 1024,
                        FileOptions.WriteThrough);
                }
                catch (IOException) when (File.Exists(candidate) || Directory.Exists(candidate))
                {
                    EnsurePetPathHasNoReparsePoints(portableRoot, candidate);
                    continue;
                }

                temporaryPath = candidate;
                using (output)
                {
                    resource.CopyTo(output);
                    output.Flush(flushToDisk: true);
                }
                break;
            }

            if (temporaryPath is null)
            {
                throw new IOException("Unable to create a safe temporary pet asset file.");
            }

            EnsurePetPathHasNoReparsePoints(portableRoot, destinationDirectory);
            EnsurePetPathHasNoReparsePoints(portableRoot, destinationPath);
            EnsurePetPathHasNoReparsePoints(portableRoot, temporaryPath);
            File.Move(temporaryPath, destinationPath, overwrite: true);
            temporaryPath = null;
        }
        finally
        {
            if (temporaryPath is not null && File.Exists(temporaryPath))
            {
                var attributes = File.GetAttributes(temporaryPath);
                if ((attributes & FileAttributes.ReparsePoint) == 0)
                {
                    File.Delete(temporaryPath);
                }
            }
        }
    }

    private static void EnsurePetDirectoryTree(string portableRoot, string directory)
    {
        portableRoot = Path.GetFullPath(portableRoot);
        directory = Path.GetFullPath(directory);
        EnsureContained(portableRoot, directory);
        if (File.Exists(portableRoot) && !Directory.Exists(portableRoot))
        {
            throw new InvalidDataException("Portable application root is not a directory.");
        }

        Directory.CreateDirectory(portableRoot);
        EnsurePetPathHasNoReparsePoints(portableRoot, directory);
        Directory.CreateDirectory(directory);
        EnsurePetPathHasNoReparsePoints(portableRoot, directory);
    }

    private static void EnsurePetTemporaryEntriesAreSafe(
        string portableRoot,
        string directory,
        string destinationFileName)
    {
        var randomPrefix = $".{destinationFileName}.";
        var legacyName = destinationFileName + ".tmp";
        foreach (var entry in Directory.EnumerateFileSystemEntries(directory))
        {
            var name = Path.GetFileName(entry);
            if (string.Equals(name, legacyName, StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith(randomPrefix, StringComparison.OrdinalIgnoreCase) &&
                name.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase))
            {
                EnsurePetPathHasNoReparsePoints(portableRoot, entry);
            }
        }
    }

    private static void EnsurePetPathHasNoReparsePoints(string root, string path)
    {
        root = Path.GetFullPath(root);
        path = Path.GetFullPath(path);
        EnsureContained(root, path);
        CheckPetPath(root);

        var relative = Path.GetRelativePath(root, path);
        if (relative == ".") return;

        var current = root;
        foreach (var segment in relative.Split(
                     [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar],
                     StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, segment);
            if (!Directory.Exists(current) && !File.Exists(current)) break;
            CheckPetPath(current);
        }

        static void CheckPetPath(string candidate)
        {
            if ((File.GetAttributes(candidate) & FileAttributes.ReparsePoint) != 0)
            {
                throw new InvalidDataException(
                    $"内置宠物资源不能写入符号链接、目录联接或其他重解析点：{candidate}");
            }
        }
    }

    private static void ExtractResource(
        Assembly assembly,
        string resourceName,
        string prefix,
        string destinationRoot)
    {
        var relativePath = resourceName[prefix.Length..].Replace('/', Path.DirectorySeparatorChar);
        var destinationPath = Path.GetFullPath(Path.Combine(destinationRoot, relativePath));
        EnsureContained(destinationRoot, destinationPath);
        Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);

        using var resource = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidDataException($"Missing embedded resource: {resourceName}");
        if (FileMatches(destinationPath, resource))
        {
            return;
        }

        resource.Position = 0;
        var temporaryPath = destinationPath + ".tmp";
        using (var output = File.Create(temporaryPath))
        {
            resource.CopyTo(output);
        }

        File.Move(temporaryPath, destinationPath, overwrite: true);
    }

    private static bool FileMatches(string path, Stream resource)
    {
        if (!File.Exists(path) || new FileInfo(path).Length != resource.Length)
        {
            return false;
        }

        using var file = File.OpenRead(path);
        Span<byte> fileBuffer = stackalloc byte[8192];
        Span<byte> resourceBuffer = stackalloc byte[8192];
        while (true)
        {
            var fileRead = file.Read(fileBuffer);
            var resourceRead = resource.Read(resourceBuffer);
            if (fileRead != resourceRead)
            {
                return false;
            }

            if (fileRead == 0)
            {
                return true;
            }

            if (!fileBuffer[..fileRead].SequenceEqual(resourceBuffer[..resourceRead]))
            {
                return false;
            }
        }
    }

    private static void EnsureContained(string root, string path)
    {
        var relative = Path.GetRelativePath(Path.GetFullPath(root), path);
        if (relative.Equals("..", StringComparison.Ordinal) ||
            relative.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal) ||
            Path.IsPathRooted(relative))
        {
            throw new InvalidDataException("Embedded asset path escapes the local library.");
        }
    }

}
