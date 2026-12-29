internal static partial class TestSuite
{
    static async Task ReleaseNotesExtractionWorksAcrossPowerShellHostsAsync()
    {
        var repositoryRoot = FindRepositoryRoot();
        var scriptPath = Path.Combine(repositoryRoot, "tools", "Get-ReleaseNotes.ps1");
        var outputRoot = Path.Combine(
            Path.GetTempPath(),
            $"tessalume-release-notes-{Guid.NewGuid():N}");
        Directory.CreateDirectory(outputRoot);
        try
        {
            var hosts = new[]
            {
                Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.System),
                    "WindowsPowerShell",
                    "v1.0",
                    "powershell.exe"),
                "pwsh",
            };
            foreach (var host in hosts)
            {
                var hostName = Path.GetFileNameWithoutExtension(host);
                var outputPath = Path.Combine(outputRoot, $"{hostName}.md");
                var startInfo = new System.Diagnostics.ProcessStartInfo(host)
                {
                    WorkingDirectory = repositoryRoot,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                };
                foreach (var argument in new[]
                         {
                             "-NoProfile",
                             "-NonInteractive",
                             "-ExecutionPolicy",
                             "Bypass",
                             "-File",
                             scriptPath,
                             "-Version",
                             "2.1.2",
                             "-OutputPath",
                             outputPath,
                         })
                {
                    startInfo.ArgumentList.Add(argument);
                }

                using var process = System.Diagnostics.Process.Start(startInfo)
                    ?? throw new InvalidOperationException($"Could not start {hostName}.");
                var standardOutput = await process.StandardOutput.ReadToEndAsync();
                var standardError = await process.StandardError.ReadToEndAsync();
                await process.WaitForExitAsync();
                var notes = File.Exists(outputPath)
                    ? await File.ReadAllTextAsync(outputPath)
                    : string.Empty;
                Ensure(process.ExitCode == 0 &&
                       notes.Contains("便携 EXE 被浏览器或用户重命名", StringComparison.Ordinal) &&
                       !notes.Contains("## 2.1.1", StringComparison.Ordinal),
                    $"{hostName} must extract only the requested release notes. " +
                    $"{standardOutput} {standardError}".Trim());
            }
        }
        finally
        {
            if (Directory.Exists(outputRoot)) Directory.Delete(outputRoot, recursive: true);
        }
    }

    static async Task CompatibilityPackBuildIsDeterministicAsync()
    {
        var repositoryRoot = FindRepositoryRoot();
        var sourceProfile = await ReadSourceCompatibilityProfileAsync(repositoryRoot);
        var profileVersion = sourceProfile.Version.ToString();
        var mismatchVersion = new Version(sourceProfile.Version.Major, sourceProfile.Version.Minor,
            Math.Max(0, sourceProfile.Version.Build) + 1).ToString();
        var scriptPath = Path.Combine(repositoryRoot, "tools", "New-CompatibilityPack.ps1");
        var testRoot = Path.Combine(Path.GetTempPath(), $"tessalume-compat-pack-{Guid.NewGuid():N}");
        var firstOutput = Path.Combine(testRoot, "first");
        var secondOutput = Path.Combine(testRoot, "second");
        var mismatchOutput = Path.Combine(testRoot, "mismatch");

        try
        {
            var mismatch = await RunPackBuildAsync(mismatchOutput, mismatchVersion);
            Ensure(mismatch.ExitCode != 0 &&
                   mismatch.Output.Contains(
                       $"does not match source profileVersion '{profileVersion}'",
                       StringComparison.Ordinal) &&
                   !File.Exists(Path.Combine(
                       mismatchOutput,
                       "Tessalume-Compatibility.zip")),
                "The compatibility builder must clearly reject a version that differs from the source profileVersion.");
            await BuildPackAsync(firstOutput);
            await BuildPackAsync(secondOutput);

            var firstArchive = Path.Combine(firstOutput, "Tessalume-Compatibility.zip");
            var secondArchive = Path.Combine(secondOutput, "Tessalume-Compatibility.zip");
            var firstHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
                await File.ReadAllBytesAsync(firstArchive)));
            var secondHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
                await File.ReadAllBytesAsync(secondArchive)));
            Ensure(firstHash == secondHash,
                "Identical compatibility sources must produce a reproducible ZIP and SHA-256.");

            using var archive = System.IO.Compression.ZipFile.OpenRead(firstArchive);
            var expectedEntries = new[]
            {
                "compatibility-pack.json",
                "compatibility-profile-v3.json",
                "theme-runtime-v2.js",
            };
            Ensure(archive.Entries.Select(entry => entry.FullName).SequenceEqual(expectedEntries) &&
                   archive.Entries.All(entry =>
                       entry.LastWriteTime.Year == 2000 &&
                       entry.LastWriteTime.Month == 1 &&
                       entry.LastWriteTime.Day == 1 &&
                       entry.LastWriteTime.Hour == 0 &&
                       entry.LastWriteTime.Minute == 0 &&
                       entry.LastWriteTime.Second == 0),
                "The compatibility ZIP must retain its fixed contract order and timestamp.");
            using var profileStream = archive.GetEntry("compatibility-profile-v3.json")!.Open();
            using var manifestStream = archive.GetEntry("compatibility-pack.json")!.Open();
            using var profileDocument = JsonDocument.Parse(profileStream);
            using var manifestDocument = JsonDocument.Parse(manifestStream);
            Ensure(profileDocument.RootElement.GetProperty("profileVersion").GetString() == profileVersion &&
                   manifestDocument.RootElement.GetProperty("packVersion").GetString() == profileVersion &&
                   manifestDocument.RootElement.GetProperty("runtimeContractVersion").GetInt32() == sourceProfile.ContractVersion,
                "The compatibility archive must preserve the source profile version and runtime contract without rewriting them.");
        }
        finally
        {
            if (Directory.Exists(testRoot))
            {
                Directory.Delete(testRoot, recursive: true);
            }
        }

        async Task BuildPackAsync(string outputDirectory)
        {
            var result = await RunPackBuildAsync(outputDirectory, profileVersion);
            Ensure(result.ExitCode == 0,
                $"Compatibility pack build failed. {result.Output}".Trim());
        }

        async Task<(int ExitCode, string Output)> RunPackBuildAsync(
            string outputDirectory,
            string version)
        {
            var powerShell = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.System),
                "WindowsPowerShell",
                "v1.0",
                "powershell.exe");
            var startInfo = new System.Diagnostics.ProcessStartInfo(powerShell)
            {
                WorkingDirectory = repositoryRoot,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            foreach (var argument in new[]
                     {
                         "-NoProfile",
                         "-NonInteractive",
                         "-ExecutionPolicy",
                         "Bypass",
                         "-File",
                         scriptPath,
                         "-Version",
                         version,
                         "-MinimumAppVersion",
                         "2.0.0",
                         "-OutputDirectory",
                         outputDirectory,
                     })
            {
                startInfo.ArgumentList.Add(argument);
            }
            startInfo.Environment["PSModulePath"] = string.Empty;

            using var process = System.Diagnostics.Process.Start(startInfo)
                ?? throw new InvalidOperationException("Unable to start the compatibility pack builder.");
            var outputTask = process.StandardOutput.ReadToEndAsync();
            var errorTask = process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();
            var output = await outputTask;
            var error = await errorTask;
            return (process.ExitCode, $"{output} {error}".Trim());
        }
    }



}
