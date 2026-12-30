using System;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Diagnostics;

sealed class Challenge {
 static readonly Random rng=new Random();
 public readonly string Question;
 public readonly int Answer;
 public Challenge(){
  int a=rng.Next(23,84),b=rng.Next(12,39),c=rng.Next(11,37);
  switch(rng.Next(3)){
   case 0:
    Question=string.Format("{0} × {1} − {2} × 7 = ?",a,b,c);
    Answer=a*b-c*7;break;
   case 1:
    Question=string.Format("若 {0} × x + {1} = {2}，求 x",b,c,a*b+c);
    Answer=a;break;
   default:
    Question=string.Format("从 {0} 到 {1}，所有整数的和是多少？",a,a+b);
    Answer=(2*a+b)*(b+1)/2;break;
  }
 }
 public bool Matches(string value){
  int n;return int.TryParse(value,out n)&&n==Answer;
 }
}

sealed class Quiz {
 public Challenge Current=new Challenge();
 public int Solved;
 public bool Submit(string value){
  if(!Current.Matches(value)){Solved=0;return false;}
  Current=new Challenge();
  return ++Solved==2;
 }
}
sealed class RestSession {
 readonly List<Form> screens=new List<Form>();
 readonly Timer timer=new Timer{Interval=200};
 readonly Stopwatch clock=new Stopwatch();
 readonly int duration;
 readonly Action<bool> finished;
 readonly List<Action<int>> refresh=new List<Action<int>>();
 bool ended;
 public RestSession(int seconds,Action<bool> onEnd){
  duration=seconds;finished=onEnd;
  timer.Tick+=delegate{Update(clock.Elapsed.TotalSeconds);};
 }
 public void Update(double elapsed){
  if(ended)return;
  int left=duration-(int)elapsed;
  if(left<=0){End(true);return;}
  foreach(var render in refresh)render(left);
 }
 public void End(bool completed){
  if(ended)return;
  ended=true;timer.Dispose();
  foreach(var f in screens)f.Dispose();
  finished(completed);
 }
 public void Start(string[] prompts,bool preview,bool smoke=false){
  var active=Screen.FromPoint(Cursor.Position);
  foreach(var screen in Screen.AllScreens){
   if(smoke&&!screen.Primary)continue;
   var f=new Form{Text="歇一会 · 专注休息",FormBorderStyle=FormBorderStyle.None,
    StartPosition=FormStartPosition.Manual,Bounds=smoke?new Rectangle(40,40,600,510):screen.Bounds,TopMost=!smoke,
    BackColor=Color.FromArgb(15,49,47),KeyPreview=true,ShowInTaskbar=screen.Primary};
   screens.Add(f);
   f.FormClosed+=delegate{End(false);};
   f.KeyDown+=(o,e)=>{if(e.KeyCode==Keys.Escape)End(false);};
   f.AutoScroll=true;
   var card=new Panel{Size=new Size(580,500),Left=Math.Max(0,(f.Width-580)/2),Top=Math.Max(0,(f.Height-500)/2)};
   f.Controls.Add(card);
   LabelText(card,preview?"预览   /   专注休息":"歇一会   /   专注休息",0,38,14);
   var time=LabelText(card,"",40,116,60);
   var tip=LabelText(card,"",164,68,16);
   var track=new Panel{Left=80,Top=154,Width=420,Height=4,BackColor=Color.FromArgb(54,88,83)};
   var bar=new Panel{Height=4,BackColor=Color.FromArgb(138,230,190)};
   track.Controls.Add(bar);card.Controls.Add(track);
   refresh.Add(left=>{
    time.Text=string.Format("{0:00}:{1:00}",left/60,left%60);
    bar.Width=420*left/duration;
    tip.Text=prompts[((duration-left)/5)%prompts.Length];
   });
   var info=LabelText(card,"时间到自动恢复，也可以连续答对 2 题提前结束",234,42,11);
   var question=LabelText(card,"",280,52,15);
   var input=new TextBox{Bounds=new Rectangle(132,343,168,40),Font=new Font("Microsoft YaHei UI",16),MaxLength=9,Visible=false,TextAlign=HorizontalAlignment.Center};
   card.Controls.Add(input);
   var button=new Button{Text="挑战提前结束",Bounds=new Rectangle(180,342,220,42),BackColor=bar.BackColor,ForeColor=f.BackColor,FlatStyle=FlatStyle.Flat,Font=new Font("Microsoft YaHei UI",11)};
   card.Controls.Add(button);
   Quiz quiz=null;
   button.Click+=delegate{
    if(quiz==null){
     quiz=new Quiz();
     button.Left=314;button.Width=134;button.Text="提交答案";input.Visible=true;
     f.AcceptButton=button;
    }else{
     if(quiz.Submit(input.Text)){End(true);return;}
     if(quiz.Solved==0){
      info.Text="答案有误，进度重置。可重试或等待倒计时结束";
      input.SelectAll();input.Focus();return;
     }

    }
    question.Text=quiz.Current.Question;
    info.Text="第 "+(quiz.Solved+1)+" / 2 题    ·    输入整数后按回车";
    input.Clear();input.Focus();
   };
   LabelText(card,"紧急退出请按 Esc",433,45,10);
   f.Show();
   if(smoke){
    button.PerformClick();
    input.Text=quiz.Current.Answer.ToString();button.PerformClick();
    if(quiz.Solved!=1)throw new Exception("UI progress");
    input.Text=quiz.Current.Answer.ToString();button.PerformClick();
    if(!ended)throw new Exception("UI finish");
    return;
   }
   if(screen.DeviceName==active.DeviceName)f.Activate();
  }
  Update(0);clock.Start();timer.Start();
 }
 static Label LabelText(Control card,string text,int y,int h,int size){
  var l=new Label{Bounds=new Rectangle(0,y,580,h),Text=text,TextAlign=ContentAlignment.MiddleCenter,
   ForeColor=size>=15?Color.White:Color.FromArgb(169,221,202),Font=new Font("Microsoft YaHei UI",size)};
  card.Controls.Add(l);return l;
 }
 public static void Test(){
  for(int i=0;i<500;i++){
   var q=new Challenge();
   if(!q.Matches(q.Answer.ToString())||q.Matches("")||q.Matches((q.Answer+1).ToString()))throw new Exception("answer");
  }
  var quiz=new Quiz();
  if(quiz.Submit(quiz.Current.Answer.ToString())||quiz.Submit("bad")||quiz.Solved!=0||
     quiz.Submit(quiz.Current.Answer.ToString())||!quiz.Submit(quiz.Current.Answer.ToString()))throw new Exception("quiz");
  int done=0;var session=new RestSession(60,ok=>done+=ok?1:10);
  session.Update(59.9);if(done!=0)throw new Exception("early");
  session.Update(60);session.End(false);if(done!=1)throw new Exception("timeout");
 }
}
