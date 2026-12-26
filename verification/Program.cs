using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;

var managed = Path.GetFullPath(args[0]);
var mod = Path.GetFullPath(args[1]);
AssemblyLoadContext.Default.Resolving += (ctx, name) => {
    foreach (var root in new[]{managed, mod, Path.Combine(mod, "lib")}) {
        var file = Path.Combine(root, name.Name + ".dll");
        if (File.Exists(file)) return ctx.LoadFromAssemblyPath(file);
    }
    return null;
};
var game = Assembly.LoadFrom(Path.Combine(managed, "Assembly-CSharp.dll"));
var dll = Assembly.LoadFrom(Path.Combine(mod, "FrameworkExpansion.dll"));
Type Game(string name) => game.GetType(name, true);
Type Mod(string name) => dll.GetType("FrameworkExpansionNative." + name, true);
const BindingFlags methods = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
void Check(bool ok, string name) {
    if (!ok) throw new Exception(name);
    Console.WriteLine("PASS " + name);
}
Check(game.ManifestModule.ModuleVersionId.ToString() == (string)Mod("Integration").GetField("Baseline", methods).GetRawConstantValue(), "game fingerprint");
Check(dll.GetTypes().Count(t => t.IsSubclassOf(Game("ModMeta"))) == 1 && dll.GetTypes().Count(t => t.IsSubclassOf(Game("ModBehaviour"))) == 1, "mod entry points");
foreach (var pair in new[]{"UpdateWindow.RefreshTooling","UpdateWindow.RefreshData","UpdateWindow.GetActualTechs","UpdateWindow.LaunchUpdate","SoftwareUpdate.ActualFinish"}) {
    var names = pair.Split('.');
    Check(Game(names[0]).GetMethod(names[1], methods, null, Type.EmptyTypes, null) != null, pair);
}
foreach (var target in new[]{"SoftwareFramework","SoftwareProduct"})
    Check(Game("UpdateWindow").GetMethod("Show", new[]{Game(target)}) != null, "Show " + target);
var taskType = Game("SoftwareUpdate");
var task = RuntimeHelpers.GetUninitializedObject(taskType);
var framework = RuntimeHelpers.GetUninitializedObject(Game("SoftwareFramework"));
void Set(object obj, string field, object value) => obj.GetType().GetField(field,methods).SetValue(obj,value);
Set(framework,"ID",12u);
Set(task,"ID",78u);
Set(task,"TargetFramework",framework);
var pending = Mod("Pending");
pending.GetMethod("Track",methods).Invoke(null,new object[]{task,new uint[]{5,9}});
pending.GetMethod("TrackYears",methods).Invoke(null,new object[]{task,new int[]{90,97}});
var tasks = Array.CreateInstance(taskType,1);
tasks.SetValue(task,0);
object Save() {
    var data = Activator.CreateInstance(Game("WriteDictionary"));
    pending.GetMethod("Save",methods).Invoke(null,new object[]{data,tasks});
    return data;
}
object Read(object data) => Game("WriteDictionary").GetProperty("Item").GetValue(data,new object[]{"v1/12/78"});
var record = Save();
Check(((uint[])Read(record)).SequenceEqual(new uint[]{5,9}),"two additions without a name");
Set(task,"Done",true);
Check(Read(Save()) == null,"cancelled or completed work omitted");
var serializer = Game("AltSerialize.Serializer");
var bytes = serializer.GetMethod("Serialize",new[]{typeof(object),typeof(bool)}).Invoke(null,new[]{record,false});
var restored = serializer.GetMethod("Deserialize",new[]{typeof(byte[]),typeof(int)}).Invoke(null,new[]{bytes,-1});
Check(((uint[])Read(restored)).SequenceEqual(new uint[]{5,9}),"native save serializer round trip");
var savedYears = (int[])Game("WriteDictionary").GetProperty("Item").GetValue(restored,new object[]{"v1/12/78/years"});
Check(savedYears.SequenceEqual(new[]{90,97}),"per-feature technology years survive native serialization");
var progressType = Game("SoftwareWorkItem+FeatureProgress");
var progress = RuntimeHelpers.GetUninitializedObject(progressType);
var feature = RuntimeHelpers.GetUninitializedObject(Game("SubFeature"));
Set(feature,"ID",9u);
Set(progress,"Feature",feature);
Set(progress,"DevTime",10d);
Set(progress,"Progress",3d);
Set(progress,"ArtProgress",2d);
var rows = Array.CreateInstance(progressType,1);
rows.SetValue(progress,0);
Set(task,"Done",false);
Set(task,"Features",rows);
Set(task,"DevTime",10f);
var payload = serializer.GetMethod("Serialize",new[]{typeof(object),typeof(bool)}).Invoke(null,new object[]{task,false});
var loaded = serializer.GetMethod("Deserialize",new[]{typeof(byte[]),typeof(int)}).Invoke(null,new[]{payload,-1});
object Field(object obj,string name) => obj.GetType().GetField(name,methods).GetValue(obj);
var row = ((Array)Field(loaded,"Features")).GetValue(0);
Check((uint)Field(loaded,"ID")==78 && (uint)Field(Field(loaded,"TargetFramework"),"ID")==12, "native task and framework IDs");
Check((uint)Field(Field(row,"Feature"),"ID")==9 && (double)Field(row,"Progress")==3 && (double)Field(row,"ArtProgress")==2,"native partial feature progress");
var lookup = new object[]{loaded,restored,null};
Set(loaded,"_name","Renamed");
Check((bool)pending.GetMethod("Restore",methods).Invoke(null,lookup) && ((uint[])lookup[2]).SequenceEqual(new uint[]{5,9}),"renamed task recovers selection");
Set(loaded,"ID",79u);
Check(!(bool)pending.GetMethod("Restore",methods).Invoke(null,lookup),"unrelated update ignored");

