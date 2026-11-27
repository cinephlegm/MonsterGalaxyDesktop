using System.Diagnostics;
using System.Management;
using System.Text;
namespace MonsterGalaxy.Graphics;
public sealed class GraphicsDiagnosticsService
{
 public async Task<string> CollectAsync(CancellationToken ct=default)
 {
  using var process=Process.GetCurrentProcess(); var cpu=process.TotalProcessorTime; var clock=Stopwatch.StartNew(); await Task.Delay(300,ct); process.Refresh();
  var sb=new StringBuilder(); sb.AppendLine($"Native process memory: {process.WorkingSet64/1048576d:F1} MiB"); sb.AppendLine($"Native CPU sample: {(process.TotalProcessorTime-cpu).TotalSeconds/clock.Elapsed.TotalSeconds/Environment.ProcessorCount*100:F1}% (300 ms sample)");
  await Task.Run(()=> { try { using var search=new ManagementObjectSearcher("SELECT Name,AdapterCompatibility,DriverVersion,CurrentHorizontalResolution,CurrentVerticalResolution,CurrentRefreshRate FROM Win32_VideoController"); using var results=search.Get(); foreach(ManagementObject adapter in results) { using(adapter) { sb.AppendLine($"\nDetected adapter: {adapter["Name"]}\nManufacturer: {adapter["AdapterCompatibility"]}\nDriver: {adapter["DriverVersion"]}\nReported display: {adapter["CurrentHorizontalResolution"]} × {adapter["CurrentVerticalResolution"]} @ {adapter["CurrentRefreshRate"]} Hz"); } } } catch(Exception ex) when(ex is ManagementException or System.Runtime.InteropServices.COMException or UnauthorizedAccessException) { sb.AppendLine("Adapter diagnostics: Unavailable"); } },ct);
  sb.AppendLine("\nDedicated/shared GPU memory: Unavailable (WMI AdapterRAM is not reliable for modern adapters).\nActual game rendering adapter: Unverified\nGPU utilization: Unavailable\nHardware detection is not evidence of hardware-accelerated game rendering."); return sb.ToString();
 }
}
