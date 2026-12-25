// The swordsman's moves as key poses: the shapes he passes through, and when. moves.txt holds them, and the animation workshop edits them.
// Nothing here changes the fight. Damage, reach and timing belong to feel.txt.
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SwordAndSpirit.Core
{
// What each number of a key pose means
public static class KeyPart
{
    public const int AT = 0;                                        // when
    public const int SIDE = 1; public const int UP = 2; public const int AHEAD = 3;   // sword hand, metres from his feet. Side: + is his right
    public const int TURN = 4; public const int PITCH = 5; public const int ROLL = 6; // where the blade points, degrees. Turn: 0 ahead, 90 right, 180 behind. Pitch: 90 straight up
    public const int LEAN = 7; public const int TWIST = 8; public const int HIPS = 9; public const int DROP = 10; // body. Drop: metres lower than standing tall
    public const int GRIP = 11; public const int LSIDE = 12; public const int LUP = 13; public const int LAHEAD = 14; // left hand. Grip: 1 = on the sword, 0 = free, at the place given
    public const int ELBOWR = 15; public const int ELBOWL = 16;     // swings an elbow out (+) or in (-), degrees
    public const int WIDE = 17; public const int LONG = 18;         // feet: metres further apart, side to side and front to back (left foot ahead), than his own footwork puts them
    public const int FEETSIDE = 19; public const int FEETAHEAD = 20; // both feet moved under him: + is his right, + is forward
    public const int TOES = 21; public const int KNEES = 22;        // both turned out (+) or in (-), degrees
    // The bow itself, on top of what drawing and shooting do to it. Turn, pitch and roll point it; while he aims they are added to the aim: swing right, tip forward, lean right
    public const int BEND = 23; public const int STRINGBACK = 24;   // limbs bent further, 1 = as at full draw. String further back, metres
    public const int ONSTRING = 25; public const int ARROW = 26;    // 1 = his free hand holds the string. More than a half = an arrow lies on it
    public const int SLIDE = 27;                                    // the bow moved up through his hand, metres. The spear: his right hand further up the shaft
    public const int APART = 28;                                    // the spear: his hands further apart on the shaft, metres
    public const int COUNT = 29; public const int FIRST = 17;       // files from before the legs have 17 numbers on a line, from before the bow 23, from before the spear 28; the rest are 0
    public static bool Degrees(int part) { return (part >= TURN && part <= HIPS) || part == ELBOWR || part == ELBOWL || part == TOES || part == KNEES; }
}

public class Move
{
    public string name = ""; public bool loop = false; public List<float[]> keys = new List<float[]>();

    public Move Copy() { Move m = new Move(); m.name = name; m.loop = loop; foreach (float[] k in keys) { m.keys.Add((float[])k.Clone()); } return m; }
    public void Sort() { keys.Sort((a, b) => a[KeyPart.AT].CompareTo(b[KeyPart.AT])); }

    // The value of one part at a moment. The curve passes through every key and never swings past the highest or lowest one.
    public float Value(int part, float at)
    {
        int n = keys.Count; if (n == 0) { return 0.0f; } if (n == 1) { return keys[0][part]; }
        if (loop) { at = at - System.MathF.Floor(at); } else { if (at <= keys[0][0]) { return keys[0][part]; } if (at >= keys[n - 1][0]) { return keys[n - 1][part]; } }
        int i = -1; for (int k = 0; k < n; k++) { if (keys[k][0] <= at) { i = k; } } // the last key before this moment; -1 = before the first one of a loop
        float t0 = When(i); float t1 = When(i + 1); float gap = System.MathF.Max(0.0001f, t1 - t0); float u = (at - t0) / gap;
        float a = Part(i, part); float b = Part(i + 1, part); float sa = Slope(i, part) * gap; float sb = Slope(i + 1, part) * gap; float u2 = u * u; float u3 = u2 * u;
        return (2.0f * u3 - 3.0f * u2 + 1.0f) * a + (u3 - 2.0f * u2 + u) * sa + (3.0f * u2 - 2.0f * u3) * b + (u3 - u2) * sb;
    }

    int Round(int i) { int n = keys.Count; return ((i % n) + n) % n; }
    float When(int i) { int n = keys.Count; if (!loop) { return keys[i][0]; } return keys[Round(i)][0] + System.MathF.Floor((float)i / n); }
    float Part(int i, int part) { return keys[Round(i)][part]; }
    float Slope(int i, int part)
    {
        if (!loop && (i <= 0 || i >= keys.Count - 1)) { return 0.0f; }
        float h0 = System.MathF.Max(0.0001f, When(i) - When(i - 1)); float h1 = System.MathF.Max(0.0001f, When(i + 1) - When(i));
        float d0 = (Part(i, part) - Part(i - 1, part)) / h0; float d1 = (Part(i + 1, part) - Part(i, part)) / h1; if (d0 * d1 <= 0.0f) { return 0.0f; }
        float w0 = 2.0f * h1 + h0; float w1 = h1 + 2.0f * h0; return (w0 + w1) / (w0 / d0 + w1 / d1);
    }
}

public class MoveBook
{
    public List<Move> moves = new List<Move>();
    public Move Find(string name) { foreach (Move m in moves) { if (m.name == name) { return m; } } return null; }

    static readonly string[] Names = { "at", "side", "up", "ahead", "turn", "pitch", "roll", "lean", "twist", "hips", "drop", "grip", "lside", "lup", "lahead", "elbowR", "elbowL", "wide", "long", "fside", "fahead", "toes", "knees", "bend", "sback", "onstr", "arrow", "slide", "apart" };

    // The moves this version of the game came with
    public static MoveBook Standard() { MoveBook b = new MoveBook(); b.Read(StandardMoves.Text); return b; }

    // Takes over every move that can be read, and leaves the others as they were. Returns the lines it could not read.
    public string Read(string text)
    {
        string bad = ""; int longest = 0; Move now = null; List<Move> found = new List<Move>(); int number = 0;
        foreach (string raw in text.Split('\n'))
        {
            number = number + 1; string line = raw; int note = line.IndexOf('#'); if (note >= 0) { line = line.Substring(0, note); } line = line.Trim(); if (line.Length == 0) { continue; }
            if (line[0] == '[') { int end = line.IndexOf(']'); if (end < 0) { bad = bad + " line " + number; now = null; continue; } now = new Move(); now.name = line.Substring(1, end - 1).Trim(); now.loop = line.IndexOf("loop", end) > 0; found.Add(now); continue; }
            string[] parts = line.Split(new char[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries); float[] key = new float[KeyPart.COUNT]; bool fine = now != null && parts.Length >= KeyPart.FIRST && parts.Length <= KeyPart.COUNT;
            for (int i = 0; fine && i < parts.Length; i++) { fine = float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out key[i]) && !float.IsNaN(key[i]) && !float.IsInfinity(key[i]); }
            if (fine) { now.keys.Add(key); longest = System.Math.Max(longest, parts.Length); } else { bad = bad + " line " + number; }
        }
        // Files from before the bow had moves of its own hold numbers for it that nothing used. How he holds it at rest comes from the standard pose.
        bool older = true; foreach (Move m in found) { if (m.name == "bow walk") { older = false; } }
        if (older) { Move first = Find("bow"); foreach (Move m in found) { if (m.name != "bow" || first == null) { continue; } foreach (float[] k in m.keys) { k[KeyPart.TURN] = first.keys[0][KeyPart.TURN]; k[KeyPart.PITCH] = first.keys[0][KeyPart.PITCH]; k[KeyPart.ROLL] = first.keys[0][KeyPart.ROLL]; } } }
        // Before the bow could be posed while shooting, it stayed upright after the shot. Such a file gets the standard follow-through; hands and body stay as they were.
        if (longest <= KeyPart.BEND) { foreach (Move m in found) { if (m.name == "bow aim") { foreach (float[] k in m.keys) { FollowThrough(k); } } } }
        foreach (Move m in found) { if (m.keys.Count == 0) { continue; } m.Sort(); Put(m); }
        return bad.Trim();
    }

    static void FollowThrough(float[] key)
    {
        float u = System.MathF.Min(1.0f, System.MathF.Max(0.0f, (key[KeyPart.AT] - 1.0f) / 0.9f)); u = u * (2.0f - u); key[KeyPart.TURN] = System.MathF.Round(14.0f * u); key[KeyPart.PITCH] = System.MathF.Round(36.0f * u); key[KeyPart.ROLL] = System.MathF.Round(10.0f * u);
    }

    public void Put(Move m) { for (int i = 0; i < moves.Count; i++) { if (moves[i].name == m.name) { moves[i] = m; return; } } moves.Add(m); }

    public string Write()
    {
        StringBuilder s = new StringBuilder(); s.Append(StandardMoves.Heading);
        foreach (Move m in moves)
        {
            s.Append("\n[").Append(m.name).Append("]").Append(m.loop ? " loop" : "").Append("\n#"); for (int i = 0; i < Names.Length; i++) { s.Append(Names[i].PadLeft(i == 0 ? 5 : 8)); } s.Append('\n');
            foreach (float[] k in m.keys) { for (int i = 0; i < KeyPart.COUNT; i++) { bool degrees = KeyPart.Degrees(i); s.Append(k[i].ToString(degrees ? "0.#" : "0.###", CultureInfo.InvariantCulture).PadLeft(i == 0 ? 6 : 8)); } s.Append('\n'); }
        }
        return s.ToString();
    }
}
}
