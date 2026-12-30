using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Collections.Generic;

class Cat : FrameworkElement {
 public int Mask;
 public bool Sleeping;
 public double Time,LookX,LookY,Heart;
 static readonly Brush ink=Paint("#59392F"),milk=Paint("#FFF9EB"),orange=Paint("#FFA550"),pink=Paint("#FFAD9B"),mint=Paint("#65D3B4");
 static Brush Paint(string hex){
  var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));b.Freeze();return b;
 }
 static readonly Pen edge=new Pen(ink,3.4){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
 static Dictionary<string,Geometry> paths=new Dictionary<string,Geometry>();
 DrawingContext g;
 void PathShape(string data,Brush fill,bool outline=true){
  Geometry geo;
  if(!paths.TryGetValue(data,out geo)){geo=Geometry.Parse(data);geo.Freeze();paths.Add(data,geo);}
  g.DrawGeometry(fill,outline?edge:null,geo);
 }
 void Oval(double x,double y,double rx,double ry,Brush fill,bool outline=false){
  g.DrawEllipse(fill,outline?edge:null,new Point(x,y),rx,ry);
 }
 void Move(double x,double y){g.PushTransform(new TranslateTransform(x,y));}
 static string[] messages={"看看远方吧","坐好，放松肩膀","动动小爪子","喝口水吧","起身走走吧","伸个懒腰","一起歇一会"};
 int ActionIndex(){
  if(Mask==0)return Sleeping?6:-1;
  var ids=new List<int>();
  for(int i=0;i<7;i++)if((Mask&(1<<i))!=0)ids.Add(i);
  return ids[(int)(Time/3)%ids.Count];
 }
 protected override void OnRender(DrawingContext dc){
  Draw(dc);
 }
 public void Draw(DrawingContext dc){
  g=dc;
  int a=ActionIndex();
  double wave=Math.Sin(Time*3),bounce=a==4?Math.Abs(Math.Sin(Time*5))*8:0;
  bool nap=a==6, happy=Heart>Time;
  if(Mask!=0||happy||nap){
   string msg=happy?"喜欢你呀":Mask==0?"Z z z":messages[a];
   g.DrawRoundedRectangle(milk,new Pen(ink,2),new Rect(26,3,148,31),15,15);
   PathShape("M93 32 L100 40 107 32",milk,false);
   var text=new FormattedText(msg,System.Globalization.CultureInfo.CurrentCulture,FlowDirection.LeftToRight,new Typeface("Microsoft YaHei UI"),15,ink,1.0);
   g.DrawText(text,new Point(100-text.Width/2,18-text.Height/2));
  }
  Oval(101,209,69,8,Paint("#30573321"));
  Move(0,Mask!=0||happy?6-bounce:-bounce);
  g.PushTransform(new RotateTransform(9*wave,134,186));
  PathShape("M128 184 Q160 193 166 165 C170 141 195 150 188 173 Q181 205 127 201Z",orange);
  PathShape("M168 164 Q177 169 188 168",null);
  g.Pop();
  Oval(100,169,46,39,orange,true);
  Oval(100,178,32,28,milk);
  Oval(73,200,19,10,milk,true);Oval(127,200,19,10,milk,true);
  Move(0,nap?20+wave:a==1?-5:a==5?3+wave*3:2*wave);
  g.PushTransform(new RotateTransform(a==5?wave*6:LookX*3,100,114));
  PathShape("M36 102 Q30 48 44 50 Q60 52 78 70 Q100 64 122 70 Q149 45 157 51 Q168 55 164 103 C187 155 142 165 100 165 C49 165 15 149 36 102Z",milk);
  PathShape("M37 101 Q32 50 44 52 Q60 54 78 72 Q72 98 37 101 M122 72 Q149 47 156 53 Q166 58 162 100 Q133 101 122 72",orange,false);
  PathShape("M44 86 L44 62 Q54 65 64 76Z M136 76 Q148 65 155 62 L155 86Z",pink,false);
  PathShape("M82 71 Q86 98 92 70 L98 69 Q102 108 107 69 L114 70 Q118 94 122 72 Q103 66 82 71",orange,false);
  foreach(int side in new[]{-1,1}){
   Move(100+side*31,118);
   Oval(side*11,15,11,5,pink);
   if(nap||happy||Time%4.3<.16)PathShape(happy?"M-8 1 Q0 -10 8 1":"M-8 0 Q0 7 8 0",null);
   else{
    Move(a==0?5*wave:LookX*4,a==0?-4:LookY*3);
    Oval(0,0,9,12,ink);Oval(-3,-4,3.7,4,Brushes.White);Oval(3,5,1.8,2,milk);g.Pop();
   }
   g.Pop();
  }
  PathShape("M91 132 Q95 138 100 131 Q105 138 109 132",null);
  Oval(100,127,4,3,ink);
  PathShape("M43 128 L24 125 M44 136 L27 140 M157 128 L176 125 M156 136 L173 140",null);
  g.Pop();g.Pop();
  if(a==3){
   Move(0,wave*3-6);
   Oval(120,167,12,10,mint,true);
   g.DrawRoundedRectangle(mint,edge,new Rect(80,151,40,35),8,8);
   Oval(100,152,19,4,milk,true);Oval(100,170,5,5,milk);g.Pop();
  }
  foreach(int side in new[]{-1,1}){
   bool up=a==5||a==2&&side==1;
   Move(100+side*(up?61:a==3?26:30),up?143+wave*9:nap?194:a==3?167:178);
   Oval(0,0,13,15,milk,true);
   if(up){Oval(0,3,6,5,pink);for(int i=-1;i<=1;i++)Oval(i*6,-5,2,2.6,pink);}
   g.Pop();
  }
  if(happy){
   Move(157,44+(Heart-Time)*9);
   PathShape("M0 7 C-22 -6 -6 -17 0 -8 C7 -17 22 -6 0 7Z",Paint("#FF6174"));
   g.Pop();
  }
  g.Pop();
 }
 public static void Preview(){
  var bitmap=new RenderTargetBitmap(800,440,96,96,PixelFormats.Pbgra32);
  var visual=new DrawingVisual();
  using(var dc=visual.RenderOpen()){
   dc.DrawRectangle(Paint("#E6F3EE"),null,new Rect(0,0,800,440));
   for(int i=0;i<8;i++){
    dc.PushTransform(new TranslateTransform(i%4*200,i/4*220));
    new Cat{Mask=i==0?0:1<<(i-1),Time=1.55}.Draw(dc);dc.Pop();
   }
  }
  bitmap.Render(visual);
  var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
  using(var stream=File.Create("preview.png"))png.Save(stream);
 }
}

