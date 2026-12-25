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
        public override void OnActive() {
            try {
                foreach (var t in typeof(ModMeta).Assembly.GetTypes().Where(t => t.Name.IndexOf("Framework", StringComparison.OrdinalIgnoreCase) >= 0 || t.Name.IndexOf("SoftwareProduct", StringComparison.OrdinalIgnoreCase) >= 0)) {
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
