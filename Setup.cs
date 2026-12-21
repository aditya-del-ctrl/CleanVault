using System;
using System.IO;
using System.Windows.Forms;
using System.Reflection;
using Microsoft.Win32;
using System.Diagnostics;
class Setup {
 [STAThread] static int Main(string[] a){
 bool test=a.Length==1&&a[0]=="--test";
 string dir=test?Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString()):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Programs\CleanVault");
 string exe=dir+@"\CleanVault.exe",un=dir+@"\Uninstall.exe",link=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"CleanVault.lnk"),key=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\CleanVault";
 try{
 if(!test&&string.Equals(Application.ExecutablePath,un,StringComparison.OrdinalIgnoreCase)){
 if(MessageBox.Show("Remove CleanVault? Recovery files will be preserved.","CleanVault",MessageBoxButtons.YesNo)==DialogResult.Yes){
 File.Delete(exe);File.Delete(link);Registry.CurrentUser.DeleteSubKey(key,false);
 Process.Start(new ProcessStartInfo("powershell.exe","-NoProfile -NonInteractive -Command \"Wait-Process -Id "+Process.GetCurrentProcess().Id+" -ErrorAction SilentlyContinue; Remove-Item -LiteralPath '"+un.Replace("'","''")+"'; [IO.Directory]::Delete('"+dir.Replace("'","''")+"')\""){CreateNoWindow=true,UseShellExecute=false});}return 0;}
 if(!test&&MessageBox.Show("Install CleanVault for this user?\n\n"+dir+"\n\nIncludes a Start menu shortcut. No automatic deletion.","CleanVault Setup",MessageBoxButtons.OKCancel)!=DialogResult.OK)return 0;
 Directory.CreateDirectory(dir);if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)throw new IOException();
 using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("payload"))using(var f=new FileStream(exe,FileMode.CreateNew))s.CopyTo(f);
 if(test){var proc=Process.Start(exe,"--test");proc.WaitForExit();return proc.ExitCode;}
 File.Copy(Application.ExecutablePath,un);
 dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));dynamic shortcut=shell.CreateShortcut(link);shortcut.TargetPath=exe;shortcut.Save();
 using(var k=Registry.CurrentUser.CreateSubKey(key)){k.SetValue("DisplayName","CleanVault");k.SetValue("UninstallString","\""+un+"\"");k.SetValue("DisplayIcon",exe);}
 Process.Start(exe);return 0;
 }catch(Exception e){if(!test)MessageBox.Show(e.Message,"CleanVault Setup");return 1;}}
}
