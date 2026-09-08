namespace foglalas.Services;

/// <summary>
/// Egyszeri, idempotens fájl-átmozgatás induláskor: az oldalszerkesztő korábban a saját (admin)
/// wwwroot/uploads/w{workspaceId} mappájába mentette a képeket, ma viszont a publikus (foglalas)
/// projekttel KÖZÖS mappába ír (Uploads:RootPath). A régen mentett oldalak HTML-jében a
/// /uploads/w{id}/... URL-ek maradnak, ezért a fájlokat egyszer át kell másolni a közös mappába,
/// különben a publikus oldalon törött képekkel jelennének meg.
///
/// Ugyanez vonatkozik a szállás- és szobaképekre (uploads/workspaces/...): ezeket a PhotoStorage
/// korábban szintén az admin wwwroot-jába mentette, ezért a publikus oldalon nem látszottak.
///
/// Másolunk (nem mozgatunk), és a már meglévő célfájlokat nem írjuk felül: így a lépés
/// tetszőleges sokszor lefuthat, és az admin domainen kiszolgált régi URL-ek is működnek tovább.
/// </summary>
public static class LegacyUploadsMigration
{
    public static void Run(IWebHostEnvironment env, IConfiguration config)
    {
        var uploadsRoot = config["Uploads:RootPath"];
        if (string.IsNullOrWhiteSpace(uploadsRoot)) return;

        var legacyRoot = Path.Combine(env.WebRootPath ?? "", "uploads");
        if (!Directory.Exists(legacyRoot)) return;

        // Ha a konfigurált közös mappa történetesen ugyanaz, mint a sajátunk, nincs mit tenni.
        if (string.Equals(Path.GetFullPath(legacyRoot).TrimEnd(Path.DirectorySeparatorChar),
                          Path.GetFullPath(uploadsRoot).TrimEnd(Path.DirectorySeparatorChar),
                          StringComparison.OrdinalIgnoreCase))
            return;

        var copied = 0;
        try
        {
            foreach (var dir in Directory.EnumerateDirectories(legacyRoot, "w*"))
            {
                var name = Path.GetFileName(dir);
                // Csak a "w" + szám alakú (workspace-azonosítós) mappák a szerkesztőé.
                if (name.Length < 2 || !int.TryParse(name.AsSpan(1), out _)) continue;

                copied += CopyMissing(dir, Path.Combine(uploadsRoot, name), recursive: false);
            }

            // Szállás- és szobaképek: itt a teljes fastruktúrát visszük (workspaces/{ws}/...).
            var legacyWorkspaces = Path.Combine(legacyRoot, "workspaces");
            if (Directory.Exists(legacyWorkspaces))
                copied += CopyMissing(legacyWorkspaces, Path.Combine(uploadsRoot, "workspaces"), recursive: true);

            if (copied > 0)
                Console.WriteLine($"LegacyUploadsMigration: {copied} korábbi feltöltött kép átmásolva ide: {uploadsRoot}");
        }
        catch (Exception ex)
        {
            // Kényelmi lépés — ha a közös mappa épp nem elérhető (jogosultság, hálózati megosztás),
            // az NE dönthesse le az alkalmazást; a képek legfeljebb hiányoznak a publikus oldalról.
            Console.Error.WriteLine($"LegacyUploadsMigration: kihagyva, hiba történt: {ex.Message}");
        }
    }

    /// <summary>Hiányzó fájlok másolása; a meglévő célfájlokat érintetlenül hagyja.</summary>
    private static int CopyMissing(string sourceDir, string targetDir, bool recursive)
    {
        Directory.CreateDirectory(targetDir);
        var copied = 0;

        foreach (var file in Directory.EnumerateFiles(sourceDir))
        {
            var target = Path.Combine(targetDir, Path.GetFileName(file));
            if (File.Exists(target)) continue;
            File.Copy(file, target);
            copied++;
        }

        if (recursive)
        {
            foreach (var dir in Directory.EnumerateDirectories(sourceDir))
                copied += CopyMissing(dir, Path.Combine(targetDir, Path.GetFileName(dir)), recursive: true);
        }

        return copied;
    }
}
