using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Plunkiva.Core.EditorTools
{
    /// <summary>
    /// Tools → Plunkiva → Set Up New Game: everything a new Plunkiva game needs, in the right places, in one click.
    ///   1. Folders: Assets/_Game/Scripts, Art, Audio, Data, Prefabs, Scenes, Resources.
    ///   2. Platform scripts in Assets/_Game/Platform (AdMob + consent, Unity IAP, CrazyGames) + Resources/PlatformConfig.
    ///   3. Privacy policy + terms written into the studio legal site and published online
    ///      (StudioInfo.LegalSiteUrl/&lt;game&gt;/privacy-policy/ and …/terms-of-service/).
    ///   4. The PlatformConfig gets both links and the studio e-mail (Settings, store builds and Google Play use them).
    /// Safe to run again: nothing is overwritten except the legal pages (rewritten from the saved answers).
    /// The first time the kit is opened in a project without a PlatformConfig, it offers to run this.
    /// Change the legal answers later in Tools → Plunkiva → Legal Pages.
    /// </summary>
    [InitializeOnLoad]
    public static class NewGameSetup
    {
        private static readonly string[] Folders = { "Scripts", "Art", "Audio", "Data", "Prefabs", "Scenes", "Resources" };
        private const string AskedKey = "Plunkiva.NewGameSetup.Asked.";

        static NewGameSetup() => EditorApplication.delayCall += OfferOnce;

        private static string ProjectKey => AskedKey + Path.GetDirectoryName(Application.dataPath).Replace('\\', '/');

        /// <summary>True for a game made by Templates/new-game.js (marker file in the project folder).</summary>
        public static bool FromTemplate => File.Exists(Path.Combine(Path.GetDirectoryName(Application.dataPath), ".plunkiva-template.json"));

        private static void OfferOnce()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorPrefs.GetBool(ProjectKey, false)) return;
            EditorPrefs.SetBool(ProjectKey, true); // ask once per project
            if (Resources.LoadAll<PlatformConfig>("").Length > 0) return; // already a set-up Plunkiva game
            if (EditorUtility.DisplayDialog("Plunkiva Core Kit",
                    $"Set up \"{PlayerSettings.productName}\" as a new Plunkiva Studio game?\n\n" +
                    "Folders, ads + store scripts, and its privacy policy and terms published on the studio legal site " +
                    "with the links filled in.\n\nYou can do it later: Tools → Plunkiva → Set Up New Game.",
                    "Set up now", "Not now"))
                Run();
        }

        [MenuItem("Tools/Plunkiva/Set Up New Game", priority = 0)]
        public static void Run()
        {
            var report = new StringBuilder();
            try
            {
                EditorUtility.DisplayProgressBar("Set Up New Game", "Folders", 0.1f);
                foreach (string f in Folders) Directory.CreateDirectory(Path.Combine(Application.dataPath, "_Game", f));
                report.AppendLine("✓ Folders in Assets/_Game");

                EditorUtility.DisplayProgressBar("Set Up New Game", "Platform scripts", 0.3f);
                PlatformConfig config;
                if (FromTemplate)
                {
                    // made by Templates/new-game.js: the game brings its own ads/store code and config
                    config = StoreBuilds.FindConfig();
                    report.AppendLine("✓ Made from a template: its own ads + store scripts are kept");
                }
                else
                {
                    List<string> added = PlatformScripts.Add("Assets/_Game/Platform", PlatformScripts.Namespace());
                    config = PlatformScripts.FindOrMakeConfig();
                    report.AppendLine(added.Count > 0 ? $"✓ Platform scripts: {string.Join(", ", added.Select(Path.GetFileNameWithoutExtension))}" : "✓ Platform scripts (already there)");
                }

                EditorUtility.DisplayProgressBar("Set Up New Game", "Privacy policy + terms (publishing online)", 0.6f);
                string site = LegalSite.Find();
                LegalPageSettings answers = (site != null ? LegalPages.LoadFromSite(site, PlayerSettings.productName) : null)
                                            ?? new LegalPageSettings { gameName = PlayerSettings.productName };
                bool online = LegalSite.WriteAndPublish(answers, out string legal);
                report.AppendLine((online ? "✓ Legal pages published: " : "⚠ Legal pages: ") + legal);

                EditorUtility.DisplayProgressBar("Set Up New Game", "Links", 0.9f);
                if (config != null && !string.IsNullOrEmpty(answers.privacyUrl))
                {
                    Undo.RecordObject(config, "Legal links");
                    config.privacyPolicyUrl = answers.privacyUrl;
                    config.termsOfServiceUrl = answers.termsUrl;
                    if (string.IsNullOrEmpty(config.supportEmail)) config.supportEmail = StudioInfo.ContactEmail;
                    EditorUtility.SetDirty(config);
                    AssetDatabase.SaveAssets();
                    report.AppendLine($"✓ {config.name}: privacy + terms links and {config.supportEmail}");
                }
                else if (!string.IsNullOrEmpty(answers.privacyUrl))
                    report.AppendLine("⚠ No PlatformConfig yet (a template game makes its own config when you build it): " +
                                      "run this again afterwards, or paste the links into the game's config.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                AssetDatabase.Refresh();
            }
            report.AppendLine("\nNext: review the legal answers once (Tools → Plunkiva → Legal Pages: ads, purchases, age), " +
                              "import the ad / store SDKs and add their defines, then build with Tools → Plunkiva → Build.");
            Debug.Log("[Plunkiva] New game set up:\n" + report);
            EditorUtility.DisplayDialog("Set Up New Game", report.ToString(), "OK");
        }
    }
}
