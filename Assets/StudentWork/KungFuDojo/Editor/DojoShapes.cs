using System.Collections.Generic;
using UnityEngine;
using MB = MasterShifu.KungFuDojo.DojoMeshBuilder;

namespace MasterShifu.KungFuDojo
{
    /// <summary>
    /// The pieces of the training ground, each drawn into a mesh builder. Everything is in metres.
    /// Props are modelled at the origin with their front towards -Z, so they can be placed facing
    /// the middle of the courtyard.
    /// </summary>
    public static class DojoShapes
    {
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static float Range(System.Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);

        // ---------- architecture ----------

        /// <summary>
        /// A tiled roof with upturned corners. It sweeps from the eave rectangle (w0 × d0) up to a
        /// smaller rectangle (w1 × d1): pass d1 = 0 for a ridge, or both 0 for a pointed pavilion roof.
        /// </summary>
        public static void Roof(MB mb, Vector3 origin, float w0, float d0, float w1, float d1, float height, float lift)
        {
            const int U = 10, T = 6;
            Vector3 P(int face, float s, float t)
            {
                float hx = Mathf.Lerp(w0, w1, t) * .5f, hz = Mathf.Lerp(d0, d1, t) * .5f;
                float y = height * Mathf.Pow(t, 1.7f) + lift * Mathf.Abs(s * s * s) * (1 - t) * (1 - t);
                switch (face)
                {
                    case 0: return origin + V(s * hx, y, -hz);
                    case 1: return origin + V(-s * hx, y, hz);
                    case 2: return origin + V(hx, y, s * hz);
                    default: return origin + V(-hx, y, -s * hz);
                }
            }
            Vector3[] outward = { Vector3.back, Vector3.forward, Vector3.right, Vector3.left };
            Vector3 drop = Vector3.up * .16f, fascia = Vector3.up * .24f;
            for (int face = 0; face < 4; face++)
            {
                float eave = face < 2 ? w0 : d0;
                float run = (face < 2 ? d0 - d1 : w0 - w1) * .5f;
                float slope = Mathf.Sqrt(height * height + run * run);
                for (int i = 0; i < U; i++)
                {
                    float s0 = -1 + 2f * i / U, s1 = -1 + 2f * (i + 1) / U;
                    for (int j = 0; j < T; j++)
                    {
                        float t0 = j / (float)T, t1 = (j + 1) / (float)T;
                        Vector3 a = P(face, s0, t0), b = P(face, s0, t1), c = P(face, s1, t1), d = P(face, s1, t0);
                        var ua = new Vector2(s0 * eave * .5f / 3.2f, t0 * slope / 2.4f);
                        var ub = new Vector2(s0 * eave * .5f / 3.2f, t1 * slope / 2.4f);
                        var uc = new Vector2(s1 * eave * .5f / 3.2f, t1 * slope / 2.4f);
                        var ud = new Vector2(s1 * eave * .5f / 3.2f, t0 * slope / 2.4f);
                        mb.Quad(a, b, c, d, "roof", Vector3.up + outward[face] * .3f, ua, ub, uc, ud);
                        mb.Quad(a - drop, b - drop, c - drop, d - drop, "soffit", Vector3.down - outward[face] * .3f);
                    }
                    Vector3 e0 = P(face, s0, 0), e1 = P(face, s1, 0);
                    mb.Quad(e0, e0 - fascia, e1 - fascia, e1, "gold", outward[face]);
                }
            }
            // Gold ridge beams down the four hips, ending in an upturned tip.
            int[] cornerFace = { 0, 0, 1, 1 };
            float[] cornerSide = { 1, -1, 1, -1 };
            for (int k = 0; k < 4; k++)
            {
                var hip = new List<Vector3>();
                for (int j = T; j >= 0; j--) hip.Add(P(cornerFace[k], cornerSide[k], j / (float)T) + Vector3.up * .1f);
                Vector3 last = hip[hip.Count - 1], before = hip[hip.Count - 2];
                Vector3 outDir = last - before; outDir.y = 0;
                hip.Add(last + outDir.normalized * .7f + Vector3.up * .6f);
                mb.Tube(hip, .15f, .09f, 6, "gold");
            }
            if (d1 < .01f && w1 > .01f)
            {
                mb.BoxOn(origin + V(0, height - .12f, 0), V(w1 + 1.1f, .6f, .5f), "gold");
                for (int side = -1; side <= 1; side += 2)
                    mb.CylBetween(origin + V(side * (w1 * .5f + .4f), height + .35f, 0), origin + V(side * (w1 * .5f + 1.05f), height + 1.25f, 0), .22f, .04f, 7, "gold");
            }
            else if (d1 < .01f && w1 < .01f)
            {
                mb.Ellipsoid(origin + V(0, height + .3f, 0), V(.42f, .42f, .42f), 10, 6, "gold");
                mb.Cyl(origin + V(0, height + .55f, 0), .16f, 0, 1.5f, 7, "gold");
            }
        }

