using System;
using System.IO;
using SwordAndSpirit.Core;
using UnityEngine;

namespace SwordAndSpirit.Game
{
    /// <summary>Keeps the simulation in step with StreamingAssets/feel.txt, so numbers can change while playing.</summary>
    class FeelTuning
    {
        readonly Sim[] sims;
        readonly string path = Path.Combine(Application.streamingAssetsPath, "feel.txt");
        DateTime loaded;
        float untilCheck;

        public string Note { get; private set; } = "";
        public string Text { get; private set; } = "";

        public FeelTuning(params Sim[] sims) { this.sims = sims; }

        public void Tick(float dt)
        {
            untilCheck -= dt;
            if (untilCheck > 0f) { return; }
            untilCheck = 0.25f;
            Reload();
        }

        /// <summary>Changes one number in the file and leaves everything else in it, notes included, as it is.</summary>
        public void Save(string name, string value)
        {
            try
            {
                string text = File.ReadAllText(path); var line = new System.Text.RegularExpressions.Regex("(?m)^(" + name + @"[ \t]*=[ \t]*)[^#\r\n]*?([ \t]*(#.*)?\r?)$");
                text = line.IsMatch(text) ? line.Replace(text, m => m.Groups[1].Value + value + m.Groups[2].Value, 1) : text.TrimEnd() + "\n" + name + " = " + value + "\n";
                File.WriteAllText(path, text); loaded = default; Reload();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Note = "Could not save feel.txt: " + e.Message; }
        }

        public void Reload()
        {
            try
            {
                if (!File.Exists(path)) { Note = "feel.txt not found, using built-in values"; return; }
                DateTime saved = File.GetLastWriteTimeUtc(path);
                if (saved == loaded) { return; }
                string text = File.ReadAllText(path), unknown = ""; foreach (Sim sim in sims) { unknown = FeelFile.Apply(sim, text); }
                loaded = saved; Text = text;
                Note = unknown.Length > 0 ? "feel.txt: could not read " + unknown : "";
            }
            catch (IOException) { } // the text editor is still saving it; try again in a moment
        }
    }
}
