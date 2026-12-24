using SwordAndSpirit.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SwordAndSpirit.Game
{
    /// <summary>Guard bar, aiming dot and a help panel (H). A stand-in until the game has a designed interface.</summary>
    [RequireComponent(typeof(DuelController))]
    public class DuelHud : MonoBehaviour
    {
        static readonly Color Gold = new Color(1f, 0.82f, 0.25f), Teal = new Color(0.2f, 0.85f, 0.87f);

        DuelController duel; GUIStyle text; Texture2D dot;
        float smoothDt = 0.016f; bool help = true;

        void Awake() { duel = GetComponent<DuelController>(); }

        void Update()
        {
            smoothDt = Mathf.Lerp(smoothDt, Time.unscaledDeltaTime, 0.05f);
            if (Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame) { help = !help; }
        }

        void OnGUI()
        {
            Sim sim = duel.Sim;
            if (sim == null || Event.current.type != EventType.Repaint) { return; }
            float w = Screen.width, h = Screen.height, unit = h / 900f;
            if (text == null) { text = new GUIStyle(GUI.skin.label); }
            text.fontSize = Mathf.RoundToInt(15f * unit);

            float bar = 300f * unit, y = h - 40f * unit;
            Box(w * 0.5f - bar * 0.5f - 3f * unit, y - 3f * unit, bar + 6f * unit, 12f * unit, new Color(0.08f, 0.07f, 0.16f, 0.7f));
            Box(w * 0.5f - bar * 0.5f, y, bar * Mathf.Clamp01(sim.guard / sim.guard_max), 6f * unit, sim.blocking ? Color.white : Teal);
            if (sim.combo > 1) { Label(w - 130f * unit, 14f * unit, sim.combo + " hits"); }
            if (sim.dotLive) { DrawAim(sim, w, h); }
            if (duel.FeelNote.Length > 0) { Label(16f * unit, 14f * unit, duel.FeelNote); }
            if (!help) { return; }
            Box(8f * unit, 32f * unit, 850f * unit, 74f * unit, new Color(0.08f, 0.07f, 0.16f, 0.6f));
            Label(16f * unit, 36f * unit, Mathf.RoundToInt(1f / Mathf.Max(0.001f, smoothDt)) + " fps      H hides this");
            Label(16f * unit, 58f * unit, "WASD move    Space jump    Shift dash    Left click cut    E overhead    Q thrust    Right click guard");
            Label(16f * unit, 80f * unit, "Pad: X cut    Y overhead    RB thrust    LB guard    B dash    A jump        T or D-pad up: sandbag swings back " + (sim.bagFights ? "ON" : "OFF"));
        }

        // Screen spots run from the middle; 1 = half the screen height.
        void DrawAim(Sim sim, float w, float h)
        {
            float size = Mathf.Max(7f, h * 0.0095f);
            for (int i = sim.queued - 1; i >= 0; i--)
            {
                Color c = sim.qBag[i] ? Gold : Color.white; c.a = i == 0 ? 0.7f : 0.4f;
                Line(w, h, sim.qX0[i], sim.qY0[i], sim.qX1[i], sim.qY1[i], size * 0.55f, c);
            }
            if (sim.drawing) { Line(w, h, sim.drawX, sim.drawY, sim.dotX, sim.dotY, size * 0.6f, sim.lineOnBag ? Gold : Color.white); }
            bool hot = sim.drawing ? sim.lineOnBag : sim.aimInReach;
            Spot(w, h, sim.dotX, sim.dotY, size * (sim.freeze > 0f ? 1.8f : 1f), hot ? Gold : Color.white);
        }

        void Line(float w, float h, float x0, float y0, float x1, float y1, float size, Color c)
        {
            int n = Mathf.Min(48, (int)(new Vector2(x1 - x0, y1 - y0).magnitude / 0.04f));
            for (int i = 0; i <= n; i++) { float k = n == 0 ? 0f : i / (float)n; Spot(w, h, Mathf.Lerp(x0, x1, k), Mathf.Lerp(y0, y1, k), size, c); }
        }

        void Spot(float w, float h, float x, float y, float size, Color c)
        {
            if (dot == null) { dot = MakeDot(); }
            float px = w * 0.5f + x * h * 0.5f, py = h * 0.5f - y * h * 0.5f, big = size * 1.5f;
            GUI.color = new Color(0f, 0f, 0f, 0.6f * c.a); GUI.DrawTexture(new Rect(px - big * 0.5f, py - big * 0.5f, big, big), dot);
            GUI.color = c; GUI.DrawTexture(new Rect(px - size * 0.5f, py - size * 0.5f, size, size), dot);
            GUI.color = Color.white;
        }

        static Texture2D MakeDot()
        {
            var picture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++) { for (int x = 0; x < 32; x++) { picture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(15.5f - new Vector2(x - 15.5f, y - 15.5f).magnitude))); } }
            picture.Apply();
            return picture;
        }

        static void Box(float x, float y, float w, float h, Color c) { GUI.color = c; GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture); GUI.color = Color.white; }

        void Label(float x, float y, string words)
        {
            var area = new Rect(x + 1f, y + 1f, 2400f, 60f);
            GUI.color = new Color(0f, 0f, 0f, 0.7f); GUI.Label(area, words, text);
            area.x -= 1f; area.y -= 1f;
            GUI.color = Color.white; GUI.Label(area, words, text);
        }
    }
}
