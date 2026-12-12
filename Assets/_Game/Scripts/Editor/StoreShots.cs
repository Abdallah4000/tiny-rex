using System.IO;
using System.Linq;
using TinyRex.Buildings;
using TinyRex.CameraControl;
using TinyRex.Dinos;
using TinyRex.Economy;
using TinyRex.Town;
using UnityEditor;
using UnityEngine;

namespace TinyRex.EditorTools
{
    /// <summary>
    /// Tiny Rex → Store Shots: makes the Google Play screenshots from the real game.
    ///  1. Hero renders (any time): big transparent renders of every dino, Pip and the rooms → StoreArt/renders.
    ///  2. In Play mode: "Showcase town" grows a full day-one town with the game's own rules (backs up your save
    ///     first), camera buttons frame the whole town / the nursery / a room, and Capture saves 2160×3840 PNGs to
    ///     StoreArt/raw (with or without the UI). Then run Tools/StoreArt/storeart.js to make the framed store images.
    ///  3. After Play: "Restore my save" puts your own progress back.
    /// </summary>
    public sealed class StoreShots : EditorWindow
    {
        private int places = 10, dinos = 24;
        private bool withUi;
        private string pendingFile;
        /// <summary>Names Tools/StoreArt/shots.js looks for (one store screenshot each).</summary>
        private static readonly string[] ShotNames = { "town", "hatch", "bedroom", "cafe", "wardrobe" };
        private int shotName;
        private Canvas[] hidden;
        private static string RawDir => Path.GetFullPath(Path.Combine(Application.dataPath, "../StoreArt/raw"));
        private static string RenderDir => Path.GetFullPath(Path.Combine(Application.dataPath, "../StoreArt/renders"));
        private static string SavePath => Path.Combine(Application.persistentDataPath, "tinyrex_save.json");
        private static string BackupPath => Path.Combine(Application.persistentDataPath, "tinyrex_save.storeshots-backup.json");

        [MenuItem("Tiny Rex/Store Shots", priority = 20)]
        private static void Open() => GetWindow<StoreShots>("Store Shots").minSize = new Vector2(320f, 520f);

        private void OnEnable() => EditorApplication.update += Tick;
        private void OnDisable()
        {
            EditorApplication.update -= Tick;
            IsoCameraController.StudioZoom = 0f;
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("1. Hero renders (2048 px, transparent)", EditorStyles.boldLabel);
            if (GUILayout.Button("Render dinos, Pip and rooms")) RenderHeroes();

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("2. In Play mode (Game view 1080x1920)", EditorStyles.boldLabel);
            TownView town = Application.isPlaying ? FindAnyObjectByType<TownView>() : null;
            using (new EditorGUI.DisabledScope(town == null || town.Model == null))
            {
                places = EditorGUILayout.IntSlider("Places to open", places, 3, 25);
                dinos = EditorGUILayout.IntSlider("Dinos in town", dinos, 4, 40);
                if (GUILayout.Button("Showcase town (backs up your save first)")) Showcase(town);
                if (GUILayout.Button("Dinos go to bed (sleepy nursery)")) Sleepy(town);
                EditorGUILayout.Space(4);
                if (GUILayout.Button("Camera: whole town")) FrameTown(town);
                if (GUILayout.Button("Camera: nursery close-up")) FrameRoom(town, "nursery", 9.5f);
                if (GUILayout.Button("Camera: café close-up")) FrameRoom(town, "cafe", 9.5f);
                if (GUILayout.Button("Camera: playground close-up")) FrameRoom(town, "playground", 9.5f);
                if (GUILayout.Button("Camera: back to normal")) IsoCameraController.StudioZoom = 0f;
                EditorGUILayout.Space(4);
                shotName = EditorGUILayout.Popup("Save as", shotName, ShotNames);
                withUi = EditorGUILayout.Toggle("Include the game UI", withUi);
                if (GUILayout.Button("Capture (F12 does the same with UI)", GUILayout.Height(32))) Capture();
            }
            EditorGUILayout.HelpBox(
                "town: Showcase town → Camera: whole town → Capture (no UI).\n" +
                "hatch: open Hatch, tap Hatch, press Capture (with UI) when the baby jumps out of the nest.\n" +
                "bedroom: Dinos go to bed → wait until they lie in the beds → Capture.\n" +
                "cafe: Camera: café close-up → Capture.  wardrobe: tap a dino, open its wardrobe → Capture (with UI).\n" +
                "Then: cd Tools/StoreArt → node storeart.js", MessageType.None);

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("3. After Play", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(Application.isPlaying || !File.Exists(BackupPath)))
                if (GUILayout.Button("Restore my save")) Restore();
            EditorGUILayout.Space(6);
            if (GUILayout.Button("Open StoreArt folder")) EditorUtility.RevealInFinder(RawDir);
        }

