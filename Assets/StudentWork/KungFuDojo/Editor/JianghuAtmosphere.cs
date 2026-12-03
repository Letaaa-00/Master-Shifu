using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace MasterShifu.KungFuDojo
{
    /// <summary>
    /// Everything a realistic mood adds on top of the training ground: the pattern of light pools on
    /// the sun, the shafts that fall into them, drifting mist and dust, warm lantern lights,
    /// reflections for the wet stone, and the film-style colour grade.
    ///
    /// It all lives under one scene object, "Kung Fu Atmosphere", which a painted mood removes again.
    /// Nothing here has colliders or scripts, so the elephant walks straight through it.
    /// </summary>
    public static class JianghuAtmosphere
    {
        public const string RootName = "Kung Fu Atmosphere";
        const string Folder = "Assets/StudentWork/KungFuDojo/Generated/Jianghu";

        public static Shader SurfaceShader() => Find("MasterShifu/Jianghu Surface");

        static Shader Find(string name)
        {
            var shader = Shader.Find(name);
            if (!shader) throw new System.InvalidOperationException("Shader is missing: " + name + " (Assets/StudentWork/KungFuDojo/Shaders)");
            return shader;
        }

        static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder(Path.GetDirectoryName(Folder).Replace('\\', '/'), Path.GetFileName(Folder));
        }

        static Material Material(string name, Shader shader)
        {
            string path = Folder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != shader) material.shader = shader;
            EditorUtility.SetDirty(material);
            return material;
        }

        static GameObject Child(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        /// <summary>Gives a second camera the same post-processing as the game camera.</summary>
        public static void CopyCameraLook(Camera from, Camera to)
        {
            var source = from.GetUniversalAdditionalCameraData();
            var target = to.GetUniversalAdditionalCameraData();
            target.renderPostProcessing = source.renderPostProcessing;
            target.antialiasing = source.antialiasing;
            target.dithering = source.dithering;
        }

        public static void Apply(Scene scene, Transform ground, DojoPalette palette, Light key, Transform elephant)
        {
            var old = scene.GetRootGameObjects().FirstOrDefault(go => go.name == RootName);
            if (old) Object.DestroyImmediate(old);

            // The painted swirl clouds belong to the graphic moods; a realistic sky has its own cloud.
            foreach (Transform t in ground.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("SwirlCloud")) t.gameObject.SetActive(!palette.realistic);

            foreach (var camera in scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Camera>(true)))
            {
                var data = camera.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = palette.realistic;
                data.antialiasing = palette.realistic ? AntialiasingMode.SubpixelMorphologicalAntiAliasing : AntialiasingMode.None;
                data.dithering = palette.realistic;
                EditorUtility.SetDirty(data);
            }

            if (!palette.realistic)
            {
                if (key)
                {
                    key.cookie = null;
                    EditorUtility.SetDirty(key);
                }
                RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
                RenderSettings.reflectionIntensity = .35f;
                return;
            }

            EnsureFolder();
            var root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            root.transform.SetPositionAndRotation(ground.position, ground.rotation);
            root.transform.SetSiblingIndex(ground.GetSiblingIndex() + 1);

            if (key) LightPools(key, ground, palette);
            // A faint light from high in the open sky opposite the sun, so shadowed sides keep their shape.
            var fill = Child(root.transform, "Sky fill light").AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = palette.fillColor;
            fill.intensity = palette.fillIntensity;
            fill.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.LookRotation(-(ground.rotation * DojoPalette.Direction(palette.lightYaw + 172, 66)));
            LanternLights(root.transform, ground, palette);
            Reflections(root.transform, ground, elephant);
            if (key) Shafts(root.transform, key, ground, palette);
            Mist(root.transform, palette);
            Grade(root.transform, palette);
            // Kept as a prefab so the scene file only stores one small reference to all of this.
            PrefabUtility.SaveAsPrefabAssetAndConnect(root, Folder + "/KungFuAtmosphere.prefab", InteractionMode.AutomatedAction);
            AssetDatabase.SaveAssets();
        }

        // ---------- light ----------

        /// <summary>
        /// Puts the pool pattern on the sun. Unity projects it straight down the light, centred on
        /// the light's own position, so the light is parked above the courtyard centre.
        /// </summary>
        static void LightPools(Light key, Transform ground, DojoPalette palette)
        {
            string path = Folder + "/LightPools.png";
            var source = DojoTextures.LightPools(palette);
            File.WriteAllBytes(path, source.EncodeToPNG());
            Object.DestroyImmediate(source);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = false;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();

            key.transform.position = ground.position - key.transform.forward * 90;
            key.cookie = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var data = key.GetUniversalAdditionalLightData();
            data.lightCookieSize = Vector2.one * palette.poolTile;
            data.lightCookieOffset = Vector2.zero;
            EditorUtility.SetDirty(data);
            EditorUtility.SetDirty(key);
        }

        static void PointLight(Transform parent, string name, Vector3 position, Color color, float intensity, float range)
        {
            var light = Child(parent, name).AddComponent<Light>();
            light.transform.position = position;
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
        }

        /// <summary>A warm light in every lantern, at the hall doors and over the incense burners.</summary>
        static void LanternLights(Transform root, Transform ground, DojoPalette palette)
        {
            var group = Child(root, "Lantern lights").transform;
            foreach (Transform t in ground.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "LanternPost")
                    PointLight(group, "Lantern", t.TransformPoint(0, 2.75f, -1.25f), palette.lanternLight, palette.lanternIntensity, palette.lanternRange);
                else if (t.name == "IncenseBurner")
                    PointLight(group, "Burner embers", t.TransformPoint(0, 1.9f, 0), palette.lanternLight, palette.lanternIntensity * .45f, 6);
            }
            PointLight(group, "Hall doorway", ground.TransformPoint(0, 8.5f, 40.5f), palette.lanternLight, palette.lanternIntensity * 9, 26);
            foreach (int side in new[] { -1, 1 })
                PointLight(group, "Pagoda glow", ground.TransformPoint(side * 21.5f, 8, 38), palette.lanternLight, palette.lanternIntensity * 3, 15);
        }

        /// <summary>
        /// Photographs the surroundings from the courtyard into a cube map, so wet stone and metal
        /// reflect the real sky and buildings. The elephant steps out of the picture while it's taken.
        /// </summary>
        static void Reflections(Transform root, Transform ground, Transform elephant)
        {
            string path = Folder + "/Reflection.exr";
            var probeObject = Child(root, "Reflection capture");
            probeObject.transform.position = ground.TransformPoint(0, 1.6f, 0);
            var probe = probeObject.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Custom;
            probe.resolution = 256;
            probe.hdr = true;
            probe.size = Vector3.one * 2000;
            probe.nearClipPlane = .3f;
            probe.farClipPlane = 1500;
            probe.clearFlags = ReflectionProbeClearFlags.Skybox;

            bool hidden = elephant && elephant.gameObject.activeSelf;
            if (hidden) elephant.gameObject.SetActive(false);
            bool baked = false;
            try { baked = Lightmapping.BakeReflectionProbe(probe, path); }
            catch (System.Exception e) { Debug.LogWarning("Kung Fu: reflection capture failed: " + e.Message); }
            if (hidden) elephant.gameObject.SetActive(true);
            Object.DestroyImmediate(probeObject);

            var cube = baked ? AssetDatabase.LoadAssetAtPath<Texture>(path) : null;
            if (cube)
            {
                RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
                RenderSettings.customReflectionTexture = cube;
                RenderSettings.reflectionIntensity = 1;
                Debug.Log("KUNGFU_REFLECTION_OK");
            }
            else
            {
                RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
                RenderSettings.reflectionIntensity = .6f;
                Debug.LogWarning("KUNGFU_REFLECTION_SKIPPED: wet surfaces will reflect the plain sky.");
            }
        }

        // ---------- air ----------

        /// <summary>One shaft of light for every pool that lands on or near the courtyard.</summary>
        static void Shafts(Transform root, Light key, Transform ground, DojoPalette palette)
        {
            const float length = 80;
            string meshPath = Folder + "/LightShaft.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (!mesh)
            {
                var mb = new DojoMeshBuilder();
                mb.Cyl(Vector3.zero, 1, 1, 1, 28, "shaft", false);
                mesh = mb.Build("LightShaft", out _);
                AssetDatabase.CreateAsset(mesh, meshPath);
            }

            var group = Child(root, "Light shafts").transform;
            Shader shader = Find("MasterShifu/Jianghu Light Shaft");
            Vector3 forward = key.transform.forward;
            int count = 0;
            foreach (Vector4 pool in palette.lightPools)
            {
                // The same projection Unity uses for the pool pattern: across the light, then down its direction to the ground.
                Vector3 across = key.transform.position + key.transform.right * pool.x + key.transform.up * pool.y;
                float t = (ground.position.y - across.y) / forward.y;
                Vector3 landing = across + forward * t;
                Vector3 local = ground.InverseTransformPoint(landing);
                if (new Vector2(local.x, local.z).magnitude > 62) continue;

                var material = Material("LightShaft" + count, shader);
                material.SetColor("_Color", palette.shaftColor);
                material.SetFloat("_Strength", palette.shaftStrength * pool.w);
                material.SetFloat("_Seed", count * 7.31f);

                var shaft = Child(group, "Shaft " + (count + 1));
                shaft.transform.position = landing + forward * 1.5f;
                shaft.transform.rotation = Quaternion.FromToRotation(Vector3.up, -forward);
                shaft.transform.localScale = new Vector3(pool.z * .82f, length, pool.z * .82f);
                shaft.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = shaft.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                count++;
            }
        }

        static ParticleSystem Particles(Transform parent, string name, Material material, Vector3 localPosition)
        {
            var go = Child(parent, name);
            go.transform.localPosition = localPosition;
            var system = go.AddComponent<ParticleSystem>();
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            var main = system.main;
            main.loop = true;
            main.prewarm = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0;
            main.gravityModifier = 0;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            return system;
        }

        static Gradient FadeInOut(float peak = 1)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(peak, .25f), new GradientAlphaKey(peak, .7f), new GradientAlphaKey(0, 1) });
            return gradient;
        }

        static void Mist(Transform root, DojoPalette palette)
        {
            Shader shader = Find("MasterShifu/Jianghu Mist");
            var group = Child(root, "Mist and dust").transform;

            // Low banks of mist sliding across the courtyard.
            var mistMaterial = Material("Mist", shader);
            mistMaterial.SetColor("_Color", Color.white);
            mistMaterial.SetFloat("_Glow", 0);
            mistMaterial.SetFloat("_SoftDistance", 3.5f);
            mistMaterial.SetFloat("_NearFade", 9);
            mistMaterial.renderQueue = 3000;
            var mist = Particles(group, "Ground mist", mistMaterial, new Vector3(0, 1.4f, 6));
            var main = mist.main;
            main.maxParticles = 150;
            main.startLifetime = new ParticleSystem.MinMaxCurve(22, 36);
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(16, 30);
            main.startSizeY = new ParticleSystem.MinMaxCurve(3.5f, 7);
            main.startSizeZ = 1;
            Color mistColor = palette.mistColor;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(mistColor.r, mistColor.g, mistColor.b, palette.mistOpacity * .55f),
                new Color(mistColor.r, mistColor.g, mistColor.b, palette.mistOpacity));
            var emission = mist.emission;
            emission.rateOverTime = 4.5f;
            var shape = mist.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(110, 1.6f, 110);
            var velocity = mist.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(.25f, .7f);
            velocity.y = new ParticleSystem.MinMaxCurve(-.02f, .05f);
            velocity.z = new ParticleSystem.MinMaxCurve(-.15f, .15f);
            var fade = mist.colorOverLifetime;
            fade.enabled = true;
            fade.color = FadeInOut();

            // Dust and pollen that catch the light.
            var dustMaterial = Material("Dust", shader);
            dustMaterial.SetColor("_Color", Color.white);
            dustMaterial.SetFloat("_Glow", 1);
            dustMaterial.SetFloat("_SoftDistance", .3f);
            dustMaterial.SetFloat("_NearFade", 1.2f);
            dustMaterial.renderQueue = 3030;
            var dust = Particles(group, "Dust in the light", dustMaterial, new Vector3(0, 6, 4));
            main = dust.main;
            main.maxParticles = 900;
            main.startLifetime = new ParticleSystem.MinMaxCurve(9, 16);
            main.startSize = new ParticleSystem.MinMaxCurve(.02f, .055f);
            // Never smaller than about two pixels, or far specks blink on and off as the camera moves.
            dust.GetComponent<ParticleSystemRenderer>().minParticleSize = .0022f;
            Color mote = palette.moteColor;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(mote.r, mote.g, mote.b, .25f), new Color(mote.r, mote.g, mote.b, .8f));
            emission = dust.emission;
            emission.rateOverTime = 70;
            shape = dust.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(72, 12, 72);
            velocity = dust.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-.12f, .22f);
            velocity.y = new ParticleSystem.MinMaxCurve(-.10f, .06f);
            velocity.z = new ParticleSystem.MinMaxCurve(-.12f, .12f);
            fade = dust.colorOverLifetime;
            fade.enabled = true;
            fade.color = FadeInOut();

            // Thin smoke rising from the two incense burners in front of the hall.
            var smokeMaterial = Material("IncenseSmoke", shader);
            smokeMaterial.SetColor("_Color", Color.white);
            smokeMaterial.SetFloat("_Glow", 0);
            smokeMaterial.SetFloat("_SoftDistance", .6f);
            smokeMaterial.SetFloat("_NearFade", 2.5f);
            smokeMaterial.renderQueue = 3010;
            foreach (int side in new[] { -1, 1 })
            {
                var smoke = Particles(group, "Incense smoke", smokeMaterial, new Vector3(side * 4.6f, 2.2f, 22.6f));
                main = smoke.main;
                main.maxParticles = 60;
                main.startLifetime = new ParticleSystem.MinMaxCurve(7, 10);
                main.startSize = new ParticleSystem.MinMaxCurve(.35f, .6f);
                main.startColor = new Color(.78f, .82f, .80f, .22f);
                emission = smoke.emission;
                emission.rateOverTime = 5;
                shape = smoke.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = .12f;
                velocity = smoke.velocityOverLifetime;
                velocity.enabled = true;
                velocity.space = ParticleSystemSimulationSpace.World;
                velocity.x = new ParticleSystem.MinMaxCurve(.05f, .30f);
                velocity.y = new ParticleSystem.MinMaxCurve(.55f, .85f);
                velocity.z = new ParticleSystem.MinMaxCurve(-.10f, .10f);
                var size = smoke.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .5f, 1, 5));
                fade = smoke.colorOverLifetime;
                fade.enabled = true;
                fade.color = FadeInOut();
            }
        }

        // ---------- lens ----------

        /// <summary>The film look: filmic contrast, glow on bright things, cool shadows, a little grain.</summary>
        static void Grade(Transform root, DojoPalette palette)
        {
            string path = Folder + "/JianghuGrade.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (!profile)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            foreach (var component in profile.components.ToArray()) Object.DestroyImmediate(component, true);
            profile.components.Clear();

            T Add<T>() where T : VolumeComponent
            {
                var component = profile.Add<T>(true);
                component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(component, profile);
                return component;
            }

            Add<Tonemapping>().mode.value = TonemappingMode.ACES;

            var bloom = Add<Bloom>();
            bloom.threshold.value = .95f;
            bloom.intensity.value = palette.bloomIntensity;
            bloom.scatter.value = .74f;
            bloom.tint.value = palette.bloomTint;
            bloom.highQualityFiltering.value = true;

            var vignette = Add<Vignette>();
            vignette.intensity.value = palette.gradeVignette;
            vignette.smoothness.value = .5f;

            var adjust = Add<ColorAdjustments>();
            adjust.postExposure.value = palette.gradeExposure;
            adjust.contrast.value = palette.gradeContrast;
            adjust.saturation.value = palette.gradeSaturation;

            var split = Add<SplitToning>();
            split.shadows.value = palette.gradeShadows;
            split.highlights.value = palette.gradeHighlights;
            split.balance.value = palette.gradeBalance;

            var white = Add<WhiteBalance>();
            white.temperature.value = palette.gradeTemperature;
            white.tint.value = palette.gradeTint;

            var grain = Add<FilmGrain>();
            grain.type.value = FilmGrainLookup.Thin1;
            grain.intensity.value = .26f;
            grain.response.value = .7f;

            EditorUtility.SetDirty(profile);
            var volume = Child(root, "Colour grade").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10;
            volume.sharedProfile = profile;
        }
    }
}
