using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.IO;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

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
        public override void Serialize(WriteDictionary data, GameReader.LoadMode mode)
        {
            if (Integration.Active && mode != GameReader.LoadMode.Building && Integration.LocalGame())
                Pending.Save(data, GameSettings.Instance.MyCompany.WorkItems.OfType<SoftwareUpdate>());
        }

        public override void OnActivate() { Integration.Activate(); }
        public override void OnDeactivate() { Integration.Deactivate(); }
    }

    // Native serialization retains FeatureProgress. Keep only expansion intent here.
    // A weak key covers newly launched tasks. Loaded records belong to this save only.
    internal static class Pending
    {
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<SoftwareUpdate, uint[]> Live =
            new System.Runtime.CompilerServices.ConditionalWeakTable<SoftwareUpdate, uint[]>();

        // Vanilla estimates and task details index the previous technology by
        // specialization. Keep first-time techs outside that upgrade dictionary.
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<SoftwareUpdate, int[]> Years =
            new System.Runtime.CompilerServices.ConditionalWeakTable<SoftwareUpdate, int[]>();

        internal static void TrackYears(SoftwareUpdate task, int[] years) { Years.Add(task, years); }

        internal static int[] GetYears(SoftwareUpdate task)
        {
            int[] years;
            if (Years.TryGetValue(task, out years)) return years;
            var saved = GameSettings.Instance.ModData?["Framework Expansion"] as WriteDictionary;
            return saved?.Get<int[]>(Key(task) + "/years", null);
        }

        private static string Key(SoftwareUpdate task)
        {
            return "v1/" + task.TargetFramework.ID + "/" + task.ID;
        }

        internal static void Track(SoftwareUpdate task, uint[] ids) { Live.Add(task, ids); }

        internal static bool Find(SoftwareUpdate task, out uint[] ids)
        {
            ids = null;
            if (task.TargetFramework == null || task.Done || task.NetworkDeal != null || task.AutoDev) return false;
            if (Live.TryGetValue(task, out ids)) return true;
            var settings = GameSettings.Instance;
            var saved = settings == null ? null : settings.ModData?["Framework Expansion"] as WriteDictionary;
            return Restore(task, saved, out ids);
        }

        internal static bool Restore(SoftwareUpdate task, WriteDictionary saved, out uint[] ids)
        {
            ids = null;
            return saved != null && saved.Get("version", 0) == 1 && saved.TryGet(Key(task), out ids) && ids != null;
        }

        internal static void Save(WriteDictionary data, IEnumerable<SoftwareUpdate> tasks)
        {
            // Emit an empty versioned record too, replacing stale data after cancellation.
            data["version"] = 1;
            foreach (var task in tasks)
            {
                uint[] ids;
                if (!Find(task, out ids)) continue;
                data[Key(task)] = ids;
                var years = GetYears(task);
                if (years != null) data[Key(task) + "/years"] = years;
            }
        }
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
        private static readonly Dictionary<uint, Toggle> Rows = new Dictionary<uint, Toggle>();
        private static readonly List<FeatureCard> Cards = new List<FeatureCard>();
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
                Patch(typeof(UpdateWindow), "RefreshTooling", Type.EmptyTypes, typeof(ResizePatch));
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
            if (sizing != null) sizing.Dispose();
            sizing = null;
            // The scroll content owns both the cards and their child toggles.
            Cards.Clear();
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

        private static Transform FindLayoutHost(UpdateWindow w)
        {
            if (w.TechPanel == null || w.Window == null) return null;
            for (var t = w.TechPanel; t != null && t != w.Window.transform; t = t.parent)
            {
                if (!t.IsChildOf(w.Window.transform)) break;
                if (!t.gameObject.activeInHierarchy) continue;
                var columns = t.GetComponent<FlexibleColumnLayout>();
                if (t.GetComponent<VerticalLayoutGroup>() != null ||
                    (columns != null && columns.Columns == 1 && columns.ViewTransform == null)) return t;
            }
            return null;
        }

        internal static bool Existing(SoftwareFramework f, FeatureBase feature)
        {
            return f.Features.Keys.Any(x => x != null && x.ID == feature.ID);
        }

        internal static string Reason(SoftwareFramework f, FeatureBase feature, Dictionary<string, TechLevel> techs,
            IEnumerable<SpecFeature> selectedGroups)
        {
            if (feature == null || Existing(f, feature)) return "Already included";
            if (!object.ReferenceEquals(f.Type.GetFeature(feature.ID), feature)) return "Unknown feature";
            if (f.Category.Hardware || feature.Level < 0 || feature.Level > 3) return "Unsupported feature type";
            if (!feature.IsCompatible(f.Category.Name)) return "Different software category";
            if (feature is SubFeature)
            {
                if (!f.Features.Keys.OfType<SpecFeature>().Concat(selectedGroups).Any(x => x.Spec == feature.Spec))
                    return "Select the feature group first";
            }
            else if (!(feature is SpecFeature)) return "Unsupported feature type";
            TechLevel tech;
            if (!techs.TryGetValue(feature.Spec, out tech) || tech == null ||
                !feature.IsUnlocked(tech, f.Category)) return "Requires newer technology";
            if (feature.DevTime <= 0 || float.IsNaN(feature.DevTime) || float.IsInfinity(feature.DevTime))
                return "Invalid development effort";
            return null;
        }

        private const float PickerHeight = 240f;

        internal static IEnumerable<KeyValuePair<SpecFeature, SubFeature[]>> FeatureGroups(SoftwareFramework f)
        {
            // Preserve the catalog order used by New Software. FeatureCard.Init
            // handles the native level headers and orders rows by development time.
            var catalog = f.Type.Features.Values;
            var children = catalog.OfType<SubFeature>()
                .Where(x => x.IsCompatible(f.Category.Name)).ToLookup(x => x.Spec);
            foreach (var spec in catalog.OfType<SpecFeature>())
                if (spec.IsCompatible(f.Category.Name))
                    yield return new KeyValuePair<SpecFeature, SubFeature[]>(spec, children[spec.Spec].ToArray());
        }

        private static void AddCards(UpdateWindow w, SoftwareFramework f, RectTransform content)
        {
            var prefab = HUD.Instance.docWindow.FeatureCardPrefab;
            foreach (var group in FeatureGroups(f))
            {
                var card = UnityEngine.Object.Instantiate(prefab);
                card.transform.SetParent(content, false);
                // Use the framework overload so selection never edits a design document.
                card.Init(group.Key, group.Value, f.Category);
                card.SetTechDirect(null);
                Cards.Add(card);
                Bind(w, f, group.Key, card.MainToggle);
                SetHeight(card.gameObject, card.MainPanel.sizeDelta.y);
                foreach (var pair in card.SubFeatures) Bind(w, f, pair.Key, pair.Value);
            }
        }

        private static void Bind(UpdateWindow w, SoftwareFramework f, FeatureBase feature, Toggle row)
        {
            uint id = feature.ID;
            row.group = null;
            row.onValueChanged = new Toggle.ToggleEvent();
            row.isOn = Existing(f, feature);
            row.onValueChanged.AddListener(value =>
            {
                if (window != w || framework != f || !row.interactable) return;
                if (value) Selected.Add(id); else Selected.Remove(id);
                w.RefreshTooling();
            });
            Rows.Add(id, row);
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
                SetHeight(featureScroll.gameObject, PickerHeight);
                var content = featureScroll.content;
                var group = content.GetComponent<LayoutGroup>();
                if (group != null && !(group is VerticalLayoutGroup))
                    throw new InvalidOperationException("Unexpected native scroll layout");
                var vertical = group as VerticalLayoutGroup ?? content.gameObject.AddComponent<VerticalLayoutGroup>();
                vertical.childControlHeight = true;
                vertical.childControlWidth = true;
                vertical.childForceExpandHeight = false;
                vertical.childForceExpandWidth = true;
                vertical.spacing = 6f;
                var fitter = content.GetComponent<ContentSizeFitter>() ?? content.gameObject.AddComponent<ContentSizeFitter>();
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                content.anchorMin = new Vector2(0f, 1f);
                content.anchorMax = new Vector2(1f, 1f);
                content.pivot = new Vector2(0.5f, 1f);
                content.anchoredPosition = Vector2.zero;
                content.sizeDelta = Vector2.zero;
                featureScroll.gameObject.SetActive(true);
                var panel = new GameObject("FrameworkCategories", typeof(RectTransform), typeof(FlexibleColumnLayout));
                panel.transform.SetParent(content, false);
                var columns = panel.GetComponent<FlexibleColumnLayout>();
                columns.ViewTransform = (RectTransform)featureScroll.transform;
                columns.ViewTransformOffset = new Vector2(32f, 0f);
                columns.ColumnWidth = 256f;
                columns.Spacing = 6f;
                AddCards(w, f, (RectTransform)panel.transform);
                sizing = new PickerSizing(w.Window);
                sizing.Enable();
                w.RefreshTooling();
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

        private static PickerSizing sizing;

        // UpdateWindow is shared with products. Only borrow its resize controls
        // while the framework picker is attached.
        internal static float WindowHeight(float requested, float minimum, float available)
        {
            return Math.Min(available, Math.Max(requested, minimum));
        }

        internal static float ListHeight(float windowHeight, float fixedHeight)
        {
            return Math.Max(72f, windowHeight - fixedHeight);
        }

        private sealed class PickerSizing : IDisposable
        {
            private readonly GUIWindow gui;
            private readonly Vector2 originalSize, originalMin;
            private readonly bool wasResizable, wasContinuous;
            private readonly string originalId;
            private readonly UnityEngine.Events.UnityEvent originalEvent;
            private GameObject grip;
            private float fixedHeight;
            private Vector2 requested;

            internal PickerSizing(GUIWindow gui)
            {
                this.gui = gui;
                originalSize = gui.rectTransform.sizeDelta;
                originalMin = gui.MinSize;
                originalId = gui.WindowSizeID;
                originalEvent = gui.OnSizeChanged;
                wasResizable = gui.CanSize;
                wasContinuous = gui.ContinuallyUpdateSize;
            }

            internal void Enable()
            {
                gui.WindowSizeID = "FrameworkExpansion.Update";
                var saved = Options.GetWindowSize(gui.WindowSizeID);
                if (saved != null) requested = new Vector2(saved.z, saved.w);
                if (gui.SizeButton == null)
                {
                    // Some fixed-size prefabs omit the handle. Delegate the drag
                    // itself to GUIWindow, including UI scaling and size limits.
                    grip = WindowManager.SpawnButton().gameObject;
                    var handle = (RectTransform)grip.transform;
                    handle.SetParent(gui.rectTransform, false);
                    handle.anchorMin = handle.anchorMax = handle.pivot = new Vector2(1f, 0f);
                    handle.anchoredPosition = Vector2.zero;
                    handle.sizeDelta = new Vector2(20f, 20f);
                    grip.GetComponentInChildren<Text>(true).text = "◢";
                    var trigger = grip.AddComponent<EventTrigger>();
                    var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
                    down.callback.AddListener(_ => gui.BeginSize());
                    trigger.triggers.Add(down);
                    gui.SizeButton = grip;
                }
                gui.SizeButton.SetActive(true);
                gui.ContinuallyUpdateSize = true;
                if (gui.OnSizeChanged == null) gui.OnSizeChanged = new UnityEngine.Events.UnityEvent();
                gui.OnSizeChanged.AddListener(Dragged);
            }

            internal void Refresh()
            {
                if (gui.IsCollapsed) return;
                var rect = gui.rectTransform;
                // RefreshTooling has just written the vanilla height, including
                // any estimate and team warnings. Reserve the rest for cards.
                fixedHeight = rect.sizeDelta.y + 52f;
                float width = Screen.width / Options.UISize;
                float height = Screen.height / Options.UISize;
                gui.MinSize = new Vector2(Math.Min(width, Math.Max(310f, originalMin.x)),
                    Math.Min(height, Math.Max(originalMin.y, fixedHeight + 112f)));
                if (requested.y <= 0f)
                    requested = new Vector2(Math.Max(originalSize.x, 600f), fixedHeight + PickerHeight);
                rect.sizeDelta = new Vector2(Mathf.Clamp(requested.x, gui.MinSize.x, width),
                    WindowHeight(requested.y, gui.MinSize.y, height));
                var pos = rect.anchoredPosition;
                rect.anchoredPosition = new Vector2(Mathf.Clamp(pos.x, 0, width - rect.sizeDelta.x),
                    Mathf.Clamp(pos.y, rect.sizeDelta.y - height, 0));
                Fit();
            }

            private void Dragged()
            {
                if (gui.IsCollapsed || fixedHeight == 0f) return;
                requested = gui.rectTransform.sizeDelta;
                Fit();
            }

            private void Fit()
            {
                SetHeight(featureScroll.gameObject, ListHeight(gui.rectTransform.sizeDelta.y, fixedHeight));
                LayoutRebuilder.MarkLayoutForRebuild(featureScroll.content);
            }

            public void Dispose()
            {
                if (gui == null) return;
                gui.OnSizeChanged?.RemoveListener(Dragged);
                gui.OnSizeChanged = originalEvent;
                gui.ContinuallyUpdateSize = wasContinuous;
                gui.WindowSizeID = originalId;
                gui.MinSize = originalMin;
                gui.rectTransform.sizeDelta = originalSize;
                if (gui.SizeButton != null) gui.SizeButton.SetActive(wasResizable);
                if (grip != null)
                {
                    gui.SizeButton = null;
                    UnityEngine.Object.Destroy(grip);
                }
            }
        }

        internal static void Resize(UpdateWindow w)
        {
            if (w == window && w.Framework == framework && featureScroll != null) sizing?.Refresh();
        }

        private static void Estimate(UpdateWindow w, Dictionary<string, TechLevel> techs)
        {
            if (heading == null) return;
            heading.text = "Add features (" + Selected.Count + " selected)";
            if (Selected.Count == 0) return;
            var f = framework;
            var changes = Changes(w);
            var upgrades = f.Features.Keys.Where(x => changes.ContainsKey(x.Spec)).ToList();
            var work = SoftwareWorkItem.GenerateProgress(f.Type, f.Category, f.Owner, upgrades,
                changes, null, null, false, null, f.TechLevels, null, f.Updated);
            var additions = Selected.Select(id => f.Type.GetFeature(id)).ToArray();
            float effort = (float)work.Sum(x => x.DevTime) +
                additions.Sum(x => x.GetDevTime(f.Category, f.Owner, techs, null, null, true));
            effort *= 1f - SoftwareType.DesignRatio;
            int units = Math.Max(1, (int)Mathf.Round(effort));
            var teams = ((HashSet<string>)DevTeams.GetValue(w)).Select(GameSettings.GetTeam).Where(t => t != null).ToList();
            int workers = teams.Sum(t => t.GetEmployeesDirect().Count(a =>
                a.employee.IsRole(Employee.RoleBit.Programmer | Employee.RoleBit.Artist)));
            int optimal = GameData.GetOptimalEmployees(units);
            float months = GameData.ProjectDevTimeGeneric(workers > 0 ? workers : optimal, units);
            string eta = DesignDocumentWindow.GetTimeString(months, effort, 1f);
            w.Data.gameObject.SetActive(true);
            w.Data.SetData(new[] { Localization.Loc("ETA"), "Recommended staff" },
                new[] { eta, optimal.ToString() });
            string missing = DesignDocumentWindow.CheckCompetency(upgrades.Concat(additions).ToArray(), null, teams);
            w.SpecWarning.gameObject.SetActive(missing != null);
            if (missing != null) w.SpecWarning.text = Localization.Loc("MissingThing", missing);
        }

        private static string GroupLimit(FeatureCard card, SoftwareFramework f)
        {
            var market = GameSettings.Instance.simulation;
            var spec = card.Feature.Spec;
            if (f.Type.OSSpecific && market.IsOSBacked(spec) &&
                !market.GetProductsWithMock(false).Any(x => x.Type.Name == "Operating System" &&
                    f.Type.SupportsOS(x.Category.Name) && x.TechLevels.ContainsKey(spec)))
                return "Requires a compatible operating system";
            string missing;
            bool direct;
            if (!card.CheckDeps(out missing, out direct, new Dictionary<string, SoftwareProduct>()))
                return "Requires " + missing;
            return null;
        }

        private static void UpdateRow(SoftwareFramework f, FeatureBase feature, FeatureTipperTarget tip, string why)
        {
            var row = Rows[feature.ID];
            row.interactable = why == null;
            if (why != null) Selected.Remove(feature.ID);
            bool check = Existing(f, feature) || Selected.Contains(feature.ID);
            if (row.isOn != check) row.SetIsOnNoEvents(check);
            if (tip != null) tip.Warning = why;
        }

        private static Dictionary<string, TechLevel> AvailableTechs(SoftwareFramework f, Dictionary<string, TechLevel> changes)
        {
            var result = EffectiveTechs(f, changes);
            var market = GameSettings.Instance.simulation;
            var now = SDateTime.Now();
            foreach (var card in Cards)
            {
                string spec = card.Feature.Spec;
                List<TechLevel> levels;
                if (!result.ContainsKey(spec) && market.TechLevels.TryGetValue(spec, out levels) && levels.Count > 0)
                    result[spec] = market.GetLatestTech(spec, now, f.Category, f.Owner);
            }
            return result;
        }

        internal static void Refresh(UpdateWindow w)
        {
            if (w != window || !Owned(framework) || w.Framework != framework) return;
            var techs = AvailableTechs(framework, Changes(w));
            var groups = new List<SpecFeature>();
            // Resolve parents first so unchecking one also clears its children
            // before the estimate or launch can see an orphaned selection.
            foreach (var card in Cards)
            {
                var group = card.Feature;
                string why = Reason(framework, group, techs, groups) ?? GroupLimit(card, framework);
                UpdateRow(framework, group, card.MainTipper, why);
                if (Selected.Contains(group.ID)) groups.Add(group);
                TechLevel tech;
                if (!framework.TechLevels.ContainsKey(group.Spec) && techs.TryGetValue(group.Spec, out tech) && tech != null)
                    card.Spec.text = group.Spec.LocTry() + " · " + tech.ActualYear;
            }
            foreach (var card in Cards)
                foreach (var pair in card.SubFeatures)
                    UpdateRow(framework, pair.Key, pair.Value.GetComponent<FeatureTipperTarget>(),
                        Reason(framework, pair.Key, techs, groups));
            Estimate(w, techs);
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
            var company = GameSettings.Instance.MyCompany;
            if (company.WorkItems == null) throw new InvalidOperationException("Company work list unavailable.");
            if (company.WorkItems.OfType<SoftwareUpdate>().Any(u => !u.Done && u.TargetFramework == f))
                throw new InvalidOperationException("A framework update is already in progress.");
            var changes = Changes(w);
            var techs = AvailableTechs(f, changes);
            var additions = Selected.Select(id => f.Type.GetFeature(id)).ToArray();
            var groups = additions.OfType<SpecFeature>().ToArray();
            if (additions.Length == 0 || additions.Any(x => Reason(f, x, techs, groups) != null) ||
                Cards.Any(card => Selected.Contains(card.Feature.ID) && GroupLimit(card, f) != null))
                throw new InvalidOperationException("A selected feature is no longer eligible.");
            var teams = ((HashSet<string>)DevTeams.GetValue(w)).Where(GameSettings.HasTeam).Distinct().ToList();
            if (teams.Count == 0) throw new InvalidOperationException("Select at least one development team.");
            if (w.Tools != null && w.Tools.Any(x => x.Value == null)) throw new InvalidOperationException("Required tools are missing.");
            string server = w.SCM.Selected > 0 && w.SCM.GetSelected<ServerGroup>() != null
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
                Pending.Track(task, additions.Select(x => x.ID).ToArray());
                Pending.TrackYears(task, additions.Select(x => techs[x.Spec].Year).ToArray());
                // The native constructor runs start scripts only for upgrade work.
                foreach (var sub in additions.OfType<SubFeature>().Where(x => x.Level == 3))
                    sub.RunScript(ScriptSystem.EntryPoint.WorkItemChange,
                        ScriptSystem.DevScope.GetTempScope(task, false, false), null);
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

    internal static class ResizePatch
    {
        internal static void Postfix(UpdateWindow __instance)
        {
            Integration.Resize(__instance);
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
            internal Dictionary<string, TechLevel> PreviousTechs;
            internal int PreviousUpdates;
            internal SDateTime? PreviousDate;
            internal SDateTime? FeatureDate;
            internal bool Published;
            internal Dictionary<string, TechLevel> OriginalChanges;
        }

        internal static Dictionary<FeatureBase, double> Prepare(SoftwareFramework f, uint[] intended,
            SoftwareWorkItem.FeatureProgress[] work, Func<FeatureBase, string> validate)
        {
            var merged = new Dictionary<FeatureBase, double>(f.Features);
            var remaining = new HashSet<uint>(intended);
            if (remaining.Count == 0 || remaining.Count != intended.Length)
                throw new InvalidOperationException("Invalid expansion record.");
            foreach (var p in work)
            {
                if (p == null || p.Feature == null) throw new InvalidOperationException("Missing feature work record.");
                if (Integration.Existing(f, p.Feature)) continue;
                if (!remaining.Remove(p.Feature.ID))
                    throw new InvalidOperationException("Unexpected expansion work record.");
                var why = validate(p.Feature);
                double coverage = p.GetOverallProgress();
                if (why != null || double.IsNaN(coverage) || double.IsInfinity(coverage) || !p.CodeDone || !p.ArtDone || coverage < 0.999999)
                    throw new InvalidOperationException("Feature work incomplete or no longer eligible: " + p.Feature.Name);
                merged.Add(p.Feature, Math.Min(1.0, coverage));
            }
            if (remaining.Count != 0 || merged.Count <= f.Features.Count)
                throw new InvalidOperationException("Expansion work does not match the saved selection.");
            return merged;
        }

        internal static Dictionary<string, TechLevel> FinishChanges(SoftwareFramework f,
            Dictionary<string, TechLevel> upgrades, FeatureBase[] intended, int[] years,
            Func<string, int, TechLevel> resolve)
        {
            var changes = new Dictionary<string, TechLevel>(upgrades);
            for (int i = 0; i < intended.Length; i++)
            {
                var feature = intended[i];
                if (feature == null) throw new InvalidOperationException("Unknown saved feature.");
                if (!(feature is SpecFeature) || f.TechLevels.ContainsKey(feature.Spec)) continue;
                if (years == null || years.Length != intended.Length)
                    throw new InvalidOperationException("Missing saved technology for " + feature.Spec);
                var tech = resolve(feature.Spec, years[i]);
                if (tech == null || tech.Spec != feature.Spec || tech.Year != years[i])
                    throw new InvalidOperationException("Technology unavailable for " + feature.Spec);
                changes.Add(feature.Spec, tech);
            }
            return changes;
        }

        internal static bool Prefix(SoftwareUpdate __instance, out State __state)
        {
            __state = null;
            if (!Integration.Active) return true;
            uint[] intended;
            if (!Pending.Find(__instance, out intended)) return true;
            var f = __instance.TargetFramework;
            var state = new State();
            __state = state;
            try
            {
                if (!Integration.Owned(f) || __instance.Features == null || __instance.Done || __instance.AutoDev || __instance.NetworkDeal != null
                    || !__instance.HasFinished || !__instance.HasFinishedCode || !__instance.HasFinishedArt)
                    throw new InvalidOperationException("Complete employee development before finishing this expansion.");
                if (!Integration.EnterSaveGuard(out state.LockAcquired))
                    throw new InvalidOperationException("A save is in progress.");
                var features = intended.Select(id => f.Type.GetFeature(id)).ToArray();
                var groups = features.OfType<SpecFeature>().ToArray();
                state.OriginalChanges = __instance.TechLevels;
                var changes = FinishChanges(f, __instance.TechLevels ?? new Dictionary<string, TechLevel>(),
                    features, Pending.GetYears(__instance), GameSettings.Instance.simulation.GetTechLevel);
                var techs = Integration.EffectiveTechs(f, changes);
                state.Merged = Prepare(f, intended, __instance.Features, feature => Integration.Reason(f, feature, techs, groups));
                state.PreviousTechs = new Dictionary<string, TechLevel>(f.TechLevels);
                state.PreviousDate = f.LastUpdate;
                state.PreviousUpdates = f.Updated;
                if (changes.Count == 0) state.FeatureDate = SDateTime.Now();
                state.Framework = f;
                // ActualFinish applies the combined changes through SoftwareFramework.Update.
                __instance.TechLevels = changes;
                return true;
            }
            catch (Exception e) { Integration.Message(null, e.Message); return false; }
        }

        internal static void Postfix(SoftwareUpdate __instance, State __state)
        {
            if (__state == null || __state.Framework == null || !__instance.Done) return;
            // ActualFinish performed the native technology update and normal task cleanup.
            // Publish feature coverage only once native Finish returns successfully.
            __state.Framework.Features = __state.Merged;
            if (__state.FeatureDate.HasValue) __state.Framework.LastUpdate = __state.FeatureDate;
            __state.Published = true;
            Debug.Log(Integration.Marker + "Completed native framework update " + __state.Framework.ID);
        }

        internal static Exception Finalizer(Exception __exception, State __state, SoftwareUpdate __instance)
        {
            if (__state == null) return __exception;
            try
            {
                // A native exception after Update but before task cleanup must not
                // leave a technology upgrade applied without the new coverage.
                var f = __state.Framework;
                if (f != null && !__state.Published)
                {
                    __instance.TechLevels = __state.OriginalChanges;
                    f.TechLevels = __state.PreviousTechs;
                    f.Updated = __state.PreviousUpdates;
                    f.LastUpdate = __state.PreviousDate;
                }
            }
            finally { Integration.ExitSaveGuard(__state.LockAcquired); }
            return __exception;
        }
    }
}
