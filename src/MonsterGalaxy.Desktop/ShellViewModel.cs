using System.ComponentModel;
using System.Runtime.CompilerServices;
namespace MonsterGalaxy.Desktop;
public sealed class ShellViewModel:INotifyPropertyChanged
{
 private string status="Initializing application";
 public string Status { get=>status; set { status=value; PropertyChanged?.Invoke(this,new PropertyChangedEventArgs(nameof(Status))); } }
 public event PropertyChangedEventHandler? PropertyChanged;
}
