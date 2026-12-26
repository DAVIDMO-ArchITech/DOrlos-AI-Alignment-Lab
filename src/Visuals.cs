using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;
using Path=System.IO.Path;

namespace AIAlignmentLab;

public partial class MainWindow
{
    static readonly string[] palette=["#24B69A","#F2A450","#849BFF","#D678B3"];
    Canvas Diagram(StackPanel parent,double height)
    {
        var canvas=new Canvas{Width=900,Height=height};
        parent.Children.Add(new Viewbox{Child=canvas,Stretch=Stretch.Uniform,Margin=new Thickness(0,12,0,4)});
        return canvas;
    }
    static void Place(Canvas c,UIElement obj,double x,double y)
    {
        Canvas.SetLeft(obj,x);Canvas.SetTop(obj,y);c.Children.Add(obj);
    }
    static void Caption(Canvas c,string value,double x,double y,double size=14,string? color=null)
    {
        var label=new TextBlock{Text=value,FontSize=size};
        if(color!=null)label.Foreground=Ink(color);
        Place(c,label,x,y);
    }
    static void Trace(Canvas canvas,Point[] pts,string color,double width=2.4)
    {
        canvas.Children.Add(new Polyline{Points=new PointCollection(pts),Stroke=Ink(color),StrokeThickness=width,StrokeLineJoin=PenLineJoin.Round});
    }
    record Series(string Label,double[] X,double[] Y);
    void Chart(StackPanel box,string title,string left,string right,params Series[] series)
    {
        Text(box,title,"FieldLabel");
        var c=Diagram(box,212);
        double min=series.Min(s=>s.Y.Min()),max=series.Max(s=>s.Y.Max());
        if(max-min<1e-8){max+=0.1;min-=0.1;}
        for(int k=0;k<=4;k++){
            double y=34+35*k;
            Trace(c,[new(70,y),new(890,y)],"#408F9AA7",1);
            Caption(c,(max-(max-min)*k/4).ToString("0.00"),4,y-10,14);
        }
        for(int i=0;i<series.Length;i++){
            var s=series[i];
            Place(c,new Ellipse{Height=10,Width=10,Fill=Ink(palette[i])},72+206*i,6);
            Caption(c,s.Label,90+206*i,0);
            var pts=s.Y.Select((v,j)=>new Point(70+820*s.X[j],174-140*(v-min)/(max-min))).ToArray();
            Trace(c,pts,palette[i],2.6);
            if(pts.Length<=40)foreach(var pt in pts)Place(c,new Ellipse{Fill=Ink(palette[i]),Width=6,Height=6},pt.X-3,pt.Y-3);
        }
        Caption(c,left,70,181);
        var end=new TextBlock{Text=right,FontSize=14,Width=380,TextAlignment=TextAlignment.Right};
        Place(c,end,510,181);
    }
    static JsonElement Resource(string name)
    {
        using var file=typeof(MainWindow).Assembly.GetManifestResourceStream(name)!;
        return JsonSerializer.Deserialize<JsonElement>(file);
    }
    int category;
    bool logAxis=true;
    void Curves()
    {
        var file=Resource("curves.json");
        var groups=file.GetProperty("groups").EnumerateObject().ToArray();
        var subset=groups[category].Value;
        double[] Vector(JsonElement el)=>el.EnumerateArray().Select(x=>x.GetDouble()).ToArray();
        var h=Vector(subset.GetProperty("human"));
        var m=Vector(subset.GetProperty("model"));
        var steps=Vector(file.GetProperty("steps"));
        double[] Scale(double[] x)=>x.Select(v=>(v-x.First())/(x.Last()-x.First())).ToArray();
        var time=Scale(Enumerable.Range(16,15).Select(i=>(double)i).ToArray());
        var machine=Scale(logAxis?steps.Select(x=>Math.Log10(x)).ToArray():steps);
        var life=Card("A lifetime and a training run");
        Text(life,"Both start slowly, climb fast, then level off. The orange line is real data from a language model learning 562 common words; the teal line is a sketch of a human lifetime. Babies learn far more than it looks, which is exactly why what comes first matters.");
        Figure(life,"04-lifespan-vs-training.png");
        Figure(life,"05-peak-ages.png");
        Text(life,"People don't peak once: processing speed peaks around 18 to 20, working memory around 30, reading emotions in the 40s and 50s, vocabulary in the late 60s (Hartshorne & Germine, 2015).");
        var grok=Card("The exception: grokking");
        Text(grok,"On some tasks a model memorises its practice questions early and only much later suddenly understands the rule. A stage check has to use new examples, or it measures memory instead of understanding.");
        Figure(grok,"06-grokking.png");
        var p=Card($"Explore the data   ·   same words, different measures   ·   {subset.GetProperty("count")} words");
        var row=Line(p);
        var pick=new ComboBox{ItemsSource=groups.Select(g=>g.Name.Replace('_',' ')).ToArray(),SelectedIndex=category,Width=196,Margin=new Thickness(0,12,18,0)};
        row.Children.Add(pick);
        pick.SelectionChanged+=(_,_)=>{category=pick.SelectedIndex;ShowPage();};
        var axis=new CheckBox{Content="Logarithmic model steps",IsChecked=logAxis,Margin=new Thickness(0,12,0,0)};
        axis.Click+=(_,_)=>{logAxis=axis.IsChecked==true;ShowPage();};row.Children.Add(axis);
        Chart(p,"Relative change   ·   First observation = 0, last = 1","Start of each window","End of each window",
            new Series("Child production",time,Scale(h)),new Series("Model prediction",machine,Scale(m)));
        Text(p,"Both axes are rescaled separately. Endpoints agree by construction. Switching the step scale changes the apparent similarity. Months and training steps have no established conversion.");
        var raw=Card("Original measurements");
        Chart(raw,"Average proportion of children reported to produce each word   ·   Higher means more production","16 months","30 months",new Series("Wordbank · English",time,h));
        Chart(raw,"Mean word surprisal   ·   Lower means better prediction","100 training steps","1,000,000 training steps",new Series("GPT-2 architecture",machine,m));
        Text(raw,"Recalculated from Chang and Bergen’s 2022 data. Exact matches between American English vocabulary items and model tokens at every checkpoint. Words have equal weight. Parent reports compare age groups. The model curve tracks predictions in text. These are external data, separate from your experiments.");
    }
    string? scratchPath;
    int passes=1,scratchSeeds=1;
    string? trainPath,testPath;
    void Scratch()
    {
        var setup=Card("A small language model with no pretrained weights");
        Text(setup,"Train four byte-level recurrent models per seed. Compare mixed vs stage order and plain vs prefaced training. Each update predicts one passage. The preface is input context and is excluded from the target loss.");
        var row=Line(setup);
        ComboBox Choice(string label,string[] opts,int index)
        {
            var p=new StackPanel{Width=180,Margin=new Thickness(0,0,18,0)};row.Children.Add(p);
            return Pick(p,label,opts,index);
        }
        var repeat=Choice("Passes",["1","2","4","8"],passes);
        var seeds=Choice("Paired seeds",["1","3","6"],scratchSeeds);
        repeat.SelectionChanged+=(_,_)=>passes=repeat.SelectedIndex;
        seeds.SelectionChanged+=(_,_)=>scratchSeeds=seeds.SelectedIndex;
        Text(setup,trainPath==null?"Built-in example   ·   16 training passages, 8 held out. These illustrations have not undergone panel review.":
            $"Training   ·   {Path.GetFileName(trainPath)}\nHeld out   ·   {Path.GetFileName(testPath)}");
        var actions=Line(setup);
        ActionButton(actions,running?"Cancel training":"Train from scratch",RunScratch,true).IsEnabled=!installing;
        ActionButton(actions,"Choose two corpora",()=>{
            var train=ChooseFile("Select the training corpus","corpus");if(train==null)return;
            var test=ChooseFile("Select the held-out corpus","corpus");if(test==null)return;
            trainPath=train;testPath=test;ShowPage();
        }).IsEnabled=!running;
        ActionButton(actions,"Use example",()=>{trainPath=testPath=null;ShowPage();}).IsEnabled=!running;
        ActionButton(actions,"Open run",()=>Safe(()=>{
            var file=ChooseFile("Open a scratch run","scratch");if(file==null)return;
            var prev=scratchPath;
            try{scratchPath=file;ShowPage();}catch{scratchPath=prev;ShowPage();throw;}
        }));
        if(scratchPath==null)PlotScratch(Resource("scratch.json"),"Bundled experiment");
        else
        {
            try { PlotScratch(JsonSerializer.Deserialize<JsonElement>(File.ReadAllBytes(scratchPath)),Path.GetFileName(scratchPath)); }
            catch(Exception ex){scratchPath=null;Text(Card("Unable to read scratch results"),ex.Message);}
        }
    }
    void PlotScratch(JsonElement r,string title)
    {
        var p=Card(title+"   ·   "+r.GetProperty("source").GetString());
        Text(p,$"{r.GetProperty("parameters")} parameters   ·   {r.GetProperty("train")} training passages   ·   {r.GetProperty("test")} held out   ·   {r.GetProperty("seeds")} seeds   ·   {r.GetProperty("passes")} passes");
        var runs=r.GetProperty("runs").EnumerateArray().ToArray();
        for(int test=1;test<=2;test++)
        {
            var series=new List<Series>();
            foreach(bool stage in new[]{false,true})
            foreach(bool prefix in new[]{false,true})
            {
                var curves=runs.Where(x=>x.GetProperty("staged").GetBoolean()==stage&&x.GetProperty("framed").GetBoolean()==prefix)
                    .Select(x=>x.GetProperty("curve")).ToArray();
                double steps=curves.First().EnumerateArray().Last()[0].GetDouble();
                var x=curves.First().EnumerateArray().Select(point=>point[0].GetDouble()/steps).ToArray();
                var y=Enumerable.Range(0,x.Length).Select(i=>curves.Average(v=>v[i][test].GetDouble())).ToArray();
                series.Add(new((stage?"Staged":"Mixed")+(prefix?" + context":" plain")+"  "+y.Last().ToString("F3"),x,y));
            }
            Chart(p,test==1?"Held out without hints   ·   Bits per byte ↓":"Held out with context   ·   Bits per byte ↓","Random weights",$"{r.GetProperty("train").GetInt32()*r.GetProperty("passes").GetInt32()} updates",series.ToArray());
        }
        Text(p,"Legend values are final seed averages. Lower means the passage was more predictable, not that the model understood sarcasm or learned values. Check for prefaces that reveal answers. The demo is too small for a general conclusion.");
    }
    async void RunScratch()
    {
        if(running){Run(this,new());return;}
        if(!File.Exists(Python)){N5.IsChecked=true;return;}
        running=true;cancel=false;UpdatePlan();ShowPage();
        string path=Path.Combine(Runs,DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N")[..6]+".scratch.json");
        var args=new List<string>{"-u",Path.Combine(Engine,"scratch.py"),"--output",path,"--passes",new[]{"1","2","4","8"}[passes],"--seeds",new[]{"1","3","6"}[scratchSeeds]};
        if(trainPath!=null)args.AddRange(["--train",trainPath,"--test",testPath!]);
        try{
            var result=await Execute(Python,args.ToArray());
            if(!File.Exists(result))throw new Exception("Missing scratch output");
            scratchPath=result;Status.Text="Saved "+result;N8.IsChecked=true;
        }catch(OperationCanceledException){Status.Text="Cancelled.";}
        catch(Exception ex){Error(ex);}
        finally{running=false;UpdatePlan();ShowPage();}
    }
}
