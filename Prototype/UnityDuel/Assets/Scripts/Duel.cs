// Unity side of the test: reads the controls, runs the rules, draws what they say.
// Press Play in any scene. Everything is built from code, so there is no scene to set up.
using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SwordFeel
{
public class Duel : MonoBehaviour
{
    const float DegreesPerMouseCount = 0.07f;
    const int Rate = 44100;

    readonly Sim sim = new Sim();
    Camera cam;
    Material[] paint;
    Transform[,] pieces;            // [bone, shape]
    AudioSource voice;
    AudioClip[,] sounds;            // [kind, variation]
    string feelPath, feelNote = "";
    DateTime feelTime;
    float nextFeelCheck, smoothDt = 0.016f;
    GUIStyle text;
    Texture2D dot;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { new GameObject("Sword Feel Test").AddComponent<Duel>(); }

    void Awake()
    {
        // Keep the delay between button and screen as short as Unity allows.
        QualitySettings.vSyncCount = 1;
        QualitySettings.maxQueuedFrames = 1;
        QualitySettings.shadowDistance = 45f;
        AudioConfiguration audioSetup = AudioSettings.GetConfiguration();
        audioSetup.dspBufferSize = 256;
        AudioSettings.Reset(audioSetup);

        feelPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "feel.txt"));
        LoadFeel();
        sim.Start();
        BuildWorld();
        BuildSounds();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        // If the scripts change while playing, Unity wipes this object's memory. Start over instead of breaking.
        if (pieces == null) { Destroy(gameObject); Boot(); return; }
        if (Time.unscaledTime >= nextFeelCheck) { nextFeelCheck = Time.unscaledTime + 0.25f; LoadFeel(); }
        smoothDt = Mathf.Lerp(smoothDt, Time.unscaledDeltaTime, 0.05f);
        sim.Frame(ReadControls(Time.unscaledDeltaTime), Time.unscaledDeltaTime);
        PlaySounds(sim.TakeEvents());
        DrawFigure();
        cam.transform.SetPositionAndRotation(new Vector3(sim.eyeX, sim.eyeY, sim.eyeZ), Quaternion.Euler(sim.camPitch, sim.camYaw, sim.eyeRoll));
        cam.fieldOfView = sim.fov;
    }

    // ---- Controls ----
    Controls ReadControls(float dt)
    {
        Controls c = new Controls();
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
            if (k.escapeKey.wasPressedThisFrame) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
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
            else if (m.leftButton.wasPressedThisFrame) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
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

    // ---- Drawing ----
    void BuildWorld()
    {
        foreach (Camera other in FindObjectsByType<Camera>()) { other.gameObject.SetActive(false); }
        foreach (Light other in FindObjectsByType<Light>()) { other.gameObject.SetActive(false); }

        cam = new GameObject("Camera").AddComponent<Camera>();
        cam.transform.SetParent(transform, false);
        cam.gameObject.AddComponent<AudioListener>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.80f, 0.59f, 0.47f);
        cam.nearClipPlane = 0.05f; cam.farClipPlane = 120f;

        Light sun = new GameObject("Sun").AddComponent<Light>();
        sun.transform.SetParent(transform, false);
        sun.type = LightType.Directional; sun.intensity = 1.15f; sun.color = new Color(1f, 0.93f, 0.82f);
        sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.75f;
        sun.transform.rotation = Quaternion.LookRotation(new Vector3(0.4f, -0.8f, 0.45f));
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.50f, 0.44f, 0.46f);

        // Copying a primitive's own material works in every Unity render pipeline.
        GameObject sample = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Material plain = sample.GetComponent<Renderer>().sharedMaterial;
        paint = new Material[Sim.COLOURS];
        for (int i = 0; i < Sim.COLOURS; i++)
        {
            paint[i] = new Material(plain);
            paint[i].color = new Color(Sim.Colour(i, 0), Sim.Colour(i, 1), Sim.Colour(i, 2));
            if (paint[i].HasProperty("_Glossiness")) { paint[i].SetFloat("_Glossiness", 0.05f); }
            if (paint[i].HasProperty("_Smoothness")) { paint[i].SetFloat("_Smoothness", 0.05f); }
        }
        Destroy(sample);

        Transform stones = new GameObject("Arena").transform;
        stones.SetParent(transform, false);
        for (int i = 0; i < sim.arenaCount; i++)
        {
            Transform p = MakePiece(sim.arena[i].shape, stones);
            Place(p, sim.arena[i]);
        }
        Transform figure = new GameObject("Figure and sandbag").transform;
        figure.SetParent(transform, false);
        pieces = new Transform[Sim.MAX_BONES, 3];
        for (int i = 0; i < Sim.MAX_BONES; i++)
        {
            for (int s = 0; s < 3; s++) { pieces[i, s] = MakePiece(s, figure); pieces[i, s].gameObject.SetActive(false); }
        }
    }

    static Transform MakePiece(int shape, Transform parent)
    {
        PrimitiveType type = shape == 0 ? PrimitiveType.Cube : shape == 1 ? PrimitiveType.Cylinder : PrimitiveType.Sphere;
        GameObject o = GameObject.CreatePrimitive(type);
        Destroy(o.GetComponent<Collider>());
        o.transform.SetParent(parent, false);
        return o.transform;
    }

    void DrawFigure()
    {
        for (int i = 0; i < Sim.MAX_BONES; i++)
        {
            for (int s = 0; s < 3; s++)
            {
                bool on = i < sim.boneCount && sim.bones[i].shape == s;
                if (pieces[i, s].gameObject.activeSelf != on) { pieces[i, s].gameObject.SetActive(on); }
                if (on) { Place(pieces[i, s], sim.bones[i]); }
            }
        }
    }

    void Place(Transform p, Bone b)
    {
        Vector3 from = new Vector3(b.a.x, b.a.y, b.a.z), to = new Vector3(b.b.x, b.b.y, b.b.z), up = new Vector3(b.up.x, b.up.y, b.up.z);
        Vector3 along = to - from; float length = along.magnitude;
        if (length < 0.0001f) { along = Vector3.up; }
        Quaternion turn = Quaternion.LookRotation(along, up);
        Vector3 size = new Vector3(b.w, b.h, length);
        if (b.shape == 1) { turn *= Quaternion.Euler(90f, 0f, 0f); size = new Vector3(b.w, length * 0.5f, b.h); } // Unity's cylinder is 2 tall
        p.SetPositionAndRotation((from + to) * 0.5f, turn);
        p.localScale = size;
        Renderer r = p.GetComponent<Renderer>();
        if (r.sharedMaterial != paint[b.colour])
        {
            r.sharedMaterial = paint[b.colour];
            r.shadowCastingMode = b.colour == Sim.C_TRAIL ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
        }
    }

    // ---- Sound ----
    void BuildSounds()
    {
        voice = cam.gameObject.AddComponent<AudioSource>();
        voice.spatialBlend = 0f; voice.playOnAwake = false;
        sounds = new AudioClip[9, 3];
        for (int kind = 0; kind < 9; kind++)
        {
            for (int v = 0; v < 3; v++)
            {
                int n = (int)(Sim.SoundLength(kind) * Rate);
                float[] data = new float[n]; float low = 0f; uint seed = (uint)(kind * 31 + v * 977 + 1);
                for (int i = 0; i < n; i++)
                {
                    seed = unchecked(seed * 1103515245u + 12345u);
                    float noise = ((seed >> 16) & 0x7fff) / 16383.5f - 1f;
                    low += (noise - low) * 0.12f;
                    data[i] = Mathf.Clamp(Sim.SoundSample(kind, i / (float)Rate, noise, low), -1f, 1f);
                }
                sounds[kind, v] = AudioClip.Create("sound " + kind + v, n, 1, Rate, false);
                sounds[kind, v].SetData(data, 0);
            }
        }
        LoadSwing();
    }

    // sounds/swing.wav replaces the generated swing. Tiny pitch changes stop repeats sounding robotic; the overhead is deeper.
    void LoadSwing()
    {
        string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "sounds", "swing.wav"));
        float[] wave = File.Exists(path) ? ReadWav(File.ReadAllBytes(path)) : null;
        if (wave == null) { return; }
        float[] pitches = { 0.97f, 1f, 1.03f };
        for (int kind = 0; kind < 2; kind++)
        {
            for (int v = 0; v < 3; v++)
            {
                float pitch = pitches[v] * (kind == 1 ? 0.83f : 1f);
                float[] data = new float[(int)((wave.Length - 1) / pitch)];
                for (int i = 0; i < data.Length; i++)
                {
                    float at = i * pitch; int k = (int)at;
                    data[i] = Mathf.Lerp(wave[k], wave[Mathf.Min(k + 1, wave.Length - 1)], at - k);
                }
                sounds[kind, v] = AudioClip.Create("swing " + kind + v, data.Length, 1, Rate, false);
                sounds[kind, v].SetData(data, 0);
            }
        }
    }

    // Reads a 16-bit WAV as mono at our sample rate, or returns null.
    static float[] ReadWav(byte[] b)
    {
        int channels = 0, rate = 0, bits = 0, format = 0;
        for (int at = 12; at + 8 <= b.Length;)
        {
            string id = System.Text.Encoding.ASCII.GetString(b, at, 4); int size = BitConverter.ToInt32(b, at + 4), body = at + 8;
            if (size < 0) { return null; }
            if (id == "fmt " && body + 16 <= b.Length)
            {
                format = BitConverter.ToUInt16(b, body); channels = BitConverter.ToUInt16(b, body + 2); rate = BitConverter.ToInt32(b, body + 4); bits = BitConverter.ToUInt16(b, body + 14);
            }
            if (id == "data")
            {
                if ((format != 1 && format != 65534) || bits != 16 || channels < 1 || rate < 1) { return null; }
                int frames = Math.Min(size, b.Length - body) / (2 * channels);
                if (frames < 2) { return null; }
                float[] result = new float[(int)((long)frames * Rate / rate)];
                for (int i = 0; i < result.Length; i++)
                {
                    int f = (int)((long)i * rate / Rate); float sum = 0f;
                    for (int c = 0; c < channels; c++) { sum += BitConverter.ToInt16(b, body + (f * channels + c) * 2) / 32768f; }
                    result[i] = sum / channels;
                }
                return result;
            }
            at = body + size + (size & 1);
        }
        return null;
    }

    void PlaySounds(int e)
    {
        if ((e & Sim.EV_SWING) != 0) { Play(0); }
        if ((e & Sim.EV_HEAVY) != 0) { Play(1); }
        if ((e & Sim.EV_HIT) != 0) { Play(2); }
        if ((e & Sim.EV_BIGHIT) != 0) { Play(3); }
        if ((e & Sim.EV_PARRY) != 0) { Play(4); }
        if ((e & Sim.EV_BLOCK) != 0) { Play(5); }
        if ((e & Sim.EV_DASH) != 0) { Play(6); }
        if ((e & (Sim.EV_JUMP | Sim.EV_LAND)) != 0) { Play(7); }
        if ((e & (Sim.EV_HURT | Sim.EV_BREAK)) != 0) { Play(8); }
    }

    void Play(int kind) { voice.PlayOneShot(sounds[kind, UnityEngine.Random.Range(0, 3)], kind < 2 ? sim.swing_volume : 0.8f); }

    // ---- Live tuning ----
    void LoadFeel()
    {
        try
        {
            if (!File.Exists(feelPath)) { feelNote = "feel.txt not found, using built-in values"; return; }
            DateTime t = File.GetLastWriteTimeUtc(feelPath);
            if (t == feelTime) { return; }
            string bad = FeelFile.Apply(sim, File.ReadAllText(feelPath));
            feelTime = t;
            feelNote = bad.Length > 0 ? "feel.txt: could not read " + bad : "feel.txt loaded";
        }
        catch (IOException) { } // the editor is still saving it; try again in a moment
    }

    // ---- On-screen text ----
    void OnGUI()
    {
        if (pieces == null) { return; }
        if (text == null) { text = new GUIStyle(GUI.skin.label) { fontSize = 16 }; }
        float w = Screen.width, h = Screen.height;
        if (sim.dotLive) { DrawDot(w, h); }
        Label(16, 12, "UNITY   " + Mathf.RoundToInt(1f / Mathf.Max(0.001f, smoothDt)) + " fps" + (sim.dotLive ? sim.cut_angle > 1.5f ? "   GUARD: hold left click to draw a cut, let go to throw it" + (sim.queued > 0 ? "   (" + sim.queued + " waiting)" : "") : sim.cut_angle > 0.5f ? "   GUARD: aim with the dot, swipe to cut at any angle" : "   aim: dot" : ""));
        Label(16, 34, feelNote);
        if (sim.combo > 1) { Label(w - 150, 12, sim.combo + " hits"); }
        GUI.color = new Color(0f, 0f, 0f, 0.5f); GUI.DrawTexture(new Rect(w * 0.5f - 152, h - 82, 304, 14), Texture2D.whiteTexture);
        GUI.color = sim.blocking ? Color.white : new Color(0.2f, 0.85f, 0.87f);
        GUI.DrawTexture(new Rect(w * 0.5f - 150, h - 80, 300f * Mathf.Clamp01(sim.guard / sim.guard_max), 10), Texture2D.whiteTexture);
        GUI.color = Color.white;
        Label(16, h - 58, "WASD move   Space jump   Shift dash   Left click side cut (" + (sim.dotLive ? sim.cut_angle > 1.5f ? "draw it" : "cuts the way your mouse moves" : "flick or A/D picks the side") + ")   E overhead   Q thrust   Hold right click guard");
        Label(16, h - 34, "Pad: X side   Y overhead   RB thrust   LB block   B dash   A jump      T or D-pad up: sandbag swings back " + (sim.bagFights ? "ON" : "OFF"));
        if (Keyboard.current == null) { Label(w * 0.5f - 260, h * 0.5f, "No keyboard found. Edit > Project Settings > Player > Active Input Handling: Input System"); }
    }

    // The dot every cut aims at. Gold means a side cut would reach the bag from here.
    void DrawDot(float w, float h)
    {
        if (dot == null)
        {
            dot = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    float d = new Vector2(x - 15.5f, y - 15.5f).magnitude;
                    dot.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(15.5f - d)));
                }
            }
            dot.Apply();
        }
        float size = Mathf.Max(7f, h * 0.0095f), edge = Mathf.Max(3f, h * 0.004f);
        Color gold = new Color(1f, 0.82f, 0.25f);
        // Cuts waiting their turn, faintest last
        for (int i = sim.queued - 1; i >= 0; i--)
        {
            Color c = sim.qBag[i] ? gold : Color.white; c.a = i == 0 ? 0.7f : 0.4f;
            Dots(w, h, sim.qX0[i], sim.qY0[i], sim.qX1[i], sim.qY1[i], size * 0.55f, c);
        }
        if (sim.drawing)
        {
            Color c = sim.lineOnBag ? gold : Color.white;
            Dots(w, h, sim.drawX, sim.drawY, sim.dotX, sim.dotY, size * 0.6f, c);
            Spot(w, h, sim.drawX, sim.drawY, size * 0.9f, edge, c);
        }
        bool hot = sim.drawing ? sim.lineOnBag : sim.aimInReach;
        Spot(w, h, sim.dotX, sim.dotY, size * (sim.freeze > 0f ? 1.8f : 1f), edge, hot ? gold : Color.white);
        GUI.color = Color.white;
    }

    // Screen spots run from the middle; 1 = half the screen height.
    void Spot(float w, float h, float x, float y, float size, float edge, Color c)
    {
        float px = w * 0.5f + x * h * 0.5f, py = h * 0.5f - y * h * 0.5f, big = size + edge;
        GUI.color = new Color(0f, 0f, 0f, 0.6f * c.a); GUI.DrawTexture(new Rect(px - big * 0.5f, py - big * 0.5f, big, big), dot);
        GUI.color = c; GUI.DrawTexture(new Rect(px - size * 0.5f, py - size * 0.5f, size, size), dot);
    }

    void Dots(float w, float h, float x0, float y0, float x1, float y1, float size, Color c)
    {
        float length = new Vector2(x1 - x0, y1 - y0).magnitude; int n = Mathf.Min(48, (int)(length / 0.04f));
        for (int i = 0; i <= n; i++)
        {
            float k = n == 0 ? 0f : i / (float)n;
            Spot(w, h, x0 + (x1 - x0) * k, y0 + (y1 - y0) * k, size, size * 0.5f, c);
        }
    }

    void Label(float x, float y, string s)
    {
        GUI.color = new Color(0f, 0f, 0f, 0.7f); GUI.Label(new Rect(x + 1, y + 1, 1400, 26), s, text);
        GUI.color = Color.white; GUI.Label(new Rect(x, y, 1400, 26), s, text);
    }
}
}
