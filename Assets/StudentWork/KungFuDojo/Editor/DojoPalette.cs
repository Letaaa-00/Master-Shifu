using System.Collections.Generic;
using UnityEngine;

namespace MasterShifu.KungFuDojo
{
    public enum DojoMood { JadeMorning, CrimsonDusk, Jianghu, JianghuSunset }

    /// <summary>How one named material looks in a mood.</summary>
    public struct MatSpec
    {
        public Color color;
        public bool unlit;
        public float emission;   // multiplies the colour; 0 = no glow
        public float metallic;
        public float smoothness;
        public string texture;   // "paver", "roof" or null
        public Vector2 tiling;

        public static MatSpec Lit(float r, float g, float b) => new MatSpec { color = new Color(r, g, b), tiling = Vector2.one };
        public static MatSpec Flat(float r, float g, float b) => new MatSpec { color = new Color(r, g, b), unlit = true, tiling = Vector2.one };
        public MatSpec Glow(float amount) { emission = amount; return this; }
        public MatSpec Metal(float m, float s) { metallic = m; smoothness = s; return this; }
        public MatSpec Tex(string name, float tileX = 1, float tileY = 1) { texture = name; tiling = new Vector2(tileX, tileY); return this; }

        // The fields below only matter in a realistic mood, where the surface shader draws the material.
        public bool surface;
        public float grainScale, grainStrength, bump, moss, wet, puddles;
        public Vector3 grainStretch;
        public Color mossColor;   // alpha 0 = use the palette's moss colour

        /// <summary>Rough natural surface: scale is grain size (bigger number = finer), strength its contrast.</summary>
        public MatSpec Grain(float scale = 1, float strength = .5f, float bumpiness = .6f)
        {
            surface = true; grainScale = scale; grainStrength = strength; bump = bumpiness;
            if (grainStretch == Vector3.zero) grainStretch = Vector3.one;
            return this;
        }
        /// <summary>Long fibres running up the object, like planks and posts.</summary>
        public MatSpec Fibres() { grainStretch = new Vector3(5, .45f, 5); return this; }
        public MatSpec Moss(float amount) { moss = amount; return this; }
        public MatSpec MossTint(float r, float g, float b) { mossColor = new Color(r, g, b, 1); return this; }
        public MatSpec Wet(float amount, float puddleAmount = 0) { wet = amount; puddles = puddleAmount; return this; }
        public MatSpec Gloss(float amount) { smoothness = amount; return this; }
    }

    /// <summary>Colours, light and sky for one mood. Directions are in the training ground's own space, where +Z points at the hall.</summary>
    public class DojoPalette
    {
        public DojoMood mood;
        public string label;
        public readonly Dictionary<string, MatSpec> materials = new Dictionary<string, MatSpec>();

        public Color skyTop, skyMid, skyHorizon, skyBelow, skyCloud;
        public float cloudAmount;
        public Color sunColor;
        public float sunYaw, sunElevation;       // where the sun sits in the painted sky
        public float sunDiscDegrees;             // 0 = glow only
        public float sunGlowDegrees, sunGlowStrength;

        public Color fogColor;
        public float fogStart, fogEnd;
        public Color ambientSky, ambientEquator, ambientGround;
        public Color lightColor;
        public float lightIntensity, lightYaw, lightElevation; // direction the light comes FROM
        public float shadowStrength;

        // Realistic moods only (Jianghu): thick fog, cloud cover, pools of light and drifting mist.
        public bool realistic;
        public float fogDensity;
        public Color mossColor;
        public float skyOvercast;
        public Color skyCloudDark;
        public float poolTile;                 // metres before the pattern of light pools repeats
        public float poolFloor;                // how much sun reaches the ground between pools (0-1)
        public Vector4[] lightPools;           // x, y: metres across the light from the courtyard centre; z: radius; w: brightness
        public Color shaftColor;
        public float shaftStrength;
        public Color mistColor;
        public float mistOpacity;
        public Color moteColor;
        public Color lanternLight;
        public float lanternIntensity, lanternRange;
        public float skyExposure;              // above 1 lets the sun and its glow bloom
        public Color fillColor;                // faint light from the sky opposite the sun
        public float fillIntensity;
        public Color gradeShadows, gradeHighlights, bloomTint;   // the film look
        public float gradeBalance, gradeTemperature, gradeTint, gradeSaturation, gradeExposure, gradeContrast, gradeVignette, bloomIntensity;

        public static Vector3 Direction(float yawDegrees, float elevationDegrees)
        {
            float y = yawDegrees * Mathf.Deg2Rad, e = elevationDegrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(y) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Cos(y) * Mathf.Cos(e));
        }

