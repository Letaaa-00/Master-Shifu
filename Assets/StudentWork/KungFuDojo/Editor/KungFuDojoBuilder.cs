using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using MB = MasterShifu.KungFuDojo.DojoMeshBuilder;

namespace MasterShifu.KungFuDojo
{
    /// <summary>
    /// Builds the kung fu training ground: generated meshes, materials, textures and a prefab,
    /// plus a copy of the DigiPhant scene with the prefab placed around the elephant.
    ///
    /// The prefab is scenery only. It adds no colliders or scripts, and everything tall stays
    /// outside the ring the elephant (and its follow camera) can reach.
    /// </summary>
    public static class KungFuDojoBuilder
    {
        const string RootFolder = "Assets/StudentWork/KungFuDojo";
        const string Generated = RootFolder + "/Generated";
        const string PrefabPath = RootFolder + "/Prefabs/KungFuTrainingGround.prefab";
        const string MoodPath = Generated + "/Mood.txt";
        const string SkyMaterialPath = Generated + "/Materials/Sky.mat";
        const string SourceScene = "Assets/DigiPhant/Scenes/DigiPhant.unity";
        public const string ScenePath = "Assets/StudentWork/Scenes/DigiPhant_KungFu.unity";
        public const string RootName = "Kung Fu Training Ground";
        static readonly string[] StageObjects = { "Stage", "Stage distance grid (4 units)" };

        const float PlazaRadius = 28, RailRadius = 27.6f;
        const float RoamRadius = 15;          // matches DigiPhantLocomotion.stageRadius
        const float CameraBack = 10.5f;       // how far behind the elephant the follow camera sits

        // ---------- menu ----------

        [MenuItem("DigiPhant/Kung Fu/Build Kung Fu Scene (copy of DigiPhant scene)", priority = 100)]
        public static void BuildSceneMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildAll();
        }

