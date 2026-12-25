using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
namespace FrameworkExpansion {
    public sealed class ExpansionMeta : ModMeta {
        public static bool GiveMeFreedom = true;
        public override string Name { get { return "Framework Expansion (Developer Preview)"; } }
    }
    public sealed class DiscoveryMod : ModBehaviour {
        public override void OnActivate() {
            try {
                var game = typeof(ModMeta).Assembly;
                Debug.Log("[FrameworkExpansion] Assembly " + game.FullName + " MVID " + game.ManifestModule.ModuleVersionId);
                var framework = game.GetType("SoftwareFramework");
                var update = game.GetType("SoftwareUpdate");
                if (framework == null || update == null || framework.GetField("Features") == null || framework.GetField("ID") == null || update.GetField("TargetFramework") == null) {
                    Debug.LogWarning("[FrameworkExpansion] Unsupported framework API; no game mutation enabled.");
                }
                foreach (var t in typeof(ModMeta).Assembly.GetTypes().Where(t => t.Name.IndexOf("Framework", StringComparison.OrdinalIgnoreCase) >= 0 || new[] { "SoftwareProduct", "SoftwareUpdate", "UpdateWindow", "MarketSimulation", "ModMeta", "ModBehaviour" }.Contains(t.Name))) {
                    Debug.Log("[FrameworkExpansion] TYPE " + t.FullName);
                    const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
                    foreach (var f in t.GetFields(flags)) Debug.Log("[FrameworkExpansion] FIELD " + f);
                    foreach (var m in t.GetMethods(flags).Where(m => !m.IsSpecialName)) Debug.Log("[FrameworkExpansion] METHOD " + m);
                }
            } catch (Exception e) { Debug.LogError("[FrameworkExpansion] " + e); }
        }
        public override void OnDeactivate() { }
    }
}
