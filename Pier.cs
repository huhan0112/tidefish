using System;
using System.Windows.Forms;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
using System.Media;
using System.Runtime.InteropServices;
using System.Reflection;
[assembly:AssemblyTitle("潮汐猫 · 任务栏钓鱼")]
[assembly:AssemblyDescription("离线像素钓鱼与水族馆")]
[assembly:AssemblyVersion("2.0.0.0")]

namespace Tide {
 public partial class Pier:Form {
  [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
  [STAThread] static void Main() {
   SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   bool first;
   using(var mutex=new Mutex(true,@"Local\TideCatFishing.Offline.1",out first)){
    if(!first){MessageBox.Show("潮汐猫正在运行。单击系统托盘里的小鱼图标就能找回它。","潮汐猫");return;}
    string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TideCat","save.xml");
    Application.Run(new Pier(Game.Load(path),true));GC.KeepAlive(mutex);
   }
  }
  Game m;
  Rectangle work;
  double scale=1,clock=0,start=0,end=0,jerk=-9,until=-1,confirm=0,savedAt=0;
  Stopwatch watch=Stopwatch.StartNew();
  System.Windows.Forms.Timer pulse;
  int tab=0,phase=0,chosen=-1,book=0,species=0,tank=-1,page=0,sort=0;
  string toast="";
  bool mini=false,dragging=false,changed=false,dirty=false,error=false;
  Point dragPoint,dragHome;
  NotifyIcon tray;
  Catch recent;
  Graphics g;
  Icon myIcon;
  int DockY { get{return tab==0?0:480;} }
  int GameWidth {get{return mini?302:880;}}
  int GameHeight {get{return mini?54:112+DockY;}}
  public Pier(Game game,bool live){
   m=game;
   Text="潮汐猫";Font=new Font("Microsoft YaHei UI",10f);FormBorderStyle=FormBorderStyle.None;
   MaximizeBox=false;MinimizeBox=false;StartPosition=FormStartPosition.Manual;ShowInTaskbar=false;TopMost=m.Top;
   DoubleBuffered=true;AutoScaleMode=AutoScaleMode.None;BackColor=bg;
   SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer,true);
   work=Screen.PrimaryScreen.WorkingArea;
   using(var gp=CreateGraphics())dpi=Math.Max(1,Math.Min(1.6,gp.DpiX/96.0));
   mini=m.Compact;
   ResizeDock(true);
   if(m.DockPosition>=0&&m.DockPosition<=10000)Left=work.Left+(int)Math.Round((work.Width-Width)*m.DockPosition/10000.0);
   Cast();
   if(!live)return;
   myIcon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);Icon=myIcon;
   var menu=new ContextMenuStrip();
   menu.Items.Add("显示钓鱼条",null,delegate{Open(0);Restore();});
   menu.Items.Add("迷你模式",null,delegate{Shrink();Restore();});
   menu.Items.Add("水族馆",null,delegate{Open(2);Restore();});
   menu.Items.Add("随身背包",null,delegate{Open(6);Restore();});
   menu.Items.Add("钓鱼手册",null,delegate{Open(5);Restore();});
   var sizes=new ToolStripMenuItem("界面大小");
   for(int j=0;j<3;j++){
    int n=j;
    sizes.DropDownItems.Add(sizeLabels[j],null,delegate{SetSize(n);});
   }
   sizes.DropDownOpening+=delegate{for(int j=0;j<3;j++)((ToolStripMenuItem)sizes.DropDownItems[j]).Checked=(m.UiSize==j);};
   menu.Items.Add(sizes);
   menu.ShowItemToolTips=false;
   menu.Items.Add("回到屏幕下方",null,delegate{work=Screen.PrimaryScreen.WorkingArea;m.DockPosition=-1;ResizeDock(true);Restore();});
   menu.Items.Add(new ToolStripSeparator());
   menu.Items.Add("保存并退出",null,delegate{Close();});
   ContextMenuStrip=menu;
   tray=new NotifyIcon{Text="",Icon=myIcon,ContextMenuStrip=menu,Visible=true};
   tray.MouseClick+=delegate(object sender,MouseEventArgs e){if(e.Button==MouseButtons.Left){if(Visible)Hide();else Restore();}};
   pulse=new System.Windows.Forms.Timer{Interval=55};
   pulse.Tick+=delegate{TickGame();};pulse.Start();
   if(m.SaveRecovered)Message("已从备份恢复，请检查鱼篓");
   FormClosing+=delegate(object sender,FormClosingEventArgs e){
    if(!m.Save()&&e.CloseReason==CloseReason.UserClosing&&MessageBox.Show("未能写入存档，退出会丢失最近的进度。仍要退出吗？","潮汐猫",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)==DialogResult.No){e.Cancel=true;return;}
    pulse.Stop();tray.Visible=false;tray.Dispose();pulse.Dispose();foreach(var f in fonts.Values)f.Dispose();
   };
   KeyDown+=delegate(object sender,KeyEventArgs e){
    if(e.KeyCode==Keys.Escape){if(tab!=0)Open(0);else Hide();}
    if(e.KeyCode==Keys.Space){if(!spaceDown&&phase<=1)FishClick();spaceDown=true;e.Handled=true;}
   };
   KeyUp+=delegate(object s,KeyEventArgs e){if(e.KeyCode==Keys.Space)spaceDown=false;};
   Deactivate+=delegate{spaceDown=false;};
  }
  void Restore(){ Show(); TopMost=m.Top;Activate();Invalidate(); }
  double dpi=1;
  bool spaceDown;
  static readonly string[] sizeLabels={"极小","紧凑","标准"};
  void SetSize(int n){m.UiSize=n;ResizeDock();RememberDock();Persist();Invalidate();}
  void ResizeDock(bool center=false){
   double factor=m.UiSize==0?.68:m.UiSize==2?1:.78;
   scale=Math.Min(Math.Min((work.Width-4)/880.0,(work.Height-4)/592.0),dpi*factor);
   int wide=(int)Math.Round(GameWidth*scale),high=(int)Math.Round(GameHeight*scale);
   int x=center?work.X+(work.Width-wide)/2:Left+(Width-wide)/2;
   Bounds=R(Math.Max(work.Left,Math.Min(x,work.Right-wide)),work.Bottom-high,wide,high);pointer=new Point(-1,-1);hits.Clear();
  }
  void RememberDock(){
   m.Compact=mini;
   m.DockPosition=(int)Math.Round(10000.0*(Left-work.Left)/Math.Max(1,work.Width-Width));
   dirty=true;
  }
  void Shrink(){mini=true;tab=0;ResizeDock();RememberDock();}
  void Open(int t){
   mini=false;tab=t;confirm=0;
   if(t==1){page=0;chosen=-1;}
   if(t==3){book=m.Zone;species=book*8;secretPage=false;}
   if(t==6){unread=false;offerEnd=0;}
   ResizeDock();RememberDock();Invalidate();
  }
  void Persist(){
   dirty=!m.Save();savedAt=clock;
   if(dirty){Message("存档写入失败，请检查磁盘空间");error=true;}else error=false;
  }
  void TickGame(){
   Advance(watch.Elapsed.TotalSeconds,DateTime.Now);
   if(dirty&&clock-savedAt>15)Persist();
   if(!dragging&&Math.Floor(clock/3)!=Math.Floor((clock-pulse.Interval*.001)/3)){
    var w=Screen.FromControl(this).WorkingArea;
    if(w!=work){work=w;ResizeDock();}
   }
   pulse.Interval=Visible?(phase==1||Warning>0||tab==2?50:mini?115:78):450;
   if(Visible)Invalidate();
  }
  void MoveFish(Catch f){
   if(!m.Move(f)){Message(f.InTank?"鱼篓已满":"水族馆已满，最多 24 条");return;}
   if(f.InTank){tank=f.Serial;Message("已入住水族馆 · "+FishName(f));}
   else Message("已放回鱼篓 · "+FishName(f));
   AfterFish(f);
  }
  void SellFish(Catch f){
   if(!m.Sell(f))return;
   Message("卖出 "+FishName(f)+"   +"+Price(f.Price)+" 贝币");AfterFish(f);
  }
  void AfterFish(Catch f){
   if(f==recent||phase==3)Cast();
   chosen=-1;Persist();confirm=0;
  }
  void SellAll(){
   if(clock>=confirm){confirm=clock+4;return;}
   int v=m.SellExtras();confirm=0;Message("重复鱼已售出   +"+Price(v)+" 贝币");
   if((recent!=null&&!m.Fish.Contains(recent))||phase==3)Cast();
   chosen=-1;Persist();
  }
  void SaveAuto(){m.Auto=!m.Auto;Persist();}
  void SoundToggle(){m.Sound=!m.Sound;if(m.Sound)SystemSounds.Asterisk.Play();Persist();}
  Point Logical(Point p){return new Point((int)(p.X/scale),(int)(p.Y/scale));}
  Spot Find(Point p){for(int i=hits.Count-1;i>=0;i--)if(hits[i].Box.Contains(p))return hits[i];return null;}
  protected override void OnMouseMove(MouseEventArgs e){
   base.OnMouseMove(e);pointer=Logical(e.Location);
   if(dragging){
    int delta=Cursor.Position.X-dragPoint.X;
    if(Math.Abs(delta)>3)changed=true;
    if(changed)Left=Math.Max(work.X,Math.Min(work.Right-Width,dragHome.X+delta));return;
   }
   var hit=Find(pointer);Cursor=hit!=null?Cursors.Hand:Cursors.SizeWE;
  }
  protected override void OnMouseLeave(EventArgs e){pointer=new Point(-1,-1);base.OnMouseLeave(e);}
  protected override void OnMouseDown(MouseEventArgs e){
   base.OnMouseDown(e);if(e.Button!=MouseButtons.Left)return;
   pointer=Logical(e.Location);dragging=true;changed=false;dragPoint=Cursor.Position;dragHome=Location;Capture=true;
  }
  protected override void OnMouseUp(MouseEventArgs e){
   base.OnMouseUp(e);if(!dragging)return;dragging=false;Capture=false;
   if(changed){RememberDock();return;}
   if(e.Button!=MouseButtons.Left)return;
   var hp=Find(Logical(e.Location));
   if(hp!=null){hp.Do();if(!IsDisposed){Invalidate();Update();}}
  }
  protected override void OnMouseCaptureChanged(EventArgs e){if(!Capture)dragging=false;base.OnMouseCaptureChanged(e);}
  protected override void OnPaint(PaintEventArgs e){
   base.OnPaint(e);if(m==null)return;
   Graphics gr=e.Graphics;var st=gr.Save();gr.ScaleTransform((float)scale,(float)scale);Render(gr);gr.Restore(st);
  }
  void Render(Graphics canvas){
   g=canvas;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
   g.Clear(bg);hits.Clear();
   if(mini){MiniBar();return;}
   if(tab!=0)Sheet();
   DockBar();
   if(clock<until&&!String.IsNullOrEmpty(toast)){
    int center=tab==0?145:440,yy=tab==0?91:451;
    int wid=Math.Min(tab==0?266:540,Math.Max(150,(int)g.MeasureString(toast,F(13,true)).Width+32));
    PanelBox(R(center-wid/2,yy-15,wid,31),C(0x112d40),mint,5);Mid(toast,center,yy,13,mint,true);
   }
  }
 }
}
