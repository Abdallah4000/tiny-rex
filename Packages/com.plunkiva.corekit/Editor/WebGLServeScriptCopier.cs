using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Plunkiva.Core.EditorTools
{
    /// <summary>
    /// After every WebGL build, copies serve-webgl.bat + serve-webgl.ps1 (from the Core Kit's Tools~ folder)
    /// into the build folder, so you can double-click serve-webgl.bat there to run the build locally.
    /// Leave the two files out of the zip you upload to a portal.
    /// </summary>
    public class WebGLServeScriptCopier : IPostprocessBuildWithReport
    {
        private static readonly string[] Files = { "serve-webgl.bat", "serve-webgl.ps1" };

        public int callbackOrder => 1000;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.WebGL) return;

            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(WebGLServeScriptCopier).Assembly);
            if (package == null) return;

            string tools = Path.Combine(package.resolvedPath, "Tools~");
            string output = report.summary.outputPath;
            if (!Directory.Exists(output)) return;

            foreach (string name in Files)
            {
                string source = Path.Combine(tools, name);
                if (File.Exists(source)) File.Copy(source, Path.Combine(output, name), true);
            }
            Debug.Log("[CoreKit] Double-click serve-webgl.bat in " + output + " to run this build (http://localhost:8080).");
        }
    }
}