var coverage = (System.Collections.IDictionary)Activator.CreateInstance(Game("SoftwareFramework").GetField("Features").FieldType);
object Feature(uint id) {
    var item = RuntimeHelpers.GetUninitializedObject(Game("SubFeature"));
    Set(item,"ID",id);
    return item;
}
var original = Feature(1);
coverage.Add(original,0.73d);
Set(framework,"Features",coverage);
var prepare = Mod("FinishPatch").GetMethod("Prepare",methods);
System.Collections.IDictionary Prepare(uint[] ids, Array work) =>
    (System.Collections.IDictionary)prepare.Invoke(null,new object[]{framework,ids,work,new Func<object,string>(_=>null)});
void Reject(uint[] ids, Array work,string label) {
    try { Prepare(ids,work); }
    catch (TargetInvocationException ex) when (ex.InnerException is InvalidOperationException) { Check(true,label); return; }
    throw new Exception(label);
}
Reject(new uint[]{9},rows,"reject partial progress");
object Finished(object item) {
    var p = RuntimeHelpers.GetUninitializedObject(progressType);
    Set(p,"Feature",item);
    Set(p,"DevTime",10d);
    Set(p,"Progress",10d);
    Set(p,"CodeDone",true);
    Set(p,"ArtDone",true);
    return p;
}
var mixed = Array.CreateInstance(progressType,3);
mixed.SetValue(Finished(original),0);
mixed.SetValue(Finished(Feature(5)),1);
mixed.SetValue(Finished(feature),2);
Reject(new uint[]{9},mixed,"reject unexpected addition");
Reject(new uint[]{5,9,10},mixed,"reject missing addition");
var merged = Prepare(new uint[]{5,9},mixed);
Check(coverage.Count==1 && merged.Count==3 && (double)merged[original]==0.73d,"mixed update preserves existing coverage without early mutation");
Set(framework,"Features",merged);
Reject(new uint[]{5,9},mixed,"reject double completion");
rows.SetValue(Finished(Feature(11)),0);
Check(Prepare(new uint[]{11},rows).Count==4,"repeat expansion");
var dependency = dll.GetReferencedAssemblies().Single(x=>x.Name=="0Harmony");
var harmony = Assembly.Load(dependency);
Check(harmony.GetName().Version == dependency.Version && harmony.GetType("HarmonyLib.Harmony") != null,"packaged Harmony assembly version");
var state = Activator.CreateInstance(Mod("FinishPatch+State"),true);
Set(state,"Framework",framework);
Set(state,"PreviousUpdates",2);
Set(framework,"Updated",3);
var techs = Activator.CreateInstance(Game("SoftwareFramework").GetField("TechLevels").FieldType);
Set(state,"PreviousTechs",techs);
var failure = new Exception("Simulated native cleanup failure");
var propagated = Mod("FinishPatch").GetMethod("Finalizer",methods).Invoke(null,new object[]{failure,state,task});
Check(ReferenceEquals(failure,propagated) && (int)Field(framework,"Updated")==2 && ReferenceEquals(techs,Field(framework,"TechLevels")),"restore technology state on failed Finish");

