using SwordAndSpirit.Core;
using SwordAndSpirit.Presentation;
using UnityEngine;

namespace SwordAndSpirit.Game
{
    /// <summary>One person at this computer: their team, their piece of the screen, and what is in their hands.</summary>
    class Player
    {
        public readonly int index, count; public readonly bool stacked; public readonly Viewer viewer; public readonly Camera camera; public readonly PlayerControls controls; public readonly Prompts words; public readonly PadRumble rumble;
        public Sim team; public DuelHud hud; public bool her; // her = plays the mage of a shared team

        public Player(int index, int count, bool stacked, Camera camera, PlayerControls controls, Sim team, bool her)
        {
            this.index = index; this.count = count; this.stacked = stacked; this.camera = camera; this.controls = controls; this.team = team; this.her = her;
            words = new Prompts(controls); rumble = new PadRumble(controls); Rect r = Piece(index, count, stacked); camera.rect = new Rect(r.x, 1f - r.y - r.height, r.width, r.height); viewer = new Viewer(index) { eye = camera.transform, team = team, width = r.width / r.height };
        }

        public bool Split => count > 1;
        public bool Mage => team.Shared() ? her : team.mageMode;

        /// <summary>This person's piece of the screen in pixels, from the top left.</summary>
        public Rect Area() { Rect r = Piece(index, count, stacked); return new Rect(r.x * Screen.width, r.y * Screen.height, r.width * Screen.width, r.height * Screen.height); }

        /// <summary>The same as shares of the screen. Two people sit side by side or one above the other, three or four get a quarter each.</summary>
        public static Rect Piece(int index, int count, bool stacked)
        {
            if (count < 2) { return new Rect(0f, 0f, 1f, 1f); } if (count == 2) { return stacked ? new Rect(0f, index * 0.5f, 1f, 0.5f) : new Rect(index * 0.5f, 0f, 0.5f, 1f); } return new Rect(index % 2 * 0.5f, index / 2 * 0.5f, 0.5f, 0.5f);
        }

        // Half a screen is narrow, so it sees a little more up and down. A flat one sees less, or the sides would stretch
        public float MoreView(float narrow) => count != 2 ? 0f : stacked ? -16f : narrow;

        /// <summary>Puts the camera where this person's fighter looks from.</summary>
        public void Look()
        {
            bool mage = Mage; Eye e = team.EyeOf(mage); camera.transform.SetPositionAndRotation(new Vector3(e.x, e.y, e.z), Quaternion.Euler(e.pitch, e.yaw, e.roll)); camera.fieldOfView = e.fov;
            viewer.team = team; viewer.mage = mage; viewer.inside = !mage ? 0f : team.Shared() ? 1f : team.swoop; camera.cullingMask = Audience.Mask(viewer);
        }
    }
}
