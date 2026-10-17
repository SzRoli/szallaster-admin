using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using foglalas.Models;

namespace foglalas.Services;

/// <summary>
/// EGYETLEN renderelő: a partner közös design-jából (SiteContent: téma, fejléc-menü,
/// lábléc) és az adott oldal saját szekcióiból (PageContent) épít HTML-t.
/// Ezt hívja a publikus oldal (output cache-sel) ÉS a szerkesztő élő preview-ja is,
/// így a kettő soha nem csúszik el egymástól.
///
/// FONTOS – reszponzivitás: a méretezés/elrendezés NEM inline style-ban van, hanem a
/// <see cref="PageChromeCss"/> stíluslapban, osztályokra (fg-*) kötve — inline stílusban
/// ugyanis nem lehet @media query, és az inline mindent felülír. A színek/betűk a téma
/// CSS-változóiból jönnek (<see cref="ThemeCssVars"/>), így ugyanaz a stíluslap érvényes a
/// generált oldalon és a foglalási felületen (lásd _PublicLayout.cshtml) is.
/// </summary>
public class PageHtmlBuilder
{
    private static readonly HtmlEncoder Enc = HtmlEncoder.Default;

    // A minta PALETTES-e (téma → konkrét színek).
    private static readonly Dictionary<string, string[]> Palettes = new()
    {
        // primary, accent, heading, text, bg, bgAlt
        ["forest"]     = new[] { "#40573f", "#a17c46", "#4a3b30", "#6f5f49", "#ffffff", "#f7f4ee" },
        ["lavender"]   = new[] { "#5f5773", "#b98fae", "#40384a", "#6a6076", "#ffffff", "#f6f3f8" },
        ["terracotta"] = new[] { "#9a5238", "#cf9a5b", "#4a3128", "#78584a", "#fffdfb", "#faf2ea" },
        ["slate"]      = new[] { "#3c4a54", "#7fa0a6", "#2f3940", "#5c6870", "#ffffff", "#f2f5f6" },
    };

    /// <summary>Teljes, önálló HTML dokumentum (iframe preview + publikus oldal).</summary>
    /// <param name="editMode">Ha true: szerkesztő-mód (kattintás egy szekcióra → jelzés a szülő
    /// szerkesztőnek, hover körvonal). A publikus oldalnál false.</param>
    public string BuildDocument(SiteContent site, PageContent page, bool includeAnimations = true, bool editMode = false)
    {
        var body = BuildBody(site, page, includeAnimations);
        var sb = new StringBuilder();
        sb.Append("<!DOCTYPE html><html lang=\"hu\"><head><meta charset=\"utf-8\">");
        sb.Append("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">");
        sb.Append("<link rel=\"preconnect\" href=\"https://fonts.googleapis.com\">");
        sb.Append("<link rel=\"preconnect\" href=\"https://fonts.gstatic.com\" crossorigin>");
        sb.Append("<link href=\"https://fonts.googleapis.com/css2?family=Cormorant+Garamond:wght@400;500;600;700&family=Playfair+Display:wght@400;500;600;700&family=EB+Garamond:wght@400;500;600&family=Marcellus&family=Jost:wght@300;400;500&family=Poppins:wght@300;400;500&family=Mulish:wght@300;400;500&display=swap\" rel=\"stylesheet\">");
        sb.Append("<style>");
        sb.Append(BaseCss);
        // FONTOS: az elrejtő szabály CSAK akkor mehet ki, ha az animációs script is kimegy —
        // az teszi vissza láthatóra az elemeket. Enélkül (Téma → Animációk kikapcsolva) az egész
        // oldal láthatatlan maradna, hiszen a data-anim jelöléseket a szekciók így is megkapják.
        if (includeAnimations) sb.Append("[data-anim]{opacity:0}[data-anim].in{opacity:1}");
        sb.Append(ThemeCssVars(site));
        sb.Append(PageChromeCss);
        sb.Append("</style></head><body>");
        sb.Append(body);
        if (includeAnimations) sb.Append(AnimationScript());
        if (editMode) sb.Append(EditModeScript());
        sb.Append("</body></html>");
        return sb.ToString();
    }

    /// <summary>Csak az oldal törzse (a szerkesztőben beágyazva is használható).</summary>
    public string BuildBody(SiteContent site, PageContent page, bool includeAnimations = true)
    {
        var t = ResolveTheme(site.Theme);
        var sb = new StringBuilder();

        sb.Append("<div class=\"fg-page\">");

        sb.Append(BuildHeader(site, t));

        sb.Append("<main>");
        foreach (var s in page.Sections.Where(s => s.Visible))
            sb.Append(BuildSection(s, t));
        sb.Append("</main>");

        if (site.Footer.Visible)
            sb.Append(BuildFooter(site, t));

        sb.Append("</div>");
        return sb.ToString();
    }

    // ---------- Publikus (foglalási) oldalak témázása ----------
    // A foglalási felület a partner közös design-beállításának (Site) fejlécét/láblécét
    // és témáját örökli, így a vendég ugyanazt a menüt látja és tud navigálni az oldalak között.

    /// <summary>A partner fejléce (márka + menü) önállóan renderelve.</summary>
    public string RenderHeader(SiteContent site) => BuildHeader(site, ResolveTheme(site.Theme));

    /// <summary>A partner lábléce önállóan renderelve.</summary>
    public string RenderFooter(SiteContent site) => BuildFooter(site, ResolveTheme(site.Theme));

    /// <summary>CSS-változók a partner témájából — a public.css ezekre épít.</summary>
    public string ThemeCssVars(SiteContent site)
    {
        var t = ResolveTheme(site.Theme);
        return $":root{{--pub-primary:{t.Primary};--pub-accent:{t.Accent};--pub-heading:{t.Heading};" +
               $"--pub-text:{t.Text};--pub-bg:{t.Bg};--pub-bg-alt:{t.BgAlt};" +
               $"--pub-head-font:'{Css(t.HeadFont)}',serif;--pub-body-font:'{Css(t.BodyFont)}',sans-serif;" +
               $"--pub-radius:{t.Radius};}}";
    }

    /// <summary>
    /// A szállásoldal saját CSS-változói. Csak azt írjuk ki, amit a partner ténylegesen
    /// beállított — a többinél a property.css beépített alapértéke marad érvényben
    /// (var(--pp-x-cfg, alapérték) alakban), így a régi, még nem konfigurált partnereknél
    /// semmi nem változik.
    /// </summary>
    public string PropertyPageCssVars(SiteContent site)
    {
        var t = ResolveTheme(site.Theme);
        var pp = site.PropertyPage;
        var sb = new StringBuilder(":root{");

        void Var(string name, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value)) sb.Append($"--pp-{name}-cfg:{Css(value!)};");
        }