// The game only creates the script dictionary for level 3. Exercise the
// actual dialog predicate with ordinary subfeatures and no Unity scene.
var type = RuntimeHelpers.GetUninitializedObject(Game("SoftwareType"));
var category = RuntimeHelpers.GetUninitializedObject(Game("SoftwareCategory"));
Set(category,"Name","Test");
Set(framework,"Category",category);
Set(framework,"Type",type);
var spec = Activator.CreateInstance(Game("SpecFeature"),"System","Test");
Set(spec,"ID",41u);
merged.Add(spec,1d);
var catalog = (System.Collections.IDictionary)Activator.CreateInstance(Game("SoftwareType").GetField("Features").FieldType);
Set(type,"Features",catalog);
var candidate = Feature(42);
Set(candidate,"Spec","System");
Set(candidate,"DevTime",1f);
catalog.Add("Candidate",candidate);
var tech = RuntimeHelpers.GetUninitializedObject(Game("TechLevel"));
Set(tech,"Year",100);
((System.Collections.IDictionary)techs).Add("System",tech);
string Reason(int level) {
    Set(candidate,"_level",level);
    return (string)Mod("Integration").GetMethod("Reason",methods).Invoke(null,new[]{framework,candidate,techs,Array.CreateInstance(Game("SpecFeature"),0)});
}
Check(Reason(1)==null,"level 1 feature without scripts is eligible");
Check(Reason(2)==null,"level 2 feature without scripts is eligible");
Check(Reason(3)==null,"native three-star subfeature eligible");

// Interleave catalog entries and include a restricted feature and an
// already covered one to exercise the same groups sent to FeatureCard.
var secondSpec = Activator.CreateInstance(Game("SpecFeature"),"Audio","Test");
var audio = Feature(55);
Set(audio,"Spec","Audio");
Set(audio,"_level",3);
var hidden = Feature(56);
Set(hidden,"Spec","System");
Set(hidden,"SoftwareCategories",new System.Collections.Generic.Dictionary<string,int>{{"Other",1990}});
Set(original,"Spec","System");
catalog.Add("Audio",secondSpec);
catalog.Add("Hidden",hidden);
catalog.Add("System",spec);
catalog.Add("Sound",audio);
catalog.Add("Owned",original);
var integration = Mod("Integration");
var groups = ((System.Collections.IEnumerable)integration.GetMethod("FeatureGroups",methods)
    .Invoke(null,new[]{framework})).Cast<object>().ToArray();
object Property(object obj,string name) => obj.GetType().GetProperty(name).GetValue(obj);
object[] Children(int index) => ((Array)Property(groups[index],"Value")).Cast<object>().ToArray();
Check(groups.Length==2 && Property(groups[0],"Key")==secondSpec && Property(groups[1],"Key")==spec,
    "native category order");
Check(Children(0).SequenceEqual(new[]{audio}),"show level 3 under its category");
Check(Children(1).SequenceEqual(new[]{candidate,original}),"retain owned features and filter incompatible rows");
float Size(string method,params object[] values) => (float)integration.GetMethod(method,methods).Invoke(null,values);
Check(Size("WindowHeight",650f,400f,800f)==650f && Size("WindowHeight",650f,510f,800f)==650f,
    "team warnings preserve the requested height when there is room");
Check(Size("WindowHeight",900f,400f,800f)==800f && Size("WindowHeight",240f,400f,800f)==400f,
    "respect screen height and minimum dialog size");
Check(Size("ListHeight",650f,350f)==300f && Size("ListHeight",750f,350f)==400f &&
    Size("ListHeight",750f,434f)==316f,"resize card viewport and reserve estimate space");

