using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace QingFrame {
internal static class Ui {
    public static readonly Color Ink=Color.FromArgb(27,37,63),Sub=Color.FromArgb(90,107,132),
        Border=Color.FromArgb(222,229,239),Background=Color.FromArgb(244,247,252),
        Blue=Color.FromArgb(48,82,219),Soft=Color.FromArgb(231,237,255),Mint=Color.FromArgb(79,235,193),
        Night=Color.FromArgb(25,35,57),Red=Color.FromArgb(214,54,73);
    public static readonly Font Body=Font(10),Tiny=Font(9),Bold=Font(10,true),Title=Font(15,true),Caption=Font(11,true),Symbol=new Font("Segoe MDL2 Assets",12);
    public static readonly Icon Logo=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
    public static Font Font(float size,bool bold=false){return new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Point);}
    public static GraphicsPath Shape(Rectangle r,int radius){
        var p=new GraphicsPath();int d=2*radius;
        p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
    }
    public static void Round(Graphics g,Rectangle r,int radius,Color fill,Color? line=null){
        var aa=g.SmoothingMode;g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var shape=Shape(r,radius))using(var brush=new SolidBrush(fill)){
            g.FillPath(brush,shape);
            if(line.HasValue)using(var pen=new Pen(line.Value))g.DrawPath(pen,shape);
        }
        g.SmoothingMode=aa;
    }
    public static void Text(Graphics g,string s,Font f,Color color,Rectangle rect,bool center=false){
        TextRenderer.DrawText(g,s,f,rect,color,TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|
            TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|(center?TextFormatFlags.HorizontalCenter:TextFormatFlags.Left));
    }
    public static Label Label(Control parent,string content,int x,int y,int w,int h,Font f,Color c){
        var label=new Label{Text=content,Font=f,ForeColor=c,TextAlign=ContentAlignment.MiddleLeft,Bounds=new Rectangle(x,y,w,h),BackColor=Color.Transparent,UseMnemonic=false};
        parent.Controls.Add(label);return label;
    }
    public static Tile Button(Control parent,string text,int x,int y,int w,int h,Action click,int style=0,string glyph=""){
        var b=new Tile(){Text=text,Bounds=new Rectangle(x,y,w,h),Style=style,Glyph=glyph};
        b.Click+=(s,e)=>click();parent.Controls.Add(b);return b;
    }
    public static void Error(string s){MessageBox.Show(s,"轻帧",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
    public static void SetRound(Form f,int radius){
        using(var p=Shape(f.ClientRectangle,radius)){
            var old=f.Region;f.Region=new Region(p);if(old!=null)old.Dispose();
        }
    }
}
internal class Tile:Button {
    public int Style; public string Glyph="";
    bool hover,press;
    public Tile(){DoubleBuffered=true;FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;Font=Ui.Bold;UseMnemonic=false;BackColor=Color.Transparent;}
    protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
    protected override void OnMouseLeave(EventArgs e){hover=press=false;Invalidate();base.OnMouseLeave(e);}
    protected override void OnMouseDown(MouseEventArgs e){press=true;Invalidate();base.OnMouseDown(e);}
    protected override void OnMouseUp(MouseEventArgs e){press=false;Invalidate();base.OnMouseUp(e);}
    protected override void OnPaint(PaintEventArgs e){
        bool hot=hover||Focused;
        Color bg=Style==1?Ui.Blue:Style==2?Ui.Soft:Style==3?Ui.Red:Style==4?Ui.Night:Color.White;
        Color fg=(Style==1||Style==3||Style==4)?Color.White:Style==2?Ui.Blue:Ui.Ink;
        if(!Enabled){fg=Ui.Sub;bg=Ui.Border;}
        else if(press)bg=ControlPaint.Dark(bg,0.05f);
        else if(hot)bg=Style==0?Ui.Background:Style==2?Color.FromArgb(217,227,255):ControlPaint.Dark(bg,0.04f);
        Ui.Round(e.Graphics,new Rectangle(1,1,Width-3,Height-3),8,bg,Style==0?(hot?Ui.Blue:Ui.Border):bg);
        var area=ClientRectangle;
        if(Glyph.Length>0){
            int x=Math.Max(0,(Width-26-TextRenderer.MeasureText(Text,Font).Width)/2);
            Ui.Text(e.Graphics,Glyph,Ui.Symbol,fg,new Rectangle(x,0,24,Height),true);area.X+=24;area.Width-=24;
        }
        Ui.Text(e.Graphics,Text,Font,fg,area,true);
        if(Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(e.Graphics,Rectangle.Inflate(ClientRectangle,-5,-5));
    }
}
internal class Switch:CheckBox {
    public Switch(){DoubleBuffered=true;Size=new Size(44,26);Cursor=Cursors.Hand;BackColor=Color.Transparent;}
    protected override void OnPaint(PaintEventArgs e){
        var r=new Rectangle(1,2,40,22);
        Ui.Round(e.Graphics,r,11,Checked?Ui.Blue:Color.FromArgb(180,191,210),Focused?Ui.Ink:(Color?)null);
        e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;e.Graphics.FillEllipse(Brushes.White,Checked?22:4,5,16,16);
    }
}
internal class HotField:Control {
    public int Binding;
    public string Hint="";
    public HotField(){SetStyle(ControlStyles.Selectable,true);TabStop=true;DoubleBuffered=true;Cursor=Cursors.Hand;Font=Ui.Bold;BackColor=Color.White;}
    protected override void OnClick(EventArgs e){Focus();base.OnClick(e);}
    protected override void OnGotFocus(EventArgs e){Hint="按下新快捷键";Invalidate();base.OnGotFocus(e);}
    protected override void OnLostFocus(EventArgs e){Hint="";Invalidate();base.OnLostFocus(e);}
    protected override bool IsInputKey(Keys k){return (k&Keys.KeyCode)!=Keys.Tab && (k&Keys.KeyCode)!=Keys.Escape;}
    protected override void OnKeyDown(KeyEventArgs e){
        e.SuppressKeyPress=true;
        int k=(int)e.KeyCode;
        bool fn=k>=112&&k<=135 && k!=123;
        if(fn || ((e.Control||e.Alt) && ((k>=65&&k<=90)||(k>=48&&k<=57)))){
            Binding=(int)e.KeyData;Hint="";
        }else if(k!=16 && k!=17 && k!=18)Hint="请组合 Ctrl 或 Alt";
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e){
        Ui.Round(e.Graphics,new Rectangle(1,1,Width-3,Height-3),7,Focused?Ui.Soft:Ui.Background,Focused?Ui.Blue:Ui.Border);
        Ui.Text(e.Graphics,Hint.Length>0?Hint:Options.Display(Binding),Font,Ui.Blue,ClientRectangle,true);
    }
}
}
