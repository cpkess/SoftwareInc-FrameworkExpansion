using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.IO;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace FrameworkExpansionNative
{
    public sealed class ExpansionMeta : ModMeta
    {
        public static bool GiveMeFreedom = true;
        public override string Name { get { return "Framework Expansion"; } }
        public override void ConstructOptionsScreen(RectTransform parent, bool inGame) { }

        // Official mod dependency mechanism: keep Harmony private to this mod folder.
        private static ResolveEventHandler dependencyResolver;
        public override void Initialize(ModController.DLLMod parentMod)
        {
            if (dependencyResolver != null) AppDomain.CurrentDomain.AssemblyResolve -= dependencyResolver;
            string path = Path.Combine(parentMod.FolderPath(), "lib/0Harmony.dll");
            dependencyResolver = (sender, args) =>
            {
                var requested = new AssemblyName(args.Name);
                if (!string.Equals(requested.Name, "0Harmony", StringComparison.OrdinalIgnoreCase) || !File.Exists(path))
                    return null;
                var actual = AssemblyName.GetAssemblyName(path);
                if (actual.Version != requested.Version) return null;
                return Assembly.LoadFrom(path);
            };
            AppDomain.CurrentDomain.AssemblyResolve += dependencyResolver;
            base.Initialize(parentMod);
        }
    }

    public sealed class ExpansionBehaviour : ModBehaviour
    {
        public override void OnActivate() { Integration.Activate(); }
        public override void OnDeactivate() { Integration.Deactivate(); }
    }

    // This implementation is deliberately restricted to the inspected Windows 2.0.8 assembly.
    internal static class Integration
    {
        internal const string PatchId = "cpkess.softwareinc.frameworkexpansion.native";
        internal const string Marker = "[Framework Expansion] ";
        private const string Baseline = "6636b8ef-8608-4adf-b8c3-3135bf735494";
        private static Harmony harmony;
        internal static bool Active;
        internal static MethodInfo ActualTechs;
        internal static FieldInfo DevTeams;
        internal static FieldInfo DevTime;
        private static UpdateWindow window;
        private static SoftwareFramework framework;
        private static Text heading;
        private static ScrollRect featureScroll;
        private static ProductWindow releaseOwner;
        private static Button releaseFallback;
        private static readonly Dictionary<uint, Toggle> Rows = new Dictionary<uint, Toggle>();
        private static readonly HashSet<uint> Selected = new HashSet<uint>();

        internal static void Activate()
        {
            if (Active) return;
            var version = typeof(SoftwareFramework).Assembly.ManifestModule.ModuleVersionId.ToString();
            if (!string.Equals(version, Baseline, StringComparison.OrdinalIgnoreCase))
            {
                Debug.LogWarning(Marker + "Unknown game assembly " + version + "; vanilla UI left untouched.");
                return;
            }
            try
            {
                ActualTechs = AccessTools.Method(typeof(UpdateWindow), "GetActualTechs", Type.EmptyTypes);
                DevTeams = AccessTools.Field(typeof(UpdateWindow), "_devTeams");
                DevTime = AccessTools.Field(typeof(SoftwareWorkItem), "DevTime");
                if (ActualTechs == null || ActualTechs.ReturnType != typeof(Dictionary<string, TechLevel>)
                    || DevTeams == null || DevTeams.FieldType != typeof(HashSet<string>)
                    || DevTime == null || DevTime.FieldType != typeof(float))
                    throw new MissingMemberException("Native update API mismatch");
                harmony = new Harmony(PatchId);
                Patch(typeof(ProductWindow), "DoButtonCheck", Type.EmptyTypes, typeof(ReleaseListPatch));
                Patch(typeof(UpdateWindow), "Show", new[] { typeof(SoftwareFramework) }, typeof(FrameworkShowPatch));
                Patch(typeof(UpdateWindow), "Show", new[] { typeof(SoftwareProduct) }, typeof(ProductShowPatch));
                Patch(typeof(UpdateWindow), "RefreshData", Type.EmptyTypes, typeof(RefreshPatch));
                Patch(typeof(UpdateWindow), "LaunchUpdate", Type.EmptyTypes, typeof(LaunchPatch));
                Patch(typeof(SoftwareUpdate), "ActualFinish", Type.EmptyTypes, typeof(FinishPatch));
                Active = true;
                Debug.Log(Marker + "Native update integration active for " + version);
            }
            catch (Exception e)
            {
                Debug.LogError(Marker + "Activation failed; disabling integration. " + e);
                Deactivate();
            }
        }

        private static void Patch(Type target, string name, Type[] args, Type hooks)
        {
            var original = AccessTools.Method(target, name, args);
            if (original == null) throw new MissingMethodException(target.FullName, name);
            var pre = AccessTools.Method(hooks, "Prefix");
            var post = AccessTools.Method(hooks, "Postfix");
            var final = AccessTools.Method(hooks, "Finalizer");
            harmony.Patch(original, pre == null ? null : new HarmonyMethod(pre),
                post == null ? null : new HarmonyMethod(post), null,
                final == null ? null : new HarmonyMethod(final));
        }

        internal static void Deactivate()
        {
            Active = false;
            Clear();
            ClearReleaseButton();
            if (harmony != null)
            {
                harmony.UnpatchAll(PatchId);
                harmony = null;
            }
        }

        internal static bool LocalGame()
        {
            return GameSettings.Instance != null && GameSettings.Instance.MyCompany != null
                && !GameSettings.Instance.IsNetworkMode && !SINetworking.NetworkManager.IsConnected;
        }

        internal static bool Owned(SoftwareFramework f)
        {
            return LocalGame() && f != null && f.Owner == GameSettings.Instance.MyCompany
                && f.Owner.Frameworks != null && f.Owner.Frameworks.Contains(f)
                && f.Features != null && f.TechLevels != null && f.Type != null && f.Category != null;
        }

        internal static void Clear()
        {
            foreach (var toggle in Rows.Values)
                if (toggle != null) { toggle.gameObject.SetActive(false); UnityEngine.Object.Destroy(toggle.gameObject); }
            Rows.Clear();
            Selected.Clear();
            if (featureScroll != null) { featureScroll.gameObject.SetActive(false); UnityEngine.Object.Destroy(featureScroll.gameObject); }
            if (heading != null) { heading.gameObject.SetActive(false); UnityEngine.Object.Destroy(heading.gameObject); }
            featureScroll = null;
            heading = null;
            window = null;
            framework = null;
        }

        internal static Dictionary<string, TechLevel> Changes(UpdateWindow w)
        {
            return (Dictionary<string, TechLevel>)ActualTechs.Invoke(w, null);
        }

        internal static Dictionary<string, TechLevel> EffectiveTechs(SoftwareFramework f, Dictionary<string, TechLevel> changes)
        {
            var techs = new Dictionary<string, TechLevel>(f.TechLevels);
            foreach (var pair in changes) techs[pair.Key] = pair.Value;
            return techs;
        }

        private static void ClearReleaseButton()
        {
            if (releaseFallback != null)
            {
                releaseFallback.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(releaseFallback.gameObject);
            }
            releaseFallback = null;
            releaseOwner = null;
        }

        internal static void RefreshReleaseButton(ProductWindow releases)
        {
            if (!Active || releases == null || !LocalGame() || releases.NotMe || releases.Mode != 2
                || releases.ProductList == null || releases.ButtonPanel == null
                || GameSettings.Instance.CampaignMode)
            {
                if (releaseFallback != null) releaseFallback.gameObject.SetActive(false);
                return;
            }
            if (releaseOwner != releases) ClearReleaseButton();
            var items = releases.ProductList.GetSelected<SoftwareFramework>();
            if (items == null || items.Length != 1 || releases.ProductList.Selected.Count != 1 || !Owned(items[0]))
            {
                if (releaseFallback != null) releaseFallback.gameObject.SetActive(false);
                return;
            }

            // Do not duplicate a native update action, even if the game has hidden it.
            // Inspect the button's UnityEvent as well as its label for versions using a runtime listener.
            foreach (var b in releases.ButtonPanel.GetComponentsInChildren<Button>(true))
            {
                if (b == null || b == releaseFallback) continue;
                var label = b.GetComponentInChildren<Text>(true);
                bool recognized = label != null && (string.Equals(label.text, Localization.Loc("Update"), StringComparison.OrdinalIgnoreCase)
                    || string.Equals(label.text, "Update Framework", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(label.text, "Update", StringComparison.OrdinalIgnoreCase));
                for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++)
                    if (b.onClick.GetPersistentTarget(i) == releases && b.onClick.GetPersistentMethodName(i) == "CreateUpdate")
                        recognized = true;
                if (!recognized) continue;
                if (releaseFallback != null) releaseFallback.gameObject.SetActive(false);
                return;
            }

            // No recognizable action in the vanilla panel. Add a normal game button in that same panel,
            // for one owned framework in ordinary single-player mode only.
            if (releaseFallback == null)
            {
                releaseFallback = WindowManager.SpawnButton();
                if (releaseFallback == null) return;
                releaseOwner = releases;
                releaseFallback.name = "FrameworkExpansionUpdateAction";
                releaseFallback.transform.SetParent(releases.ButtonPanel.transform, false);
                releaseFallback.onClick = new Button.ButtonClickedEvent();
                var label = releaseFallback.GetComponentInChildren<Text>(true);
                if (label == null) { ClearReleaseButton(); return; }
                label.text = "Update Framework";
                releaseFallback.onClick.AddListener(() =>
                {
                    var chosen = releases.ProductList.GetSelected<SoftwareFramework>();
                    if (LocalGame() && !releases.NotMe && releases.Mode == 2
                        && chosen.Length == 1 && releases.ProductList.Selected.Count == 1 && Owned(chosen[0]))
                        releases.CreateUpdate();
                });
            }
            releaseFallback.gameObject.SetActive(true);
        }

        private static Transform FindLayoutHost(UpdateWindow w)
        {
            if (w.TechPanel == null || w.Window == null) return null;
            for (var t = w.TechPanel; t != null && t != w.Window.transform; t = t.parent)
            {
                if (!t.IsChildOf(w.Window.transform)) break;
                if (t.gameObject.activeInHierarchy && t.GetComponent<VerticalLayoutGroup>() != null) return t;
            }
            return null;
        }

        internal static bool Existing(SoftwareFramework f, FeatureBase feature)
        {
            return f.Features.Keys.Any(x => x != null && x.ID == feature.ID);
        }

        internal static string Reason(SoftwareFramework f, FeatureBase feature, Dictionary<string, TechLevel> techs)
        {
            if (feature == null || Existing(f, feature)) return "Already included";
            if (!object.ReferenceEquals(f.Type.GetFeature(feature.ID), feature)) return "Unknown feature";
            if (f.Category.Hardware || feature.Level < 0 || feature.Level > 2) return "Unsupported feature type";
            if (!feature.IsCompatible(f.Category.Name)) return "Different software category";
            TechLevel tech;
            if (!techs.TryGetValue(feature.Spec, out tech) || tech == null
                || !feature.IsUnlocked(techs, f.Category)) return "Requires newer technology";
            var sub = feature as SubFeature;
            if (sub == null) return "New specializations are not supported yet";
            if (sub.GetEntryPoints() != ScriptSystem.EntryPoint.None) return "Scripted features are not supported yet";
            var spec = f.Features.Keys.OfType<SpecFeature>().FirstOrDefault(x => x.Spec == feature.Spec);
            if (spec == null) return "Requires existing specialization";
            if (spec.Dependencies == null || spec.Dependencies.Length != 0) return "External tool dependencies not supported yet";
            if (feature.DevTime <= 0 || float.IsNaN(feature.DevTime) || float.IsInfinity(feature.DevTime))
                return "Invalid development effort";
            return null;
        }

        internal static void Attach(UpdateWindow w, SoftwareFramework f)
        {
            if (!Active || !Owned(f) || w == null || w.Framework != f || w.Window == null || !w.Window.Shown)
                return;
            var host = FindLayoutHost(w);
            if (host == null)
            {
                Debug.LogWarning(Marker + "Native vertical update layout unavailable; no feature controls added.");
                return;
            }
            try
            {
                window = w;
                framework = f;
                // Spawn the game's own styled UI components, not Unity IMGUI or an independent canvas.
                heading = WindowManager.SpawnLabel();
                if (heading == null) throw new InvalidOperationException("Native label unavailable");
                heading.transform.SetParent(host, false);
                heading.name = "FrameworkExpansionHeading";
                heading.horizontalOverflow = HorizontalWrapMode.Wrap;
                heading.verticalOverflow = VerticalWrapMode.Overflow;
                SetHeight(heading.gameObject, 42f);
                heading.gameObject.SetActive(true);

                featureScroll = WindowManager.SpawnScrollView();
                if (featureScroll == null) throw new InvalidOperationException("Native scroll view unavailable");
                featureScroll.transform.SetParent(host, false);
                featureScroll.name = "FrameworkExpansionFeatures";
                if (featureScroll.content == null) throw new InvalidOperationException("Native scroll content unavailable");
                featureScroll.horizontal = false;
                featureScroll.vertical = true;
                SetHeight(featureScroll.gameObject, 180f);
                var content = featureScroll.content;
                var group = content.GetComponent<LayoutGroup>();
                if (group != null && !(group is VerticalLayoutGroup))
                    throw new InvalidOperationException("Unexpected native scroll layout");
                var vertical = group as VerticalLayoutGroup ?? content.gameObject.AddComponent<VerticalLayoutGroup>();
                vertical.childControlHeight = true;
                vertical.childControlWidth = true;
                vertical.childForceExpandHeight = false;
                vertical.childForceExpandWidth = true;
                vertical.spacing = 2f;
                var fitter = content.GetComponent<ContentSizeFitter>() ?? content.gameObject.AddComponent<ContentSizeFitter>();
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                content.anchorMin = new Vector2(0f, 1f);
                content.anchorMax = new Vector2(1f, 1f);
                content.pivot = new Vector2(0.5f, 1f);
                content.anchoredPosition = Vector2.zero;
                content.sizeDelta = Vector2.zero;
                featureScroll.gameObject.SetActive(true);
                foreach (var feature in f.Type.Features.Values.Where(x => x != null && x is SubFeature
                    && !Existing(f, x) && x.IsCompatible(f.Category.Name)).OrderBy(x => x.Spec).ThenBy(x => x.Level).ThenBy(x => x.Name))
                {
                    if (Rows.ContainsKey(feature.ID)) continue;
                    var row = WindowManager.SpawnCheckbox();
                    if (row == null) throw new InvalidOperationException("Native checkbox unavailable");
                    row.transform.SetParent(content, false);
                    SetHeight(row.gameObject, 25f);
                    row.name = "FrameworkExpansionFeature_" + feature.ID;
                    row.onValueChanged = new Toggle.ToggleEvent();
                    row.group = null;
                    row.isOn = false;
                    if (row.GetComponentInChildren<Text>(true) == null)
                    {
                        row.gameObject.SetActive(false);
                        UnityEngine.Object.Destroy(row.gameObject);
                        throw new InvalidOperationException("Native toggle label missing");
                    }
                    uint id = feature.ID;
                    row.onValueChanged.AddListener(value =>
                    {
                        if (value) Selected.Add(id); else Selected.Remove(id);
                        UpdateHeading();
                    });
                    Rows.Add(id, row);
                    row.gameObject.SetActive(true);
                }
                Refresh(w);
                featureScroll.verticalNormalizedPosition = 1f;
                var rect = host as RectTransform;
                if (rect != null) LayoutRebuilder.MarkLayoutForRebuild(rect);
            }
            catch (Exception e)
            {
                Clear();
                Debug.LogError(Marker + "Could not extend native dialog; leaving vanilla UI. " + e);
            }
        }

        private static void SetHeight(GameObject element, float height)
        {
            var layout = element.GetComponent<LayoutElement>() ?? element.AddComponent<LayoutElement>();
            layout.minHeight = height;
            layout.preferredHeight = height;
            layout.flexibleHeight = 0f;
            var rect = element.transform as RectTransform;
            if (rect != null) rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        }

        private static void UpdateHeading()
        {
            if (heading != null)
                heading.text = "Add features (" + Selected.Count + " selected) — additional development; standard estimate excludes additions";
        }

        internal static void Refresh(UpdateWindow w)
        {
            if (w != window || !Owned(framework) || w.Framework != framework) return;
            var techs = EffectiveTechs(framework, Changes(w));
            foreach (var pair in Rows)
            {
                var row = pair.Value;
                if (row == null) continue;
                var feature = framework.Type.GetFeature(pair.Key);
                string why = Reason(framework, feature, techs);
                row.interactable = why == null;
                if (why != null && row.isOn) row.isOn = false;
                var label = row.GetComponentInChildren<Text>(true);
                if (label != null && feature != null)
                    label.text = feature.GetLocalizedName() + (why == null ? "" : " (" + why + ")");
            }
            UpdateHeading();
        }

        internal static bool HasSelection(UpdateWindow w)
        {
            return Active && w == window && Selected.Count > 0;
        }

        internal static void Message(UpdateWindow w, string text)
        {
            Debug.LogWarning(Marker + text);
            if (WindowManager.Instance != null)
                WindowManager.Instance.ShowMessageBox(text, true, DialogWindow.DialogType.Warning, w == null ? null : w.Window);
        }

        internal static bool EnterSaveGuard(out bool acquired)
        {
            acquired = false;
            var gate = GameReader.SaveLock;
            if (gate == null) return false;
            if (gate.IsReadLockHeld || gate.IsWriteLockHeld) return true;
            acquired = gate.TryEnterReadLock(0);
            return acquired;
        }

        internal static void ExitSaveGuard(bool acquired)
        {
            if (acquired) GameReader.SaveLock.ExitReadLock();
        }

        internal static void Launch(UpdateWindow w)
        {
            var f = framework;
            if (!Owned(f) || w.Framework != f || !w.Window.Shown)
                throw new InvalidOperationException("Framework selection is no longer valid.");
            if (GameSettings.GameSpeed != 0f)
                throw new InvalidOperationException("Pause the game before creating this update.");
            var company = GameSettings.Instance.MyCompany;
            if (company.WorkItems == null) throw new InvalidOperationException("Company work list unavailable.");
            if (company.WorkItems.OfType<SoftwareUpdate>().Any(u => !u.Done && u.TargetFramework == f))
                throw new InvalidOperationException("A framework update is already in progress.");
            var changes = Changes(w);
            var techs = EffectiveTechs(f, changes);
            var additions = Selected.Select(id => f.Type.GetFeature(id)).ToArray();
            if (additions.Length == 0 || additions.Any(x => Reason(f, x, techs) != null))
                throw new InvalidOperationException("A selected feature is no longer eligible.");
            var teams = ((HashSet<string>)DevTeams.GetValue(w)).Where(GameSettings.HasTeam).Distinct().ToList();
            if (teams.Count == 0) throw new InvalidOperationException("Select at least one development team.");
            if (w.Tools != null && w.Tools.Any(x => x.Value == null)) throw new InvalidOperationException("Required tools are missing.");
            string server = w.SCM.Selected > 1 && w.SCM.GetSelected<ServerGroup>() != null
                ? w.SCM.GetSelected<ServerGroup>().Name : null;
            var progress = additions.Select(x =>
            {
                var p = new SoftwareWorkItem.FeatureProgress(x, f.Category, company, techs, null, true, null, 1u, 1f);
                p.Reset();
                p.Assigned = 0;
                if (p.OS || p.DevTime <= 0 || double.IsNaN(p.DevTime) || double.IsInfinity(p.DevTime))
                    throw new InvalidOperationException("Invalid native feature effort.");
                return p;
            }).ToArray();
            SoftwareUpdate task = null;
            bool registered = false;
            try
            {
                // Preserve the native constructor's technology-update work, server and team semantics.
                task = new SoftwareUpdate(f, changes.Count == 0 ? null : changes, server, -1, 0u, null);
                task.TechLevels = changes;
                task.Features = task.Features.Concat(progress).ToArray();
                double total = task.Features.Sum(x => x.DevTime);
                double code = task.Features.Sum(x => x.CDevTime);
                double art = task.Features.Sum(x => x.ADevTime);
                if (total <= 0 || total > float.MaxValue || double.IsNaN(total) || double.IsInfinity(total)
                    || code < 0 || art < 0 || code + art <= 0 || double.IsNaN(code + art) || double.IsInfinity(code + art))
                    throw new InvalidOperationException("Invalid combined development effort.");
                DevTime.SetValue(task, (float)total);
                task.CodeArtRatio = (float)(code / (code + art));
                task.WorkDevTime = -1f;
                task.HasFinishedCode = code == 0;
                task.HasFinishedArt = art == 0;
                task.HasFinished = false;
                // The name and feature records belong to the native work item. Save/reload still needs validation.
                task.Name = Marker + f.Name;
                task.AddDevTeams(teams);
                lock (company.WorkItems)
                {
                    if (company.WorkItems.OfType<SoftwareUpdate>().Any(u => !u.Done && u.TargetFramework == f)
                        || !company.WorkItems.Add(task))
                        throw new InvalidOperationException("Native work item could not be registered.");
                    registered = true;
                }
                task.CheckCompetency();
                GameSettings.Instance.TeamDefaults["Update"] = new HashSet<string>(teams);
                if (server != null) GameSettings.SavePrefServer("Update", server);
                Debug.Log(Marker + "Created native update " + task.ID + " with " + additions.Length + " new features.");
            }
            catch
            {
                if (task != null && !task.Done)
                {
                    task.Kill(true);
                    if (registered) lock (company.WorkItems) company.WorkItems.Remove(task);
                }
                throw;
            }
            // Registration is complete. An unrelated UI cleanup failure must not cancel real work.
            try { w.Window.Close(); }
            finally { Clear(); }
        }
    }

    internal static class ReleaseListPatch
    {
        internal static void Postfix(ProductWindow __instance)
        {
            try { Integration.RefreshReleaseButton(__instance); }
            catch (Exception e) { Debug.LogError(Integration.Marker + "Native release action unavailable: " + e); }
        }
    }

    internal static class FrameworkShowPatch
    {
        internal static void Prefix() { Integration.Clear(); }
        internal static void Postfix(UpdateWindow __instance, SoftwareFramework __0)
        { Integration.Attach(__instance, __0); }
    }

    internal static class ProductShowPatch
    {
        internal static void Prefix() { Integration.Clear(); }
    }

    internal static class RefreshPatch
    {
        internal static void Postfix(UpdateWindow __instance)
        {
            try { Integration.Refresh(__instance); }
            catch (Exception e) { Integration.Clear(); Debug.LogError(Integration.Marker + e); }
        }
    }

    internal static class LaunchPatch
    {
        internal static bool Prefix(UpdateWindow __instance)
        {
            if (!Integration.HasSelection(__instance)) return true;
            bool acquired = false;
            try
            {
                if (!Integration.EnterSaveGuard(out acquired))
                    throw new InvalidOperationException("A save is in progress. Try again shortly.");
                Integration.Launch(__instance);
            }
            catch (Exception e) { Integration.Message(__instance, e.Message); Debug.LogError(Integration.Marker + e); }
            finally { Integration.ExitSaveGuard(acquired); }
            // A selected expansion never falls through to the vanilla technology-only path on failure.
            return false;
        }
    }

    internal static class FinishPatch
    {
        internal sealed class State
        {
            internal SoftwareFramework Framework;
            internal Dictionary<FeatureBase, double> Merged;
            internal bool LockAcquired;
            internal bool FeatureOnly;
        }

        internal static bool Prefix(SoftwareUpdate __instance, out State __state)
        {
            __state = null;
            if (!Integration.Active) return true;
            // Only mod-created, explicitly marked native tasks may change framework coverage.
            bool marked = (__instance.Name ?? "").StartsWith(Integration.Marker, StringComparison.Ordinal);
            if (!marked) return true;
            var f = __instance.TargetFramework;
            var state = new State();
            __state = state;
            try
            {
                if (!Integration.Owned(f) || __instance.Features == null || __instance.Done || __instance.AutoDev || __instance.NetworkDeal != null
                    || !__instance.HasFinished || !__instance.HasFinishedCode || !__instance.HasFinishedArt)
                    throw new InvalidOperationException("Complete employee development before finishing this expansion.");
                if (GameSettings.GameSpeed != 0f)
                    throw new InvalidOperationException("Pause before finishing this framework update.");
                if (!Integration.EnterSaveGuard(out state.LockAcquired))
                    throw new InvalidOperationException("A save is in progress.");
                var changes = __instance.TechLevels ?? new Dictionary<string, TechLevel>();
                var techs = Integration.EffectiveTechs(f, changes);
                var merged = new Dictionary<FeatureBase, double>(f.Features);
                foreach (var p in __instance.Features)
                {
                    if (p == null || p.Feature == null) throw new InvalidOperationException("Missing feature work record.");
                    if (Integration.Existing(f, p.Feature)) continue;
                    var why = Integration.Reason(f, p.Feature, techs);
                    double coverage = p.GetOverallProgress();
                    if (why != null || double.IsNaN(coverage) || double.IsInfinity(coverage) || coverage < 0.99)
                        throw new InvalidOperationException("Feature work incomplete or no longer eligible: " + p.Feature.Name);
                    merged.Add(p.Feature, Math.Min(1.0, coverage));
                }
                if (merged.Count <= f.Features.Count)
                    throw new InvalidOperationException("No new features remain to release.");
                state.Framework = f;
                state.Merged = merged;
                state.FeatureOnly = changes.Count == 0;
                return true;
            }
            catch (Exception e) { Integration.Message(null, e.Message); return false; }
        }

        internal static void Postfix(SoftwareUpdate __instance, State __state)
        {
            if (__state == null || __state.Merged == null || !__instance.Done) return;
            // ActualFinish performed the native technology update and normal task cleanup.
            // Publish feature coverage only once native Finish returns successfully.
            __state.Framework.Features = __state.Merged;
            if (__state.FeatureOnly) __state.Framework.LastUpdate = SDateTime.Now();
            Debug.Log(Integration.Marker + "Completed native framework update " + __state.Framework.ID);
        }

        internal static Exception Finalizer(Exception __exception, State __state)
        {
            if (__state != null) Integration.ExitSaveGuard(__state.LockAcquired);
            return __exception;
        }
    }
}
