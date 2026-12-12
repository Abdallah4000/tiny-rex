#if ENABLE_LEGACY_INPUT_MANAGER
#define PLK_LEGACY_INPUT
#elif ENABLE_INPUT_SYSTEM
#define PLK_NEW_INPUT
#endif

using UnityEngine;
#if PLK_NEW_INPUT
using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif
#if PLK_UGUI
using UnityEngine.EventSystems;
#endif

namespace Plunkiva.Core
{
    /// <summary>
    /// One input API that works with BOTH Unity input backends (old Input Manager and new Input System)
    /// on PC, mobile (touch) and web. Keys are always passed in by the caller (usually Inspector fields),
    /// nothing is hard-coded here.
    ///
    ///   InputHelper.GetKeyDown(KeyCode.Space)
    ///   InputHelper.Axis(leftKeys, rightKeys)          → -1..1
    ///   InputHelper.PointerDown / PointerHeld / PointerUp  (mouse button 0 OR finger)
    ///   InputHelper.PointerWorld2D()                    → finger position in a 2D world (z = 0)
    ///   InputHelper.PointerRaycast3D(out hit)           → what the finger touches in 3D
    ///   InputHelper.IsPointerOverUI()                   → true if the finger is on a UI element
    /// </summary>
    public static class InputHelper
    {
        /// <summary>
        /// Extra movement input from on-screen controls (virtual joystick / UI arrows), -1..1 per axis.
        /// Mover2D and Mover3D add this to their keyboard input.
        /// </summary>
        public static Vector2 VirtualAxis { get; set; }

        // =========================== Keys ===========================

        public static bool GetKey(KeyCode key) => Check(key, KeyPhase.Held);
        public static bool GetKeyDown(KeyCode key) => Check(key, KeyPhase.Down);
        public static bool GetKeyUp(KeyCode key) => Check(key, KeyPhase.Up);

        /// <summary>True if any key in the array is held.</summary>
        public static bool AnyHeld(KeyCode[] keys)
        {
            if (keys == null) return false;
            for (int i = 0; i < keys.Length; i++) if (GetKey(keys[i])) return true;
            return false;
        }

        /// <summary>True if any key in the array was pressed this frame.</summary>
        public static bool AnyDown(KeyCode[] keys)
        {
            if (keys == null) return false;
            for (int i = 0; i < keys.Length; i++) if (GetKeyDown(keys[i])) return true;
            return false;
        }

        /// <summary>-1 if a negative key is held, +1 if a positive key is held, 0 if both/none.</summary>
        public static float Axis(KeyCode[] negativeKeys, KeyCode[] positiveKeys)
        {
            float v = 0f;
            if (AnyHeld(negativeKeys)) v -= 1f;
            if (AnyHeld(positiveKeys)) v += 1f;
            return v;
        }

        // =========================== Pointer (mouse / touch) ===========================

        public static bool PointerDown
        {
            get
            {
#if PLK_LEGACY_INPUT
                return Input.GetMouseButtonDown(0); // touches are reported as mouse 0 on mobile
#elif PLK_NEW_INPUT
                return Pointer.current != null && Pointer.current.press.wasPressedThisFrame;
#else
                return false;
#endif
            }
        }

        public static bool PointerHeld
        {
            get
            {
#if PLK_LEGACY_INPUT
                return Input.GetMouseButton(0);
#elif PLK_NEW_INPUT
                return Pointer.current != null && Pointer.current.press.isPressed;
#else
                return false;
#endif
            }
        }

        public static bool PointerUp
        {
            get
            {
#if PLK_LEGACY_INPUT
                return Input.GetMouseButtonUp(0);
#elif PLK_NEW_INPUT
                return Pointer.current != null && Pointer.current.press.wasReleasedThisFrame;
#else
                return false;
#endif
            }
        }

        /// <summary>Pointer position in screen pixels.</summary>
        public static Vector2 PointerPosition
        {
            get
            {
#if PLK_LEGACY_INPUT
                return Input.mousePosition;
#elif PLK_NEW_INPUT
                return Pointer.current != null ? Pointer.current.position.ReadValue() : Vector2.zero;
#else
                return Vector2.zero;
#endif
            }
        }

        /// <summary>True if the pointer is over a UI element (needs an EventSystem in the scene).</summary>
        public static bool IsPointerOverUI()
        {
#if PLK_UGUI
            EventSystem es = EventSystem.current;
            if (es == null) return false;
            if (es.IsPointerOverGameObject()) return true;
#if PLK_LEGACY_INPUT
            for (int i = 0; i < Input.touchCount; i++)
            {
                if (es.IsPointerOverGameObject(Input.GetTouch(i).fingerId)) return true;
            }
#endif
#endif
            return false;
        }

        // =========================== World helpers ===========================

        /// <summary>Pointer position on the z = 0 plane (2D games). Uses Camera.main if cam is null.</summary>
        public static Vector3 PointerWorld2D(Camera cam = null)
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return Vector3.zero;

            Vector3 screen = PointerPosition;
            screen.z = Mathf.Abs(cam.transform.position.z); // camera distance to the z = 0 plane
            Vector3 world = cam.ScreenToWorldPoint(screen);
            world.z = 0f;
            return world;
        }

        /// <summary>The 2D collider under the pointer, or null.</summary>
        public static Collider2D PointerOverlap2D(Camera cam = null)
        {
            return Physics2D.OverlapPoint(PointerWorld2D(cam));
        }

