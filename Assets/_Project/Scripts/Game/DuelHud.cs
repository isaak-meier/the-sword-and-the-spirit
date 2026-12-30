using SwordAndSpirit.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SwordAndSpirit.Game
{
    /// <summary>Health, rounds, guard bar, aiming dot and a help panel (H). A stand-in until the game has a designed interface.</summary>
    [RequireComponent(typeof(DuelController))]
    public class DuelHud : MonoBehaviour
    {
        static readonly Color Gold = new Color(1f, 0.82f, 0.25f), Teal = new Color(0.2f, 0.85f, 0.87f), Scarlet = new Color(0.86f, 0.07f, 0.11f), Dark = new Color(0.08f, 0.07f, 0.16f, 0.7f);

        DuelController duel; GUIStyle text, title; Texture2D dot; readonly float[] trail = { 1f, 1f, 1f, 1f }; // health a moment ago, so each hit shows what it took
        float smoothDt = 0.016f; bool help = true;

        Player me; Prompts Prompts => me.words; Color Ours => me.team.stoneBase == 0 ? Teal : Scarlet; Color Theirs => me.team.stoneBase == 0 ? Scarlet : Teal; float met;

        void Awake() { duel = GetComponent<DuelController>(); }

        /// <summary>Whose screen this is.</summary>
        internal void Belong(Player player) { me = player; help = !player.Split; met = 0f; for (int i = 0; i < floating.Length; i++) { floating[i].age = 0f; } wordAge[0] = wordAge[1] = 9f; toastAge = 9f; }

        void Update()
        {
            smoothDt = Mathf.Lerp(smoothDt, Time.unscaledDeltaTime, 0.05f);
            met += Time.unscaledDeltaTime; if (me != null && me.controls.HelpPressed(me.team.Fighting() && !(me.Mage && me.team.Magic()))) { help = !help; }
        }

        void OnGUI()
        {
            if (me == null || me.team == null || duel.Posing || duel.Choosing || Event.current.type != EventType.Repaint) { return; }
            Rect area = me.Area(); GUI.BeginClip(area); Draw(me.team, area.width, area.height); GUI.EndClip();
        }

        void Draw(Sim sim, float w, float h)
        {
            float unit = me.Split ? Mathf.Min(h / 620f, w / 1180f) : h / 900f; // small pieces of the screen keep words you can read
            if (text == null) { text = new GUIStyle(GUI.skin.label); }
            text.fontSize = Mathf.RoundToInt(15f * unit);

            if (sim.Fighting()) { DrawTeams(sim, w, h, unit); } DrawNumbers(w, h, unit); DrawToast(w, h, unit); DrawAsk(w, h, unit);
            if (me.Split && !help && met < 12f) { string hint = Prompts.Help + ": what the buttons do"; Box(8f * unit, 70f * unit, text.CalcSize(new GUIContent(hint)).x + 18f * unit, 26f * unit, Dark); Label(16f * unit, 71f * unit, hint); }
            if (me.Mage) { DrawMage(sim, w, h, unit); return; }
            Edges(w, h, Mathf.Clamp01(1f - sim.hurtT / 0.45f));
            float bar = 300f * unit, y = h - 40f * unit;
            if (sim.StabReady()) { DrawPrompt(sim.rival, w, h, unit); } DrawCombo(sim, w, h, unit); if (sim.grabbed) { Title(w * 0.5f, h * 0.70f, unit, "Tear loose: " + Prompts.Jump + " or " + Prompts.Dash, 24f, new Color(1f, 0.86f, 0.58f), 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 14f)); }
            bool tired = sim.winded && Mathf.Repeat(Time.unscaledTime * 5f, 1f) > 0.4f; DrawDeadly(sim, w, h, unit);
            Bar(w, y, bar, unit, sim.guard / sim.guard_max, tired ? Color.white : sim.winded ? Scarlet : sim.blocking ? Color.white : Teal); if (sim.Skilled()) { DrawRhythm(sim, w, h, bar, unit); }
            if (sim.charging) { Bar(w, y - 20f * unit, bar, unit, sim.charge, sim.charge >= 1f && Mathf.Repeat(Time.time * 8f, 1f) > 0.5f ? Color.white : Gold); }
            if (sim.combo > 1 && !sim.Skilled()) { Label(w * 0.5f + 190f * unit, h - 48f * unit, sim.combo + " hits"); }
            if (sim.dotLive) { DrawAim(sim, w, h); } if (sim.weapon != Sim.SWORD) { DrawBow(sim, w, h, unit); } DrawWeapons(sim, w, h, unit);
            if (duel.FeelNote.Length > 0) { Label(16f * unit, h - 30f * unit, duel.FeelNote); }
            if (!help) { return; }
            string move = Prompts.Move + " move    " + Prompts.Jump + " jump    " + Prompts.Dash + " dash    ", others = "    " + Prompts.Weapons + "    " + Prompts.Swap + (sim.Shared() ? ": trade places" : ": play the mage");
            if (sim.weapon == Sim.BOW) { Panel(unit, sim, move + Prompts.Light + " quick shot" + others, "Hold " + Prompts.Aim + " to aim, hold " + Prompts.Shoot + " to draw, let go to shoot. Let go as it turns gold for a perfect shot" + Extra(sim)); return; }
            if (sim.weapon == Sim.SPEAR) { Panel(unit, sim, move + Prompts.Light + " x3 jabs    " + Prompts.Finish + " sweep, no guard stops it" + others, Prompts.Guard + " spin to block    " + Prompts.Thrust + " throw, hold it to aim" + Extra(sim)); return; }
            if (sim.Rules())
            {
                Panel(unit, sim, Prompts.Light + " cut. Press it again just as the blade lands to go on: too early or too often drops it. A miss leaves you open", Prompts.Finish + " finisher, goes through a guard. " + Prompts.Sides + " to choose the side. He is on his back? " + Prompts.Finish + " again    " + Prompts.Thrust + " thrust",
                    Prompts.Guard + " guard, or early in a swing: feint    " + Prompts.Dash + " dash    " + Prompts.Jump + " jump, also to land on your feet    In the air, " + Prompts.Finish + ": smash the ground", "A hit goes into anything: another weapon, a jump, a dash. " + Prompts.Throws + ". Thrown yourself? Lean on " + Prompts.Move + " to bend your flight", Prompts.Weapons + "    " + Prompts.Swap + (sim.Shared() ? ": trade places" : ": play the mage") + Extra(sim)); return;
            }
            Panel(unit, sim, move + Prompts.Light + " x3 combo    " + Prompts.Finish + " overhead    " + Prompts.Thrust + " thrust" + others, Prompts.Guard + " guard    In guard: hold " + Prompts.Jump + ", let go to super jump" + Extra(sim));
        }

        void Panel(float unit, Sim sim, params string[] lines)
        {
            float y = sim.Fighting() ? 92f * unit : 14f * unit; string sharp = duel.PictureScale < sim.sharpness - 0.01f ? " at " + Mathf.RoundToInt(duel.PictureScale * 100f) + "% sharpness" : ""; bool walks = !me.Mage && !me.controls.UsingPad && me.controls.Lefty == 0 && sharp.Length == 0 && !me.Split;
            string top = Mathf.RoundToInt(1f / Mathf.Max(0.001f, smoothDt)) + " fps" + sharp + "      " + Prompts.Help + " hides this      " + Prompts.Players + ": players"; if (!me.Split) { top += "      K: animations      C: combo test      L: " + (me.controls.Lefty == 0 ? "lefty keys" : me.controls.Lefty == 1 ? "lefty, swap the mouse buttons" : "right-handed keys") + (walks ? "      Swing walking forward or back to step that way" : ""); }
            // On a piece of the screen long lines go on underneath
            float wide = 1130f * unit; if (!me.Split) { wide = text.CalcSize(new GUIContent(top)).x; foreach (string line in lines) { wide = Mathf.Max(wide, text.CalcSize(new GUIContent(line)).x); } wide += 18f * unit; } float one = 22f * unit, tall = 30f * unit; text.wordWrap = me.Split; if (me.Split) { foreach (string line in lines) { tall += Mathf.Max(one, text.CalcHeight(new GUIContent(line), wide - 16f * unit)); } } else { tall += one * lines.Length; }
            Box(8f * unit, y, wide, tall, new Color(0.08f, 0.07f, 0.16f, me.Split ? 0.78f : 0.6f)); Label(16f * unit, y + 4f * unit, top, wide); y += 26f * unit; foreach (string line in lines) { Label(16f * unit, y, line, wide - 16f * unit); y += me.Split ? Mathf.Max(one, text.CalcHeight(new GUIContent(line), wide - 16f * unit)) : one; } text.wordWrap = false;
        }

        string Extra(Sim sim)
        {
            if (me.Split) { return ""; }
            if (!duel.Practising) { return "    " + Prompts.Practice + ": practice"; }
            return "    " + Prompts.Partner + ": partner " + duel.Partner + (sim.Fighting() ? "" : "    " + Prompts.Foes + ": enemy spirits " + (sim.foesOn ? "ON" : "OFF")) + "    " + Prompts.Practice + ": fight";
        }

        static readonly string[] HitNames = { "Cut", "Thrust", "Finisher", "Heart stab", "Jab", "Sweep", "Spear throw", "Arrow", "Jump smash" }, Verdicts = { "on time", "too early", "too late", "one click too many" };

        // The combo test: every hit and its damage, and where each click fell. Green is the time that counts.
        // ---- Combos ----
        int chained; float chainedHurt, chainedAge = 9f, chainedKick = 9f;

        // How many hits he has taken without a moment to himself, and what they cost him. It stays for a moment after he gets away
        void DrawCombo(Sim sim, float w, float h, float unit)
        {
            if (sim.rival == null || !sim.Melee() || sim.Testing()) { return; } chainedAge += Time.unscaledDeltaTime; chainedKick += Time.unscaledDeltaTime; int now = sim.rival.juggle; if (now > 0) { if (now != chained) { chainedKick = 0f; } chained = now; chainedHurt = sim.rival.juggleHurt; chainedAge = 0f; }
            if (chained < 2 || chainedAge > 1.4f) { return; } float left = Mathf.Clamp01((1.4f - chainedAge) * 2.5f), kick = Mathf.Clamp01(1f - chainedKick / 0.14f), x = w * (me.Split ? 0.80f : 0.76f), y = h * 0.34f; Color c = Color.Lerp(Color.white, Color.Lerp(Gold, Scarlet, Mathf.Clamp01((chained - 5f) / 6f)), Mathf.Clamp01((chained - 1f) / 4f));
            Title(x, y, unit, chained + " hits", 40f + 16f * kick + Mathf.Min(chained, 10f), c, left, true); Title(x, y + 46f * unit, unit, Mathf.RoundToInt(chainedHurt) + " damage", 20f, Color.white, left * 0.9f, true);
        }

        void DrawLab(Sim sim, float w, float unit)
        {
            const int Most = 9; int hits = Mathf.Min(sim.labCount, sim.labHits.Length), from = Mathf.Max(0, hits - Most), rows = hits - from; float wide = 360f * unit, x = w - wide - 16f * unit, y = 56f * unit, left = x + 14f * unit, line = 21f * unit;
            Box(x, y, wide, (sim.labCount == 0 ? 82f : 198f) * unit + rows * line, new Color(0.08f, 0.07f, 0.16f, 0.72f));
            string worn = Prompts.Foes + ": he starts " + (sim.labWorn < 0.1f ? "fresh" : sim.labWorn < 0.5f ? "hurt" : "nearly down");
            if (sim.labCount == 0) { Label(left, y + 8f * unit, "Combo test. Hit him, and keep hitting him."); Label(left, y + 30f * unit, "It ends when he can move again."); Label(left, y + 52f * unit, worn); return; }
            text.fontSize = Mathf.RoundToInt(24f * unit); Label(left, y + 6f * unit, sim.labCount + (sim.labCount == 1 ? " hit" : " hits") + "    " + Mathf.RoundToInt(sim.labHurt) + " damage"); text.fontSize = Mathf.RoundToInt(15f * unit); y += 42f * unit;
            for (int i = 0; i < rows; i++) { Sim.LabHit hit = sim.labHits[from + i]; Label(left, y, (from + i + 1) + "   " + HitNames[hit.kind]); Label(x + wide - 70f * unit, y, Mathf.RoundToInt(hit.hurt).ToString()); y += line; }

            const float Early = 0.25f, Late = 0.45f; float room = wide - 28f * unit, one = room / (Early + Late), zero = left + Early * one; y += 8f * unit;
            Box(left, y, room, 12f * unit, new Color(1f, 1f, 1f, 0.14f)); Box(zero - sim.combo_early * one, y, (sim.combo_early + sim.combo_window) * one, 12f * unit, new Color(Good.r, Good.g, Good.b, 0.45f)); Box(zero - 1f * unit, y - 3f * unit, 2f * unit, 18f * unit, Color.white);
            for (int i = 0; i < sim.labClickCount; i++) { Sim.LabClick click = sim.labClicks[i]; bool last = i == sim.labClickCount - 1; Color c = click.verdict == Sim.CLICK_GOOD ? Good : Scarlet; c.a = last ? 1f : 0.55f; Box(zero + Mathf.Clamp(click.off, -Early, Late) * one - 2f * unit, y - (last ? 5f : 1f) * unit, 4f * unit, (last ? 22f : 14f) * unit, c); }
            y += 20f * unit; string press = "White line: the blade lands";
            if (sim.labClickCount > 0) { Sim.LabClick click = sim.labClicks[sim.labClickCount - 1]; int ms = Mathf.RoundToInt(Mathf.Abs(click.off) * 1000f); press = "Last click: " + Verdicts[click.verdict] + (click.verdict == Sim.CLICK_TWICE ? "" : ", " + ms + " ms " + (click.off < 0f ? "before" : "after") + " it landed"); }
            Label(left, y, press); y += line; Label(left, y, (sim.labFar > 0.5f ? "Thrown " + sim.labFar.ToString("0.0") + " m    " : "") + (sim.labHurt >= sim.rival.fighter_health ? "Enough to knock him out" : Mathf.RoundToInt(100f * sim.labHurt / sim.rival.fighter_health) + "% of his health")); y += line;
            Label(left, y, "Best: " + sim.labBestHits + (sim.labBestHits == 1 ? " hit, " : " hits, ") + Mathf.RoundToInt(sim.labBestHurt) + " damage"); y += line; Label(left, y, worn);
        }

        string toast = ""; float toastAge = 9f;

        /// <summary>A line in the middle of the screen for a moment: a controller was plugged in, the keys changed.</summary>
        public void Say(string words) { toast = words; toastAge = 0f; }

        void DrawToast(float w, float h, float unit) { toastAge += Time.unscaledDeltaTime; if (toastAge < 2.2f) { Title(w * 0.5f, h * 0.34f, unit, toast, 26f, Color.white, Mathf.Clamp01((2.2f - toastAge) * 3f)); } }

        /// <summary>The other person on this team would like to trade places.</summary>
        public void Ask(float left) { asked = left; }
        float asked;
        void DrawAsk(float w, float h, float unit) { if (asked > 0f) { asked -= Time.unscaledDeltaTime; Title(w * 0.5f, h * 0.40f, unit, "Trade places? " + Prompts.Swap + ": yes", 24f, Gold, 1f); } }

        // ---- The match ----
        void DrawTeams(Sim sim, float w, float h, float unit)
        {
            Sim enemy = sim.rival; Health(sim, w, unit, false, Ours, 0); Health(enemy, w, unit, true, Theirs, 2);
            if (sim.training > 0) { string he = "Training: he " + duel.Partner + "      " + Prompts.Partner + ": next"; Box(w * 0.5f - 160f * unit, 14f * unit, 320f * unit, 26f * unit, Dark); Label(w * 0.5f - 150f * unit, 17f * unit, he); }
            for (int i = 0; sim.training == 0 && i < (int)sim.rounds_to_win; i++)
            {
                float x = (22f + i * 24f) * unit, size = 14f * unit;
                Box(w * 0.5f - x - size, 22f * unit, size, size, i < sim.wins ? Gold : Dark); Box(w * 0.5f + x, 22f * unit, size, size, i < enemy.wins ? Gold : Dark);
            }
            Words(sim, w, h, unit, 0); Words(enemy, w, h, unit, 1); if (sim.Testing() && !me.Mage) { DrawLab(sim, w, unit); }
            if (!enemy.fallen) { Follow(new Vector3(enemy.x, enemy.y + 2.15f, enemy.z), w, h, unit, enemy.health / enemy.fighter_health, enemy.Rules() ? enemy.guard / enemy.guard_max : -1f, enemy.winded); }
            if (sim.phase == Sim.READY) { Title(w, h, unit, sim.phaseT < sim.round_wait * 0.62f ? "Round " + (sim.wins + enemy.wins + 1) : "Ready"); }
            if (sim.phase == Sim.FIGHT && sim.phaseT < 0.7f) { Title(w, h, unit, "Fight!"); }
            if (sim.phase != Sim.OVER || (sim.phaseT < 0.9f && (sim.slain == Sim.SLICED || enemy.slain == Sim.SLICED))) { return; }
            string words = sim.lastWinner == 0 ? "Double knockout" : sim.lastWinner == 1 ? "Knockout!" : "You are down"; if (sim.matchOver && sim.phaseT > 1.4f) { words = sim.wins > enemy.wins ? "You win the match!" : "They win the match"; }
            Title(w, h, unit, words); if (sim.matchOver && sim.phaseT > 1.8f) { Label(w * 0.5f - 72f * unit, h * 0.22f + 74f * unit, Prompts.Light + " to fight again"); }
        }

        readonly float[] wordAge = { 9f, 9f }; readonly string[] word = { "", "" }; readonly Vector3[] wordAt = new Vector3[2]; readonly Color[] wordColour = new Color[2];

        /// <summary>Told about everything that happens, so it can name blocks and parries.</summary>
        public void React(Sim sim, int events, int side)
        {
            for (int i = 0; i < sim.numberCount; i++) { Launch(sim.numbers[i], side); }
            string say = (events & Sim.EV_PARRY) != 0 ? "Parry!" : (events & Sim.EV_BREAK) != 0 ? "Guard break!" : (events & Sim.EV_BLOCK) != 0 ? "Block" : ""; if (say.Length == 0 || sim.hit_words < 0.5f) { return; }
            word[side] = say; wordAge[side] = 0f; wordAt[side] = new Vector3(sim.guardSpot.x, sim.guardSpot.y + 0.75f, sim.guardSpot.z); wordColour[side] = say == "Parry!" ? new Color(1f, 0.86f, 0.35f) : say == "Block" ? new Color(0.80f, 0.92f, 1f) : new Color(1f, 0.42f, 0.36f);
        }

        struct Floating { public Vector3 at; public string words; public float age, size, drift; public Color colour; }
        readonly Floating[] floating = new Floating[24]; int nextFloating;

        // Yellow for damage you deal, red for damage you take. Bigger hits get bigger numbers.
        void Launch(Hurt hurt, int side)
        {
            if (me.team.hit_numbers < 0.5f) { return; } bool ours = side == 0 && hurt.friend; float strong = Mathf.InverseLerp(5f, 28f, hurt.amount);
            floating[nextFloating] = new Floating { at = new Vector3(hurt.at.x, hurt.at.y, hurt.at.z), words = "-" + Mathf.Max(1, Mathf.RoundToInt(hurt.amount)), age = 0.0001f, size = Mathf.Lerp(34f, 62f, strong), drift = (nextFloating % 2 == 0 ? 1f : -1f) * Random.Range(0.45f, 0.7f), colour = ours ? new Color(1f, 0.22f, 0.25f) : Color.Lerp(new Color(1f, 0.93f, 0.45f), new Color(1f, 0.72f, 0.10f), strong) };
            nextFloating = (nextFloating + 1) % floating.Length;
        }

        void DrawNumbers(float w, float h, float unit)
        {
            for (int i = 0; i < floating.Length; i++)
            {
                ref Floating f = ref floating[i]; if (f.age <= 0f) { continue; } f.age += Time.unscaledDeltaTime; float k = f.age / 0.95f; if (k >= 1f) { f.age = 0f; continue; }
                Vector3 p = me.camera.WorldToViewportPoint(f.at + Vector3.up * (0.35f + 0.65f * (1f - (1f - k) * (1f - k))) + me.camera.transform.right * (f.drift * (0.7f + 0.3f * k))); if (p.z < 0f) { continue; }
                if (p.z < 1.5f) { p = new Vector3(0.5f + 0.06f * f.drift, 0.36f + 0.06f * k, 1f); } // it is you, in first person
                Title(p.x * w, (1f - p.y) * h, unit, f.words, f.size * (1f + 0.7f * Mathf.Clamp01(1f - f.age / 0.12f)), f.colour, Mathf.Clamp01((1f - k) * 3f), true); // lands big, then settles
            }
        }

        // Pops up where it happened, then drifts off
        void Words(Sim sim, float w, float h, float unit, int side)
        {
            float life = word[side] == "Block" ? 0.45f : 0.75f; wordAge[side] += Time.unscaledDeltaTime; float k = wordAge[side] / life; if (k >= 1f) { return; }
            Vector3 p = me.camera.WorldToViewportPoint(wordAt[side] + Vector3.up * (0.35f * k)); if (p.z < 0f) { return; }
            Title(p.x * w, (1f - p.y) * h, unit, word[side], (word[side] == "Block" ? 26f : 40f) * (1f + 0.5f * Mathf.Clamp01(1f - k * 5f)), wordColour[side], Mathf.Clamp01((1f - k) * 2.5f));
        }

        // A swordsman's long bar with the mage's short one underneath. The enemy's side is mirrored.
        void Health(Sim team, float w, float unit, bool right, Color colour, int slot)
        {
            float wide = 460f * unit, x = right ? w - 16f * unit - wide : 16f * unit, sword = team.health / team.fighter_health, mage = team.mageLife / team.mage_life;
            trail[slot] = Mathf.Max(sword, Mathf.MoveTowards(trail[slot], sword, Time.unscaledDeltaTime * 0.35f)); trail[slot + 1] = Mathf.Max(mage, Mathf.MoveTowards(trail[slot + 1], mage, Time.unscaledDeltaTime * 0.35f));
            Meter(x, 16f * unit, wide, 20f * unit, unit, sword, trail[slot], right, colour);
            if (team.training > 0 || team.rival.training > 0) { return; } // no mages in training
            float thin = wide * 0.52f, mx = right ? x + wide - thin : x; Meter(mx, 44f * unit, thin, 10f * unit, unit, mage, trail[slot + 1], right, Color.Lerp(colour, new Color(0.62f, 0.45f, 1f), 0.65f));
            string sheLies = team.mageOut ? "Mage out" : team.downT > 0f ? "Mage down!" : "Mage"; float tag = right ? mx - 98f * unit : mx + thin + 8f * unit; Box(tag, 38f * unit, 90f * unit, 22f * unit, Dark); Label(tag + 6f * unit, 38f * unit, sheLies);
        }

        static void Meter(float x, float y, float wide, float tall, float unit, float full, float was, bool right, Color c)
        {
            full = Mathf.Clamp01(full); was = Mathf.Clamp01(was); Box(x - 3f * unit, y - 3f * unit, wide + 6f * unit, tall + 6f * unit, Dark);
            Box(right ? x + wide * (1f - was) : x, y, wide * was, tall, new Color(1f, 0.95f, 0.85f, 0.9f)); Box(right ? x + wide * (1f - full) : x, y, wide * full, tall, c);
        }

        // A small bar over the enemy's head, or a marker at the edge of the screen when he is out of sight
        void Follow(Vector3 at, float w, float h, float unit, float full, float breath, bool winded)
        {
            if (me.Mage && me.team.Inside()) { return; }
            Vector3 p = me.camera.WorldToViewportPoint(at); bool off = p.z < 0f || p.x < 0.02f || p.x > 0.98f || p.y < 0.03f || p.y > 0.97f;
            if (!off) { float wide = 74f * unit; Meter(p.x * w - wide * 0.5f, (1f - p.y) * h, wide, 5f * unit, unit * 0.6f, full, full, false, Theirs); if (breath >= 0f) { Meter(p.x * w - wide * 0.5f, (1f - p.y) * h + 9f * unit, wide, 3f * unit, unit * 0.6f, breath, breath, false, winded && Mathf.Repeat(Time.unscaledTime * 5f, 1f) > 0.4f ? Color.white : Teal); } return; }
            float x = (p.x - 0.5f) * 2f, y = (p.y - 0.5f) * 2f; if (p.z < 0f) { x = -x; y = -1f; } float far = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y), 0.01f); Spot(w, h, x / far * 0.94f * w / h, y / far * 0.90f, 20f * unit, Theirs);
        }

        void Title(float w, float h, float unit, string words) { Title(w * 0.5f, h * 0.22f, unit, words, 54f, new Color(1f, 0.97f, 0.90f), 1f); }

        void Title(float x, float y, float unit, string words, float size, Color colour, float strength, bool outlined = false)
        {
            if (title == null) { title = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold }; } title.fontSize = Mathf.RoundToInt(size * unit);
            float drop = size * 0.055f * unit; var area = new Rect(x - 700f * unit + drop, y - 60f * unit + drop, 1400f * unit, 120f * unit); GUI.color = new Color(0.1f, 0.05f, 0.12f, 0.8f * strength); GUI.Label(area, words, title);
            area.x -= drop; area.y -= drop;
            if (outlined) { for (int i = 0; i < 4; i++) { GUI.Label(new Rect(area.x + (i < 2 ? -drop : drop), area.y + (i % 2 == 0 ? -drop : drop), area.width, area.height), words, title); } }
            colour.a = strength; GUI.color = colour; GUI.Label(area, words, title); GUI.color = Color.white;
        }

        static Texture2D redEdge;

        // The rim of the picture glows red when you are hurt
        static void Edges(float w, float h, float strength) { Edges(w, h, 0.58f * strength, new Color(0.88f, 0.08f, 0.16f)); }

        static void Edges(float w, float h, float strength, Color c)
        {
            if (strength <= 0f) { return; }
            if (redEdge == null)
            {
                redEdge = new Texture2D(64, 36, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                for (int y = 0; y < 36; y++) for (int x = 0; x < 64; x++) { float dx = (x + 0.5f) / 32f - 1f, dy = (y + 0.5f) / 18f - 1f, far = Mathf.Clamp01((Mathf.Sqrt(dx * dx + dy * dy) - 0.75f) / 0.62f); redEdge.SetPixel(x, y, new Color(1f, 1f, 1f, far * far * (3f - 2f * far))); }
                redEdge.Apply();
            }
            c.a = strength; GUI.color = c; GUI.DrawTexture(new Rect(0f, 0f, w, h), redEdge); GUI.color = Color.white;
        }

        static void Bar(float w, float y, float wide, float unit, float full, Color c)
        {
            Box(w * 0.5f - wide * 0.5f - 3f * unit, y - 3f * unit, wide + 6f * unit, 12f * unit, new Color(0.08f, 0.07f, 0.16f, 0.7f));
            Box(w * 0.5f - wide * 0.5f, y, wide * Mathf.Clamp01(full), 6f * unit, c);
        }

        static readonly string[] SpellNames = { "Star", "Stone", "Spirit" };

        static readonly string[] CardNames = { "Star", "Stone", "Spirit", "Lance", "Comet", "Pillar", "Wall", "Quake", "Boulder", "Swordsman", "Bowman", "Bird", "Quicksand", "Air shield" }, CardWords = { "a quick bolt of light", "", "", "hits at once, if you aim well", "slow, wide, and it hurts", "hold to choose its height", "hold and drag to choose its length", "trips everyone standing on it", "flies where you look, click to smash it", "runs in and cuts", "shoots from a distance", "dives from the air", "hands of sand hold whoever wades in", "stops everything from the front and above, open behind" }, Orders = { "free to choose", "after the swordsman", "after the mage", "holding a place" };
        static readonly Color[] PageInk = { new Color(1f, 0.85f, 0.43f), new Color(0.79f, 0.61f, 1f), new Color(0.53f, 0.96f, 0.81f) }, Mana_ = { new Color(0.45f, 0.72f, 1f), new Color(1f, 0.35f, 0.40f) };

        static readonly string[] PageNames = { "Damage", "Stone", "Minions" }, Contents = { ":  1 star   2 lance   3 comet", ":  1 pillar   2 wall   3 quake   4 boulder   5 quicksand   6 air shield", ":  1 swordsman   2 bowman   3 bird" };

        // Three pages of cards, the hand she holds, her mana, her way out and what her minions are up to
        void DrawCards(Sim sim, float w, float h, float unit)
        {
            int card = sim.Card(), chain = sim.chainCount; bool dry = sim.dryT < 0.4f && Mathf.Repeat(sim.dryT * 10f, 1f) < 0.6f; float wide = 420f * unit, left = w * 0.5f - wide * 0.5f, y = h - 56f * unit, price = sim.Price(), all = chain > 0 ? price + sim.ChainCost() - sim.Cost(card) : price;
            Box(left - 3f * unit, y - 3f * unit, wide + 6f * unit, 20f * unit, Dark); Box(left, y, wide * Mathf.Clamp01(sim.mana / sim.mana_max), 14f * unit, Mana_[dry ? 1 : 0]);
            // What the next card takes, in white, and what the rest of the chain takes after it. Red = more than she has
            void Part(float from, float to, Color c) { from = Mathf.Clamp(from, 0f, sim.mana); to = Mathf.Clamp(to, 0f, sim.mana); if (to > from) { Box(left + wide * from / sim.mana_max, y, wide * (to - from) / sim.mana_max, 14f * unit, c); } }
            if (chain > 1) { Part(sim.mana - all, sim.mana - price, all > sim.mana ? new Color(1f, 0.45f, 0.40f, 0.75f) : new Color(1f, 1f, 1f, 0.38f)); } if (price > 0f) { Part(sim.mana - price, sim.mana, price > sim.mana ? Scarlet : new Color(1f, 1f, 1f, 0.78f)); }
            Label(left + wide + 12f * unit, y - 3f * unit, Mathf.FloorToInt(sim.mana) + " mana" + (chain > 1 ? ", " + chain + " cards cost " + Mathf.CeilToInt(all) : price > 0f ? ", costs " + Mathf.CeilToInt(price) : ""));

            // What the card does that she is choosing, or else the one she casts next. The cards themselves are in the book and in the air
            int? typing = me.controls.Typing; bool choosing = chain > 0 && sim.pickT < 1.1f; if (choosing) { card = sim.Chosen(); } string says = typing != null ? me.controls.UsingPad ? CardNames[sim.Chosen()] + "? " + Prompts.LinkFast : typing.Value == 0 ? "Page 1, 2 or 3?" : PageNames[typing.Value - 1] + Contents[typing.Value - 1] : (chain > 0 && !choosing ? "Next: " : "") + CardNames[card] + ": " + CardWords[card];
            text.fontSize = Mathf.RoundToInt(17f * unit); float hw = text.CalcSize(new GUIContent(says)).x + 28f * unit, hx = w * 0.5f - hw * 0.5f, hy = h - 156f * unit; Box(hx, hy, hw, 30f * unit, new Color(0.08f, 0.07f, 0.16f, 0.72f)); Box(hx, hy, 4f * unit, 30f * unit, typing != null ? Gold : PageInk[Sim.PageOf(card)]); Label(hx + 14f * unit, hy + 3f * unit, says); text.fontSize = Mathf.RoundToInt(15f * unit);

            // Her way out, and her minions
            string way = !sim.markOn ? Prompts.Thrust + ": set a mark to jump back to" : sim.SmellsTrap() ? "Something is wrong with your mark!" : sim.markCool > 0f ? "Teleport in " + Mathf.CeilToInt(sim.markCool) : Prompts.Thrust + ": teleport. Hold to move the mark"; if (sim.markOn && sim.markSeen && !sim.SmellsTrap()) { way += "   (they know it)"; }
            float low = w < 1300f * unit && h > 800f * unit ? 62f * unit : 0f; Box(12f * unit, h - 84f * unit - low, 390f * unit, 56f * unit, new Color(0.08f, 0.07f, 0.16f, 0.6f)); Label(22f * unit, h - 81f * unit - low, way); int many = sim.Minions(); Label(22f * unit, h - 56f * unit - low, many == 0 ? "No minions" : many + (many == 1 ? " minion, " : " minions, ") + Orders[sim.minionOrder] + "    " + Prompts.Finish + ": send them");
            if (sim.boulder.on) { Label(w * 0.5f - 130f * unit, h * 0.5f + 60f * unit, "Boulder: look where it should fly. " + Prompts.Light + ": smash"); } if (sim.holding) { Label(w * 0.5f - 120f * unit, h * 0.5f + 60f * unit, sim.Card() == Sim.PILLAR ? "Look up or down: " + sim.holdHigh.ToString("0.0") + " m. Let go to raise it" : sim.WallStones() + " stones. Let go to raise them"); }
            if (!help) { return; }
            Panel(unit, sim, Prompts.PageKeys + "    " + Prompts.AllCards + "    " + Prompts.Light + " cast. Hold it for a pillar's height or a wall's length",
                Prompts.Link + ": add the card to your chain, or " + Prompts.LinkFast + "    " + Prompts.Unlink + ": take one off, hold for all    " + Prompts.Light + ": the next one, hold to let them all go",
                Prompts.Guard + " shield    " + Prompts.Move + " glide    " + Prompts.Jump + " beat your wings    " + Prompts.Dash + " dive, all the way down to walk    Let go: stop, and sit    Mana: fly close to a portal on the spirit tree, and click each dot as its ring closes",
                Prompts.Finish + " sends minions to what you look at, twice sets them free. On an enemy mark it lays a trap    " + Prompts.Swap + (sim.Shared() ? ": trade places" : ": swordsman") + Extra(sim));
        }

        void DrawMage(Sim sim, float w, float h, float unit)
        {
            if (sim.dive == Sim.PLAYING) { DrawDots(sim, w, h, unit); } float white = sim.DiveWhite(); if (white > 0f) { Box(0f, 0f, w, h, new Color(0.80f, 0.98f, 1f, white)); } if (sim.dive == Sim.PLAYING || sim.dive == Sim.GOING_IN) { return; }
            if (sim.dive == Sim.COMING_OUT || sim.lastDive < 0.9f) { float left = sim.dive == Sim.COMING_OUT ? Mathf.Clamp01(sim.diveT * 6f) : Mathf.Clamp01((0.9f - sim.lastDive) * 3f); Title(w * 0.5f, h * 0.34f, unit, "+" + Mathf.RoundToInt(sim.diveMana) + " mana", 46f, new Color(0.62f, 0.92f, 1f), left, true); if (sim.diveFull) { Title(w * 0.5f, h * 0.34f + 46f * unit, unit, "Not one missed!", 22f, Gold, left, true); } }
            Spot(w, h, 0f, 0f, 7f * unit, Color.white); DrawGate(sim, w, h, unit);
            float hurt = Mathf.Clamp01(1f - sim.mageHurt / 0.6f); if (sim.downT > 0f) { hurt = Mathf.Max(hurt, 0.35f); }
            Edges(w, h, hurt);
            if (sim.mageOut) { Label(w * 0.5f - 130f * unit, h * 0.5f + 30f * unit, "Out for this round. " + Prompts.Swap + ": play the swordsman"); } else if (sim.downT > 0f) { Label(w * 0.5f - 60f * unit, h * 0.5f + 30f * unit, "Knocked down!"); }
            Bar(w, h - 84f * unit, 300f * unit, unit, sim.ward / sim.ward_max, sim.warding ? Color.white : Teal);
            for (int i = 0; i < (int)sim.mage_hits; i++) { Box(w * 0.5f + (i - (sim.mage_hits - 1f) * 0.5f) * 26f * unit - 9f * unit, h - 108f * unit, 18f * unit, 8f * unit, i < sim.mageHealth ? new Color(1f, 0.45f, 0.55f) : new Color(0.08f, 0.07f, 0.16f, 0.6f)); }
            foreach (Foe foe in sim.foes) { if (foe.on && foe.hunter) { Warn(new Vector3(foe.at.x, foe.at.y + 0.3f, foe.at.z), foe.wind > 0f, w, h, unit); } }
            if (sim.rival != null) { for (int i = 0; i < sim.rival.stars.Length; i++) { if (sim.rival.stars[i].on && sim.rival.stars[i].high) { V at = sim.rival.StarAt(i); Warn(new Vector3(at.x, at.y, at.z), true, w, h, unit); } } if (sim.rival.y > 4f) { Warn(new Vector3(sim.rival.x, sim.rival.y + 1f, sim.rival.z), true, w, h, unit); } }
            if (sim.Magic()) { DrawCards(sim, w, h, unit); return; }
            for (int i = 0; i < Sim.SPELLS; i++)
            {
                float x = w * 0.5f + (i - 1) * 130f * unit - 58f * unit, y = h - 58f * unit; bool open = sim.spell == i;
                Box(x, y, 116f * unit, 34f * unit, new Color(0.08f, 0.07f, 0.16f, open ? 0.85f : 0.5f));
                if (open) { Box(x, y + 31f * unit, 116f * unit * (1f - Mathf.Clamp01(sim.ready[i] / sim.SpellEvery(i))), 3f * unit, Gold); }
                Label(x + 12f * unit, y + 6f * unit, Prompts.Slot(i) + SpellNames[i]);
            }
            if (help && !sim.Magic()) { Panel(unit, sim, Prompts.Look + " look    " + Prompts.Move + " drift    " + Prompts.Jump + " up    " + Prompts.Dash + " down    " + Prompts.Spells + "    " + Prompts.Light + " cast", Prompts.Guard + ": hold your shield, or raise it just in time to throw them back    " + Prompts.Swap + ": swordsman" + Extra(sim)); }
        }

        // Marks an enemy coming for her, held at the edge of the screen when it is out of view
        void Warn(Vector3 at, bool striking, float w, float h, float unit)
        {
            Vector3 p = me.camera.WorldToViewportPoint(at); float x = (p.x - 0.5f) * 2f, y = (p.y - 0.5f) * 2f; if (p.z < 0f) { x = -x; y = -1f; }
            float far = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)); bool off = p.z < 0f || far > 0.94f; if (off) { x = x / Mathf.Max(far, 0.01f) * 0.94f; y = y / Mathf.Max(far, 0.01f) * 0.94f; }
            float beat = striking ? 1.6f : 1f; Spot(w, h, x * w / h, y, (off ? 20f : 9f) * beat * unit, striking ? Color.white : new Color(1f, 0.35f, 0.42f));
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

        float marked = 9f, readied = 9f; bool markedGold;

        /// <summary>Told what the bows did, for the crosshair and for naming a perfect hit.</summary>
        public void Archery(Sim sim, int side)
        {
            for (int i = 0; i < sim.noteCount; i++)
            {
                BowNote n = sim.notes[i]; Skill(n, side); if (side == 0 && n.kind == Sim.NOTE_READY) { readied = 0f; } bool thrown = n.kind == Sim.NOTE_PIERCE; if (n.kind != Sim.NOTE_HIT && !thrown) { continue; } if (side == 0) { marked = 0f; markedGold = n.perfect || thrown; }
                if ((n.perfect || thrown) && sim.hit_words > 0.5f) { word[side] = thrown ? "Skewered!" : "Perfect!"; wordAge[side] = 0f; wordAt[side] = new Vector3(n.at.x, n.at.y + 0.9f, n.at.z); wordColour[side] = new Color(1f, 0.86f, 0.35f); }
            }
        }

        // The words of the sword's own game
        void Skill(BowNote n, int side)
        {
            string say = n.kind == Sim.NOTE_SLIP ? "Slipped!" : n.kind == Sim.NOTE_WINDED ? "Out of breath" : n.kind == Sim.NOTE_TECH ? "Recovered!" : n.kind == Sim.NOTE_GRAB ? n.power < 0.5f ? "Grabbed!" : "Torn loose!" : n.kind == Sim.NOTE_DROP && side == 0 ? "Too early" : ""; if (say.Length == 0 || me.team.hit_words < 0.5f) { return; }
            word[side] = say; wordAge[side] = 0f; wordAt[side] = new Vector3(n.at.x, n.at.y + 0.6f, n.at.z); wordColour[side] = n.kind == Sim.NOTE_SLIP ? new Color(0.62f, 0.97f, 1f) : n.kind == Sim.NOTE_TECH ? new Color(0.62f, 1f, 0.72f) : n.kind == Sim.NOTE_GRAB ? new Color(1f, 0.84f, 0.55f) : n.kind == Sim.NOTE_DROP ? new Color(0.82f, 0.82f, 0.86f) : new Color(1f, 0.60f, 0.62f);
        }

        // ---- The deadly moment ----
        // The point of his blade is the dot. The ring shows the time that is left. Click the dot to parry, or press the key that takes you away from the blade.
        static readonly Color Good = new Color(0.30f, 0.90f, 0.52f);
        float shown, sinceDoom = 9f; int lane, way, outcome;

        void DrawDeadly(Sim sim, float w, float h, float unit)
        {
            bool now = sim.doomer != null; if (now) { lane = sim.doomer.lane; way = sim.slipWay; outcome = sim.fate; sinceDoom = 0f; } else { sinceDoom += Time.unscaledDeltaTime; }
            shown = Mathf.MoveTowards(shown, now ? 1f : 0f, Time.unscaledDeltaTime / 0.12f); if (shown > 0f) { Edges(w, h, 0.72f * shown, new Color(0.03f, 0.01f, 0.07f)); } if (sinceDoom > 0.9f) { return; }
            if (now && (sim.fate == Sim.UNDECIDED || sim.fate == Sim.PARRIES))
            {
                float left = Mathf.Clamp01(1f - sim.doomAge / Mathf.Max(0.05f, sim.doomFor)), reach = sim.dotReach, dx = sim.tipX - sim.dotX, dy = sim.tipY - sim.dotY; bool on = dx * dx + dy * dy <= reach * reach, dead = sim.fumbled;
                Color hot = dead ? new Color(0.45f, 0.43f, 0.50f, 0.6f) : new Color(1f, 0.16f + 0.10f * Mathf.Sin(Time.unscaledTime * 22f), 0.14f, 0.92f), ring = Color.Lerp(new Color(1f, 0.20f, 0.15f), Color.white, left); ring.a = dead ? 0.25f : 0.95f;
                for (int i = 0; i < 40; i++) { float a = i * Mathf.PI / 20f, r = reach + 0.02f + 0.34f * left; Spot(w, h, sim.tipX + Mathf.Cos(a) * r, sim.tipY + Mathf.Sin(a) * r, 5f * unit, ring); }
                Spot(w, h, sim.tipX, sim.tipY, reach * h * 0.86f, hot); Spot(w, h, sim.tipX, sim.tipY, reach * h * 0.30f, dead ? hot : Color.white); if (!dead) { Cross(w * 0.5f + sim.dotX * h * 0.5f, h * 0.5f - sim.dotY * h * 0.5f, unit, on ? Gold : Color.white); }
            }
            float fade = now ? shown : Mathf.Clamp01((0.9f - sinceDoom) * 4f), size = 50f * unit, x = w * 0.5f, y = h * 0.80f; int right = Sim.WayOut(lane); bool taught = sim.training == Sim.FINISHES, over = outcome != Sim.UNDECIDED || !now;
            for (int i = 0; i < 4; i++)
            {
                float kx = x + (i == 2 ? -size * 1.12f : i == 3 ? size * 1.12f : 0f), ky = y + (i == 0 ? -size * 1.12f : 0f); Color c = Dark; bool told = over && outcome != Sim.PARRIES; if (i == right && (told || (taught && !over))) { c = told ? Good : Gold; } else if (told && i == way) { c = Scarlet; } c.a = (c.r > 0.2f ? 0.95f : 0.7f) * fade;
                Box(kx - size * 0.5f, ky - size * 0.5f, size, size, c); Title(kx, ky, unit, Prompts.Ways[i], 28f, Color.white, fade);
            }
        }

        // He is on his back, and close enough
        void DrawPrompt(Sim him, float w, float h, float unit)
        {
            V heart = him.bones[Sim.B_TORSO].b; Vector3 p = me.camera.WorldToViewportPoint(new Vector3(heart.x, heart.y + 0.75f, heart.z)); if (p.z < 0f) { return; }
            float beat = 1f + 0.10f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 9f)), size = 46f * unit * beat, x = p.x * w, y = (1f - p.y) * h; float wide = size + Mathf.Max(0, Prompts.Finish.Length - 1) * 13f * unit; Box(x - wide * 0.5f - 3f * unit, y - size * 0.5f - 3f * unit, wide + 6f * unit, size + 6f * unit, Dark); Box(x - wide * 0.5f, y - size * 0.5f, wide, size, Scarlet); Title(x, y, unit, Prompts.Finish, 28f, Color.white, 1f);
        }

        // The crosshair you move onto the dot
        static void Cross(float x, float y, float unit, Color c)
        {
            var under = new Color(0.05f, 0.03f, 0.10f, 0.7f);
            for (int pass = 0; pass < 2; pass++) for (int i = 0; i < 4; i++)
            {
                bool flat = i < 2; float sign = i % 2 == 0 ? 1f : -1f, far = 15f * unit, more = pass == 0 ? 2f * unit : 0f, bw = (flat ? 14f : 3.5f) * unit + more * 2f, bh = (flat ? 3.5f : 14f) * unit + more * 2f; Box(x + (flat ? sign * far : 0f) - bw * 0.5f, y + (flat ? 0f : sign * far) - bh * 0.5f, bw, bh, pass == 0 ? under : c);
            }
        }

        // While the blade is in him: how long you have to press the next cut. And how far the combo has got.
        void DrawRhythm(Sim sim, float w, float h, float bar, float unit)
        {
            float left = sim.state == Sim.CUT && sim.touched && !sim.dropped && sim.link == 0 && Sim.IsChain(sim.cut) ? 1f - sim.touchAge / Mathf.Max(0.02f, sim.combo_window) : 0f; if (left > 0f) { Box(w * 0.5f - bar * 0.5f * left, h - 55f * unit, bar * left, 7f * unit, Gold); }
            if (sim.chain > 0 && sim.state == Sim.CUT) { Title(w * 0.5f, h - 86f * unit, unit, sim.chain.ToString(), 30f + 5f * Mathf.Min(6, sim.chain), sim.dropped ? new Color(0.6f, 0.6f, 0.66f) : sim.link > 0 ? Gold : Color.white, 1f, true); }
        }

        // The dot, with four marks that close in on it as the bow is drawn or the spear pulled back. They meet, and turn gold, in the sweet spot, or when he is ready to throw.
        void DrawBow(Sim sim, float w, float h, float unit)
        {
            marked += Time.unscaledDeltaTime; readied += Time.unscaledDeltaTime; float cx = w * 0.5f, cy = h * 0.5f;
            if (marked < 0.22f) { float k = 1f - marked / 0.22f, far = (markedGold ? 26f : 18f) * unit * (1.25f - 0.25f * k), size = (markedGold ? 7f : 5f) * unit * (0.5f + 0.5f * k); Color c = markedGold ? Gold : Color.white; for (int i = 0; i < 4; i++) { for (int j = 0; j < 3; j++) { float at = far * (0.62f + 0.19f * j) / h * 2f; Spot(w, h, i < 2 ? at : -at, i % 2 == 0 ? at : -at, size, c); } } }
            if (sim.aimIn < 0.35f) { return; }
            bool spear = sim.weapon == Sim.SPEAR; float drawn = spear ? Mathf.Clamp01(sim.cockT / Mathf.Max(0.05f, sim.throw_windup)) : sim.Drawn(); bool sweet = spear ? drawn >= 1f : sim.Sweet(); Color ink = sweet ? Gold : sim.bowOnEnemy ? new Color(1f, 0.45f, 0.42f) : Color.white; ink.a = Mathf.Clamp01(sim.aimIn * 1.5f - 0.5f);
            Spot(w, h, 0f, 0f, (sweet ? 13f : 8f) * unit, ink); if (!sim.pulling && !spear) { ink.a *= 0.55f; }
            float gap = Mathf.Lerp(44f, 9f, drawn) * unit, long_ = Mathf.Lerp(9f, 15f, drawn) * unit, thin = (sweet ? 4.5f : 3f) * unit; var under = new Color(0.08f, 0.05f, 0.14f, 0.6f * ink.a);
            for (int i = 0; i < 4; i++)
            {
                bool flat = i < 2; float sign = i % 2 == 0 ? 1f : -1f, x = flat ? cx + sign * (gap + long_ * 0.5f) : cx, y = flat ? cy : cy + sign * (gap + long_ * 0.5f), bw = flat ? long_ : thin, bh = flat ? thin : long_;
                Box(x - bw * 0.5f - 1.5f * unit, y - bh * 0.5f - 1.5f * unit, bw + 3f * unit, bh + 3f * unit, under); Box(x - bw * 0.5f, y - bh * 0.5f, bw, bh, ink);
            }
            if (readied < 0.20f) { float k = readied / 0.20f; Color c = Gold; c.a = 1f - k; for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12f, r = Mathf.Lerp(20f, 58f, k) * unit / h * 2f; Spot(w, h, Mathf.Cos(a) * r, Mathf.Sin(a) * r, 4.5f * unit, c); } }
        }

        static readonly string[] WeaponNames = { "Sword", "Bow", "Spear" };

        void DrawWeapons(Sim sim, float w, float h, float unit)
        {
            for (int i = 0; i < WeaponNames.Length; i++)
            {
                float x = w - (WeaponNames.Length - i) * 108f * unit - 8f * unit, y = h - 48f * unit; bool open = sim.weapon == i + 1; Box(x, y, 102f * unit, 32f * unit, new Color(0.08f, 0.07f, 0.16f, open ? 0.85f : 0.45f)); if (i + 1 == Sim.SPEAR && sim.spearAway > 0f) { float back = 1f - sim.spearAway / Mathf.Max(0.05f, sim.spear_back); Box(x, y, 102f * unit * back, 32f * unit, new Color(0.45f, 0.85f, 1f, 0.45f)); } if (open) { Box(x, y + 29f * unit, 102f * unit, 3f * unit, Gold); } Label(x + 12f * unit, y + 5f * unit, Prompts.Slot(i) + WeaponNames[i]);
            }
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

        static Texture2D MakeRing()
        {
            const int Size = 256; var picture = new Texture2D(Size, Size, TextureFormat.RGBA32, true); var all = new Color[Size * Size]; float middle = (Size - 1) * 0.5f;
            for (int y = 0; y < Size; y++) { for (int x = 0; x < Size; x++) { float r = new Vector2(x - middle, y - middle).magnitude; all[y * Size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(middle - 0.5f - r) * Mathf.Clamp01(r - middle * 0.88f)); } } picture.SetPixels(all); picture.Apply(); return picture;
        }

        static Texture2D MakeDisc()
        {
            const int Size = 256; var picture = new Texture2D(Size, Size, TextureFormat.RGBA32, true); var all = new Color[Size * Size]; float middle = (Size - 1) * 0.5f;
            for (int y = 0; y < Size; y++) { for (int x = 0; x < Size; x++) { float r = new Vector2(x - middle, y - middle).magnitude, light = 0.72f + 0.28f * y / Size; all[y * Size + x] = new Color(light, light, light, Mathf.Clamp01(middle - 0.5f - r)); } } picture.SetPixels(all); picture.Apply(); return picture;
        }

        // ---- Inside the spirit tree ----
        static Texture2D ringPicture, discPicture; static readonly Color[] DotInk = { new Color(0.20f, 0.72f, 0.80f), new Color(0.62f, 0.42f, 0.95f), new Color(0.95f, 0.45f, 0.62f), new Color(0.98f, 0.66f, 0.25f), new Color(0.36f, 0.78f, 0.46f) };
        static readonly string[] Grades = { "Missed", "Okay", "Good", "Perfect" }; readonly Vector2[] tail = new Vector2[10]; int tailAt;

        static void Round(Texture2D picture, float x, float y, float r, Color c) { GUI.color = c; GUI.DrawTexture(new Rect(x - r, y - r, r * 2f, r * 2f), picture); GUI.color = Color.white; }

        // Dots with numbers. The ring round each one closes on it, and that is when to click
        void DrawDots(Sim sim, float w, float h, float unit)
        {
            if (ringPicture == null) { ringPicture = MakeRing(); discPicture = MakeDisc(); } float half = h * 0.5f, r = sim.dive_size * half * 0.92f, t = sim.diveT; Vector2 At(int i) => new Vector2(w * 0.5f + sim.dots[i].x * half, half - sim.dots[i].y * half); float There(int i) => Mathf.Clamp01((t - sim.dots[i].when + sim.dive_ring + 0.30f) / 0.18f);
            // Little steps from each dot to the next
            for (int i = sim.dotNext; i + 1 < sim.dotCount; i++) { Vector2 a = At(i), b = At(i + 1); float l = (b - a).magnitude, there = There(i + 1) * 0.55f; int steps = Mathf.Max(1, (int)(l / (22f * unit))); for (int k = 0; k <= steps; k++) { float u = k / (float)steps; if (u * l < r * 1.25f || (1f - u) * l < r * 1.25f) { continue; } Vector2 p = Vector2.Lerp(a, b, u); Round(discPicture, p.x, p.y, 3.2f * unit, new Color(1f, 1f, 1f, there)); } }
            for (int i = sim.dotCount - 1; i >= 0; i--)
            {
                Dot d = sim.dots[i]; Vector2 p = At(i); Color ink = DotInk[i % DotInk.Length];
                if (d.done)
                {
                    float age = t - d.doneT; if (age > 0.55f) { continue; } float gone = Mathf.Clamp01(age / 0.22f), fade = 1f - gone; bool hit = d.grade > Sim.NOTHIT; Color said = d.grade == Sim.PERFECT ? Gold : hit ? Color.white : new Color(1f, 0.55f, 0.55f);
                    if (hit) { Round(discPicture, p.x, p.y, r * (1f + 0.35f * gone), new Color(1f, 1f, 1f, 0.75f * fade)); Round(ringPicture, p.x, p.y, r * (1.1f + 1.1f * gone), new Color(said.r, said.g, said.b, fade)); } else { ink.a = 0.45f * fade; Round(discPicture, p.x, p.y, r * (1f - 0.25f * gone), ink); }
                    Title(p.x, p.y - r * (1.45f + 0.5f * gone), unit, Grades[d.grade], d.grade == Sim.PERFECT ? 30f : 24f, said, Mathf.Clamp01((0.55f - age) * 5f), true); continue;
                }
                float there = There(i); if (there <= 0f) { continue; } float left = Mathf.Clamp01((d.when - t) / sim.dive_ring); bool next = i == sim.dotNext; float strong = there * (next ? 1f : 0.80f);
                Round(discPicture, p.x, p.y, r * 1.10f, new Color(1f, 1f, 1f, 0.95f * strong)); Round(discPicture, p.x, p.y, r * 0.97f, new Color(0.07f, 0.06f, 0.18f, strong)); ink.a = strong; Round(discPicture, p.x, p.y, r * 0.86f, ink); Title(p.x, p.y, unit, (i + 1).ToString(), 34f * (sim.dive_size / 0.13f), Color.white, strong, true);
                Color close = Color.Lerp(Color.white, Gold, 1f - left); close.a = strong; Round(ringPicture, p.x, p.y, r * (1.12f + 2.1f * left), close);
            }
            // Where she points, with a short tail
            var me_ = new Vector2(w * 0.5f + sim.diveX * half, half - sim.diveY * half); if (Event.current.type == EventType.Repaint) { tailAt = (tailAt + 1) % tail.Length; tail[tailAt] = me_; if (t < 0.05f) { for (int i = 0; i < tail.Length; i++) { tail[i] = me_; } } }
            for (int i = tail.Length - 1; i >= 0; i--) { Vector2 p = tail[(tailAt - i + tail.Length * 2) % tail.Length]; float k = 1f - i / (float)tail.Length; Round(discPicture, p.x, p.y, 9f * unit * k, new Color(1f, 0.90f, 0.45f, 0.30f * k)); } Round(discPicture, me_.x, me_.y, 14f * unit, new Color(0.07f, 0.06f, 0.18f, 0.85f)); Round(discPicture, me_.x, me_.y, 11f * unit, Gold); Round(discPicture, me_.x, me_.y, 5f * unit, Color.white);
            if (dives < 4 || help) { Title(w * 0.5f, h * 0.10f, unit, "Click each dot as its ring closes", 24f, Color.white, 0.95f, true); } Title(w * 0.5f, h * 0.93f, unit, "+" + Mathf.RoundToInt(sim.diveMana) + " mana", 28f, new Color(0.62f, 0.92f, 1f), sim.diveMana > 0f ? 1f : 0.4f, true); if (!diving) { diving = true; dives++; }
        }

        int dives; bool diving;

        // Short of mana, she sees where the nearest way into the tree is
        void DrawGate(Sim sim, float w, float h, float unit)
        {
            diving = false; if (!sim.Magic() || !sim.Thirsty() || sim.Inside() || sim.mageOut || sim.downT > 0f) { return; } int gate = sim.NearestPortal(out float _); float need = Mathf.Clamp01(1.25f - 1.2f * sim.mana / Mathf.Max(1f, sim.mana_max * sim.dive_below)); if (gate < 0) { if (sim.mana < 30f) { Title(w * 0.5f, h - 186f * unit, unit, "No portal is open. Somebody is in the tree", 18f, new Color(0.75f, 0.92f, 1f), 0.8f, true); } return; }
            V v = sim.tree.At(gate); Vector3 p = me.camera.WorldToViewportPoint(new Vector3(v.x, v.y, v.z)); Color c = new Color(0.55f, 0.92f, 1f, 0.35f + 0.65f * need); if (p.z > 0f && p.x > 0.03f && p.x < 0.97f && p.y > 0.04f && p.y < 0.96f) { Title(p.x * w, (1f - p.y) * h - 40f * unit, unit, "Mana", 20f, c, c.a, true); return; }
            float x = (p.x - 0.5f) * 2f, y = (p.y - 0.5f) * 2f; if (p.z < 0f) { x = -x; y = -1f; } float far = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y), 0.01f), sx = x / far * 0.90f, sy = y / far * 0.84f; Spot(w, h, sx * w / h, sy, 22f * unit, c); Title(w * 0.5f + sx * w * 0.5f, h * 0.5f - sy * h * 0.5f - 26f * unit, unit, "Mana", 18f, c, c.a, true);
        }

        static Texture2D MakeDot()
        {
            var picture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++) { for (int x = 0; x < 32; x++) { picture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(15.5f - new Vector2(x - 15.5f, y - 15.5f).magnitude))); } }
            picture.Apply();
            return picture;
        }

        static void Box(float x, float y, float w, float h, Color c) { GUI.color = c; GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture); GUI.color = Color.white; }

        void Label(float x, float y, string words, float wide = 0f)
        {
            var area = new Rect(x + 1f, y + 1f, me.Split && wide > 0f ? wide : 2400f, me.Split && wide > 0f ? 400f : 60f);
            GUI.color = new Color(0f, 0f, 0f, 0.7f); GUI.Label(area, words, text);
            area.x -= 1f; area.y -= 1f;
            GUI.color = Color.white; GUI.Label(area, words, text);
        }
    }
}