        static void Column(MB mb, Vector3 foot, float height, float radius)
        {
            mb.Cyl(foot, radius * 1.45f, radius * 1.3f, .35f, 10, "stone");
            mb.Cyl(foot + Vector3.up * .35f, radius, radius * .92f, height - .65f, 10, "red");
            mb.Cyl(foot + Vector3.up * (height - .3f), radius * 1.2f, radius * 1.2f, .3f, 10, "gold");
        }

        static void Window(MB mb, Vector3 center, float width, float height)
        {
            mb.Box(center, V(width, height, .1f), "paper");
            mb.Box(center, V(width + .25f, .12f, .16f), "woodDark");
            mb.Box(center + V(0, height * .5f, 0), V(width + .25f, .14f, .16f), "woodDark");
            mb.Box(center - V(0, height * .5f, 0), V(width + .25f, .14f, .16f), "woodDark");
            for (int i = -1; i <= 1; i++) mb.Box(center + V(i * width * .5f, 0, 0), V(.12f, height, .16f), "woodDark");
        }

        /// <summary>The two-storey main hall. The origin is the middle of its base; the doors face -Z.</summary>
        public static void Hall(MB mb)
        {
            mb.BoxOn(V(0, 0, 0), V(25, .7f, 15.5f), "stone");
            mb.BoxOn(V(0, 0, -8.3f), V(8, .35f, 1.4f), "stone");
            float y = .7f;
            const float w = 19, d = 9.5f, h1 = 5.2f;
            mb.BoxOn(V(0, y, 0), V(w, h1, d), "red");
            float front = -d * .5f - .05f;
            mb.Box(V(0, y + 2.15f, front), V(3.6f, 4.3f, .1f), "woodDark");
            mb.Box(V(0, y + 4.42f, front), V(4.1f, .26f, .18f), "gold");
            mb.Box(V(0, y + 2.15f, front - .03f), V(.1f, 4.3f, .1f), "gold");
            foreach (float side in new[] { -.55f, .55f }) mb.Ellipsoid(V(side, y + 2.1f, front - .1f), V(.16f, .16f, .08f), 8, 5, "gold");
            foreach (float x in new[] { -7.4f, -4f, 4f, 7.4f }) Window(mb, V(x, y + 2.9f, front), 2.3f, 2.5f);

            float[] columns = { -10.5f, -6.3f, -2.1f, 2.1f, 6.3f, 10.5f };
            foreach (float x in columns)
            {
                Column(mb, V(x, y, -6.4f), h1, .37f);
                Column(mb, V(x, y, 6.4f), h1, .37f);
            }
            foreach (float z in new[] { -2.1f, 2.1f })
            {
                Column(mb, V(-10.5f, y, z), h1, .37f);
                Column(mb, V(10.5f, y, z), h1, .37f);
            }
            y += h1;
            mb.BoxOn(V(0, y, 0), V(22.4f, .9f, 14.2f), "beam");
            mb.BoxOn(V(0, y + .9f, 0), V(22.8f, .18f, 14.6f), "gold");
            mb.Box(V(0, y + .55f, -7.16f), V(3.5f, 1.25f, .1f), "gold");
            mb.Box(V(0, y + .55f, -7.22f), V(3.1f, .86f, .1f), "woodDark");
            y += 1.08f;
            Roof(mb, V(0, y, 0), 29, 20.5f, 15.6f, 8.2f, 2.7f, 1.5f);
            y += 2.55f;
            mb.BoxOn(V(0, y, 0), V(15, 2.4f, 7.6f), "red");
            mb.Box(V(0, y + 1.25f, -3.85f), V(13, 1.2f, .1f), "paper");
            for (int i = -5; i <= 5; i++) mb.Box(V(i * 1.3f, y + 1.25f, -3.86f), V(.12f, 1.2f, .14f), "woodDark");
            mb.Box(V(0, y + 1.9f, -3.86f), V(13.3f, .14f, .16f), "woodDark");
            mb.Box(V(0, y + .6f, -3.86f), V(13.3f, .14f, .16f), "woodDark");
            y += 2.4f;
            mb.BoxOn(V(0, y, 0), V(15.8f, .5f, 8.4f), "beam");
            mb.BoxOn(V(0, y + .5f, 0), V(16.1f, .14f, 8.7f), "gold");
            y += .64f;
            Roof(mb, V(0, y, 0), 22.5f, 15, 9.5f, 0, 4.2f, 1.4f);
        }

        /// <summary>A three-tier square tower that flanks the hall.</summary>
        public static void Pagoda(MB mb)
        {
            mb.BoxOn(V(0, 0, 0), V(7.4f, .6f, 7.4f), "stone");
            float y = .6f;
            for (int k = 0; k < 3; k++)
            {
                float s = 4.8f - k * .9f, body = 2.9f - k * .25f;
                mb.BoxOn(V(0, y, 0), V(s, body, s), "red");
                float half = s * .5f + .04f;
                mb.Box(V(0, y + body * .55f, -half), V(s * .5f, body * .45f, .08f), "paper");
                mb.Box(V(0, y + body * .55f, half), V(s * .5f, body * .45f, .08f), "paper");
                mb.Box(V(-half, y + body * .55f, 0), V(.08f, body * .45f, s * .5f), "paper");
                mb.Box(V(half, y + body * .55f, 0), V(.08f, body * .45f, s * .5f), "paper");
                y += body;
                mb.BoxOn(V(0, y, 0), V(s + .5f, .35f, s + .5f), "beam");
                y += .35f;
                bool top = k == 2;
                float next = top ? 0 : s - .6f;
                float rise = top ? 2.8f : 1.5f;
                Roof(mb, V(0, y, 0), s + 3.6f, s + 3.6f, next, next, rise, 1f);
                y += rise - (top ? 0 : .12f);
            }
        }

