using System.IO;
using UnityEditor;
using UnityEngine;

namespace SwordAndSpirit.Editor
{
    /// <summary>Opens the files you tune the game with, in whatever app you use for text.</summary>
    static class OpenTuning
    {
        const string Menu = "The Sword and The Spirit/";

        [MenuItem(Menu + "Open feel.txt (numbers)")]
        static void Feel() { Open("feel.txt"); }

        [MenuItem(Menu + "Open moves.txt (poses)")]
        static void Moves() { Open("moves.txt"); }

        static void Open(string name) { EditorUtility.OpenWithDefaultApp(Path.Combine(Application.streamingAssetsPath, name)); }
    }
}
