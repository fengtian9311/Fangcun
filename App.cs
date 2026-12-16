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
[assembly: AssemblyVersion("1.1.1.0")]
[ComVisible(true),ClassInterface(ClassInterfaceType.AutoDual)]
public class LocalFiles {
 string folder;
 public LocalFiles(string root){folder=Path.Combine(root,"Data");Directory.CreateDirectory(folder);}
 private string PathOf(string key){
 if(!Regex.IsMatch(key,@"\Atasks(-report-\d{4}-\d{2}-\d{2})?\z"))throw new ArgumentException();
 return Path.Combine(folder,key+".json");
 }
 public string getItem(string key){string p=PathOf(key);return File.Exists(p)?File.ReadAllText(p):"";}
 public void setItem(string key,string data){
 string p=PathOf(key),tmp=p+".tmp";
 File.WriteAllText(tmp,data,new UTF8Encoding(false));
 if(File.Exists(p))File.Replace(tmp,p,p+".bak");else File.Move(tmp,p);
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
 var web=controller.CoreWebView2;
 web.Settings.AreDefaultContextMenusEnabled=false;web.Settings.AreDevToolsEnabled=false;web.Settings.AreBrowserAcceleratorKeysEnabled=false;web.Settings.IsStatusBarEnabled=false;
 bool firstPage=true;web.NavigationStarting+=(s,e)=>{if(!firstPage||(e.Uri!="about:blank"&&!e.Uri.StartsWith("data:text/html")))e.Cancel=true;firstPage=false;};
 web.NewWindowRequested+=(s,e)=>e.Handled=true;
 files=new LocalFiles(Program.root);web.AddHostObjectToScript("files",files);
 web.WebMessageReceived+=(sender2,msg)=>{
  string action=msg.TryGetWebMessageAsString();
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
 $('add').click();$('title').value='测试任务';$('plus').click();$('subs').querySelector('input:not([type=checkbox])').value='子任务';const testDir=storage.testFolder();
 const testFile=testDir+'\\结果 示例.txt';
 const cases=[addResult('https://example.com/report'),addResult(testDir),addResult(testFile),!addResult('javascript:void(0)'),!addResult(testDir+'\\missing.xyz')];
 $('editor').requestSubmit();
 document.querySelector('.assetCount').click();
 const types=links.map(x=>storage.openResult(x.path));
 $('links').firstChild.lastChild.click();$('dialog').close();
 const intact=tasks[0].links.length===3&&JSON.parse(storage.getItem(key))[0].links.length===3;
 
 document.querySelector('.child').click();$('results').value='本周记录';$('results').dispatchEvent(new Event('input'));
 $('next').click();$('prev').click();
 const startWeek=week;
 $('add').click();$('title').value='未排期测试';$('due').value='';$('editor').requestSubmit();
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
 document.querySelector('.assetCount').click();
 $('links').lastChild.lastChild.click();$('editor').requestSubmit();
 const removed=JSON.parse(storage.getItem(key))[0].links.length===2&&storage.classify(testFile)==='文件';
 document.querySelector('.assetCount').click();$('address').value=testFile;$('editor').requestSubmit();
 const restored=tasks[0].links.length===3;
 const row=document.querySelector('article');row.querySelector('.check').click();finished.click();const checked=document.querySelector('.done')!==null;document.querySelector('.done').click();todo.click();query.value='子任务';query.dispatchEvent(new Event('input'));return [cases,types,intact,persisted,removed,restored,sameWeek,nextWeek,previous,only,scheduled,moved,checked,prior,document.querySelectorAll('#board section').length,JSON.parse(storage.getItem(key))[0].subs[0][1],$('results').value,document.querySelector('.timer').textContent,document.body.scrollWidth,innerWidth,innerHeight,oldNote,document.querySelector('#report').offsetLeft,devicePixelRatio];
 }catch(err){return String(err)}})()");
 File.WriteAllText("test.log",result);
 }catch(Exception ex){Program.Error(ex);}Close();};
 web.NavigateToString(Encoding.UTF8.GetString(Program.Resource("html")));
 }catch(Exception ex){Program.Error(ex);Close();}
 }
}
