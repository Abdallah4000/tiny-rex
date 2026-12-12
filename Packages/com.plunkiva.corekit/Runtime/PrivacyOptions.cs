using System;

namespace Plunkiva.Core
{
    /// <summary>
    /// The ad network's "privacy choices" form (Google UMP). Google requires a way to change ad consent from inside the
    /// game where the player's region needs it (EEA, UK, Switzerland). The ads provider fills these in (the kit's AdMob
    /// template does); the settings screen shows a "Privacy choices" row only while <see cref="IsRequired"/> is true.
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
