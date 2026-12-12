using System;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Plunkiva.Core.EditorTools
{
    /// <summary>
    /// The studio legal site on this computer: a git clone of <see cref="StudioInfo.LegalSiteRepo"/> (Cloudflare Pages
    /// publishes every push to <see cref="StudioInfo.LegalSiteUrl"/>). Finds it, clones it when missing, pulls before
    /// writing and commits + pushes after, so a game's privacy policy and terms go online in one step.
    /// Needs git on the PATH and GitHub access (the same login you push games with).
    /// </summary>
    public static class LegalSite
    {
        public const string FolderKey = "Plunkiva.LegalSite.Folder";
        private const string RepoFolderName = "Plunkiva-Studio-p-p";

        /// <summary>The remembered clone, else a clone next to the project or one of its parent folders, else null.</summary>
        public static string Find()
        {
            string saved = EditorPrefs.GetString(FolderKey, "");
            if (IsClone(saved)) return saved;
            string dir = Path.GetDirectoryName(Application.dataPath); // the project folder
            for (int i = 0; i < 4 && !string.IsNullOrEmpty(dir); i++)
            {
                string candidate = Path.Combine(dir, RepoFolderName);
                if (IsClone(candidate)) { Remember(candidate); return candidate; }
                dir = Path.GetDirectoryName(dir);
            }
            string home = DefaultCloneFolder;
            if (IsClone(home)) { Remember(home); return home; }
            return null;
        }

        /// <summary>Where a fresh clone goes: Documents/Plunkiva/Plunkiva-Studio-p-p.</summary>
        public static string DefaultCloneFolder =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Plunkiva", RepoFolderName);

        /// <summary>Finds the clone, or clones the site repo (once per computer). Null when git fails.</summary>
        public static string FindOrClone()
        {
            string found = Find();
            if (found != null) return found;
            string target = DefaultCloneFolder;
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            if (!Git(Path.GetDirectoryName(target), $"clone {StudioInfo.LegalSiteRepo}.git \"{RepoFolderName}\"", out string output))
            {
                Debug.LogError("[LegalSite] Could not clone the legal site:\n" + output);
                return null;
            }
            Remember(target);
            return target;
        }

        public static void Remember(string folder) => EditorPrefs.SetString(FolderKey, folder);

        public static bool IsClone(string folder) =>
            !string.IsNullOrWhiteSpace(folder) && Directory.Exists(Path.Combine(folder, ".git"));

        /// <summary>Gets the latest site first (other games may have been added from another project or computer).</summary>
        public static bool Pull(string site, out string output) => Git(site, "pull --rebase --autostash", out output);

        /// <summary>Commits the game's folder and the front page, then pushes: Cloudflare Pages publishes in a minute.</summary>
        public static bool Publish(string site, string gameId, string gameName, out string output)
        {
            output = "";
            if (!Git(site, $"add -- \"{gameId}\" index.html", out string o1)) { output = o1; return false; }
            // nothing changed: already online
            if (Git(site, "diff --cached --quiet", out _)) { output = "Already up to date online."; return true; }
            if (!Git(site, $"commit -m \"Legal pages: {gameName.Replace("\"", "'")}\"", out string o2)) { output = o2; return false; }
            bool pushed = Git(site, "push", out string o3);
            output = o2 + "\n" + o3;
            return pushed;
        }

        /// <summary>Pull, write the game into the site, publish. Fills the answers' public addresses. Returns true when online.</summary>
        public static bool WriteAndPublish(LegalPageSettings s, out string report, string siteUrl = null)
        {
            string site = FindOrClone();
            if (site == null) { report = "The legal site repo could not be found or cloned (is git installed and signed in to GitHub?)."; return false; }
            if (!Pull(site, out string pull)) Debug.LogWarning("[LegalSite] git pull failed, writing anyway:\n" + pull);
            LegalPages.WriteToSite(s, site, string.IsNullOrWhiteSpace(siteUrl) ? StudioInfo.LegalSiteUrl : siteUrl);
            string id = LegalPages.GameId(s.gameName);
            bool ok = Publish(site, id, s.gameName, out string push);
            report = ok
                ? $"Online in about a minute:\n{s.privacyUrl}\n{s.termsUrl}"
                : $"Written to {site}\\{id}, but publishing failed (commit + push the site repo by hand):\n{push}";
            if (ok) Debug.Log($"[LegalSite] {s.gameName}: published.\n{s.privacyUrl}\n{s.termsUrl}");
            else Debug.LogWarning("[LegalSite] " + report);
            return ok;
        }

        /// <summary>Runs git in a folder; false on a non-zero exit code or when git is missing.</summary>
        public static bool Git(string workingDir, string args, out string output)
        {
            try
            {
                var info = new ProcessStartInfo("git", args)
                {
                    WorkingDirectory = workingDir,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                };
                using (Process p = Process.Start(info))
                {
                    string stdout = p.StandardOutput.ReadToEnd(), stderr = p.StandardError.ReadToEnd();
                    p.WaitForExit(120000);
                    output = (stdout + "\n" + stderr).Trim();
                    return p.ExitCode == 0;
                }
            }
            catch (Exception e)
            {
                output = "git could not run: " + e.Message;
                return false;
            }
        }
    }
}
