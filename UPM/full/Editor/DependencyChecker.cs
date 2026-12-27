using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;

namespace _TevLib.Editor
{
    internal static class DependencyChecker
    {
        private const string SessionKey = "Tevlib.DependencyChecker.HasChecked";

        [InitializeOnLoadMethod]
        private static void Initialize() => EditorApplication.delayCall += CheckOnce;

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
            var names = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages().Select(p => p.name).ToArray();
            var required = new[] { "com.cysharp.unitask", "com.unity.cinemachine" };
            var missing = required.Where(name => !names.Contains(name)).ToArray();
            if (missing.Length > 0)
                Debug.LogWarning("[Tevlib] Required packages missing: " + string.Join(", ", missing));
            else if (reportSuccess)
                Debug.Log("[Tevlib] Required external packages are installed.");
        }
    }
}
