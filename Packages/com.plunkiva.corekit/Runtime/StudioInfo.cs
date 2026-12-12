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
    }
}
