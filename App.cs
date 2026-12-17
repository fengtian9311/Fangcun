using System;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Web.WebView2.Core;
[assembly: AssemblyTitle("方寸")]
[assembly: AssemblyVersion("1.5.5.0")]
[ComVisible(true),ClassInterface(ClassInterfaceType.AutoDual)]
public class LocalFiles {
 string folder;
 string backups;
 string lastDay="";
 static readonly Regex managed=new Regex(@"\A(tasks(-report-\d{4}-\d{2}-\d{2})?)\.json\z");
 static readonly Regex stamp=new Regex(@"\A(daily|upgrade|manual|restore)-\d{8}-\d{9}\z");
 public LocalFiles(string root){
  folder=Path.Combine(root,"Data");backups=Path.Combine(root,"Backups");
  Directory.CreateDirectory(folder);Directory.CreateDirectory(backups);
  string marker=Path.Combine(root,"version.txt");
  if(!File.Exists(marker)||File.ReadAllText(marker)!="1.5.5"){
   if(File.Exists(PathOf("tasks"))||Directory.GetFiles(folder,"tasks-report-*.json").Length>0)Snapshot("upgrade");
   File.WriteAllText(marker,"1.5.5");
  }
  daily();
 }
 static void CopyData(string from,string to){
  foreach(string file in Directory.GetFiles(from,"*.json")){
   string name=Path.GetFileName(file);
   if(managed.IsMatch(name))File.Copy(file,Path.Combine(to,name),true);
  }
 }
 string Snapshot(string kind){
  string id=kind+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmssfff");
  string dest=Path.Combine(backups,id);
  Directory.CreateDirectory(dest);
  CopyData(folder,dest);
  File.WriteAllText(Path.Combine(dest,"complete"),"1");
  return id;
 }
 public void daily(){
  string today=DateTime.Now.ToString("yyyyMMdd");
  if(lastDay==today)return;
  if(System.Linq.Enumerable.Any(Directory.GetFiles(folder,"*.json"),f=>managed.IsMatch(Path.GetFileName(f)))){
   if(!System.Linq.Enumerable.Any(entries(),x=>x.StartsWith("daily-"+today+"-")))Snapshot("daily");
   lastDay=today;
  }
  foreach(string item in entries()){
   if(!item.StartsWith("daily-")||String.CompareOrdinal(item.Substring(6,8),DateTime.Today.AddDays(-29).ToString("yyyyMMdd"))>=0)continue;
   string dir=Path.Combine(backups,item);
   if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)continue;
   foreach(string f in Directory.GetFiles(dir))if(managed.IsMatch(Path.GetFileName(f))||Path.GetFileName(f)=="complete")File.Delete(f);
   if(Directory.GetFileSystemEntries(dir).Length==0)Directory.Delete(dir);
  }
 }
 private System.Collections.Generic.IEnumerable<string> entries(){
  foreach(string dir in Directory.GetDirectories(backups)){
   string name=Path.GetFileName(dir);
   if(stamp.IsMatch(name)&&File.Exists(Path.Combine(dir,"complete")))yield return name;
  }
 }
 public string snapshots(){return String.Join("|",entries());}
 public string backupNow(){return Snapshot("manual");}
 public void showBackups(){System.Diagnostics.Process.Start("explorer.exe","\""+backups+"\"");}
 void ApplySnapshot(string source){
  CopyData(source,folder);
  foreach(string f in Directory.GetFiles(folder,"*.json")){
   string name=Path.GetFileName(f);
   if(managed.IsMatch(name)&&!File.Exists(Path.Combine(source,name)))File.Delete(f);
  }
 }
 public void recover(string id){
  if(!System.Linq.Enumerable.Contains(entries(),id))throw new ArgumentException();
  string src=Path.Combine(backups,id);
  foreach(string f in Directory.GetFiles(src,"*.json")){
   if(!managed.IsMatch(Path.GetFileName(f)))continue;
   var parser=new System.Web.Script.Serialization.JavaScriptSerializer{MaxJsonLength=Int32.MaxValue};
   if(!(parser.DeserializeObject(File.ReadAllText(f)) is object[]))throw new FormatException();
  }
  string old=Snapshot("restore");
  try{ApplySnapshot(src);}catch{ApplySnapshot(Path.Combine(backups,old));throw;}
 }

 private string PathOf(string key){
 if(key!="reportWidth"&&!Regex.IsMatch(key,@"\Atasks(-report-\d{4}-\d{2}-\d{2})?\z"))throw new ArgumentException();
 return Path.Combine(folder,key+".json");
 }
 public string getItem(string key){string p=PathOf(key);return File.Exists(p)?File.ReadAllText(p):"";}
 public void setItem(string key,string data){
 if(lastDay!=DateTime.Now.ToString("yyyyMMdd"))daily();
 string p=PathOf(key),tmp=p+".tmp";
 File.WriteAllText(tmp,data,new UTF8Encoding(false));
 if(File.Exists(p))File.Replace(tmp,p,p+".bak");else File.Move(tmp,p);
 if(lastDay=="")daily();
 }
 public string testFolder(){if(!Program.test)return "";File.WriteAllText(Path.Combine(folder,"结果 示例.txt"),"test");return folder;}
 public string classify(string value){
  Uri uri;
  if(Regex.IsMatch(value,@"^https?://",RegexOptions.IgnoreCase)&&Uri.TryCreate(value,UriKind.Absolute,out uri)&&uri.Host.Length>0&&uri.UserInfo=="")return "网址";
  if(!Regex.IsMatch(value,@"^[a-zA-Z]:[\\/]")||value.Substring(2).Contains(":"))return "";
  if(Directory.Exists(value))return "文件夹";
  return File.Exists(value)?"文件":"";
 }
 public string openResult(string value){
  try{
   string type=classify(value);
   if(type=="")return "找不到目标，请检查地址或文件是否已移动。";
   string target=type=="网址"?new Uri(value).AbsoluteUri:Path.GetFullPath(value);
   bool locate=type=="文件"&&!Regex.IsMatch(Path.GetExtension(target),@"^\.(pdf|txt|md|png|jpg|jpeg|gif|bmp|webp|docx|xlsx|pptx|csv|mp4|mp3|zip)$",RegexOptions.IgnoreCase);
   if(Program.test)return locate?"定位":type;
   if(locate)System.Diagnostics.Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),"/select,\""+target+"\"");
   else System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(target){UseShellExecute=true});
   return "";
  }catch{return "无法打开，请检查路径和默认应用。";}
 }

 public void copyText(string value){Clipboard.SetText(value);}
}
class Program {
 public static string root;
 public static bool test;
 public static byte[] Resource(string name){using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))using(var m=new MemoryStream()){s.CopyTo(m);return m.ToArray();}}
 public static void Error(Exception e){Environment.ExitCode=1;if(test)File.WriteAllText("test.log",e.ToString());else MessageBox.Show(e.Message,"方寸 · 启动失败");}
 [STAThread]static void Main(string[] args){
 test=args.Length==1&&args[0]=="--check";
 try{
 root=test?Path.GetFullPath("CheckData"):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Fangcun");
 Directory.CreateDirectory(root);
 using(var guard=new System.Threading.Mutex(false,test?"Local\\FangcunCheck":"Local\\FangcunDesktop")){
 bool acquired;try{acquired=guard.WaitOne(0);}catch(System.Threading.AbandonedMutexException){acquired=true;}if(!acquired){MessageBox.Show("方寸已在运行，请从任务栏切换。");return;}
 AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=>e.Name.StartsWith("Microsoft.Web.WebView2.Core,")?Assembly.Load(Resource("core")):null;
 var loader=Path.Combine(root,"WebView2Loader.dll");
 var bytes=Resource("loader");
 if(!File.Exists(loader)||!System.Linq.Enumerable.SequenceEqual(bytes,File.ReadAllBytes(loader)))File.WriteAllBytes(loader,bytes);
 Application.EnableVisualStyles();
 Application.Run(new Desktop());
 guard.ReleaseMutex();
 }
 }catch(Exception e){Error(e);}
 }
}
class Desktop:Form {
 CoreWebView2Controller controller;
 LocalFiles files;
 public Desktop(){
 Text="方寸 · 工作看板";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 StartPosition=FormStartPosition.CenterScreen;AutoScaleMode=AutoScaleMode.None;
 var area=Screen.PrimaryScreen.WorkingArea;float scale;using(var g=CreateGraphics()){scale=g.DpiX/96f;} MinimumSize=new Size(Math.Min((int)(820*scale),area.Width),Math.Min((int)(560*scale),area.Height));Size=new Size(Math.Min((int)(1320*scale),area.Width),Math.Min((int)(880*scale),area.Height));
 if(Program.test){ShowInTaskbar=false;Opacity=0;}
 Resize+=(s,e)=>Fit();Shown+=Start;
 FormClosed+=(s,e)=>{if(controller!=null)controller.Close();};
 }
 void Fit(){if(controller!=null&&WindowState!=FormWindowState.Minimized){controller.Bounds=ClientRectangle;}}
 async void Start(object sender,EventArgs ev){
 try{
 CoreWebView2Environment.SetLoaderDllFolderPath(Program.root);
 var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(Program.root,"View"),null);
 controller=await env.CreateCoreWebView2ControllerAsync(Handle);Fit();using(var g=CreateGraphics()){controller.ZoomFactor=Math.Min(1.0,Math.Max(0.65,ClientSize.Width*96.0/g.DpiX/960));}controller.IsVisible=true;
 controller.AllowExternalDrop=true;var web=controller.CoreWebView2;
 web.Settings.AreDefaultContextMenusEnabled=false;web.Settings.AreDevToolsEnabled=false;web.Settings.AreBrowserAcceleratorKeysEnabled=false;web.Settings.IsStatusBarEnabled=false;
 bool firstPage=true;web.NavigationStarting+=(s,e)=>{if(!firstPage||(e.Uri!="about:blank"&&!e.Uri.StartsWith("data:text/html")))e.Cancel=true;firstPage=false;};
 web.NewWindowRequested+=(s,e)=>e.Handled=true;
 files=new LocalFiles(Program.root);web.AddHostObjectToScript("files",files);
 web.WebMessageReceived+=(sender2,msg)=>{
  string action=msg.TryGetWebMessageAsString();
  if(action.StartsWith("drop:")){
   var paths=new System.Collections.Generic.List<string>();
   foreach(var obj in msg.AdditionalObjects){
    var file=obj as CoreWebView2File;
    if(file!=null&&files.classify(file.Path)!="")paths.Add(file.Path);
   }
   web.PostWebMessageAsJson(new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(new {drop=action.Substring(5),paths=paths}));
   return;
  }
  if(action=="updates"){
   BeginInvoke(new Action(async ()=>{
    string version="",message="";
    try{
     System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.Tls12;
     var request=(System.Net.HttpWebRequest)System.Net.WebRequest.Create("https://api.github.com/repos/fengtian9311/Fangcun/releases/latest");
     request.UserAgent="Fangcun/1.5.5";
     request.Timeout=12000;
     using(var timeout=new System.Threading.CancellationTokenSource(15000))
     using(timeout.Token.Register(request.Abort))
     using(var response=await request.GetResponseAsync())
     using(var reader=new StreamReader(response.GetResponseStream())){
      var release=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<System.Collections.Generic.Dictionary<string,object>>(reader.ReadToEnd());
      version=Convert.ToString(release["tag_name"]);
      if(!Regex.IsMatch(version,@"^v?\d+\.\d+\.\d+$"))throw new FormatException();
     }
    }catch(Exception failure){if(Program.test)File.WriteAllText("network-error.log",failure.Message);message="无法连接 GitHub，请检查网络或稍后重试。";}
    if(!IsDisposed)web.PostWebMessageAsJson(new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(new{version=version,error=message}));
   }));
   return;
  }
  if(action!="files"&&action!="folder")return;
  BeginInvoke(new Action(()=>{
   try{
    if(action=="files"){
     using(var picker=new OpenFileDialog{Multiselect=true,Title="选择成果文件",RestoreDirectory=true}){
      if(picker.ShowDialog(this)==DialogResult.OK)foreach(string path in picker.FileNames)web.PostWebMessageAsString(path);
     }
    }else{
     using(var picker=new FolderBrowserDialog{Description="选择成果文件夹",ShowNewFolderButton=false}){
      if(picker.ShowDialog(this)==DialogResult.OK)web.PostWebMessageAsString(picker.SelectedPath);
     }
    }
   }catch{MessageBox.Show(this,"无法选择，请直接粘贴路径。");}
  }));
 };

 if(Program.test)web.NavigationCompleted+=async(s,e)=>{
 try{
 string result=await web.ExecuteScriptAsync(@"(()=>{try{
 if(!document.querySelector('#board section'))return document.body.innerText.slice(0,120);
 const persisted=tasks.some(t=>t.links?.length===3);
 const oldNote=results.value; const prior=tasks.some(t=>t.title==='测试任务');
 document.querySelector('.quadrantAdd').click();$('title').value='测试任务';$('plus').click();$('subs').querySelector('input:not([type=checkbox])').value='子任务';const testDir=storage.testFolder();
 const testFile=testDir+'\\结果 示例.txt';
 const cases=[addResult('https://example.com/report'),addResult(testDir),addResult(testFile),!addResult('javascript:void(0)'),!addResult(testDir+'\\missing.xyz')];
 $('editor').requestSubmit();
 document.querySelector('article .title').click();
 const displayed=Array.from(document.querySelectorAll('article:first-child .fileLink')).map(b=>b.textContent);
 if(!displayed.includes('结果 示例.txt')||!displayed.includes('example.com/report')||!displayed.includes('Data'))return displayed;
 const types=links.map(x=>storage.openResult(x.path));
 $('links').firstChild.lastChild.click();$('dialog').close();
 const intact=tasks[0].links.length===3&&JSON.parse(storage.getItem(key))[0].links.length===3;
 
 document.querySelector('.child').click();$('results').value='本周记录';$('results').dispatchEvent(new Event('input'));
 $('next').click();$('prev').click();
 const startWeek=week;
 document.querySelector('.quadrantAdd').click();$('title').value='未排期测试';$('due').value='';$('editor').requestSubmit();
 const id=tasks[0].id;
 const visible=()=>Array.from(document.querySelectorAll('article')).some(a=>a.task.id===id&&a.querySelector('.undated'));
 const sameWeek=mode==='week'&&visible()&&week===startWeek&&!!document.querySelector('.timer');
 $('next').click();const nextWeek=visible()&&!reportText().includes('未排期测试');
 $('prev').click();$('prev').click();const previous=visible();
 $('unscheduled').click();const only=visible()&&!document.querySelector('.timer');
 $('unscheduled').click();$('next').click();
 document.querySelector('.undated').click();$('due').value=week+'T10:00';$('editor').requestSubmit();
 const scheduled=!visible()&&reportText().includes('未排期测试');
 $('next').click();const moved=!scopeTasks().some(t=>t.id===id);
 $('prev').click();tasks=tasks.filter(t=>t.id!==id);save();
 document.querySelector('article .title').click();
 $('links').lastChild.lastChild.click();$('editor').requestSubmit();
 const removed=JSON.parse(storage.getItem(key))[0].links.length===2&&storage.classify(testFile)==='文件';
 document.querySelector('article .title').click();$('address').value=testFile;$('editor').requestSubmit();
 const restored=tasks[0].links.length===3;
 const row=document.querySelector('article');row.querySelector('.check').click();finished.click();const checked=document.querySelector('.done')!==null;document.querySelector('.done').click();todo.click();$('history').click();$('filter').value='子任务';$('filter').dispatchEvent(new Event('input'));if(!$('hubBody').querySelector('.searchHit'))return 'search failed';$('hub').close();return [cases,types,intact,persisted,removed,restored,sameWeek,nextWeek,previous,only,scheduled,moved,checked,prior,document.querySelectorAll('#board section').length,JSON.parse(storage.getItem(key))[0].subs[0][1],$('results').value,document.querySelector('.timer').textContent,document.body.scrollWidth,innerWidth,innerHeight,oldNote,document.querySelector('#report').offsetLeft,devicePixelRatio];
 }catch(err){return String(err)}})()");
 File.WriteAllText("test.log",result);
 }catch(Exception ex){Program.Error(ex);}Close();};
 web.NavigateToString(Encoding.UTF8.GetString(Program.Resource("html")));
 }catch(Exception ex){Program.Error(ex);Close();}
 }
}
