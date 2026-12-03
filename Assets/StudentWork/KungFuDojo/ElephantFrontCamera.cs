using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DigiPhant
{
    /// <summary>
    /// A second camera that looks back at the elephant's face. It opens as a small picture in the
    /// bottom-right corner whenever the elephant kicks or flies, so the audience sees the move from
    /// the front while the main view stays behind the elephant for steering.
    ///
    /// It adds itself when the Kung Fu scene starts playing, so nothing needs wiring in the scene.
    /// To switch it off, untick "Show Front View" on the "Elephant Front Camera" object during Play,
    /// or set the default below to false.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class ElephantFrontCamera : MonoBehaviour
    {
        public bool showFrontView = true;
        [Range(.15f, .5f)] public float size = .32f;        // share of the screen's width and height
        [Min(0)] public float lingerSeconds = .9f;          // how long it stays after the move ends

        const float Margin = .02f;
        const float OpenSeconds = .16f;
        static readonly Color Frame = new Color(1f, .75f, .29f);

        DigiPhantLocomotion locomotion;
        Camera view;
        Transform landing;
        float shown, holdUntil;
        bool placed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AddToKungFuScene()
        {
            var found = FindFirstObjectByType<DigiPhantLocomotion>();
            if (!found || !found.followCamera || !GameObject.Find("Kung Fu Training Ground")) return;
            if (FindFirstObjectByType<ElephantFrontCamera>()) return;
            new GameObject("Elephant Front Camera").AddComponent<ElephantFrontCamera>().locomotion = found;
        }

        void Start()
        {
            if (!locomotion) locomotion = FindFirstObjectByType<DigiPhantLocomotion>();
            if (!locomotion || !locomotion.followCamera) { enabled = false; return; }
            Camera main = locomotion.followCamera;
            view = new GameObject("Front view").AddComponent<Camera>();
            view.transform.SetParent(transform, false);
            view.CopyFrom(main);
            view.depth = main.depth + 5;
            view.fieldOfView = 38;
            view.enabled = false;
            var landingSpot = GameObject.Find("Elephant Landing");
            if (landingSpot) landing = landingSpot.transform;
            // Same colour grade as the main view.
            var look = main.GetUniversalAdditionalCameraData();
            var mine = view.GetUniversalAdditionalCameraData();
            mine.renderPostProcessing = look.renderPostProcessing;
            mine.antialiasing = look.antialiasing;
            mine.dithering = look.dithering;
        }

        static bool IsShowMove(string action) =>
            action != null && (action.StartsWith("Kick") || action.StartsWith("Superman"));

        void LateUpdate()
        {
            if (!view) return;
            bool finale = locomotion.Finale && locomotion.Finale.HasLanded;
            bool flying = locomotion.CurrentAction != null && locomotion.CurrentAction.StartsWith("Superman");
            if (showFrontView && !finale && IsShowMove(locomotion.CurrentAction)) holdUntil = Time.time + lingerSeconds;
            bool open = showFrontView && !finale && Time.time < holdUntil;
            shown = finale ? 0 : Mathf.MoveTowards(shown, open ? 1 : 0, Time.deltaTime / OpenSeconds);
            view.enabled = shown > .01f;
            if (!view.enabled) { placed = false; return; }

            // The picture grows out of the bottom-right corner.
            float grow = Mathf.SmoothStep(0, 1, shown) * size;
            view.rect = new Rect(1 - Margin - grow, Margin * Screen.width / Mathf.Max(1, Screen.height), grow, grow);

            Transform elephant = locomotion.travelRoot;
            Vector3 forward = elephant.forward; forward.y = 0;
            forward = forward.sqrMagnitude > 1e-4f ? forward.normalized : Vector3.forward;
            Vector3 left = Vector3.Cross(forward, Vector3.up);
            Vector3 focus = elephant.position + Vector3.up * 1.9f;
            // Kick: low and off the elephant's left shoulder, where the kicking leg is.
            // Flight: further out and below, looking up at it against the sky.
            Vector3 eye = flying
                ? focus + forward * 10.5f + left * 3.5f + Vector3.down * 2.2f
                : focus + forward * 7.2f + left * 2.8f + Vector3.down * .5f;
            if (flying && landing)
            {
                // The flight ends facing the temple doors, so "in front" would be inside the hall.
                // Swing round to the elephant's side as it comes in to land.
                Vector3 toLanding = landing.position - elephant.position; toLanding.y = 0;
                float arriving = 1 - Mathf.Clamp01((toLanding.magnitude - 9) / 12);
                Vector3 side = focus + forward * 1.5f + left * 10f + Vector3.up * .6f;
                eye = Vector3.Lerp(eye, side, Mathf.SmoothStep(0, 1, arriving));
            }
            eye.y = Mathf.Max(eye.y, .7f + Mathf.Min(elephant.position.y, 0));
            if (!placed) { view.transform.position = eye; placed = true; }
            else view.transform.position = Vector3.Lerp(view.transform.position, eye, 1 - Mathf.Exp(-7 * Time.deltaTime));
            view.transform.rotation = Quaternion.LookRotation(focus - view.transform.position);
        }

        void OnGUI()
        {
            if (!view || !view.enabled || Event.current.type != EventType.Repaint) return;
            Rect r = view.pixelRect;
            var box = new Rect(r.x, Screen.height - r.yMax, r.width, r.height);
            const float line = 3;
            Color previous = GUI.color;
            GUI.color = Frame;
            GUI.DrawTexture(new Rect(box.x - line, box.y - line, box.width + line * 2, line), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(box.x - line, box.yMax, box.width + line * 2, line), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(box.x - line, box.y, line, box.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(box.xMax, box.y, line, box.height), Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
