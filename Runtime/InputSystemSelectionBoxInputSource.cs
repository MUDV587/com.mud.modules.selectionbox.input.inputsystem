#if MUD_SELECTIONBOX_INPUTSYSTEM || ENABLE_INPUT_SYSTEM
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace MUD.Modules.SelectionBox.Input.InputSystem
{
    public sealed class InputSystemSelectionBoxInputSource : ISelectionBoxInputSource
    {
        public bool AllowTouch { get; set; } = true;
        public bool AllowMouse { get; set; } = true;
        public bool AllowPen { get; set; } = true;
        public bool CancelOnEscape { get; set; } = true;
        public bool CancelOnRightMouseButton { get; set; } = true;

        private int _activeTouchId = int.MinValue;

        public bool TryGetPointer(out PointerSnapshot pointer)
        {
            pointer = PointerSnapshot.None;

            var keyboard = Keyboard.current;
            if (CancelOnEscape && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                pointer = new PointerSnapshot { IsPresent = true, CancelRequested = true, PointerId = -1, DeviceType = PointerDeviceType.Unknown };
                return true;
            }

            var mouse = Mouse.current;
            if (CancelOnRightMouseButton && mouse != null && mouse.rightButton.wasPressedThisFrame)
            {
                pointer = new PointerSnapshot { IsPresent = true, CancelRequested = true, PointerId = -1, DeviceType = PointerDeviceType.Mouse };
                return true;
            }

            if (AllowTouch && TryGetTouch(out pointer))
                return true;

            if (AllowPen && TryGetPen(out pointer))
                return true;

            if (AllowMouse && TryGetMouse(out pointer))
                return true;

            return false;
        }

        private bool TryGetMouse(out PointerSnapshot pointer)
        {
            pointer = PointerSnapshot.None;
            var mouse = Mouse.current;
            if (mouse == null) return false;

            bool down = mouse.leftButton.wasPressedThisFrame;
            bool held = mouse.leftButton.isPressed;
            bool up = mouse.leftButton.wasReleasedThisFrame;
            if (!down && !held && !up && mouse.delta.ReadValue() == Vector2.zero)
            {
                // Still present, but no relevant activity. Return present so controller can keep state.
                pointer = new PointerSnapshot
                {
                    PointerId = -1,
                    ScreenPosition = mouse.position.ReadValue(),
                    IsPresent = true,
                    IsDown = false,
                    IsHeld = false,
                    IsUp = false,
                    DeviceType = PointerDeviceType.Mouse,
                };
                return true;
            }

            pointer = new PointerSnapshot
            {
                PointerId = -1,
                ScreenPosition = mouse.position.ReadValue(),
                IsPresent = true,
                IsDown = down,
                IsHeld = held,
                IsUp = up,
                DeviceType = PointerDeviceType.Mouse,
            };
            return true;
        }

        private bool TryGetPen(out PointerSnapshot pointer)
        {
            pointer = PointerSnapshot.None;
            var pen = Pen.current;
            if (pen == null) return false;

            bool down = pen.press.wasPressedThisFrame;
            bool held = pen.press.isPressed;
            bool up = pen.press.wasReleasedThisFrame;
            if (!down && !held && !up && pen.delta.ReadValue() == Vector2.zero)
            {
                pointer = new PointerSnapshot
                {
                    PointerId = pen.deviceId,
                    ScreenPosition = pen.position.ReadValue(),
                    IsPresent = true,
                    DeviceType = PointerDeviceType.Pen,
                };
                return true;
            }

            pointer = new PointerSnapshot
            {
                PointerId = pen.deviceId,
                ScreenPosition = pen.position.ReadValue(),
                IsPresent = true,
                IsDown = down,
                IsHeld = held,
                IsUp = up,
                DeviceType = PointerDeviceType.Pen,
            };
            return true;
        }

        private bool TryGetTouch(out PointerSnapshot pointer)
        {
            pointer = PointerSnapshot.None;
            var touchscreen = Touchscreen.current;
            if (touchscreen == null) return false;

            var touches = touchscreen.touches;
            TouchControl active = null;

            if (_activeTouchId != int.MinValue)
            {
                for (int i = 0; i < touches.Count; i++)
                {
                    var t = touches[i];
                    if (t.touchId.ReadValue() == _activeTouchId) { active = t; break; }
                }
            }

            if (active == null)
            {
                for (int i = 0; i < touches.Count; i++)
                {
                    var t = touches[i];
                    var phase = t.phase.ReadValue();
                    if (phase == TouchPhase.Began)
                    {
                        active = t;
                        break;
                    }
                }
            }

            if (active == null)
            {
                // No active/began touch. If no touches pressed, clear.
                bool any = false;
                for (int i = 0; i < touches.Count; i++)
                {
                    var phase = touches[i].phase.ReadValue();
                    if (phase != TouchPhase.None && phase != TouchPhase.Ended && phase != TouchPhase.Canceled)
                    {
                        any = true;
                        break;
                    }
                }
                if (!any) _activeTouchId = int.MinValue;
                return false;
            }

            int id = active.touchId.ReadValue();
            var touchPhase = active.phase.ReadValue();
            if (touchPhase == TouchPhase.Began)
                _activeTouchId = id;

            bool ended = touchPhase == TouchPhase.Ended || touchPhase == TouchPhase.Canceled;
            pointer = new PointerSnapshot
            {
                PointerId = id,
                ScreenPosition = active.position.ReadValue(),
                IsPresent = true,
                IsDown = touchPhase == TouchPhase.Began,
                IsHeld = touchPhase == TouchPhase.Moved || touchPhase == TouchPhase.Stationary || touchPhase == TouchPhase.Began,
                IsUp = ended,
                CancelRequested = touchPhase == TouchPhase.Canceled,
                DeviceType = PointerDeviceType.Touch,
            };

            if (ended)
                _activeTouchId = int.MinValue;

            return true;
        }
    }
}
#endif
