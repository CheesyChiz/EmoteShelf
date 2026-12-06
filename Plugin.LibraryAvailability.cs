namespace EmoteShelf;

public sealed partial class Plugin
{
    private long nextLibraryAvailabilityCheck;

    private void RefreshLibraryAvailability(bool force = false)
    {
        var now = Environment.TickCount64;
        if (!force && now < nextLibraryAvailabilityCheck) return;
        nextLibraryAvailabilityCheck = now + 2000;
        // An unavailable IPC provider is not evidence that every mod was deleted.
        if (!IntegrationLoaded("Penumbra")) return;
        try
        {
            var installed = getMods.Invoke();
            var root = getRoot.Invoke();
            if (installed is null || string.IsNullOrWhiteSpace(root) || !Directory.Exists(root)) return;
            var missing = discovered.Select(m => m.Directory).Distinct()
                .Where(d => !installed.ContainsKey(d) || !Directory.Exists(Path.Combine(root, d))).ToHashSet();
            if (missing.Count == 0) return;
            discovered.RemoveAll(m => missing.Contains(m.Directory));
            foreach (var directory in missing) draftOptions.Remove(directory);
            if (missing.Contains(selectedModDirectory)) selectedModDirectory = "";
            if (missing.Contains(rightClickMod)) rightClickMod = "";
            inspection = "";
            // A scan already in flight must not restore the stale entries.
            if (libraryScan is not null) ++libraryGeneration;
        }
        catch (Exception ex)
        {
            Log.Debug("Library availability check failed: {Type}", ex.GetType().Name);
        }
    }

    private void RemoveLibraryEntry(string directory)
    {
        // Local-only operation: works even when Penumbra cannot resolve this mod.
        config.HiddenMods.Add(directory);
        draftOptions.Remove(directory);
        rightClickMod = "";
        selectedModDirectory = "";
        inspection = "";
        status = T("Запись убрана из библиотеки.", "Entry removed from library.");
        Save();
    }
}