        /// <summary>A three-bay ceremonial gate. Its beams run along X.</summary>
        public static void Gate(MB mb)
        {
            float[] xs = { -6.2f, -2.6f, 2.6f, 6.2f };
            float[] heights = { 5.6f, 7.2f, 7.2f, 5.6f };
            for (int i = 0; i < 4; i++)
            {
                mb.BoxOn(V(xs[i], 0, 0), V(1.1f, 1f, 1.1f), "stone");
                mb.Cyl(V(xs[i], 1, 0), .38f, .34f, heights[i] - 1, 10, "red");
            }
            mb.Box(V(0, 6.2f, 0), V(5.9f, .75f, .5f), "beam");
            mb.Box(V(0, 5.72f, 0), V(5.9f, .14f, .56f), "gold");
            mb.Box(V(0, 5.0f, 0), V(5.4f, .4f, .4f), "red");
            mb.Box(V(0, 5.62f, -.3f), V(2.6f, .95f, .1f), "gold");
            mb.Box(V(0, 5.62f, -.36f), V(2.25f, .65f, .1f), "woodDark");
            foreach (int side in new[] { -1, 1 })
            {
                mb.Box(V(side * 4.4f, 4.75f, 0), V(3.9f, .6f, .45f), "beam");
                mb.Box(V(side * 4.4f, 4.38f, 0), V(3.9f, .12f, .5f), "gold");
                mb.Box(V(side * 4.4f, 3.8f, 0), V(3.4f, .32f, .35f), "red");
                Roof(mb, V(side * 4.4f, 5.6f, 0), 5.6f, 3f, 3.1f, 0, 1.05f, .6f);
            }
            Roof(mb, V(0, 7.2f, 0), 8.2f, 3.6f, 4.6f, 0, 1.4f, .75f);
        }

        /// <summary>The raised terrace under the hall, its grand stair and the carpet down the middle.</summary>
        public static void TerraceAndStairs(MB mb, float frontZ, float backZ, float halfWidth, float height)
        {
            float depth = backZ - frontZ, midZ = (frontZ + backZ) * .5f;
            mb.Box(V(0, height * .5f, midZ), V(halfWidth * 2, height, depth), "stone");
            float top = height + .012f;
            Vector3 a = V(-halfWidth, top, frontZ), b = V(-halfWidth, top, backZ), c = V(halfWidth, top, backZ), d = V(halfWidth, top, frontZ);
            mb.Quad(a, b, c, d, "paver", Vector3.up, new Vector2(a.x, a.z), new Vector2(b.x, b.z), new Vector2(c.x, c.z), new Vector2(d.x, d.z));
            mb.Box(V(0, .45f, frontZ - .1f), V(halfWidth * 2 + .3f, .9f, .3f), "stoneDark");
            mb.Box(V(0, height - .15f, frontZ - .1f), V(halfWidth * 2 + .4f, .34f, .4f), "stoneDark");

            const int steps = 16;
            float rise = height / steps, run = .55f, stairWidth = 14, startZ = frontZ - steps * run;
            for (int i = 0; i < steps; i++)
            {
                float h = (i + 1) * rise, z = startZ + run * (i + .5f);
                mb.Box(V(0, h * .5f, z), V(stairWidth, h, run), "stone");
                mb.Box(V(0, (h + .02f) * .5f, z - .01f), V(3.4f, h + .02f, run + .02f), "red");
                foreach (int side in new[] { -1, 1 })
                {
                    mb.Box(V(side * 1.78f, (h + .025f) * .5f, z - .012f), V(.16f, h + .025f, run + .024f), "gold");
                    mb.Box(V(side * (stairWidth * .5f + .35f), (h + .85f) * .5f, z), V(.7f, h + .85f, run), "stoneDark");
                }
            }
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * (stairWidth * .5f + .35f);
                mb.BoxOn(V(x, 0, startZ - .5f), V(1f, 1.7f, 1f), "stone");
                mb.Ellipsoid(V(x, 2.0f, startZ - .5f), V(.42f, .42f, .42f), 10, 6, "gold");
                mb.BoxOn(V(x, height, frontZ + .5f), V(1f, 1.5f, 1f), "stone");
                mb.Ellipsoid(V(x, height + 1.8f, frontZ + .5f), V(.42f, .42f, .42f), 10, 6, "gold");
                // Balustrade along the terrace front, either side of the stair.
                float from = stairWidth * .5f + 1.4f, to = halfWidth - .5f;
                int posts = Mathf.RoundToInt((to - from) / 3.3f);
                for (int i = 0; i <= posts; i++)
                {
                    float px = side * Mathf.Lerp(from, to, i / (float)posts);
                    mb.BoxOn(V(px, height, frontZ + .35f), V(.36f, 1.25f, .36f), "stone");
                    mb.Ellipsoid(V(px, height + 1.42f, frontZ + .35f), V(.2f, .2f, .2f), 8, 5, "stoneDark");
                }
                float mid = side * (from + to) * .5f, length = to - from;
                mb.Box(V(mid, height + 1.0f, frontZ + .35f), V(length, .16f, .22f), "stone");
                mb.Box(V(mid, height + .52f, frontZ + .35f), V(length, .5f, .12f), "stone");
            }
        }

