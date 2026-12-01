using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace DigiPhant
{
    public sealed class WoodenDummyTrial : MonoBehaviour
    {
        [SerializeField] Transform elephant;
        [SerializeField] Mesh dummyMesh;
        [SerializeField] Material[] dummyMaterials;
        [SerializeField] Vector3[] posts;
        [SerializeField] Vector3[] checkpoints;
        [SerializeField] bool hasJumpPlatform;

        const float PlatformRadius = 2.1f;
        int PlatformCheckpoint => checkpoints.Length - 2;
        Vector3 PlatformTop => checkpoints[PlatformCheckpoint];
        bool PlatformEnabled => hasJumpPlatform && checkpoints.Length >= 3;

        const float ArrivalRadius = 0.95f;
        const float PostClearance = 1.5f;

        static readonly Color Gold = new Color(1f, .75f, .29f);
        static readonly Color Jade = new Color(.48f, 1f, .72f);

        int checkpoint;
        float arrivalTime;
        LineRenderer ring;
        LineRenderer beacon;
        Material markerMaterial;
        Text title, progress;
        const float RevealSeconds = .48f;
        const float KnockbackSeconds = .72f;
        const float BallRadius = 2.55f;
        const float DummyScale = 3.3f;

        sealed class KickTarget
        {
            public Transform visual;
            public Vector3 position, approach, kickDirection;
            public Quaternion facing;
            public bool isBall, revealed;
            public float revealTime, knockbackTime;
        }

        KickTarget[] kickTargets;
        int activeTarget;
        LineRenderer route;

        void Start()
        {
            for (int i = 0; i < posts.Length; i++)
            {
                var post = new GameObject($"Trial wooden dummy {i + 1}");
                post.transform.SetParent(transform);
                post.transform.SetPositionAndRotation(posts[i], Quaternion.Euler(0, i % 2 == 0 ? 45 : -45, 0));
                post.transform.localScale = new Vector3(1.35f, 1.1f + i * .24f, 1.35f);
                post.AddComponent<MeshFilter>().sharedMesh = dummyMesh;
                post.AddComponent<MeshRenderer>().sharedMaterials = dummyMaterials;
            }

            if (PlatformEnabled)
            {
                var platform = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                platform.name = "Wide wooden jump platform";
                platform.transform.SetParent(transform);
                platform.transform.position = PlatformTop - Vector3.up * (PlatformTop.y * .5f);
                platform.transform.localScale = new Vector3(PlatformRadius * 2, PlatformTop.y * .5f, PlatformRadius * 2);
                platform.GetComponent<Renderer>().sharedMaterial = dummyMaterials[1];

                CreateKickTargets();
            }

            markerMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            markerMaterial.SetColor("_BaseColor", Gold);
            ring = CreateLine("Checkpoint ring", 48, true);
            beacon = CreateLine("Checkpoint light", 2, false);
            route = CreateLine("Gold trail to the ambush", 3, false);
            route.alignment = LineAlignment.TransformZ;
            route.transform.rotation = Quaternion.Euler(90, 0, 0);
            route.widthMultiplier = .23f;
            CreateHud();
            ResetTrial();
        }

        void LateUpdate()
        {
            if (!progress || !elephant) return;

            float pulse = .5f + .5f * Mathf.Sin(Time.time * 4f);
            ring.widthMultiplier = .065f + .04f * pulse;
            beacon.widthMultiplier = .1f + .08f * pulse;
            if (checkpoint >= checkpoints.Length)
            {
                if (kickTargets != null) UpdateKickTargets(Time.deltaTime);
                return;
            }

            Vector3 target = checkpoints[checkpoint];
            bool arrived = DistanceSquared(elephant.position, target) <= ArrivalRadius * ArrivalRadius
                && Mathf.Abs(elephant.position.y - target.y) <= .15f;
            arrivalTime = arrived ? arrivalTime + Time.deltaTime : 0;
            if (arrivalTime >= .18f)
            {
                checkpoint++;
                arrivalTime = 0;
                RefreshCheckpoint();
            }
        }

        void CreateKickTargets()
        {
            Vector3 landing = checkpoints[checkpoints.Length - 1];
            kickTargets = new[]
            {
                CreateKickTarget(1, landing + new Vector3(-5, 0, -8.5f), Vector3.back),
                CreateKickTarget(2, landing + new Vector3(-9.5f, 0, -9f), Vector3.back),
                CreateKickTarget(3, landing + new Vector3(-14f, 0, -8f), Vector3.back),
                CreateKickTarget(4, landing + new Vector3(-20f, 0, -4.3f), Vector3.left, isBall: true)
            };
        }

        KickTarget CreateKickTarget(int number, Vector3 position, Vector3 direction, bool isBall = false)
        {
            var target = new KickTarget
            {
                position = position,
                approach = position - direction * (isBall ? 4.4f : 3.65f),
                facing = Quaternion.LookRotation(direction),
                isBall = isBall
            };

            var prop = isBall ? GameObject.CreatePrimitive(PrimitiveType.Sphere) : new GameObject();
            prop.name = isBall ? "Giant training ball" : $"Giant masked dummy {number}";
            target.visual = prop.transform;
            prop.transform.SetParent(transform);
            if (isBall)
            {
                prop.transform.localScale = Vector3.one * (BallRadius * 2);
                prop.GetComponent<Renderer>().sharedMaterial = dummyMaterials[2];
                prop.GetComponent<Collider>().enabled = false;
                return target;
            }

            prop.transform.localScale = Vector3.one * DummyScale;
            prop.AddComponent<MeshFilter>().sharedMesh = dummyMesh;
            prop.AddComponent<MeshRenderer>().sharedMaterials = dummyMaterials;
            AddMaskPiece(prop.transform, "Red mask", new Vector3(0, 1.55f, -.2f), new Vector3(.52f, .25f, .14f), dummyMaterials[2]);
            AddMaskPiece(prop.transform, "Left eye", new Vector3(-.115f, 1.59f, -.28f), new Vector3(.13f, .045f, .024f), dummyMaterials[3]);
            AddMaskPiece(prop.transform, "Right eye", new Vector3(.115f, 1.59f, -.28f), new Vector3(.13f, .045f, .024f), dummyMaterials[3]);
            AddMaskPiece(prop.transform, "Training sash", new Vector3(0, .88f, -.12f), new Vector3(.45f, .14f, .24f), dummyMaterials[2]);
            return target;
        }

        static void AddMaskPiece(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.name = name;
            piece.transform.SetParent(parent, false);
            piece.transform.localPosition = position;
            piece.transform.localScale = size;
            piece.GetComponent<Renderer>().sharedMaterial = material;
            piece.GetComponent<Collider>().enabled = false;
        }

        void UpdateKickTargets(float deltaTime)
        {
            for (int i = 0; i < activeTarget; i++)
            {
                var cleared = kickTargets[i];
                if (cleared.knockbackTime >= KnockbackSeconds) continue;
                cleared.knockbackTime = Mathf.Min(KnockbackSeconds, cleared.knockbackTime + deltaTime);
                float phase = cleared.knockbackTime / KnockbackSeconds;
                float distance = (cleared.isBall ? 5f : 3.8f) * Mathf.SmoothStep(0, 1, phase);
                float height = cleared.isBall ? BallRadius : 1.15f * 4 * phase * (1 - phase) + .55f * phase;
                cleared.visual.position = cleared.position + cleared.kickDirection * distance + Vector3.up * height;
                float angle = cleared.isBall ? distance / BallRadius * Mathf.Rad2Deg : -82f * phase;
                cleared.visual.rotation = Quaternion.AngleAxis(angle, Vector3.Cross(Vector3.up, cleared.kickDirection)) * cleared.facing;
            }

            if (activeTarget >= kickTargets.Length) return;
            var target = kickTargets[activeTarget];
            if (!target.revealed && DistanceSquared(elephant.position, target.approach) <= 1.3f * 1.3f)
            {
                target.revealed = true;
                target.visual.gameObject.SetActive(true);
                RefreshCheckpoint();
            }

            if (!target.revealed || target.revealTime >= RevealSeconds) return;
            target.revealTime = Mathf.Min(RevealSeconds, target.revealTime + deltaTime);
            float rise = Mathf.SmoothStep(0, 1, target.revealTime / RevealSeconds);
            float heightAtRest = target.isBall ? BallRadius : 0;
            target.visual.position = target.position + Vector3.up * (heightAtRest - 6.5f * (1 - rise));
        }

        public void TryKickAmbush(Vector3 origin, Vector3 direction)
        {
            if (!isActiveAndEnabled || checkpoint < checkpoints.Length || kickTargets == null || activeTarget >= kickTargets.Length)
                return;

            var target = kickTargets[activeTarget];
            if (!target.revealed || target.revealTime < RevealSeconds) return;

            Vector3 offset = target.position - origin;
            offset.y = 0;
            float range = target.isBall ? 5.2f : 4.5f;
            if (Mathf.Abs(origin.y - target.position.y) > .4f ||
                offset.sqrMagnitude > range * range || Vector3.Dot(offset.normalized, direction) < .72f)
                return;

            target.kickDirection = offset.normalized;
            activeTarget++;
            RefreshCheckpoint();
        }

        public bool TryGetJumpTarget(Vector3 origin, out Vector3 target)
        {
            target = default;
            if (!isActiveAndEnabled || !PlatformEnabled || checkpoint >= checkpoints.Length)
                return false;

            if (checkpoint == PlatformCheckpoint &&
                DistanceSquared(origin, checkpoints[checkpoint - 1]) <= 1.4f * 1.4f)
            {
                target = PlatformTop;
                return true;
            }

            if (checkpoint == PlatformCheckpoint + 1 &&
                origin.y >= PlatformTop.y - .1f && DistanceSquared(origin, PlatformTop) <= PlatformRadius * PlatformRadius)
            {
                target = checkpoints[checkpoint];
                return true;
            }

            return false;
        }

        public Vector3 ConstrainPlatform(Vector3 origin, Vector3 destination, float groundHeight)
        {
            if (!isActiveAndEnabled || !PlatformEnabled) return destination;

            bool onPlatform = groundHeight >= PlatformTop.y - .1f;
            float limit = onPlatform ? PlatformRadius - .7f : PlatformRadius + .55f;
            float distance = DistanceSquared(destination, PlatformTop);
            bool blocked = onPlatform ? distance > limit * limit
                : distance < limit * limit && distance < DistanceSquared(origin, PlatformTop);
            return blocked ? new Vector3(origin.x, destination.y, origin.z) : destination;
        }

        public Vector3 BlockPosts(Vector3 origin, Vector3 destination)
        {
            if (!isActiveAndEnabled) return destination;

            foreach (Vector3 post in posts)
            {
                float nextDistance = DistanceSquared(destination, post);
                if (nextDistance < PostClearance * PostClearance && nextDistance < DistanceSquared(origin, post))
                    return new Vector3(origin.x, destination.y, origin.z);
            }
            return destination;
        }

        public void ResetTrial()
        {
            checkpoint = 0;
            arrivalTime = 0;
            activeTarget = 0;
            if (kickTargets != null)
            {
                foreach (var target in kickTargets)
                {
                    target.revealed = false;
                    target.revealTime = target.knockbackTime = 0;
                    target.visual.SetPositionAndRotation(target.position + Vector3.down * 6.5f, target.facing);
                    target.visual.gameObject.SetActive(false);
                }
            }
            if (progress) RefreshCheckpoint();
        }

        void RefreshCheckpoint()
        {
            bool complete = checkpoint >= checkpoints.Length;
            ring.enabled = beacon.enabled = !complete;
            route.enabled = false;
            progress.color = complete ? Jade : Gold;
            if (complete && kickTargets != null)
            {
                title.text = "Trial 2  |  Prodigal Kick";
                bool cleared = activeTarget >= kickTargets.Length;
                ring.enabled = beacon.enabled = !cleared;
                if (cleared)
                {
                    progress.text = $"Ambush cleared  ·  {kickTargets.Length}/{kickTargets.Length}";
                    return;
                }

                var target = kickTargets[activeTarget];
                progress.color = Gold;
                string instructionForTarget = target.revealed
                    ? target.isBall ? "Face the giant ball and show a V sign" : "Face the giant dummy and show a V sign"
                    : "Follow the gold trail to the next ring";
                progress.text = $"{activeTarget + 1}/{kickTargets.Length}  ·  {instructionForTarget}";
                PlaceMarker(target.revealed ? target.position : target.approach, target.revealed ? 6.8f : 2.8f);
                if (!target.revealed)
                {
                    route.enabled = true;
                    Vector3 lift = Vector3.up * .085f;
                    Vector3 start = activeTarget == 0 ? checkpoints[checkpoints.Length - 1] : kickTargets[activeTarget - 1].approach;
                    route.SetPosition(0, start + lift);
                    route.SetPosition(1, Vector3.Lerp(start, target.approach, .5f) + lift);
                    route.SetPosition(2, target.approach + lift);
                }
                return;
            }
            title.text = "Trial 1  |  Wooden Dummy Course";
            string instruction = PlatformEnabled && checkpoint == PlatformCheckpoint
                ? "Point up to jump onto the platform"
                : PlatformEnabled && checkpoint == PlatformCheckpoint + 1
                    ? "Release, then point up to jump down"
                    : "Head to the gold light";
            progress.text = complete
                ? $"Wooden Dummy Course complete  ·  {checkpoints.Length}/{checkpoints.Length}"
                : $"{instruction}  ·  {checkpoint + 1}/{checkpoints.Length}";
            if (complete) return;

            PlaceMarker(checkpoints[checkpoint], 1.8f);
        }

        void PlaceMarker(Vector3 target, float height)
        {
            Vector3 center = target + Vector3.up * .06f;
            for (int i = 0; i < ring.positionCount; i++)
            {
                float angle = 2 * Mathf.PI * i / ring.positionCount;
                ring.SetPosition(i, center + ArrivalRadius * new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)));
            }
            beacon.SetPosition(0, center);
            beacon.SetPosition(1, center + Vector3.up * height);
        }

        LineRenderer CreateLine(string objectName, int count, bool loop)
        {
            var line = new GameObject(objectName).AddComponent<LineRenderer>();
            line.transform.SetParent(transform);
            line.sharedMaterial = markerMaterial;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.startColor = line.endColor = Gold;
            line.positionCount = count;
            line.loop = loop;
            line.numCapVertices = 5;
            return line;
        }

        void CreateHud()
        {
            var canvas = new GameObject("Mountain Gate Trial HUD", typeof(Canvas), typeof(CanvasScaler));
            canvas.transform.SetParent(transform);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = .5f;

            var panel = new GameObject("Trial instructions", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvas.transform, false);
            var rect = (RectTransform)panel.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-18, -18);
            rect.sizeDelta = new Vector2(406, 82);
            var background = panel.GetComponent<Image>();
            background.color = new Color(.065f, .11f, .095f, .94f);
            background.raycastTarget = false;
            title = AddLabel(rect, "Trial 1  |  Wooden Dummy Course", 17, -11, Color.white, FontStyle.Bold);
            progress = AddLabel(rect, "", 15, -44, Gold, FontStyle.Normal);
        }

        static Text AddLabel(RectTransform parent, string value, int size, float top, Color color, FontStyle style)
        {
            var label = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            label.transform.SetParent(parent, false);
            label.rectTransform.anchorMin = new Vector2(0, 1);
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.pivot = new Vector2(.5f, 1);
            label.rectTransform.anchoredPosition = new Vector2(0, top);
            label.rectTransform.sizeDelta = new Vector2(-28, 28);
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.fontStyle = style;
            label.color = color;
            label.alignment = TextAnchor.MiddleLeft;
            label.raycastTarget = false;
            label.text = value;
            return label;
        }

        static float DistanceSquared(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return dx * dx + dz * dz;
        }

        void OnDestroy()
        {
            if (markerMaterial) Destroy(markerMaterial);
        }
    }
}
