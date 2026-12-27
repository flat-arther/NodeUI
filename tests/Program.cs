using NodeUI;
using NodeUI.Widgets;

void Check(bool value, string name)
{
    if (!value) throw new Exception(name);
    Console.WriteLine("PASS " + name);
}

var output = new List<string>();
Host.Say = output.Add;
var ui = new UIManager();
ui.Start();
void Flush() { ui.BeginTick(); ui.EndTick(); }
var list = new ListWidget("list") { ChildExpansion = ExpansionMode.Inline };
var box = list.Add(new Checkbox("toggle") { Label = "Music", RawValue = true, Value = "75%" });
ui.Add(list);
Flush();
Check(box.IsFocused && box.GetState().Contains(Host.T("value.checked")) && box.GetValue() == "75%", "independent checked state and value");

var route = new List<string>();
list.PreviewAction += (_, e) => route.Add("capture");
EventHandler<OperationEvent> veto = (_, e) => { route.Add("target"); e.Cancel(); };
box.ValueChanging += veto;
list.BeforeAction += (_, e) => route.Add("bubble");
Check(!box.Toggle() && box.IsChecked && string.Join(",",route) == "capture,target,bubble", "routed veto");
box.ValueChanging -= veto;
int committed = 0;
list.ValueChanged += (_, _) => committed++;
box.Toggle();
Flush();
Check(!box.IsChecked && committed == 1, "one committed change");

output.Clear();
int focused = 0;
box.FocusChanged += (_,_) => focused++;
ui.Focus(box, FocusOptions.Search);
Flush();
Check(output.Count == 1 && focused == 0, "same target reread without focus side effects");
output.Clear();
ui.Focus(box, FocusOptions.Restore);
Flush();
Check(output.Count == 0, "silent equivalent restoration");
var other = list.Add(new Button("other") { Label = "Other" });
EventHandler<OperationEvent> block = (_, e) => e.Cancel();
other.FocusChanging += block;
Check(!ui.Focus(other) && box.IsFocused, "focus veto");
other.FocusChanging -= block;

void Press(Key key) {
    ui.Dispatch(new InputEvent { Key = key });
    ui.Dispatch(new InputEvent { Key = key, Phase = InputPhase.Release });
    Flush();
}
var detail = box.AddChild(new Item("detail") { Label = "Bass" });
Press(Key.RightArrow);
Check(box.Expanded && box.GetState().Contains(Host.T("value.expanded")) && !detail.IsHidden(), "inline checkbox");
Press(Key.Space);
Check(box.Expanded && box.IsChecked, "activation independent of expansion");
Press(Key.DownArrow);
Check(detail.IsFocused, "inline child in list");
Press(Key.LeftArrow);
Check(box.IsFocused && !box.Expanded, "one focus repair on collapse");
box.ExpansionMode = ExpansionMode.Submenu;
Press(Key.RightArrow);
Check(detail.IsFocused, "submenu enters");
Press(Key.Escape);
Check(box.IsFocused && !box.Expanded, "submenu returns");

void Type(string text) { ui.DispatchChar(new CharInputEvent { Text = text }); Flush(); }
output.Clear();
Type("m");
Check(box.SearchPosition == (1,1) && output.Count == 1 && output[0].Contains("1 of 1"), "single search result is one of one");
output.Clear();
Type("u");
Check(box.SearchPosition == (1,1) && output.Count == 1, "refining current match speaks again");
Press(Key.Escape);
Check(box.SearchPosition == null && box.GetVisiblePosition() == (1,2), "clear restores sibling counts");

var virtualList = new VirtualList("v", 100000, i => new Button("v" + i), 12);
ui.Add(virtualList);
var token = virtualList.Children[0].MountLifetime();
virtualList.NavigateToLast();
Flush();
Check(virtualList.Children.Count <= 12 && ui.FocusedWidget.Id == "v99999" && token.IsCancellationRequested, "virtual last page and detach token");
ui.Remove("v");
var group = new Selection<string>();
var a = list.Add(new RadioButton("a", group));
var b = list.Add(new RadioButton("b", group));
a.Activate(); b.Activate();
Check(!group.Contains("a") && group.Contains("b"), "radio exclusivity");

