using System.Collections.Generic;
using SwordAndSpirit.Core;
using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    /// <summary>One person looking at the arena: where from, and as whom.</summary>
    public class Viewer
    {
        public readonly int index; public Transform eye; public Sim team;
        /// <summary>true while this person plays the mage</summary>
        public bool mage;
        /// <summary>0 = still flying over to her, 1 = looking through her eyes</summary>
        public float inside;
        /// <summary>how wide the picture is for its height, compared with a whole screen. Half a screen side by side is 0.5</summary>
        public float width = 1f;

        public Viewer(int index) { this.index = index; }
        public int Bit => 1 << index;
    }

    /// <summary>
    /// Everyone looking at the arena. Some things are only for one pair of eyes: her own hands, the circle she aims with. Those sit on a layer that only that camera draws.
    /// </summary>
    public class Audience : List<Viewer>
    {
        const int MagesOnly = 19, HiddenFrom = 20, OnlyFor = 24; // HiddenFrom and OnlyFor take four layers each, one per person
        public const int Everyone = 15;

        public static int Only(int viewer) => OnlyFor + viewer;
        public static int NotFor(int viewer) => HiddenFrom + viewer;
        public static int Mages => MagesOnly;

        /// <summary>The layers this person's camera should draw.</summary>
        public static int Mask(Viewer v)
        {
            int mask = ~(15 << OnlyFor) & ~(1 << NotFor(v.index)) & ~(1 << MagesOnly); mask |= 1 << Only(v.index); return v.mage && v.inside > 0.5f && v.team.Magic() ? mask | 1 << MagesOnly : mask;
        }

        /// <summary>Whoever plays this team's mage. null = the computer</summary>
        public Viewer Mage(Sim team) { foreach (Viewer v in this) { if (v.mage && v.team == team) { return v; } } return null; }

        /// <summary>Everybody who can see what only mages see.</summary>
        public int MageBits() { int bits = 0; foreach (Viewer v in this) { if (v.mage && v.inside > 0.5f && v.team.Magic()) { bits |= v.Bit; } } return bits; }
        public int TeamBits(Sim team) { int bits = 0; foreach (Viewer v in this) { if (v.team == team) { bits |= v.Bit; } } return bits; }

        public static void Put(Transform piece, int layer) { piece.gameObject.layer = layer; foreach (Transform child in piece) { Put(child, layer); } }
    }
}