        public static DojoPalette For(DojoMood mood) =>
            mood == DojoMood.CrimsonDusk ? CrimsonDusk() : mood == DojoMood.Jianghu ? Jianghu() :
            mood == DojoMood.JianghuSunset ? JianghuSunset() : JadeMorning();

        /// <summary>Misty green peaks, jade roofs and warm morning light.</summary>
        static DojoPalette JadeMorning()
        {
            var p = new DojoPalette
            {
                mood = DojoMood.JadeMorning, label = "Jade Morning",
                skyTop = new Color(.14f, .50f, .52f), skyMid = new Color(.62f, .84f, .62f),
                skyHorizon = new Color(.99f, .93f, .68f), skyBelow = new Color(.98f, .95f, .80f),
                skyCloud = new Color(1f, .98f, .86f), cloudAmount = .55f,
                sunColor = new Color(1f, .97f, .78f), sunYaw = 0, sunElevation = 16,
                sunDiscDegrees = 0, sunGlowDegrees = 34, sunGlowStrength = .6f,
                fogColor = new Color(.97f, .93f, .72f), fogStart = 70, fogEnd = 560,
                ambientSky = new Color(.60f, .76f, .72f), ambientEquator = new Color(.80f, .76f, .58f),
                ambientGround = new Color(.42f, .38f, .28f),
                lightColor = new Color(1f, .94f, .78f), lightIntensity = 1.7f, lightYaw = -142, lightElevation = 40,
                shadowStrength = .7f,
            };
            var m = p.materials;
            m["paver"] = MatSpec.Lit(.88f, .80f, .66f).Tex("paver", 1 / 6f, 1 / 6f);
            m["stone"] = MatSpec.Lit(.80f, .75f, .64f);
            m["stoneDark"] = MatSpec.Lit(.56f, .52f, .45f);
            m["wood"] = MatSpec.Lit(.52f, .33f, .18f);
            m["woodDark"] = MatSpec.Lit(.30f, .18f, .10f);
            m["woodLight"] = MatSpec.Lit(.78f, .60f, .38f);
            m["red"] = MatSpec.Lit(.74f, .13f, .10f);
            m["redDark"] = MatSpec.Lit(.46f, .08f, .07f);
            m["gold"] = MatSpec.Lit(.96f, .72f, .20f).Metal(.35f, .45f);
            m["roof"] = MatSpec.Lit(.10f, .58f, .47f).Tex("roof");
            m["soffit"] = MatSpec.Lit(.66f, .20f, .12f);
            m["beam"] = MatSpec.Lit(.10f, .36f, .44f);
            m["plaster"] = MatSpec.Lit(.93f, .87f, .74f);
            m["paper"] = MatSpec.Lit(1f, .86f, .52f).Glow(.55f);
            m["lantern"] = MatSpec.Lit(.96f, .22f, .10f).Glow(.5f);
            m["pine"] = MatSpec.Lit(.13f, .38f, .26f);
            m["pineLight"] = MatSpec.Lit(.24f, .52f, .30f);
            m["bamboo"] = MatSpec.Lit(.48f, .64f, .26f);
            m["bambooLeaf"] = MatSpec.Lit(.30f, .54f, .22f);
            m["blossom"] = MatSpec.Lit(.98f, .60f, .68f);
            m["blossomLight"] = MatSpec.Lit(1f, .82f, .84f);
            m["trunk"] = MatSpec.Lit(.28f, .19f, .14f);
            m["grass"] = MatSpec.Lit(.40f, .58f, .33f);
            m["cliff"] = MatSpec.Lit(.52f, .54f, .45f);
            m["rockA"] = MatSpec.Lit(.34f, .50f, .44f);
            m["mossA"] = MatSpec.Lit(.20f, .47f, .31f);
            m["rockB"] = MatSpec.Lit(.48f, .63f, .57f);
            m["mossB"] = MatSpec.Lit(.37f, .60f, .46f);
            m["rockC"] = MatSpec.Lit(.66f, .78f, .70f);
            m["mossC"] = MatSpec.Lit(.58f, .75f, .62f);
            m["cloud"] = MatSpec.Flat(1f, .995f, .95f);
            m["cloudOutline"] = MatSpec.Flat(.92f, .76f, .42f);
            m["mist"] = MatSpec.Flat(.99f, .96f, .82f);
            m["emblemA"] = MatSpec.Lit(.12f, .42f, .36f);
            m["emblemB"] = MatSpec.Lit(.94f, .88f, .72f);
            m["bronze"] = MatSpec.Lit(.36f, .30f, .17f).Metal(.4f, .4f);
            m["metal"] = MatSpec.Lit(.76f, .77f, .78f).Metal(.6f, .55f);
            m["canvas"] = MatSpec.Lit(.82f, .73f, .55f);
            m["rope"] = MatSpec.Lit(.62f, .50f, .30f);
            m["drumSkin"] = MatSpec.Lit(.93f, .86f, .70f);
            return p;
        }