ui.Focus(box);
Check(InputHelp.Collect(ui).Any(h => h.Bindings.Any(k => k.Key == Key.Space)), "shortcut discovery");
int silenced = 0;
Host.Silence = () => silenced++;
ui.ProcessKey(Key.Space);
ui.ProcessKey(Key.Space, repeat: true);
ui.ProcessKey(Key.Space, InputPhase.Release);
Check(silenced == 1, "one silence per bound press");
Flush();

ui.HistoryLimit = 5;
ui.Focus(other);
Check(ui.Back() && box.IsFocused, "focus history");
Check(ui.Inspect().Single(x => x.Focused).Id == box.Id, "diagnostic snapshot");
var region = new LiveRegion(box);
Check(region.Publish("Done") && !region.Publish("Done"), "live region suppresses unchanged messages");
var standalone = new Item("independent");
int activations = 0;
standalone.Activated += (_,_) => activations++;
standalone.Activate();
Check(activations == 1, "detached completion independent of ambient manager");
var sync = new ListWidget("sync");
void Sync(params string[] keys) => sync.SyncChildren(keys, x => x, x => new Button(x), (w,x) => w.Label = x);
Sync("one","two","three");
ui.Add(sync, focusKey: "two");
var original = ui.FocusedWidget;
Sync("three","two","four");
Check(ui.FocusedWidget == original && sync.Children[1] == original, "keyed refresh preserves instance");
var rng = new Random(42);
for (int i=0; i<200; ++i)
{
    var keys = Enumerable.Range(0, 10).OrderBy(_ => rng.Next()).Take(rng.Next(1,10)).Select(n => n.ToString()).ToArray();
    Sync(keys);
    Press(i % 2 == 0 ? Key.UpArrow : Key.DownArrow);
    if (ui.FocusedWidget == null || ui.FocusedWidget.IsHidden() || !sync.Children.Contains(ui.FocusedWidget))
        throw new Exception("Invalid focus at iteration " + i);
}
Check(true, "200 randomized refresh/navigation sequences");
for (int i=0; i<30; i++) Flush();
long start = GC.GetAllocatedBytesForCurrentThread();
for (int i=0; i<10000; i++) Flush();
long allocated = GC.GetAllocatedBytesForCurrentThread() - start;
Check(allocated == 0, $"idle allocations over 10,000 ticks = {allocated} bytes");
var clock = System.Diagnostics.Stopwatch.StartNew();
for (int i=0; i<1000; i++) Press(Key.DownArrow);
Console.WriteLine($"1,000 navigation gestures in {clock.ElapsedMilliseconds} ms");
ui.Remove("sync");
ui.Focus(box);
list.Searching += block;
Type("m");
Check(ui.SearchQuery == "" && box.IsFocused, "cancel search before query mutation");
list.Searching -= block;
var menu = new ListWidget("menu");
var entry = menu.Add(new Item("entry") { Label = "Audio" });
var treble = entry.Add(new Checkbox("treble"));
var bass = entry.Add(new Checkbox("bass"));
menu.Add(new Item("sibling"));
ui.Add(menu);
Press(Key.Enter);
Check(treble.IsFocused && entry.Expanded, "inherited submenu activation");
Press(Key.DownArrow);
Check(bass.IsFocused, "list moves inside the open submenu");
Press(Key.DownArrow);
Check(treble.IsFocused, "submenu wraps without reaching the next list entry");
Press(Key.LeftArrow);
Check(entry.IsFocused && !entry.Expanded, "submenu left");
var tree = new Tree("tree");
int factories = 0;
var branch = tree.Add(new Checkbox("branch") { RawValue = true, Enabled = false });
branch.ChildrenProvider = () => { factories++; return new[] { new Item("leaf") }; };
ui.Add(tree);
branch.Expanding += block;
Press(Key.RightArrow);
Check(!branch.Expanded && factories == 0, "expansion cancellation precedes factory");
branch.Expanding -= block;
Press(Key.RightArrow);
var state = branch.GetAccessibilityState();
Check(state.Checked == CheckState.Checked && state.Expanded == true && !state.Enabled && factories == 1, "disabled inspection with independent states");
Press(Key.Space);
Check(branch.IsChecked, "disabled action remains locked");
Press(Key.RightArrow);
Check(ui.FocusedWidget.Id == "leaf", "tree enters lazy row");
ui.Dispose();