class Pet : Window {
 public Cat cat=new Cat();
 public bool Enabled=true;
 public int Affection;
 readonly string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DeskRest-pet.txt");
 readonly DispatcherTimer animation=new DispatcherTimer();
 readonly System.Diagnostics.Stopwatch watch=System.Diagnostics.Stopwatch.StartNew();
 public Pet(Action settings,Action toggle,Action mode,Action exit){
  WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=Brushes.Transparent;
  ResizeMode=ResizeMode.NoResize;ShowInTaskbar=false;Topmost=true;ShowActivated=false;
  cat.Width=200;cat.Height=220;Content=new Viewbox{Child=cat};
  var area=SystemParameters.WorkArea;
  Width=180;Height=198;Left=area.Right-Width-26;Top=area.Bottom-Height-16;
  try{
   var data=Array.ConvertAll(File.ReadAllLines(file),int.Parse);
   if(data.Length==5 && data[1]>=130&&data[1]<=260){
    Enabled=data[0]!=0;Width=data[1];Height=Width*1.1;Left=data[2];Top=data[3];Affection=data[4];
    if(!Array.Exists(System.Windows.Forms.Screen.AllScreens,s=>s.WorkingArea.Contains((int)(Left+Width/2),(int)(Top+Height/2)))){
     Left=area.Right-Width;Top=area.Bottom-Height;
    }
   }
  }catch(IOException){}catch(FormatException){}catch(OverflowException){}catch(UnauthorizedAccessException){}
  var menu=new ContextMenu();
  var score=new MenuItem{IsEnabled=false};menu.Items.Add(score);
  menu.Opened+=delegate{score.Header="橘子  ·  好感度 "+Affection;};
  Add(menu,"提醒设置",settings);
  foreach(int size in new[]{130,180,240}){
   int w=size;
   Add(menu,"大小  "+w,delegate{Top+=Height-w*1.1;Left+=Width-w;Width=w;Height=w*1.1;Save();});
  }
  Add(menu,"暂停 / 继续",toggle);Add(menu,"切换普通模式",mode);Add(menu,"退出",exit);
  ContextMenu=menu;
  Point start=new Point();bool held=false;
  MouseLeftButtonDown+=(o,e)=>{
   if(e.ClickCount==2){settings();return;}
   start=e.GetPosition(this);held=true;CaptureMouse();
  };
  MouseMove+=(o,e)=>{
   if(held&&e.LeftButton==MouseButtonState.Pressed&&(e.GetPosition(this)-start).Length>5){
    held=false;ReleaseMouseCapture();DragMove();Save();
   }
  };
  MouseLeftButtonUp+=delegate{if(held){held=false;ReleaseMouseCapture();cat.Heart=cat.Time+1.8;}};
  animation.Interval=TimeSpan.FromMilliseconds(50);
  animation.Tick+=delegate{
   cat.Time=watch.Elapsed.TotalSeconds;
   var pt=Mouse.GetPosition(cat);
   cat.LookX=Math.Tanh((pt.X-100)/150);cat.LookY=Math.Tanh((pt.Y-115)/150);
   cat.InvalidateVisual();
  };
  IsVisibleChanged+=delegate{animation.IsEnabled=IsVisible;};
  Closing+=(o,e)=>{if(!closing){e.Cancel=true;Dispatcher.BeginInvoke(mode);}};
 }
 bool closing;
 public void Shutdown(){closing=true;animation.Stop();Close();}
 public void Save(){
  try{File.WriteAllLines(file,new[]{Enabled?"1":"0",((int)Width).ToString(),((int)Left).ToString(),((int)Top).ToString(),Affection.ToString()});}
  catch(IOException){}catch(UnauthorizedAccessException){}
 }
 static void Add(ContextMenu menu,string title,Action action){
  var item=new MenuItem{Header=title};item.Click+=delegate{action();};menu.Items.Add(item);
 }
}