        /// <summary>Red sky, low sun behind the hall and dark silhouettes, after the painted scroll look.</summary>
        static DojoPalette CrimsonDusk()
        {
            var p = new DojoPalette
            {
                mood = DojoMood.CrimsonDusk, label = "Crimson Dusk",
                skyTop = new Color(.32f, .03f, .08f), skyMid = new Color(.84f, .15f, .08f),
                skyHorizon = new Color(1f, .62f, .13f), skyBelow = new Color(.93f, .42f, .10f),
                skyCloud = new Color(1f, .50f, .12f), cloudAmount = .75f,
                sunColor = new Color(1f, .93f, .60f), sunYaw = 0, sunElevation = 20,
                sunDiscDegrees = 8.5f, sunGlowDegrees = 17, sunGlowStrength = .7f,
                fogColor = new Color(.96f, .50f, .12f), fogStart = 45, fogEnd = 430,
                ambientSky = new Color(.58f, .20f, .16f), ambientEquator = new Color(.80f, .38f, .16f),
                ambientGround = new Color(.32f, .09f, .06f),
                lightColor = new Color(1f, .58f, .24f), lightIntensity = 2.1f, lightYaw = -16, lightElevation = 19,
                shadowStrength = .8f,
            };
            var m = p.materials;
            m["paver"] = MatSpec.Lit(.66f, .32f, .19f).Tex("paver", 1 / 6f, 1 / 6f);
            m["stone"] = MatSpec.Lit(.44f, .20f, .14f);
            m["stoneDark"] = MatSpec.Lit(.26f, .10f, .08f);
            m["wood"] = MatSpec.Lit(.24f, .10f, .06f);
            m["woodDark"] = MatSpec.Lit(.13f, .05f, .04f);
            m["woodLight"] = MatSpec.Lit(.44f, .22f, .11f);
            m["red"] = MatSpec.Lit(.56f, .07f, .06f);
            m["redDark"] = MatSpec.Lit(.26f, .04f, .04f);
            m["gold"] = MatSpec.Lit(1f, .66f, .15f).Metal(.2f, .4f).Glow(.3f);
            m["roof"] = MatSpec.Lit(.15f, .05f, .07f).Tex("roof");
            m["soffit"] = MatSpec.Lit(.22f, .04f, .04f);
            m["beam"] = MatSpec.Lit(.20f, .05f, .06f);
            m["plaster"] = MatSpec.Lit(.46f, .18f, .12f);
            m["paper"] = MatSpec.Lit(1f, .76f, .26f).Glow(1.6f);
            m["lantern"] = MatSpec.Lit(1f, .36f, .10f).Glow(1.5f);
            m["pine"] = MatSpec.Lit(.11f, .06f, .06f);
            m["pineLight"] = MatSpec.Lit(.20f, .08f, .06f);
            m["bamboo"] = MatSpec.Lit(.18f, .10f, .06f);
            m["bambooLeaf"] = MatSpec.Lit(.14f, .07f, .05f);
            m["blossom"] = MatSpec.Lit(.84f, .22f, .16f);
            m["blossomLight"] = MatSpec.Lit(.98f, .44f, .20f);
            m["trunk"] = MatSpec.Lit(.09f, .04f, .04f);
            m["grass"] = MatSpec.Lit(.32f, .11f, .07f);
            m["cliff"] = MatSpec.Lit(.21f, .07f, .06f);
            m["rockA"] = MatSpec.Flat(.20f, .03f, .06f);
            m["mossA"] = MatSpec.Flat(.15f, .02f, .05f);
            m["rockB"] = MatSpec.Flat(.44f, .07f, .07f);
            m["mossB"] = MatSpec.Flat(.37f, .05f, .06f);
            m["rockC"] = MatSpec.Flat(.70f, .16f, .08f);
            m["mossC"] = MatSpec.Flat(.63f, .13f, .08f);
            m["cloud"] = MatSpec.Flat(1f, .80f, .38f);
            m["cloudOutline"] = MatSpec.Flat(.48f, .06f, .06f);
            m["mist"] = MatSpec.Flat(.98f, .56f, .14f);
            m["emblemA"] = MatSpec.Lit(.50f, .08f, .06f);
            m["emblemB"] = MatSpec.Lit(.96f, .64f, .22f);
            m["bronze"] = MatSpec.Lit(.20f, .10f, .06f).Metal(.4f, .4f);
            m["metal"] = MatSpec.Lit(.60f, .40f, .30f).Metal(.6f, .55f);
            m["canvas"] = MatSpec.Lit(.50f, .26f, .16f);
            m["rope"] = MatSpec.Lit(.36f, .18f, .10f);
            m["drumSkin"] = MatSpec.Lit(.80f, .50f, .28f);
            return p;
        }