        /// <summary>The paved court, its inlaid emblem and stance stones, and the cliff-edged plateau it sits on.</summary>
        public static void Ground(MB mb, float plazaRadius, float roamRadius)
        {
            mb.Disc(V(0, -.03f, 0), 74, 64, "grass");
            mb.Lathe(Vector3.zero, new[] { new Vector2(38, -22), new Vector2(60, -13), new Vector2(71, -5), new Vector2(74, -.03f) }, 40, "cliff");
            mb.Disc(Vector3.zero, plazaRadius, 72, "paver");
            mb.Ring(V(0, .006f, 0), plazaRadius - .8f, plazaRadius, 72, "stoneDark");

            // The ring marks how far the elephant can travel from the centre.
            mb.Ring(V(0, .006f, 0), roamRadius + .35f, roamRadius + .8f, 72, "stoneDark");
            mb.Ring(V(0, .008f, 0), roamRadius + .8f, roamRadius + .92f, 72, "gold");

            for (int i = 0; i < 8; i++)
            {
                float a = (i * 45 + 22.5f) * Mathf.Deg2Rad;
                Vector3 p = V(Mathf.Sin(a) * 10, 0, Mathf.Cos(a) * 10);
                mb.Disc(p + Vector3.up * .006f, 1.0f, 20, "stoneDark");
                mb.Disc(p + Vector3.up * .012f, .78f, 20, i % 2 == 0 ? "emblemA" : "red");
                mb.Disc(p + Vector3.up * .018f, .26f, 12, "gold");
            }

            // Yin-yang inlay at the centre, built from stacked discs a few millimetres apart.
            const float r = 4.6f;
            mb.Ring(V(0, .006f, 0), r, r + .3f, 48, "stoneDark");
            mb.Ring(V(0, .0075f, 0), r + .08f, r + .2f, 48, "gold");
            mb.Disc(V(0, .008f, 0), r, 48, "emblemB");
            mb.Ring(V(0, .013f, 0), 0, r, 24, "emblemA", -90, 90);
            mb.Disc(V(0, .018f, r * .5f), r * .5f, 28, "emblemA");
            mb.Disc(V(0, .018f, -r * .5f), r * .5f, 28, "emblemB");
            mb.Disc(V(0, .023f, r * .5f), .62f, 16, "emblemB");
            mb.Disc(V(0, .023f, -r * .5f), .62f, 16, "emblemA");
        }

        /// <summary>One stretch of stone rail between two posts, long axis on X.</summary>
        public static void RailSegment(MB mb, float length)
        {
            mb.Box(V(0, 1.0f, 0), V(length, .16f, .22f), "stone");
            mb.Box(V(0, .52f, 0), V(length, .5f, .12f), "stone");
            mb.Box(V(0, .12f, 0), V(length, .24f, .26f), "stoneDark");
        }

        public static void RailPost(MB mb)
        {
            mb.BoxOn(Vector3.zero, V(.38f, 1.3f, .38f), "stone");
            mb.Ellipsoid(V(0, 1.48f, 0), V(.22f, .22f, .22f), 8, 5, "stoneDark");
        }

        static void Lantern(MB mb, Vector3 center, float size)
        {
            mb.Ellipsoid(center, V(.42f, .5f, .42f) * size, 12, 8, "lantern");
            mb.Cyl(center + Vector3.up * .44f * size, .2f * size, .2f * size, .1f * size, 10, "gold");
            mb.Cyl(center - Vector3.up * .54f * size, .2f * size, .2f * size, .1f * size, 10, "gold");
            mb.Cyl(center - Vector3.up * 1.0f * size, .02f * size, .06f * size, .46f * size, 6, "gold");
        }

        /// <summary>A red post with a lantern hanging towards -Z.</summary>
        public static void LanternPost(MB mb)
        {
            mb.BoxOn(Vector3.zero, V(.5f, .5f, .5f), "stone");
            mb.Cyl(V(0, .5f, 0), .1f, .075f, 3.5f, 8, "red");
            mb.CylBetween(V(0, 3.75f, .12f), V(0, 3.95f, -1.0f), .06f, .045f, 6, "red");
            mb.Ellipsoid(V(0, 4.06f, 0), V(.13f, .13f, .13f), 8, 5, "gold");
            mb.CylBetween(V(0, 3.92f, -.92f), V(0, 3.55f, -.92f), .015f, .015f, 5, "rope");
            Lantern(mb, V(0, 3.05f, -.92f), 1f);
        }

