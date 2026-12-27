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
Check(box.IsFocused && box.GetState().Contains("value.checked") && box.GetValue() == "75%", "independent checked state and value");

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
