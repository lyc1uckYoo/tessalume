internal static partial class TestSuite
{
    static async Task IsolatedImportToRecoveryFlowAsync()
    {
        var root = Path.Combine(Path.GetTempPath(), $"tessalume-release-e2e-{Guid.NewGuid():N}");
        var workspace = Path.Combine(root, "workspace");
        var project = Path.Combine(workspace, "themes", "fixture.archive-theme");
        var library = Path.Combine(root, "themes");
        var data = Path.Combine(root, "data");
        var share = Path.Combine(root, "share", "fixture.archive-theme.zip");
        Directory.CreateDirectory(Path.Combine(workspace, "themes"));
        Directory.CreateDirectory(library);
        Directory.CreateDirectory(data);
        Directory.CreateDirectory(Path.GetDirectoryName(share)!);
        try
        {
            using var fixture = await ArchiveThemeFixture.CreateAsync(project);
            const string legacyPreferences = """
                {
                  "SchemaVersion": 1,
                  "DarkMode": true,
                  "OnboardingCompleted": true,
                  "AutomaticUpdateChecks": false,
                  "FavoriteThemeIds": ["fixture.archive-theme"],
                  "ThemeVisualSettings": {
                    "fixture.archive-theme": {
                      "Dark": { "Chat": { "Brightness": 84, "Opacity": 92 } }
                    }
                  }
                }
                """;
            var settingsPath = Path.Combine(data, "ui-settings.json");
            await File.WriteAllTextAsync(settingsPath, legacyPreferences);
            using (var preferencesStore = new UiPreferencesStore(data))
            {
                var migrated = preferencesStore.Load();
                await preferencesStore.SaveAsync(migrated);
            }

            Ensure(File.Exists(Path.Combine(
                       data,
                       "backups",
                       "latest-before-preferences-migration.json")),
                "The isolated upgrade must preserve the original preferences before migration.");

            var loader = new ThemePackageLoader();
            System.IO.Compression.ZipFile.CreateFromDirectory(project, share);

            var bytes = await File.ReadAllBytesAsync(share);
            var download = new ThemeDownload("fixture.archive-theme", "Fixture", bytes.Length,
                Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)));
            async Task RejectAsync(ThemeDownload entry, byte[] content)
            {
                try
                {
                    await entry.InstallFromAsync(new MemoryStream(content), library, default);
                    throw new InvalidOperationException("Invalid download accepted.");
                }
                catch (InvalidDataException) { }
            }
            await RejectAsync(download, bytes[..^1]);
            await RejectAsync(download with { Sha256 = "invalid" }, bytes);
            await RejectAsync(download with { Id = "wrong.id" }, bytes);
            Ensure(!Directory.EnumerateDirectories(library).Any(), "Failed downloads must leave the library untouched.");
            await download.InstallFromAsync(new MemoryStream(bytes), library, default);
            var imported = (await loader.LoadAsync(Path.Combine(library, download.Id))).Package!;
            var importedRevision = await ThemeFingerprintCalculator.CalculateAsync(imported);
            Ensure(importedRevision == await ThemeFingerprintCalculator.CalculateAsync((await loader.LoadAsync(project)).Package!),
                "A verified download must preserve the theme revision.");
            try
            {
                await download.InstallFromAsync(new MemoryStream(bytes), library, default);
                throw new InvalidOperationException("Download overwrote an existing theme.");
            }
            catch (IOException) { }

            var backupPath = Path.Combine(root, "release-candidate-backup.zip");
            var backupService = new PortableBackupService(root, data, library);
            var backup = await backupService.CreateAsync(
                backupPath,
                new PortableBackupOptions { IncludeImportedThemes = true });
            Ensure(backup.Summary.ImportedThemes.Count == 1 &&
                   backup.Summary.ImportedThemes[0].ThemeId == "fixture.archive-theme",
                "The release-candidate backup must include the explicitly selected imported theme.");

            await File.WriteAllTextAsync(settingsPath, "mutated");
            await File.WriteAllTextAsync(
                Path.Combine(library, "fixture.archive-theme", "skin.css"),
                "mutated");
            var restore = await backupService.RestoreAsync(backupPath);
            Ensure(File.Exists(restore.AutomaticSnapshotPath),
                "Restoring the release-candidate backup must preserve the immediately previous state.");

            UiPreferences restoredPreferences;
            using (var preferencesStore = new UiPreferencesStore(data))
            {
                restoredPreferences = preferencesStore.Load();
            }
            var restoredTheme = await loader.LoadAsync(
                Path.Combine(library, "fixture.archive-theme"));
            Ensure(restoredPreferences.SchemaVersion == UiPreferences.CurrentSchemaVersion &&
                   restoredPreferences.DarkMode &&
                   !restoredPreferences.AutomaticUpdateChecks &&
                   restoredPreferences.FavoriteThemeIds.Contains("fixture.archive-theme") &&
                   restoredPreferences.ThemeVisualOverrides["fixture.archive-theme"].Dark?.Chat?.Brightness == 84 &&
                   restoredTheme.Validation.IsValid,
                "Migration, export, import, backup, and restore must preserve every user setting and a valid theme.");
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }
}
