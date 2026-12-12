namespace Plunkiva.Core
{
    /// <summary>
    /// Who makes every Plunkiva game: the studio name and the one contact e-mail. Kit tools use these as their defaults
    /// (legal pages, support e-mail), so a new game starts with the right details. A game can still type its own
    /// value into any field that defaults to these.
    /// </summary>
    public static class StudioInfo
    {
        /// <summary>Studio name shown on legal pages and store pages.</summary>
        public const string Name = "Plunkiva Studio";

        /// <summary>Contact / support e-mail for every game (privacy policy, terms, store page, "Contact us").</summary>
        public const string ContactEmail = "plunkivastudio@gmail.com";

        /// <summary>Repo with every game's privacy policy and terms (hosted on Cloudflare Pages).</summary>
        public const string LegalSiteRepo = "https://github.com/Abdallah4000/Plunkiva-Studio-p-p";

        /// <summary>Public address of that site (no trailing slash). Pages: &lt;address&gt;/&lt;game&gt;/privacy-policy/.</summary>
        public const string LegalSiteUrl = "https://plunkiva-studio-p-p.pages.dev";
    }
}