        /// <summary>Raycast from the pointer into a 3D world. Ignores triggers.</summary>
        public static bool PointerRaycast3D(out RaycastHit hit, float maxDistance, LayerMask layers, Camera cam = null)
        {
            hit = default;
            if (cam == null) cam = Camera.main;
            if (cam == null) return false;
            Ray ray = cam.ScreenPointToRay(PointerPosition);
            return Physics.Raycast(ray, out hit, maxDistance, layers, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Raycast from the pointer against everything, unlimited distance.</summary>
        public static bool PointerRaycast3D(out RaycastHit hit, Camera cam = null)
        {
            return PointerRaycast3D(out hit, Mathf.Infinity, ~0, cam);
        }

        /// <summary>Where the pointer hits a flat horizontal plane at the given height (3D aiming/dragging).</summary>
        public static bool PointerOnPlane3D(out Vector3 point, float planeHeight, Camera cam = null)
        {
            point = Vector3.zero;
            if (cam == null) cam = Camera.main;
            if (cam == null) return false;

            Ray ray = cam.ScreenPointToRay(PointerPosition);
            Plane plane = new Plane(Vector3.up, new Vector3(0f, planeHeight, 0f));
            if (!plane.Raycast(ray, out float distance)) return false;
            point = ray.GetPoint(distance);
            return true;
        }

        // =========================== Internals ===========================

        private enum KeyPhase { Held, Down, Up }

        /// <summary>Two fingers on the screen (pinch): their positions in pixels. False with fewer than two touches.</summary>
        public static bool TryGetTwoTouches(out Vector2 first, out Vector2 second)
        {
            first = second = default;
#if PLK_LEGACY_INPUT
            if (Input.touchCount < 2) return false;
            first = Input.GetTouch(0).position;
            second = Input.GetTouch(1).position;
            return true;
#elif PLK_NEW_INPUT
            Touchscreen ts = Touchscreen.current;
            if (ts == null || !ts.touches[0].isInProgress || !ts.touches[1].isInProgress) return false;
            first = ts.touches[0].position.ReadValue();
            second = ts.touches[1].position.ReadValue();
            return true;
#else
            return false;
#endif
        }

        /// <summary>Mouse wheel this frame: above 0 = rolled away from you (zoom in). Use its sign; the size differs per backend.</summary>
        public static float ScrollDelta
        {
            get
            {
#if PLK_LEGACY_INPUT
                return Input.mouseScrollDelta.y;
#elif PLK_NEW_INPUT
                return Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
#else
                return 0f;
#endif
            }
        }

        private static bool Check(KeyCode code, KeyPhase phase)
        {
            if (code == KeyCode.None) return false;
#if PLK_LEGACY_INPUT
            switch (phase)
            {
                case KeyPhase.Down: return Input.GetKeyDown(code);
                case KeyPhase.Up: return Input.GetKeyUp(code);
                default: return Input.GetKey(code);
            }
#elif PLK_NEW_INPUT
            ButtonControl control = ToControl(code);
            if (control == null) return false;
            switch (phase)
            {
                case KeyPhase.Down: return control.wasPressedThisFrame;
                case KeyPhase.Up: return control.wasReleasedThisFrame;
                default: return control.isPressed;
            }
#else
            return false;
#endif
        }

#if PLK_NEW_INPUT
        private static readonly Dictionary<KeyCode, Key> keyCache = new Dictionary<KeyCode, Key>();

        private static ButtonControl ToControl(KeyCode code)
        {
            if (code >= KeyCode.Mouse0 && code <= KeyCode.Mouse6)
            {
                Mouse mouse = Mouse.current;
                if (mouse == null) return null;
                switch (code)
                {
                    case KeyCode.Mouse0: return mouse.leftButton;
                    case KeyCode.Mouse1: return mouse.rightButton;
                    case KeyCode.Mouse2: return mouse.middleButton;
                    case KeyCode.Mouse3: return mouse.backButton;
                    case KeyCode.Mouse4: return mouse.forwardButton;
                    default: return null;
                }
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return null;

            Key key = ToKey(code);
            if (key == Key.None) return null;
            try { return keyboard[key]; }
            catch (System.ArgumentOutOfRangeException) { return null; }
        }

        /// <summary>Converts an old KeyCode to a new Input System Key (names mostly match; special cases handled).</summary>
        private static Key ToKey(KeyCode code)
        {
            if (keyCache.TryGetValue(code, out Key cached)) return cached;

            string name = code.ToString();
            if (name.StartsWith("Alpha")) name = "Digit" + name.Substring(5);          // Alpha1 → Digit1
            else if (name.StartsWith("Keypad")) name = "Numpad" + name.Substring(6);   // Keypad1 → Numpad1, KeypadEnter → NumpadEnter
            else
            {
                switch (name)
                {
                    case "Return": name = "Enter"; break;
                    case "LeftControl": name = "LeftCtrl"; break;
                    case "RightControl": name = "RightCtrl"; break;
                    case "BackQuote": name = "Backquote"; break;
                    case "Menu": name = "ContextMenu"; break;
                    case "Print": name = "PrintScreen"; break;
                    case "Numlock": name = "NumLock"; break;
                }
            }

            if (!System.Enum.TryParse(name, out Key key)) key = Key.None;
            keyCache[code] = key;
            return key;
        }
#endif
    }
}
