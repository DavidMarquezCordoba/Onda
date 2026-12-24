using System;
using System.IO;
using System.IO.Compression;
using System.Diagnostics;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using Env=System.Environment;
using SF=System.Environment.SpecialFolder;
[assembly:AssemblyTitle("Onda")]
[assembly:AssemblyVersion("1.1.1.0")]
class Onda {
 static string root=Path.Combine(Env.GetFolderPath(SF.LocalApplicationData),"Programs","OndaM4A"),app=Path.Combine(root,"Onda.exe"),self=Assembly.GetExecutingAssembly().Location,
 key=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\OndaM4A",yt=Path.Combine(root,"yt-dlp.exe"),deno=Path.Combine(root,"deno.exe");
 static Window w;
 static T Get<T>(string n) where T:class{return w.FindName(n) as T;}
 static TextBlock Label(string n){return Get<TextBlock>(n);}
 static Button Btn(string n){return Get<Button>(n);}
 static void Hide(string n){Get<FrameworkElement>(n).Visibility=Visibility.Collapsed;}
 static void Show(string n){Get<FrameworkElement>(n).Visibility=Visibility.Visible;}
 static string Url(string input){
 Uri u;if(!Uri.TryCreate(input.Trim(),UriKind.Absolute,out u)||!Regex.IsMatch(u.Scheme,"^https?$"))return null;
 string id="";
 switch(u.Host.ToLowerInvariant()){
 case "youtu.be":case "www.youtu.be": id=u.AbsolutePath.Trim('/');break;
 case "www.youtube.com":case "youtube.com":case "m.youtube.com":case "music.youtube.com":
 id=u.AbsolutePath=="/watch"?Regex.Match(u.Query,@"[?&]v=([^&]+)").Groups[1].Value:Regex.Match(u.AbsolutePath,@"^/(?:embed|shorts|live)/([^/]+)/?$").Groups[1].Value;break;}
 return Regex.IsMatch(id,@"^[a-zA-Z0-9_-]{11}$")?"https://www.youtube.com/watch?v="+id:null;
 }
 static void Shortcut(SF place,bool create){
 string file=Path.Combine(Env.GetFolderPath(place),"Onda M4A.lnk");
 if(!create&&!File.Exists(file))return;
 dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
 dynamic link=shell.CreateShortcut(file);
 if(create){link.TargetPath=app;link.WorkingDirectory=root;link.Save();}
 else if(String.Equals(link.TargetPath,app,StringComparison.OrdinalIgnoreCase))File.Delete(file);
 }
 static void CopyApp(){string stage=Path.Combine(root,Guid.NewGuid()+".tmp");File.Copy(self,stage);try{if(File.Exists(app)){using(File.Open(app,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){}File.Replace(stage,app,null);}else File.Move(stage,app);}finally{File.Delete(stage);}
 }
 static void Install(bool desktop){
 if(!Env.Is64BitOperatingSystem)throw new Exception("Onda requiere Windows de 64 bits.");
 Directory.CreateDirectory(root);
 CopyApp();
 using(var k=Registry.CurrentUser.CreateSubKey(key)){
 k.SetValue("DisplayName","Onda M4A");k.SetValue("DisplayVersion","1.1.1");k.SetValue("DisplayIcon",app);k.SetValue("UninstallString","\""+app+"\" /remove");}
 Shortcut(SF.Programs,true);if(desktop)Shortcut(SF.DesktopDirectory,true);
 }
 static void Remove(){
 foreach(string f in new[]{yt,deno,ff,pref})File.Delete(f);
 Shortcut(SF.Programs,false);Shortcut(SF.DesktopDirectory,false);
 string trash=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".tmp");
 File.Move(app,trash);
 Registry.CurrentUser.DeleteSubKeyTree(key,false);
 if(Directory.GetFileSystemEntries(root).Length==0)Directory.Delete(root);
 MessageBox.Show("Onda se ha desinstalado. Tus audios se conservan.","Onda");
 }
 static void Draw(){
 var c=Get<Canvas>("Wave");
 for(int i=0;i<48;i++){
 double t=i/47.0;
 double h=4+106*Math.Pow(Math.Sin(Math.PI*t),1.6)*(.25+.75*Math.Abs(Math.Sin(t*13+.2)*Math.Cos(t*22)));
 var r=new System.Windows.Shapes.Rectangle{Width=3.3,Height=h,RadiusX=2,RadiusY=2,Fill=new SolidColorBrush(Color.FromRgb((byte)(204-113*t),(byte)(159+86*t),245))};
 Canvas.SetLeft(r,i*5.3);Canvas.SetTop(r,72-h/2);c.Children.Add(r);}
 }
 static CancellationTokenSource cancel;
 static string dest;
 static void Progress(string s,int pct=-1){
 w.Dispatcher.Invoke(new Action(delegate{
 if(cancel==null||cancel.IsCancellationRequested)return;
 Label("Status").Text=s;var bar=Get<ProgressBar>("Bar");bar.IsIndeterminate=pct<0;if(pct>=0)bar.Value=pct;}));
 }
 class Asset {public string name{get;set;}public string digest{get;set;}public string browser_download_url{get;set;}}
 class Release {public Asset[] assets{get;set;}}
 static void Component(string repo,string name,string path,bool force,CancellationToken token){
 token.ThrowIfCancellationRequested();
 if(!force&&File.Exists(path))return;
 string tmp=Path.Combine(root,Guid.NewGuid().ToString("N"));
 Directory.CreateDirectory(tmp);
 try{
 string msg="Preparando "+Path.GetFileNameWithoutExtension(path)+"…";Progress(msg);
 using(var wc=new WebClient()){
 wc.Headers["User-Agent"]="OndaM4A/1.1.1";
 var json=wc.DownloadString("https://api.github.com/repos/"+repo+"/releases/latest");
 var a=Array.Find(new JavaScriptSerializer{MaxJsonLength=8000000}.Deserialize<Release>(json).assets,x=>path==ff?x.name.EndsWith("-essentials_build.zip"):x.name==name);
 if(a==null||String.IsNullOrEmpty(a.digest)||!a.browser_download_url.StartsWith("https://github.com/"+repo+"/releases/download/"))throw new Exception("No se encontró una versión verificable de "+name);
 string file=Path.Combine(tmp,name);
 wc.DownloadProgressChanged+=(s,e)=>Progress(msg+" "+e.ProgressPercentage+" %",e.ProgressPercentage);
 token.ThrowIfCancellationRequested();
 var task=wc.DownloadFileTaskAsync(new Uri(a.browser_download_url),file);
 using(token.Register(wc.CancelAsync))task.GetAwaiter().GetResult();
 token.ThrowIfCancellationRequested();
 using(var stream=File.OpenRead(file))using(var sha=SHA256.Create()){
 if(!String.Equals("sha256:"+BitConverter.ToString(sha.ComputeHash(stream)).Replace("-",""),a.digest,StringComparison.OrdinalIgnoreCase))throw new Exception("Falló la verificación de "+name);}
 if(name.EndsWith(".zip"))using(var z=ZipFile.OpenRead(file)){file=Path.Combine(tmp,Path.GetFileName(path));var entry=path==ff?System.Linq.Enumerable.First(z.Entries,x=>x.FullName.EndsWith("/bin/ffmpeg.exe")):z.GetEntry("deno.exe");entry.ExtractToFile(file);}
 token.ThrowIfCancellationRequested();if(File.Exists(path))File.Replace(file,path,null);else File.Move(file,path);
 }}finally{Directory.Delete(tmp,true);}
 }
 static string ff=Path.Combine(root,"ffmpeg.exe"),pref=Path.Combine(root,"destino.txt"),last;
 static int mode;
 static void LoadDest(){
 dest=Env.GetFolderPath(SF.MyMusic);
 if(String.IsNullOrEmpty(dest))dest=Path.Combine(Env.GetFolderPath(SF.UserProfile),"Music");
 if(File.Exists(pref)){string s=File.ReadAllText(pref);if(Path.IsPathRooted(s))dest=s;}
 Label("Dest").Text=dest;Label("Dest").ToolTip=dest;
 }
 static void Change(){
 using(var d=new System.Windows.Forms.FolderBrowserDialog{Description="Carpeta fija de descargas y conversiones",SelectedPath=dest}){
 if(d.ShowDialog()!=System.Windows.Forms.DialogResult.OK)return;
 try{File.WriteAllText(pref,d.SelectedPath);LoadDest();Label("Status").Text="Carpeta guardada para las próximas descargas y conversiones.";}
 catch(Exception e){Label("Status").Text=e.Message;}}
 }
 static string Args(string url,string dir,bool retry=false){
 string op="bestaudio[acodec^=opus]",ma="bestaudio[ext=m4a]";
 string fmt=retry?op:new[]{ma+"/"+op,ma,op,op+"/"+ma}[mode];
 return "--ignore-config --no-playlist --no-overwrites --windows-filenames --newline --encoding utf-8 --progress --no-simulate --print \"after_move:ONDA:%(filepath)s\" --js-runtimes \"deno:"+deno+"\" -f \""+fmt+"\" -P \""+dir.TrimEnd('\\')+"\\.\" -o \"%(title).108s [%(id)s].%(ext)s\" -- "+url;
 }
 static string Execute(string exe,string args,CancellationToken token){
 using(var p=new Process()){
 p.StartInfo=new ProcessStartInfo(exe,args){WorkingDirectory=root,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=System.Text.Encoding.UTF8,StandardErrorEncoding=System.Text.Encoding.UTF8};
 string error="",result=null;
 p.ErrorDataReceived+=(s,e)=>{if(!String.IsNullOrWhiteSpace(e.Data))error=e.Data;};
 p.OutputDataReceived+=(s,e)=>{if(e.Data==null)return;if(e.Data.StartsWith("ONDA:")){result=e.Data.Substring(5);return;}var m=Regex.Match(e.Data,@"\[download\]\s+(\d+)(?:\.\d+)?%");if(m.Success)Progress("Descargando audio · "+m.Groups[1].Value+" %",int.Parse(m.Groups[1].Value));};
 token.ThrowIfCancellationRequested();p.Start();p.BeginOutputReadLine();p.BeginErrorReadLine();
 using(token.Register(()=>{try{if(!p.HasExited)p.Kill();}catch{}}))p.WaitForExit();
 token.ThrowIfCancellationRequested();
 if(p.ExitCode!=0)throw new Exception(error.Contains("Requested format")?"Formato no disponible. Prueba Automático.":(exe==ff?"Error al convertir. ":"Error al descargar. ")+error);
 return result;}
 }
 static string ConvertAudio(string source,bool mp3,CancellationToken token){
 string stem=Path.Combine(dest,Path.GetFileNameWithoutExtension(source)),ext=mp3?".mp3":".opus";
 string final=stem+ext;
 for(int i=2;File.Exists(final);i++)final=stem+" ("+i+")"+ext;
 string tmp=Path.Combine(dest,"onda-"+Guid.NewGuid().ToString("N")+ext);
 try{
 Progress(mp3?"Convirtiendo a MP3…":"Guardando Opus sin recodificar…");
 Execute(ff,"-nostdin -hide_banner -loglevel error -n -i \""+source+"\" -map 0:a:0 -vn "+(mp3?"-c:a libmp3lame -q:a 0":"-c:a copy")+" \""+tmp+"\"",token);
 token.ThrowIfCancellationRequested();if(new FileInfo(tmp).Length==0)throw new Exception("Audio vacío.");
 File.Move(tmp,final);return final;
 }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 static void ToolsFF(bool force,CancellationToken token){Component("GyanD/codexffmpeg","essentials_build.zip",ff,force,token);}
 static string Fetch(string url,CancellationToken token){
 string tmp=Path.Combine(dest,".onda-"+Guid.NewGuid().ToString("N"));
 Directory.CreateDirectory(tmp);
 try{
 Progress("Buscando audio…");
 string f;
 try{f=Execute(yt,Args(url,tmp),token);}
 catch(Exception ex){
 if(mode!=0||!Regex.IsMatch(ex.Message,"(?i)403|format|formato|fragment|unavailable|HTTP error 404"))throw;
 token.ThrowIfCancellationRequested();Progress("M4A no disponible. Probando Opus…");
 f=Execute(yt,Args(url,tmp,true),token);
 }
 if(!File.Exists(f)||!String.Equals(Path.GetDirectoryName(Path.GetFullPath(f)),Path.GetFullPath(tmp),StringComparison.OrdinalIgnoreCase)||!Regex.IsMatch(f,@"(?i)\.(m4a|opus|webm|ogg)$")||new FileInfo(f).Length==0)throw new Exception("No se encontró la pista descargada.");
 string ext=Path.GetExtension(f).ToLowerInvariant();
 if(mode==3||ext==".webm"||ext==".ogg"){ToolsFF(false,token);return ConvertAudio(f,mode==3,token);}
 string final=Path.Combine(dest,Path.GetFileName(f));
 for(int i=2;File.Exists(final);i++)final=Path.Combine(dest,Path.GetFileNameWithoutExtension(f)+" ("+i+")"+ext);
 File.Move(f,final);return final;
 }finally{Directory.Delete(tmp,true);}
 }
 static async void Run(bool update,string local=null){
 if(cancel!=null){cancel.Cancel();Label("Status").Text="Cancelando…";return;}
 string url=Url(Get<TextBox>("Link").Text);
 if(!update&&local==null&&url==null){Label("Status").Text="Pega el enlace de un vídeo concreto de YouTube.";return;}
 if(!update&&!Directory.Exists(dest)){Label("Status").Text="Carpeta no disponible. Pulsa Cambiar carpeta.";return;}
 cancel=new CancellationTokenSource();var token=cancel.Token;
 Btn("Aux").IsEnabled=Get<StackPanel>("Form").IsEnabled=false;
 Btn("Go").Content="Cancelar";Show("Bar");Hide("Folder");Hide("Play");
 try{
 string result=await Task.Run<string>(delegate{
 if(local!=null){ToolsFF(false,token);return ConvertAudio(local,true,token);}
 Component("yt-dlp/yt-dlp","yt-dlp.exe",yt,update,token);
 Component("denoland/deno","deno-x86_64-pc-windows-msvc.zip",deno,update,token);
 if(update){if(File.Exists(ff))ToolsFF(true,token);return null;}
 return Fetch(url,token);});
 if(result!=null)last=result;
 Label("Status").Text=update?"Componentes actualizados.":"Guardado · "+Path.GetFileName(last);
 }catch(Exception e){Label("Status").Text=token.IsCancellationRequested?"Operación cancelada.":e.GetBaseException().Message;}
 finally{cancel.Dispose();cancel=null;Hide("Bar");Btn("Go").Content="Descargar audio";Btn("Aux").IsEnabled=Get<StackPanel>("Form").IsEnabled=true;if(File.Exists(last)){Show("Folder");Show("Play");Btn("Play").ToolTip=last;}}
 }
 static void UI(bool setup,bool remove){
 w=(Window)System.Windows.Markup.XamlReader.Load(Assembly.GetExecutingAssembly().GetManifestResourceStream("Main.xaml"));
 var instagram=Get<System.Windows.Documents.Hyperlink>("Instagram");
 instagram.Click+=delegate{try{Process.Start(new ProcessStartInfo(instagram.NavigateUri.AbsoluteUri){UseShellExecute=true});}catch(Exception e){MessageBox.Show(e.Message,"Onda");}};
 w.MaxHeight=SystemParameters.WorkArea.Height-12;w.Icon=BitmapFrame.Create(Assembly.GetExecutingAssembly().GetManifestResourceStream("Onda.ico"));
 Get<Image>("Logo").Source=w.Icon;Draw();
 if(setup||remove){
 bool upgrade=File.Exists(app);Hide("Form");Show("Setup");Hide("Aux");Label("Tag").Text="ONDA    /    1.1.1";
 Label("TitleText").Text=remove?"Desinstalar Onda":upgrade?"Actualizar Onda":"Instalar Onda";
 Label("Sub").Text="Windows   ·   64 bits";
 Label("Description").Text=remove?"Se eliminarán la aplicación, sus componentes y los accesos directos. Tus archivos de audio se conservarán.":"Cierra Onda antes de actualizar. La aplicación obtiene yt-dlp, Deno y FFmpeg desde GitHub cuando los necesita y verifica sus archivos.";
 if(remove)Hide("Desktop");
 Label("Status").Text=remove?"Puedes cerrar esta ventana para cancelar.":"Instalación para tu usuario en %LOCALAPPDATA%\\Programs\\OndaM4A";
 Btn("Go").Content=remove?"Desinstalar":upgrade?"Actualizar y abrir":"Instalar y abrir";
 Btn("Go").Click+=delegate{try{if(remove)Remove();else{Install(Get<CheckBox>("Desktop").IsChecked==true);Process.Start(app);}w.Close();}catch(Exception e){Label("Status").Text=e.Message;}};
 }else{
 LoadDest();
 for(int i=0;i<4;i++){int j=i;Get<RadioButton>("Mode"+i).Checked+=delegate{mode=j;Label("Status").Text=new[]{"Automático · Se usará Opus si M4A no está disponible.","Solo M4A · Sin recodificar.","Solo Opus · Sin recodificar.","MP3 · Conversión de alta calidad con FFmpeg."}[j];};}
 Btn("Change").Click+=delegate{Change();};
 Btn("Convert").Click+=delegate{var pick=new OpenFileDialog{Title="Elige un archivo Opus",Filter="Audio Opus|*.opus;*.ogg;*.webm",CheckFileExists=true};if(pick.ShowDialog(w)==true)Run(false,pick.FileName);};
 Btn("Play").Click+=delegate{try{if(!File.Exists(last))throw new Exception("El archivo se ha movido o eliminado.");Process.Start(new ProcessStartInfo(last){UseShellExecute=true});}catch(Exception e){Label("Status").Text=e.Message;}};
 var box=Get<TextBox>("Link");
 box.TextChanged+=delegate{Get<TextBlock>("Hint").Visibility=box.Text.Length==0?Visibility.Visible:Visibility.Collapsed;};
 Btn("Paste").Click+=delegate{try{box.Text=Clipboard.GetText().Trim();box.Focus();}catch{Label("Status").Text="Pega el enlace con Ctrl + V.";}};
 Btn("Go").Click+=delegate{Run(false);};
 Btn("Aux").Click+=delegate{Run(true);};
 Btn("Folder").Click+=delegate{try{Process.Start("explorer.exe","\""+Path.GetDirectoryName(last)+"\"");}catch(Exception e){Label("Status").Text=e.Message;}};
 w.Closing+=(s,e)=>{if(cancel!=null){e.Cancel=true;cancel.Cancel();Label("Status").Text="Cancelando…";}};
 }
 }
#if CHECK
 static void Preview(string file){
 var element=(FrameworkElement)((System.Windows.Controls.ScrollViewer)w.Content).Content;
 element.Measure(new Size(650,900));element.Arrange(new Rect(0,0,650,element.DesiredSize.Height));element.UpdateLayout();
 var bmp=new RenderTargetBitmap(650,(int)Math.Ceiling(element.ActualHeight+48),96,96,PixelFormats.Pbgra32);
 var view=new DrawingVisual();using(var dc=view.RenderOpen()){dc.DrawRectangle(w.Background,null,new Rect(0,0,650,bmp.PixelHeight));dc.DrawRectangle(new VisualBrush(element),null,new Rect(32,20,element.ActualWidth,element.ActualHeight));}
 bmp.Render(view);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));using(var fs=File.Create(file))png.Save(fs);
 }
#endif
 [STAThread] public static int Main(string[] args){
 try{
 ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
#if CHECK
 UI(true,false);Preview("setup.png");UI(false,false);Label("Dest").Text="Música";Preview("main.png");
#else
 bool installed=String.Equals(self,app,StringComparison.OrdinalIgnoreCase);
 UI(!installed,installed&&Array.IndexOf(args,"/remove")>=0);w.ShowDialog();
#endif
 return 0;
 }catch(Exception e){
#if CHECK
 Console.WriteLine(e);
#else
 MessageBox.Show(e.Message,"Onda");
#endif
 return 1;}
 }
}
