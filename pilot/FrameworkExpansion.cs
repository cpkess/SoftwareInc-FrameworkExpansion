// Standalone source mod. Install this file alone, not the src/ prototype.
// Experimental: use a disposable save. No Harmony or third-party DLL required.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace FrameworkExpansionPilot
{
    public sealed class ExpansionMeta : ModMeta
    {
        public static bool GiveMeFreedom = true;
        public override string Name { get { return "Framework Expansion"; } }
        public override void ConstructOptionsScreen(RectTransform parent, bool inGame) { }
    }

    public sealed class ExpansionBehaviour : ModBehaviour
    {
        private const string Baseline = "6636b8ef-8608-4adf-b8c3-3135bf735494";
        private const string Prefix = "[Framework Expansion] ";
        private bool active, open, armed, compatible;
        private string status = "Read-only until experimental mode is enabled.";
        private SoftwareFramework selected;
        private Vector2 scroll;
        private Company currentCompany;
        private GameSettings currentGame;
        private FieldInfo devTimeField;
        private FieldInfo codeRatioField;
        private SoftwareUpdate sessionTask;
        private bool confirmRelease;

        public override void OnActivate()
        {
            active = true;
            open = false;
            armed = false;
            var assembly = typeof(SoftwareFramework).Assembly;
            devTimeField = typeof(SoftwareWorkItem).GetField("DevTime");
            codeRatioField = typeof(SoftwareWorkItem).GetField("CodeArtRatio");
            compatible = assembly.ManifestModule.ModuleVersionId.ToString().Equals(Baseline, StringComparison.OrdinalIgnoreCase)
                && devTimeField != null && devTimeField.FieldType == typeof(float)
                && codeRatioField != null && codeRatioField.FieldType == typeof(float);
            Debug.Log(Prefix + "API baseline: " + assembly.ManifestModule.ModuleVersionId + "; experimental writes available: " + compatible);
        }

        public override void OnDeactivate()
        {
            active = false;
            open = false;
            armed = false;
            selected = null;
            sessionTask = null;
            currentCompany = null;
            currentGame = null;
        }

        private bool Owned(Company company, SoftwareFramework framework)
        {
            return company != null && framework != null && object.ReferenceEquals(framework.Owner, company)
                && company.Frameworks != null && company.Frameworks.Contains(framework)
                && framework.Features != null && framework.TechLevels != null
                && framework.Type != null && framework.Category != null;
        }

        private string Ineligible(SoftwareFramework framework, FeatureBase feature)
        {
            if (feature == null) return "Missing feature";
            if (framework.Features.Keys.Any(f => f != null && f.ID == feature.ID)) return "Already present";
            if (!object.ReferenceEquals(framework.Type.GetFeature(feature.ID), feature)) return "Not a canonical feature";
            if (!(feature is SpecFeature) && !(feature is SubFeature)) return "Unsupported feature kind";
            if (feature.Level < 0 || feature.Level > 2 || framework.Category.Hardware) return "Unsupported level or hardware";
            if (!feature.IsCompatible(framework.Category.Name) || !feature.IsUnlocked(framework.TechLevels, framework.Category))
                return "Not available at framework technology level";
            TechLevel tech;
            if (!framework.TechLevels.TryGetValue(feature.Spec, out tech) || tech == null)
                return "Missing specialization technology";
            // Dependencies are external software tools, not arbitrary feature IDs.
            // First pilot intentionally does not create tool licenses.
            var spec = feature as SpecFeature;
            if (spec == null)
            {
                spec = framework.Features.Keys.OfType<SpecFeature>().FirstOrDefault(f => f.Spec == feature.Spec);
                if (spec == null) return "Base specialization not present";
            }
            if (spec.Dependencies == null || spec.Dependencies.Length != 0)
                return "External software-tool dependencies not yet supported";
            if (feature.DevTime <= 0 || float.IsNaN(feature.DevTime) || float.IsInfinity(feature.DevTime))
                return "Invalid development effort";
            return null;
        }

        private SoftwareUpdate[] Updates(Company company)
        {
            lock (company.WorkItems)
            {
                return company.WorkItems.OfType<SoftwareUpdate>().Where(u => u != null && !u.Done).ToArray();
            }
        }

        private bool CanWrite(GameSettings game, Company company)
        {
            return active && compatible && armed && game != null && object.ReferenceEquals(game, GameSettings.Instance)
                && object.ReferenceEquals(game.MyCompany, company) && !game.IsNetworkMode
                && !SINetworking.NetworkManager.IsConnected && company.WorkItems != null
                && GameSettings.GameSpeed == 0f;
        }

        // The native save writer takes the write side of this lock. Never overlap a mutation with it.
        private void RunMutation(Action action)
        {
            if (GameSettings.GameSpeed != 0f)
            {
                status = "Pause the game before starting, cancelling, or releasing an expansion.";
                return;
            }
            var saveLock = GameReader.SaveLock;
            if (saveLock == null || !saveLock.TryEnterReadLock(0))
            {
                status = "Save operation in progress. Try again when it finishes.";
                return;
            }
            try { action(); }
            finally { saveLock.ExitReadLock(); }
        }

        private void StartExpansion(GameSettings game, Company company, SoftwareFramework framework, FeatureBase feature)
        {
            if (!CanWrite(game, company) || !Owned(company, framework)) throw new InvalidOperationException("Unsafe context");
            string why = Ineligible(framework, feature);
            if (why != null) throw new InvalidOperationException(why);
            if (Updates(company).Any(u => object.ReferenceEquals(u.TargetFramework, framework)))
                throw new InvalidOperationException("This framework already has an active update");
            if (sessionTask != null && !sessionTask.Done) throw new InvalidOperationException("Finish or cancel the current pilot first");
            var teams = game.GetDefaultTeams("Update").Where(t => GameSettings.HasTeam(t)).Distinct().ToList();
            if (teams.Count == 0) throw new InvalidOperationException("Assign default Update teams using a normal update first");

            // Native feature effort calculation, with no existing-framework reuse discount.
            var techs = new Dictionary<string, TechLevel>(framework.TechLevels);
            var work = new SoftwareWorkItem.FeatureProgress(feature, framework.Category, company, techs, null, true, null, 1u, 1f);
            work.Reset();
            work.Assigned = 0;
            double sum = work.CDevTime + work.ADevTime;
            if (work.OS || sum <= 0 || double.IsNaN(sum) || double.IsInfinity(sum) ||
                work.DevTime <= 0 || double.IsNaN(work.DevTime) || double.IsInfinity(work.DevTime) || work.DevTime > float.MaxValue)
                throw new InvalidOperationException("Native effort calculation is not usable");

            // Construct a normal native update against the original framework.
            // Null tech changes prevent the vanilla constructor from charging unrelated features.
            // Replace its empty work array before adding it to the company's work list.
            var task = new SoftwareUpdate(framework, null, null, -1, 0u, null);
            try
            {
                task.TechLevels = techs;
                task.Features = new SoftwareWorkItem.FeatureProgress[] { work };
                devTimeField.SetValue(task, (float)work.DevTime);
                task.CodeArtRatio = (float)(work.CDevTime / sum);
                task.WorkDevTime = -1f;
                task.HasFinishedCode = work.CDevTime == 0;
                task.HasFinishedArt = work.ADevTime == 0;
                task.HasFinished = false;
                task.Name = Prefix + framework.Name + " - " + feature.GetLocalizedName();
                task.AddDevTeams(teams);
                lock (company.WorkItems)
                {
                    if (company.WorkItems.OfType<SoftwareUpdate>().Any(u => !u.Done && object.ReferenceEquals(u.TargetFramework, framework)))
                        throw new InvalidOperationException("Another update has started");
                    if (!company.WorkItems.Add(task)) throw new InvalidOperationException("Native task could not be registered");
                }
                sessionTask = task;
                confirmRelease = false;
                task.CheckCompetency();
                status = "Native work project started. Use this panel to release; do not use the vanilla Finish button.";
                Debug.Log(Prefix + "Started native work ID " + task.ID + ", framework " + framework.ID + ", feature " + feature.ID);
            }
            catch
            {
                // Native constructor was given no server or network deal. Clear any partial registration.
                task.Kill(true);
                sessionTask = null;
                throw;
            }
        }

        private void ReleaseExpansion(GameSettings game, Company company)
        {
            var task = sessionTask;
            if (!CanWrite(game, company) || task == null || task.Done || !confirmRelease)
                throw new InvalidOperationException("Release not authorized");
            var framework = task.TargetFramework;
            if (!Owned(company, framework) || task.AutoDev || task.NetworkDeal != null ||
                task.Features == null || task.Features.Length != 1 || !task.HasFinished || !task.HasFinishedCode || !task.HasFinishedArt)
                throw new InvalidOperationException("Native work not complete or ownership changed");
            if (!Updates(company).Contains(task)) throw new InvalidOperationException("Native task no longer active");
            var work = task.Features[0];
            if (work == null || work.OS) throw new InvalidOperationException("Invalid work");
            string why = Ineligible(framework, work.Feature);
            if (why != null) throw new InvalidOperationException(why);
            double coverage = work.GetOverallProgress();
            if (double.IsNaN(coverage) || double.IsInfinity(coverage) || coverage < 0.99)
                throw new InvalidOperationException("Feature coverage is incomplete");

            // Build the replacement dictionary before calling native finish.
            // The game's normal framework constructor stores overall progress as feature coverage.
            var merged = new Dictionary<FeatureBase, double>(framework.Features);
            merged.Add(work.Feature, Math.Min(1.0, coverage));
            var originalTech = task.TechLevels;
            // Do not change tech levels or charge an extra modernization count for this expansion.
            // Verified 2.0.8 ActualFinish passes TechLevels to Update, which no-ops on empty dictionaries.
            task.TechLevels = new Dictionary<string, TechLevel>();
            try
            {
                task.Finish();
                if (!task.Done) throw new InvalidOperationException("Native finish did not complete");
            }
            catch
            {
                task.TechLevels = originalTech;
                throw;
            }
            // Only this field changes on the framework itself. Native feature IDs and object identity are retained.
            framework.Features = merged;
            sessionTask = null;
            confirmRelease = false;
            status = "Expansion released. Verify coverage in the native framework window before saving.";
            Debug.Log(Prefix + "Released expansion for framework " + framework.ID + ", feature " + work.Feature.ID);
        }

        private void CancelExpansion(GameSettings game, Company company)
        {
            if (!CanWrite(game, company) || sessionTask == null || sessionTask.Done) return;
            sessionTask.Kill(true);
            sessionTask = null;
            confirmRelease = false;
            status = "Expansion cancelled. Framework features unchanged.";
        }

        private void OnGUI()
        {
            if (!active || GameSettings.Instance == null || HUD.Instance == null) return;
            var game = GameSettings.Instance;
            var company = game.MyCompany;
            if (company == null || company.Frameworks == null || company.WorkItems == null) return;
            if (!object.ReferenceEquals(currentCompany, company) || !object.ReferenceEquals(currentGame, game))
            {
                currentCompany = company;
                currentGame = game;
                sessionTask = null;
                selected = null;
                armed = false;
                confirmRelease = false;
                status = "Read-only until experimental mode is enabled.";
            }
            if (game.IsNetworkMode || SINetworking.NetworkManager.IsConnected) return;
            if (GUI.Button(new Rect(Mathf.Max(0f, Screen.width - 210f), 80f, 200f, 28f), "Framework Expansion"))
                open = !open;
            if (!open) return;
            float width = Mathf.Min(600f, Screen.width - 20f);
            GUILayout.BeginArea(new Rect(10f, 115f, width, Mathf.Max(150f, Screen.height - 135f)), GUI.skin.box);
            try
            {
                DrawPanel(game, company);
            }
            catch (Exception e)
            {
                status = "Error: " + e.Message;
                armed = false;
                Debug.LogError(Prefix + e);
            }
            finally { GUILayout.EndArea(); }
        }

        private void DrawPanel(GameSettings game, Company company)
        {
            GUILayout.Label("Framework Expansion | 2.0.8 experimental pilot");
            GUILayout.Label(compatible ? "Exact assembly match" : "Unsupported build: read-only");
            GUILayout.Label("Use a disposable save. Pause before changing anything. Same-tech, tool-free features only.");
            if (compatible)
                armed = GUILayout.Toggle(armed, "I am testing on a disposable save; enable experimental actions");
            GUILayout.Label(status);
            if (sessionTask != null)
            {
                if (sessionTask.Done || !Updates(company).Contains(sessionTask))
                {
                    sessionTask = null;
                    confirmRelease = false;
                    status = "Native task ended outside this panel. No feature was added by the mod.";
                }
                else
                {
                    GUILayout.Label(sessionTask.Name);
                    GUILayout.Label("Native work: " + (100f * sessionTask.GetProgress()).ToString("0.0") + "%");
                    if (sessionTask.HasFinished && armed)
                    {
                        confirmRelease = GUILayout.Toggle(confirmRelease, "Confirm feature release to the original framework");
                        if (confirmRelease && GUILayout.Button("Release expansion")) RunMutation(() => ReleaseExpansion(game, company));
                    }
                    if (armed && sessionTask != null && GUILayout.Button("Cancel expansion")) RunMutation(() => CancelExpansion(game, company));
                    if (sessionTask != null) GUILayout.Label("Do not save/reload, leave the company, or use vanilla Finish during this pilot.");
                    return;
                }
            }
            scroll = GUILayout.BeginScrollView(scroll);
            try
            {
                var owned = company.Frameworks.Where(f => Owned(company, f)).ToArray();
                if (owned.Length == 0) GUILayout.Label("No owned frameworks found.");
                foreach (var framework in owned)
                {
                    if (GUILayout.Button(framework.Name + " (" + framework.Features.Count + " features)")) selected = framework;
                }
                if (!Owned(company, selected)) return;
                GUILayout.Label("Selected: " + selected.Name);
                foreach (var feature in selected.Type.Features.Values.OrderBy(f => f.Spec).ThenBy(f => f.Level).ThenBy(f => f.Name))
                {
                    if (feature == null || selected.Features.Keys.Any(f => f != null && f.ID == feature.ID)) continue;
                    string reason = Ineligible(selected, feature);
                    string label = feature.GetLocalizedName() + " / " + feature.Spec + " L" + feature.Level;
                    if (reason == null && armed)
                    {
                        if (GUILayout.Button("Develop " + label))
                        {
                            RunMutation(() => StartExpansion(game, company, selected, feature));
                            break;
                        }
                    }
                    else GUILayout.Label(label + " — " + (reason ?? "Eligible"));
                }
            }
            finally { GUILayout.EndScrollView(); }
        }
    }
}
