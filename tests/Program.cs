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
var list = new ListWidget("list");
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