        /// <summary>A tall banner on a pole. The cloth hangs towards +X.</summary>
        public static void Banner(MB mb, float height)
        {
            mb.BoxOn(Vector3.zero, V(.5f, .4f, .5f), "stone");
            mb.Cyl(V(0, .4f, 0), .09f, .07f, height - .4f, 8, "woodDark");
            mb.Ellipsoid(V(0, height + .12f, 0), V(.16f, .2f, .16f), 8, 5, "gold");
            float top = height - .35f;
            mb.CylBetween(V(-.15f, top, 0), V(1.7f, top, 0), .05f, .05f, 6, "woodDark");
            const int segments = 7;
            float length = height * .62f, step = length / segments;
            Vector3 Cloth(float x, int k) => V(x, top - .06f - k * step, .16f * Mathf.Sin(k * 1.15f) * (k / (float)segments));
            for (int k = 0; k < segments; k++)
            {
                mb.QuadBoth(Cloth(.25f, k), Cloth(.25f, k + 1), Cloth(1.45f, k + 1), Cloth(1.45f, k), "red");
                mb.QuadBoth(Cloth(.12f, k), Cloth(.12f, k + 1), Cloth(.25f, k + 1), Cloth(.25f, k), "gold");
                mb.QuadBoth(Cloth(1.45f, k), Cloth(1.45f, k + 1), Cloth(1.58f, k + 1), Cloth(1.58f, k), "gold");
            }
            Vector3 left = Cloth(.12f, segments), right = Cloth(1.58f, segments), mid = Cloth(.85f, segments);
            Vector3 tail = Vector3.down * step * .9f;
            mb.Tri(left, left + tail, mid, "red", Vector3.back); mb.Tri(left, left + tail, mid, "red", Vector3.forward);
            mb.Tri(right, right + tail, mid, "red", Vector3.back); mb.Tri(right, right + tail, mid, "red", Vector3.forward);
            using (mb.At(V(.85f, top - step * .9f, -.03f))) mb.Fan(Vector3.zero, .36f, 20, "gold");
            using (mb.At(V(.85f, top - step * .9f, .03f))) mb.Fan(Vector3.zero, .36f, 20, "gold");
        }

        // ---------- training equipment ----------

        /// <summary>A wooden practice dummy (木人桩) with three arms and a leg.</summary>
        public static void Dummy(MB mb)
        {
            mb.BoxOn(Vector3.zero, V(.9f, .12f, .9f), "woodDark");
            mb.Cyl(V(0, .12f, 0), .19f, .17f, 1.75f, 12, "wood");
            mb.Cyl(V(0, 1.62f, 0), .2f, .2f, .12f, 12, "red");
            mb.CylBetween(V(-.08f, 1.42f, -.1f), V(-.36f, 1.5f, -.72f), .055f, .04f, 7, "woodLight");
            mb.CylBetween(V(.08f, 1.42f, -.1f), V(.36f, 1.5f, -.72f), .055f, .04f, 7, "woodLight");
            mb.CylBetween(V(0, 1.08f, -.1f), V(0, 1.1f, -.76f), .055f, .04f, 7, "woodLight");
            mb.CylBetween(V(0, .62f, -.1f), V(0, .42f, -.52f), .06f, .055f, 7, "woodLight");
            mb.CylBetween(V(0, .42f, -.52f), V(0, .1f, -.66f), .055f, .05f, 7, "woodLight");
        }

        /// <summary>Plum-blossom poles (梅花桩): nine posts of different heights to balance on.</summary>
        public static void PlumPoles(MB mb)
        {
            float[] heights = { .55f, .85f, 1.15f, .95f, 1.4f, .7f, 1.05f, .6f, 1.25f };
            for (int i = 0; i < 9; i++)
            {
                Vector3 foot = V((i % 3 - 1) * 1.15f, 0, (i / 3 - 1) * 1.15f);
                mb.Cyl(foot, .23f, .21f, heights[i], 12, "wood", false);
                mb.Cyl(foot + Vector3.up * (heights[i] - .16f), .235f, .235f, .08f, 12, "red", false);
                mb.Disc(foot + Vector3.up * heights[i], .21f, 12, "woodLight");
            }
        }

        /// <summary>A rack of staffs and spears.</summary>
        public static void WeaponRack(MB mb)
        {
            foreach (int side in new[] { -1, 1 })
            {
                mb.BoxOn(V(side * 1.45f, 0, 0), V(.2f, .1f, 1.1f), "woodDark");
                mb.BoxOn(V(side * 1.45f, .1f, 0), V(.14f, 1.8f, .14f), "woodDark");
            }
            mb.Box(V(0, .55f, 0), V(3.0f, .1f, .12f), "woodDark");
            mb.Box(V(0, 1.6f, 0), V(3.0f, .1f, .12f), "woodDark");
            for (int i = 0; i < 5; i++)
            {
                float x = -1.1f + i * .55f;
                bool spear = i % 2 == 1;
                Vector3 foot = V(x, .03f, -.4f), tip = V(x, spear ? 2.9f : 2.45f, .1f);
                mb.CylBetween(foot, tip, .035f, .03f, 6, "woodLight");
                if (!spear) continue;
                Vector3 along = (tip - foot).normalized;
                mb.CylBetween(tip, tip + along * .45f, .075f, 0, 6, "metal");
                mb.CylBetween(tip - along * .05f, tip - along * .32f, .1f, .03f, 7, "red");
            }
        }

