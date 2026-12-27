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

var virtualList = new ListWidget("v") { Pagination = new(pageSize: 12) };
virtualList.SetPageSource(100000, i => new Button("v" + i));
ui.Add(virtualList);
var token = virtualList.Children[0].MountLifetime();
virtualList.NavigateToLast();
Flush();
Check(virtualList.Children.Count <= 12 && ui.FocusedWidget.Id == "v99999" && token.IsCancellationRequested, "virtual last page and detach token");
Check(virtualList.CurrentPage == 8334 && ui.FocusedWidget.GetPositionString() == "100000 of 100000", "source positions are global");
Check(virtualList.FirstPage() && virtualList.GoToIndex(11) && virtualList.Navigate(1) && ui.FocusedWidget.Id == "v12", "automatic source boundary");
Check(virtualList.Navigate(-1) && ui.FocusedWidget.Id == "v11", "backward boundary lands at previous end");
virtualList.SearchIndices = q => q == "x" ? new[] { 999, 58000 } : Array.Empty<int>();
Type("x");
Check(ui.FocusedWidget.Id == "v999" && ui.FocusedWidget.SearchPosition == (1,2), "search unmounted rows");
Press(Key.DownArrow);
Check(ui.FocusedWidget.Id == "v58000" && ui.FocusedWidget.SearchPosition == (2,2), "navigate remote results");
Press(Key.Escape);
ui.Remove("v");

var paged = new ListWidget("pages") { WrapAround = false, PageSize = 3 };
for (int i = 0; i < 5; i++) paged.Add(new Button("row" + i) { Label = i == 4 ? "Zebra" : "Row " + i });
ui.Add(paged);
Flush();
Check(paged.PageCount == 0 && !paged.NextPage() && paged.NavigateToLast(), "continuous by default");
paged.Pagination = new(PaginationMode.Automatic, 2);
Check(paged.CurrentPage == 3 && paged.PageCount == 3 && paged.FirstPage(), "enable on a mounted list");
int changes = 0;
paged.PageChanged += (_, e) => {
    var change = (PageChange)e.Detail!;
    Check(change.Page == paged.CurrentPage && !e.CanCancel, "page committed before notification");
    changes++;
};
paged.PageChanging += veto;
Check(!paged.NextPage() && changes == 0 && ui.FocusedWidget.Id == "row0", "cancel page");
paged.PageChanging -= veto;
output.Clear();
Check(paged.Navigate(1) && paged.Navigate(1) && changes == 1 && paged.CurrentPage == 2, "automatic boundary");
Flush();
Check(output.Any(t => t.Contains("Page 2 of 3")), "announce page");
Check(paged.NavigatePage(-1) && paged.NavigatePage(1) && ui.FocusedWidget.Id == "row3", "keyboard stride independent of pagination");
paged.Pagination = new(PaginationMode.Manual, 2, announcePage: false);
Check(!paged.Navigate(1) && paged.NavigateToFirst() && ui.FocusedWidget.Id == "row2", "manual navigation stays on page");
Check(paged.PreviousPage() && !paged.PreviousPage() && !paged.GoToPage(4), "page bounds");
Flush();
output.Clear();
Type("z");
Check(paged.CurrentPage == 3 && ui.FocusedWidget.SearchPosition == (1,1) && output.Count == 1, "typeahead searches all pages");
Press(Key.Escape);
paged.ReplaceChildren(new[] { new Button("row4") }, announce: false);
Check(paged.CurrentPage == 1 && paged.PageCount == 1 && ui.FocusedWidget.Id == "row4", "shrink and restore by key");
paged.ClearChildren();
Check(paged.PageCount == 0 && paged.CurrentPage == 0 && !paged.LastPage(), "empty collection");
ui.Remove("pages");

var requests = new List<PageRequest>();
var remote = new Tree("remote") { Pagination = new(pageSize: 2) };
remote.SetPageSource(5, requests.Add);
Check(requests[0].Complete(new[] { new Item("r0"), new Item("r1") }), "initial tree source");
ui.Add(remote);
Check(remote.NextPage() && remote.LastPage() && remote.IsPageLoading, "overlapping page loads");
Check(!requests[1].Complete(Array.Empty<Widget>()) && requests[2].Complete(new[] { new Item("r4") }) && ui.FocusedWidget.Id == "r4", "ignore stale result");
remote.PreviousPage();
ui.Remove("remote");
Check(!requests[3].Complete(Array.Empty<Widget>()), "ignore detached result");

var matrix = new Grid("matrix") { Pagination = new(pageSize: 2) };
matrix.AddColumn(); matrix.AddColumn();
for (int i = 0; i < 3; i++) matrix.AddRow(new Button("left" + i), new Button("right" + i));
ui.Add(matrix);
ui.SetFocus(matrix.GetCell(0, 1));
Check(matrix.NextPage() && ui.FocusedWidget.Id == "right2", "grid retains column");
ui.Remove("matrix");

var table = new DataTable("pagedTable") {
    Pagination = new(pageSize: 2), RowsProvider = () => new object[] { "a", "b", "c" },
    RowKeyGetter = o => o, RowLabelGetter = o => (string)o
};
table.SetColumns(new[] { new DataTableColumn { Key = "name", Header = "Name", GetCell = o => (string)o } });
table.Rebuild();
ui.Add(table);
Check(table.PageCount == 2 && table.NextPage() && ui.FocusedWidget == table.GetCell(3, 0), "table excludes header");
ui.Remove("pagedTable");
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
tree.Pagination = new(pageSize: 1);
Check(tree.TotalItems == 2 && tree.CurrentPage == 2 && tree.FirstPage() && branch.IsFocused, "tree pages flattened visible rows");
branch.Collapse();
Check(tree.PageCount == 1, "collapse reduces page count");
var nestedTree = new Tree("nested");
var section = nestedTree.Add(new Item("section") { Pagination = new(PaginationMode.Manual, 2) });
for (int i = 0; i < 4; i++) section.Add(new Item("sub" + i));
nestedTree.Add(new Item("after"));
ui.Add(nestedTree);
section.Expand();
Check(section.NextPage() && ui.FocusedWidget.Id == "sub2" && nestedTree.TotalItems == 4, "independent branch window");
Check(nestedTree.Navigate(1) && nestedTree.Navigate(1) && ui.FocusedWidget.Id == "after", "leave paged branch");
Check(nestedTree.Navigate(-1) && ui.FocusedWidget.Id == "sub3", "remember branch page");
ui.Dispose();
