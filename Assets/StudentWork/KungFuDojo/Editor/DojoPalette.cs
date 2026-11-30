using System.Collections.Generic;
using UnityEngine;

namespace MasterShifu.KungFuDojo
{
    public enum DojoMood { JadeMorning, CrimsonDusk }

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

        public static Vector3 Direction(float yawDegrees, float elevationDegrees)
        {
            float y = yawDegrees * Mathf.Deg2Rad, e = elevationDegrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(y) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Cos(y) * Mathf.Cos(e));
        }

        public static DojoPalette For(DojoMood mood) => mood == DojoMood.CrimsonDusk ? CrimsonDusk() : JadeMorning();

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
    }
}