        /// <summary>A big drum on its stand, drumhead towards -Z.</summary>
        public static void Drum(MB mb)
        {
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                    mb.CylBetween(V(sx * .85f, 0, sz * .55f), V(sx * .6f, 1.0f, sz * .4f), .09f, .08f, 7, "red");
            mb.Box(V(0, 1.0f, 0), V(1.6f, .14f, 1.1f), "woodDark");
            using (mb.At(V(0, 1.97f, 0), Quaternion.Euler(90, 0, 0)))
            {
                mb.Lathe(Vector3.zero, new[] { new Vector2(.74f, -.6f), new Vector2(.87f, -.3f), new Vector2(.91f, 0), new Vector2(.87f, .3f), new Vector2(.74f, .6f) }, 18, "red");
                mb.Disc(V(0, .6f, 0), .74f, 18, "drumSkin", true);
                mb.Disc(V(0, -.6f, 0), .74f, 18, "drumSkin", false);
                mb.Cyl(V(0, .46f, 0), .815f, .79f, .08f, 18, "gold", false);
                mb.Cyl(V(0, -.54f, 0), .79f, .815f, .08f, 18, "gold", false);
            }
        }

        /// <summary>A gong in a red frame.</summary>
        public static void Gong(MB mb)
        {
            foreach (int side in new[] { -1, 1 })
            {
                mb.BoxOn(V(side * 1.2f, 0, 0), V(.3f, .12f, 1.0f), "woodDark");
                mb.Cyl(V(side * 1.2f, .12f, 0), .1f, .09f, 2.65f, 8, "red");
                mb.Ellipsoid(V(side * 1.62f, 2.8f, 0), V(.14f, .14f, .14f), 8, 5, "gold");
                mb.CylBetween(V(side * .45f, 2.72f, 0), V(side * .45f, 2.2f, 0), .02f, .02f, 5, "rope");
            }
            mb.Box(V(0, 2.8f, 0), V(3.1f, .2f, .22f), "red");
            using (mb.At(V(0, 1.5f, 0), Quaternion.Euler(90, 0, 0)))
            {
                mb.Cyl(V(0, -.04f, 0), .86f, .86f, .08f, 22, "gold");
                mb.Ellipsoid(V(0, -.05f, 0), V(.24f, .1f, .24f), 10, 5, "bronze");
            }
        }

        /// <summary>A bronze incense burner on three legs.</summary>
        public static void Burner(MB mb)
        {
            for (int i = 0; i < 3; i++)
            {
                float a = (i * 120 + 90) * Mathf.Deg2Rad;
                mb.Cyl(V(Mathf.Cos(a) * .55f, 0, Mathf.Sin(a) * .55f), .15f, .12f, .55f, 8, "bronze");
            }
            mb.Lathe(Vector3.zero, new[] { new Vector2(0, .5f), new Vector2(.62f, .5f), new Vector2(.96f, .85f), new Vector2(1.02f, 1.3f), new Vector2(.88f, 1.4f), new Vector2(0, 1.4f) }, 16, "bronze");
            mb.Cyl(V(0, 1.02f, 0), 1.0f, 1.03f, .09f, 16, "gold", false);
            mb.Disc(V(0, 1.405f, 0), .78f, 16, "stoneDark");
            foreach (int side in new[] { -1, 1 }) mb.Box(V(side * 1.02f, 1.5f, 0), V(.12f, .5f, .46f), "bronze");
            for (int i = -1; i <= 1; i++)
            {
                mb.Cyl(V(i * .22f, 1.4f, i * .1f), .018f, .018f, .75f, 5, "red");
                mb.Ellipsoid(V(i * .22f, 2.17f, i * .1f), V(.035f, .035f, .035f), 6, 4, "paper");
            }
        }

        /// <summary>An archery target on a tripod, face towards -Z.</summary>
        public static void Target(MB mb)
        {
            Vector3 apex = V(0, 1.75f, .25f);
            mb.CylBetween(V(-.7f, 0, -.15f), apex, .05f, .04f, 6, "woodDark");
            mb.CylBetween(V(.7f, 0, -.15f), apex, .05f, .04f, 6, "woodDark");
            mb.CylBetween(V(0, 0, 1.0f), apex, .05f, .04f, 6, "woodDark");
            using (mb.At(V(0, 1.3f, -.02f), Quaternion.Euler(78, 0, 0)))
            {
                mb.Cyl(V(0, 0, 0), .82f, .82f, .1f, 22, "canvas");
                mb.Cyl(V(0, -.02f, 0), .62f, .62f, .02f, 22, "red");
                mb.Cyl(V(0, -.04f, 0), .42f, .42f, .02f, 22, "drumSkin");
                mb.Cyl(V(0, -.06f, 0), .2f, .2f, .02f, 22, "gold");
            }
        }