        /// <summary>
        /// 江湖: a realistic, rain-soaked mountain temple. Heavy cloud with one break in it, so the sun
        /// reaches the courtyard as a few shafts and pools of light; everything else sits in cool
        /// green-grey mist, with moss on the stone and warm lanterns in the gloom.
        /// </summary>
        static DojoPalette Jianghu()
        {
            var p = new DojoPalette
            {
                mood = DojoMood.Jianghu, label = "Jianghu", realistic = true,
                skyTop = new Color(.20f, .27f, .27f), skyMid = new Color(.50f, .58f, .54f),
                skyHorizon = new Color(.42f, .50f, .46f), skyBelow = new Color(.42f, .50f, .46f),
                skyCloud = new Color(.72f, .80f, .76f), skyCloudDark = new Color(.14f, .19f, .19f),
                cloudAmount = 0, skyOvercast = .92f,
                sunColor = new Color(.93f, 1f, .96f), sunYaw = -24, sunElevation = 56,
                sunDiscDegrees = 0, sunGlowDegrees = 21, sunGlowStrength = 1.15f,
                fogColor = new Color(.42f, .50f, .46f), fogDensity = .0072f, fogStart = 0, fogEnd = 400,
                ambientSky = new Color(.31f, .39f, .37f), ambientEquator = new Color(.19f, .24f, .22f),
                ambientGround = new Color(.08f, .10f, .08f),
                lightColor = new Color(.96f, .99f, .93f), lightIntensity = 2.6f, lightYaw = -24, lightElevation = 56,
                shadowStrength = .93f,
                mossColor = new Color(.19f, .31f, .10f),
                poolTile = 150, poolFloor = .20f,
                lightPools = new[]
                {
                    new Vector4(0, 0, 7.5f, .72f),          // centre of the courtyard, where the elephant starts
                    new Vector4(-17, 13, 4.6f, .9f), new Vector4(16, -10, 4.2f, .85f), new Vector4(-9, -22, 5.2f, .9f),
                    new Vector4(24, 17, 5.5f, 1f), new Vector4(-31, -6, 5.8f, .9f), new Vector4(9, 31, 4.4f, .8f),
                    new Vector4(37, -24, 6.5f, .9f), new Vector4(-22, 38, 6f, .85f), new Vector4(-48, 24, 7f, .8f),
                    new Vector4(52, 8, 6f, .8f), new Vector4(4, -52, 7f, .85f), new Vector4(-44, -44, 8f, .8f),
                    new Vector4(44, 50, 8f, .8f), new Vector4(-64, -12, 6f, .7f), new Vector4(66, -52, 9f, .8f),
                },
                shaftColor = new Color(.82f, .96f, .86f), shaftStrength = .30f,
                mistColor = new Color(.66f, .76f, .71f), mistOpacity = .14f,
                moteColor = new Color(1f, .96f, .82f),
                lanternLight = new Color(1f, .56f, .24f), lanternIntensity = 26, lanternRange = 12,
                skyExposure = 1, fillColor = new Color(.58f, .72f, .70f), fillIntensity = .42f,
                gradeShadows = new Color(.42f, .53f, .52f), gradeHighlights = new Color(.56f, .53f, .46f), gradeBalance = -20,
                gradeTemperature = -3, gradeTint = -4, gradeSaturation = -8, gradeExposure = .3f, gradeContrast = 14, gradeVignette = .36f,
                bloomTint = new Color(.86f, .96f, 1f), bloomIntensity = .85f,
            };
            var m = p.materials;
            m["paver"] = MatSpec.Lit(.40f, .40f, .38f).Tex("paver", 1 / 6f, 1 / 6f).Gloss(.30f).Grain(1.6f, .7f, .9f).Moss(.34f).Wet(.55f, .9f);
            m["stone"] = MatSpec.Lit(.44f, .43f, .40f).Gloss(.22f).Grain(1.4f, .7f, 1f).Moss(.46f).Wet(.3f);
            m["stoneDark"] = MatSpec.Lit(.22f, .22f, .21f).Gloss(.25f).Grain(1.6f, .7f, 1f).Moss(.40f).Wet(.4f);
            m["wood"] = MatSpec.Lit(.27f, .17f, .10f).Gloss(.22f).Fibres().Grain(1.2f, .8f, 1.1f).Moss(.14f).Wet(.3f);
            m["woodDark"] = MatSpec.Lit(.13f, .085f, .06f).Gloss(.22f).Fibres().Grain(1.2f, .8f, 1.1f).Moss(.12f).Wet(.3f);
            m["woodLight"] = MatSpec.Lit(.42f, .31f, .19f).Gloss(.2f).Fibres().Grain(1.2f, .75f, 1f).Moss(.10f).Wet(.25f);
            m["red"] = MatSpec.Lit(.40f, .06f, .05f).Gloss(.42f).Fibres().Grain(1f, .55f, .5f).Moss(.07f).Wet(.35f);
            m["redDark"] = MatSpec.Lit(.22f, .04f, .035f).Gloss(.35f).Fibres().Grain(1f, .55f, .5f).Moss(.07f).Wet(.3f);
            m["gold"] = MatSpec.Lit(.80f, .58f, .20f).Metal(.9f, .58f);
            m["roof"] = MatSpec.Lit(.11f, .22f, .20f).Tex("roof").Gloss(.42f).Grain(1.4f, .6f, .6f).Moss(.50f).Wet(.35f);
            m["soffit"] = MatSpec.Lit(.27f, .09f, .06f).Gloss(.2f).Fibres().Grain(1f, .6f, .6f);
            m["beam"] = MatSpec.Lit(.07f, .18f, .20f).Gloss(.3f).Fibres().Grain(1f, .6f, .6f).Moss(.06f);
            m["plaster"] = MatSpec.Lit(.55f, .52f, .45f).Gloss(.12f).Grain(.7f, .85f, .5f).Moss(.22f).Wet(.15f);
            m["paper"] = MatSpec.Lit(1f, .43f, .11f).Glow(1.05f);
            m["lantern"] = MatSpec.Lit(1f, .30f, .08f).Glow(2.2f);
            m["pine"] = MatSpec.Lit(.05f, .13f, .08f).Gloss(.12f).Grain(3.2f, 1f, 1.8f);
            m["pineLight"] = MatSpec.Lit(.09f, .20f, .10f).Gloss(.12f).Grain(3.2f, 1f, 1.8f);
            m["bamboo"] = MatSpec.Lit(.22f, .31f, .12f).Gloss(.35f).Fibres().Grain(1.5f, .5f, .5f);
            m["bambooLeaf"] = MatSpec.Lit(.11f, .23f, .09f).Gloss(.15f).Grain(3.2f, 1f, 1.6f);
            m["blossom"] = MatSpec.Lit(.70f, .40f, .47f).Gloss(.1f).Grain(3.4f, .8f, 1.6f);
            m["blossomLight"] = MatSpec.Lit(.84f, .64f, .67f).Gloss(.1f).Grain(3.4f, .8f, 1.6f);
            m["trunk"] = MatSpec.Lit(.11f, .085f, .065f).Gloss(.15f).Fibres().Grain(1.4f, .9f, 1.5f).Moss(.42f).Wet(.3f);
            m["grass"] = MatSpec.Lit(.06f, .10f, .05f).Gloss(.1f).Grain(2.6f, 1f, 1.4f).Moss(.6f).MossTint(.10f, .17f, .06f);
            m["cliff"] = MatSpec.Lit(.24f, .25f, .23f).Gloss(.2f).Grain(.5f, .9f, 1.4f).Moss(.72f).Wet(.3f);
            m["rockA"] = MatSpec.Lit(.19f, .22f, .21f).Gloss(.15f).Grain(.10f, .9f, 1f).Moss(.6f);
            m["mossA"] = MatSpec.Lit(.07f, .16f, .08f).Gloss(.08f).Grain(.10f, .9f, 1f).Moss(.85f);
            m["rockB"] = MatSpec.Lit(.22f, .26f, .25f).Gloss(.12f).Grain(.07f, .8f, 0).Moss(.5f);
            m["mossB"] = MatSpec.Lit(.11f, .20f, .12f).Gloss(.08f).Grain(.07f, .8f, 0).Moss(.8f);
            m["rockC"] = MatSpec.Lit(.27f, .32f, .31f).Gloss(.1f).Grain(.05f, .7f, 0).Moss(.4f);
            m["mossC"] = MatSpec.Lit(.17f, .25f, .19f).Gloss(.08f).Grain(.05f, .7f, 0).Moss(.7f);
            m["cloud"] = MatSpec.Flat(.44f, .52f, .48f);
            m["cloudOutline"] = MatSpec.Flat(.42f, .50f, .46f);
            m["mist"] = MatSpec.Flat(.54f, .62f, .58f);
            m["emblemA"] = MatSpec.Lit(.06f, .17f, .16f).Gloss(.4f).Grain(1.6f, .8f, .9f).Moss(.18f).Wet(.35f, .5f);
            m["emblemB"] = MatSpec.Lit(.50f, .47f, .39f).Gloss(.3f).Grain(1.6f, .8f, .9f).Moss(.18f).Wet(.35f, .5f);
            m["bronze"] = MatSpec.Lit(.24f, .18f, .09f).Metal(.85f, .5f).Grain(2f, .7f, .8f).Moss(.38f).MossTint(.16f, .36f, .30f);
            m["metal"] = MatSpec.Lit(.52f, .54f, .55f).Metal(.9f, .62f);
            m["canvas"] = MatSpec.Lit(.42f, .36f, .27f).Gloss(.08f).Grain(4f, .7f, .8f).Wet(.2f);
            m["rope"] = MatSpec.Lit(.32f, .25f, .15f).Gloss(.08f).Grain(5f, .8f, 1f);
            m["drumSkin"] = MatSpec.Lit(.58f, .51f, .39f).Gloss(.3f).Grain(2f, .5f, .4f);
            return p;
        }

