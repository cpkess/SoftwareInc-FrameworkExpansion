using System;
using System.Collections.Generic;
using System.Linq;
namespace FrameworkExpansion {
    public sealed class Feature {
        public string Id;
        public int AvailableYear;
        public int Design, Code, Test;
        public string[] Requires = new string[0];
    }
    public enum Stage { Design, Development, Testing, Ready, Applied, Cancelled }
    public sealed class Expansion {
        public readonly string FrameworkId;
        readonly string[] features;
        public string[] Features { get { return (string[])features.Clone(); } }
        readonly int[] effort;
        public Stage Stage { get; private set; }
        public int Progress { get; private set; }
        public Expansion(string id, IEnumerable<string> owned, IEnumerable<Feature> catalog, IEnumerable<string> selected, int year) {
            if (String.IsNullOrWhiteSpace(id)) throw new ArgumentException("Missing framework identity");
            FrameworkId = id;
            var existing = new HashSet<string>(owned, StringComparer.Ordinal);
            var all = catalog.ToDictionary(f => f.Id, StringComparer.Ordinal);
            features = selected.Distinct(StringComparer.Ordinal).ToArray();
            if (features.Length == 0) throw new ArgumentException("Select at least one feature");
            var proposed = new HashSet<string>(existing, StringComparer.Ordinal);
            proposed.UnionWith(features);
            effort = new int[3];
            foreach (var key in features) {
                Feature f;
                if (!all.TryGetValue(key, out f) || existing.Contains(key) || f.AvailableYear > year || f.Design <= 0 || f.Code <= 0 || f.Test <= 0 || !f.Requires.All(proposed.Contains)) throw new ArgumentException("Unavailable feature: " + key);
                checked { effort[0] += f.Design; effort[1] += f.Code; effort[2] += f.Test; }
            }
            // Reject circular dependencies among new features.
            var resolved = new HashSet<string>(existing, StringComparer.Ordinal);
            var remaining = new HashSet<string>(features, StringComparer.Ordinal);
            while (remaining.Count > 0) {
                var ready = remaining.Where(key => all[key].Requires.All(resolved.Contains)).ToArray();
                if (ready.Length == 0) throw new ArgumentException("Circular feature dependency");
                resolved.UnionWith(ready);
                remaining.ExceptWith(ready);
            }
            Stage = Stage.Design;
        }
        public int Required { get { return (int)Stage < 3 ? effort[(int)Stage] : 0; } }
        public void Advance(int verifiedWork) {
            if (verifiedWork <= 0 || (int)Stage >= 3) throw new InvalidOperationException("No active stage or invalid work");
            Progress += Math.Min(Required - Progress, verifiedWork);
            if (Progress == Required) { Stage = (Stage)((int)Stage + 1); Progress = 0; }
        }
        public void Cancel() { if (Stage == Stage.Applied) throw new InvalidOperationException(); Stage = Stage.Cancelled; }
        public void Apply(IFrameworkAdapter adapter) {
            if (Stage != Stage.Ready) throw new InvalidOperationException("Expansion not ready");
            adapter.CommitExpansion(FrameworkId, Features);
            Stage = Stage.Applied;
        }
    }
    public interface IFrameworkAdapter {
        // Must recheck ownership and prerequisites; commit atomically or throw without mutation.
        void CommitExpansion(string frameworkId, string[] features);
    }
}
