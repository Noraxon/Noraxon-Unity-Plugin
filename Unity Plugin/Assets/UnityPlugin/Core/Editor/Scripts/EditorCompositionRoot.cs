using UnityEditor;
using UnityEngine;

namespace Noraxon.UnityPlugin.Editor
{
    /// <summary>
    /// Ensures Noraxon SDK editor components are initialized when the Unity Editor starts.
    /// </summary>
    [InitializeOnLoad]
    public static class EditorCompositionRoot
    {
        static EditorCompositionRoot()
        {
            Debug.Log("[Noraxon SDK] EditorCompositionRoot initialized on project load.");
            // Future: Register custom editor windows, draw gizmos, setup scriptable builders, etc.
        }
    }
}