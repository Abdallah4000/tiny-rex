using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Plunkiva.Core.EditorTools
{
    /// <summary>
    /// What a game's privacy policy and terms of service must say. Defaults fit a typical Plunkiva mobile game
    /// (AdMob ads with Google's consent form, Google Play purchases, progress saved on the device only, 13+).
    /// Saved as <c>legal-settings.json</c> next to the pages, so the next run starts from the same answers.
    /// </summary>
    [Serializable]
    public sealed class LegalPageSettings
    {
        public string gameName = "";
        public string studioName = StudioInfo.Name;
        public string contactEmail = StudioInfo.ContactEmail;
        [Tooltip("Date shown as \"Last updated\". Empty = today.")]
        public string lastUpdated = "";
        public int minimumAge = 13;
        public bool savesOnDeviceOnly = true;

        public bool showsAds = true;
        public string adNetwork = "Google AdMob";
        public string adPolicyUrl = "https://policies.google.com/technologies/partner-sites";
        public bool asksAdConsent = true;
        public string consentMenuPath = "Settings → Privacy choices (ads)";
        public bool noAdsPurchase = true;

        public bool inAppPurchases = true;
        public string store = "Google Play";
        public bool restorePurchases = true;
        public string restoreMenuPath = "Settings → Restore purchases";
        [Tooltip("What players can earn or buy, e.g. \"coins, gems and boosts\".")]
        public string virtualItems = "coins, gems and boosts";

        [Tooltip("Other services, one per line: Name | what it does | privacy link")]
        public string otherServices = "";

        public string privacyUrl = "";
        public string termsUrl = "";
        public string accentColor = "#4FA53A";
    }

    /// <summary>
    /// Writes a game's legal pages as two hostable folders, each with one <c>index.html</c>:
    /// <c>&lt;folder&gt;/privacy-policy/index.html</c> and <c>&lt;folder&gt;/terms-of-service/index.html</c>
    /// (upload each folder as its own Cloudflare Pages project, or any static host). Plain HTML, no scripts,
    /// phone friendly, light and dark. Window: Tools → Plunkiva → Legal Pages.
    /// </summary>
    public static class LegalPages
    {
        public const string PrivacyFolder = "privacy-policy";
        public const string TermsFolder = "terms-of-service";
        public const string SettingsFile = "legal-settings.json";

        /// <summary>Short web name from the game name: "Tiny Rex: Dino Town" → "tiny-rex".</summary>
        public static string Slug(string gameName)
        {
            string s = (gameName ?? "").Split(':')[0].Trim().ToLowerInvariant();
            var sb = new StringBuilder();
            foreach (char c in s)
            {
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')) sb.Append(c);
                else if (sb.Length > 0 && sb[sb.Length - 1] != '-') sb.Append('-');
            }
            return sb.ToString().Trim('-');
        }

        /// <summary>Cloudflare Pages addresses for the two pages (projects "&lt;slug&gt;-privacy-policy" and "&lt;slug&gt;-terms").</summary>
        public static void SuggestUrls(LegalPageSettings s)
        {
            string slug = Slug(s.gameName);
            if (slug.Length == 0) return;
            s.privacyUrl = $"https://{slug}-privacy-policy.pages.dev/";
            s.termsUrl = $"https://{slug}-terms.pages.dev/";
        }

        /// <summary>Reads the saved answers from a legal folder, or null when there are none yet.</summary>
        public static LegalPageSettings Load(string folder)
        {
            string path = Path.Combine(folder, SettingsFile);
            if (!File.Exists(path)) return null;
            try { return JsonUtility.FromJson<LegalPageSettings>(File.ReadAllText(path)); }
            catch (Exception e) { Debug.LogWarning($"[LegalPages] Could not read {path}: {e.Message}"); return null; }
        }

        /// <summary>Writes both pages, a hosting note and the answers into <paramref name="folder"/>. Returns the folder's full path.</summary>
        public static string Write(LegalPageSettings s, string folder)
        {
            string root = Path.GetFullPath(folder);
            Directory.CreateDirectory(Path.Combine(root, PrivacyFolder));
            Directory.CreateDirectory(Path.Combine(root, TermsFolder));
            var utf8 = new UTF8Encoding(false);
            File.WriteAllText(Path.Combine(root, PrivacyFolder, "index.html"), PrivacyHtml(s), utf8);
            File.WriteAllText(Path.Combine(root, TermsFolder, "index.html"), TermsHtml(s), utf8);
            File.WriteAllText(Path.Combine(root, "README.md"), HostingNote(s), utf8);
            File.WriteAllText(Path.Combine(root, SettingsFile), JsonUtility.ToJson(s, true), utf8);
            return root;
        }

        // ---------- pages ----------
        private static string E(string text) => WebUtility.HtmlEncode(text ?? "");
        private static string Game(LegalPageSettings s) => string.IsNullOrWhiteSpace(s.gameName) ? "the game" : s.gameName.Trim();
        private static string Date(LegalPageSettings s) =>
            string.IsNullOrWhiteSpace(s.lastUpdated) ? DateTime.Now.ToString("d MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture) : s.lastUpdated.Trim();
        private static string Mail(LegalPageSettings s) => $"<a href=\"mailto:{E(s.contactEmail)}\">{E(s.contactEmail)}</a>";
        private static string Link(string url, string text) => $"<a href=\"{E(url)}\">{E(text)}</a>";
        private static bool IsGooglePlay(LegalPageSettings s) => (s.store ?? "").IndexOf("Google Play", StringComparison.OrdinalIgnoreCase) >= 0;
        private static bool IsGoogleAds(LegalPageSettings s) => (s.adNetwork ?? "").IndexOf("AdMob", StringComparison.OrdinalIgnoreCase) >= 0;

        private struct Service { public string Name, What, Url; }

        private static List<Service> OtherServices(LegalPageSettings s)
        {
            var list = new List<Service>();
            foreach (string raw in (s.otherServices ?? "").Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;
                string[] p = line.Split('|');
                list.Add(new Service { Name = p[0].Trim(), What = p.Length > 1 ? p[1].Trim() : "", Url = p.Length > 2 ? p[2].Trim() : "" });
            }
            return list;
        }

        /// <summary>Numbered sections: "1. Title" + body.</summary>
        private sealed class Doc
        {
            private readonly StringBuilder sb = new StringBuilder();
            private int n;
            public void Section(string title, string body) => sb.Append($"\n<h2>{++n}. {E(title)}</h2>\n{body}\n");
            public override string ToString() => sb.ToString();
        }

        private static string Css(string accent) => $@"<style>
  :root {{ --ink:#4E3A2E; --paper:#FFF8E8; --card:#FFFFFF; --accent:{E(accent)}; --link:#2F6FB5; }}
  @media (prefers-color-scheme: dark) {{
    :root {{ --ink:#F2E6D6; --paper:#231C17; --card:#2E251F; --link:#8CB9EE; }}
  }}
  body {{ margin:0; background:var(--paper); color:var(--ink); font:17px/1.6 system-ui, -apple-system, ""Segoe UI"", Roboto, sans-serif; }}
  main {{ max-width:760px; margin:0 auto; padding:32px 16px 64px; }}
  h1 {{ font-size:30px; margin:0 0 4px; }} h2 {{ font-size:21px; margin:32px 0 8px; color:var(--accent); }}
  .muted {{ opacity:.7; }} a {{ color:var(--link); }} li {{ margin:4px 0; }}
  .nav {{ margin:0 0 20px; font-size:15px; }}
  .brand {{ display:flex; align-items:center; gap:14px; margin-bottom:8px; }} .brand svg {{ width:64px; height:64px; flex:none; }}
  .games {{ list-style:none; padding:0; margin:24px 0; display:grid; gap:14px; }}
  .games li {{ background:var(--card); border-radius:16px; padding:16px 20px; box-shadow:0 2px 10px rgba(78,58,46,.08); margin:0; }}
  .games h2 {{ margin:0 0 6px; font-size:20px; }} .links a {{ margin-right:18px; white-space:nowrap; }}
</style>";

        /// <summary>The studio bird (from the logo), inline so the pages need no image files.</summary>
        private const string BirdSvg = "<svg viewBox=\"-4 -4 108 108\" aria-hidden=\"true\"><g transform=\"rotate(-12 50 50) translate(2 4)\">" +
            "<path d=\"M33 66 C24 74 14 80 3 82 C14 87 27 86 39 79 Z\" fill=\"#161A3A\"/>" +
            "<path d=\"M31 32 L31 60 C31 73 41 81 53 81 C65 81 73 73 73 62 C73 54 69 48 63 46 L37 46 L37 32 Z\" fill=\"#161A3A\"/>" +
            "<path d=\"M46 13 C46 7 51 3 58 4 C54 7 53 10 54 13 Z\" fill=\"#161A3A\"/>" +
            "<circle cx=\"52\" cy=\"32\" r=\"15\" fill=\"#FFFFFF\" stroke=\"#161A3A\" stroke-width=\"12\"/><circle cx=\"56\" cy=\"30\" r=\"4\" fill=\"#161A3A\"/>" +
            "<path d=\"M50 64 C40 48 26 41 6 40 C13 47 18 52 25 56 C17 57 11 60 6 65 C22 72 37 71 50 64 Z\" fill=\"#FF6B4A\"/>" +
            "<path d=\"M68 25 L93 17 L81 32 L93 47 L68 39 Z\" fill=\"#FF6B4A\" stroke=\"#FF6B4A\" stroke-width=\"2\" stroke-linejoin=\"round\"/></g></svg>";

        private static string Head(string title, string description, string accent) => $@"<!doctype html>
<html lang=""en"">
<head>
<meta charset=""utf-8"">
<meta name=""viewport"" content=""width=device-width, initial-scale=1"">
<title>{title}</title>
<meta name=""description"" content=""{description}"">
{Css(accent)}
</head>";

        private static string Accent(LegalPageSettings s) => string.IsNullOrWhiteSpace(s.accentColor) ? "#4FA53A" : s.accentColor.Trim();

        private static string Page(LegalPageSettings s, string kind, string intro, Doc doc, string footer, string nav = "")
        {
            string game = E(Game(s));
            return $@"{Head($"{game} · {kind}", $"{kind} of the game {game} by {E(s.studioName)}.", Accent(s))}
<body><main>
{nav}<h1>{kind}</h1>
<p class=""muted"">{game} · {E(s.studioName)} · Last updated: {E(Date(s))}</p>

{intro}
{doc}{footer}
</main></body>
</html>
";
        }

        /// <summary>Link back to the studio's list of games (pages on the studio legal site sit two folders down).</summary>
        private const string SiteNav = "<p class=\"nav\"><a href=\"../../\">← All Plunkiva Studio games</a></p>\n";

        /// <summary>The privacy page. <paramref name="inSite"/>: on the studio legal site (relative links, back link).</summary>
        public static string PrivacyHtml(LegalPageSettings s, bool inSite = false)
        {
            string game = E(Game(s)), studio = E(s.studioName);
            var shared = new List<string>();
            var d = new Doc();

            d.Section("Information we collect ourselves", s.savesOnDeviceOnly
                ? "<p>We do not ask for your name, e-mail address, contacts, photos, location or any account. The game has no login.\n" +
                  "Your progress and settings are saved <b>only on your device</b>. We don't have a server that receives them.\n" +
                  "Uninstalling the game or clearing its data deletes them.</p>"
                : "<p>We do not ask for your name, e-mail address, contacts, photos or location. Your progress and settings are saved\n" +
                  "on your device, and may also be kept by the services named below, only to run the game and keep your progress safe.</p>");

            if (s.showsAds)
            {
                string net = E(s.adNetwork);
                shared.Add(net);
                var b = new StringBuilder();
                b.Append($"<p>The game shows ads through {net}. To show and measure ads and to prevent fraud, the ad network may collect and process:</p>\n<ul>\n");
                b.Append("  <li>your device's advertising ID (you can reset or delete it in your phone's settings);</li>\n");
                b.Append("  <li>device and app information (model, operating system, language, app version) and your IP address, which gives an approximate location;</li>\n");
                b.Append("  <li>how you interact with ads (views, taps).</li>\n</ul>\n");
                if (s.asksAdConsent)
                    b.Append("<p>In the European Economic Area, the UK and Switzerland, the game asks for your consent before personalised ads are shown." +
                             (string.IsNullOrWhiteSpace(s.consentMenuPath) ? "" : $" You can change your choice at any time in the game under <b>{E(s.consentMenuPath)}</b>.") +
                             " If you don't consent, you may still see non-personalised ads.</p>\n");
                if (!string.IsNullOrWhiteSpace(s.adPolicyUrl))
                    b.Append(IsGoogleAds(s)
                        ? $"<p>Google's use of this data is described in {Link(s.adPolicyUrl, "How Google uses information from sites or apps that use its services")} and the {Link("https://policies.google.com/privacy", "Google Privacy Policy")}.</p>\n"
                        : $"<p>See the {Link(s.adPolicyUrl, net + " privacy policy")}.</p>\n");
                if (s.noAdsPurchase)
                    b.Append("<p>Buying <b>No Ads</b> turns off the full-screen ads. Optional reward videos stay available but are always your choice.</p>\n");
                d.Section($"Advertising ({s.adNetwork})", b.ToString().TrimEnd());
            }

            if (s.inAppPurchases)
            {
                string store = E(s.store);
                shared.Add(store);
                d.Section($"In-app purchases ({s.store})",
                    $"<p>Purchases are handled entirely by {store}. We never see your card or payment details. We only receive\n" +
                    "a confirmation of which item was bought so the game can give it to you" + (s.restorePurchases ? " and restore it later" : "") + ".</p>");
            }

            foreach (Service o in OtherServices(s))
            {
                shared.Add(E(o.Name));
                string what = string.IsNullOrEmpty(o.What) ? "" : $" {E(o.What)}.";
                string link = string.IsNullOrEmpty(o.Url) ? "" : $" See the {Link(o.Url, o.Name + " privacy policy")}.";
                d.Section(o.Name, $"<p>The game uses <b>{E(o.Name)}</b>.{what}{link}</p>");
            }

            shared.Add("Unity");
            d.Section("Game engine",
                "<p>The game is built with Unity. Unity may collect limited technical data (device model, operating system, crash\n" +
                $"information) to keep the engine working. See the {Link("https://unity.com/legal/game-player-and-app-user-privacy-policy", "Unity privacy policy")}.</p>");

            d.Section("Children",
                $"<p>The game is not directed at children under {s.minimumAge}, and we do not knowingly collect personal information from children.\n" +
                "If you believe a child has provided personal information through the game, contact us and we will help remove it.</p>");

            d.Section("Sharing and selling",
                $"<p>We do not sell your personal information. Information is shared only with the services named above ({string.Join(", ", shared)})\n" +
                "for the purposes described here.</p>");

            d.Section("Data retention and your rights",
                "<p>Your save stays on your device until you delete it. Data collected by the services above is kept according to their\n" +
                "policies. Depending on where you live (for example under the GDPR or the CCPA), you may have the right to access, correct or\n" +
                "delete personal data, or to object to its use. For data held by those services, use their tools or account settings.\n" +
                "For anything else, contact us.</p>");

            d.Section("Security", "<p>Communication with the ad and store services uses encrypted connections (HTTPS) provided by those services.</p>");
            d.Section("Changes", "<p>We may update this policy. The date at the top shows the latest version. Big changes will be noted in the game's store listing.</p>");
            d.Section("Contact", $"<p>{studio} · {Mail(s)}</p>");

            string intro = $"<p>This policy explains what information the game <b>{game}</b> (\"the game\") uses, why, and the\nchoices you have. The game is made by <b>{studio}</b> (\"we\", \"us\").</p>";
            string terms = inSite ? $"../{TermsFolder}/" : s.termsUrl;
            string footer = string.IsNullOrWhiteSpace(terms) ? "" : $"<p class=\"muted\">See also our {Link(terms, "Terms of Service")}.</p>";
            return Page(s, "Privacy Policy", intro, d, footer, inSite ? SiteNav : "");
        }

        /// <summary>The terms page. <paramref name="inSite"/>: on the studio legal site (relative links, back link).</summary>
        public static string TermsHtml(LegalPageSettings s, bool inSite = false)
        {
            string privacy = inSite ? $"../{PrivacyFolder}/" : s.privacyUrl;
            string game = E(Game(s)), studio = E(s.studioName), store = E(s.store);
            var d = new Doc();

            d.Section("Your licence to play",
                "<p>We give you a personal, non-exclusive, non-transferable, revocable licence to install and play the game on devices\n" +
                "you own or control, for your own non-commercial entertainment. All rights in the game (code, art, characters, names,\n" +
                $"music and text) belong to {studio}.</p>");

            d.Section("What you may not do",
                "<ul>\n  <li>copy, sell, rent or redistribute the game or its content;</li>\n" +
                "  <li>reverse engineer, modify or hack the game, or use cheats, bots or tools that change how it works;</li>\n" +
                "  <li>use the game in a way that breaks the law or harms other people, the game or its services.</li>\n</ul>");

            string items = string.IsNullOrWhiteSpace(s.virtualItems) ? "virtual items" : $"virtual items ({E(s.virtualItems)})";
            if (s.inAppPurchases)
            {
                string refund = IsGooglePlay(s)
                    ? $"refunds follow the {Link("https://support.google.com/googleplay/answer/2479637", "Google Play refund policy")} and the law where you live."
                    : $"refunds follow {store}'s refund policy and the law where you live.";
                string restore = s.restorePurchases
                    ? $"\nNon-consumable items (such as No Ads) can be restored" + (string.IsNullOrWhiteSpace(s.restoreMenuPath) ? "" : $" with <b>{E(s.restoreMenuPath)}</b>") + $" on the same {store} account."
                    : "";
                d.Section("Virtual items and purchases",
                    $"<p>The game has {items}. Some can be bought with real money through {store}. Virtual items have no real-world value,\n" +
                    "can't be exchanged for money, and are a licence to use them inside the game, not property you own. Purchases are\n" +
                    $"processed by {store} under its terms; {refund}{restore}</p>");
            }
            else
                d.Section("Virtual items",
                    $"<p>The game has {items}. They have no real-world value, can't be exchanged for money, and are a licence to use them\ninside the game, not property you own.</p>");

            if (s.showsAds)
                d.Section("Ads",
                    "<p>The game shows ads, including optional reward videos. Rewards are given only after a video is watched to the end and\n" +
                    "only if an ad is available. Ads are provided by third parties; we are not responsible for their content or the\nproducts they offer.</p>");

            d.Section("Your progress", s.savesOnDeviceOnly
                ? "<p>Progress is saved on your device only. If you uninstall the game, clear its data or lose the device, the progress\ncan't be recovered." +
                  (s.inAppPurchases && s.restorePurchases ? " Purchased non-consumable items can be restored as described above." : "") + "</p>"
                : "<p>We try to keep your progress safe, but we can't guarantee it will never be lost.</p>");

            d.Section("Changes and availability",
                "<p>We may update, change, rebalance or stop the game or any part of it at any time. We try to keep it running, but it is\n" +
                "provided \"as is\", without guarantees that it will be free of errors or always available.</p>");

            d.Section("Limitation of liability",
                $"<p>To the fullest extent the law allows, {studio} is not liable for indirect, incidental or consequential damages,\n" +
                "or for the loss of data or virtual items, arising from your use of the game. Nothing in these terms limits rights you\n" +
                "have as a consumer that can't be limited by law.</p>");

            d.Section("Privacy", string.IsNullOrWhiteSpace(privacy)
                ? "<p>How information is used is explained in our Privacy Policy.</p>"
                : $"<p>How information is used is explained in our {Link(privacy, "Privacy Policy")}.</p>");

            d.Section("Ending these terms", "<p>You can stop at any time by uninstalling the game. We may end your licence if you break these terms.</p>");
            d.Section("Changes to these terms", "<p>We may update these terms. The date at the top shows the latest version. Continuing to play after a change means you accept it.</p>");
            d.Section("Contact", $"<p>{studio} · {Mail(s)}</p>");

            string intro = $"<p>These terms apply when you download or play <b>{game}</b> (\"the game\"), made by <b>{studio}</b>\n(\"we\", \"us\"). By playing, you agree to them. If you don't agree, please don't use the game.</p>";
            return Page(s, "Terms of Service", intro, d, "", inSite ? SiteNav : "");
        }

        // ---------- studio legal site (one repo for every game) ----------
        /// <summary>Folder name of a game on the studio legal site: "Tiny Rex: Dino Town" → "tinyrex".</summary>
        public static string GameId(string gameName) =>
            new string((gameName ?? "").Split(':')[0].ToLowerInvariant().Where(c => (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')).ToArray());

        /// <summary>A page's public address on the site: https://site/tinyrex/privacy-policy/ (empty without a site address).</summary>
        public static string SiteUrl(string siteUrl, string gameId, string pageFolder) =>
            string.IsNullOrWhiteSpace(siteUrl) ? "" : $"{siteUrl.Trim().TrimEnd('/')}/{gameId}/{pageFolder}/";

        /// <summary>The answers saved for a game on the site, or null.</summary>
        public static LegalPageSettings LoadFromSite(string siteFolder, string gameName)
        {
            string id = GameId(gameName);
            return id.Length == 0 ? null : Load(Path.Combine(siteFolder, id));
        }

        /// <summary>
        /// Writes a game into the studio legal site repo: &lt;site&gt;/&lt;gameId&gt;/ with index.html (links to both
        /// pages), privacy-policy/index.html, terms-of-service/index.html and the answers; then rebuilds the site's
        /// index.html (every game in the repo). With <paramref name="siteUrl"/> the settings get the public addresses.
        /// Commit and push the site repo afterwards: Cloudflare Pages publishes it. Returns the game's folder.
        /// </summary>
        public static string WriteToSite(LegalPageSettings s, string siteFolder, string siteUrl)
        {
            string id = GameId(s.gameName);
            if (id.Length == 0) throw new ArgumentException("The game needs a name.");
            if (!string.IsNullOrWhiteSpace(siteUrl))
            {
                s.privacyUrl = SiteUrl(siteUrl, id, PrivacyFolder);
                s.termsUrl = SiteUrl(siteUrl, id, TermsFolder);
            }
            if (string.IsNullOrWhiteSpace(s.lastUpdated)) s.lastUpdated = Date(s); // fixed date: rewrites don't change it
            string dir = Path.Combine(Path.GetFullPath(siteFolder), id);
            Directory.CreateDirectory(Path.Combine(dir, PrivacyFolder));
            Directory.CreateDirectory(Path.Combine(dir, TermsFolder));
            var utf8 = new UTF8Encoding(false);
            File.WriteAllText(Path.Combine(dir, PrivacyFolder, "index.html"), PrivacyHtml(s, true), utf8);
            File.WriteAllText(Path.Combine(dir, TermsFolder, "index.html"), TermsHtml(s, true), utf8);
            File.WriteAllText(Path.Combine(dir, "index.html"), GameHtml(s), utf8);
            File.WriteAllText(Path.Combine(dir, SettingsFile), JsonUtility.ToJson(s, true), utf8);
            WriteSiteIndex(siteFolder);
            return dir;
        }

        /// <summary>Rebuilds the site's front page from every game folder that has saved answers.</summary>
        public static void WriteSiteIndex(string siteFolder)
        {
            string root = Path.GetFullPath(siteFolder);
            var games = new List<(string id, LegalPageSettings s)>();
            foreach (string dir in Directory.GetDirectories(root))
            {
                LegalPageSettings g = Load(dir);
                if (g != null) games.Add((Path.GetFileName(dir), g));
            }
            games.Sort((a, b) => string.Compare(Game(a.s), Game(b.s), StringComparison.OrdinalIgnoreCase));
            var list = new StringBuilder();
            foreach (var (id, g) in games)
                list.Append($"  <li><h2>{E(Game(g))}</h2><p class=\"links\"><a href=\"{id}/{PrivacyFolder}/\">Privacy Policy</a> " +
                            $"<a href=\"{id}/{TermsFolder}/\">Terms of Service</a></p><p class=\"muted\">Last updated: {E(Date(g))}</p></li>\n");
            var studio = new LegalPageSettings();
            string html = $@"{Head($"{E(StudioInfo.Name)} · Privacy & Terms", $"Privacy policies and terms of service of the games by {E(StudioInfo.Name)}.", "#FF6B4A")}
<body><main>
<div class=""brand"">{BirdSvg}<div><h1>{E(StudioInfo.Name)}</h1><p class=""muted"" style=""margin:0"">Privacy policies and terms of service</p></div></div>
<p>Pick a game to read how it handles your information and the rules for playing it.</p>
<ul class=""games"">
{list}</ul>
<p>Questions about any of our games? {Mail(studio)}</p>
</main></body>
</html>
";
            File.WriteAllText(Path.Combine(root, "index.html"), html, new UTF8Encoding(false));
        }

        /// <summary>A game's own small page on the site: both links and the contact.</summary>
        private static string GameHtml(LegalPageSettings s)
        {
            string game = E(Game(s));
            return $@"{Head($"{game} · Privacy & Terms", $"Privacy policy and terms of service of {game} by {E(s.studioName)}.", Accent(s))}
<body><main>
<p class=""nav""><a href=""../"">← All Plunkiva Studio games</a></p>
<h1>{game}</h1>
<p class=""muted"">{E(s.studioName)} · Last updated: {E(Date(s))}</p>
<ul class=""games"">
  <li><h2><a href=""{PrivacyFolder}/"">Privacy Policy</a></h2><p class=""muted"" style=""margin:0"">What information the game uses, why, and your choices.</p></li>
  <li><h2><a href=""{TermsFolder}/"">Terms of Service</a></h2><p class=""muted"" style=""margin:0"">The rules for playing, purchases and ads.</p></li>
</ul>
<p>Contact: {Mail(s)}</p>
</main></body>
</html>
";
        }

        private static string HostingNote(LegalPageSettings s)
        {
            string slug = Slug(s.gameName);
            if (slug.Length == 0) slug = "my-game";
            return $@"# {Game(s)}: legal pages

Made by Plunkiva Core Kit (Tools → Plunkiva → Legal Pages). Change the answers there and press **Write pages** again;
don't edit the HTML by hand (it is overwritten). Contact: {s.contactEmail}.

| Folder | Page | Address |
|---|---|---|
| `{PrivacyFolder}/index.html` | Privacy Policy | {(string.IsNullOrWhiteSpace(s.privacyUrl) ? "(not set)" : s.privacyUrl)} |
| `{TermsFolder}/index.html` | Terms of Service | {(string.IsNullOrWhiteSpace(s.termsUrl) ? "(not set)" : s.termsUrl)} |

## Host on Cloudflare Pages (free)
1. dash.cloudflare.com → Workers & Pages → Create → Pages → **Upload assets**.
2. Project name `{slug}-privacy-policy` → drop the `{PrivacyFolder}` folder → Deploy.
3. Again: project name `{slug}-terms` → drop the `{TermsFolder}` folder → Deploy.
4. Open both addresses on a phone. If Cloudflare gave other addresses, put them in the window and write the pages again
   (the two pages link to each other), then use them in the game's settings, Google Play and AdMob.
";
        }
    }

    /// <summary>
    /// Tools → Plunkiva → Legal Pages: answer a few questions, then write the game's privacy policy and terms into the
    /// studio legal site (one repo for every game, hosted on Cloudflare Pages from GitHub), or as separate folders.
    /// </summary>
    public sealed class LegalPagesWindow : EditorWindow
    {
        private const string FolderPrefKey = "Plunkiva.LegalPages.Folder.";
        private const string SiteFolderKey = "Plunkiva.LegalSite.Folder", SiteUrlKey = "Plunkiva.LegalSite.Url";
        private LegalPageSettings s;
        private string folder, siteFolder, siteUrl;
        private Vector2 scroll;

        [MenuItem("Tools/Plunkiva/Legal Pages (Privacy + Terms)")]
        public static void Open() => GetWindow<LegalPagesWindow>(true, "Legal Pages").minSize = new Vector2(480f, 600f);

        private static string ProjectRoot => Path.GetDirectoryName(Application.dataPath);
        private static string PrefKey => FolderPrefKey + ProjectRoot.Replace('\\', '/'); // one folder choice per project
        private bool SiteReady => !string.IsNullOrWhiteSpace(siteFolder) && Directory.Exists(siteFolder);

        private void OnEnable()
        {
            folder = EditorPrefs.GetString(PrefKey, "Legal");
            siteFolder = LegalSite.Find() ?? ""; // one site for every project on this computer
            siteUrl = EditorPrefs.GetString(SiteUrlKey, "");
            if (string.IsNullOrWhiteSpace(siteUrl)) siteUrl = StudioInfo.LegalSiteUrl;
            LoadOrDefaults();
        }

        private void LoadOrDefaults()
        {
            string name = PlayerSettings.productName;
            s = (SiteReady ? LegalPages.LoadFromSite(siteFolder, name) : null) ?? LegalPages.Load(Path.Combine(ProjectRoot, folder));
            if (s != null) return;
            s = new LegalPageSettings { gameName = name };
            if (SiteReady && !string.IsNullOrWhiteSpace(siteUrl))
            {
                string id = LegalPages.GameId(name);
                s.privacyUrl = LegalPages.SiteUrl(siteUrl, id, LegalPages.PrivacyFolder);
                s.termsUrl = LegalPages.SiteUrl(siteUrl, id, LegalPages.TermsFolder);
            }
            else LegalPages.SuggestUrls(s);
        }

        private void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            Header("Studio legal site (one repo for every game)");
            EditorGUILayout.HelpBox($"Local clone of {StudioInfo.LegalSiteRepo}. Each game gets <site>/<game>/privacy-policy/ and " +
                                    "terms-of-service/, and the site's front page lists every game. Commit + push the repo: Cloudflare Pages publishes it.",
                                    MessageType.Info);
            EditorGUI.BeginChangeCheck();
            using (new EditorGUILayout.HorizontalScope())
            {
                siteFolder = EditorGUILayout.TextField("Site folder", siteFolder);
                if (GUILayout.Button("…", GUILayout.Width(28f)))
                {
                    string picked = EditorUtility.OpenFolderPanel("Studio legal site (local clone)", siteFolder, "");
                    if (!string.IsNullOrEmpty(picked)) siteFolder = picked;
                }
            }
            siteUrl = EditorGUILayout.TextField(new GUIContent("Site address", "e.g. https://plunkiva-legal.pages.dev"), siteUrl);
            if (EditorGUI.EndChangeCheck())
            {
                EditorPrefs.SetString(SiteFolderKey, siteFolder);
                EditorPrefs.SetString(SiteUrlKey, siteUrl);
            }
            if (SiteReady) EditorGUILayout.LabelField("This game's folder: " + LegalPages.GameId(s.gameName), EditorStyles.miniLabel);

            Header("Game");
            s.gameName = EditorGUILayout.TextField("Game name", s.gameName);
            s.studioName = EditorGUILayout.TextField("Studio", s.studioName);
            s.contactEmail = EditorGUILayout.TextField("Contact e-mail", s.contactEmail);
            s.lastUpdated = EditorGUILayout.TextField(new GUIContent("Last updated", "Empty = today."), s.lastUpdated);
            s.minimumAge = EditorGUILayout.IntField("Minimum age", s.minimumAge);
            s.savesOnDeviceOnly = EditorGUILayout.Toggle(new GUIContent("Saves on device only", "No accounts, no cloud save."), s.savesOnDeviceOnly);
            s.accentColor = EditorGUILayout.TextField(new GUIContent("Accent colour", "Heading colour, e.g. #4FA53A."), s.accentColor);

            Header("Ads");
            s.showsAds = EditorGUILayout.Toggle("Shows ads", s.showsAds);
            using (new EditorGUI.DisabledScope(!s.showsAds))
            {
                s.adNetwork = EditorGUILayout.TextField("Ad network", s.adNetwork);
                s.adPolicyUrl = EditorGUILayout.TextField("Ad network policy URL", s.adPolicyUrl);
                s.asksAdConsent = EditorGUILayout.Toggle(new GUIContent("Asks consent (EEA/UK/CH)", "Google UMP consent form or similar."), s.asksAdConsent);
                s.consentMenuPath = EditorGUILayout.TextField(new GUIContent("Consent menu", "Where players change their choice. Empty = not mentioned."), s.consentMenuPath);
                s.noAdsPurchase = EditorGUILayout.Toggle("Sells No Ads", s.noAdsPurchase);
            }

            Header("Purchases");
            s.inAppPurchases = EditorGUILayout.Toggle("In-app purchases", s.inAppPurchases);
            using (new EditorGUI.DisabledScope(!s.inAppPurchases))
            {
                s.store = EditorGUILayout.TextField("Store", s.store);
                s.restorePurchases = EditorGUILayout.Toggle("Restore purchases", s.restorePurchases);
                s.restoreMenuPath = EditorGUILayout.TextField("Restore menu", s.restoreMenuPath);
            }
            s.virtualItems = EditorGUILayout.TextField(new GUIContent("Virtual items", "e.g. \"coins, gems and boosts\""), s.virtualItems);

            Header("Other services");
            EditorGUILayout.LabelField("One per line:  Name | what it does | privacy link", EditorStyles.miniLabel);
            s.otherServices = EditorGUILayout.TextArea(s.otherServices, GUILayout.MinHeight(48f));

            Header("Addresses (filled in by the site; put them in the game's Platform Config, Google Play and AdMob)");
            s.privacyUrl = EditorGUILayout.TextField("Privacy policy URL", s.privacyUrl);
            s.termsUrl = EditorGUILayout.TextField("Terms URL", s.termsUrl);

            EditorGUILayout.Space(10f);
            if (GUILayout.Button("Write + publish online (and fill the game's links)", GUILayout.Height(34f)))
            {
                if (SiteReady) LegalSite.Remember(siteFolder);
                bool online = LegalSite.WriteAndPublish(s, out string report, siteUrl);
                siteFolder = LegalSite.Find() ?? siteFolder;
                PlatformConfig config = StoreBuilds.FindConfig();
                if (config != null && !string.IsNullOrEmpty(s.privacyUrl))
                {
                    Undo.RecordObject(config, "Legal links");
                    config.privacyPolicyUrl = s.privacyUrl;
                    config.termsOfServiceUrl = s.termsUrl;
                    EditorUtility.SetDirty(config);
                    AssetDatabase.SaveAssets();
                    report += $"\n\n{config.name} has both links.";
                }
                EditorUtility.DisplayDialog(online ? "Published" : "Not published", report, "OK");
            }
            using (new EditorGUI.DisabledScope(!SiteReady))
                if (GUILayout.Button("Only write to the site folder (publish by hand)"))
                {
                    string path = LegalPages.WriteToSite(s, siteFolder, siteUrl);
                    Debug.Log($"[LegalPages] Written to {path}. Privacy: {s.privacyUrl}  Terms: {s.termsUrl}. Now commit + push the site repo.");
                    EditorUtility.RevealInFinder(Path.Combine(path, "index.html"));
                }
            if (!SiteReady) EditorGUILayout.HelpBox("No local clone found: publishing clones it into Documents/Plunkiva the first time.", MessageType.Info);

            Header("Without the site");
            EditorGUI.BeginChangeCheck();
            folder = EditorGUILayout.TextField(new GUIContent("Separate folders in", "Relative to the Unity project folder; each page folder is its own site."), folder);
            if (EditorGUI.EndChangeCheck()) EditorPrefs.SetString(PrefKey, folder);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Reload saved answers")) LoadOrDefaults();
                if (GUILayout.Button("Write separate folders"))
                {
                    string path = LegalPages.Write(s, Path.Combine(ProjectRoot, folder));
                    Debug.Log($"[LegalPages] Written to {path}");
                    EditorUtility.RevealInFinder(Path.Combine(path, LegalPages.PrivacyFolder, "index.html"));
                }
            }
            EditorGUILayout.EndScrollView();
        }

        private static void Header(string text)
        {
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField(text, EditorStyles.boldLabel);
        }
    }
}
