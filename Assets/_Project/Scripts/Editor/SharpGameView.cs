using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace SwordAndSpirit.Editor
{
    /// <summary>
    /// On a Retina screen Unity's Game view can draw at half size and stretch the result, which looks blurry.
    /// This unticks its "Low Resolution Aspect Ratios" whenever the game starts. Unity offers no public way to do it.
    /// </summary>
    [InitializeOnLoad]
    static class SharpGameView
    {
        static SharpGameView() { EditorApplication.delayCall += Sharpen; EditorApplication.playModeStateChanged += _ => Sharpen(); }

        static void Sharpen()
        {
            System.Type view = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"); PropertyInfo low = view?.GetProperty("lowResolutionForAspectRatios", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic); if (low == null || !low.CanWrite) { return; }
            foreach (Object window in Resources.FindObjectsOfTypeAll(view)) { if ((bool)low.GetValue(window)) { low.SetValue(window, false); ((EditorWindow)window).Repaint(); } }
        }
    }
}
