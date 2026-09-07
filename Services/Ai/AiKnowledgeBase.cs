using Microsoft.Extensions.Hosting;

namespace foglalas.Services.Ai;

/// <summary>
/// A felhasználói kézikönyv betöltése (Docs/felhasznaloi-kezikonyv.md). Ez a dokumentum a
/// súgó "tudása": a hogyan-kérdésekre kizárólag ebből válaszolhat a modell, így a válaszok
/// a valódi menüpontokat és folyamatokat követik. Singleton, egyszer olvassa be a fájlt.
/// </summary>
public class AiKnowledgeBase
{
    public const string RelativePath = "Docs/felhasznaloi-kezikonyv.md";

    private readonly string _root;
    private readonly Lazy<string> _manual;

    public AiKnowledgeBase(IHostEnvironment env)
    {
        _root = env.ContentRootPath;
        _manual = new Lazy<string>(Load, LazyThreadSafetyMode.ExecutionAndPublication);
    }

    /// <summary>A kézikönyv teljes szövege — hiányzó fájlnál üres (a súgó ilyenkor is működik).</summary>
    public string Manual => _manual.Value;

    private string Load()
    {
        var path = Path.Combine(_root, RelativePath.Replace('/', Path.DirectorySeparatorChar));
        return File.Exists(path) ? File.ReadAllText(path) : "";
    }
}
