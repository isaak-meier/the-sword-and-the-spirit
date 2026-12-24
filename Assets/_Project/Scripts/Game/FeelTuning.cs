using System;
using System.IO;
using SwordAndSpirit.Core;
using UnityEngine;

namespace SwordAndSpirit.Game
{
    /// <summary>Keeps the simulation in step with StreamingAssets/feel.txt, so numbers can change while playing.</summary>
    class FeelTuning
    {
        readonly Sim sim;
        readonly string path = Path.Combine(Application.streamingAssetsPath, "feel.txt");
        DateTime loaded;
        float untilCheck;

        public string Note { get; private set; } = "";

        public FeelTuning(Sim sim) { this.sim = sim; }

        public void Tick(float dt)
        {
            untilCheck -= dt;
            if (untilCheck > 0f) { return; }
            untilCheck = 0.25f;
            Reload();
        }

        public void Reload()
        {
            try
            {
                if (!File.Exists(path)) { Note = "feel.txt not found, using built-in values"; return; }
                DateTime saved = File.GetLastWriteTimeUtc(path);
                if (saved == loaded) { return; }
                string unknown = FeelFile.Apply(sim, File.ReadAllText(path));
                loaded = saved;
                Note = unknown.Length > 0 ? "feel.txt: could not read " + unknown : "";
            }
            catch (IOException) { } // the text editor is still saving it; try again in a moment
        }
    }
}
