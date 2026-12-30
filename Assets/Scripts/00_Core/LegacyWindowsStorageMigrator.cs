using System;
using System.IO;

/// <summary>
/// Copy-first migration of legacy install-root saves/custom data into the
/// persistent-data root. This service is filesystem-only so its safety rules
/// can be exercised without constructing GameManager or loading a scene.
/// </summary>
public static class LegacyWindowsStorageMigrator
{
    public sealed class MigrationResult
    {
        public bool Success;
        public bool Required;
        public string Error;
    }

    public static MigrationResult Migrate(
        string legacyRoot,
        string persistentRoot,
        Action<string> logWarning,
        Action<string> logError)
    {
        if (string.IsNullOrWhiteSpace(legacyRoot) || string.IsNullOrWhiteSpace(persistentRoot))
            return Failure("Legacy or persistent storage root is empty.", false);

        try
        {
            legacyRoot = Path.GetFullPath(legacyRoot);
            persistentRoot = Path.GetFullPath(persistentRoot);
            if (PathsEqual(legacyRoot, persistentRoot))
                return Success(false);

            string legacySaves = Path.Combine(legacyRoot, "saves");
            string legacyCustom = Path.Combine(legacyRoot, "custom");
            if (!Directory.Exists(legacySaves) && !Directory.Exists(legacyCustom))
                return Success(false);

            string legacyReparsePoint = FindReparsePointInPath(legacyRoot);
            if (!string.IsNullOrEmpty(legacyReparsePoint))
                return Failure("Refusing to read legacy storage through a junction/symlink ancestor: " + legacyReparsePoint, true);

            string persistentReparsePoint = FindReparsePointInPath(persistentRoot);
            if (!string.IsNullOrEmpty(persistentReparsePoint))
                return Failure("Refusing to create/use persistent storage through a junction/symlink ancestor: " + persistentReparsePoint, true);

            Directory.CreateDirectory(persistentRoot);
            persistentReparsePoint = FindReparsePointInPath(persistentRoot);
            if (!string.IsNullOrEmpty(persistentReparsePoint))
                return Failure("Refusing to migrate into a persistent-data path that became a junction/symlink: " + persistentReparsePoint, true);

            // Exclusive lock prevents two game processes from interleaving
            // file copies, conflict suffix selection and manifest writes.
            using (new FileStream(
                Path.Combine(persistentRoot, ".legacy-migration.lock"),
                FileMode.OpenOrCreate,
                FileAccess.ReadWrite,
                FileShare.None))
            {
                bool complete = true;
                complete &= CopyDirectory(legacySaves, Path.Combine(persistentRoot, "saves"), persistentRoot, logWarning, logError);
                complete &= CopyDirectory(legacyCustom, Path.Combine(persistentRoot, "custom"), persistentRoot, logWarning, logError);

                string completeMarker = Path.Combine(persistentRoot, "legacy-migration-complete.txt");
                string incompleteMarker = Path.Combine(persistentRoot, "legacy-migration-incomplete.txt");
                if (!complete)
                {
                    const string message = "Legacy saves/custom migration is incomplete. Original files were retained; fix the reported error and retry.";
                    File.WriteAllText(
                        incompleteMarker,
                        DateTime.UtcNow.ToString("O") + Environment.NewLine + message + Environment.NewLine);
                    if (File.Exists(completeMarker))
                        File.Delete(completeMarker);
                    return Failure(message, true);
                }

                File.WriteAllText(
                    completeMarker,
                    DateTime.UtcNow.ToString("O") + Environment.NewLine +
                    "saves/custom copied and verified; legacy originals retained." + Environment.NewLine);
                if (File.Exists(incompleteMarker))
                    File.Delete(incompleteMarker);
                return Success(true);
            }
        }
        catch (Exception exception)
        {
            if (logError != null)
                logError("[LegacyWindowsStorageMigrator] Migration failed; original files remain untouched: " + exception.Message);
            return Failure(exception.Message, true);
        }
    }

    private static MigrationResult Success(bool required)
    {
        return new MigrationResult { Success = true, Required = required, Error = string.Empty };
    }

    private static MigrationResult Failure(string error, bool required)
    {
        return new MigrationResult { Success = false, Required = required, Error = error };
    }

