using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Microsoft.Win32;
using MonsterGalaxy.Core;
using MonsterGalaxy.Infrastructure;
namespace MonsterGalaxy.Desktop;
public sealed class CollectionWindow:Window
{
 private readonly CollectionStore store;
 private readonly ObservableCollection<MogaEntry> entries=[];
 private readonly DataGrid grid=new(){IsReadOnly=true,AutoGenerateColumns=false,CanUserAddRows=false,SelectionMode=DataGridSelectionMode.Single,Background=System.Windows.Media.Brushes.White,Foreground=System.Windows.Media.Brushes.Black,MinHeight=160};
 private readonly TextBox search=new(){ToolTip="Search all collection text"};
 private readonly TextBlock summary=NativeUi.Text("");
 private readonly ProgressBar progress=new(){Minimum=0,Maximum=100,Height=8,Margin=new Thickness(6)};
 private readonly StackPanel charts=new();
 private readonly StackPanel goalList=new();
 private readonly Dictionary<string,ComboBox> filters=[];
 public CollectionWindow(CollectionStore store)
 {
  this.store=store; Title="Collection · manually maintained"; Width=1120; Height=820; MinWidth=850; MinHeight=600; WindowStartupLocation=WindowStartupLocation.CenterOwner;
  var dock=new DockPanel{Margin=new Thickness(18)}; var top=new StackPanel(); DockPanel.SetDock(top,Dock.Top); dock.Children.Add(top);
  top.Children.Add(NativeUi.Text("YOUR MOGAPEDIA",24)); top.Children.Add(NativeUi.Text("Manual local records · no account sync · completion covers only entries you record. Reference values and source links are supplied by you.")); top.Children.Add(summary); top.Children.Add(progress);
  var tools=new WrapPanel(); top.Children.Add(tools);
  tools.Children.Add(NativeUi.AsyncButton("Add Moga",()=>EditAsync(null))); tools.Children.Add(NativeUi.AsyncButton("Edit selected",()=>EditAsync(grid.SelectedItem as MogaEntry))); tools.Children.Add(NativeUi.AsyncButton("Remove selected",RemoveAsync));
  tools.Children.Add(NativeUi.AsyncButton("Export JSON",async()=>{var d=new SaveFileDialog{Filter="JSON archive|*.json",FileName="collection.json"}; if(d.ShowDialog(this)==true) await store.ExportJsonAsync(d.FileName);}));
  tools.Children.Add(NativeUi.AsyncButton("Import JSON",ImportAsync));
  tools.Children.Add(NativeUi.AsyncButton("Export CSV",async()=>{var d=new SaveFileDialog{Filter="CSV table|*.csv",FileName="collection.csv"}; if(d.ShowDialog(this)==true) await store.ExportCsvAsync(d.FileName);}));
  top.Children.Add(NativeUi.Text("Search name, notes, evolution plan or group")); top.Children.Add(search); search.TextChanged+=(_,_)=>RefreshFilter();
  var filterPanel=new WrapPanel(); top.Children.Add(filterPanel);
  foreach(var key in new[]{"Status","Zodiac","Rarity","Class","Region","Season","Groups"}) { var stack=new StackPanel{MinWidth=110}; stack.Children.Add(new Label{Content=key}); var combo=new ComboBox{MinWidth=110}; combo.Items.Add("All"); combo.SelectedIndex=0; combo.SelectionChanged+=(_,_)=>RefreshFilter(); filters[key]=combo; stack.Children.Add(combo); filterPanel.Children.Add(stack); }
  foreach(var (header,path) in new[]{("Moga","Name"),("Owned","Owned"),("Wish","Wishlist"),("★","Favourite"),("Level","Level"),("Target","TargetLevel"),("Ascension","Ascension"),("Zodiac","Zodiac"),("Rarity","Rarity"),("Class","Class"),("Region","Region"),("Groups","Groups")}) grid.Columns.Add(new DataGridTextColumn{Header=header,Binding=new Binding(path),SortMemberPath=path,Width=DataGridLength.Auto});
  grid.ItemsSource=entries; grid.MouseDoubleClick+=async(_,_)=> { if(grid.SelectedItem is MogaEntry m) await GuardAsync(()=>EditAsync(m)); };
  var tabs=new TabControl(); tabs.Items.Add(new TabItem{Header="Collection",Content=grid}); tabs.Items.Add(new TabItem{Header="Completion by zodiac / rarity",Content=new ScrollViewer{Content=charts}}); tabs.Items.Add(new TabItem{Header="Personal goals (UTC)",Content=new ScrollViewer{Content=goalList}}); dock.Children.Add(tabs); Content=dock;
  Loaded+=async(_,_)=>await GuardAsync(ReloadAsync);
 }
 private static async Task GuardAsync(Func<Task> a) { try { await a(); } catch(Exception) { MessageBox.Show("Collection operation failed. Check local storage and entry values."); } }
 private async Task ReloadAsync()
 {
  entries.Clear(); foreach(var e in await store.ReadAsync()) entries.Add(e);
  foreach(var (key,combo) in filters) { var selected=combo.SelectedItem?.ToString(); combo.Items.Clear(); combo.Items.Add("All"); if(key=="Status") foreach(var v in new[]{"Owned","Missing","Wishlist","Favourite"}) combo.Items.Add(v); else foreach(var v in entries.Select(e=>typeof(MogaEntry).GetProperty(key)?.GetValue(e)?.ToString()??"").Where(s=>!string.IsNullOrWhiteSpace(s)).Distinct().Order()) combo.Items.Add(v); combo.SelectedItem=selected is not null&&combo.Items.Contains(selected)?selected:"All"; }
  var p=CollectionProgress.Calculate(entries); summary.Text=$"{p.Owned} / {p.Total} recorded Mogas owned · {p.Percent:F1}% · {p.Missing} missing · {p.Level80} at level 80 · {p.Cosmos} Cosmos · Wishlist {p.WantedOwned}/{p.Wanted} · {p.EvolutionGoals} evolution plans"; progress.Value=p.Percent;
  charts.Children.Clear(); foreach(var (label,selector) in new (string,Func<MogaEntry,string>)[]{("Zodiac",x=>x.Zodiac),("Rarity",x=>x.Rarity)}) { charts.Children.Add(NativeUi.Text(label,20)); foreach(var g in entries.GroupBy(selector).OrderBy(g=>g.Key)) { var owned=g.Count(x=>x.Owned); charts.Children.Add(NativeUi.Text($"{(string.IsNullOrEmpty(g.Key)?"Unspecified":g.Key)}: {owned}/{g.Count()}")); charts.Children.Add(new ProgressBar{Value=100d*owned/g.Count(),Height=10,Margin=new Thickness(6),Maximum=100}); } }
  await ReloadGoalsAsync(); RefreshFilter();
 }
 private void RefreshFilter()
 {
  CollectionViewSource.GetDefaultView(entries).Filter=o=> { var e=(MogaEntry)o; var query=search.Text.Trim(); if(query.Length>0 && !string.Join(" ",typeof(MogaEntry).GetProperties().Select(p=>p.GetValue(e))).Contains(query,StringComparison.OrdinalIgnoreCase)) return false;
   foreach(var (key,c) in filters) { var value=c.SelectedItem?.ToString(); if(value is null or "All") continue; if(key=="Status") { if(value switch {"Owned"=>!e.Owned,"Missing"=>e.Owned,"Wishlist"=>!e.Wishlist,"Favourite"=>!e.Favourite,_=>false}) return false; } else if(!Equals(typeof(MogaEntry).GetProperty(key)?.GetValue(e)?.ToString(),value)) return false; } return true; };
 }
 private async Task EditAsync(MogaEntry? existing)
 {
  var e=existing??new MogaEntry(); var dialog=new Window{Owner=this,Title=existing is null?"Add manual Moga":"Edit manual Moga",Width=620,Height=750,WindowStartupLocation=WindowStartupLocation.CenterOwner}; var outer=new DockPanel{Margin=new Thickness(16)}; var buttons=new WrapPanel(); DockPanel.SetDock(buttons,Dock.Bottom); outer.Children.Add(buttons); var fields=new StackPanel(); outer.Children.Add(new ScrollViewer{Content=fields,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
  var name=NativeUi.Field(fields,"Moga name (unique local entry)",e.Name); name.MaxLength=120;
  var owned=NativeUi.Check(fields,"Owned",e.Owned); var wish=NativeUi.Check(fields,"Wishlist",e.Wishlist); var fav=NativeUi.Check(fields,"Favourite",e.Favourite);
  var level=NativeUi.Field(fields,"Current level (0–80; 0 = unrecorded)",e.Level.ToString(CultureInfo.InvariantCulture)); var target=NativeUi.Field(fields,"Target level",e.TargetLevel.ToString(CultureInfo.InvariantCulture));
  var values=new Dictionary<string,TextBox>(); foreach(var key in new[]{"Ascension","TargetAscension","Zodiac","Rarity","Class","Region","Season","Groups","EvolutionPlan","Notes","Source"}) values[key]=NativeUi.Field(fields,key,typeof(MogaEntry).GetProperty(key)!.GetValue(e)?.ToString()??"",key is "Notes" or "EvolutionPlan");
  MogaEntry? result=null;
  buttons.Children.Add(NativeUi.Button("Save",()=> { if(!int.TryParse(level.Text,out var l)||!int.TryParse(target.Text,out var t)) { MessageBox.Show(dialog,"Enter whole-number levels."); return; } var m=e with{Name=name.Text.Trim(),Owned=owned.IsChecked==true,Wishlist=wish.IsChecked==true,Favourite=fav.IsChecked==true,Level=l,TargetLevel=t,Ascension=values["Ascension"].Text,TargetAscension=values["TargetAscension"].Text,Zodiac=values["Zodiac"].Text,Rarity=values["Rarity"].Text,Class=values["Class"].Text,Region=values["Region"].Text,Season=values["Season"].Text,Groups=values["Groups"].Text,EvolutionPlan=values["EvolutionPlan"].Text,Notes=values["Notes"].Text,Source=values["Source"].Text}; try { m.Validate(); result=m; dialog.DialogResult=true; } catch(InvalidDataException ex) { MessageBox.Show(dialog,ex.Message); } })); buttons.Children.Add(NativeUi.Button("Cancel",()=>dialog.Close())); dialog.Content=outer;
  if(dialog.ShowDialog()==true && result is not null) { await store.SaveAsync(result); await ReloadAsync(); }
 }
 private async Task RemoveAsync() { if(grid.SelectedItem is MogaEntry e && MessageBox.Show(this,"Remove this local entry? The remote game is unaffected.","Remove entry",MessageBoxButton.YesNo)==MessageBoxResult.Yes) { await store.DeleteAsync(e.Id); await ReloadAsync(); } }
 private async Task ImportAsync() { var d=new OpenFileDialog{Filter="JSON archive|*.json"}; if(d.ShowDialog(this)!=true) return; var a=await CollectionStore.ValidateImportAsync(d.FileName); if(MessageBox.Show(this,$"Replace all local collection records and goals with {a.Entries.Count} entries and {a.Goals.Count} goals? Export first to preserve your current records. Playtime and browser data are unaffected.","Import preview",MessageBoxButton.YesNo)!=MessageBoxResult.Yes) return; await store.ImportAsync(a); await ReloadAsync(); }
 private async Task ReloadGoalsAsync()
 {
  goalList.Children.Clear(); goalList.Children.Add(NativeUi.Text("Daily and weekly checklists reset by UTC period. They never perform or claim in-game tasks.")); var title=NativeUi.Field(goalList,"New personal goal"); var cadence=new ComboBox{ItemsSource=new[]{"Daily","Weekly","Milestone"},SelectedIndex=0}; goalList.Children.Add(cadence);
  goalList.Children.Add(NativeUi.AsyncButton("Add goal",async()=> { await store.SaveGoalAsync(new PersonalGoal(Guid.NewGuid(),title.Text,(string)cadence.SelectedItem,false,DateTimeOffset.UtcNow)); await ReloadGoalsAsync(); }));
  foreach(var goal in await store.GoalsAsync()) { var row=new DockPanel(); var remove=NativeUi.AsyncButton("Remove",async()=> { if(MessageBox.Show(this,"Remove this local goal?","Remove goal",MessageBoxButton.YesNo)==MessageBoxResult.Yes) { await store.DeleteGoalAsync(goal.Id); await ReloadGoalsAsync(); } }); DockPanel.SetDock(remove,Dock.Right); row.Children.Add(remove); var check=new CheckBox{Content=$"[{goal.Cadence}] {goal.Title}",IsChecked=goal.IsCurrent(DateTimeOffset.UtcNow),VerticalAlignment=VerticalAlignment.Center}; check.Click+=async(_,_)=>await GuardAsync(()=>store.SaveGoalAsync(goal with{Completed=check.IsChecked==true,UpdatedUtc=DateTimeOffset.UtcNow})); row.Children.Add(check); goalList.Children.Add(row); }
 }
}
