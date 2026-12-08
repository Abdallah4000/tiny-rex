using System.Collections.Generic;
using TinyRex.Dinos;
using TinyRex.Town;
using UnityEditor;
using UnityEngine;

namespace TinyRex.EditorTools
{
    /// <summary>
    /// Placeholder baby-rex: round body, big head, cream belly, little arms, tail, back spikes, rosy cheeks and big
    /// shiny eyes. One prefab per palette colour: Prefabs/Dinos/Dino_N.prefab (Dino → Visual → Eyes).
    /// Faces +Z. Adult height ≈ 1.6 units; babies are the same prefab scaled to 0.6.
    /// </summary>
    public static class DinoArt
    {
        private const float EyeY = 1.42f, EyeZ = 0.5f, EyeX = 0.19f;

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static List<GameObject> Build(Palette p)
        {
            Mesh eyes = ArtKit.SaveMesh(EyesMesh(p).ToMesh("DinoEyes"), "DinoEyes");
            var prefabs = new List<GameObject>();
            for (int i = 0; i < p.dinoColors.Count; i++)
            {
                string name = $"Dino_{i}";
                string path = $"Assets/_Game/Prefabs/Dinos/{name}.prefab";
                if (ArtKit.IsUserOwned(path))
                {
                    prefabs.Add(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                    continue;
                }
                Mesh body = ArtKit.SaveMesh(BodyMesh(p, p.dinoColors[i]).ToMesh(name), name);

                var root = new GameObject(name);
                GameObject visual = ArtKit.MeshObject("Visual", body, ArtKit.Outlined, root.transform);
                GameObject eyeGo = ArtKit.MeshObject("Eyes", eyes, ArtKit.Toon, visual.transform);
                eyeGo.transform.localPosition = V(0, EyeY, EyeZ);
                var idle = root.AddComponent<DinoIdleVisual>();
                var so = new SerializedObject(idle);
                so.FindProperty("visual").objectReferenceValue = visual.transform;
                so.FindProperty("eyes").objectReferenceValue = eyeGo.transform;
                so.ApplyModifiedPropertiesWithoutUndo();
                prefabs.Add(ArtKit.SavePrefab(root, path));
            }
            return prefabs;
        }

        private static MeshKit BodyMesh(Palette p, Color c)
        {
            Color dark = ArtKit.Shade(c, -0.15f);
            var k = new MeshKit()
                .Sphere(V(0, 0.68f, 0), V(0.5f, 0.55f, 0.55f), c)                         // body
                .Sphere(V(0, 0.62f, 0.2f), V(0.36f, 0.4f, 0.36f), p.dinoBelly)             // belly
                .Sphere(V(0, 1.38f, 0.12f), V(0.46f, 0.42f, 0.44f), c)                     // head
                .Sphere(V(0, 1.22f, 0.42f), V(0.32f, 0.22f, 0.28f), c)                     // snout
                .Sphere(V(0, 1.15f, 0.5f), V(0.2f, 0.07f, 0.12f), p.dinoBelly)             // smile
                .Sphere(V(0.3f, 1.22f, 0.42f), V(0.08f, 0.06f, 0.04f), p.dinoCheek)        // cheeks
                .Sphere(V(-0.3f, 1.22f, 0.42f), V(0.08f, 0.06f, 0.04f), p.dinoCheek)
                .Sphere(V(0.36f, 0.82f, 0.3f), V(0.1f, 0.13f, 0.1f), c)                    // arms
                .Sphere(V(-0.36f, 0.82f, 0.3f), V(0.1f, 0.13f, 0.1f), c)
                .Cylinder(V(0.23f, 0, 0.02f), 0.15f, 0.14f, 0.3f, dark)                    // legs
                .Cylinder(V(-0.23f, 0, 0.02f), 0.15f, 0.14f, 0.3f, dark)
                .Sphere(V(0.23f, 0.05f, 0.14f), V(0.15f, 0.08f, 0.17f), dark)              // feet
                .Sphere(V(-0.23f, 0.05f, 0.14f), V(0.15f, 0.08f, 0.17f), dark)
                .Cylinder(V(0, 0.55f, -0.35f), 0.25f, 0.02f, 0.8f, c, Quaternion.Euler(-110f, 0, 0), 12); // tail
            for (int i = 0; i < 4; i++)                                                      // back spikes
            {
                float t = i / 3f;
                Vector3 pos = Vector3.Lerp(V(0, 1.72f, 0.05f), V(0, 0.75f, -0.52f), t);
                Quaternion r = Quaternion.Euler(Mathf.Lerp(-15f, -70f, t), 0, 0);
                k.Cylinder(pos, 0.11f - t * 0.03f, 0.01f, 0.2f - t * 0.04f, p.dinoSpikes, r, 8);
            }
            return k;
        }

        // Eyes around their own pivot so blinking (scale Y) closes them in place.
        private static MeshKit EyesMesh(Palette p)
        {
            var k = new MeshKit();
            foreach (float x in new[] { -EyeX, EyeX })
            {
                k.Sphere(V(x, 0, 0), V(0.12f, 0.14f, 0.08f), p.eyeWhite, null, 14, 10);
                k.Sphere(V(x * 1.05f, -0.01f, 0.05f), V(0.075f, 0.09f, 0.05f), p.eyePupil, null, 12, 8);
                k.Sphere(V(x * 1.05f + 0.025f, 0.035f, 0.095f), 0.025f, p.eyeWhite, 8, 6);
            }
            return k;
        }
    }
}
