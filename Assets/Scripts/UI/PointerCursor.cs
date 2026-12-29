using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Undercooked
{
    /// <summary>
    /// Shows the browser's hand cursor (CSS cursor: pointer) while the mouse is over a
    /// clickable area (emojigrid, SAM and, through HandCursor, the questionnaire). Only has an
    /// effect in the WebGL build; in the Editor and in desktop builds it does nothing.
    /// </summary>
    public static class PointerCursor
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void LetsCook_SetPointerCursor(int pointer);
#endif

        // Who is asking for the hand cursor right now (more than one area can be active).
        // Keyed by the object itself: Object.GetInstanceID() is an error in Unity 6.
        private static readonly HashSet<Object> Owners = new HashSet<Object>();
        private static bool _pointerShown;

        /// <summary>True while the hand cursor is being asked for (also in the Editor, where it is not drawn).</summary>
        public static bool IsPointerShown => _pointerShown;

        public static void SetHover(Object owner, bool hovering)
        {
            bool changed = hovering ? Owners.Add(owner) : Owners.Remove(owner);
            if (changed)
            {
                Apply(Owners.Count > 0);
            }
        }

        private static void Apply(bool pointer)
        {
            if (pointer == _pointerShown)
            {
                return;
            }

            _pointerShown = pointer;
#if UNITY_WEBGL && !UNITY_EDITOR
            LetsCook_SetPointerCursor(pointer ? 1 : 0);
#endif
        }
    }
}
