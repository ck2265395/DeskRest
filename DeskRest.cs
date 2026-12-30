using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

class Schedule {
 public int[] minutes={20,40,40,60,60,60,120};
 public int[] left;
 public int pending,delay;
 public void Reset(){left=minutes.Select(x=>x*60).ToArray(); pending=delay=0;}
 public bool Tick(){
  if(delay>0) delay--;
  for(int i=0;i<left.Length;i++){
   if(--left[i]==0){pending|=1<<i;left[i]=minutes[i]*60;}
  }
  return pending!=0 && delay==0;
 }
}
class DeskRest:Form {
 static string[] names={"护眼","坐姿","手腕","喝水","久坐","肩颈","深度休息"};
 static string[] tips={"望向 6 米外至少 20 秒，轻轻眨眼","双脚着地，靠好椅背，放松肩膀","放下鼠标，伸展手指和手腕","按需喝几口水","起身走动 3～5 分钟，活动脚踝","轻轻收下巴，缓慢绕肩","离开屏幕 5～10 分钟，缓慢呼吸，按需如厕"};
 Schedule s=new Schedule();
 NotifyIcon tray=new NotifyIcon();
 NumericUpDown[] inputs=new NumericUpDown[7];
 Label status;
 Button pause,mode;
 Pet pet;
 void ChangeMode(){
  pet.Enabled=!pet.Enabled;pet.Save();UpdatePet();
 }
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window,out Rectangle rect);
 [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr w,System.Text.StringBuilder name,int size);
 static bool FullScreen(){
  IntPtr window=GetForegroundWindow();
  Rectangle rect;
  if(window==IntPtr.Zero||window==GetShellWindow()||!GetWindowRect(window,out rect))return false;
  var name=new System.Text.StringBuilder(256);
  GetClassName(window,name,256);
  if(name.ToString()=="WorkerW"||name.ToString()=="Progman")return false;
  var screen=Screen.FromHandle(window).Bounds;
  // Win32 RECT stores right and bottom in the last two fields.
  return rect.X==screen.Left&&rect.Y==screen.Top&&rect.Width==screen.Right&&rect.Height==screen.Bottom;
 }
 bool fullscreen;
 void UpdatePet(){
  mode.Text=pet.Enabled?"隐藏小猫":"显示小猫";
  if(pet.Enabled&&!fullscreen&&!pet.IsVisible)pet.Show();
  if((!pet.Enabled||fullscreen)&&pet.IsVisible)pet.Hide();
 }
 Timer timer=new Timer();
 Form popup;
 bool paused,quit;
 string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DeskRest-minutes.txt");
 Color green=Color.FromArgb(21,107,85);
 [StructLayout(LayoutKind.Sequential)] struct Last {public uint size,time;}
 [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref Last info);
 static bool Idle(){
  Last info=new Last{size=8};
  return GetLastInputInfo(ref info) && unchecked((uint)Environment.TickCount-info.time)>=300000;
 }
 static Label Caption(Form f,string t,int x,int y,int w,int h,float size){
  Label l=new Label{Text=t,Bounds=new Rectangle(x,y,w,h),Font=new Font("Microsoft YaHei UI",size),ForeColor=Color.FromArgb(28,60,55),TextAlign=ContentAlignment.MiddleLeft};
  f.Controls.Add(l);return l;
 }
 Button Btn(Form f,string t,int x,int y,int w,Action act){
  Button b=new Button{Text=t,Bounds=new Rectangle(x,y,w,38),FlatStyle=FlatStyle.Flat,BackColor=green,ForeColor=Color.White,Cursor=Cursors.Hand};
  b.FlatAppearance.BorderSize=0;b.Click+=delegate{act();};f.Controls.Add(b);return b;
 }
 RestSession rest;
 CheckBox focus=new CheckBox{Text="全屏休息",Bounds=new Rectangle(24,475,105,35)};
 NumericUpDown seconds=new NumericUpDown{Bounds=new Rectangle(132,480,76,30),Minimum=20,Maximum=900,Value=60};
 int restSeconds;
 void BeginRest(int mask,bool preview){
  if(rest!=null)return;
  timer.Stop();Dismiss();pet.Hide();
  var lines=Enumerable.Range(0,7).Where(i=>(mask&(1<<i))!=0).Select(i=>names[i]+"  ·  "+tips[i]).ToArray();
  rest=new RestSession(preview?(int)seconds.Value:restSeconds,completed=>{
   rest=null;
   if(!preview){
    s.pending=s.delay=0;
    if(completed&&pet.Enabled){pet.Affection++;pet.Save();}
   }
   if(!quit){UpdatePet();RefreshStatus();timer.Start();}
  });
  try{rest.Start(lines,preview);}
  catch(Exception ex){if(rest!=null)rest.End(false);MessageBox.Show(ex.Message);}
 }
 public DeskRest(){
  Text="歇一会 · 办公提醒";Font=new Font("Microsoft YaHei UI",10);
  ClientSize=new Size(454,596);StartPosition=FormStartPosition.CenterScreen;
  FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
  BackColor=Color.FromArgb(244,249,246);
  try{
   var values=File.ReadAllLines(file).Select(int.Parse).ToArray();
   if(values.Length>=7 && values.Take(7).All(x=>x>=1&&x<=480))s.minutes=values.Take(7).ToArray();
   if(values.Length==8 && values[7]>=20 && values[7]<=900){
    focus.Checked=true;seconds.Value=restSeconds=values[7];
   }
  }catch(Exception){}
  s.Reset();
  Caption(this,"歇一会",24,13,220,42,20);
  pause=Btn(this,"暂停",328,20,102,Toggle);
  status=Caption(this,"",24,62,415,40,13);status.ForeColor=green;
  Caption(this,"提醒项目                              间隔（分钟）",25,110,400,30,10);
  for(int i=0;i<7;i++){
   int y=148+i*38;
   Caption(this,names[i],25,y,150,30,11);
   var n=new NumericUpDown{Minimum=1,Maximum=480,Value=s.minutes[i],Bounds=new Rectangle(255,y,174,30)};
   Controls.Add(n);inputs[i]=n;
  }
  Btn(this,"保存并重新计时",24,422,197,PreviewSave);
  Btn(this,"预览全部提醒",233,422,197,()=>ShowTips(127,true));
  Controls.Add(focus);Controls.Add(seconds);
  Caption(this,"秒",216,474,44,36,10);
  Btn(this,"预览全屏休息",270,474,157,()=>BeginRest(127,true));
  Caption(this,"勾选后点击保存。连续答对两题可提前结束，Esc 紧急退出。\n关闭窗口后在托盘运行，右键图标可退出。",24,520,413,64,9);
  pet=new Pet(Open,Toggle,ChangeMode,delegate{quit=true;Close();});
  mode=Btn(this,"小猫",210,20,108,ChangeMode);
  Shown+=delegate{UpdatePet();};
  tray.Icon=Icon=SystemIcons.Information;
  tray.DoubleClick+=delegate{Open();};
  var menu=new ContextMenuStrip();
  menu.Items.Add("打开歇一会",null,delegate{Open();});
  menu.Items.Add("暂停 / 继续",null,delegate{Toggle();});
  menu.Items.Add("显示 / 隐藏小猫",null,delegate{ChangeMode();});
  menu.Items.Add("退出",null,delegate{quit=true;Close();});
  tray.ContextMenuStrip=menu;tray.Visible=true;
  FormClosing+=delegate(object sender,FormClosingEventArgs e){
   if(!quit && e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();}
   else {quit=true;timer.Stop();if(rest!=null)rest.End(false);Dismiss();pet.Shutdown();tray.Dispose();}
  };
  timer.Interval=1000;timer.Tick+=delegate{
   bool hide=pet.Enabled&&FullScreen();
   if(hide!=fullscreen){
    fullscreen=hide;
    if(hide)Dismiss();
    UpdatePet();
   }
   pet.cat.Sleeping=Idle()||paused;
   if(!paused){
    if(Idle()){s.Reset();Dismiss();}
    else if(s.Tick()&&(!fullscreen||restSeconds>0)){
     if(restSeconds>0){BeginRest(s.pending,false);return;}
     if(popup==null)ShowTips(s.pending,false);
     else if((int)popup.Tag!=0 && (int)popup.Tag!=s.pending){Dismiss();ShowTips(s.pending,false);}
    }
   }
   RefreshStatus();
  };timer.Start();RefreshStatus();
 }
 void Open(){Show();WindowState=FormWindowState.Normal;Activate();}
 void Dismiss(){pet.cat.Mask=0;if(popup!=null){var p=popup;popup=null;p.Dispose();}}
 void Toggle(){paused=!paused;if(paused)Dismiss();pause.Text=paused?"继续":"暂停";RefreshStatus();}
 void PreviewSave(){
  var a=inputs.Select(n=>(int)n.Value).ToArray();
  int duration=focus.Checked?(int)seconds.Value:0;
  try{File.WriteAllLines(file,(duration>0?a.Concat(new[]{duration}):a).Select(x=>x.ToString()).ToArray());}
  catch(Exception ex){MessageBox.Show(ex.Message);return;}
  restSeconds=duration;Dismiss();s.minutes=a;s.Reset();RefreshStatus();
 }
 void RefreshStatus(){
  int t=s.delay>0?Math.Min(s.delay,s.left.Min()):s.left.Min();
  string msg=paused?"已暂停":s.pending!=0&&s.delay==0?"有提醒待处理":"下次提醒   "+(t/60).ToString("00")+":"+(t%60).ToString("00");
  status.Text=msg;tray.Text="歇一会 · "+msg;
 }
 void ShowTips(int mask,bool preview){
  if(popup!=null){popup.Activate();return;}
  int count=Enumerable.Range(0,7).Count(i=>(mask&(1<<i))!=0);
  int h=133+count*42;
  var p=new Form{Text=preview?"提醒预览":"歇一会",Tag=preview?0:mask,Font=Font,BackColor=BackColor,TopMost=true,FormBorderStyle=FormBorderStyle.FixedToolWindow,StartPosition=FormStartPosition.Manual,ClientSize=new Size(470,h)};
  popup=p;pet.cat.Mask=mask;
  var r=Screen.FromPoint(Cursor.Position).WorkingArea;
  p.Location=new Point(r.Right-p.Width-16,r.Bottom-p.Height-16);
  if(pet.IsVisible){
   var bounds=Screen.FromPoint(new Point((int)pet.Left,(int)pet.Top)).WorkingArea;
   int x=(int)pet.Left-p.Width-8;
   if(x<bounds.Left)x=(int)(pet.Left+pet.Width)+8;
   p.Location=new Point(Math.Max(bounds.Left,Math.Min(x,bounds.Right-p.Width)),Math.Max(bounds.Top,Math.Min((int)(pet.Top+pet.Height)-p.Height,bounds.Bottom-p.Height)));
  }
  Caption(p,preview?"提醒预览":"现在，歇一会",20,9,410,42,17);
  int y=56;
  for(int i=0;i<7;i++)if((mask&(1<<i))!=0){
   Caption(p,names[i],20,y,82,40,10).ForeColor=green;
   Caption(p,tips[i],103,y,360,40,10);y+=42;
  }
  Btn(p,preview?"关闭预览":"完成",20,h-57,205,()=>{if(!preview){s.pending=s.delay=0;if(pet.Enabled){pet.Affection++;pet.cat.Heart=pet.cat.Time+2;pet.Save();}}Dismiss();RefreshStatus();});
  p.FormClosing+=delegate{pet.cat.Mask=0;if(!preview)s.delay=300;popup=null;};
  if(!preview)Btn(p,"5 分钟后提醒",239,h-57,209,()=>p.Close());
  p.Show();
 }
 [STAThread] static void Main(string[] args){
  if(args.Length>0&&args[0]=="preview"){Cat.Preview();return;}
  if(args.Length>0&&args[0]=="test"){
   RestSession.Test();var a=new Schedule();a.Reset();
   int[] expected={1,7,57,7,1,127};
   foreach(int mask in expected){
    for(int j=1;j<1200;j++)if(a.Tick())throw new Exception();
    if(!a.Tick()||a.pending!=mask)throw new Exception();a.pending=0;
   }
   a.pending=1;a.delay=300;
   for(int j=1;j<300;j++)if(a.Tick())throw new Exception();
   if(!a.Tick())throw new Exception();
   return;
  }
  if(args.Length>0&&args[0]=="smoke"){
   Application.EnableVisualStyles();
   new RestSession(60,ok=>{if(!ok)throw new Exception("quiz");}).Start(tips,true,true);
   using(var f=new DeskRest()){
    f.timer.Stop();f.pet.Enabled=true;f.UpdatePet();f.pet.UpdateLayout();
    f.ShowTips(127,true);f.popup.Close();
    f.s.pending=7;f.ShowTips(7,false);f.popup.Close();
    if(f.s.delay!=300 || f.popup!=null)Environment.Exit(2);
    f.Toggle();f.Toggle();f.pet.Shutdown();f.tray.Dispose();
   }
   return;
  }
  bool first;
  using(var m=new System.Threading.Mutex(true,"Local\\DeskRestOfficeTimer",out first)){
   if(!first){MessageBox.Show("歇一会已运行。如需切换版本，请先右键托盘中的蓝色信息图标，选择退出，再启动新版。");return;}
   Application.EnableVisualStyles();Application.Run(new DeskRest());
  }
 }
}