        /// <summary>
        /// 江湖夕阳: the same weathered temple at sunset. The sun hangs just above the hall roof, its
        /// low gold light streams between the buildings and throws long shadows over the wet stone,
        /// and everything it misses falls into cool blue-violet shade.
        /// </summary>
        static DojoPalette JianghuSunset()
        {
            var p = Jianghu();
            p.mood = DojoMood.JianghuSunset; p.label = "Jianghu Sunset";
            p.skyTop = new Color(.20f, .29f, .52f); p.skyMid = new Color(.78f, .50f, .44f);
            p.skyHorizon = new Color(.80f, .57f, .41f); p.skyBelow = new Color(.80f, .57f, .41f);
            p.skyCloud = new Color(1f, .68f, .36f); p.skyCloudDark = new Color(.36f, .26f, .33f);
            p.cloudAmount = .5f; p.skyOvercast = .42f; p.skyExposure = 1.4f;
            p.sunColor = new Color(1f, .88f, .58f); p.sunYaw = 0; p.sunElevation = 21;
            p.sunDiscDegrees = 4.2f; p.sunGlowDegrees = 15; p.sunGlowStrength = .62f;
            p.fogColor = new Color(.80f, .57f, .41f); p.fogDensity = .0056f;
            p.ambientSky = new Color(.56f, .52f, .62f); p.ambientEquator = new Color(.54f, .42f, .36f);
            p.ambientGround = new Color(.24f, .17f, .14f);
            p.lightColor = new Color(1f, .72f, .42f); p.lightIntensity = 3.6f; p.lightYaw = -16; p.lightElevation = 19;
            p.shadowStrength = .78f;
            p.mossColor = new Color(.24f, .30f, .09f);
            // The light is low, so each pool stretches into a long streak across the courtyard.
            p.poolFloor = .68f;
            p.lightPools = new[]
            {
                new Vector4(0, 0, 4.6f, .5f),
                new Vector4(-12, 3.5f, 3f, .5f), new Vector4(11, -4, 3.2f, .45f), new Vector4(-22, -2.5f, 3.6f, .5f),
                new Vector4(21, 5, 3f, .45f), new Vector4(5, 8, 2.6f, .4f), new Vector4(-7, -7.5f, 3f, .45f),
                new Vector4(30, -1.5f, 3.6f, .45f), new Vector4(-32, 6, 3.2f, .4f), new Vector4(-17, 11, 2.8f, .4f),
                new Vector4(15, -12, 3.4f, .4f), new Vector4(42, 14, 5f, .4f), new Vector4(-46, -14, 5f, .4f),
                new Vector4(58, -22, 6f, .4f), new Vector4(-62, 26, 6f, .4f), new Vector4(2, 34, 7f, .4f), new Vector4(-8, -40, 7f, .4f),
            };
            p.shaftColor = new Color(1f, .70f, .36f); p.shaftStrength = .62f;
            p.mistColor = new Color(1f, .78f, .58f); p.mistOpacity = .12f;
            p.moteColor = new Color(1f, .84f, .55f);
            p.fillColor = new Color(.80f, .73f, .74f); p.fillIntensity = .6f;
            p.gradeShadows = new Color(.47f, .48f, .56f); p.gradeHighlights = new Color(.60f, .53f, .44f); p.gradeBalance = -5;
            p.gradeTemperature = 5; p.gradeTint = 2; p.gradeSaturation = 10; p.gradeExposure = .5f;
            p.gradeContrast = 8; p.gradeVignette = .2f;
            p.bloomTint = new Color(1f, .88f, .70f); p.bloomIntensity = 1.0f;
            var m = p.materials;
            m["cloud"] = MatSpec.Flat(.84f, .61f, .45f);
            m["cloudOutline"] = MatSpec.Flat(.80f, .57f, .41f);
            m["mist"] = MatSpec.Flat(.90f, .68f, .50f);
            return p;
        }
    }

    /// <summary>Paints the three textures the training ground uses: stone pavers, roof tiles and the sky.</summary>
    public static class DojoTextures
    {
        static float Hash(int x, int y, int z)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + z * 2147483629);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }

        static float Noise(Vector3 p)
        {
            int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y), z = Mathf.FloorToInt(p.z);
            float fx = p.x - x, fy = p.y - y, fz = p.z - z;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy); fz = fz * fz * (3 - 2 * fz);
            float a = Mathf.Lerp(Mathf.Lerp(Hash(x, y, z), Hash(x + 1, y, z), fx), Mathf.Lerp(Hash(x, y + 1, z), Hash(x + 1, y + 1, z), fx), fy);
            float b = Mathf.Lerp(Mathf.Lerp(Hash(x, y, z + 1), Hash(x + 1, y, z + 1), fx), Mathf.Lerp(Hash(x, y + 1, z + 1), Hash(x + 1, y + 1, z + 1), fx), fy);
            return Mathf.Lerp(a, b, fz);
        }

        /// <summary>0 at edge0, 1 at edge1, eased in between. (Mathf.SmoothStep takes its arguments differently.)</summary>
        static float Edge(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3 - 2 * t);
        }

        static float Fbm(Vector3 p)
        {
            float sum = 0, amp = .5f;
            for (int i = 0; i < 4; i++) { sum += Noise(p) * amp; p *= 2.03f; amp *= .5f; }
            return sum / .9375f;
        }

        /// <summary>Offset rows of square pavers. Light grey, so the material colour tints it.</summary>
        public static Texture2D Paver()
        {
            const int size = 512, tiles = 4, tile = size / tiles;
            var tex = new Texture2D(size, size, TextureFormat.RGB24, false);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                int row = y / tile;
                for (int x = 0; x < size; x++)
                {
                    int sx = (x + (row % 2 == 1 ? tile / 2 : 0)) % size;
                    int col = sx / tile, ix = sx % tile, iy = y % tile;
                    float v = .80f + Hash(col, row, 7) * .17f;
                    v += (Hash(x, y, 3) - .5f) * .05f + (Noise(new Vector3(x * .04f, y * .04f, 1)) - .5f) * .08f;
                    int edge = Mathf.Min(Mathf.Min(ix, tile - 1 - ix), Mathf.Min(iy, tile - 1 - iy));
                    if (edge < 2) v = .56f; else if (edge < 4) v *= .90f;
                    byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255), 0, 255);
                    px[y * size + x] = new Color32(b, b, b, 255);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        /// <summary>Glazed tile ridges running down the slope, with a shadow line under each course.</summary>
        public static Texture2D Roof()
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGB24, false);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size * 8, v = y / (float)size * 4;
                    float ridge = Mathf.Pow(Mathf.Abs(Mathf.Sin(u * Mathf.PI)), .7f);
                    float course = v - Mathf.Floor(v);
                    float value = .55f + .45f * ridge;
                    value *= course < .12f ? .68f : Mathf.Lerp(.92f, 1.06f, course);
                    byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(value * 255), 0, 255);
                    px[y * size + x] = new Color32(b, b, b, 255);
                }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        /// <summary>
        /// A 360° sky for Unity's Skybox/Panoramic shader: a vertical gradient, a glow (and for dusk
        /// a disc) where the sun sits, and soft cloud streaks near the horizon.
        /// </summary>
        public static Texture2D Sky(DojoPalette p)
        {
            const int width = 1024, height = 512;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            var px = new Color32[width * height];
            Vector3 sun = DojoPalette.Direction(p.sunYaw, p.sunElevation);
            for (int y = 0; y < height; y++)
            {
                float elevation = ((y + .5f) / height - .5f) * Mathf.PI;
                float degrees = elevation * Mathf.Rad2Deg;
                for (int x = 0; x < width; x++)
                {
                    // Same mapping as Skybox/Panoramic: u = 0.5 - atan2(z, x) / 2π.
                    float longitude = (.5f - (x + .5f) / width) * Mathf.PI * 2;
                    var dir = new Vector3(Mathf.Cos(longitude) * Mathf.Cos(elevation), Mathf.Sin(elevation), Mathf.Sin(longitude) * Mathf.Cos(elevation));

                    Color c;
                    if (degrees < 0) c = Color.Lerp(p.skyHorizon, p.skyBelow, Mathf.SmoothStep(0, 1, -degrees / 14f));
                    else if (degrees < 14) c = Color.Lerp(p.skyHorizon, p.skyMid, Mathf.SmoothStep(0, 1, degrees / 14f));
                    else c = Color.Lerp(p.skyMid, p.skyTop, Mathf.SmoothStep(0, 1, (degrees - 14) / 38f));

                    float angle = Vector3.Angle(dir, sun);
                    float glow = Mathf.Exp(-(angle * angle) / (p.sunGlowDegrees * p.sunGlowDegrees)) * p.sunGlowStrength;
                    c = Color.Lerp(c, p.sunColor, Mathf.Clamp01(glow));

                    if (degrees > 1 && degrees < 48)
                    {
                        float streak = Fbm(new Vector3(dir.x * 3.1f, dir.y * 26f, dir.z * 3.1f) + new Vector3(11, 5, 3));
                        float band = Edge(.56f, .74f, streak) * Edge(1, 7, degrees) * Edge(48, 20, degrees);
                        c = Color.Lerp(c, p.skyCloud, band * p.cloudAmount);
                    }

                    if (p.skyOvercast > 0)
                    {
                        // Heavy cloud over the whole dome, thinning to haze at the horizon and breaking open around the sun.
                        float warp = Fbm(dir * 1.3f + new Vector3(4, 1, 7));
                        float cloud = Fbm(new Vector3(dir.x * 2.6f, dir.y * 4.2f, dir.z * 2.6f) + Vector3.one * warp * 1.6f);
                        float cover = Edge(.30f, .62f, cloud) * p.skyOvercast * Edge(0, 12, degrees) * (1 - Mathf.Clamp01(glow * 1.25f));
                        Color body = Color.Lerp(p.skyCloudDark, p.skyCloud, Edge(.42f, .85f, cloud) * .55f + Mathf.Clamp01(glow) * .9f);
                        c = Color.Lerp(c, body, cover);
                    }

                    if (p.sunDiscDegrees > 0)
                        c = Color.Lerp(c, p.sunColor, Edge(p.sunDiscDegrees + .35f, p.sunDiscDegrees - .35f, angle));

                    float dither = (Hash(x, y, 91) - .5f) / 255f * 1.5f;
                    px[y * width + x] = new Color(c.r + dither, c.g + dither, c.b + dither, 1);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        /// <summary>Noise that repeats every 'period' cells, so a texture made from it tiles.</summary>
        static float TileNoise(float x, float y, int period, int seed)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            int x0 = ((ix % period) + period) % period, x1 = (x0 + 1) % period;
            int y0 = ((iy % period) + period) % period, y1 = (y0 + 1) % period;
            return Mathf.Lerp(Mathf.Lerp(Hash(x0, y0, seed), Hash(x1, y0, seed), fx), Mathf.Lerp(Hash(x0, y1, seed), Hash(x1, y1, seed), fx), fy);
        }

        /// <summary>
        /// The pattern the sun casts through broken cloud: mostly dim, with a soft bright pool for each
        /// entry in the palette's lightPools. The middle of the picture lands on the courtyard centre.
        /// </summary>
        public static Texture2D LightPools(DojoPalette p)
        {
            const int size = 512;
            var tex = new Texture2D(size, size, TextureFormat.RGB24, false, true);
            var px = new Color32[size * size];
            float tile = p.poolTile;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + .5f) / size, v = (y + .5f) / size;
                    float mx = (u - .5f) * tile, my = (v - .5f) * tile;
                    float dapple = TileNoise(u * 12, v * 12, 12, 5) * .6f + TileNoise(u * 28, v * 28, 28, 9) * .4f;
                    float value = p.poolFloor * (.45f + 1.1f * dapple);
                    foreach (Vector4 pool in p.lightPools)
                    {
                        float dx = Mathf.Abs(mx - pool.x), dy = Mathf.Abs(my - pool.y);
                        dx = Mathf.Min(dx, tile - dx); dy = Mathf.Min(dy, tile - dy);
                        float d = Mathf.Sqrt(dx * dx + dy * dy) + (dapple - .5f) * pool.z * .5f;
                        value += Edge(pool.z * 1.25f, pool.z * .45f, d) * pool.w * (.82f + .36f * dapple);
                    }
                    byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(value) * 255), 0, 255);
                    px[y * size + x] = new Color32(b, b, b, 255);
                }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }
    }
}
