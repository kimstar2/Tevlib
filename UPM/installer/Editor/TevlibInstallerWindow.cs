using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Tevlib.Installer
{
    public sealed class TevlibInstallerWindow : EditorWindow
    {
        private const string ReleaseVersion = "0.1.2";
        private const string BaseUrl = "https://github.com/kimstar2/Tevlib.git?path=/UPM/";
        private const string Revision = "#v" + ReleaseVersion;
        private const string UniTaskUrl = "https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask#bb18bb4a2cf4ecd48514823b6a9b29a1574e9b72";
        private const string InstallerName = "com.tevlib.installer";
        private const string FullName = "com.tevlib.core";
        private const string UniTaskName = "com.cysharp.unitask";

        private sealed class Module
        {
            public readonly string Key;
            public readonly string Label;
            public readonly bool UniTask;
            public readonly string[] Prerequisites;
            public string Name => "com.tevlib." + Key;
            public string Url => BaseUrl + Key + Revision;

            public Module(string key, string label, bool uniTask = false, params string[] prerequisites)
            {
                Key = key;
                Label = label;
                UniTask = uniTask;
                Prerequisites = prerequisites;
            }
        }

        private static readonly Module[] Modules =
        {
            new Module("corelib", "Core Library"),
            new Module("utility", "Utility"),
            new Module("hashdata", "Hash Data"),
            new Module("module", "Module System"),
            new Module("sound", "Sound System", true),
            new Module("service-locator", "Service Locator", true, "sound"),
            new Module("feedback", "Feedback System", false, "sound", "service-locator"),
            new Module("fsm", "FSM", false, "hashdata"),
            new Module("polynavmesh", "Poly NavMesh", true, "corelib"),
            new Module("tileastar", "Tile Astar", true, "corelib", "utility")
        };

        [SerializeField] private bool installFull = true;
        [SerializeField] private bool[] selected = new bool[Modules.Length];
        private Vector2 scroll;
        private static AddAndRemoveRequest request;
        private static string lastStatus = string.Empty;
        private static MessageType lastStatusType = MessageType.Info;

        [MenuItem("Tools/Tevlib/Install Packages")]
        public static void Open() => GetWindow<TevlibInstallerWindow>("Tevlib Installer");

        private void OnEnable()
        {
            minSize = new Vector2(360, 430);
            if (selected == null || selected.Length != Modules.Length)
                selected = new bool[Modules.Length];
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Tevlib " + ReleaseVersion, EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Choose Full or individual modules. Required Git dependencies are added together. Full and modular packages cannot coexist.", MessageType.Info);
            var installed = PackageInfo.GetAllRegisteredPackages().ToDictionary(p => p.name, p => p);
            bool busy = request != null || EditorApplication.isCompiling || EditorApplication.isUpdating;

            using (new EditorGUI.DisabledScope(busy))
            {
                installFull = GUILayout.Toolbar(installFull ? 0 : 1, new[] { "Full", "Modules" }) == 0;
                scroll = EditorGUILayout.BeginScrollView(scroll);
                if (installFull)
                {
                    EditorGUILayout.LabelField("Tevlib Full", installed.ContainsKey(FullName) ? "Installed" : "Not installed");
                    EditorGUILayout.LabelField("All ten modules + required dependencies", EditorStyles.wordWrappedLabel);
                }
                else
                {
                    for (int i = 0; i < Modules.Length; i++)
                    {
                        var module = Modules[i];
                        string label = module.Label + (installed.ContainsKey(module.Name) ? "  (installed)" : string.Empty);
                        selected[i] = EditorGUILayout.ToggleLeft(label, selected[i]);
                    }
                    var plan = BuildModulePlan();
                    if (plan.Count != 0)
                    {
                        EditorGUILayout.Space();
                        EditorGUILayout.LabelField("Including prerequisites", EditorStyles.boldLabel);
                        EditorGUILayout.HelpBox(string.Join(", ", plan.Select(m => m.Label)), MessageType.None);
                    }
                }
                EditorGUILayout.EndScrollView();
                bool anySelected = installFull || selected.Any(value => value);
                using (new EditorGUI.DisabledScope(!anySelected))
                    if (GUILayout.Button(installFull ? "Install Full" : "Install Selected", GUILayout.Height(32)))
                        Install(installed);
            }

            if (busy) EditorGUILayout.HelpBox("Unity Package Manager is working. The editor may reload scripts during installation.", MessageType.Info);
            if (!string.IsNullOrEmpty(lastStatus)) EditorGUILayout.HelpBox(lastStatus, lastStatusType);
        }

        private List<Module> BuildModulePlan()
        {
            var keys = new HashSet<string>();
            void Include(string key)
            {
                if (!keys.Add(key)) return;
                var module = Modules.First(m => m.Key == key);
                foreach (string prerequisite in module.Prerequisites) Include(prerequisite);
            }
            for (int i = 0; i < Modules.Length; ++i)
                if (selected[i]) Include(Modules[i].Key);
            return Modules.Where(m => keys.Contains(m.Key)).ToList();
        }

        private void Install(Dictionary<string, PackageInfo> installed)
        {
            if (request != null) return;
            bool hasFull = installed.ContainsKey(FullName);
            bool hasModules = installed.Keys.Any(name => name.StartsWith("com.tevlib.", StringComparison.Ordinal)
                && name != InstallerName && name != FullName);
            if ((installFull && hasModules) || (!installFull && hasFull))
            {
                SetStatus("Remove the other Tevlib variant in Package Manager before switching. Nothing was changed.", MessageType.Warning);
                return;
            }

            var plan = installFull ? new List<Module>() : BuildModulePlan();
            var targets = installFull
                ? new[] { FullName }
                : plan.Select(m => m.Name).ToArray();
            foreach (string name in targets)
            {
                if (installed.TryGetValue(name, out var existing) && existing.version != ReleaseVersion)
                {
                    SetStatus($"{name} {existing.version} is installed. Remove or update it before installing {ReleaseVersion}. Nothing was changed.", MessageType.Warning);
                    return;
                }
            }

            var urls = new List<string>();
            if ((installFull || plan.Any(m => m.UniTask)) && !installed.ContainsKey(UniTaskName))
                urls.Add(UniTaskUrl);
            if (installFull)
            {
                if (!hasFull) urls.Add(BaseUrl + "full" + Revision);
            }
            else
            {
                foreach (var module in plan)
                    if (!installed.ContainsKey(module.Name)) urls.Add(module.Url);
            }
            if (urls.Count == 0)
            {
                SetStatus("All selected packages are already installed.", MessageType.Info);
                return;
            }

            try
            {
                request = Client.AddAndRemove(urls.ToArray(), Array.Empty<string>());
                SetStatus("Installation requested. Unity will resolve the dependency graph.", MessageType.Info);
                EditorApplication.update -= Poll;
                EditorApplication.update += Poll;
            }
            catch (Exception ex)
            {
                request = null;
                SetStatus("Package installation could not start: " + ex.Message, MessageType.Error);
            }
        }

        private static void Poll()
        {
            if (request == null || !request.IsCompleted) return;
            EditorApplication.update -= Poll;
            if (request.Status == StatusCode.Success)
            {
                SetStatus("Package Manager completed the installation.", MessageType.Info);
                Debug.Log("[Tevlib Installer] Installation completed.");
            }
            else
            {
                string detail = request.Error?.message ?? "Unknown Package Manager error.";
                SetStatus(detail, MessageType.Error);
                Debug.LogError("[Tevlib Installer] " + detail);
            }
            request = null;
        }

        private static void SetStatus(string message, MessageType type)
        {
            lastStatus = message;
            lastStatusType = type;
            foreach (var window in Resources.FindObjectsOfTypeAll<TevlibInstallerWindow>()) window.Repaint();
        }
    }
}