        [MenuItem("DigiPhant/Kung Fu/Inject Into Open Scene (saves a backup first)", priority = 101)]
        public static void InjectIntoOpenScene()
        {
            var scene = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path)) throw new InvalidOperationException("Save the scene before injecting the training ground.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string backup = AssetDatabase.GenerateUniqueAssetPath(scene.path.Replace(".unity", "_BeforeKungFu.unity"));
            if (!AssetDatabase.CopyAsset(scene.path, backup)) throw new InvalidOperationException("Could not save a backup to " + backup);
            if (!File.Exists(PrefabPath)) Generate(CurrentMood());
            Inject(scene, true);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("KUNGFU_INJECT_OK: " + scene.path + " (backup: " + backup + ")");
        }

        [MenuItem("DigiPhant/Kung Fu/Mood/Jade Morning", priority = 120)]
        public static void MoodJade() => SetMood(DojoMood.JadeMorning);

        [MenuItem("DigiPhant/Kung Fu/Mood/Crimson Dusk", priority = 121)]
        public static void MoodDusk() => SetMood(DojoMood.CrimsonDusk);

        [MenuItem("DigiPhant/Kung Fu/Mood/Jianghu Mist (realistic)", priority = 122)]
        public static void MoodJianghu() => SetMood(DojoMood.Jianghu);

        [MenuItem("DigiPhant/Kung Fu/Mood/Jianghu Sunset (realistic)", priority = 123)]
        public static void MoodJianghuSunset() => SetMood(DojoMood.JianghuSunset);

        [MenuItem("DigiPhant/Kung Fu/Camera/Low hero angle (shows the hall)", priority = 140)]
        public static void CameraHero() => FrameCamera(true);

        [MenuItem("DigiPhant/Kung Fu/Camera/Original reference angle", priority = 141)]
        public static void CameraOriginal() => FrameCamera(false);

        [MenuItem("DigiPhant/Kung Fu/Regenerate Assets", priority = 160)]
        public static void RegenerateMenu()
        {
            Generate(CurrentMood());
            var scene = SceneManager.GetActiveScene();
            if (FindRoot(scene)) { Inject(scene, false); EditorSceneManager.MarkSceneDirty(scene); }
        }

        // ---------- entry points (also used from the command line) ----------

        /// <summary>Generates the assets, then builds DigiPhant_KungFu.unity from the reference scene.</summary>
        public static void BuildAll()
        {
            Generate(CurrentMood());
            if (!File.Exists(ScenePath))
            {
                if (!File.Exists(SourceScene)) throw new InvalidOperationException("Reference scene is missing: " + SourceScene);
                EnsureFolder(Path.GetDirectoryName(ScenePath).Replace('\\', '/'));
                if (!AssetDatabase.CopyAsset(SourceScene, ScenePath)) throw new InvalidOperationException("Could not copy the reference scene.");
            }
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Inject(scene, true);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("KUNGFU_BUILD_OK: " + ScenePath);
        }

        /// <summary>Command-line helper: build everything, then render the preview images.</summary>
        public static void BuildAndPreview()
        {
            BuildAll();
            RenderPreviews();
        }

        /// <summary>Command-line helper: build, render both moods, and leave the scene in the mood named by -dojoMood (default Jade Morning).</summary>
        public static void PreviewBothMoods()
        {
            BuildAll();
            foreach (DojoMood mood in new[] { DojoMood.JadeMorning, DojoMood.CrimsonDusk })
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                SetMood(mood);
                RenderPreviews(mood + "_");
            }
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            SetMood(Enum.TryParse(Argument("-dojoMood"), out DojoMood final) ? final : DojoMood.JadeMorning);
        }

        /// <summary>Command-line helper: switch the kung fu scene to the mood named by -dojoMood and render it.</summary>
        public static void PreviewMood()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!Enum.TryParse(Argument("-dojoMood"), out DojoMood mood)) mood = DojoMood.Jianghu;
            SetMood(mood);
            RenderPreviews(mood + "_");
        }

        public static void SetMood(DojoMood mood)
        {
            if (!File.Exists(PrefabPath)) Generate(mood);
            else
            {
                var palette = DojoPalette.For(mood);
                MakeTextures(palette, out var paver, out var roof, out var sky);
                MakeMaterials(palette, paver, roof, sky);
                File.WriteAllText(MoodPath, mood.ToString());
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
            var scene = SceneManager.GetActiveScene();
            var root = FindRoot(scene);
            if (root)
            {
                ApplyAtmosphere(scene, root.transform, DojoPalette.For(mood));
                EditorSceneManager.MarkSceneDirty(scene);
                if (Application.isBatchMode) EditorSceneManager.SaveScene(scene);
            }
            Debug.Log("KUNGFU_MOOD_OK: " + mood);
        }

        public static DojoMood CurrentMood()
        {
            if (File.Exists(MoodPath) && Enum.TryParse(File.ReadAllText(MoodPath).Trim(), out DojoMood mood)) return mood;
            return DojoMood.JadeMorning;
        }

        // ---------- assets ----------

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static Texture2D SaveTexture(Texture2D source, string name, bool sky)
        {
            string path = Generated + "/Textures/" + name + ".png";
            File.WriteAllBytes(path, source.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(source);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = !sky;
            importer.wrapModeU = TextureWrapMode.Repeat;
            importer.wrapModeV = sky ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            importer.filterMode = sky ? FilterMode.Bilinear : FilterMode.Trilinear;
            importer.anisoLevel = sky ? 1 : 8;
            importer.textureCompression = sky ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void MakeTextures(DojoPalette palette, out Texture2D paver, out Texture2D roof, out Texture2D sky)
        {
            EnsureFolder(Generated + "/Textures");
            paver = SaveTexture(DojoTextures.Paver(), "Paver", false);
            roof = SaveTexture(DojoTextures.Roof(), "RoofTile", false);
            sky = SaveTexture(DojoTextures.Sky(palette), "Sky", true);
        }

        static Material LoadOrCreate(string path, Shader shader)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != shader) material.shader = shader;
            return material;
        }

        static void SetKeyword(Material material, string keyword, bool on)
        {
            if (on) material.EnableKeyword(keyword); else material.DisableKeyword(keyword);
        }

        static Dictionary<string, Material> MakeMaterials(DojoPalette palette, Texture2D paver, Texture2D roof, Texture2D sky)
        {
            EnsureFolder(Generated + "/Materials");
            Shader lit = Shader.Find("Universal Render Pipeline/Lit"), unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (!lit || !unlit) throw new InvalidOperationException("URP shaders were not found. This package needs the Universal Render Pipeline.");
            Shader surface = palette.realistic ? JianghuAtmosphere.SurfaceShader() : null;
            var result = new Dictionary<string, Material>();
            foreach (var pair in palette.materials)
            {
                MatSpec spec = pair.Value;
                bool natural = surface && spec.surface && !spec.unlit;
                var material = LoadOrCreate(Generated + "/Materials/" + pair.Key + ".mat", spec.unlit ? unlit : natural ? surface : lit);
                material.SetColor("_BaseColor", spec.color);
                Texture2D texture = spec.texture == "paver" ? paver : spec.texture == "roof" ? roof : null;
                material.SetTexture("_BaseMap", texture);
                material.SetTextureScale("_BaseMap", spec.tiling == Vector2.zero ? Vector2.one : spec.tiling);
                if (!spec.unlit)
                {
                    material.SetFloat("_Metallic", spec.metallic);
                    material.SetFloat("_Smoothness", spec.smoothness);
                    // The painted moods are matte and graphic: no sky reflections, highlights only on the metals.
                    // A realistic mood lets every surface catch the light.
                    bool shiny = spec.metallic > 0 || palette.realistic;
                    material.SetFloat("_SpecularHighlights", shiny ? 1 : 0);
                    SetKeyword(material, "_SPECULARHIGHLIGHTS_OFF", !shiny);
                    material.SetFloat("_EnvironmentReflections", palette.realistic ? 1 : 0);
                    SetKeyword(material, "_ENVIRONMENTREFLECTIONS_OFF", !palette.realistic);
                    if (natural)
                    {
                        material.SetFloat("_GrainScale", spec.grainScale);
                        material.SetVector("_GrainStretch", spec.grainStretch);
                        material.SetFloat("_GrainStrength", spec.grainStrength);
                        material.SetFloat("_Bump", spec.bump);
                        material.SetFloat("_Moss", spec.moss);
                        material.SetColor("_MossColor", spec.mossColor.a > 0 ? spec.mossColor : palette.mossColor);
                        material.SetFloat("_Wet", spec.wet);
                        material.SetFloat("_Puddles", spec.puddles);
                    }
                    bool glow = spec.emission > 0;
                    SetKeyword(material, "_EMISSION", glow);
                    material.SetColor("_EmissionColor", glow ? spec.color * spec.emission : Color.black);
                    material.globalIlluminationFlags = glow ? MaterialGlobalIlluminationFlags.RealtimeEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
                }
                EditorUtility.SetDirty(material);
                result[pair.Key] = material;
            }

            Shader panoramic = Shader.Find("Skybox/Panoramic");
            if (!panoramic) throw new InvalidOperationException("Skybox/Panoramic shader was not found.");
            var skyMaterial = LoadOrCreate(SkyMaterialPath, panoramic);
            skyMaterial.SetTexture("_MainTex", sky);
            skyMaterial.SetFloat("_Mapping", 1);
            skyMaterial.DisableKeyword("_MAPPING_6_FRAMES_LAYOUT");
            skyMaterial.SetFloat("_ImageType", 0);
            skyMaterial.SetFloat("_Exposure", palette.skyExposure > 0 ? palette.skyExposure : 1);
            skyMaterial.SetColor("_Tint", new Color(.5f, .5f, .5f, .5f));
            EditorUtility.SetDirty(skyMaterial);
            return result;
        }

        // ---------- prefab ----------

        class Assembly
        {
            public Dictionary<string, Material> materials;
            public Transform root;
            readonly Dictionary<string, Transform> groups = new Dictionary<string, Transform>();
            readonly Dictionary<string, KeyValuePair<Mesh, string[]>> meshes = new Dictionary<string, KeyValuePair<Mesh, string[]>>();

            public Transform Group(string name)
            {
                if (groups.TryGetValue(name, out var group)) return group;
                group = new GameObject(name).transform;
                group.SetParent(root, false);
                groups[name] = group;
                return group;
            }

            /// <summary>Saves a mesh asset once; later calls with the same name reuse it.</summary>
            public void Define(string name, Action<MB> draw)
            {
                var mb = new MB();
                draw(mb);
                Mesh built = mb.Build(name, out var keys);
                string path = Generated + "/Meshes/" + name + ".asset";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing)
                {
                    existing.Clear();
                    EditorUtility.CopySerialized(built, existing);
                    existing.name = name;
                    EditorUtility.SetDirty(existing);
                    UnityEngine.Object.DestroyImmediate(built);
                    built = existing;
                }
                else AssetDatabase.CreateAsset(built, path);
                meshes[name] = new KeyValuePair<Mesh, string[]>(built, keys);
            }

            public GameObject Place(string mesh, string group, Vector3 position, float yaw = 0, float scale = 1, bool castShadows = true, string label = null)
            {
                var entry = meshes[mesh];
                var go = new GameObject(label ?? mesh);
                go.transform.SetParent(Group(group), false);
                go.transform.localPosition = position;
                go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                go.transform.localScale = Vector3.one * scale;
                go.AddComponent<MeshFilter>().sharedMesh = entry.Key;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = entry.Value.Select(key => materials[key]).ToArray();
                renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                renderer.receiveShadows = castShadows;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                return go;
            }
        }

        /// <summary>Yaw that turns a prop's front (-Z) towards the middle of the courtyard.</summary>
        static float FaceCentre(Vector3 p) => Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg;

        static Vector3 Polar(float yawDegrees, float radius, float y = 0)
        {
            float a = yawDegrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a) * radius, y, Mathf.Cos(a) * radius);
        }

        /// <summary>
        /// True where the elephant or its follow camera can go. Nothing tall may stand here, or it
        /// would end up inside the elephant or in front of the lens.
        /// </summary>
        static bool InPerformanceZone(Vector3 p)
        {
            var flat = new Vector2(p.x, p.z);
            return flat.magnitude < RoamRadius + 2.5f || Vector2.Distance(flat, new Vector2(0, -CameraBack)) < RoamRadius + 3f;
        }

        /// <summary>Writes every generated asset and the prefab. Safe to run again: assets are updated in place.</summary>
        public static void Generate(DojoMood mood)
        {
            EnsureFolder(Generated + "/Meshes");
            EnsureFolder(RootFolder + "/Prefabs");
            var palette = DojoPalette.For(mood);
            MakeTextures(palette, out var paver, out var roof, out var sky);
            var materials = MakeMaterials(palette, paver, roof, sky);
            File.WriteAllText(MoodPath, mood.ToString());

            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var rootObject = new GameObject(RootName);
                SceneManager.MoveGameObjectToScene(rootObject, preview);
                var asm = new Assembly { materials = materials, root = rootObject.transform };
                var rng = new System.Random(20261124);
                float Rand(float min, float max) => min + (float)rng.NextDouble() * (max - min);

                // Courtyard
                asm.Define("Ground", mb => DojoShapes.Ground(mb, PlazaRadius, RoamRadius));
                asm.Place("Ground", "Courtyard", Vector3.zero, castShadows: false).GetComponent<MeshRenderer>().receiveShadows = true;
                asm.Define("Balustrade", mb =>
                {
                    const float step = 6;
                    bool Open(float yaw) => Mathf.Abs(Mathf.DeltaAngle(yaw, 0)) < 19 || Mathf.Abs(Mathf.DeltaAngle(yaw, 180)) < 8;
                    for (float yaw = 0; yaw < 360; yaw += step)
                    {
                        if (!Open(yaw)) using (mb.At(Polar(yaw, RailRadius), yaw)) DojoShapes.RailPost(mb);
                        float next = yaw + step, mid = yaw + step * .5f;
                        if (Open(yaw) || Open(next)) continue;
                        float length = 2 * RailRadius * Mathf.Sin(step * .5f * Mathf.Deg2Rad) - .38f;
                        using (mb.At(Polar(mid, RailRadius * Mathf.Cos(step * .5f * Mathf.Deg2Rad)), mid)) DojoShapes.RailSegment(mb, length);
                    }
                    mb.Box(new Vector3(0, -.01f, -36), new Vector3(6, .04f, 17), "stone");
                });
                asm.Place("Balustrade", "Courtyard", Vector3.zero);
                asm.Define("LanternPost", DojoShapes.LanternPost);
                for (float yaw = -120; yaw <= 120; yaw += 24)
                {
                    Vector3 p = Polar(yaw, RailRadius + .9f);
                    if (Mathf.Abs(yaw) < 20 || InPerformanceZone(p)) continue;
                    asm.Place("LanternPost", "Courtyard", p, FaceCentre(p));
                }

                // Hall, terrace and towers
                const float terraceFront = 35, terraceBack = 66, terraceHalfWidth = 29, terraceHeight = 4;
                asm.Define("TerraceAndStairs", mb => DojoShapes.TerraceAndStairs(mb, terraceFront, terraceBack, terraceHalfWidth, terraceHeight));
                asm.Place("TerraceAndStairs", "Hall", Vector3.zero);
                asm.Define("MainHall", DojoShapes.Hall);
                asm.Place("MainHall", "Hall", new Vector3(0, terraceHeight, 51));
                asm.Define("Pagoda", DojoShapes.Pagoda);
                asm.Place("Pagoda", "Hall", new Vector3(-21.5f, terraceHeight, 43), label: "Pagoda (left)");
                asm.Place("Pagoda", "Hall", new Vector3(21.5f, terraceHeight, 43), label: "Pagoda (right)");
                asm.Define("Gate", DojoShapes.Gate);
                asm.Place("Gate", "Hall", new Vector3(0, 0, -44), label: "Entrance gate");

                // Training equipment, all outside the elephant's ring
                asm.Define("WoodenDummy", DojoShapes.Dummy);
                foreach (float yaw in new[] { -45f, -38.5f, -32f, -25.5f })
                {
                    Vector3 p = Polar(yaw, 20.5f);
                    asm.Place("WoodenDummy", "Training equipment", p, FaceCentre(p), 1.25f);
                }
                asm.Define("PlumBlossomPoles", DojoShapes.PlumPoles);
                asm.Place("PlumBlossomPoles", "Training equipment", Polar(33, 21.5f), 33, 1.2f);
                asm.Define("WeaponRack", DojoShapes.WeaponRack);
                foreach (float yaw in new[] { -62f, 60f })
                {
                    Vector3 p = Polar(yaw, 22.5f);
                    asm.Place("WeaponRack", "Training equipment", p, FaceCentre(p), 1.2f);
                }
                asm.Define("Drum", DojoShapes.Drum);
                Vector3 drum = new Vector3(-10.2f, 0, 24.2f);
                asm.Place("Drum", "Training equipment", drum, FaceCentre(drum), 1.25f);
                asm.Define("Gong", DojoShapes.Gong);
                Vector3 gong = new Vector3(10.4f, 0, 24.2f);
                asm.Place("Gong", "Training equipment", gong, FaceCentre(gong), 1.2f);
                asm.Define("IncenseBurner", DojoShapes.Burner);
                asm.Place("IncenseBurner", "Training equipment", new Vector3(-4.6f, 0, 22.6f));
                asm.Place("IncenseBurner", "Training equipment", new Vector3(4.6f, 0, 22.6f));
                asm.Define("ArcheryTarget", DojoShapes.Target);
                foreach (float yaw in new[] { 78f, 86f, 94f })
                {
                    Vector3 p = Polar(yaw, 24.5f);
                    asm.Place("ArcheryTarget", "Training equipment", p, FaceCentre(p), 1.15f);
                }
                asm.Define("Sandbags", DojoShapes.Sandbags);
                Vector3 bags = Polar(-84, 23.5f);
                asm.Place("Sandbags", "Training equipment", bags, FaceCentre(bags), 1.15f);

                // Banners
                asm.Define("Banner", mb => DojoShapes.Banner(mb, 8));
                foreach (int side in new[] { -1, 1 })
                {
                    asm.Place("Banner", "Banners", new Vector3(side * 9.6f, 0, 28.6f), side > 0 ? 0 : 180);
                    asm.Place("Banner", "Banners", new Vector3(side * 14.5f, terraceHeight, 37.2f), side > 0 ? 0 : 180, .9f);
                    asm.Place("Banner", "Banners", new Vector3(side * 27.2f, terraceHeight, 37.2f), side > 0 ? 0 : 180, .9f);
                    foreach (float yaw in new[] { 52f, 74f, 100f })
                    {
                        Vector3 p = Polar(side * yaw, RailRadius + 3.2f);
                        if (!InPerformanceZone(p)) asm.Place("Banner", "Banners", p, FaceCentre(p) + 90, 1.05f);
                    }
                }

                // Trees
                for (int i = 0; i < 3; i++)
                {
                    int seed = 100 + i;
                    asm.Define("Pine" + i, mb => DojoShapes.Pine(mb, new System.Random(seed)));
                }
                for (int i = 0; i < 2; i++)
                {
                    int seed = 200 + i;
                    asm.Define("BlossomTree" + i, mb => DojoShapes.BlossomTree(mb, new System.Random(seed)));
                }
                asm.Define("Bamboo", mb => DojoShapes.Bamboo(mb, new System.Random(300)));
                asm.Place("BlossomTree0", "Trees", new Vector3(-17.5f, 0, 31.5f), 20, 1.5f);
                asm.Place("BlossomTree1", "Trees", new Vector3(17.5f, 0, 31.5f), 140, 1.5f);
                asm.Place("BlossomTree1", "Trees", new Vector3(-26.5f, terraceHeight, 52), 60, 1.3f);
                asm.Place("BlossomTree0", "Trees", new Vector3(26.5f, terraceHeight, 53), 200, 1.3f);
                int planted = 0;
                for (int attempt = 0; attempt < 200 && planted < 26; attempt++)
                {
                    Vector3 p = Polar(Rand(-180, 180), Rand(32, 68));
                    bool onTerrace = Mathf.Abs(p.x) < terraceHalfWidth + 3 && p.z > terraceFront - 12;
                    bool onPath = Mathf.Abs(p.x) < 6 && p.z < 0;
                    if (onTerrace || onPath || InPerformanceZone(p)) continue;
                    if (planted % 4 == 3) asm.Place("Bamboo", "Trees", p, Rand(0, 360), Rand(.9f, 1.3f));
                    else asm.Place("Pine" + planted % 3, "Trees", p, Rand(0, 360), Rand(1.3f, 2.1f));
                    planted++;
                }

                // Mountains: three rings, paler with distance
                var ringSpec = new[]
                {
                    new { name = "MountainsNear", rock = "rockA", moss = "mossA", count = 15, dMin = 120f, dMax = 165f, hMin = 55f, hMax = 105f, rMin = 13f, rMax = 22f, gap = 19f },
                    new { name = "MountainsMid", rock = "rockB", moss = "mossB", count = 20, dMin = 200f, dMax = 265f, hMin = 85f, hMax = 150f, rMin = 20f, rMax = 34f, gap = 14f },
                    new { name = "MountainsFar", rock = "rockC", moss = "mossC", count = 24, dMin = 320f, dMax = 400f, hMin = 120f, hMax = 210f, rMin = 32f, rMax = 54f, gap = 0f },
                };
                foreach (var ring in ringSpec)
                {
                    var spec = ring;
                    asm.Define(spec.name, mb =>
                    {
                        for (int i = 0; i < spec.count; i++)
                        {
                            float yaw = (i + Rand(.15f, .85f)) / spec.count * 360 - 180;
                            Vector3 foot = Polar(yaw, Rand(spec.dMin, spec.dMax), -14);
                            float height = Rand(spec.hMin, spec.hMax), radius = Rand(spec.rMin, spec.rMax);
                            // Leave a gap of open sky straight behind the hall, where the sun sits.
                            if (Mathf.Abs(yaw) < spec.gap) continue;
                            if (Mathf.Abs(yaw) < 16) height *= .45f;
                            DojoShapes.Karst(mb, foot, radius, height, rng, spec.rock, spec.moss);
                            int extra = rng.Next(0, 3);
                            for (int k = 0; k < extra; k++)
                            {
                                Vector3 beside = foot + new Vector3(Rand(-1, 1), 0, Rand(-1, 1)).normalized * radius * Rand(1.1f, 1.7f);
                                DojoShapes.Karst(mb, beside, radius * Rand(.45f, .75f), height * Rand(.4f, .75f), rng, spec.rock, spec.moss);
                            }
                        }
                    });
                    asm.Place(spec.name, "Mountains", Vector3.zero, castShadows: false);
                }

                // Sea of clouds below the plateau, with banks of mist and painted swirl clouds above
                asm.Define("CloudSea", mb => mb.Disc(new Vector3(0, -10, 0), 900, 48, "mist"));
                asm.Place("CloudSea", "Clouds", Vector3.zero, castShadows: false);
                asm.Define("CloudBank", DojoShapes.CloudPuff);
                for (int i = 0; i < 34; i++)
                {
                    Vector3 p = Polar(Rand(-180, 180), Rand(85, 300), Rand(-10, -7));
                    asm.Place("CloudBank", "Clouds", p, Rand(0, 360), Rand(1.2f, 3.4f), false);
                }
                asm.Define("SwirlCloud0", mb => DojoShapes.SwirlCloud(mb, 0));
                asm.Define("SwirlCloud1", mb => DojoShapes.SwirlCloud(mb, 1));
                float[] swirlYaw = { -52, -30, -11, 12, 31, 54, 80, -86, 130, -140 };
                for (int i = 0; i < swirlYaw.Length; i++)
                {
                    Vector3 p = Polar(swirlYaw[i] + Rand(-4, 4), Rand(230, 290), Rand(70, 135));
                    asm.Place("SwirlCloud" + i % 2, "Clouds", p, FaceCentre(p), Rand(11, 19), false);
                }

                PrefabUtility.SaveAsPrefabAsset(rootObject, PrefabPath);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("KUNGFU_GENERATE_OK: " + PrefabPath + " (" + palette.label + ")");
        }

        // ---------- scene ----------

        static IEnumerable<T> All<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<T>(true));

        static GameObject FindRoot(Scene scene) =>
            scene.IsValid() ? scene.GetRootGameObjects().FirstOrDefault(go => go.name == RootName) : null;

        static Camera FindCamera(Scene scene)
        {
            var loco = All<DigiPhant.DigiPhantLocomotion>(scene).FirstOrDefault();
            if (loco && loco.followCamera) return loco.followCamera;
            return All<Camera>(scene).FirstOrDefault(c => c.CompareTag("MainCamera")) ?? All<Camera>(scene).FirstOrDefault();
        }

        static Transform FindElephant(Scene scene)
        {
            var loco = All<DigiPhant.DigiPhantLocomotion>(scene).FirstOrDefault();
            if (loco && loco.travelRoot) return loco.travelRoot;
            var skinned = All<SkinnedMeshRenderer>(scene).FirstOrDefault();
            return skinned ? skinned.transform.root : null;
        }

        static Bounds ElephantBounds(Transform elephant)
        {
            var renderers = elephant.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(elephant.position + Vector3.up * 1.5f, new Vector3(3, 3, 5));
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            return bounds;
        }

        /// <summary>
        /// Places the prefab around the elephant, with the hall straight ahead of the camera, then
        /// applies the mood's sky, fog and light. Run again to refresh an existing training ground.
        /// </summary>
        static void Inject(Scene scene, bool frameCamera)
        {
            SceneManager.SetActiveScene(scene);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (!prefab) throw new InvalidOperationException("Prefab is missing: " + PrefabPath);
            Camera camera = FindCamera(scene);
            Transform elephant = FindElephant(scene);
            Vector3 centre = elephant ? elephant.position : Vector3.zero;

            Quaternion rotation;
            var old = FindRoot(scene);
            if (old)
            {
                rotation = old.transform.rotation;
                centre = old.transform.position;
                UnityEngine.Object.DestroyImmediate(old);
            }
            else
            {
                Vector3 forward = camera ? camera.transform.forward : Vector3.forward;
                forward.y = 0;
                rotation = forward.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(forward.normalized) : Quaternion.identity;
            }

            var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            root.name = RootName;
            root.transform.SetPositionAndRotation(centre, rotation);
            root.transform.SetAsFirstSibling();

            // The reference stage and its grid sit exactly where the courtyard floor is.
            foreach (var go in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject))
                if (StageObjects.Contains(go.name) && go.activeSelf) go.SetActive(false);

            if (camera)
            {
                camera.clearFlags = CameraClearFlags.Skybox;
                camera.farClipPlane = Mathf.Max(camera.farClipPlane, 1500);
                EditorUtility.SetDirty(camera);
            }
            ApplyAtmosphere(scene, root.transform, DojoPalette.For(CurrentMood()));
            if (frameCamera && !old) FrameCamera(true);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        static void ApplyAtmosphere(Scene scene, Transform root, DojoPalette palette)
        {
            SceneManager.SetActiveScene(scene);
            float yaw = root.eulerAngles.y;
            var sky = AssetDatabase.LoadAssetAtPath<Material>(SkyMaterialPath);
            if (sky)
            {
                // Skybox/Panoramic turns the picture the opposite way to a transform's yaw.
                sky.SetFloat("_Rotation", Mathf.Repeat(-yaw, 360));
                EditorUtility.SetDirty(sky);
                RenderSettings.skybox = sky;
            }
            RenderSettings.fog = true;
            RenderSettings.fogMode = palette.realistic ? FogMode.ExponentialSquared : FogMode.Linear;
            RenderSettings.fogDensity = palette.realistic ? palette.fogDensity : .01f;
            RenderSettings.fogColor = palette.fogColor;
            RenderSettings.fogStartDistance = palette.fogStart;
            RenderSettings.fogEndDistance = palette.fogEnd;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = palette.ambientSky;
            RenderSettings.ambientEquatorColor = palette.ambientEquator;
            RenderSettings.ambientGroundColor = palette.ambientGround;
            RenderSettings.reflectionIntensity = .35f;

            var lights = All<Light>(scene).Where(l => l.type == LightType.Directional).ToArray();
            var key = lights.FirstOrDefault(l => l.name == "Key Light") ?? lights.FirstOrDefault();
            if (key)
            {
                Vector3 fromLight = -(root.rotation * DojoPalette.Direction(palette.lightYaw, palette.lightElevation));
                key.transform.rotation = Quaternion.LookRotation(fromLight);
                key.color = palette.lightColor;
                key.intensity = palette.lightIntensity;
                key.shadows = LightShadows.Soft;
                key.shadowStrength = palette.shadowStrength;
                RenderSettings.sun = key;
                EditorUtility.SetDirty(key);
            }
            JianghuAtmosphere.Apply(scene, root, palette, key, FindElephant(scene));
        }

        /// <summary>
        /// Moves the follow camera. "Hero" is low and nearly level, so the hall and mountains fill
        /// the frame behind the elephant; the other choice is the starter's higher three-quarter view.
        /// The camera keeps looking the same way across the ground in both.
        /// </summary>
        static void FrameCamera(bool hero)
        {
            var scene = SceneManager.GetActiveScene();
            Camera camera = FindCamera(scene);
            Transform elephant = FindElephant(scene);
            if (!camera || !elephant) { Debug.LogWarning("Kung Fu: no camera or elephant found to frame."); return; }
            Bounds bounds = ElephantBounds(elephant);
            Vector3 forward = camera.transform.forward; forward.y = 0;
            forward = forward.sqrMagnitude > 1e-4f ? forward.normalized : Vector3.forward;
            float size = bounds.size.magnitude, height = bounds.size.y;
            Vector3 feet = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            if (hero)
            {
                camera.fieldOfView = 44;
                camera.transform.position = feet - forward * size * 1.5f + Vector3.up * height * .62f;
                camera.transform.rotation = Quaternion.LookRotation(feet + Vector3.up * height * .95f - camera.transform.position);
            }
            else
            {
                // Same numbers as DigiPhantSetup.CreateTemplate.
                Vector3 aim = bounds.center + Vector3.up * bounds.size.y * .05f;
                float tilt = Mathf.Asin(.5f / new Vector3(1.1f, .5f, 1.25f).magnitude);
                camera.fieldOfView = 38;
                camera.transform.position = aim + (-forward * Mathf.Cos(tilt) + Vector3.up * Mathf.Sin(tilt)) * size * 1.5f;
                camera.transform.LookAt(aim);
            }
            EditorUtility.SetDirty(camera);
            if (!Application.isPlaying) EditorSceneManager.MarkSceneDirty(scene);
        }

        // ---------- preview renders (command line) ----------

        static string Argument(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        /// <summary>Sets the mood named by -dojoMood (JadeMorning or CrimsonDusk) in the kung fu scene.</summary>
        public static void SetMoodFromArgs()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!Enum.TryParse(Argument("-dojoMood"), out DojoMood mood)) throw new ArgumentException("Pass -dojoMood JadeMorning or CrimsonDusk");
            SetMood(mood);
        }

        /// <summary>Renders the game camera and a few survey views to the folder given by -dojoOut.</summary>
        public static void RenderPreviews() => RenderPreviews(Argument("-dojoPrefix") ?? "");

        static void RenderPreviews(string prefix)
        {
            string output = Argument("-dojoOut") ?? "Temp/KungFuPreview";
            Directory.CreateDirectory(output);
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var root = FindRoot(scene);
            Camera main = FindCamera(scene);
            if (!root || !main) throw new InvalidOperationException("The kung fu scene has no training ground or camera.");
            bool wasAsync = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            // Outside Play mode nothing moves, so wind the mist and dust forward to how they look mid-scene.
            foreach (var particles in All<ParticleSystem>(scene)) particles.Simulate(40, true, true);
            try
            {
                Rect rect = main.rect;
                main.rect = new Rect(0, 0, 1, 1);
                // The first frame after a batch-mode load can draw with stale material data, so render one and discard it.
                Shot(main, null, 64, 64);
                Shot(main, Path.Combine(output, prefix + "game.png"), 1168, 900);
                main.rect = rect;

                var views = new[]
                {
                    new { name = "wide", from = new Vector3(0, 12, -40), to = new Vector3(0, 7, 30), fov = 55f },
                    new { name = "props", from = new Vector3(-2, 2.4f, 2), to = new Vector3(-12, 1.2f, 20), fov = 50f },
                    new { name = "right", from = new Vector3(-6, 3, -2), to = new Vector3(20, 1.5f, 12), fov = 55f },
                    new { name = "top", from = new Vector3(0, 120, 8), to = new Vector3(0, 0, 14), fov = 50f },
                    new { name = "reverse", from = new Vector3(0, 7, 30), to = new Vector3(0, 2, -30), fov = 55f },
                    new { name = "hall", from = new Vector3(6, 3, 12), to = new Vector3(0, 11, 48), fov = 50f },
                    new { name = "hero", from = new Vector3(5, 1.7f, -17), to = new Vector3(-1, 5.5f, 30), fov = 46f },
                    new { name = "low", from = new Vector3(-9, 1.1f, -9), to = new Vector3(4, 3.2f, 20), fov = 50f },
                };
                var temp = new GameObject("Kung Fu preview camera") { hideFlags = HideFlags.HideAndDontSave };
                var camera = temp.AddComponent<Camera>();
                camera.CopyFrom(main);
                camera.rect = new Rect(0, 0, 1, 1);
                JianghuAtmosphere.CopyCameraLook(main, camera);
                foreach (var view in views)
                {
                    camera.fieldOfView = view.fov;
                    camera.transform.position = root.transform.TransformPoint(view.from);
                    camera.transform.LookAt(root.transform.TransformPoint(view.to));
                    Shot(camera, Path.Combine(output, prefix + view.name + ".png"), 1280, 800);
                }
                UnityEngine.Object.DestroyImmediate(temp);
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = wasAsync;
            }
            Debug.Log("KUNGFU_PREVIEW_OK: " + output);
        }

        static void Shot(Camera camera, string path, int width, int height)
        {
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previous = camera.targetTexture;
            camera.targetTexture = target;
            camera.Render();
            camera.targetTexture = previous;
            var active = RenderTexture.active;
            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            RenderTexture.active = active;
            if (path != null) File.WriteAllBytes(path, image.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(image);
            RenderTexture.ReleaseTemporary(target);
        }
    }
}
