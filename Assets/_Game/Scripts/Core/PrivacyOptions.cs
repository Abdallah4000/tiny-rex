using System;

namespace TinyRex.Core
{
    /// <summary>
    /// The ad network's "privacy choices" form (Google UMP). Google requires a way to change ad consent from inside
    /// the game when the player's region needs it (EEA, UK, Switzerland). The AdMob provider fills these in; Settings
    /// shows a "Privacy choices" row only while <see cref="Required"/> says so.
    /// </summary>
    public static class PrivacyOptions
    {
        /// <summary>True when the player must be able to reopen the consent form.</summary>
        public static Func<bool> Required;

        /// <summary>Opens the consent form again; the callback gets an error message or null.</summary>
        public static Action<Action<string>> Show;

        public static bool IsRequired => Required != null && Show != null && Required();
    }
}
