namespace TemplateScanner;
sealed class StoneWindow : Form {
 sealed class Canvas : Panel { public Canvas(){DoubleBuffered=true;} }
 public StoneWindow(Bitmap photo, PointF[] points){
    Text="StoneLayout   /   Раскладка на плите";
    Size=new Size(1120,760); MinimumSize=new Size(930,500);
    var bar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=45,Padding=new Padding(6)};
    var view=new Canvas{Dock=DockStyle.Fill,BackColor=Color.FromArgb(28,34,39)};
    var status=new Label{Dock=DockStyle.Bottom,Height=36,TextAlign=ContentAlignment.MiddleCenter};
    Controls.AddRange([view,bar,status]);
    NumericUpDown Field(string name,int value,int min,int max){
        bar.Controls.Add(new Label{Text=name,AutoSize=true,Padding=new Padding(0,4,0,0)});
        var box=new NumericUpDown{Minimum=min,Maximum=max,Value=value,Width=78,DecimalPlaces=1};
        bar.Controls.Add(box); return box;
    }
    var width=Field("Ширина, мм",0,0,50000);
    var height=Field("Высота, мм",0,0,50000);
    var angle=Field("Угол, °",0,-360,360);
    var center=new Button{Text="По центру",Width=105,Height=28};
    var save=new Button{Text="Сохранить PNG",Width=145,Height=28,Enabled=false};
    bar.Controls.AddRange([center,save]);
    float x0=(points.Min(p=>p.X)+points.Max(p=>p.X))/2,y0=(points.Min(p=>p.Y)+points.Max(p=>p.Y))/2;
    float x=0,y=0,w=0,h=0,scale=1;
    PointF[] shape=[];
    void UpdateLayout(bool reset=false){
        w=(float)width.Value; h=(float)height.Value;
        if(reset){x=w/2;y=h/2;}
        float a=(float)angle.Value*MathF.PI/180,c=MathF.Cos(a),s=MathF.Sin(a);
        shape=points.Select(p=>new PointF(x+(p.X-x0)*c-(p.Y-y0)*s,y+(p.X-x0)*s+(p.Y-y0)*c)).ToArray();
        save.Enabled=w*h>0 && shape.All(p=>p.X>=0 && p.Y>=0 && p.X<=w && p.Y<=h);
        status.Text=w*h==0?"Введите размеры плиты. Фото должно быть снято сверху и обрезано по краям плиты.":
           $"Габариты лекала {shape.Max(p=>p.X)-shape.Min(p=>p.X):F1} × {shape.Max(p=>p.Y)-shape.Min(p=>p.Y):F1} мм    •    "+
           (save.Enabled?"Перетаскивайте мышью для совмещения с рисунком":"Контур выходит за край плиты");
        view.Invalidate();
    }
    void Draw(Graphics g,float k,float left,float top){
        g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.DrawImage(photo,left,top,w*k,h*k);
        var poly=shape.Select(p=>new PointF(left+p.X*k,top+p.Y*k)).ToArray();
        var color=save.Enabled?Color.Turquoise:Color.OrangeRed;
        using var brush=new SolidBrush(Color.FromArgb(35,color));
        using var outline=new Pen(Color.Black,4);
        using var pen=new Pen(color,2);
        g.FillPolygon(brush,poly);g.DrawPolygon(outline,poly);g.DrawPolygon(pen,poly);
    }
    view.Paint+=(_,e)=>{
        if(w*h==0){e.Graphics.DrawImage(photo,view.ClientRectangle);return;}
        scale=Math.Min((view.Width-24)/w,(view.Height-24)/h);
        if(scale>0) Draw(e.Graphics,scale,(view.Width-w*scale)/2,(view.Height-h*scale)/2);
    };
    Point last=default;
    view.MouseDown+=(_,e)=>last=e.Location;
    view.MouseMove+=(_,e)=>{
        if(e.Button!=MouseButtons.Left || scale<=0)return;
        x+=(e.X-last.X)/scale;y+=(e.Y-last.Y)/scale;last=e.Location;UpdateLayout();
    };
    view.Resize+=(_,_)=>view.Invalidate();
    width.ValueChanged+=(_,_)=>UpdateLayout(true);
    height.ValueChanged+=(_,_)=>UpdateLayout(true);
    angle.ValueChanged+=(_,_)=>UpdateLayout();
    center.Click+=(_,_)=>UpdateLayout(true);
    save.Click+=(_,_)=>{
        using var file=new SaveFileDialog{Filter="PNG|*.png",FileName="Раскладка.png"};
        if(file.ShowDialog()!=DialogResult.OK)return;
        try{
            float k=3000/Math.Max(w,h);
            using var bmp=new Bitmap((int)Math.Ceiling(w*k),(int)Math.Ceiling(h*k));
            using(var g=Graphics.FromImage(bmp))Draw(g,k,0,0);
            bmp.Save(file.FileName,System.Drawing.Imaging.ImageFormat.Png);
        }catch(Exception ex){MessageBox.Show(ex.Message);}
    };
    UpdateLayout();
 }
}
