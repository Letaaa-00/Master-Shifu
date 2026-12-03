using UnityEngine;

namespace DigiPhant
{
    public sealed class DigiPhantFinale : MonoBehaviour
    {
        [SerializeField] Transform landing;
        [SerializeField] Transform master;
        [SerializeField] Transform dialogueCamera;
        [SerializeField] Font titleFont;
        [SerializeField] Font dialogueFont;

        Vector3 masterRestPosition;
        Quaternion masterRestRotation;

        void Awake()
        {
            if (!master) return;
            masterRestPosition = master.localPosition;
            masterRestRotation = master.localRotation;
        }

        public void DrawOpeningTitle(float alpha)
        {
            if (alpha <= 0) return;
            Color previousColor = GUI.color;
            float width = Screen.width, height = Screen.height;
            float scale = Mathf.Clamp(Mathf.Min(width / 1000f, height / 640f), .65f, 2f);
            GUI.color = new Color(0, 0, 0, alpha);
            GUI.DrawTexture(new Rect(0, 0, width, height), Texture2D.whiteTexture);
            GUI.color = new Color(1, 1, 1, alpha);
            var title = new GUIStyle(GUI.skin.label)
            {
                font = titleFont, alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.RoundToInt(68 * scale),
                normal = { textColor = new Color(1, .82f, .48f) }
            };
            var subtitle = new GUIStyle(GUI.skin.label)
            {
                font = dialogueFont, alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.RoundToInt(26 * scale),
                normal = { textColor = Color.white }
            };
            GUI.Label(new Rect(0, height * .35f, width, height * .20f), "Trials of the Elephant Master", title);
            GUI.Label(new Rect(width * .06f, height * .55f, width * .88f, height * .14f),
                "Complete every trial to become the Elephant Master.", subtitle);
            GUI.color = previousColor;
        }

        const float FirstLine = .8f;
        const float SecondLine = 4.2f;
        const float SalutePrompt = 7.6f;
        const float SaluteHold = .45f;
        public const float ReplyLength = 1.55f;
        const float FadeLength = 1.2f;
        float saluteSince = float.PositiveInfinity;
        float replyStartedAt = float.PositiveInfinity;
        public bool WaitingForSalute => HasLanded && Time.realtimeSinceStartup >= arrivedAt + SalutePrompt
            && float.IsPositiveInfinity(replyStartedAt);

        public void PollSalute(float now, bool detected)
        {
            if (now < arrivedAt + SalutePrompt || !float.IsPositiveInfinity(replyStartedAt)) return;
            if (!detected) saluteSince = float.PositiveInfinity;
            else if (float.IsPositiveInfinity(saluteSince)) saluteSince = now;
            else if (now - saluteSince >= SaluteHold) replyStartedAt = now;
        }

        public float ReplyProgress(float now) => Mathf.Clamp01((now - replyStartedAt) / ReplyLength);

        Vector3 departure;
        Vector3 previousCameraPosition;
        Quaternion previousCameraRotation;
        float arrivedAt;
        bool enRoute;
        public bool HasLanded { get; private set; }

        public void BeginFlight(Vector3 position)
        {
            if (!landing || !master || !dialogueCamera || HasLanded) return;
            departure = position;
            enRoute = true;
        }

        public bool GuideFlight(float phase, float lift, out Vector3 position, out Quaternion rotation)
        {
            position = default;
            rotation = default;
            if (!enRoute) return false;

            Vector3 target = landing.position;
            float progress = Mathf.SmoothStep(0, 1, (phase - .12f) / .78f);
            position = Vector3.Lerp(departure, target, progress);
            position.y += lift;
            Vector3 heading = target - departure;
            heading.y = 0;
            Quaternion course = heading.sqrMagnitude > .01f ? Quaternion.LookRotation(heading) : landing.rotation;
            rotation = Quaternion.Slerp(course, landing.rotation, Mathf.SmoothStep(0, 1, (phase - .75f) / .25f));
            return true;
        }

        public void Land(Camera camera, float now)
        {
            if (!enRoute) return;
            enRoute = false;
            HasLanded = true;
            arrivedAt = now;
            saluteSince = replyStartedAt = float.PositiveInfinity;
            previousCameraPosition = camera.transform.position;
            previousCameraRotation = camera.transform.rotation;
            var hud = transform.Find("Mountain Gate Trial HUD");
            if (hud) hud.gameObject.SetActive(false);
        }