        Var("surface", pp.SurfaceColor);
        Var("ok", pp.SuccessColor);
        Var("warn", pp.WarningColor);
        Var("summary-bg", pp.SummaryBgColor ?? t.Primary);
        Var("summary-fg", pp.SummaryTextColor);
        Var("button", pp.ButtonColor ?? t.Accent);
        Var("button-fg", pp.ButtonTextColor);
        Var("title", pp.TitleColor ?? t.Heading);
        Var("link", pp.LinkColor ?? t.Accent);
        Var("room-name", pp.RoomNameColor ?? t.Heading);
        Var("price", pp.PriceColor ?? t.Primary);
        Var("select-btn", pp.SelectRoomButtonColor ?? t.Primary);
        Var("select-btn-fg", pp.SelectRoomButtonTextColor);
        Var("modal-bg", pp.FinalizeModalBgColor);
        Var("modal-fg", pp.FinalizeModalTextColor ?? t.Text);
        Var("facts-bg", pp.QuickFactsBgColor);
        Var("facts-fg", pp.QuickFactsTextColor);
        sb.Append($"--pp-gallery-row-cfg:{Math.Clamp(pp.GalleryRowHeight, 90, 420)}px;");
        sb.Append('}');
        return sb.ToString();
    }

    // ---------- Stíluslap ----------

    /// <summary>Alap-reset — csak a builder saját, önálló dokumentumába kerül.</summary>
    private const string BaseCss =
        "*{box-sizing:border-box}html{-webkit-text-size-adjust:100%}html,body{margin:0}" +
        "a{text-decoration:none}img,video{max-width:100%}" +
        "@keyframes kenburns{from{transform:scale(1)}to{transform:scale(1.12)}}";

    /// <summary>
    /// A partner-oldal teljes elrendezése (fg-* osztályok) — EZ AZ EGYETLEN hely, ahol méret,
    /// térköz és töréspont van. A generált dokumentum beágyazva kapja meg, a foglalási felület
    /// pedig a _PublicLayout.cshtml-ből (mert az a fejlécet/láblécet beágyazva jeleníti meg).
    /// Töréspontok: 860px (kép+szöveg egy oszlopba), 820px (fejléc → hamburger), 600px (telefon).
    /// </summary>
    public const string PageChromeCss = """
        .fg-page{font-family:var(--pub-body-font);color:var(--pub-text);background:var(--pub-bg);min-height:100vh;overflow-x:hidden}
        .fg-c{max-width:1180px;margin:0 auto;padding:0 32px}
        .fg-c.fg-narrow{max-width:820px}
        .fg-sec{padding:60px 0;background:var(--pub-bg)}
        .fg-h2{font-family:var(--pub-head-font);color:var(--pub-heading);font-weight:600;margin:0 0 24px}
        .fg-body{font-weight:300;font-size:clamp(15.5px,4vw,17px);line-height:1.8;color:var(--pub-text);overflow-wrap:break-word}
        .fg-body img{max-width:100%;height:auto}
        .fg-body table{display:block;width:max-content;max-width:100%;overflow-x:auto}
        .fg-body iframe,.fg-body video{max-width:100%}

        /* Fejléc */
        .fg-hd{position:sticky;top:0;z-index:50;background:var(--pub-primary);color:#fff;box-shadow:0 1px 0 rgba(0,0,0,.08)}
        .fg-hd-in{max-width:1240px;margin:0 auto;padding:14px 32px;display:flex;align-items:center;gap:28px;flex-wrap:wrap}
        .fg-brand{line-height:1;margin-right:8px}
        .fg-brand b{display:block;font-family:var(--pub-head-font);font-size:20px;font-weight:600;letter-spacing:.14em}
        .fg-brand i{display:block;font-style:normal;font-size:12px;font-weight:300;letter-spacing:.24em;opacity:.85;text-transform:lowercase}
        .fg-nav{display:flex;align-items:center;gap:26px;flex-wrap:wrap;flex:1}
        .fg-nav a{color:#fff;font-size:15px;letter-spacing:.02em}
        .fg-nav .fg-cta{margin-left:auto;font-weight:500;letter-spacing:.14em}
        .fg-menu-cb{position:absolute;opacity:0;width:0;height:0;pointer-events:none}
        .fg-burger{display:none;flex-direction:column;align-items:center;justify-content:center;gap:5px;width:44px;height:44px;margin:0 0 0 auto;cursor:pointer}
        .fg-burger span{display:block;width:24px;height:2px;background:#fff;border-radius:2px}

        /* Hero */
        .fg-hero{position:relative;min-height:620px;display:flex;align-items:center;justify-content:center;overflow:hidden}
        .fg-hero-bg{position:absolute;inset:0;background-color:var(--pub-bg-alt);background-size:cover;background-position:center}
        .fg-hero-ov{position:absolute;inset:0;background:linear-gradient(rgba(25,35,25,.32),rgba(25,35,25,.42))}
        .fg-hero-in{position:relative;text-align:center;color:#fff;padding:80px 24px;max-width:920px}
        .fg-hero h1{font-family:var(--pub-head-font);font-weight:600;font-size:clamp(30px,7vw,76px);line-height:1.05;margin:0 0 22px;text-shadow:0 2px 22px rgba(0,0,0,.35)}
        .fg-hero p{font-weight:300;font-size:clamp(15px,4vw,22px);line-height:1.6;margin:0 auto 40px;max-width:620px;text-shadow:0 1px 12px rgba(0,0,0,.35)}
        .fg-hero-btns{display:flex;gap:20px;justify-content:center;flex-wrap:wrap}
        .fg-btn{display:inline-block;background:var(--pub-primary);color:#fff;font-size:15px;font-weight:500;letter-spacing:.14em;padding:18px 40px;border-radius:var(--pub-radius);box-shadow:0 8px 28px rgba(0,0,0,.28);text-align:center}

        /* Szöveg */
        .fg-rt-h{font-size:clamp(26px,5.4vw,46px)}

        /* Kép + szöveg */
        .fg-it{display:grid;grid-template-columns:1fr 1fr;gap:48px;align-items:center}
        .fg-it-h{font-size:clamp(24px,5vw,40px);margin:0 0 20px}
        .fg-it-img{height:360px;overflow:hidden;border-radius:var(--pub-radius)}
        .fg-it-img img{display:block;width:100%;height:100%;object-fit:cover}
        .fg-it-ph{height:360px;background:var(--pub-bg-alt);border-radius:var(--pub-radius);display:flex;align-items:center;justify-content:center;color:var(--pub-accent)}

        /* Galéria */
        .fg-gal-sec{padding:72px 0}
        .fg-gal-h{text-align:center;font-size:clamp(27px,5.6vw,50px);margin:0 0 18px}
        .fg-gal-intro{text-align:center;max-width:680px;margin:0 auto 40px;font-weight:300;font-size:clamp(15px,3.6vw,16px);line-height:1.75;color:var(--pub-accent)}
        .fg-gal{display:grid;grid-template-columns:repeat(auto-fill,minmax(min(260px,100%),1fr));gap:18px}
        .fg-gal-item{position:relative;height:280px;overflow:hidden;border-radius:var(--pub-radius);background:var(--pub-bg-alt)}
        .fg-gal-item img{display:block;width:100%;height:100%;object-fit:cover}
        .fg-gal-cap{position:absolute;right:10px;bottom:10px;max-width:calc(100% - 20px);background:rgba(0,0,0,.58);color:#fff;font-size:13px;line-height:1.35;padding:5px 11px;border-radius:calc(var(--pub-radius) / 2 + 4px);pointer-events:none;overflow-wrap:anywhere}
        .fg-gal-group + .fg-gal-group,.fg-gal + .fg-gal-group{margin-top:48px}
        .fg-gal-group-h{font-size:clamp(21px,4.4vw,32px);margin:0 0 18px}

        /* Kiemelt sáv */
        .fg-band{background:var(--pub-primary);color:#fff;padding:70px 32px;text-align:center}
        .fg-band p{font-family:var(--pub-head-font);font-weight:500;font-size:clamp(22px,5vw,40px);line-height:1.3;margin:0 auto 30px;max-width:920px}
        .fg-band-cta{display:inline-block;background:#fff;color:var(--pub-primary);font-size:15px;font-weight:500;letter-spacing:.14em;padding:15px 40px;border-radius:var(--pub-radius)}

        /* Lábléc */
        .fg-ft{background:var(--pub-primary);color:#fff;padding:48px 32px}
        .fg-ft-in{max-width:1180px;margin:0 auto;display:flex;flex-wrap:wrap;gap:24px;align-items:center;justify-content:space-between}
        .fg-ft-brand{font-family:var(--pub-head-font);font-size:22px;font-weight:600;letter-spacing:.14em}
        .fg-ft-nav{display:flex;gap:22px;flex-wrap:wrap}
        .fg-ft-nav a{color:#fff;opacity:.85;font-size:14px}
        .fg-ft-copy{font-size:13px;opacity:.7}

        /* --- Tablet: a kép+szöveg egy oszlopba, a kép elöl --- */
        @media (max-width:860px){
          .fg-it{grid-template-columns:1fr;gap:28px}
          .fg-it-media{order:-1}
          .fg-it-img{height:auto}
          .fg-it-img img{height:auto;aspect-ratio:4/3}
          .fg-it-ph{height:auto;aspect-ratio:4/3}
        }

        /* --- Fejléc: hamburger menü (JS nélkül, checkbox-fogással) --- */
        @media (max-width:820px){
          .fg-hd-in{padding:10px 16px;gap:12px}
          .fg-brand b{font-size:17px}
          .fg-brand i{font-size:10px;letter-spacing:.18em}
          .fg-burger{display:flex}
          .fg-nav{display:none;order:3;flex-basis:100%;flex-direction:column;align-items:stretch;gap:0}
          .fg-menu-cb:checked ~ .fg-nav{display:flex}
          .fg-nav a{display:flex;align-items:center;min-height:44px;font-size:16px;border-top:1px solid rgba(255,255,255,.18)}
          .fg-nav .fg-cta{margin-left:0}
        }

        /* --- Telefon --- */
        @media (max-width:600px){
          .fg-c{padding:0 18px}
          .fg-sec{padding:44px 0}
          .fg-gal-sec{padding:48px 0}
          .fg-hero{min-height:min(620px,72vh);min-height:min(620px,72svh)}
          .fg-hero-in{padding:56px 18px}
          .fg-hero p{margin-bottom:28px}
          .fg-hero-btns{gap:12px}
          .fg-hero-btns .fg-btn{width:min(100%,320px);padding:15px 24px;letter-spacing:.1em}
          .fg-gal{gap:12px}
          .fg-gal-item{height:auto;min-height:150px}
          .fg-gal-item img{height:auto;aspect-ratio:4/3}
          .fg-gal-cap{font-size:12px;right:8px;bottom:8px}
          .fg-gal + .fg-gal-group,.fg-gal-group + .fg-gal-group{margin-top:32px}
          .fg-band{padding:48px 18px}
          .fg-ft{padding:36px 18px}
          .fg-ft-in{flex-direction:column;text-align:center;gap:16px}
          .fg-ft-nav{justify-content:center}
        }
        """;

    // ---------- Fejléc / menü ----------

    private string BuildHeader(SiteContent c, Theme t)
    {
        var sb = new StringBuilder();
        sb.Append("<header class=\"fg-hd\"><div class=\"fg-hd-in\">");

        sb.Append($"<div class=\"fg-brand\"><b>{H(c.Brand.Name)}</b>");
        if (!string.IsNullOrWhiteSpace(c.Brand.Sub))
            sb.Append($"<i>{H(c.Brand.Sub)}</i>");
        sb.Append("</div>");

        // Mobil menü: checkbox + label. A fejléc a foglalási oldalakon is megjelenik, ahol a
        // builder scriptjei NEM futnak — ezért a nyitás/zárás tisztán CSS-ből működik.
        sb.Append("<input type=\"checkbox\" id=\"fg-menu\" class=\"fg-menu-cb\">");
        sb.Append("<label for=\"fg-menu\" class=\"fg-burger\" aria-label=\"Menü\"><span></span><span></span><span></span></label>");

        sb.Append("<nav class=\"fg-nav\">");
        foreach (var m in c.Menu)
            sb.Append($"<a href=\"{H(Url(m.Href))}\">{H(m.Label)}</a>");
        if (!string.IsNullOrWhiteSpace(c.CtaLabel))
            sb.Append($"<a class=\"fg-cta\" href=\"{H(Url(c.CtaHref))}\">{H(c.CtaLabel)}</a>");
        sb.Append("</nav>");

        sb.Append("</div></header>");
        return sb.ToString();
    }

    // ---------- Szekciók (widgetek) ----------

    private string BuildSection(Section s, Theme t)
    {
        var d = new Data(s.Data);
        var inner = s.Type switch
        {
            "hero"      => BuildHero(s, d, t),
            "richText"  => BuildRichText(s, d, t),
            "imageText" => BuildImageText(s, d, t),
            "gallery"   => BuildGallery(s, d, t),
            "band"      => BuildBand(s, d, t),
            _           => BuildRichText(s, d, t),
        };
        // data-sec: a szerkesztő ez alapján tud a preview-ból a megfelelő szekcióra ugrani.
        return $"<div data-sec=\"{H(s.Id)}\">{inner}</div>";
    }

    private string BuildHero(Section s, Data d, Theme t)
    {
        var img = d.Str("imageUrl");
        // Az egyetlen tartalomfüggő inline stílus az egész oldalon: a hero háttérképe.
        var bg = string.IsNullOrEmpty(img) ? "" : $" style=\"background-image:url('{Css(Url(img))}')\"";
        var sb = new StringBuilder();
        sb.Append("<section class=\"fg-hero\">");
        sb.Append($"<div class=\"fg-hero-bg\" data-kenburns{bg}></div>");
        sb.Append("<div class=\"fg-hero-ov\"></div>");
        sb.Append("<div class=\"fg-hero-in\">");
        sb.Append($"<h1 {Anim(s)}>{H(d.Str("title"))}</h1>");
        if (!string.IsNullOrWhiteSpace(d.Str("subtitle")))
            sb.Append($"<p {Anim(s)}>{H(d.Str("subtitle"))}</p>");
        sb.Append("<div class=\"fg-hero-btns\">");
        foreach (var b in d.List("buttons"))
            sb.Append($"<a class=\"fg-btn\" {Anim(s)} href=\"{H(Url(b.Str("href")))}\">{H(b.Str("label"))}</a>");
        sb.Append("</div></div></section>");
        return sb.ToString();
    }

    private string BuildRichText(Section s, Data d, Theme t)
    {
        var sb = new StringBuilder();
        sb.Append("<section class=\"fg-sec\"><div class=\"fg-c fg-narrow\">");
        if (!string.IsNullOrWhiteSpace(d.Str("heading")))
            sb.Append($"<h2 class=\"fg-h2 fg-rt-h\" {Anim(s)}>{H(d.Str("heading"))}</h2>");
        // A richText tartalom szándékosan HTML (a partner saját HTML-editorából).
        sb.Append($"<div class=\"fg-body\" {Anim(s)}>{d.Raw("html")}</div>");
        sb.Append("</div></section>");
        return sb.ToString();
    }

    private string BuildImageText(Section s, Data d, Theme t)
    {
        var imgRight = d.Str("imageSide") != "left";
        var img = d.Str("imageUrl");
        var imgHtml = string.IsNullOrEmpty(img)
            ? "<div class=\"fg-it-ph\">kép</div>"
            : $"<div class=\"fg-it-img\" data-zoom><img src=\"{H(Url(img))}\" alt=\"\"></div>";
        var textHtml = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(d.Str("heading")))
            textHtml.Append($"<h2 class=\"fg-h2 fg-it-h\">{H(d.Str("heading"))}</h2>");
        textHtml.Append($"<div class=\"fg-body\">{d.Raw("html")}</div>");

        // A kép mindig a fg-it-media oszlopba kerül: mobilon (egy oszlopnál) ez megy előre,
        // asztalon a DOM-sorrend adja a bal/jobb oldalt (imageSide).
        var media = $"<div class=\"fg-it-media\" {Anim(s)}>{imgHtml}</div>";
        var text = $"<div class=\"fg-it-text\" {Anim(s)}>{textHtml}</div>";
        var cols = imgRight ? text + media : media + text;
        return $"<section class=\"fg-sec\"><div class=\"fg-c fg-it\">{cols}</div></section>";
    }

    private string BuildGallery(Section s, Data d, Theme t)
    {
        var sb = new StringBuilder();
        sb.Append("<section class=\"fg-sec fg-gal-sec\"><div class=\"fg-c\">");
        if (!string.IsNullOrWhiteSpace(d.Str("heading")))
            sb.Append($"<h2 class=\"fg-h2 fg-gal-h\" {Anim(s)}>{H(d.Str("heading"))}</h2>");
        if (!string.IsNullOrWhiteSpace(d.Str("intro")))
            sb.Append($"<p class=\"fg-gal-intro\" {Anim(s)}>{H(d.Str("intro"))}</p>");
        // Csoport nélküli képek (régi galériáknál csak ezek vannak), utána a csoportok
        // (pl. „X hotel”, „Y hotel”) a saját címükkel és képeikkel — egy galérián belül.
        var images = d.List("images").ToList();
        var groups = d.List("groups").ToList();
        if (images.Count > 0 || groups.Count == 0)
            AppendGalleryGrid(sb, s, images);
        foreach (var grp in groups)
        {
            sb.Append("<div class=\"fg-gal-group\">");
            if (!string.IsNullOrWhiteSpace(grp.Str("title")))
                sb.Append($"<h3 class=\"fg-h2 fg-gal-group-h\" {Anim(s)}>{H(grp.Str("title"))}</h3>");
            AppendGalleryGrid(sb, s, grp.List("images"));
            sb.Append("</div>");
        }
        sb.Append("</div></section>");
        return sb.ToString();
    }

    /// <summary>Egy képrács; a kép felirata (caption) a kép jobb alsó sarkában jelenik meg.</summary>
    private void AppendGalleryGrid(StringBuilder sb, Section s, IEnumerable<Data> images)
    {
        sb.Append("<div class=\"fg-gal\">");
        foreach (var g in images)
        {
            var url = g.Str("url");
            var caption = g.Str("caption");
            var cap = string.IsNullOrWhiteSpace(caption) ? "" : $"<span class=\"fg-gal-cap\">{H(caption)}</span>";
            // Az <img> marad az első gyerek: a data-zoom hover-effekt a firstElementChild-ot nagyítja.
            if (string.IsNullOrEmpty(url))
                sb.Append($"<div class=\"fg-gal-item\" {Anim(s)}>{cap}</div>");
            else
                sb.Append($"<div class=\"fg-gal-item\" {Anim(s)} data-zoom><img src=\"{H(Url(url))}\" alt=\"{H(caption)}\">{cap}</div>");
        }
        sb.Append("</div>");
    }

    private string BuildBand(Section s, Data d, Theme t)
    {
        var sb = new StringBuilder();
        sb.Append("<section class=\"fg-band\">");
        sb.Append($"<p {Anim(s, "scale")}>{H(d.Str("text"))}</p>");
        if (!string.IsNullOrWhiteSpace(d.Str("ctaLabel")))
            sb.Append($"<a class=\"fg-band-cta\" {Anim(s)} href=\"{H(Url(d.Str("ctaHref")))}\">{H(d.Str("ctaLabel"))}</a>");
        sb.Append("</section>");
        return sb.ToString();
    }

    // ---------- Lábléc ----------

    private string BuildFooter(SiteContent c, Theme t)
    {
        var sb = new StringBuilder();
        sb.Append("<footer class=\"fg-ft\"><div class=\"fg-ft-in\">");
        sb.Append($"<div class=\"fg-ft-brand\">{H(c.Brand.Name)}</div>");
        if (c.Footer.ShowMenu)
        {
            sb.Append("<nav class=\"fg-ft-nav\">");
            foreach (var m in c.Menu)
                sb.Append($"<a href=\"{H(Url(m.Href))}\">{H(m.Label)}</a>");
            sb.Append("</nav>");
        }
        var copy = string.IsNullOrWhiteSpace(c.Footer.Copyright) ? $"© {DateTime.Now.Year} {c.Brand.Name}" : c.Footer.Copyright!;
        sb.Append($"<div class=\"fg-ft-copy\">{H(copy)}</div>");
        sb.Append("</div></footer>");
        return sb.ToString();
    }

    // ---------- Segédek ----------

    private static string AnimationScript() => """
        <script>
        (function(){
          var io=new IntersectionObserver(function(es){es.forEach(function(e){if(e.isIntersecting){e.target.classList.add('in');e.target.style.transition='opacity .8s cubic-bezier(.2,.7,.2,1),transform .8s cubic-bezier(.2,.7,.2,1)';e.target.style.transform='none';io.unobserve(e.target);}})},{threshold:.14});
          var hidden={up:'translateY(30px)',scale:'scale(.94)',left:'translateX(-32px)',right:'translateX(32px)'};
          document.querySelectorAll('[data-anim]').forEach(function(el){el.style.transform=hidden[el.getAttribute('data-anim')]||hidden.up;io.observe(el);});
          document.querySelectorAll('[data-kenburns]').forEach(function(el){el.style.animation='kenburns 18s ease-out forwards';});
          document.querySelectorAll('[data-zoom]').forEach(function(el){el.addEventListener('mouseenter',function(){var i=el.firstElementChild;if(i){i.style.transition='transform .6s ease';i.style.transform='scale(1.06)';}});el.addEventListener('mouseleave',function(){var i=el.firstElementChild;if(i)i.style.transform='scale(1)';});});
        })();
        </script>
        """;

    // Szerkesztő-mód: a szekcióra kattintva jelez a szülő szerkesztőnek (ugrás a beállításokhoz),
    // a linkek nem navigálnak (buborék mutatja, hova vinnének), hover-nél körvonal jelzi a szekciót.
    private static string EditModeScript() => """
        <script>
        (function(){
          var last=null;
          document.addEventListener('mouseover',function(e){
            var el=e.target.closest('[data-sec]');
            if(last&&last!==el){last.style.outline='';last=null;}
            if(el){el.style.outline='2px solid #2f6fed';el.style.outlineOffset='-2px';el.style.cursor='pointer';last=el;}
          });
          document.addEventListener('mouseleave',function(){if(last){last.style.outline='';last=null;}});
          var toast=null,toastT=null;
          function showToast(msg,x,y){
            if(!toast){toast=document.createElement('div');
              toast.style.cssText='position:fixed;z-index:9999;background:rgba(20,25,35,.92);color:#fff;font:12px system-ui,sans-serif;padding:7px 12px;border-radius:8px;box-shadow:0 4px 16px rgba(0,0,0,.3);pointer-events:none;max-width:320px;transition:opacity .2s;';
              document.body.appendChild(toast);}
            toast.textContent=msg;
            toast.style.left=Math.min(x,window.innerWidth-330)+'px';
            toast.style.top=Math.min(y+14,window.innerHeight-50)+'px';
            toast.style.opacity='1';
            clearTimeout(toastT);toastT=setTimeout(function(){toast.style.opacity='0';},2600);
          }
          document.addEventListener('click',function(e){
            var a=e.target.closest('a');
            var el=e.target.closest('[data-sec]');
            // Előnézetben SOHA nem navigálunk el — a linket buborék mutatja meg.
            if(a){e.preventDefault();
              var href=a.getAttribute('href')||'';
              if(href&&href!=='#')showToast('🔗 Az élő oldalon ide visz: '+href+' — próbáld ki az „Élő oldal” gombbal!',e.clientX,e.clientY);
            }
            if(el){e.preventDefault();e.stopPropagation();
              try{parent.postMessage({type:'foglalas-select',secId:el.getAttribute('data-sec')},'*');}catch(_){}}
            else if(a){e.stopPropagation();}
          },true);
        })();
        </script>
        """;

    private static string Anim(Section s, string? fallback = null)
    {
        var kind = string.IsNullOrWhiteSpace(s.Anim) ? (fallback ?? "up") : s.Anim!;
        return kind == "none" ? "" : $"data-anim=\"{Enc.Encode(kind)}\"";
    }

    private static string H(string? s) => Enc.Encode(s ?? string.Empty);

    /// <summary>
    /// Link/kép URL normalizálása: ha a partner teljes címet ír be (www. vagy http(s)://,
    /// vagy domain-szerű "valami.hu/..."), akkor abszolút URL-ként kezeljük — így NEM az
    /// aktuális oldal utolsó "/" jele után kerül be relatívként. A horgony (#), a gyökér-relatív
    /// (/), a mailto:/tel: és az üres érték változatlan marad.
    /// </summary>
    private static string Url(string? raw)
    {
        var s = (raw ?? string.Empty).Trim();
        if (s.Length == 0) return string.Empty;
        var l = s.ToLowerInvariant();
        if (l.StartsWith("http://") || l.StartsWith("https://") || l.StartsWith("//")
            || l.StartsWith("mailto:") || l.StartsWith("tel:")
            || s.StartsWith("#") || s.StartsWith("/"))
            return s;
        if (l.StartsWith("www.")) return "https://" + s;
        // Domain-szerű (tartalmaz pontot, nincs benne szóköz) → külső, https-sel kiegészítve.
        if (s.Contains('.') && !s.Contains(' ')) return "https://" + s;
        return s;
    }

    // CSS érték kontextusba (url, font név) — idézőjel/zárójel kitörés ellen.
    private static string Css(string? s) => (s ?? string.Empty).Replace("'", "").Replace("\"", "").Replace(";", "").Replace(")", "").Replace("<", "");

    /// <summary>A téma tényleges színei (paletta + egyedi felülírások) — ugyanaz, amit a
    /// partner oldala használ. Az AI-os email-sablon tervező is ezt kapja meg.</summary>
    public static ThemeColors ResolveColors(ThemeSettings ts)
    {
        var pal = Palettes.TryGetValue(ts.Palette ?? "forest", out var p) ? p : Palettes["forest"];
        return new ThemeColors(
            Primary: Empty(ts.PrimaryColor) ? pal[0] : ts.PrimaryColor!,
            Accent:  Empty(ts.AccentColor)  ? pal[1] : ts.AccentColor!,
            Heading: Empty(ts.HeadingColor) ? pal[2] : ts.HeadingColor!,
            Text:    Empty(ts.TextColor)    ? pal[3] : ts.TextColor!,
            Bg:      Empty(ts.BgColor)      ? pal[4] : ts.BgColor!,
            BgAlt:   pal[5]);
    }

    public sealed record ThemeColors(string Primary, string Accent, string Heading, string Text, string Bg, string BgAlt);

    private Theme ResolveTheme(ThemeSettings ts)
    {
        var c = ResolveColors(ts);
        return new Theme
        {
            Primary  = c.Primary,
            Accent   = c.Accent,
            Heading  = c.Heading,
            Text     = c.Text,
            Bg       = c.Bg,
            BgAlt    = c.BgAlt,
            HeadFont = string.IsNullOrWhiteSpace(ts.HeadingFont) ? "Cormorant Garamond" : ts.HeadingFont,
            BodyFont = string.IsNullOrWhiteSpace(ts.BodyFont) ? "Jost" : ts.BodyFont,
            Radius   = Math.Clamp(ts.CornerRadius, 0, 40) + "px",
        };
    }

    private static bool Empty(string? s) => string.IsNullOrWhiteSpace(s);

    private sealed class Theme
    {
        public string Primary = "", Accent = "", Heading = "", Text = "", Bg = "", BgAlt = "", HeadFont = "", BodyFont = "", Radius = "0px";
    }

    /// <summary>Kényelmi wrapper a Section.Data JsonElement olvasásához.</summary>
    private readonly struct Data
    {
        private readonly JsonElement _el;
        private readonly bool _has;
        public Data(JsonElement? el) { _has = el.HasValue && el.Value.ValueKind == JsonValueKind.Object; _el = _has ? el!.Value : default; }
        private Data(JsonElement el) { _el = el; _has = el.ValueKind == JsonValueKind.Object; }

        public string Str(string key)
        {
            if (_has && _el.TryGetProperty(key, out var v))
                return v.ValueKind == JsonValueKind.String ? (v.GetString() ?? "") : v.ToString();
            return "";
        }

        public string Raw(string key) => Str(key); // HTML tartalom (nem escape-eljük)

        public IEnumerable<Data> List(string key)
        {
            if (_has && _el.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Array)
                foreach (var item in v.EnumerateArray())
                    yield return new Data(item);
        }
    }
}