// A framework that predates two specializations can gain both in one project.
Set(secondSpec,"ID",59u);
Set(audio,"DevTime",1f);
var graphics = Activator.CreateInstance(Game("SpecFeature"),"3D","Test");
Set(graphics,"ID",58u);
Set(graphics,"Unlock",1990);
var lighting = Feature(57);
Set(lighting,"Spec","3D");
Set(lighting,"DevTime",1f);
Set(lighting,"Unlock",1990);
Set(lighting,"_level",2);
catalog.Add("3D",graphics);
catalog.Add("Lighting",lighting);
Set(type,"_featCache",null);
var market = RuntimeHelpers.GetUninitializedObject(Game("MarketSimulation"));
var levels = (System.Collections.IDictionary)Activator.CreateInstance(Game("MarketSimulation").GetField("TechLevels").FieldType);
Set(market,"TechLevels",levels);
object Level(string key,int year) {
    var level = RuntimeHelpers.GetUninitializedObject(Game("TechLevel"));
    Set(level,"Spec",key);
    Set(level,"Year",year);
    if (!levels.Contains(key)) levels.Add(key,Activator.CreateInstance(levels.GetType().GetGenericArguments()[1]));
    ((System.Collections.IList)levels[key]).Add(level);
    return level;
}
var before = Level("3D",89);
var unlocked = Level("3D",90);
var future = Level("3D",102);
var sound = Level("Audio",97);
var proposed = (System.Collections.IDictionary)Activator.CreateInstance(techs.GetType());
proposed.Add("3D",before);
proposed.Add("Audio",sound);
Array Typed(string name,params object[] items) {
    var arr = Array.CreateInstance(Game(name),items.Length);
    for(int i=0;i<items.Length;i++) arr.SetValue(items[i],i);
    return arr;
}
string Eligibility(object item,params object[] parents) =>
    (string)integration.GetMethod("Reason",methods).Invoke(null,new object[]{framework,item,proposed,Typed("SpecFeature",parents)});
Check(Eligibility(graphics)!=null,"3D unavailable before unlock year");
proposed["3D"]=unlocked;
Check(Eligibility(graphics)==null && Eligibility(secondSpec)==null,"two newly available group headers");
Check(Eligibility(lighting)!=null && Eligibility(lighting,secondSpec)!=null,"missing or wrong parent blocks selection");
Check(Eligibility(lighting,graphics)==null && Eligibility(audio,secondSpec)==null,"select children in the same update as their parents");
var finishChanges = Mod("FinishPatch").GetMethod("FinishChanges",methods);
var resolve = Game("MarketSimulation").GetMethod("GetTechLevel",new[]{typeof(string),typeof(int)})
    .CreateDelegate(finishChanges.GetParameters()[4].ParameterType,market);
var upgrades = (System.Collections.IDictionary)Activator.CreateInstance(techs.GetType());
upgrades.Add("System",Level("System",110));
System.Collections.IDictionary FinishTech(Array items,int[] years) =>
    (System.Collections.IDictionary)finishChanges.Invoke(null,new object[]{framework,upgrades,items,years,resolve});
var both = Typed("FeatureBase",graphics,secondSpec,lighting,audio);
var combined = FinishTech(both,new[]{savedYears[0],savedYears[1],90,97});
Check(combined.Count==3 && combined["3D"]==unlocked && combined["Audio"]==sound && combined["System"]==upgrades["System"],
    "finish uses saved levels alongside an upgrade even after newer technology appears");
Check(upgrades.Count==1 && ((System.Collections.IDictionary)techs).Count==1,"no early mutation of task or framework technology");
Check(FinishTech(Typed("FeatureBase",candidate),null).Count==1,"legacy work without technology records");
foreach(var missing in new[]{null,new int[]{99,97,99,97}}) {
    try { FinishTech(both,missing); throw new Exception("Accepted missing technology"); }
    catch(TargetInvocationException ex) when(ex.InnerException is InvalidOperationException) {
        Check(true,missing==null?"reject missing saved years":"reject unavailable saved technology");
    }
}
var groupWork = Typed("SoftwareWorkItem+FeatureProgress",Finished(lighting),Finished(secondSpec),Finished(audio),Finished(graphics));
var result = (System.Collections.IDictionary)prepare.Invoke(null,new object[]{framework,new uint[]{58,59,57,55},groupWork,
    new Func<object,string>(item=>Eligibility(item,graphics,secondSpec))});
Check(result.Count==merged.Count+4 && result.Contains(graphics) && result.Contains(lighting) && result.Contains(secondSpec) && result.Contains(audio),
    "complete two groups with their children in any work order");
var date = Activator.CreateInstance(Game("SDateTime"));
Game("SoftwareFramework").GetMethod("ActuallyUpdate").Invoke(framework,new object[]{combined,date});
var completedTech = (System.Collections.IDictionary)Field(framework,"TechLevels");
Check(completedTech["3D"]==unlocked && completedTech["Audio"]==sound && completedTech["System"]==upgrades["System"]
    && (uint)Field(framework,"ID")==12u, "native framework update installs new tech keys and preserves identity");