        public void UpdateCamera(Camera camera, float now)
        {
            float elapsed = now - arrivedAt;
            float blend = Mathf.SmoothStep(0, 1, elapsed / 1.15f);
            camera.transform.SetPositionAndRotation(
                Vector3.Lerp(previousCameraPosition, dialogueCamera.position, blend),
                Quaternion.Slerp(previousCameraRotation, dialogueCamera.rotation, blend));
            if (master)
            {
                float bowWindow = Mathf.Clamp01((elapsed - .35f) / 1.3f);
                float bow = Mathf.Sin(bowWindow * Mathf.PI);
                float nodWindow = Mathf.Clamp01((elapsed - SecondLine) / .75f);
                float nod = Mathf.Sin(nodWindow * Mathf.PI);
                float breath = Mathf.Sin(elapsed * 3.2f) * .022f;
                master.localPosition = masterRestPosition + Vector3.up * (breath - .09f * bow);
                // The GLB uses Z-up geometry; rotate its authored root in stage space.
                master.localRotation = Quaternion.Euler(-11f * bow - 4f * nod, 6f * blend, 0)
                    * masterRestRotation;
            }
        }

        public void ResetFinale()
        {
            HasLanded = enRoute = false;
            if (master) master.SetLocalPositionAndRotation(masterRestPosition, masterRestRotation);
            var hud = transform.Find("Mountain Gate Trial HUD");
            if (hud) hud.gameObject.SetActive(true);
        }

        void OnGUI()
        {
            if (!HasLanded || Event.current.type != EventType.Repaint) return;
            float elapsed = Time.realtimeSinceStartup - arrivedAt;
            float replyElapsed = Time.realtimeSinceStartup - replyStartedAt;
            int depth = GUI.depth;
            Color color = GUI.color;
            GUI.depth = -900;
            float width = Screen.width;
            float height = Screen.height;
            float textScale = Mathf.Clamp(height / 720f, .75f, 2f);
            if (replyElapsed >= ReplyLength + FadeLength)
            {
                GUI.color = Color.black;
                GUI.DrawTexture(new Rect(0, 0, width, height), Texture2D.whiteTexture);
                GUI.color = color;
                var end = new GUIStyle(GUI.skin.label)
                {
                    font = titleFont, alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(48 * textScale),
                    fontStyle = FontStyle.Bold, normal = { textColor = new Color(1, .82f, .46f) }
                };
                GUI.Label(new Rect(0, 0, width, height), "To Be Continued", end);
            }
            else if (replyElapsed >= ReplyLength)
            {
                GUI.color = new Color(0, 0, 0, Mathf.InverseLerp(ReplyLength, ReplyLength + FadeLength, replyElapsed));
                GUI.DrawTexture(new Rect(0, 0, width, height), Texture2D.whiteTexture);
            }
            else if (elapsed >= FirstLine)
            {
                float panelWidth = Mathf.Min(width * .85f, 940 * textScale);
                Rect panel = new Rect((width - panelWidth) / 2, height * .76f, panelWidth, height * .18f);
                GUI.color = new Color(0, 0, 0, .78f);
                GUI.DrawTexture(panel, Texture2D.whiteTexture);
                GUI.color = color;
                var speaker = new GUIStyle(GUI.skin.label)
                {
                    font = dialogueFont, fontSize = Mathf.RoundToInt(24 * textScale), fontStyle = FontStyle.Bold,
                    normal = { textColor = new Color(1, .82f, .46f) }
                };
                var line = new GUIStyle(GUI.skin.label)
                {
                    font = dialogueFont, fontSize = Mathf.RoundToInt(28 * textScale), wordWrap = true,
                    normal = { textColor = Color.white }
                };
                bool prompt = elapsed >= SalutePrompt;
                GUI.Label(new Rect(panel.x + 18, panel.y + 9, panel.width - 36, 30 * textScale),
                    prompt ? "Final salute" : "Master Shifu", speaker);
                string words = prompt
                    ? (replyElapsed >= 0 ? "The Elephant Master returns the salute." : "P2: Bring your fist and palm together at chest height.")
                    : elapsed < SecondLine
                    ? "You have completed your trials. You are a true martial arts elephant now."
                    : "Your training is complete. Go forth and begin your journey.";
                GUI.Label(new Rect(panel.x + 18, panel.y + 38 * textScale, panel.width - 36, panel.height - 39 * textScale), words, line);
            }
            GUI.depth = depth;
            GUI.color = color;
        }
    }
}
