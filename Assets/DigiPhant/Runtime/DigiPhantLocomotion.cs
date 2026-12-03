using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace DigiPhant
{
    public enum SignalCombination { Sum, Average }
    [Serializable] public class MovementSource
    {
        [Range(1, 4)] public int performer = 1;
        public Movement movement;
        [Range(-2, 2)] public float weight = 1;
    }
    [Serializable] public class MovementDriver
    {
        public SignalCombination combination = SignalCombination.Average;
        public MovementSource[] sources = Array.Empty<MovementSource>();
        [Range(0, 3)] public float sensitivity = 1;
        [Range(0, .5f)] public float deadZone = .12f;
        public bool TryRead(DigiPhantController controller, float now, out float value)
        {
            value = 0;
            float totalWeight = 0;
            foreach (var source in sources)
            {
                if (source == null || Mathf.Abs(source.weight) < .0001f) continue;
                if (!controller.TryReadMovement(source.performer, source.movement, now, out float input)) return false;
                value += input * source.weight;
                totalWeight += Mathf.Abs(source.weight);
            }
            if (totalWeight == 0) return true; // An empty mapping leaves this channel at zero.
            if (combination == SignalCombination.Average) value /= totalWeight;
            value = Mathf.Clamp(value * sensitivity, -1, 1);
            value = Mathf.Abs(value) <= deadZone ? 0 : Mathf.Sign(value) * Mathf.InverseLerp(deadZone, 1, Mathf.Abs(value));
            return true;
        }
    }

    public class DigiPhantLocomotion : MonoBehaviour
    {
        public bool enableLocomotion = true;
        public bool useHandGestures;
        public AnimationClip crouch;
        [Min(.1f)] public float jumpHeight = .8f;
        public Transform travelRoot;
        public Animator elephantAnimator;
        public Transform animationMotionRoot;
        public Camera followCamera;
        [SerializeField] bool useRearFollowCamera;
        [SerializeField] bool playCameraIntro;
        [SerializeField] AnimationClip introMartialArts;
        [SerializeField] AnimationClip finaleSalute;
        const float OpeningTitleSeconds = 2.55f;
        const float IntroShotSeconds = 3.8f;
        const float IntroRevealSeconds = .7f;
        static readonly Vector3 RearCameraOffset = new Vector3(0, 6.5f, -9.5f);
        static readonly Vector3 RearCameraAim = new Vector3(0, 1f, 3f);
        float introStartedAt = float.NegativeInfinity;
        float OpeningTitleElapsed => Time.realtimeSinceStartup - introStartedAt;
        float IntroElapsed => OpeningTitleElapsed - (Finale ? OpeningTitleSeconds : 0);
        public bool CameraIntroActive => IntroElapsed < IntroShotSeconds + IntroRevealSeconds;
        public float CameraIntroReveal => Mathf.SmoothStep(0, 1, (IntroElapsed - IntroShotSeconds) / IntroRevealSeconds);
        public bool followElephant = true;
        public AnimationClip idle, walk, run, backward, turnLeft, turnRight, walkLeft, walkRight, runLeft, runRight;
        public MovementDriver forward = new MovementDriver { sources = new[] { new MovementSource { movement = Movement.LeftHandHeight } } };
        public MovementDriver steering = new MovementDriver { sources = new[] { new MovementSource { movement = Movement.Lean } } };
        [Min(.01f)] public float walkSpeed = 1.8f;
        [Min(.01f)] public float runSpeed = 4.5f;
        [Min(.01f)] public float backwardSpeed = 1.2f;
        [Min(0)] public float turnDegreesPerSecond = 60;
        [Range(.2f, .95f)] public float runThreshold = .65f;
        [Min(.01f)] public float animationBlendSeconds = .25f;
        [Range(0, 20)] public float inputSmoothing = 6;
        [Tooltip("Maximum travel distance from the starting point, in Unity units. Zero disables the limit.")]
        [Min(0)] public float stageRadius = 15;
        [Range(-1, 1)] public float testForward;
        [Range(-1, 1)] public float testSteering;
        public string CurrentAction { get; private set; } = "Idle";
        public float CurrentSpeed { get; private set; }
        public bool AnimationActive => graph.IsValid();
        DigiPhantController controller;
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        AnimationClipPlayable[] playables;
        AnimationClip[] clips;
        readonly string[] actions = { "Idle", "Walk", "Run", "Backward", "Turn left", "Turn right", "Walk left", "Walk right", "Run left", "Run right", "Jump", "Crouch" };
        readonly Dictionary<Transform, Pose> restPose = new Dictionary<Transform, Pose>();
        Vector3 startPosition, cameraOffset, cameraStart, motionPosition;
        Quaternion startRotation, motionRotation, cameraStartRotation, cameraHeading;
        bool initialised;
        bool previousAnimatorEnabled, previousRootMotion;
        AnimatorCullingMode previousCulling;
        RuntimeAnimatorController previousController;
        const int JumpAction = 10;
        const int CrouchAction = 11;
        const float JumpDuration = .75f;
        const float KickDuration = .65f;
        float throttle, turn, cycle;
        const float FlightDuration = 3.1f;
        [SerializeField, Min(1)] float flightHeight = 12f;
        [SerializeField, Tooltip("Optional cape prefab. Its local origin attaches above the elephant’s back.")]
        GameObject flightCapePrefab;
        float flightTime = FlightDuration;
        bool flightHeld;
        GameObject cape;
        Mesh capeMesh;
        Material capeMaterial;
        readonly Vector3[] capeVertices = new Vector3[45];
        Vector3 capeAnchor;
        float capeWidth, capeLength;
        float flightLift;
        float jumpTime = JumpDuration, jumpSpeed, crouchTime;
        float lastJumpSignal = float.NegativeInfinity;
        float kickTime = KickDuration, lastKickSignal = float.NegativeInfinity;
        BoneControl kickLeg;

        WoodenDummyTrial woodenDummyTrial;
        public DigiPhantFinale Finale { get; private set; }
        bool guidedJump;
        float groundHeight;
        Vector3 guidedJumpOrigin, guidedJumpTarget;

        void OnEnable()
        {
            controller = GetComponent<DigiPhantController>();
            woodenDummyTrial = GetComponent<WoodenDummyTrial>();
            Finale = GetComponent<DigiPhantFinale>();
            if (playCameraIntro && Application.isPlaying && !Application.isBatchMode &&
                followElephant && useRearFollowCamera && followCamera)
                introStartedAt = Time.realtimeSinceStartup;
        }
        public bool Initialise()
        {
            if (initialised) return true;
            if (!travelRoot || !elephantAnimator || !animationMotionRoot || !idle || !walk || !run || !backward || !turnLeft || !turnRight)
            { CurrentAction = "Locomotion setup incomplete"; return false; }
            controller = GetComponent<DigiPhantController>();
            kickLeg = Array.Find(controller.controls, control => control != null && control.label == "Front left leg");
            startPosition = travelRoot.position;
            groundHeight = startPosition.y;
            startRotation = travelRoot.rotation;
            if (followCamera)
            {
                cameraStart = followCamera.transform.position;
                cameraStartRotation = followCamera.transform.rotation;
                cameraOffset = cameraStart - startPosition;
                if (followElephant && useRearFollowCamera) UpdateFollowCamera(startPosition, 0, snap: true);
            }
            motionPosition = animationMotionRoot.localPosition;
            motionRotation = animationMotionRoot.localRotation;
            foreach (var bone in elephantAnimator.GetComponentsInChildren<Transform>())
                restPose[bone] = new Pose(bone.localPosition, bone.localRotation);
            initialised = true;
            return true;
        }
        bool StartAnimation()
        {
            if (graph.IsValid()) return true;
            if (!Initialise()) return false;
            previousAnimatorEnabled = elephantAnimator.enabled;
            previousRootMotion = elephantAnimator.applyRootMotion;
            previousCulling = elephantAnimator.cullingMode;
            previousController = elephantAnimator.runtimeAnimatorController;
            elephantAnimator.runtimeAnimatorController = null;
            elephantAnimator.applyRootMotion = false;
            elephantAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            elephantAnimator.enabled = true;
            graph = PlayableGraph.Create("DigiPhant locomotion");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            clips = new[] { idle, walk, run, backward, turnLeft, turnRight, walkLeft ? walkLeft : walk,
                walkRight ? walkRight : walk, runLeft ? runLeft : run, runRight ? runRight : run, run, crouch ? crouch : idle,
                introMartialArts ? introMartialArts : idle, finaleSalute ? finaleSalute : idle };
            mixer = AnimationMixerPlayable.Create(graph, clips.Length);
            playables = new AnimationClipPlayable[clips.Length];
            for (int i = 0; i < clips.Length; i++)
            {
                playables[i] = AnimationClipPlayable.Create(graph, clips[i]);
                playables[i].SetApplyFootIK(false);
                graph.Connect(playables[i], 0, mixer, i);
                mixer.SetInputWeight(i, i == 0 ? 1 : 0);
            }
            var output = AnimationPlayableOutput.Create(graph, "Elephant gait", elephantAnimator);
            output.SetSourcePlayable(mixer);
            graph.Play();
            return true;
        }
        public bool InputsVisible(float now)
        {
            if (!enableLocomotion || useHandGestures) return true;
            if (controller == null) controller = GetComponent<DigiPhantController>();
            foreach (var driver in new[] { forward, steering })
                foreach (var source in driver.sources)
                    if (source != null && Mathf.Abs(source.weight) > .0001f &&
                        !controller.IsMovementVisible(source.performer, source.movement, now)) return false;
            return true;
        }
        public void ClampPerformers(int count)
        {
            foreach (var driver in new[] { forward, steering })
                foreach (var source in driver.sources)
                    if (source != null) source.performer = Mathf.Clamp(source.performer, 1, count);
            StopMotion();
        }
        public void StopMotion()
        {
            testForward = testSteering = throttle = turn = CurrentSpeed = 0;
            CurrentAction = "Idle";
            jumpTime = JumpDuration;
            flightTime = FlightDuration;
            flightHeld = false;
            flightLift = 0;
            if (cape) cape.SetActive(false);
            guidedJump = false;
            jumpSpeed = crouchTime = 0;
            lastJumpSignal = float.NegativeInfinity;
            lastKickSignal = float.NegativeInfinity;
            kickTime = KickDuration;
            if (initialised && travelRoot)
            {
                Vector3 ground = travelRoot.position;
                ground.y = groundHeight;
                travelRoot.position = ground;
                UpdateFollowCamera(ground, 0, snap: true);
            }
        }
        public bool Evaluate(float now, float dt)
        {
            if (!enableLocomotion) { StopAnimation(); return false; }
            if (!StartAnimation()) return false;
            if (Finale && Finale.HasLanded)
            {
                if (followCamera) Finale.UpdateCamera(followCamera, now);
                Finale.PollSalute(now, controller.ReadHand(now)?.salute == true);
                float progress = Finale.ReplyProgress(now);
                if (finaleSalute && progress > 0)
                {
                    int salute = clips.Length - 1;
                    float weight = Mathf.SmoothStep(0, 1, progress / .12f)
                        * (1 - Mathf.SmoothStep(0, 1, (progress - .82f) / .18f));
                    mixer.SetInputWeight(0, 1 - weight);
                    mixer.SetInputWeight(salute, weight);
                    playables[salute].SetTime(progress * Mathf.Max(0, finaleSalute.length - .01f));
                    graph.Evaluate(0);
                    animationMotionRoot.localPosition = motionPosition;
                    animationMotionRoot.localRotation = motionRotation;
                }
                return true;
            }
            if (CameraIntroActive)
            {
                UpdateIntroCamera();
                if (introMartialArts)
                {
                    const float flourishStart = .42f;
                    const float flourishLength = 2.15f;
                    float progress = Mathf.Clamp01((IntroElapsed - flourishStart) / flourishLength);
                    float weight = Mathf.SmoothStep(0, 1, progress / .13f)
                        * (1 - Mathf.SmoothStep(0, 1, (progress - .83f) / .17f));
                    int flourish = clips.Length - 2;
                    mixer.SetInputWeight(0, 1 - weight);
                    mixer.SetInputWeight(flourish, weight);
                    playables[flourish].SetTime(progress * Mathf.Max(0, introMartialArts.length - .01f));
                    graph.Evaluate(0);
                    animationMotionRoot.localPosition = motionPosition;
                    animationMotionRoot.localRotation = motionRotation;
                }
                return true;
            }
            dt = Mathf.Clamp(dt, 0, .1f);
            float desiredForward = testForward, desiredTurn = testSteering;
            bool valid = true;
            bool handMode = controller.inputMode == InputMode.Camera && useHandGestures;
            bool team = handMode && controller.performerCount == 3;
            bool crouching = false;
            if (handMode)
            {
                var hand = controller.ReadHand(now);
                bool flightSignal = team && hand?.fly == true;
                if (flightSignal && !flightHeld && flightTime >= FlightDuration)
                {
                    flightTime = 0;
                    if (Finale) Finale.BeginFlight(travelRoot.position);
                    jumpTime = JumpDuration;
                    kickTime = KickDuration;
                    guidedJump = false;
                }
                flightHeld = flightSignal;
                string gesture = flightTime < FlightDuration ? null : team ? hand?.special : hand?.action;
                if (gesture == "jump" && kickTime >= KickDuration)
                {
                    if (jumpTime >= JumpDuration && now - lastJumpSignal > .25f)
                    {
                        jumpTime = 0;
                        jumpSpeed = Mathf.Max(0, CurrentSpeed);
                        guidedJump = woodenDummyTrial && woodenDummyTrial.TryGetJumpTarget(travelRoot.position, out guidedJumpTarget);
                        if (guidedJump)
                        {
                            guidedJumpOrigin = travelRoot.position;
                            guidedJumpTarget.y += startPosition.y;
                            Vector3 heading = guidedJumpTarget - guidedJumpOrigin;
                            heading.y = 0;
                            if (heading.sqrMagnitude > .001f)
                                travelRoot.rotation = Quaternion.LookRotation(heading);
                        }
                    }
                    lastJumpSignal = now;
                }
                if (gesture == "kick")
                {
                    if (kickLeg != null && jumpTime >= JumpDuration && kickTime >= KickDuration && now - lastKickSignal > .25f)
                        kickTime = 0;
                    lastKickSignal = now;
                }
                crouching = gesture == "crouch";
                desiredForward = hand?.action == "forward" ? runThreshold : hand?.action == "backward" ? -.8f : 0;
                valid = team ? hand != null : desiredForward != 0 && !crouching;
                desiredTurn = valid ? Mathf.Clamp(hand.turn, -1, 1) : 0;
            }
            else if (controller.inputMode == InputMode.Camera)
            {
                bool moving = forward.TryRead(controller, now, out desiredForward);
                bool turning = steering.TryRead(controller, now, out desiredTurn);
                valid = moving && turning;
            }
            if (!valid) { throttle = turn = 0; }
            else
            {
                float blend = inputSmoothing <= 0 ? 1 : 1 - Mathf.Exp(-inputSmoothing * dt);
                throttle = Mathf.Lerp(throttle, Mathf.Clamp(desiredForward, -1, 1), blend);
                turn = Mathf.Lerp(turn, Mathf.Clamp(desiredTurn, -1, 1), blend);
            }
            if (Mathf.Abs(throttle) < .015f) throttle = 0;
            if (Mathf.Abs(turn) < .015f) turn = 0;
            bool running = throttle > runThreshold;
            CurrentSpeed = throttle < 0 ? throttle * backwardSpeed : throttle <= runThreshold
                ? throttle / runThreshold * walkSpeed : Mathf.Lerp(walkSpeed, runSpeed, Mathf.InverseLerp(runThreshold, 1, throttle));
            int action = throttle < 0 ? 3 : throttle > 0 ? (running ? 2 : 1) : turn < 0 ? 4 : turn > 0 ? 5 : 0;
            if (throttle > 0 && Mathf.Abs(turn) > .15f) action = running ? (turn < 0 ? 8 : 9) : (turn < 0 ? 6 : 7);
            bool flying = team && flightTime < FlightDuration;
            if (flying)
            {
                flightTime = Mathf.Min(FlightDuration, flightTime + dt);
                CurrentSpeed = runSpeed * 1.65f;
                action = 2;
            }
            else if (!team)
            {
                flightTime = FlightDuration;
                flightHeld = false;
            }
            bool jumping = handMode && jumpTime < JumpDuration;
            if (jumping)
            {
                jumpTime = Mathf.Min(JumpDuration, jumpTime + dt);
                action = JumpAction;
                if (!team || guidedJump)
                {
                    CurrentSpeed = controller.ReadHand(now) != null ? jumpSpeed : 0;
                    turn = 0;
                }
            }
            bool kicking = handMode && kickTime < KickDuration;
            if (kicking)
            {
                if (!team)
                {
                    action = 0;
                    CurrentSpeed = turn = throttle = 0;
                }
                float strikeTime = KickDuration * .52f;
                bool beforeStrike = kickTime < strikeTime;
                kickTime = Mathf.Min(KickDuration, kickTime + dt);
                if (beforeStrike && kickTime >= strikeTime && woodenDummyTrial)
                    woodenDummyTrial.TryKickAmbush(travelRoot.position, travelRoot.forward);
            }
            else if (!jumping && crouching)
            {
                action = CrouchAction;
                CurrentSpeed = 0;
                if (!team) turn = 0;
            }
            if (!handMode)
            {
                jumpTime = JumpDuration;
                guidedJump = false;
                kickTime = KickDuration;
            }
            float crouchEnd = Mathf.Max(0, clips[CrouchAction].length - .01f);
            crouchTime = Mathf.MoveTowards(crouchTime, crouching ? crouchEnd : 0, dt * 2);
            CurrentAction = flying ? "Superman flight" : kicking ? "Kick" : actions[action];
            float animationRate = action == 0 ? 1 : throttle != 0
                ? Mathf.Max(.15f, Mathf.Abs(CurrentSpeed) / (throttle < 0 ? backwardSpeed : running ? runSpeed : walkSpeed))
                : Mathf.Max(.15f, Mathf.Abs(turn) * turnDegreesPerSecond / 18.75f);
            cycle += dt * animationRate / Mathf.Max(.01f, clips[action].length);
            cycle = Mathf.Repeat(cycle, 1);
            float weightBlend = 1 - Mathf.Exp(-dt / Mathf.Max(.01f, animationBlendSeconds));
            for (int i = 0; i < clips.Length; i++)
            {
                mixer.SetInputWeight(i, Mathf.Lerp(mixer.GetInputWeight(i), i == action ? 1 : 0, weightBlend));
                float time = i == JumpAction ? jumpTime / JumpDuration * clips[i].length
                    : i == CrouchAction ? crouchTime : cycle * clips[i].length;
                playables[i].SetTime(time);
            }
            graph.Evaluate(0);
            // The travel parent alone owns world movement. Remove exported motion-node drift.
            animationMotionRoot.localPosition = motionPosition;
            animationMotionRoot.localRotation = motionRotation;
            travelRoot.Rotate(Vector3.up, turn * turnDegreesPerSecond * dt, Space.World);
            Vector3 destination = travelRoot.position + travelRoot.forward * CurrentSpeed * dt;
            if (stageRadius > 0)
            {
                Vector3 offset = destination - startPosition;
                offset.y = 0;
                if (offset.magnitude > stageRadius)
                {
                    destination = startPosition + Vector3.ClampMagnitude(offset, stageRadius);
                    CurrentAction += " · stage edge";
                }
            }
            float jumpPhase = jumpTime / JumpDuration;
            float jumpArc = jumping ? jumpHeight * 4 * jumpPhase * (1 - jumpPhase) : 0;
            if (guidedJump)
            {
                destination = Vector3.Lerp(guidedJumpOrigin, guidedJumpTarget, jumpPhase);
                // Rise above the platform edge first when jumping up, and clear it before descending.
                float easedHeight = guidedJumpTarget.y > guidedJumpOrigin.y
                    ? 1 - Mathf.Pow(1 - jumpPhase, 3)
                    : jumpPhase * jumpPhase * jumpPhase;
                destination.y = Mathf.Lerp(guidedJumpOrigin.y, guidedJumpTarget.y, easedHeight) + jumpArc;
                if (jumpTime >= JumpDuration)
                {
                    groundHeight = guidedJumpTarget.y;
                    guidedJump = false;
                }
            }
            else
            {
                flightLift = flying ? flightHeight * Mathf.SmoothStep(0, 1, flightTime / .55f)
                    * (1 - Mathf.SmoothStep(0, 1, (flightTime - 1.65f) / (FlightDuration - 1.65f))) : 0;
                destination.y = groundHeight + jumpArc + flightLift;
                if (!flying && woodenDummyTrial)
                {
                    destination = woodenDummyTrial.BlockPosts(travelRoot.position, destination);
                    destination = woodenDummyTrial.ConstrainPlatform(travelRoot.position, destination, groundHeight);
                }
            }
            if (flying && Finale && Finale.GuideFlight(flightTime / FlightDuration, flightLift,
                out Vector3 landingPosition, out Quaternion landingRotation))
            {
                destination = landingPosition;
                travelRoot.rotation = landingRotation;
                if (flightTime >= FlightDuration && followCamera)
                {
                    CurrentSpeed = throttle = turn = 0;
                    CurrentAction = "Trial complete";
                    groundHeight = destination.y;
                    mixer.SetInputWeight(0, 1);
                    for (int i = 1; i < clips.Length; i++) mixer.SetInputWeight(i, 0);
                    graph.Evaluate(0);
                    animationMotionRoot.localPosition = motionPosition;
                    animationMotionRoot.localRotation = motionRotation;
                    Finale.Land(followCamera, now);
                }
            }
            travelRoot.position = destination;
            UpdateCape(flying && flightTime < FlightDuration);
            if (!Finale || !Finale.HasLanded) UpdateFollowCamera(destination, dt);
            return true;
        }
        void UpdateCape(bool flying)
        {
            if (!flying)
            {
                if (cape) cape.SetActive(false);
                return;
            }
            if (!cape)
            {
                var elephant = elephantAnimator.GetComponentInChildren<SkinnedMeshRenderer>();
                Bounds bounds = elephant ? elephant.bounds : new Bounds(travelRoot.position + Vector3.up * 1.5f, new Vector3(2, 3, 4));
                Vector3 center = travelRoot.InverseTransformPoint(bounds.center);
                float height = Mathf.Max(1, bounds.size.y);
                capeAnchor = new Vector3(center.x, center.y + height * .40f, center.z + height * .32f);
                if (flightCapePrefab)
                {
                    cape = Instantiate(flightCapePrefab, travelRoot, false);
                    cape.transform.localPosition += capeAnchor;
                    return;
                }
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (!shader) return;
                capeWidth = height * .67f;
                capeLength = height * 1.45f;
                cape = new GameObject("Superman cape");
                cape.transform.SetParent(travelRoot, false);
                capeMesh = new Mesh { name = "Flight cape" };
                capeMesh.MarkDynamic();
                cape.AddComponent<MeshFilter>().sharedMesh = capeMesh;
                capeMaterial = new Material(shader) { color = new Color(.75f, .035f, .07f) };
                capeMaterial.SetFloat("_Cull", 0);
                cape.AddComponent<MeshRenderer>().sharedMaterial = capeMaterial;
                var indices = new int[8 * 4 * 6];
                int index = 0;
                for (int row = 0; row < 8; row++)
                    for (int col = 0; col < 4; col++)
                    {
                        int vertex = row * 5 + col;
                        indices[index++] = vertex;
                        indices[index++] = vertex + 1;
                        indices[index++] = vertex + 5;
                        indices[index++] = vertex + 1;
                        indices[index++] = vertex + 6;
                        indices[index++] = vertex + 5;
                    }
                capeMesh.vertices = capeVertices;
                capeMesh.triangles = indices;
            }
            cape.SetActive(true);
            if (!capeMesh) return;
            float unfold = Mathf.Clamp01(flightTime / .32f);
            for (int row = 0; row <= 8; row++)
                for (int col = 0; col <= 4; col++)
                {
                    float length = row / 8f, side = col / 4f - .5f;
                    float wave = Mathf.Sin(length * 9 - flightTime * 16 + side * 2) * .17f * length;
                    capeVertices[row * 5 + col] = capeAnchor + new Vector3(
                        side * capeWidth * Mathf.Lerp(.58f, 1, length),
                        length * .22f + wave, -length * capeLength * unfold);
                }
            capeMesh.vertices = capeVertices;
            capeMesh.RecalculateNormals();
            capeMesh.RecalculateBounds();
        }

        public bool ApplyKickPose(BoneControl control)
        {
            if (control != kickLeg || kickTime >= KickDuration || control.bones == null)
                return false;

            float phase = kickTime / KickDuration;
            float amount;
            if (phase < .28f)
                amount = Mathf.SmoothStep(0, -.30f, phase / .28f);
            else if (phase < .52f)
                amount = Mathf.SmoothStep(-.30f, 1.55f, (phase - .28f) / .24f);
            else
                amount = Mathf.SmoothStep(1.55f, 0, (phase - .52f) / .48f);

            foreach (var bone in control.bones)
                if (bone) bone.localRotation *= Quaternion.AngleAxis(amount * control.degrees, control.localAxis.normalized);
            return true;
        }

        void UpdateIntroCamera()
        {
            float time = Mathf.Clamp01(IntroElapsed / IntroShotSeconds);
            float eased = time * time * time * (time * (time * 6 - 15) + 10);
            float angle = Mathf.PI * eased;
            float radius = Mathf.Lerp(16f, -RearCameraOffset.z, eased);
            float height = Mathf.Lerp(10f, RearCameraOffset.y, eased) - Mathf.Sin(angle) * 2f;
            Vector3 orbit = new Vector3(Mathf.Sin(angle) * radius, height, Mathf.Cos(angle) * radius);
            Vector3 aim = Vector3.Lerp(new Vector3(0, 2.25f, .5f), RearCameraAim, eased);
            Vector3 eye = startPosition + startRotation * orbit;
            Vector3 target = startPosition + startRotation * aim;
            followCamera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
            cameraHeading = startRotation;
        }

        void OnGUI()
        {
            if (!CameraIntroActive || Event.current.type != EventType.Repaint) return;
            float height = Screen.height * .12f;
            float shift = height * CameraIntroReveal;
            int previousDepth = GUI.depth;
            Color previousColor = GUI.color;
            GUI.depth = -1000;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0, -shift, Screen.width, height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, Screen.height - height + shift, Screen.width, height), Texture2D.whiteTexture);
            GUI.color = previousColor;
            if (Finale && OpeningTitleElapsed < OpeningTitleSeconds)
                Finale.DrawOpeningTitle(1 - Mathf.SmoothStep(0, 1, (OpeningTitleElapsed - 1.95f) / .60f));
            GUI.depth = previousDepth;
        }

        void UpdateFollowCamera(Vector3 position, float dt, bool snap = false)
        {
            if (!followElephant || !followCamera) return;
            if (!useRearFollowCamera)
            {
                followCamera.transform.position = position + cameraOffset;
                return;
            }

            Quaternion heading = Quaternion.LookRotation(travelRoot.forward, Vector3.up);
            cameraHeading = snap ? heading : Quaternion.Slerp(cameraHeading, heading, 1 - Mathf.Exp(-9 * dt));
            // Track the travel plane so the view stays level through a jump.
            position.y = groundHeight + flightLift;
            float flightFraming = Mathf.Clamp01(flightLift / flightHeight);
            Vector3 eye = position + cameraHeading * (RearCameraOffset + new Vector3(0, 3f, -5f) * flightFraming);
            Vector3 target = position + cameraHeading * RearCameraAim;
            followCamera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
        }

        public void ResetPosition()
        {
            if (!Initialise()) return;
            groundHeight = startPosition.y;
            StopMotion();
            travelRoot.SetPositionAndRotation(startPosition, startRotation);
            if (followElephant && followCamera && useRearFollowCamera)
                UpdateFollowCamera(startPosition, 0, snap: true);
            else if (followCamera)
                followCamera.transform.position = cameraStart;
            controller.InvalidateCalibration();
            if (woodenDummyTrial) woodenDummyTrial.ResetTrial();
            if (Finale) Finale.ResetFinale();
        }
        public void StopAnimation()
        {
            if (!graph.IsValid()) return;
            graph.Destroy();
            if (elephantAnimator)
            {
                elephantAnimator.runtimeAnimatorController = previousController;
                elephantAnimator.applyRootMotion = previousRootMotion;
                elephantAnimator.cullingMode = previousCulling;
                elephantAnimator.enabled = previousAnimatorEnabled;
            }
            foreach (var pair in restPose)
                if (pair.Key) { pair.Key.localPosition = pair.Value.position; pair.Key.localRotation = pair.Value.rotation; }
            StopMotion();
        }
        void OnDisable()
        {
            introStartedAt = float.NegativeInfinity;
            StopAnimation();
            if (cape) Destroy(cape);
            if (capeMesh) Destroy(capeMesh);
            if (capeMaterial) Destroy(capeMaterial);
            if (initialised)
            {
                if (travelRoot) travelRoot.SetPositionAndRotation(startPosition, startRotation);
                if (followCamera) followCamera.transform.SetPositionAndRotation(cameraStart, cameraStartRotation);
            }
            initialised = false;
            restPose.Clear();
        }
        public void DrawControls(float width)
        {
            var label = new GUIStyle(GUI.skin.label) { wordWrap = true };
            bool selected = GUILayout.Toggle(enableLocomotion, "Enable locomotion");
            if (selected != enableLocomotion) { enableLocomotion = selected; StopMotion(); }
            if (!enableLocomotion) return;
            GUILayout.Label(CurrentAction + " | " + Mathf.Abs(CurrentSpeed).ToString("0.0") + " units/s", label, GUILayout.Width(width));
            if (controller.inputMode == InputMode.TestSliders)
            {
                GUILayout.Label("Travel: backward / stop / forward", label, GUILayout.Width(width));
                testForward = GUILayout.HorizontalSlider(testForward, -1, 1);
                GUILayout.Label("Turn: left / straight / right", label, GUILayout.Width(width));
                testSteering = GUILayout.HorizontalSlider(testSteering, -1, 1);
                if (GUILayout.Button("Stop moving")) StopMotion();
            }
            else
            {
                bool handDriving = GUILayout.Toggle(useHandGestures, controller.performerCount == 3 ? "Three-player gesture driving" : "P1 right-hand driving");
                if (handDriving != useHandGestures) { useHandGestures = handDriving; StopMotion(); }
                if (useHandGestures)
                {
                    string gesture = controller.ReadHand(Time.realtimeSinceStartup)?.action ?? "None";
                    string detail = controller.HandModelAvailable ? "P1 gesture: " + gesture
                        : "Gesture model unavailable or camera is connecting";
                    if (controller.performerCount == 3)
                    {
                        var team = controller.ReadHand(Time.realtimeSinceStartup);
                        detail = $"Green: {team?.action ?? ""} | Blue: {team?.special ?? ""} | Orange: {team?.turn ?? 0:+0.00;-0.00;0.00}";
                        GUILayout.Label(detail + "\nGreen: palm / fist. Blue: point up / down or make two fists. Orange: aim open palm. All: raise both arms to fly.", label, GUILayout.Width(width));
                    }
                    else GUILayout.Label(detail + "\nOpen palm / fist: walk / reverse. Turn your head to steer. Point up / down: jump / crouch. V sign: kick.", label, GUILayout.Width(width));
                }
                else GUILayout.Label("Speed and steering use the movement mappings in the Inspector.", label, GUILayout.Width(width));
            }
            if (GUILayout.Button("Return to starting position")) ResetPosition();
            GUILayout.Space(8);
        }
    }
}
