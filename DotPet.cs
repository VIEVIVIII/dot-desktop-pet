
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Threading;
using System.Runtime.InteropServices;
class DotPet: Form {
 [StructLayout(LayoutKind.Sequential)] struct PT{public int x,y;public PT(int a,int b){x=a;y=b;}}
 [StructLayout(LayoutKind.Sequential)] struct SZ{public int x,y;public SZ(int a,int b){x=a;y=b;}}
 [StructLayout(LayoutKind.Sequential,Pack=1)] struct BLEND{public byte op,flags,alpha,format;}
 [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
 [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h,IntPtr dc);
 [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
 [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
 [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
 [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
 [DllImport("user32.dll",SetLastError=true)] static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dst,ref PT dstpos,ref SZ size,IntPtr src,ref PT srcpos,int key,ref BLEND blend,int flags);
 protected override CreateParams CreateParams{get{CreateParams p=base.CreateParams;p.ExStyle|=0x80000|0x80;return p;}}
 System.Windows.Forms.Timer timer; int tick,giggle,direction=-1;bool wandering=true,dragging,moved;Point down,initial;Bitmap shell; int dock=0; float dockPose=0,bottomPose=0;

 string taskTag="Focus"; DateTime due; TimeSpan remaining=TimeSpan.Zero;bool active=false,paused=false,finished=false;
 ToolStripMenuItem toggleTimer,clearTimer;
  float petScale=1f;
 readonly float[] sizeScales={.55f,.70f,.85f,1f};
 ToolStripMenuItem[] sizeItems=new ToolStripMenuItem[4];
 string sizePath=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"DotDesktopPet","Size.txt");
 int sizeLevel=3;
 int Px(float n){return (int)Math.Round(n*petScale);}
 Size PanelSize(bool expanded){return new Size(Px(119),Px(expanded?157:120));}
 void LoadSize(){try{int v;if(System.IO.File.Exists(sizePath)&&int.TryParse(System.IO.File.ReadAllText(sizePath),out v)&&v>=0&&v<4)sizeLevel=v;}catch{}petScale=sizeScales[sizeLevel];}
 void SetSizeLevel(int i){
  Rectangle a=Screen.FromControl(this).WorkingArea;int cx=Left+Width/2,cy=Top+Height/2;
  sizeLevel=i;petScale=sizeScales[i];ClientSize=PanelSize(active||finished);
  Left=dock==-1?a.Left:dock==1?a.Right-Width:Math.Max(a.Left,Math.Min(a.Right-Width,cx-Width/2));
  Top=dock==2?a.Bottom-Height:Math.Max(a.Top,Math.Min(a.Bottom-Height,cy-Height/2));
  for(int n=0;n<4;n++)sizeItems[n].Checked=(n==i);
  try{System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(sizePath));System.IO.File.WriteAllText(sizePath,i.ToString());}catch{}
  SaveDock();PositionBubble();Render();
 }
 void AddSizeMenu(ContextMenuStrip menu){
  var item=new ToolStripMenuItem("大小");string[] labels={"迷你 · 55%","小 · 70%","中 · 85%","大 · 100%"};
  for(int i=0;i<4;i++){int v=i;var o=new ToolStripMenuItem(labels[i]);o.Checked=i==sizeLevel;o.Click+=(s,e)=>SetSizeLevel(v);sizeItems[i]=o;item.DropDownItems.Add(o);}menu.Items.Add(item);
 }
 void ResizePanel(bool expanded){
  int h=expanded?157:120;Rectangle area=Screen.FromControl(this).WorkingArea;
  ClientSize=PanelSize(expanded);if(dock==-1)Left=area.Left;else if(dock==1)Left=area.Right-Width;else Left=Math.Max(area.Left,Math.Min(area.Right-Width,Left));if(dock==2)Top=area.Bottom-Height;else if(Top+Height>area.Bottom)Top=area.Bottom-Height-5;
 }
 void OpenTimer(){
  using(Form dialog=new Form()){
   dialog.Text="Dot · 计时器";dialog.ClientSize=new Size(305,180);dialog.FormBorderStyle=FormBorderStyle.FixedDialog;dialog.MaximizeBox=false;dialog.MinimizeBox=false;dialog.ShowInTaskbar=false;dialog.StartPosition=FormStartPosition.CenterScreen;dialog.TopMost=true;dialog.BackColor=Color.White;dialog.Font=new Font("Microsoft YaHei UI",10);
   var l=new Label{Text="任务标签 / Tag",Left=16,Top=15,Width=270};
   var tag=new TextBox{Left=16,Top=43,Width=270,MaxLength=45,Text=taskTag=="Focus"?"":taskTag};
   var l2=new Label{Text="分钟",Left=16,Top=83,Width=85};
   var mins=new NumericUpDown{Left=103,Top=80,Width=100,Minimum=1,Maximum=720,Value=25};
   var ok=new Button{Text="开始计时",Left=16,Top=124,Width=132,Height=36,DialogResult=DialogResult.OK};
   var cancel=new Button{Text="取消",Left=154,Top=124,Width=132,Height=36,DialogResult=DialogResult.Cancel};
   dialog.Controls.AddRange(new Control[]{l,tag,l2,mins,ok,cancel});dialog.AcceptButton=ok;dialog.CancelButton=cancel;
   if(dialog.ShowDialog()!=DialogResult.OK)return;
   taskTag=String.IsNullOrWhiteSpace(tag.Text)?"Focus":tag.Text.Trim();remaining=TimeSpan.FromMinutes((double)mins.Value);due=DateTime.UtcNow+remaining;active=true;paused=false;finished=false;toggleTimer.Text="暂停计时";toggleTimer.Enabled=true;clearTimer.Enabled=true;ResizePanel(true);Render();
  }
 }
 void PauseTimer(){
  if(!active)return;
  if(paused){due=DateTime.UtcNow+remaining;paused=false;toggleTimer.Text="暂停计时";}
  else {remaining=due-DateTime.UtcNow;paused=true;toggleTimer.Text="继续计时";}
  Render();
 }
 void ClearTimer(){active=false;paused=false;finished=false;remaining=TimeSpan.Zero;toggleTimer.Enabled=false;clearTimer.Enabled=false;ResizePanel(false);Render();}
 void UpdateCountdown(){if(active&&!paused){remaining=due-DateTime.UtcNow;if(remaining.TotalSeconds<=0){remaining=TimeSpan.Zero;active=false;finished=true;giggle=32;toggleTimer.Enabled=false;clearTimer.Enabled=true;}}}
 void DrawTimer(Graphics g){
  if(!active&&!finished)return;g.ResetTransform();g.ScaleTransform(petScale,petScale);if(dock==2)g.TranslateTransform(0,-108);g.SmoothingMode=SmoothingMode.AntiAlias;
  using(GraphicsPath p=new GraphicsPath()){p.AddArc(4,114,16,16,180,90);p.AddArc(99,114,16,16,270,90);p.AddArc(99,139,16,16,0,90);p.AddArc(4,139,16,16,90,90);p.CloseFigure();
   using(Brush bg=new SolidBrush(Color.FromArgb(225,30,34,40)))g.FillPath(bg,p);
  }
  var seconds=Math.Max(0,(int)Math.Ceiling(remaining.TotalSeconds));string t=finished?"完成":(seconds/60).ToString("00")+":"+(seconds%60).ToString("00")+(paused?" Ⅱ":"");
  using(Font f=new Font("Microsoft YaHei UI",8.3f))using(Font big=new Font("Segoe UI",11f,FontStyle.Regular))
  using(Brush fg=new SolidBrush(Color.White))using(Brush soft=new SolidBrush(Color.FromArgb(205,216,226,235)))
  using(StringFormat fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap}){
   g.DrawString(taskTag,f,soft,new RectangleF(9,115,101,16),fmt);g.DrawString(t,big,fg,new RectangleF(9,132,101,20),fmt);
  }
 }


 class Reminder { public string Text="";public DateTime Date;public int Start,End=-1;public bool Daily;public string LastStart="",LastEnd=""; public override string ToString(){return (Daily?"每天 ":Date.ToString("MM/dd "))+TimeSpan.FromMinutes(Start).ToString(@"hh\:mm")+(End>=0?"–"+TimeSpan.FromMinutes(End).ToString(@"hh\:mm"):"")+"　"+Text;}}
 System.Collections.Generic.List<Reminder> reminders=new System.Collections.Generic.List<Reminder>();
 string reminderPath=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"DotDesktopPet","Reminders.txt");
 Form bubble;DateTime bubbleUntil;int lastCheck=-1;
 string Encode(string t){return Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(t??""));}
 string Decode(string t){return System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(t));}
 void LoadReminders(){try{if(!System.IO.File.Exists(reminderPath))return;foreach(string line in System.IO.File.ReadAllLines(reminderPath)){try{var a=line.Split('|');if(a.Length!=7)continue;reminders.Add(new Reminder{Date=DateTime.ParseExact(a[0],"yyyyMMdd",null),Start=int.Parse(a[1]),End=int.Parse(a[2]),Daily=a[3]=="1",Text=Decode(a[4]),LastStart=a[5],LastEnd=a[6]});}catch{}}}catch{}}
 bool SaveReminders(){try{System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(reminderPath));var a=new System.Collections.Generic.List<string>();foreach(Reminder r in reminders)a.Add(r.Date.ToString("yyyyMMdd")+"|"+r.Start+"|"+r.End+"|"+(r.Daily?"1":"0")+"|"+Encode(r.Text)+"|"+r.LastStart+"|"+r.LastEnd);System.IO.File.WriteAllLines(reminderPath,a.ToArray());return true;}catch{return false;}}
 void OpenReminders(){
 using(Form d=new Form()){
 d.Text="Dot · 日程";d.ClientSize=new Size(475,375);d.FormBorderStyle=FormBorderStyle.FixedDialog;d.MaximizeBox=false;d.MinimizeBox=false;d.ShowInTaskbar=false;d.StartPosition=FormStartPosition.CenterScreen;d.TopMost=true;d.BackColor=Color.White;d.Font=new Font("Microsoft YaHei UI",9);
 var list=new ListBox{Left=16,Top=16,Width=442,Height=102};var msg=new TextBox{Left=16,Top=147,Width=442,Height=46,Multiline=true,MaxLength=240};
 var date=new DateTimePicker{Left=16,Top=222,Width=134,Format=DateTimePickerFormat.Short,Value=DateTime.Today};
 var start=new DateTimePicker{Left=170,Top=222,Width=114,Format=DateTimePickerFormat.Custom,CustomFormat="HH:mm",ShowUpDown=true,Value=DateTime.Today.AddHours(23).AddMinutes(30)};
 var end=new DateTimePicker{Left=326,Top=222,Width=132,Format=DateTimePickerFormat.Custom,CustomFormat="HH:mm",ShowUpDown=true,Value=DateTime.Today.AddHours(20),Enabled=false};
 var daily=new CheckBox{Text="每天重复",Left=16,Top=262,Width=132,Checked=true};var hasEnd=new CheckBox{Text="结束时也提醒",Left=170,Top=262,Width=168};
 daily.CheckedChanged+=(s,e)=>date.Enabled=!daily.Checked;date.Enabled=false;hasEnd.CheckedChanged+=(s,e)=>end.Enabled=hasEnd.Checked;
 var add=new Button{Text="新增",Left=16,Top=307,Width=104,Height=35};var edit=new Button{Text="保存修改",Left=128,Top=307,Width=104,Height=35};var del=new Button{Text="删除所选",Left=240,Top=307,Width=104,Height=35};var close=new Button{Text="关闭",Left=352,Top=307,Width=104,Height=35};
 Action refresh=()=>{list.Items.Clear();foreach(Reminder r in reminders)list.Items.Add(r);};refresh();
 list.SelectedIndexChanged+=(s,e)=>{var r=list.SelectedItem as Reminder;if(r==null)return;msg.Text=r.Text;date.Value=r.Date;start.Value=DateTime.Today.AddMinutes(r.Start);daily.Checked=r.Daily;hasEnd.Checked=r.End>=0;if(r.End>=0)end.Value=DateTime.Today.AddMinutes(r.End);};
 Func<Reminder> read=()=>{if(String.IsNullOrWhiteSpace(msg.Text)){MessageBox.Show(d,"请先写要提醒的话。");return null;}return new Reminder{Text=msg.Text.Trim(),Date=date.Value.Date,Daily=daily.Checked,Start=start.Value.Hour*60+start.Value.Minute,End=hasEnd.Checked?end.Value.Hour*60+end.Value.Minute:-1};};
 add.Click+=(s,e)=>{var r=read();if(r==null)return;if(r.End==r.Start){MessageBox.Show(d,"起止时间请不要相同。");return;}reminders.Add(r);if(!SaveReminders()){reminders.Remove(r);MessageBox.Show(d,"没有保存成功。");}refresh();};
 edit.Click+=(s,e)=>{int i=list.SelectedIndex;if(i<0)return;var r=read();if(r==null)return;if(r.End==r.Start){MessageBox.Show(d,"起止时间请不要相同。");return;}var prev=reminders[i];reminders[i]=r;if(!SaveReminders()){reminders[i]=prev;MessageBox.Show(d,"没有保存成功。");}refresh();};
 del.Click+=(s,e)=>{int i=list.SelectedIndex;if(i<0)return;var r=reminders[i];reminders.RemoveAt(i);if(!SaveReminders()){reminders.Insert(i,r);MessageBox.Show(d,"没有保存成功。");}refresh();};
 close.Click+=(s,e)=>d.Close();
 d.Controls.AddRange(new Control[]{list,msg,date,start,end,daily,hasEnd,add,edit,del,close,new Label{Text="想让我说什么？",Left=16,Top=124,Width=400},new Label{Text="日期（仅一次）",Left=16,Top=198,Width=148},new Label{Text="开始时间",Left=170,Top=198,Width=140},new Label{Text="结束时间（可跨午夜）",Left=310,Top=198,Width=152},new Label{Text="提醒保存在本机；桌宠运行时才会出现。",Left=16,Top=350,Width=440}});
 d.ShowDialog();
 }
 }

 class BubbleForm:Form {
  readonly string message;bool light;DateTime lastTheme=DateTime.MinValue;
  protected override bool ShowWithoutActivation{get{return true;}}
  protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08000000|0x80|0x80000;return p;}}
  public BubbleForm(string text){message=text;Tag=text;Text="Dot";FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;StartPosition=FormStartPosition.Manual;
   using(Font f=new Font("Microsoft YaHei UI",10.5f)){
    Size natural=TextRenderer.MeasureText(text,f,new Size(270,200),TextFormatFlags.WordBreak|TextFormatFlags.NoPadding);
    ClientSize=new Size(Math.Max(70,Math.Min(304,natural.Width+36)),Math.Max(39,Math.Min(220,natural.Height+24)));
   }
   Click+=(s,e)=>Close();Shown+=(s,e)=>RefreshTheme(true);
  }
  bool SystemLight(){try{return Convert.ToInt32(Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",0))==1;}catch{return false;}}
  public void RefreshTheme(bool force=false){if(!force&&(DateTime.Now-lastTheme).TotalSeconds<1)return;lastTheme=DateTime.Now;bool n=SystemLight();if(force||n!=light){light=n;DrawBubble();}}
  protected override void OnPaint(PaintEventArgs e){}
  protected override void OnPaintBackground(PaintEventArgs e){}
  void DrawBubble(){
   if(!IsHandleCreated||IsDisposed)return;
   using(Bitmap b=new Bitmap(Width,Height,PixelFormat.Format32bppPArgb)){
    using(Graphics g=Graphics.FromImage(b))using(GraphicsPath p=new GraphicsPath()){
     g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
     float x=1,y=1,w=Width-2,h=Height-2,d=Math.Min(h,40);
     p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();
     using(Brush bg=new SolidBrush(light?Color.FromArgb(239,239,242):Color.FromArgb(40,40,40)))g.FillPath(bg,p);
     using(Font f=new Font("Microsoft YaHei UI",10.5f))using(Brush fg=new SolidBrush(light?Color.FromArgb(33,33,35):Color.FromArgb(245,245,245)))using(StringFormat sf=new StringFormat{Alignment=StringAlignment.Near,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter}){
      g.DrawString(message,f,fg,new RectangleF(17,6,Width-34,Height-12),sf);
     }
    }
    IntPtr dc=GetDC(IntPtr.Zero),mem=CreateCompatibleDC(dc),hb=b.GetHbitmap(Color.FromArgb(0)),old=SelectObject(mem,hb);
    PT dst=new PT(Left,Top),src=new PT(0,0);SZ size=new SZ(Width,Height);BLEND bl=new BLEND{op=0,flags=0,alpha=255,format=1};
    UpdateLayeredWindow(Handle,dc,ref dst,ref size,mem,ref src,0,ref bl,2);
    SelectObject(mem,old);DeleteObject(hb);DeleteDC(mem);ReleaseDC(IntPtr.Zero,dc);
   }
  }
 }
 void ShowBubble(string text){
  if(bubble!=null&&!bubble.IsDisposed){var prior=bubble.Tag as string;if(!String.IsNullOrEmpty(prior))text=prior+"\n"+text;bubble.Close();}
  bubble=new BubbleForm(text);PositionBubble();bubbleUntil=DateTime.Now.AddSeconds(35);bubble.Show();giggle=24;
 }
 void PositionBubble(){if(bubble==null||bubble.IsDisposed)return;var ar=Screen.FromControl(this).WorkingArea;int x=Left-bubble.Width+10;if(x<ar.Left)x=Math.Min(ar.Right-bubble.Width,Right-10);int y=Math.Max(ar.Top,Math.Min(ar.Bottom-bubble.Height,Top+10));bubble.Location=new Point(x,y);}
 void CheckReminders(){
 if(bubble!=null&&!bubble.IsDisposed){if(DateTime.Now>=bubbleUntil)bubble.Close();else {PositionBubble();((BubbleForm)bubble).RefreshTheme();}}
 int k=DateTime.Now.Hour*60+DateTime.Now.Minute;if(lastCheck==k)return;lastCheck=k;
 var now=DateTime.Now;bool changed=false;var words=new System.Collections.Generic.List<string>();
 foreach(var r in reminders){
 var day=now.Date;string stamp=day.ToString("yyyyMMdd");
 if((r.Daily||r.Date==day)&&k==r.Start&&r.LastStart!=stamp){r.LastStart=stamp;changed=true;words.Add(r.Text);}
 if(r.End>=0&&k==r.End&&r.LastEnd!=stamp){var startDay=r.End<r.Start?day.AddDays(-1):day;if(r.Daily||r.Date==startDay){r.LastEnd=stamp;changed=true;words.Add("时间到："+r.Text);}}
 }
 if(changed){SaveReminders();ShowBubble(String.Join("\n",words.ToArray()));}
 }


 readonly Random rng=new Random();int frequency=2,lastLine=-1;DateTime nextChat=DateTime.MaxValue;
 string freqPath=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"DotDesktopPet","ChatFrequency.txt");
 string corpusPath=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"DotDesktopPet","Phrases.txt");
 string[] defaults={"在呢。","路过一下。","今天进度怎么样？","休息一下眼睛吧。","慢慢来。","喝口水再继续。","我在这儿待会儿。","你忙，我安静一点。","要不要伸个懒腰？","先做好手头这一件事。","别忘了保存文件。","叮，桌面巡逻完毕。","我刚刚发了一小会儿呆。","今天的你已经做了不少事。","深呼吸一下。","偷偷探头。","我不会催你。","施施然地路过。","我在悄悄旁观。","给桌面留一点空白。","又见面啦。","要记得吃饭。","想摸摸云。","哎？","你好，地球人。","我在这里，不着急。","让我站在角落发发呆。","要把今天过完就好。","有时候什么都不做也很好。","我没有嘴，但我有话说。","帮你看着时间。","偶尔停下来，也不算偷懒。","别把自己当成机器人。","小花在线。","忙完再一起玩。","正在路过你忙碌的桌面。"};
 string[] phrases;ToolStripMenuItem[] freqOptions=new ToolStripMenuItem[4];
 void LoadChat(){phrases=defaults;try{if(System.IO.File.Exists(freqPath)){int f;if(int.TryParse(System.IO.File.ReadAllText(freqPath),out f)&&f>=0&&f<=3)frequency=f;}if(System.IO.File.Exists(corpusPath)){var q=ReadPhrases(System.IO.File.ReadAllText(corpusPath));if(q.Length>0)phrases=q;}}catch{}ScheduleChat();}
 string[] ReadPhrases(string text){var a=new System.Collections.Generic.List<string>();foreach(string l in text.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)){var s=l.Trim();if(s.Length>0&&!a.Contains(s))a.Add(s.Length>200?s.Substring(0,200):s);}return a.ToArray();}
 void ScheduleChat(){int mins=frequency==3?rng.Next(3,8):frequency==2?rng.Next(15,31):frequency==1?rng.Next(60,121):0;nextChat=mins==0?DateTime.MaxValue:DateTime.Now.AddMinutes(mins);}
 void SetFrequency(int f){frequency=f;for(int i=0;i<4;i++)freqOptions[i].Checked=i==f;ScheduleChat();try{System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(freqPath));System.IO.File.WriteAllText(freqPath,f.ToString());}catch{MessageBox.Show("本次已生效，但未能保存频率。");}}
 void ChatOnce(){if(phrases==null||phrases.Length==0)return;int i=rng.Next(phrases.Length);if(phrases.Length>1&&i==lastLine)i=(i+1+rng.Next(phrases.Length-1))%phrases.Length;lastLine=i;ShowBubble(phrases[i]);bubbleUntil=DateTime.Now.AddSeconds(13);}
 void CheckChat(){if(frequency==0||DateTime.Now<nextChat)return;if(active||(bubble!=null&&!bubble.IsDisposed)){nextChat=DateTime.Now.AddMinutes(2);return;}ChatOnce();ScheduleChat();}
 void EditCorpus(){using(Form d=new Form()){d.Text="Dot · 随机语料库";d.ClientSize=new Size(425,390);d.StartPosition=FormStartPosition.CenterScreen;d.TopMost=true;d.ShowInTaskbar=false;d.Font=new Font("Microsoft YaHei UI",10);d.BackColor=Color.White;var label=new Label{Text="每行一句，桌宠将随机挑选。",Left=12,Top=12,Width=400};var box=new TextBox{Left=12,Top=41,Width=400,Height=290,Multiline=true,ScrollBars=ScrollBars.Vertical,Text=String.Join(Environment.NewLine,phrases)};var reset=new Button{Left=12,Top=343,Width=102,Height=32,Text="恢复默认"};reset.Click+=(s,e)=>box.Text=String.Join(Environment.NewLine,defaults);var ok=new Button{Left=190,Top=343,Width=107,Height=32,Text="保存",DialogResult=DialogResult.OK};var cancel=new Button{Left=305,Top=343,Width=107,Height=32,Text="取消",DialogResult=DialogResult.Cancel};d.Controls.AddRange(new Control[]{label,box,reset,ok,cancel});d.CancelButton=cancel;if(d.ShowDialog()==DialogResult.OK){var a=ReadPhrases(box.Text);if(a.Length==0){MessageBox.Show("请保留至少一句。");return;}try{System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(corpusPath));System.IO.File.WriteAllLines(corpusPath,a);phrases=a;lastLine=-1;}catch{MessageBox.Show("保存语料失败。");}}}}
 void AddChatMenu(ContextMenuStrip menu){LoadChat();var m=new ToolStripMenuItem("随机碎碎念");string[] names={"关闭","几乎不说（60–120分钟）","少量（15–30分钟）","频繁（3–7分钟）"};for(int i=0;i<4;i++){int j=i;var o=new ToolStripMenuItem(names[i]);o.Checked=i==frequency;o.Click+=(s,e)=>SetFrequency(j);freqOptions[i]=o;m.DropDownItems.Add(o);}m.DropDownItems.Add(new ToolStripSeparator());var sample=new ToolStripMenuItem("现在说一句");sample.Click+=(s,e)=>ChatOnce();var edit=new ToolStripMenuItem("编辑语料库");edit.Click+=(s,e)=>EditCorpus();m.DropDownItems.Add(sample);m.DropDownItems.Add(edit);menu.Items.Add(m);}


 static bool AppLight(){try{return Convert.ToInt32(Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",0))==1;}catch{return false;}}
 static GraphicsPath Rounded(Rectangle r,int radius){GraphicsPath p=new GraphicsPath();int d=Math.Min(radius*2,Math.Min(r.Width,r.Height));if(d<=1){p.AddRectangle(r);return p;}p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;}
 class MenuLook:ToolStripRenderer{
  bool light;Color bg,fg,hover,muted,line;
  public MenuLook(bool l){light=l;bg=l?Color.FromArgb(250,250,250):Color.FromArgb(39,39,41);fg=l?Color.FromArgb(32,32,35):Color.FromArgb(244,244,246);hover=l?Color.FromArgb(233,233,237):Color.FromArgb(59,59,64);muted=l?Color.FromArgb(150,150,153):Color.FromArgb(125,125,131);line=l?Color.FromArgb(225,225,229):Color.FromArgb(63,63,67);}
  protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){e.Graphics.Clear(bg);}
  protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){}
  protected override void OnRenderImageMargin(ToolStripRenderEventArgs e){}
  protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){if(e.Item.Selected&&e.Item.Enabled){e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;using(var p=Rounded(new Rectangle(3,1,e.Item.Width-6,e.Item.Height-2),7))using(Brush b=new SolidBrush(hover))e.Graphics.FillPath(b,p);}}
  protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){e.TextColor=e.Item.Enabled?fg:muted;base.OnRenderItemText(e);}
  protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e){e.ArrowColor=e.Item.Enabled?fg:muted;base.OnRenderArrow(e);}
  protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e){using(Pen p=new Pen(line))e.Graphics.DrawLine(p,12,e.Item.Height/2,e.Item.Width-12,e.Item.Height/2);}
  protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e){Rectangle q=e.ImageRectangle;e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;using(Pen p=new Pen(light?Color.FromArgb(40,135,95):Color.FromArgb(128,212,174),2)){p.StartCap=LineCap.Round;p.EndCap=LineCap.Round;e.Graphics.DrawLines(p,new[]{new Point(q.X+3,q.Y+q.Height/2),new Point(q.X+7,q.Y+q.Height/2+4),new Point(q.Right-3,q.Y+q.Height/2-4)});}}
 }
 void StyleDropDown(ToolStripDropDown d){
 d.Font=new Font("Microsoft YaHei UI",10f);d.Padding=new Padding(6,6,6,6);
 var dm=d as ToolStripDropDownMenu;if(dm!=null){dm.ShowImageMargin=false;dm.ShowCheckMargin=true;}
 var style=new Action(()=>{d.Renderer=new MenuLook(AppLight());d.BackColor=AppLight()?Color.FromArgb(250,250,250):Color.FromArgb(39,39,41);});
 d.Opening+=(s,e)=>style();
 d.Opened+=(s,e)=>{using(GraphicsPath p=Rounded(d.ClientRectangle,12)){Region old=d.Region;d.Region=new Region(p);if(old!=null)old.Dispose();}};
 style();
 foreach(ToolStripItem x in d.Items){x.Font=d.Font;if(x is ToolStripSeparator){x.Margin=new Padding(2,4,2,4);}else{x.Padding=new Padding(10,5,12,5);x.Margin=new Padding(1,1,1,1);}var mi=x as ToolStripMenuItem;if(mi!=null&&mi.HasDropDownItems)StyleDropDown(mi.DropDown);}
 }

  int mood=0,moodStart=0;bool manualMood=false;
 DateTime moodUntil=DateTime.MinValue,nextIdea=DateTime.Now.AddSeconds(40),lastInput=DateTime.Now;
 Point lastPointer=Cursor.Position;
 int selectedMode=-1;ToolStripMenuItem[] modeItems=new ToolStripMenuItem[4];
 string modePath=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"DotDesktopPet","Mode.txt");
 void PreviewMood(int m){selectedMode=m;mood=m<0?0:m;moodStart=tick;giggle=0;lastInput=DateTime.Now;nextIdea=DateTime.Now.AddSeconds(50);manualMood=false;for(int i=0;i<4;i++)if(modeItems[i]!=null)modeItems[i].Checked=(m==i-1);try{System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(modePath));System.IO.File.WriteAllText(modePath,m.ToString());}catch{}Render();}
 void MoodTick(){if(selectedMode>=0){if(mood!=selectedMode){mood=selectedMode;moodStart=tick;}if(selectedMode>0)giggle=0;return;}DateTime now=DateTime.Now;Point p=Cursor.Position;if(p!=lastPointer){lastPointer=p;lastInput=now;if(mood==2&&!manualMood)mood=0;}if(dragging||dock!=0||giggle>0){mood=0;manualMood=false;return;}if(manualMood){if(now<moodUntil)return;manualMood=false;mood=0;lastInput=now;nextIdea=now.AddSeconds(55);}if(active){mood=0;return;}if((now-lastInput).TotalSeconds>=90){if(mood!=2){mood=2;moodStart=tick;}return;}if(mood==1){if(now>=moodUntil)mood=0;return;}if(now>=nextIdea){mood=1;moodStart=tick;moodUntil=now.AddSeconds(5);nextIdea=now.AddSeconds(rng.Next(50,111));}}
 void AddMoodMenu(ContextMenuStrip menu){
  try{int m;if(System.IO.File.Exists(modePath)&&int.TryParse(System.IO.File.ReadAllText(modePath),out m)&&m>=-1&&m<=2)selectedMode=m;}catch{}
  mood=selectedMode<0?0:selectedMode;
  var menuMode=new ToolStripMenuItem("\u6a21\u5f0f");string[] names={"\u81ea\u52a8","\u666e\u901a","\u601d\u8003","\u7761\u89c9"};
  for(int i=0;i<4;i++){int v=i-1;var item=new ToolStripMenuItem(names[i]);item.Checked=selectedMode==v;item.Click+=(s,e)=>PreviewMood(v);modeItems[i]=item;menuMode.DropDownItems.Add(item);}
  menu.Items.Add(menuMode);
 }
 void DrawBulb(Graphics g){float age=(tick-moodStart)/20f;float x=126,y=25+(float)Math.Sin(age*3)*1.3f;int a=(int)(200+35*Math.Sin(age*2));using(GraphicsPath glow=new GraphicsPath()){glow.AddEllipse(x-17,y-17,34,34);using(PathGradientBrush bg=new PathGradientBrush(glow)){bg.CenterColor=Color.FromArgb(a,255,202,79);bg.SurroundColors=new[]{Color.FromArgb(0,255,193,75)};g.FillPath(bg,glow);}}using(GraphicsPath glass=new GraphicsPath()){glass.AddEllipse(x-8,y-10,16,18);using(PathGradientBrush sh=new PathGradientBrush(glass)){sh.CenterPoint=new PointF(x-3,y-5);sh.CenterColor=Color.FromArgb(255,255,250,203);sh.SurroundColors=new[]{Color.FromArgb(255,227,163,59)};g.FillPath(sh,glass);}}using(LinearGradientBrush cap=new LinearGradientBrush(new RectangleF(x-4,y+6,8,6),Color.FromArgb(205,202,190),Color.FromArgb(116,116,125),90f)){g.FillRectangle(cap,x-4,y+6,8,5);g.FillEllipse(cap,x-3,y+9,6,4);}using(Brush shine=new SolidBrush(Color.FromArgb(180,255,255,235)))g.FillEllipse(shine,x-5,y-7,4,5);}
 void DrawSleep(Graphics g){
  double age=(tick-moodStart)/20.0;
  for(int i=0;i<3;i++){
   double p=(age/3.0+i/3.0)%1;
   float x=110+(float)p*21,y=63-(float)p*46;
   int a=(int)(255*Math.Min(1,p*13)*Math.Min(1,(1-p)*2.6));
   float size=26+(float)p*7;
   using(GraphicsPath glyph=new GraphicsPath()){
    glyph.AddString("Z",FontFamily.GenericSansSerif,(int)FontStyle.Bold,size,new PointF(0,0),StringFormat.GenericTypographic);
    RectangleF bounds=glyph.GetBounds();
    using(Matrix matrix=new Matrix()){matrix.Translate(x-bounds.X-bounds.Width/2,y-bounds.Y-bounds.Height/2);glyph.Transform(matrix);}
    bounds=glyph.GetBounds();
    using(GraphicsPath shade=(GraphicsPath)glyph.Clone())using(Matrix offset=new Matrix()){offset.Translate(.8f,1.2f);shade.Transform(offset);using(Brush sb=new SolidBrush(Color.FromArgb((int)(a*.8),32,100,56)))g.FillPath(sb,shade);}
    using(LinearGradientBrush fill=new LinearGradientBrush(bounds,Color.FromArgb(a,200,255,181),Color.FromArgb(a,59,171,93),80f)){using(Pen thick=new Pen(fill,2.4f)){thick.LineJoin=LineJoin.Round;g.DrawPath(thick,glyph);}g.FillPath(fill,glyph);}
   }
  }
 }
 string dockPath=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"DotDesktopPet","Dock.txt");
 void SaveDock(){try{System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(dockPath));System.IO.File.WriteAllText(dockPath,dock+","+Left+","+Top);}catch{}}
 void LoadDock(){try{if(!System.IO.File.Exists(dockPath))return;string[] p=System.IO.File.ReadAllText(dockPath).Split(',');int d,x,y;if(p.Length!=3||!int.TryParse(p[0],out d)||!int.TryParse(p[1],out x)||!int.TryParse(p[2],out y)||d< -1||d>2)return;Rectangle a=Screen.FromPoint(new Point(x+Width/2,y+Height/2)).WorkingArea;dock=d;dockPose=d==2?0:d;bottomPose=d==2?1:0;Left=d==-1?a.Left:d==1?a.Right-Width:Math.Max(a.Left,Math.Min(a.Right-Width,x));Top=d==2?a.Bottom-Height:Math.Max(a.Top,Math.Min(a.Bottom-Height,y));}catch{}}
 bool micActive=false;volatile bool sessionMicActive=false;int micProbeBusy=0;
 DateTime lastMicCheck=DateTime.MinValue;
 string micPath=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"DotDesktopPet","MicIndicator.txt");
 bool MicKeyActive(Microsoft.Win32.RegistryKey key,int depth){
  if(key==null)return false;
  object a=key.GetValue("LastUsedTimeStart"),b=key.GetValue("LastUsedTimeStop");
  if(a!=null&&b!=null&&Convert.ToInt64(a)>0&&Convert.ToInt64(b)==0)return true;
  if(depth<=0)return false;
  foreach(string k in key.GetSubKeyNames()){using(var child=key.OpenSubKey(k)){if(MicKeyActive(child,depth-1))return true;}}
  return false;
 }
 void CheckMic(){if((DateTime.Now-lastMicCheck).TotalMilliseconds<700)return;lastMicCheck=DateTime.Now;if(System.Threading.Interlocked.Exchange(ref micProbeBusy,1)==0)ThreadPool.QueueUserWorkItem(delegate(object unused){try{sessionMicActive=MicrophoneActivity.CountActive()>0;}catch{sessionMicActive=false;}finally{System.Threading.Interlocked.Exchange(ref micProbeBusy,0);}});try{using(var root=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\microphone"))micActive=MicKeyActive(root,2);}catch{micActive=false;}}
 Bitmap micEmoji;
 Bitmap LoadMicEmoji(){using(var stream=System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("MicEmoji.png")){if(stream==null)return null;using(var image=Image.FromStream(stream))return new Bitmap(image);}}
 void DrawMicrophone(Graphics g){
  if(!micActive&&!sessionMicActive)return;
  if(micEmoji==null)micEmoji=LoadMicEmoji();if(micEmoji==null)return;
  g.InterpolationMode=InterpolationMode.HighQualityBicubic;
  float x=55,y=106;
  if(dock==0)y+=(float)Math.Sin(tick*.12)*.7f;
  g.DrawImage(micEmoji,new RectangleF(x-17,y-16,34,32));
 }
 public DotPet(){
 Text="Dot Desktop Pet";FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;StartPosition=FormStartPosition.Manual;LoadSize();ClientSize=PanelSize(false);
 Rectangle r=Screen.PrimaryScreen.WorkingArea;Location=new Point(r.Right-Width-32,r.Bottom-Height-8);LoadDock();
 shell=MakeBody();ContextMenuStrip menu=new ContextMenuStrip();var walk=new ToolStripMenuItem("自由走动");walk.CheckOnClick=true;walk.Checked=true;walk.CheckedChanged+=(s,e)=>wandering=walk.Checked;menu.Items.Add(walk);menu.Items.Add(new ToolStripSeparator());var setup=new ToolStripMenuItem("计时器");setup.Click+=(s,e)=>OpenTimer();menu.Items.Add(setup);toggleTimer=new ToolStripMenuItem("暂停计时");toggleTimer.Enabled=false;toggleTimer.Click+=(s,e)=>PauseTimer();menu.Items.Add(toggleTimer);clearTimer=new ToolStripMenuItem("清除计时");clearTimer.Enabled=false;clearTimer.Click+=(s,e)=>ClearTimer();menu.Items.Add(clearTimer);var remind=new ToolStripMenuItem("日程");remind.Click+=(s,e)=>OpenReminders();menu.Items.Add(remind);LoadReminders();AddChatMenu(menu);AddMoodMenu(menu);AddSizeMenu(menu);
 var exit=new ToolStripMenuItem("退出桌宠");exit.Click+=(s,e)=>Close();menu.Items.Add(exit);ContextMenuStrip=menu;StyleDropDown(menu);
 MouseDown+=(s,e)=>{if(e.Button!=MouseButtons.Left)return;dragging=true;if(selectedMode<0)mood=0;manualMood=false;lastInput=DateTime.Now;moved=false;down=Cursor.Position;initial=Location;Capture=true;};
 MouseMove+=(s,e)=>{if(!dragging)return;Point p=Cursor.Position;int x=p.X-down.X,y=p.Y-down.Y;if(Math.Abs(x)+Math.Abs(y)>4&&!moved){moved=true;if(dock!=0){initial.X+=(int)(dockPose*Px(50));initial.Y+=(int)(bottomPose*Px(55+(active||finished?37:0)));dock=0;dockPose=0;bottomPose=0;}}if(moved)Location=new Point(initial.X+x,initial.Y+y);};
 MouseUp+=(s,e)=>{if(e.Button==MouseButtons.Left&&dragging){Capture=false;dragging=false;if(!moved){if(selectedMode<=0&&dock==0)giggle=30;Render();}else{Rectangle a=Screen.FromPoint(Cursor.Position).WorkingArea;int px=Cursor.Position.X,py=Cursor.Position.Y;int dl=Math.Max(0,px-a.Left),dr=Math.Max(0,a.Right-px),db=Math.Max(0,a.Bottom-py);dock=(db<=60 && db<=dl && db<=dr)?2:(dl<=60||Left<=a.Left+12)?-1:(dr<=60||Right>=a.Right-12)?1:(Bottom>=a.Bottom-12?2:0);Left=dock==-1?a.Left:dock==1?a.Right-Width:Math.Max(a.Left,Math.Min(a.Right-Width,Left));Top=dock==2?a.Bottom-Height:Math.Max(a.Top,Math.Min(a.Bottom-Height,Top));SaveDock();Render();}}};
 timer=new System.Windows.Forms.Timer();timer.Interval=25;timer.Tick+=(s,e)=>{if((++renderTick%2)==0){tick++;UpdateCountdown();CheckReminders();CheckChat();MoodTick();CheckMic();if(dock!=0)giggle=0;else if(giggle>0)giggle--;float side=dock==2?0:dock;float bottom=dock==2?1:0;dockPose+=(side-dockPose)*.23f;bottomPose+=(bottom-bottomPose)*.23f;if(Math.Abs(side-dockPose)<.01f)dockPose=side;if(Math.Abs(bottom-bottomPose)<.01f)bottomPose=bottom;if(wandering&&clip==0&&mood==0&&dock==0&&!active&&!dragging&&giggle==0&&!Bounds.Contains(Cursor.Position)&&tick%300<74){Rectangle a=Screen.FromControl(this).WorkingArea;int x=Left+direction;if(x<a.Left||x>a.Right-Width)direction=-direction;else Left=x;}}Render();};
 Shown+=(s,e)=>{Render();timer.Start();};FormClosed+=(s,e)=>{SaveDock();timer.Dispose();shell.Dispose();if(micEmoji!=null)micEmoji.Dispose();if(bubble!=null&&!bubble.IsDisposed)bubble.Close();};
 }
 Bitmap MakeBody(){
 Bitmap b=new Bitmap(148,150,PixelFormat.Format32bppPArgb);
 using(Graphics g=Graphics.FromImage(b))using(GraphicsPath p=new GraphicsPath()){
  g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;g.TranslateTransform(-24,-9);
  p.StartFigure();
  p.AddBezier(89,33,97,32,104,37,108,42);
  p.AddBezier(108,42,119,38,129,41,135,48);
  p.AddBezier(135,48,141,54,143,65,140,73);
  p.AddBezier(140,73,148,80,152,91,146,101);
  p.AddBezier(146,101,142,108,135,112,129,114);
  p.AddBezier(129,114,124,127,115,135,103,134);
  p.AddBezier(103,134,95,134,89,130,86,125);
  p.AddBezier(86,125,73,130,63,127,57,116);
  p.AddBezier(57,116,52,109,53,101,56,95);
  p.AddBezier(56,95,46,89,44,80,47,70);
  p.AddBezier(47,70,50,61,58,56,65,54);
  p.AddBezier(65,54,70,43,76,34,89,33);p.CloseFigure();
  using(PathGradientBrush b1=new PathGradientBrush(p)){
   b1.CenterPoint=new PointF(77,47);b1.CenterColor=Color.FromArgb(247,248,255);
   b1.SurroundColors=new Color[]{Color.FromArgb(218,222,238)};
   g.FillPath(b1,p);
  }
 }
 return b;
 }
 protected override void OnPaint(PaintEventArgs e){}
 protected override void OnPaintBackground(PaintEventArgs e){}
 int renderTick=0;
 readonly System.Diagnostics.Stopwatch blinkClock=System.Diagnostics.Stopwatch.StartNew();
 long nextBlink=1800;
 static float Ease(float x){x=Math.Max(0,Math.Min(1,x));return x*x*(3-2*x);}
 float BlinkHeight(){
  long t=blinkClock.ElapsedMilliseconds-nextBlink;
  if(t<0)return 15;
  if(t<115)return 15-13*Ease(t/115f);
  if(t<150)return 2;
  if(t<350)return 2+13*Ease((t-150)/200f);
  nextBlink=blinkClock.ElapsedMilliseconds+rng.Next(2800,5400);return 15;
 }
  int clip=0,lastClip=0,clipSide=1;
 long clipStart=0,nextClip=3500;
 float clipX=0,clipY=0,clipTilt=0,clipSX=1,clipSY=1,clipFace=1,clipEyeX=0,clipEyeY=0,clipLW=1,clipRW=1,clipLH=1,clipRH=1;
 static float Pulse(float x,float start,float peak,float end){if(x<=start||x>=end)return 0;return x<peak?Ease((x-start)/(peak-start)):1-Ease((x-peak)/(end-peak));}
 void SampleClip(){
  clipX=clipY=clipTilt=clipEyeX=clipEyeY=0;clipSX=clipSY=clipFace=clipLW=clipRW=clipLH=clipRH=1;
  long now=blinkClock.ElapsedMilliseconds;
  if(mood!=0||giggle>0||dragging||dock!=0||Math.Abs(dockPose)>.02f||bottomPose>.02f||active||micActive||sessionMicActive){
   if(clip!=0||now>=nextClip){clip=0;nextClip=now+rng.Next(6000,11000);}return;
  }
  if(clip==0){
   if(now<nextClip)return;
   if(lastClip==0)clip=1;else{do{clip=rng.Next(1,6);}while(clip==lastClip);}
   lastClip=clip;clipSide=rng.Next(2)==0?-1:1;clipStart=now;
  }
  float age=(now-clipStart)/1000f, duration=clip==1?1.65f:clip==2?2.2f:clip==3?2.75f:clip==4?1.65f:1.5f;
  if(age>=duration){clip=0;nextClip=now+rng.Next(10000,24000);return;}
  float f=age/duration,ease=Pulse(f,0,.48f,1);
  if(clip==1){ // asymmetrical surprised eyes, like the reference
   float v=age<.30f?Ease(age/.30f):age<1.15f?1:1-Ease((age-1.15f)/.50f);
   if(clipSide>0){clipLH=1+.16f*v;clipLW=1+.08f*v;clipRH=1-.65f*v;}else{clipRH=1+.16f*v;clipRW=1+.08f*v;clipLH=1-.65f*v;}
   clipTilt=clipSide*3.5f*v;
  }else if(clip==2){ // alternating wink, separate holds on each eye
   float a=Pulse(f,.04f,.25f,.46f),b=Pulse(f,.53f,.74f,.95f);
   clipLH=1-.80f*(clipSide>0?a:b);clipRH=1-.80f*(clipSide>0?b:a);
  }else if(clip==3){ // curious glance left, right, then front
   clipEyeX=clipSide*19f*(Pulse(f,.02f,.24f,.48f)-Pulse(f,.50f,.72f,.98f));
   clipTilt=clipEyeX*.18f;clipX=clipEyeX*.12f;
  }else if(clip==4){ // a little full-body 3D-like turn; eyes hide behind
   double angle=2*Math.PI*Ease(f)*clipSide;float c=(float)Math.Cos(angle),s=(float)Math.Sin(angle);
   clipSX=.72f+.28f*Math.Abs(c);clipEyeX=26f*s;clipFace=Math.Max(0,c);clipTilt=3f*s;
  }else if(clip==5){ // squash, stretch and bounce
   float squash=Pulse(f,.01f,.19f,.38f);float hop=Pulse(f,.28f,.53f,.83f);float land=Pulse(f,.76f,.88f,.99f);
   clipSX=1+.17f*squash-.08f*hop+.10f*land;clipSY=1-.25f*squash+.09f*hop-.13f*land;
   clipY=10*squash-14*hop+5*land;clipLH=clipRH=1-.55f*squash;
  }
 }
 void DrawClipEye(Graphics g,Brush brush,float x,float ex,float ey,float baseHeight,float ws,float hs){
  float w=10*ws,h=Math.Max(1.5f,baseHeight*hs);
  g.FillEllipse(brush,x+ex+5-w/2,64.5f+ey-h/2,w,h);
 }
 void Render(){
 if(!IsHandleCreated||IsDisposed)return;
 using(Bitmap frame=new Bitmap(Width,Height,PixelFormat.Format32bppPArgb)){
 using(Graphics g=Graphics.FromImage(frame)){
 g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
 SampleClip();g.ScaleTransform(.8f*petScale,.8f*petScale);float dy=(float)Math.Sin(tick/9.0)*1.1f,w=giggle>0?(float)Math.Sin(giggle*1.2)*2.5f:0;
 if(dock!=0){w=0;dy=0;}g.TranslateTransform(w+clipX+dockPose*63,dy+clipY+bottomPose*(67+(active||finished?37:0)/.8f)+(giggle>0?(float)Math.Sin(giggle*.7)*2.1f:0)); float sway=giggle>0?(float)Math.Sin(giggle*.95)*5f:(tick%220<60?(float)Math.Sin(tick*.17)*2.6f:0); if(dock!=0)sway=0;g.TranslateTransform(74,78);g.RotateTransform(sway*(1-Math.Max(Math.Abs(dockPose),bottomPose)*.92f)-dockPose*90f+clipTilt);g.ScaleTransform(clipSX,clipSY);g.TranslateTransform(-74,-78); Point cp=Cursor.Position; float gx=(cp.X-Left)/petScale-59.2f-dockPose*50f,gy=(cp.Y-Top)/petScale-52f-bottomPose*(54+(active||finished?37:0));double d=Math.Sqrt(gx*gx+gy*gy);float look=d<275&&Math.Abs(dockPose)<.5f&&bottomPose<.5f?(float)Math.Min(4.2,d*.075):0;float ex=d>0?(float)(gx/d)*look:0,ey=d>0?(float)(gy/d)*look:0;
 g.DrawImageUnscaled(shell,0,0);
 using(Brush eye=new SolidBrush(Color.FromArgb((int)(255*clipFace),47,49,55)))using(Pen bow=new Pen(Color.FromArgb(47,49,55),3)){
 bow.StartCap=LineCap.Round;bow.EndCap=LineCap.Round;
 if(mood==2){g.DrawArc(bow,57,61,11,7,15,150);g.DrawArc(bow,79,61,11,7,15,150);}else if(giggle>0){g.DrawArc(bow,57,61,11,9,195,150);g.DrawArc(bow,79,61,11,9,195,150);}
 else{if(mood==1){ex=4.5f;ey=-3.5f;}float h=BlinkHeight();if(clip!=0){if(clip==3||clip==4)ex=clipEyeX;else ex+=clipEyeX;ey+=clipEyeY;}DrawClipEye(g,eye,57,ex,ey,h,clipLW,clipLH);DrawClipEye(g,eye,79,ex,ey,h,clipRW,clipRH);}
 }
 if(giggle>0)using(Brush blush=new SolidBrush(Color.FromArgb(65,231,156,179))){g.FillEllipse(blush,46,77,12,5);g.FillEllipse(blush,90,77,12,5);} if(mood==1)DrawBulb(g);else if(mood==2)DrawSleep(g);DrawMicrophone(g);DrawTimer(g);
 }
 IntPtr dc=GetDC(IntPtr.Zero),mem=CreateCompatibleDC(dc),hb=frame.GetHbitmap(Color.FromArgb(0)),old=SelectObject(mem,hb);
 PT dst=new PT(Left,Top),src=new PT(0,0);SZ size=new SZ(Width,Height);BLEND bl=new BLEND{op=0,flags=0,alpha=255,format=1};
 UpdateLayeredWindow(Handle,dc,ref dst,ref size,mem,ref src,0,ref bl,2);
 SelectObject(mem,old);DeleteObject(hb);DeleteDC(mem);ReleaseDC(IntPtr.Zero,dc);
 }
 }
 [STAThread] static void Main(){bool fresh;using(Mutex m=new Mutex(true,@"Local\DotDesktopPetApp",out fresh)){if(!fresh)return;Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new DotPet());}}
}









public static class MicrophoneActivity {
 [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface Enumerator { [PreserveSig]int EnumAudioEndpoints(int flow,int mask,out Devices devices); }
 [ComImport,Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface Devices { [PreserveSig]int GetCount(out uint count); [PreserveSig]int Item(uint idx,out Device dev); }
 [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface Device { [PreserveSig]int Activate(ref Guid id,uint ctx,IntPtr p,[MarshalAs(UnmanagedType.IUnknown)]out object obj); }
 [ComImport,Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface Manager { [PreserveSig]int GetAudioSessionControl(ref Guid id,uint flags,out IntPtr ctl);[PreserveSig]int GetSimpleAudioVolume(ref Guid id,uint flags,out IntPtr vol);[PreserveSig]int GetSessionEnumerator(out Sessions s); }
 [ComImport,Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface Sessions { [PreserveSig]int GetCount(out int count); [PreserveSig]int GetSession(int idx,out Session sess); }
 [ComImport,Guid("F4B1A599-7266-4319-A8CA-E70ACB11E8CD"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface Session{[PreserveSig]int GetState(out int state);}
 static void Release(object o){if(o!=null&&Marshal.IsComObject(o))Marshal.ReleaseComObject(o);}
 public static int CountActive(){object en=null;Devices devs=null;int active=0;try {
 en=Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
 if(((Enumerator)en).EnumAudioEndpoints(1,1,out devs)!=0||devs==null)return 0;
 uint n;devs.GetCount(out n);
 for(uint i=0;i<n;i++){Device dev=null;object m=null;Sessions ss=null;try{if(devs.Item(i,out dev)!=0||dev==null)continue;Guid id=typeof(Manager).GUID;if(dev.Activate(ref id,23,IntPtr.Zero,out m)!=0||m==null)continue;if(((Manager)m).GetSessionEnumerator(out ss)!=0||ss==null)continue;int c;ss.GetCount(out c);for(int j=0;j<c;j++){Session s=null;try{if(ss.GetSession(j,out s)==0&&s!=null){int state;if(s.GetState(out state)==0&&state==1)active++;}}finally{Release(s);}}}catch{}finally{Release(ss);Release(m);Release(dev);}}
 }catch{}finally{Release(devs);Release(en);}return active;}
}