        // ---------- hero renders ----------
        private static void RenderHeroes()
        {
            Directory.CreateDirectory(RenderDir);
            var view = Quaternion.Euler(8f, 152f, 0f); // friendly 3/4 front view (dinos look along +Z)
            int n = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Game/Prefabs/Dinos" }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (prefab == null) continue;
                EditorUtility.DisplayProgressBar("Hero renders", prefab.name, 0.5f);
                if (DinoPortraits.RenderFile(prefab, Path.Combine(RenderDir, prefab.name + ".png"), view, 1.12f, 2048)) n++;
                if (DinoPortraits.RenderFile(prefab, Path.Combine(RenderDir, prefab.name + "_side.png"), Quaternion.Euler(8f, 210f, 0f), 1.12f, 2048)) n++;
            }
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Game/Prefabs/Buildings" }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (prefab == null) continue;
                EditorUtility.DisplayProgressBar("Hero renders", prefab.name, 0.8f);
                if (DinoPortraits.RenderFile(prefab, Path.Combine(RenderDir, "room_" + prefab.name + ".png"), Quaternion.Euler(32f, 45f, 0f), 1.35f, 2048)) n++;
            }
            EditorUtility.ClearProgressBar();
            Debug.Log($"Store Shots: {n} hero renders in {RenderDir}");
            EditorUtility.RevealInFinder(RenderDir);
        }

        // ---------- showcase town ----------
        private void Showcase(TownView town)
        {
            if (!File.Exists(BackupPath) && File.Exists(SavePath)) File.Copy(SavePath, BackupPath, true); // the first time only: your real save
            TownModel m = town.Model;
            m.Wallet.Add(CurrencyType.Coins, BigNumber.FromDouble(1e30));
            m.Wallet.Add(CurrencyType.Gems, BigNumber.FromDouble(5000));
            // open the cheapest places in order, upgrading as needed to reach their town level
            for (int pass = 0; pass < 12; pass++)
            {
                foreach (BuildingState b in m.Buildings.Where(b => !b.Unlocked).OrderBy(b => b.Def.unlockCost))
                {
                    if (m.Buildings.Count(x => x.Unlocked) >= places) break;
                    m.TryUnlock(b.Id);
                }
                foreach (BuildingState b in m.Buildings.Where(b => b.Unlocked)) m.TryUpgrade(b.Id, 30);
            }
            foreach (BuildingState b in m.Buildings.Where(b => b.Unlocked))
            {
                for (int i = 0; i < b.Def.items.Count; i++)
                    for (int k = 0; k < RoomItem.MaxLevel; k++) m.TryBuyItem(b.Id, i);
                m.TryHireManager(b.Id);
            }
            int want = Mathf.Max(0, dinos - m.Dinos.Count);
            m.Wallet.Add(CurrencyType.Eggs, BigNumber.FromDouble(want));
            for (int i = 0; i < want; i++) m.Dinos.Hatch();
            town.SaveNow();
            FrameTown(town);
            Debug.Log($"Store Shots: showcase town ready ({m.Buildings.Count(b => b.Unlocked)} places, {m.Dinos.Count} dinos). Your own save is in {BackupPath}.");
        }

        private static void Sleepy(TownView town)
        {
            foreach (DinoState d in town.Model.Dinos.All)
                if (d.Save.needs != null && d.Save.needs.Length > (int)NeedType.Sleep) d.Save.needs[(int)NeedType.Sleep] = 3f;
            FrameRoom(town, "nursery", 9.5f);
        }

        // ---------- camera ----------
        private static void FrameTown(TownView town)
        {
            Camera cam = town.Cam;
            var open = town.Model.Buildings.Where(b => b.Unlocked).Select(b => town.ViewOf(b.Id)).Where(v => v != null).ToList();
            if (cam == null || open.Count == 0 || town.CameraController == null) return;
            Vector3 center = open.Aggregate(Vector3.zero, (s, v) => s + v.Center) / open.Count;
            // size the view to fit every open place (plus their rooms' size) in camera space
            float halfW = 0f, halfH = 0f;
            foreach (var v in open)
            {
                Vector3 d = cam.transform.InverseTransformDirection(v.Center - center);
                halfW = Mathf.Max(halfW, Mathf.Abs(d.x) + 8f);
                halfH = Mathf.Max(halfH, Mathf.Abs(d.y) + 7f);
            }
            float zoom = Mathf.Max(halfH, halfW / Mathf.Max(0.3f, cam.aspect)) * 1.05f;
            IsoCameraController.StudioZoom = zoom;
            town.CameraController.FocusOn(center, zoom);
        }

        private static void FrameRoom(TownView town, string id, float zoom)
        {
            BuildingView v = town.ViewOf(id);
            if (v == null || town.CameraController == null) return;
            IsoCameraController.StudioZoom = zoom;
            town.CameraController.FocusOn(v.Center + Vector3.up * 1.6f, zoom);
        }

        // ---------- capture ----------
        private void Capture()
        {
            Directory.CreateDirectory(RawDir);
            pendingFile = Path.Combine(RawDir, ShotNames[shotName] + ".png"); // a new capture replaces the old one
            if (!withUi)
            {
                hidden = FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.enabled && c.isRootCanvas).ToArray();
                foreach (Canvas c in hidden) c.enabled = false;
            }
            captureFrame = Time.frameCount + 2; // let a frame without the UI draw first
            restoreFrame = captureFrame + 4;
        }

        private int captureFrame, restoreFrame;

        private void Tick()
        {
            if (!Application.isPlaying) { captureFrame = restoreFrame = 0; hidden = null; return; }
            if (captureFrame > 0 && Time.frameCount >= captureFrame)
            {
                captureFrame = 0;
                int super = Mathf.Max(1, Mathf.CeilToInt(2160f / Mathf.Max(1, Screen.width)));
                ScreenCapture.CaptureScreenshot(pendingFile, super);
                Debug.Log($"Store Shots: saved {pendingFile}");
            }
            if (restoreFrame > 0 && Time.frameCount >= restoreFrame)
            {
                restoreFrame = 0;
                if (hidden != null) foreach (Canvas c in hidden) if (c != null) c.enabled = true;
                hidden = null;
            }
        }

        private static void Restore()
        {
            File.Copy(BackupPath, SavePath, true);
            string bak = SavePath + ".bak";
            if (File.Exists(bak)) File.Delete(bak);
            File.Delete(BackupPath);
            Debug.Log("Store Shots: your own save is back.");
        }
    }
}
