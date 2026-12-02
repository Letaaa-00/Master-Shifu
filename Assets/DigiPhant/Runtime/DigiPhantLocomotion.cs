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
        float jumpTime = JumpDuration, jumpSpeed, crouchTime;
        float lastJumpSignal = float.NegativeInfinity;
        float kickTime = KickDuration, lastKickSignal = float.NegativeInfinity;
        BoneControl kickLeg;

        WoodenDummyTrial woodenDummyTrial;
        bool guidedJump;
        float groundHeight;
        Vector3 guidedJumpOrigin, guidedJumpTarget;

        void OnEnable()
        {
            controller = GetComponent<DigiPhantController>();
            woodenDummyTrial = GetComponent<WoodenDummyTrial>();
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
                walkRight ? walkRight : walk, runLeft ? runLeft : run, runRight ? runRight : run, run, crouch ? crouch : idle };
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
            dt = Mathf.Clamp(dt, 0, .1f);
            float desiredForward = testForward, desiredTurn = testSteering;
            bool valid = true;
            bool handMode = controller.inputMode == InputMode.Camera && useHandGestures;
            bool crouching = false;
            if (handMode)
            {
                var hand = controller.ReadHand(now);
                bool teamDriving = controller.performerCount == 3;
                string travelGesture = hand?.action;
                string gesture = teamDriving ? hand?.special : travelGesture;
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
                desiredForward = travelGesture == "forward" ? runThreshold : travelGesture == "backward" ? -.8f : 0;
                desiredTurn = hand != null && (teamDriving || desiredForward != 0) ? Mathf.Clamp(hand.turn, -1, 1) : 0;
                valid = !crouching && (desiredForward != 0 || desiredTurn != 0);
                // Losing P2's command stops travel even while P1 continues to steer.
                if (teamDriving && desiredForward == 0) throttle = 0;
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
            bool jumping = handMode && jumpTime < JumpDuration;
            if (jumping)
            {
                jumpTime = Mathf.Min(JumpDuration, jumpTime + dt);
                action = JumpAction;
                CurrentSpeed = controller.ReadHand(now) != null ? jumpSpeed : 0;
                turn = 0;
            }
            bool kicking = handMode && kickTime < KickDuration;
            if (kicking)
            {
                action = 0;
                CurrentSpeed = turn = throttle = 0;
                float strikeTime = KickDuration * .52f;
                bool beforeStrike = kickTime < strikeTime;
                kickTime = Mathf.Min(KickDuration, kickTime + dt);
                if (beforeStrike && kickTime >= strikeTime && woodenDummyTrial)
                    woodenDummyTrial.TryKickAmbush(travelRoot.position, travelRoot.forward);
            }
            else if (!jumping && crouching)
            {
                action = CrouchAction;
                CurrentSpeed = turn = 0;
            }
            if (!handMode)
            {
                jumpTime = JumpDuration;
                guidedJump = false;
                kickTime = KickDuration;
            }
            float crouchEnd = Mathf.Max(0, clips[CrouchAction].length - .01f);
            crouchTime = Mathf.MoveTowards(crouchTime, crouching ? crouchEnd : 0, dt * 2);
            CurrentAction = kicking ? "Kick" : actions[action];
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
                destination.y = groundHeight + jumpArc;
                if (woodenDummyTrial)
                {
                    destination = woodenDummyTrial.BlockPosts(travelRoot.position, destination);
                    destination = woodenDummyTrial.ConstrainPlatform(travelRoot.position, destination, groundHeight);
                }
            }
            travelRoot.position = destination;
            UpdateFollowCamera(destination, dt);
            return true;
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
            position.y = groundHeight;
            Vector3 eye = position + cameraHeading * new Vector3(0, 6.5f, -9.5f);
            Vector3 target = position + cameraHeading * new Vector3(0, 1f, 3f);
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
            StopAnimation();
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
                bool teamDriving = controller.performerCount == 3;
                bool handDriving = GUILayout.Toggle(useHandGestures, teamDriving ? "Three-person gesture driving" : "P1 right-hand driving");
                if (handDriving != useHandGestures) { useHandGestures = handDriving; StopMotion(); }
                if (useHandGestures)
                {
                    var command = controller.ReadHand(Time.realtimeSinceStartup);
                    string gesture = string.IsNullOrEmpty(command?.action) ? "Idle" : command.action;
                    string detail = controller.HandModelAvailable ? "P1 gesture: " + gesture
                        : "Gesture model unavailable or camera is connecting";
                    if (teamDriving)
                    {
                        string special = string.IsNullOrEmpty(command?.special) ? "Idle" : command.special;
                        GUILayout.Label("P1 (left): turn your head to steer.\nP2 (middle): raise your left hand to walk or your right hand to reverse.\nP3 (right): raise both hands to jump or kick with either leg. Keep your feet in view.\nTravel: " + gesture + " · Action: " + special, label, GUILayout.Width(width));
                    }
                    else
                        GUILayout.Label(detail + "\nOpen palm / fist: walk / reverse. Turn your head to steer. Point up / down: jump / crouch. V sign: kick.", label, GUILayout.Width(width));
                }
                else GUILayout.Label("Speed and steering use the movement mappings in the Inspector.", label, GUILayout.Width(width));
            }
            if (GUILayout.Button("Return to starting position")) ResetPosition();
            GUILayout.Space(8);
        }
    }
}