        /// <summary>Three hanging sandbags on a timber frame.</summary>
        public static void Sandbags(MB mb)
        {
            foreach (int side in new[] { -1, 1 })
            {
                mb.BoxOn(V(side * 2.3f, 0, 0), V(.3f, .12f, 1.3f), "woodDark");
                mb.Cyl(V(side * 2.3f, .12f, 0), .11f, .1f, 3.2f, 8, "woodDark");
            }
            mb.CylBetween(V(-2.6f, 3.3f, 0), V(2.6f, 3.3f, 0), .09f, .09f, 8, "woodDark");
            for (int i = -1; i <= 1; i++)
            {
                float x = i * 1.3f, bottom = 1.1f + (i == 0 ? .25f : 0);
                mb.CylBetween(V(x, 3.25f, 0), V(x, bottom + 1.1f, 0), .02f, .02f, 5, "rope");
                mb.Cyl(V(x, bottom, 0), .29f, .29f, 1.1f, 12, "canvas");
                mb.Ellipsoid(V(x, bottom, 0), V(.29f, .16f, .29f), 12, 6, "canvas");
                mb.Cyl(V(x, bottom + .75f, 0), .3f, .3f, .1f, 12, "red", false);
            }
        }

        // ---------- plants ----------

        public static void Pine(MB mb, System.Random rng)
        {
            float tall = Range(rng, .85f, 1.25f), lean = Range(rng, -.5f, .5f);
            var trunk = new List<Vector3> { V(0, 0, 0), V(.3f + lean * .3f, 1.7f, .1f) * tall, V(-.15f + lean * .7f, 3.3f, .25f) * tall, V(.35f + lean, 4.7f, -.05f) * tall, V(.15f + lean, 5.8f, .1f) * tall };
            mb.Tube(trunk, .34f * tall, .13f * tall, 7, "trunk");
            Vector3[] offsets = { V(1.7f, -.1f, .3f), V(-1.5f, -.2f, -.4f), V(.6f, .1f, .5f), V(0, .5f, 0) };
            int[] anchor = { 2, 3, 4, 4 };
            for (int i = 0; i < offsets.Length; i++)
            {
                Vector3 pad = trunk[anchor[i]] + (offsets[i] + V(Range(rng, -.3f, .3f), Range(rng, -.15f, .15f), Range(rng, -.3f, .3f))) * tall;
                var radii = V(Range(rng, 1.5f, 2.2f), Range(rng, .38f, .5f), Range(rng, 1.2f, 1.7f)) * tall;
                mb.CylBetween(trunk[anchor[i]], pad, .1f * tall, .06f * tall, 6, "trunk");
                mb.Ellipsoid(pad, radii, 10, 5, "pine");
                mb.Ellipsoid(pad + Vector3.up * radii.y * .5f, V(radii.x * .62f, radii.y * .6f, radii.z * .62f), 10, 5, "pineLight");
            }
        }

        public static void BlossomTree(MB mb, System.Random rng)
        {
            var trunk = new List<Vector3> { V(0, 0, 0), V(.3f, 1.3f, 0), V(-.15f, 2.5f, .2f) };
            mb.Tube(trunk, .3f, .2f, 7, "trunk");
            for (int i = 0; i < 4; i++)
            {
                float a = (i * 90 + Range(rng, -25, 25)) * Mathf.Deg2Rad;
                Vector3 end = trunk[2] + V(Mathf.Cos(a) * 1.6f, Range(rng, 1f, 1.9f), Mathf.Sin(a) * 1.6f);
                mb.CylBetween(trunk[2], end, .14f, .07f, 6, "trunk");
                for (int k = 0; k < 2; k++)
                {
                    float r = Range(rng, .95f, 1.45f);
                    Vector3 c = end + V(Range(rng, -.7f, .7f), Range(rng, -.1f, .7f), Range(rng, -.7f, .7f));
                    mb.Ellipsoid(c, V(r, r * .8f, r), 10, 6, k == 0 ? "blossom" : "blossomLight");
                }
            }
            mb.Ellipsoid(trunk[2] + V(0, 2.2f, 0), V(1.5f, 1.15f, 1.5f), 10, 6, "blossom");
        }

        public static void Bamboo(MB mb, System.Random rng)
        {
            for (int i = 0; i < 9; i++)
            {
                float a = Range(rng, 0, Mathf.PI * 2), d = Range(rng, .1f, 1.4f), height = Range(rng, 6f, 9.5f);
                Vector3 foot = V(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d);
                Vector3 top = foot + V(Range(rng, -.9f, .9f), height, Range(rng, -.9f, .9f));
                mb.CylBetween(foot, top, .075f, .04f, 6, "bamboo");
                for (int k = 0; k < 3; k++)
                {
                    Vector3 c = Vector3.Lerp(foot, top, Range(rng, .62f, 1f)) + V(Range(rng, -.5f, .5f), 0, Range(rng, -.5f, .5f));
                    mb.Ellipsoid(c, V(Range(rng, .5f, .85f), Range(rng, .25f, .4f), Range(rng, .4f, .7f)), 8, 4, "bambooLeaf");
                }
            }
        }

