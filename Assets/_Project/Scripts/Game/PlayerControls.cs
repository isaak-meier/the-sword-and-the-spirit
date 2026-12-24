using SwordAndSpirit.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SwordAndSpirit.Game
{
    /// <summary>Turns keyboard, mouse and controller into the simulation's controls.</summary>
    static class PlayerControls
    {
        const float DegreesPerMouseCount = 0.07f;

        public static void CaptureMouse(bool on)
        {
            Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !on;
        }

        public static Controls Read(Sim sim, float dt)
        {
            var c = new Controls();
            Keyboard k = Keyboard.current; Mouse m = Mouse.current; Gamepad g = Gamepad.current;
            if (k != null)
            {
                c.moveX = (k.dKey.isPressed ? 1f : 0f) - (k.aKey.isPressed ? 1f : 0f);
                c.moveY = (k.wKey.isPressed ? 1f : 0f) - (k.sKey.isPressed ? 1f : 0f);
                c.heavy = k.eKey.wasPressedThisFrame;
                c.thrust = k.qKey.wasPressedThisFrame;
                c.dash = k.leftShiftKey.wasPressedThisFrame;
                c.jump = k.spaceKey.wasPressedThisFrame;
                c.jumpHeld = k.spaceKey.isPressed;
                if (k.tKey.wasPressedThisFrame) { sim.bagFights = !sim.bagFights; }
                if (k.escapeKey.wasPressedThisFrame) { CaptureMouse(false); }
            }
            if (m != null)
            {
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    Vector2 d = m.delta.ReadValue() * (DegreesPerMouseCount * sim.mouse_sens);
                    c.lookX = d.x; c.lookY = d.y; c.mouseLook = true;
                    c.light = m.leftButton.wasPressedThisFrame;
                    c.lightHeld = m.leftButton.isPressed;
                    c.block = m.rightButton.isPressed;
                }
                else if (m.leftButton.wasPressedThisFrame) { CaptureMouse(true); }
            }
            if (g != null)
            {
                Vector2 move = DeadZone(g.leftStick.ReadUnprocessedValue()), look = DeadZone(g.rightStick.ReadUnprocessedValue());
                if (move.sqrMagnitude > 0f) { c.moveX = move.x; c.moveY = move.y; }
                if (look.sqrMagnitude > 0f)
                {
                    c.lookX += look.x * look.magnitude * sim.stick_sens * dt;
                    c.lookY += look.y * look.magnitude * sim.stick_sens * 0.6f * dt;
                    c.mouseLook = false;
                }
                c.light |= g.buttonWest.wasPressedThisFrame;
                c.heavy |= g.buttonNorth.wasPressedThisFrame;
                c.thrust |= g.rightShoulder.wasPressedThisFrame;
                c.dash |= g.buttonEast.wasPressedThisFrame;
                c.jump |= g.buttonSouth.wasPressedThisFrame;
                c.jumpHeld |= g.buttonSouth.isPressed;
                c.lightHeld |= g.buttonWest.isPressed;
                c.block |= g.leftShoulder.isPressed;
                if (g.dpad.up.wasPressedThisFrame) { sim.bagFights = !sim.bagFights; }
            }
            return c;
        }

        static Vector2 DeadZone(Vector2 v)
        {
            float m = v.magnitude;
            return m < 0.15f ? Vector2.zero : v / m * Mathf.Clamp01((m - 0.15f) / 0.8f);
        }
    }
}
