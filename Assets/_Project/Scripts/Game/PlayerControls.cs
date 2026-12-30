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

        public static bool PartnerPressed() => (Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame) || (Gamepad.current != null && Gamepad.current.dpad.up.wasPressedThisFrame);
        public static bool PracticePressed() => (Keyboard.current != null && Keyboard.current.pKey.wasPressedThisFrame) || (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);

        public static Controls Read(Sim sim, float dt)
        {
            var c = new Controls();
            Keyboard k = Keyboard.current; Mouse m = Mouse.current; Gamepad g = Gamepad.current;
            if (k != null)
            {
                c.moveX = (k.dKey.isPressed ? 1f : 0f) - (k.aKey.isPressed ? 1f : 0f);
                c.moveY = (k.wKey.isPressed ? 1f : 0f) - (k.sKey.isPressed ? 1f : 0f);
                c.heavy = k.eKey.wasPressedThisFrame;
                c.thrust = k.qKey.wasPressedThisFrame; c.thrustHeld = k.qKey.isPressed;
                c.dash = k.leftShiftKey.wasPressedThisFrame;
                c.jump = k.spaceKey.wasPressedThisFrame;
                c.jumpHeld = k.spaceKey.isPressed;
                c.foes = k.rKey.wasPressedThisFrame;
                c.swap = k.tabKey.wasPressedThisFrame;
                c.sink = k.leftShiftKey.isPressed;
                if (k.digit1Key.wasPressedThisFrame) { c.spell = 1; c.weapon = Sim.SWORD; }
                if (k.digit2Key.wasPressedThisFrame) { c.spell = 2; c.weapon = Sim.BOW; }
                if (k.digit3Key.wasPressedThisFrame) { c.spell = 3; c.weapon = Sim.SPEAR; }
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
                    float wheel = m.scroll.ReadValue().y;
                    if (wheel != 0f) { c.spell = (sim.spell + (wheel < 0f ? 1 : Sim.SPELLS - 1)) % Sim.SPELLS + 1; }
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
                c.thrust |= g.rightShoulder.wasPressedThisFrame; c.thrustHeld |= g.rightShoulder.isPressed;
                c.dash |= g.buttonEast.wasPressedThisFrame;
                c.jump |= g.buttonSouth.wasPressedThisFrame;
                c.jumpHeld |= g.buttonSouth.isPressed;
                c.light |= (sim.mageMode || sim.doomer != null) && g.rightTrigger.wasPressedThisFrame;
                c.foes |= g.dpad.down.wasPressedThisFrame;
                c.swap |= g.selectButton.wasPressedThisFrame;
                c.sink |= g.buttonEast.isPressed;
                if (!sim.mageMode && (g.dpad.left.wasPressedThisFrame || g.dpad.right.wasPressedThisFrame)) { c.weapon = (sim.weapon - 1 + (g.dpad.right.wasPressedThisFrame ? 1 : Sim.WEAPONS - 1)) % Sim.WEAPONS + 1; }
                if (sim.weapon == Sim.BOW && !sim.mageMode) { c.block |= g.leftTrigger.isPressed; c.light |= g.rightTrigger.wasPressedThisFrame; c.lightHeld |= g.rightTrigger.isPressed; }
                if (g.dpad.right.wasPressedThisFrame) { c.spell = (sim.spell + 1) % Sim.SPELLS + 1; }
                if (g.dpad.left.wasPressedThisFrame) { c.spell = (sim.spell + Sim.SPELLS - 1) % Sim.SPELLS + 1; }
                c.lightHeld |= g.buttonWest.isPressed;
                c.block |= g.leftShoulder.isPressed;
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
