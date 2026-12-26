using System.Collections.Generic;
using HollowPlanet.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace HollowPlanet.Game
{
    /// <summary>Turns headset controllers, gamepad, or keyboard and mouse into one PilotInput.</summary>
    public class PilotControls
    {
        /// <summary>One tracked controller, preferring the "pointing" pose and falling back to the grip.</summary>
        public class Hand
        {
            public readonly XRNode Node;
            readonly InputAction pointPos, pointRot, gripPos, gripRot;

            public Hand(PilotControls owner, string side, XRNode node)
            {
                Node = node;
                string d = "<XRController>{" + side + "}/";
                pointPos = owner.Value(side + "PointPos", "Vector3", d + "pointerPosition");
                pointRot = owner.Value(side + "PointRot", "Quaternion", d + "pointerRotation");
                gripPos = owner.Value(side + "GripPos", "Vector3", d + "devicePosition");
                gripRot = owner.Value(side + "GripRot", "Quaternion", d + "deviceRotation");
            }

            public bool Tracked { get { return gripPos.controls.Count > 0; } }
            public Vector3 Position { get { return gripPos.ReadValue<Vector3>(); } }

            public Quaternion Rotation
            {
                get
                {
                    Quaternion q = (pointRot.controls.Count > 0 ? pointRot : gripRot).ReadValue<Quaternion>();
                    return q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w < 0.5f ? Quaternion.identity : q;
                }
            }

            public Vector3 PointFrom { get { return (pointPos.controls.Count > 0 ? pointPos : gripPos).ReadValue<Vector3>(); } }

            public void Buzz(float strength, float seconds)
            {
                UnityEngine.XR.InputDevice device = InputDevices.GetDeviceAtXRNode(Node);
                if (device.isValid) device.SendHapticImpulse(0, strength, seconds);
            }
        }

        public readonly Hand Left, Right;
        public readonly InputAction HeadPos, HeadRot;

        readonly List<InputAction> all = new List<InputAction>();
        readonly InputAction move, look, mouse, fire, hook, bomb, flip, pause, recentre;
        Vector2 stick;
        float menuRepeat;

        public PilotControls()
        {
            const string l = "<XRController>{LeftHand}/", r = "<XRController>{RightHand}/";
            Left = new Hand(this, "LeftHand", XRNode.LeftHand);
            Right = new Hand(this, "RightHand", XRNode.RightHand);
            HeadPos = Value("HeadPos", "Vector3", "<XRHMD>/centerEyePosition");
            HeadRot = Value("HeadRot", "Quaternion", "<XRHMD>/centerEyeRotation");

            move = Value("Move", "Vector2", l + "thumbstick", "<Gamepad>/leftStick");
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            look = Value("Look", "Vector2", r + "thumbstick", "<Gamepad>/rightStick");
            look.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow").With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            mouse = Value("Mouse", "Vector2", "<Mouse>/delta");
            fire = Button("Fire", r + "triggerPressed", "<Gamepad>/rightTrigger", "<Mouse>/leftButton", "<Keyboard>/leftCtrl");
            hook = Button("Hook", l + "triggerPressed", "<Gamepad>/leftTrigger", "<Mouse>/rightButton", "<Keyboard>/e");
            bomb = Button("Bomb", l + "primaryButton", "<Gamepad>/buttonNorth", "<Mouse>/middleButton", "<Keyboard>/b");
            flip = Button("Flip", r + "primaryButton", "<Gamepad>/buttonSouth", "<Keyboard>/space");
            pause = Button("Pause", l + "menu", l + "secondaryButton", "<Gamepad>/start", "<Keyboard>/escape");
            recentre = Button("Recentre", r + "thumbstickClicked", "<Keyboard>/r");
            foreach (InputAction a in all) a.Enable();
        }

        public void Dispose()
        {
            foreach (InputAction a in all) { a.Disable(); a.Dispose(); }
        }

        public bool PausePressed { get { return pause.WasPressedThisFrame(); } }
        public bool RecentrePressed { get { return recentre.WasPressedThisFrame(); } }
        public bool ConfirmPressed { get { return fire.WasPressedThisFrame() || flip.WasPressedThisFrame(); } }

        /// <summary>Menu movement from either stick or the keyboard, repeating while held.</summary>
        public Vector2Int MenuMove(float dt)
        {
            Vector2 v = move.ReadValue<Vector2>() + look.ReadValue<Vector2>();
            menuRepeat -= dt;
            if (v.magnitude < 0.5f) { menuRepeat = 0f; return Vector2Int.zero; }
            if (menuRepeat > 0f) return Vector2Int.zero;
            menuRepeat = 0.28f;
            return Mathf.Abs(v.y) > Mathf.Abs(v.x) ? new Vector2Int(0, v.y > 0f ? 1 : -1) : new Vector2Int(v.x > 0f ? 1 : -1, 0);
        }

        public PilotInput Read(bool inHeadset, float dt)
        {
            Vector2 m = move.ReadValue<Vector2>(), s = Curve(look.ReadValue<Vector2>());
            if (!inHeadset)
            {
                // The mouse pushes a virtual stick that springs back to the middle.
                stick = Vector2.ClampMagnitude(stick + mouse.ReadValue<Vector2>() * 0.012f, 1f);
                stick = Vector2.Lerp(stick, Vector2.zero, 1f - Mathf.Exp(-3.5f * dt));
                s += stick;
            }
            if (Settings.InvertPitch) s.y = -s.y;
            return new PilotInput
            {
                Throttle = Dead(m.y), Strafe = Dead(m.x), Steer = Vector2.ClampMagnitude(s, 1f),
                Fire = fire.IsPressed(), Hook = hook.WasPressedThisFrame(), Bomb = bomb.WasPressedThisFrame(), Flip = flip.WasPressedThisFrame()
            };
        }

        static float Dead(float v) { return Mathf.Abs(v) < 0.12f ? 0f : v; }

        /// <summary>Gentle near the centre for aiming, full speed at the edge.</summary>
        static Vector2 Curve(Vector2 v)
        {
            float m = Mathf.Clamp01((v.magnitude - 0.12f) / 0.86f);
            return m <= 0f ? Vector2.zero : v.normalized * (m * (0.4f + 0.6f * m));
        }

        InputAction Value(string name, string type, params string[] paths)
        {
            var a = new InputAction(name, InputActionType.Value, null, null, null, type);
            foreach (string p in paths) a.AddBinding(p);
            all.Add(a);
            return a;
        }

        InputAction Button(string name, params string[] paths)
        {
            var a = new InputAction(name, InputActionType.Button);
            foreach (string p in paths) a.AddBinding(p);
            all.Add(a);
            return a;
        }
    }
}
