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
        sb.Append("<style>*{box-sizing:border-box}html,body{margin:0}a{text-decoration:none}");
        sb.Append("@keyframes kenburns{from{transform:scale(1)}to{transform:scale(1.12)}}");
        sb.Append("[data-anim]{opacity:0}[data-anim].in{opacity:1}</style></head><body>");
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

        sb.Append($"<div style=\"font-family:{Css(t.BodyFont)},sans-serif;color:{t.Text};background:{t.Bg};min-height:100vh;overflow-x:hidden;\">");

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
        sb.Append($"--pp-gallery-row-cfg:{Math.Clamp(pp.GalleryRowHeight, 90, 420)}px;");
        sb.Append('}');
        return sb.ToString();
    }

    // ---------- Fejléc / menü ----------

    private string BuildHeader(SiteContent c, Theme t)
    {
        var sb = new StringBuilder();
        sb.Append($"<header style=\"position:sticky;top:0;z-index:50;background:{t.Primary};color:#fff;box-shadow:0 1px 0 rgba(0,0,0,.08);\">");
        sb.Append("<div style=\"max-width:1240px;margin:0 auto;padding:14px 32px;display:flex;align-items:center;gap:28px;flex-wrap:wrap;\">");

        sb.Append($"<div style=\"line-height:1;margin-right:8px;\"><div style=\"font-family:{Css(t.HeadFont)},serif;font-size:20px;font-weight:600;letter-spacing:.14em;\">{H(c.Brand.Name)}</div>");
        if (!string.IsNullOrWhiteSpace(c.Brand.Sub))
            sb.Append($"<div style=\"font-size:12px;font-weight:300;letter-spacing:.24em;opacity:.85;text-transform:lowercase;\">{H(c.Brand.Sub)}</div>");
        sb.Append("</div>");

        sb.Append("<nav style=\"display:flex;align-items:center;gap:26px;flex-wrap:wrap;flex:1;\">");
        foreach (var m in c.Menu)
            sb.Append($"<a href=\"{H(Url(m.Href))}\" style=\"color:#fff;font-size:15px;letter-spacing:.02em;\">{H(m.Label)}</a>");
        sb.Append("</nav>");

        if (!string.IsNullOrWhiteSpace(c.CtaLabel))
            sb.Append($"<a href=\"{H(Url(c.CtaHref))}\" style=\"color:#fff;font-size:15px;font-weight:500;letter-spacing:.14em;\">{H(c.CtaLabel)}</a>");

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
        var bg = string.IsNullOrEmpty(img)
            ? $"background:{t.BgAlt};"
            : $"background-image:url('{Css(Url(img))}');background-size:cover;background-position:center;";
        var sb = new StringBuilder();
        sb.Append("<section style=\"position:relative;min-height:620px;display:flex;align-items:center;justify-content:center;overflow:hidden;\">");
        sb.Append($"<div data-kenburns style=\"position:absolute;inset:0;{bg}\"></div>");
        sb.Append("<div style=\"position:absolute;inset:0;background:linear-gradient(rgba(25,35,25,.32),rgba(25,35,25,.42));\"></div>");
        sb.Append("<div style=\"position:relative;text-align:center;color:#fff;padding:80px 24px;max-width:920px;\">");
        sb.Append($"<h1 {Anim(s)} style=\"font-family:{Css(t.HeadFont)},serif;font-weight:600;font-size:clamp(42px,6vw,76px);line-height:1.05;margin:0 0 22px;text-shadow:0 2px 22px rgba(0,0,0,.35);\">{H(d.Str("title"))}</h1>");
        if (!string.IsNullOrWhiteSpace(d.Str("subtitle")))
            sb.Append($"<p {Anim(s)} style=\"font-weight:300;font-size:clamp(17px,2vw,22px);line-height:1.6;margin:0 auto 40px;max-width:620px;text-shadow:0 1px 12px rgba(0,0,0,.35);\">{H(d.Str("subtitle"))}</p>");
        sb.Append("<div style=\"display:flex;gap:20px;justify-content:center;flex-wrap:wrap;\">");
        foreach (var b in d.List("buttons"))
            sb.Append($"<a {Anim(s)} href=\"{H(Url(b.Str("href")))}\" style=\"display:inline-block;background:{t.Primary};color:#fff;font-size:15px;font-weight:500;letter-spacing:.14em;padding:18px 40px;border-radius:{t.Radius};box-shadow:0 8px 28px rgba(0,0,0,.28);\">{H(b.Str("label"))}</a>");
        sb.Append("</div></div></section>");
        return sb.ToString();
    }

    private string BuildRichText(Section s, Data d, Theme t)
    {
        var sb = new StringBuilder();
        sb.Append($"<section style=\"padding:60px 0;background:{t.Bg};\"><div style=\"max-width:820px;margin:0 auto;padding:0 32px;\">");
        if (!string.IsNullOrWhiteSpace(d.Str("heading")))
            sb.Append($"<h2 {Anim(s)} style=\"font-family:{Css(t.HeadFont)},serif;color:{t.Heading};font-weight:600;font-size:clamp(32px,4vw,46px);margin:0 0 24px;\">{H(d.Str("heading"))}</h2>");
        // A richText tartalom szándékosan HTML (a partner saját HTML-editorából).
        sb.Append($"<div {Anim(s)} style=\"font-weight:300;font-size:17px;line-height:1.8;color:{t.Text};\">{d.Raw("html")}</div>");
        sb.Append("</div></section>");
        return sb.ToString();
    }

    private string BuildImageText(Section s, Data d, Theme t)
    {
        var imgRight = d.Str("imageSide") != "left";
        var img = d.Str("imageUrl");
        var imgHtml = string.IsNullOrEmpty(img)
            ? $"<div style=\"height:360px;background:{t.BgAlt};border-radius:{t.Radius};display:flex;align-items:center;justify-content:center;color:{t.Accent};\">kép</div>"
            : $"<div data-zoom style=\"height:360px;overflow:hidden;border-radius:{t.Radius};\"><img src=\"{H(Url(img))}\" style=\"width:100%;height:100%;object-fit:cover;\"></div>";
        var textHtml = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(d.Str("heading")))
            textHtml.Append($"<h2 style=\"font-family:{Css(t.HeadFont)},serif;color:{t.Heading};font-weight:600;font-size:clamp(28px,3.4vw,40px);margin:0 0 20px;\">{H(d.Str("heading"))}</h2>");
        textHtml.Append($"<div style=\"font-weight:300;font-size:17px;line-height:1.8;color:{t.Text};\">{d.Raw("html")}</div>");

        var col1 = imgRight ? textHtml.ToString() : imgHtml;
        var col2 = imgRight ? imgHtml : textHtml.ToString();
        return $"<section style=\"padding:60px 0;background:{t.Bg};\"><div style=\"max-width:1180px;margin:0 auto;padding:0 32px;display:grid;grid-template-columns:repeat(auto-fit,minmax(320px,1fr));gap:48px;align-items:center;\"><div {Anim(s)}>{col1}</div><div {Anim(s)}>{col2}</div></div></section>";
    }

    private string BuildGallery(Section s, Data d, Theme t)
    {
        var sb = new StringBuilder();
        sb.Append($"<section style=\"padding:72px 0;background:{t.Bg};\"><div style=\"max-width:1180px;margin:0 auto;padding:0 32px;\">");
        if (!string.IsNullOrWhiteSpace(d.Str("heading")))
            sb.Append($"<h2 {Anim(s)} style=\"text-align:center;font-family:{Css(t.HeadFont)},serif;color:{t.Heading};font-weight:600;font-size:clamp(34px,4.4vw,50px);margin:0 0 18px;\">{H(d.Str("heading"))}</h2>");
        if (!string.IsNullOrWhiteSpace(d.Str("intro")))
            sb.Append($"<p {Anim(s)} style=\"text-align:center;max-width:680px;margin:0 auto 40px;font-weight:300;font-size:16px;line-height:1.75;color:{t.Accent};\">{H(d.Str("intro"))}</p>");
        sb.Append("<div style=\"display:grid;grid-template-columns:repeat(auto-fit,minmax(260px,1fr));gap:18px;\">");
        foreach (var g in d.List("images"))
        {
            var url = g.Str("url");
            if (string.IsNullOrEmpty(url))
                sb.Append($"<div {Anim(s)} style=\"height:280px;background:{t.BgAlt};border-radius:{t.Radius};\"></div>");
            else
                sb.Append($"<div {Anim(s)} data-zoom style=\"height:280px;overflow:hidden;border-radius:{t.Radius};\"><img src=\"{H(Url(url))}\" style=\"width:100%;height:100%;object-fit:cover;\"></div>");
        }
        sb.Append("</div></div></section>");
        return sb.ToString();
    }

    private string BuildBand(Section s, Data d, Theme t)
    {
        var sb = new StringBuilder();
        sb.Append($"<section style=\"background:{t.Primary};color:#fff;padding:70px 32px;text-align:center;\">");
        sb.Append($"<p {Anim(s, "scale")} style=\"font-family:{Css(t.HeadFont)},serif;font-weight:500;font-size:clamp(26px,3.4vw,40px);line-height:1.3;margin:0 auto 30px;max-width:920px;\">{H(d.Str("text"))}</p>");
        if (!string.IsNullOrWhiteSpace(d.Str("ctaLabel")))
            sb.Append($"<a {Anim(s)} href=\"{H(Url(d.Str("ctaHref")))}\" style=\"display:inline-block;background:#fff;color:{t.Primary};font-size:15px;font-weight:500;letter-spacing:.14em;padding:15px 40px;border-radius:{t.Radius};\">{H(d.Str("ctaLabel"))}</a>");
        sb.Append("</section>");
        return sb.ToString();
    }

    // ---------- Lábléc ----------

    private string BuildFooter(SiteContent c, Theme t)
    {
        var sb = new StringBuilder();
        sb.Append($"<footer style=\"background:{t.Primary};color:#fff;padding:48px 32px;\"><div style=\"max-width:1180px;margin:0 auto;display:flex;flex-wrap:wrap;gap:24px;align-items:center;justify-content:space-between;\">");
        sb.Append($"<div style=\"font-family:{Css(t.HeadFont)},serif;font-size:22px;font-weight:600;letter-spacing:.14em;\">{H(c.Brand.Name)}</div>");
        if (c.Footer.ShowMenu)
        {
            sb.Append("<nav style=\"display:flex;gap:22px;flex-wrap:wrap;\">");
            foreach (var m in c.Menu)
                sb.Append($"<a href=\"{H(Url(m.Href))}\" style=\"color:#fff;opacity:.85;font-size:14px;\">{H(m.Label)}</a>");
            sb.Append("</nav>");
        }
        var copy = string.IsNullOrWhiteSpace(c.Footer.Copyright) ? $"© {DateTime.Now.Year} {c.Brand.Name}" : c.Footer.Copyright!;
        sb.Append($"<div style=\"font-size:13px;opacity:.7;\">{H(copy)}</div>");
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

    private Theme ResolveTheme(ThemeSettings ts)
    {
        var pal = Palettes.TryGetValue(ts.Palette ?? "forest", out var p) ? p : Palettes["forest"];
        return new Theme
        {
            Primary  = Empty(ts.PrimaryColor) ? pal[0] : ts.PrimaryColor!,
            Accent   = Empty(ts.AccentColor)  ? pal[1] : ts.AccentColor!,
            Heading  = Empty(ts.HeadingColor) ? pal[2] : ts.HeadingColor!,
            Text     = Empty(ts.TextColor)    ? pal[3] : ts.TextColor!,
            Bg       = Empty(ts.BgColor)      ? pal[4] : ts.BgColor!,
            BgAlt    = pal[5],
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
