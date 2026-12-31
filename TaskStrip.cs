using System;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Automation;
namespace UsageWidget {
internal sealed partial class WidgetForm {
    public void EnableStrip() {
        var strip=new QuotaStrip(this);
        var handle=Handle; LayoutMeters(); timer.Start(); strip.StartStrip();
        foreach(var row in ShownRows()){row.ActiveTask=RefreshAsync(row,true);}
        FormClosed += delegate { strip.Dispose(); };
    }
    sealed class QuotaStrip:Form {
        readonly WidgetForm detail;
        readonly ToolTip tip=new ToolTip {InitialDelay=220, ReshowDelay=100, AutoPopDelay=20000};
        readonly Timer pulse=new Timer {Interval=1000};
        readonly string[] names={"Codex","Gemini"};
        readonly string[] numbers=new string[4];
        readonly bool[] stale=new bool[4];
        readonly string[] dates=new string[4];
        int hover=-1,ticks;
        bool busy,dark;
        Rectangle slot;
        IntPtr tray;
        [DllImport("user32.dll")]static extern IntPtr FindWindow(string cls,string title);
        [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out Rect r);
        [StructLayout(LayoutKind.Sequential)]struct Rect {public int l,t,r,b;}
        [DllImport("user32.dll")]static extern IntPtr GetParent(IntPtr hwnd);
        [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int hgt,uint flags);
        [DllImport("user32.dll")]static extern bool ShowWindow(IntPtr hwnd,int cmd);
        [DllImport("user32.dll")]static extern bool SetLayeredWindowAttributes(IntPtr h,uint key,byte alpha,int flags);
        [DllImport("user32.dll")]static extern IntPtr SetParent(IntPtr hwnd,IntPtr parent);
        [DllImport("user32.dll")]static extern int SetWindowLong(IntPtr h,int index,int val);
        [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int index);
        protected override bool ShowWithoutActivation {get{return true;}}
        protected override CreateParams CreateParams {get {var cp=base.CreateParams;cp.ExStyle|=0x08080080;return cp;}}
        public QuotaStrip(WidgetForm host){
            detail=host;Text="AI Usage · 任务栏额度";FormBorderStyle=FormBorderStyle.None;
            AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.Manual;
            ShowInTaskbar=false;DoubleBuffered=true;Cursor=Cursors.Default;
            // Both columns move with the width. Repaint the old pixels as well as the exposed edge.
            ResizeRedraw = true;
            var menu=new ContextMenuStrip();
            menu.Items.Add("立即刷新",null,async delegate{await Task.WhenAll(detail.ShownRows().Select(v=>detail.RefreshAsync(v,true)));UpdateValues();});
            menu.Items.Add("退出",null,delegate{detail.Close();});
            ContextMenuStrip=menu;
            MouseMove+=delegate(object o,MouseEventArgs e){int i=Math.Min(1,Math.Max(0,e.X*2/Math.Max(Width,1)));if(i!=hover){hover=i;SetTipText();}};
            MouseLeave+=delegate{hover=-1;};
            pulse.Tick+=delegate{TickStrip();};
        }
        public void StartStrip(){pulse.Start();TickStrip();}
        static Rectangle Locate(IntPtr hwnd){
            if(hwnd==IntPtr.Zero)return Rectangle.Empty;
            var root=AutomationElement.FromHandle(hwnd);
            var bar=root.Current.BoundingRectangle;
            var start=root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.AutomationIdProperty,"StartButton"));
            if(start==null||bar.Height<32||bar.Height>150)return Rectangle.Empty;
            double unit=bar.Height/48.0;
            double left=bar.Left+8*unit,right=start.Current.BoundingRectangle.Left-8*unit;
            foreach(AutomationElement el in root.FindAll(TreeScope.Descendants,System.Windows.Automation.Condition.TrueCondition)){
                var c=el.Current;var r=c.BoundingRectangle;
                if(!c.IsOffscreen && r.Width>0 && r.Width<bar.Width/2 && r.Left<right && r.Right>left && (c.ControlType==ControlType.Button||c.ControlType==ControlType.ListItem||c.ClassName=="ToggleButton"))left=r.Right+6*unit;
            }
            if(right-left<324*unit)return Rectangle.Empty;
            return new Rectangle((int)Math.Ceiling(left),(int)(bar.Top+3*unit),(int)Math.Min(432*unit,right-left),(int)(42*unit));
        }
        async void TickStrip(){
            if(busy||detail.closing||IsDisposed)return;
            busy=true;
            try {
                UpdateValues();
                var current=FindWindow("Shell_TrayWnd",null);
                if(current!=tray||ticks++%4==0||slot.IsEmpty){
                    tray=current;
                    Rectangle next;
                    try{next=await Task.Run(()=>Locate(current));}catch(Exception){next=Rectangle.Empty;}
                    if(IsDisposed||detail.closing)return;
                    slot=next;
                    dark=Convert.ToInt32(Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","SystemUsesLightTheme",1))==0;
                    BackColor=dark?Color.FromArgb(36,38,42):Color.FromArgb(243,243,243);
                }
                if(slot.IsEmpty||tray==IntPtr.Zero){if(IsHandleCreated)ShowWindow(Handle,0);return;}
                Rect bar;if(!GetWindowRect(tray,out bar))return;
                var hwnd=Handle;
                if(GetParent(hwnd)!=tray){
                    SetWindowLong(hwnd,-16,(GetWindowLong(hwnd,-16)&0x7fffffff)|0x40000000);
                    SetParent(hwnd,tray);SetLayeredWindowAttributes(hwnd,0,255,2);
                }
                if(GetParent(hwnd)!=tray)return;
                SetWindowPos(hwnd,IntPtr.Zero,slot.X-bar.l,slot.Y-bar.t,slot.Width,slot.Height,0x50);
            }finally{busy=false;}
        }
        void SetTipText(){
            if(hover<0)return;
            int k=hover*2;
            tip.SetToolTip(this,names[hover]+"  ·  剩余额度\n5 小时   "+numbers[k]+"    "+dates[k]+"\n每周      "+numbers[k+1]+"    "+dates[k+1]+"\n右键可刷新或退出");
        }
        void UpdateValues(){
            bool changed=false;
            for(int i=0;i<4;i++){
                var v=i<2?detail.codex:detail.antigravity;var s=v.State.Snapshot;
                UsageWindow w=null;
                if(s!=null&&!detail.IsHidden(v)){
                    if(i<2)w=i==0?s.FiveHour:s.Weekly;
                    else if(s.CustomLanes!=null){
                        string label=names[i/2]+(i%2==0?" 5h":" wk");
                        var lane=s.CustomLanes.FirstOrDefault(l=>l.Label==label);if(lane!=null)w=lane.Window;
                    }
                }
                bool old=v.State.Error!=null||(w!=null&&w.IsExpired(DateTimeOffset.UtcNow));
                string val=w==null?"—":(100-w.Used).ToString("0.#")+"%";
                string date=w!=null&&w.ResetAt.HasValue?w.ResetAt.Value.ToLocalTime().ToString("MM/dd HH:mm")+" 重置":"暂无重置时间";
                if(old)date+="（待刷新）";
                changed|=val!=numbers[i]||date!=dates[i]||old!=stale[i];
                numbers[i]=val;dates[i]=date;stale[i]=old;
            }
            if(changed){AccessibleName=String.Join(" | ",Enumerable.Range(0,2).Select(i=>names[i]+" 5h "+numbers[2*i]+" 周 "+numbers[2*i+1]));SetTipText();Invalidate();}
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.Clear(BackColor);int col=Width/2,h=Height/2;
            float sz=Math.Min(Height*.273f,col*.054f);
            var ink=dark?Color.White:Color.FromArgb(36,45,60);
            var muted=dark?Color.Silver:Color.FromArgb(78,91,108);
            using(var bold=new Font("Segoe UI",sz,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var normal=new Font("Microsoft YaHei UI",sz*.94f,FontStyle.Regular,GraphicsUnit.Pixel))
            using(var line=new Pen(dark?Color.FromArgb(78,82,90):Color.FromArgb(203,210,219))){
                var flags=TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine;
                for(int i=0;i<2;i++){
                    int x=i*col;if(i>0)g.DrawLine(line,x,7,x,Height-7);
                    Color accent=dark?(i==0?Color.LightSkyBlue:Color.Turquoise):(i==0?Color.FromArgb(24,91,177):Color.FromArgb(0,117,102));
                    TextRenderer.DrawText(g,names[i],bold,new Rectangle(x,0,col/4,Height),accent,flags);
                    for(int j=0;j<2;j++){
                        int k=2*i+j;double pct;
                        bool low=double.TryParse((numbers[k]??"").TrimEnd('%'),out pct)&&pct<10;
                        var color=stale[k]?muted:low?(dark?Color.Salmon:Color.Firebrick):ink;
                        TextRenderer.DrawText(g,j==0?"5h":"周",normal,new Rectangle(x+col/4,h*j,col/10,h),muted,flags);
                        TextRenderer.DrawText(g,numbers[k],bold,new Rectangle(x+col*35/100,h*j,col/5,h),color,flags);
                        string when=stale[k]?"待刷新":dates[k].Replace(" 重置","").Replace("暂无重置时间","—");
                        TextRenderer.DrawText(g,when,normal,new Rectangle(x+col*55/100,h*j,col*44/100,h),muted,flags);
                    }
                }
            }
        }
        protected override void Dispose(bool disposing){if(disposing){pulse.Dispose();tip.Dispose();if(ContextMenuStrip!=null)ContextMenuStrip.Dispose();}base.Dispose(disposing);}
    }
}
}
