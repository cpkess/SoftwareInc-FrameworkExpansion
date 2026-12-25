using System;
using FrameworkExpansion;
class Program {
    sealed class Fake : IFrameworkAdapter {
        public string Id; public string[] Added;
        public void CommitExpansion(string id, string[] features) { Id = id; Added = features; }
    }
    static void Assert(bool condition) { if (!condition) throw new Exception("Assertion failed"); }
    static void Reject(Action action) { try { action(); } catch (ArgumentException) { return; } catch (InvalidOperationException) { return; } throw new Exception("Expected rejection"); }
    static void Main() {
        var f = new Feature { Id = "3D", AvailableYear = 1990, Design = 2, Code = 4, Test = 1, Requires = new[]{"2D"} };
        var catalog = new[]{f}; var owned = new[]{"2D"}; var selected = new[]{"3D"};
        Reject(() => new Expansion("engine", owned, catalog, selected, 1989));
        Reject(() => new Expansion("engine", new string[0], catalog, selected, 1990));
        Reject(() => new Expansion("engine", selected, catalog, selected, 1990));
        var cyclic = new Feature { Id = "cycle", AvailableYear = 1990, Design = 1, Code = 1, Test = 1, Requires = new[]{"cycle"} };
        Reject(() => new Expansion("engine", owned, new[]{cyclic}, new[]{"cycle"}, 1990));
        var x = new Expansion("engine", owned, catalog, selected, 1990); var a = new Fake();
        x.Features[0] = "invalid";
        Reject(() => x.Apply(a)); x.Advance(100); Assert(x.Stage == Stage.Development && x.Progress == 0); x.Advance(4); x.Advance(1); x.Apply(a);
        Assert(a.Id == "engine" && a.Added[0] == "3D" && x.Stage == Stage.Applied); Reject(() => x.Apply(a));
        var y = new Expansion("engine", owned, catalog, selected, 1990); y.Cancel(); Reject(() => y.Advance(1));
        Console.WriteLine("All expansion model checks passed");
    }
}
