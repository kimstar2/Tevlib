using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace _TevLib.Editor
{
    internal static class DependencyChecker
    {
        private const string SessionKey = "Tevlib.DependencyChecker.HasChecked";

        [InitializeOnLoadMethod]
        private static void Initialize()
        {
            EditorApplication.delayCall += CheckOnce;
        }

        private static void CheckOnce()
        {
            if (SessionState.GetBool(SessionKey, false)) return;
            SessionState.SetBool(SessionKey, true);
            Check(false);
        }

        [MenuItem("Tools/Tevlib/Check Dependencies")]
        private static void CheckFromMenu() => Check(true);

        private static void Check(bool reportSuccess)
        {
            var names = AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetName().Name).ToArray();
            bool dotween = names.Contains("Tevlib.DOTween");
            bool cinemachine = names.Contains("Tevlib.Cinemachine");

            if (!dotween)
                Debug.LogWarning("[Tevlib] DOTween integration is inactive. Install DOTween, generate its Modules assembly definition, and enable TEVLIB_DOTWEEN (or use a compatible com.demigiant.dotween UPM package). Core features remain available.");
            if (!cinemachine)
                Debug.LogWarning("[Tevlib] Cinemachine integration is inactive. Install Cinemachine 3.x via Package Manager to enable it. Core features remain available.");
            if (reportSuccess && dotween && cinemachine)
                Debug.Log("[Tevlib] Optional integrations are active.");
        }
    }
}