        // ---------- backdrop ----------

        /// <summary>A limestone peak: a lumpy column with a rounded, mossy top.</summary>
        public static void Karst(MB mb, Vector3 foot, float radius, float height, System.Random rng, string rock, string moss)
        {
            const int sides = 10, rings = 7;
            float p1 = Range(rng, 0, 6.28f), p2 = Range(rng, 0, 6.28f), p3 = Range(rng, 0, 6.28f);
            float leanX = Range(rng, -.12f, .12f) * height, leanZ = Range(rng, -.12f, .12f) * height;
            Vector3 Point(int ring, int side)
            {
                float f = ring / (float)rings, theta = side / (float)sides * Mathf.PI * 2;
                float r = radius * (1 - .52f * Mathf.Pow(f, 1.5f)) * (1 + .1f * Mathf.Sin(f * 7 + p2));
                if (ring == rings) r *= .5f;
                r *= 1 + .17f * Mathf.Sin(theta * 3 + p1 + f * 1.5f) + .08f * Mathf.Sin(theta * 5 + p3);
                return foot + V(Mathf.Cos(theta) * r + leanX * f * f, height * f, Mathf.Sin(theta) * r + leanZ * f * f);
            }
            Vector3 apex = foot + V(leanX, height * 1.07f, leanZ);
            for (int ring = 0; ring < rings; ring++)
            {
                string material = ring >= rings - 2 ? moss : rock;
                for (int side = 0; side < sides; side++)
                {
                    Vector3 a = Point(ring, side), b = Point(ring + 1, side), c = Point(ring + 1, side + 1), d = Point(ring, side + 1);
                    Vector3 mid = (a + c) * .5f - foot; mid.y = 0;
                    mb.Quad(a, b, c, d, material, mid + Vector3.up * radius * .2f);
                }
            }
            for (int side = 0; side < sides; side++)
                mb.Tri(Point(rings, side), apex, Point(rings, side + 1), moss, Vector3.up);
        }

        /// <summary>A flat auspicious cloud (祥云): rounded lobes with an outline and spiral curls. It faces -Z.</summary>
        public static void SwirlCloud(MB mb, int variant)
        {
            float[][] lobes = variant == 0
                ? new[] { new[] { -1.7f, .45f, .55f }, new[] { -.85f, .85f, .78f }, new[] { .15f, 1.05f, .95f }, new[] { 1.15f, .75f, .72f }, new[] { 1.95f, .42f, .5f } }
                : new[] { new[] { -1.3f, .5f, .6f }, new[] { -.3f, .95f, .9f }, new[] { .8f, .7f, .7f }, new[] { 1.6f, .4f, .48f } };
            float left = lobes[0][0] - lobes[0][2] * .6f, right = lobes[lobes.Length - 1][0] + lobes[lobes.Length - 1][2] * .6f;
            void Body(string material, float grow, float z)
            {
                using (mb.At(V(0, 0, z)))
                {
                    foreach (var l in lobes) mb.Fan(V(l[0], l[1], 0), l[2] + grow, 22, material, -grow);
                    mb.QuadBoth(V(left - grow, -grow, 0), V(left - grow, .45f, 0), V(right + grow, .45f, 0), V(right + grow, -grow, 0), material);
                    // A tapering tail trailing off to one side.
                    mb.Tri(V(right, -grow, 0), V(right, .5f + grow, 0), V(right + 1.9f + grow, .05f, 0), material, Vector3.back);
                    mb.Tri(V(right, -grow, 0), V(right, .5f + grow, 0), V(right + 1.9f + grow, .05f, 0), material, Vector3.forward);
                }
            }
            Body("cloudOutline", .1f, .06f);
            Body("cloud", 0, 0);
            using (mb.At(V(0, 0, -.05f)))
                for (int i = 1; i < lobes.Length - 1; i++)
                {
                    var l = lobes[i];
                    float dir = i % 2 == 0 ? 1 : -1;
                    mb.ArcStrip(V(l[0], l[1] - .05f, 0), l[2] * .68f, l[2] * .14f, 200 * dir, (200 + 520) * dir, .11f, 28, "cloudOutline");
                }
        }

        /// <summary>A soft bank of mist that sits on the sea of clouds.</summary>
        public static void CloudPuff(MB mb)
        {
            mb.Ellipsoid(V(0, 0, 0), V(9, 2.6f, 6), 12, 6, "cloud");
            mb.Ellipsoid(V(6, .6f, 1), V(6, 2.2f, 4.5f), 12, 6, "cloud");
            mb.Ellipsoid(V(-6.5f, .3f, -1), V(5.5f, 2, 4), 12, 6, "cloud");
            mb.Ellipsoid(V(1, 1.6f, .5f), V(5, 2, 3.5f), 12, 6, "cloud");
        }
    }
}
