using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace MonsterGalaxy.Desktop;
internal static class NativeUi
{
 public static Button Button(string text,Action action) { var b=new Button{Content=text}; b.Click+=(_,_)=>action(); return b; }
 public static Button AsyncButton(string text,Func<Task> action) { var b=new Button{Content=text}; b.Click+=async(_,_)=> { b.IsEnabled=false; try { await action(); } catch(Exception ex) when(ex is not OutOfMemoryException) { MessageBox.Show("The operation could not be completed. "+SafeMessage(ex),"Local operation failed"); } finally { b.IsEnabled=true; } }; return b; }
 private static string SafeMessage(Exception ex)=>ex switch { InvalidDataException=>ex.Message,System.Text.Json.JsonException=>"The file contains invalid JSON.",Microsoft.Data.Sqlite.SqliteException=>"The database rejected the operation. Check duplicate names and storage access.",IOException=>"Check the selected file, available disk space and storage permissions.",UnauthorizedAccessException=>"Access to the selected location was denied.",OperationCanceledException=>"The operation was cancelled.",_=>"Restart the application if the problem persists." };
 public static TextBlock Text(string value,double size=14)=>new(){Text=value,FontSize=size,Margin=new Thickness(6),TextWrapping=TextWrapping.Wrap,Foreground=Brushes.Lavender};
 public static TextBox Field(Panel parent,string label,string value="",bool multiline=false) { parent.Children.Add(new Label{Content=label}); var t=new TextBox{Text=value,AcceptsReturn=multiline,MinHeight=multiline?65:32,MaxLength=8000}; parent.Children.Add(t); return t; }
 public static CheckBox Check(Panel parent,string label,bool value) { var c=new CheckBox{Content=label,IsChecked=value}; parent.Children.Add(c); return c; }
 public static Window Report(Window owner,string title,string report,Func<Task>? export=null)
 {
  var w=new Window{Owner=owner,Title=title,Width=760,Height=650,WindowStartupLocation=WindowStartupLocation.CenterOwner}; var dock=new DockPanel{Margin=new Thickness(18)};
  if(export is not null) { var b=AsyncButton("Export local report",export); DockPanel.SetDock(b,Dock.Bottom); dock.Children.Add(b); }
  var text=new TextBox{Text=report,IsReadOnly=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,FontFamily=new FontFamily("Consolas")}; dock.Children.Add(text); w.Content=dock; return w;
 }
}
