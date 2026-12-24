using System;
using System.IO;
using SwordAndSpirit.Core;
using UnityEngine;

namespace SwordAndSpirit.Game
{
    /// <summary>The swordsman's key poses, kept in step with StreamingAssets/moves.txt in both directions.</summary>
    class MoveFile
    {
        public readonly MoveBook Book = MoveBook.Standard();
        public string Note { get; private set; } = "";

        readonly string path = Path.Combine(Application.streamingAssetsPath, "moves.txt");
        DateTime loaded; float untilCheck;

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
                if (!File.Exists(path)) { Note = "moves.txt not found, using the built-in moves"; return; }
                DateTime saved = File.GetLastWriteTimeUtc(path);
                if (saved == loaded) { return; }
                string unread = Book.Read(File.ReadAllText(path));
                loaded = saved;
                Note = unread.Length > 0 ? "moves.txt: could not read " + unread : "";
            }
            catch (IOException) { } // still being saved; try again in a moment
        }

        public bool Save()
        {
            try { File.WriteAllText(path, Book.Write()); loaded = File.GetLastWriteTimeUtc(path); Note = ""; return true; }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Note = "Could not save moves.txt: " + e.Message; return false; }
        }
    }
}