    private static bool PathsEqual(string left, string right)
    {
        return string.Equals(
            left.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
            right.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
            StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsReparsePoint(string path)
    {
        return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;
    }

    private static string FindReparsePointInPath(string path)
    {
        string current = Path.GetFullPath(path);
        while (!string.IsNullOrEmpty(current))
        {
            try
            {
                if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                    return current;
            }
            catch (FileNotFoundException)
            {
                // The final directory may not exist yet; inspect its parents.
            }
            catch (DirectoryNotFoundException)
            {
                // An earlier path segment may not exist yet; inspect its parents.
            }

            DirectoryInfo parent = Directory.GetParent(current);
            if (parent == null)
                break;

            string parentPath = Path.GetFullPath(parent.FullName);
            if (PathsEqual(parentPath, current))
                break;
            current = parentPath;
        }

        return null;
    }

    private static bool CopyDirectory(
        string sourceDirectory,
        string destinationDirectory,
        string persistentRoot,
        Action<string> logWarning,
        Action<string> logError)
    {
        if (!Directory.Exists(sourceDirectory))
            return true;

        if (IsReparsePoint(sourceDirectory))
        {
            if (logError != null)
                logError("[LegacyWindowsStorageMigrator] Refusing to follow a legacy directory junction/symlink: " + sourceDirectory);
            return false;
        }

        if (Directory.Exists(destinationDirectory) && IsReparsePoint(destinationDirectory))
        {
            if (logError != null)
                logError("[LegacyWindowsStorageMigrator] Refusing to migrate into a destination junction/symlink: " + destinationDirectory);
            return false;
        }

        Directory.CreateDirectory(destinationDirectory);
        string[] files;
        string[] directories;
        try
        {
            files = Directory.GetFiles(sourceDirectory);
            directories = Directory.GetDirectories(sourceDirectory);
        }
        catch (Exception exception)
        {
            if (logWarning != null)
                logWarning("[LegacyWindowsStorageMigrator] Could not enumerate '" + sourceDirectory + "': " + exception.Message);
            return false;
        }

        bool complete = true;
        foreach (string sourceFile in files)
        {
            string destinationFile = Path.Combine(destinationDirectory, Path.GetFileName(sourceFile));
            try
            {
                if (IsReparsePoint(sourceFile))
                {
                    if (logError != null)
                        logError("[LegacyWindowsStorageMigrator] Refusing to follow a legacy file symlink: " + sourceFile);
                    complete = false;
                    continue;
                }
                CopyFilePreservingConflicts(sourceFile, destinationFile, persistentRoot, logWarning);
            }
            catch (Exception exception)
            {
                complete = false;
                if (logError != null)
                    logError("[LegacyWindowsStorageMigrator] Could not copy '" + sourceFile + "': " + exception.Message + ". Original retained.");
            }
        }

        foreach (string sourceChild in directories)
        {
            if (!CopyDirectory(
                sourceChild,
                Path.Combine(destinationDirectory, Path.GetFileName(sourceChild)),
                persistentRoot,
                logWarning,
                logError))
                complete = false;
        }

        return complete;
    }

    private static void CopyFilePreservingConflicts(
        string source,
        string destination,
        string persistentRoot,
        Action<string> logWarning)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(destination));
        if (File.Exists(destination) && IsReparsePoint(destination))
            throw new IOException("Refusing to follow a destination file symlink: " + destination);
        if (!File.Exists(destination))
        {
            CopyFileAtomically(source, destination);
            return;
        }

        if (FilesAreIdentical(source, destination))
            return;

        string conflictCopy = destination + ".legacy-conflict";
        int suffix = 1;
        while (File.Exists(conflictCopy) && !FilesAreIdentical(source, conflictCopy))
        {
            conflictCopy = destination + ".legacy-conflict-" + suffix;
            suffix++;
        }

        if (!File.Exists(conflictCopy))
            CopyFileAtomically(source, conflictCopy);
        if (!RecordConflict(persistentRoot, source, conflictCopy))
            throw new IOException("Conflict data was copied, but its recovery manifest could not be written.");
        if (logWarning != null)
            logWarning("[LegacyWindowsStorageMigrator] Existing destination differs; legacy data was preserved separately at '" + conflictCopy + "'.");
    }

    private static bool RecordConflict(string persistentRoot, string source, string preservedCopy)
    {
        try
        {
            string manifest = Path.Combine(persistentRoot, "legacy-migration-conflicts.txt");
            string suffix = "\t" + source + "\t" + preservedCopy;
            if (File.Exists(manifest))
            {
                string[] entries = File.ReadAllLines(manifest);
                for (int i = 0; i < entries.Length; i++)
                {
                    if (entries[i].EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }
            File.AppendAllText(
                manifest,
                DateTime.UtcNow.ToString("O") + "\t" + source + "\t" + preservedCopy + Environment.NewLine);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static void CopyFileAtomically(string source, string destination)
    {
        // Unique same-directory temp leaves orphaned files from interrupted
        // previous attempts untouched and guarantees same-volume rename.
        string temporaryPath = destination + ".legacy-migration-" + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (FileStream input = File.OpenRead(source))
            using (FileStream output = new FileStream(
                temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                input.CopyTo(output);
                output.Flush(true);
            }

            if (!FilesAreIdentical(source, temporaryPath))
                throw new IOException("Copied legacy file failed byte-for-byte verification.");

            if (File.Exists(destination))
            {
                if (FilesAreIdentical(source, destination))
                {
                    File.Delete(temporaryPath);
                    return;
                }
                throw new IOException("Destination appeared during migration and contains different data.");
            }

            File.Move(temporaryPath, destination);
            if (!FilesAreIdentical(source, destination))
                throw new IOException("Final legacy copy failed byte-for-byte verification.");
        }
        catch
        {
            try
            {
                if (File.Exists(temporaryPath))
                    File.Delete(temporaryPath);
            }
            catch
            {
                // The original remains intact; a unique orphan temp is safe to retry around.
            }
            throw;
        }
    }

    private static bool FilesAreIdentical(string leftPath, string rightPath)
    {
        FileInfo leftInfo = new FileInfo(leftPath);
        FileInfo rightInfo = new FileInfo(rightPath);
        if (!leftInfo.Exists || !rightInfo.Exists || leftInfo.Length != rightInfo.Length)
            return false;

        using (FileStream left = File.OpenRead(leftPath))
        using (FileStream right = File.OpenRead(rightPath))
        {
            byte[] leftBuffer = new byte[81920];
            byte[] rightBuffer = new byte[81920];
            while (true)
            {
                int leftRead = left.Read(leftBuffer, 0, leftBuffer.Length);
                int rightRead = right.Read(rightBuffer, 0, rightBuffer.Length);
                if (leftRead != rightRead)
                    return false;
                if (leftRead == 0)
                    return true;
                for (int i = 0; i < leftRead; i++)
                {
                    if (leftBuffer[i] != rightBuffer[i])
                        return false;
                }
            }
        }
    }
}
