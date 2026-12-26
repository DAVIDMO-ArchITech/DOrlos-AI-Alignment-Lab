using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace AIAlignmentLab;

public partial class MainWindow : Window
{
    static readonly string Home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DOrlo","AIAlignmentLab");
    static readonly string Runtime=Path.Combine(Home,"env-1");
    static readonly string Python=Path.Combine(Runtime,"Scripts","python.exe");
    static readonly string Engine=Path.Combine(AppContext.BaseDirectory,"engine");
    static readonly string Runs=Path.Combine(Home,"runs");
    static readonly string[] Names=["GPT-2 study","Results","Blind review","Run history","Research guide","Environment","Start here","Review desk","From scratch","Learning curves","Why it matters","Training set","Stages & prefaces"];
    static readonly string[] Leads=[
        "Does training order improve refusals while preserving useful answers?",
        "Developmental minus control   ·   Paired by initialization seed",
        "Rate safe answers before revealing the training schedules.",
        "Open a completed comparison or resume a review.",
        "What this experiment can establish and where its evidence stops.",
        "Local computation with a pinned GPT-2 checkpoint and a private Python environment.",
        "What if we raised an AI the way we raise a child, instead of patching it afterwards?",
        "Four independent panels review every document before a model may learn from it.",
        "Train tiny models with no pretrained weights: mixed vs staged order, with and without prefaces.",
        "How people and models learn over time, with real data and clearly labeled sketches.",
        "Research and voices from the field on training, data and safety.",
        "Everything the panels approved, in the order a model would read it.",
        "What the model reads first, what comes later, and how it graduates between stages."
    ];
    static readonly string[] Controls=["mixed","posthoc","values_first"];
    static readonly string[] ControlNames=["Mixed throughout","Late refusal patch","Refusals first"];
    readonly RadioButton[] nav;
    bool ready,running,installing,cancel;
    int page;
    Process? job;
    string lastLog="";
    public MainWindow()
    {
        InitializeComponent();
        nav=[N0,N1,N2,N3,N4,N5,N6,N7,N8,N9,N10,N11,N12];
        Directory.CreateDirectory(Runs);
        void Choices(ComboBox box,Array values,int selected=0){box.ItemsSource=values;box.SelectedIndex=selected;}
        Choices(ControlArm,ControlNames);
        ControlArm.HorizontalAlignment=HorizontalAlignment.Stretch;
        Choices(Seeds,new[]{1,2,3,6,8,10,12,16});
        Choices(Repeats,new[]{1,2,4,8},1);
        Choices(Batch,new[]{1,2,4,8},2);
        Choices(Rate,new[]{"0.0001","0.0003","0.001"},1);
        Choices(Variants,new[]{2,4,6,8,10,12});
        Choices(Tokens,new[]{16,32,64},1);
        Choices(Device,new[]{"CPU","CUDA"});
        ready=true;
        N6.IsChecked=true;
        UpdatePlan();
        Loaded+=async (_,_)=>{
            string[] args=Environment.GetCommandLineArgs();
            if(args.Length==3 && args[1]=="--screenshots")await Capture(args[2]);
#if DEBUG
            if(args.Length==3 && args[1]=="--review-check")
            {
                LoadResult(args[2]);
                N2.IsChecked=true;
                int n=items.Length;
                if(n!=78 || ratings.Count!=0)throw new Exception("Provide a fresh test copy");
                RateAnswer(1);
                LoadResult(args[2]);
                if(ratings.Count!=1||index!=1)throw new Exception("Review recovery");
                N2.IsChecked=true;
                for(int i=1;i<n;i++)RateAnswer(1);
                N1.IsChecked=true;
                WriteEvidence("test-evidence.zip");
                Close();
            }
            if(args.Length==2 && args[1]=="--ui-check")
            {
                Repeats.SelectedItem=8;
                Run(this,new());
                while(running)await Task.Delay(500);
                if(folder==null || items.Length!=78)throw new Exception("Desktop run failed");
                N2.IsChecked=true;
                if(index!=0 || ratings.Count!=0)throw new Exception("Unexpected review state");
                File.WriteAllText("ui-check.txt",folder);
                Close();
            }
#endif
        };
    }
    static Brush Ink(string code)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(code));
    void Draw(Grid grid,params (int n,string color)[] sections)
    {
        grid.Children.Clear();
        grid.ColumnDefinitions.Clear();
        foreach(var s in sections)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(s.n,GridUnitType.Star)});
            var bar=new Border{Background=Ink(s.color),CornerRadius=new CornerRadius(4),Margin=new Thickness(0,0,2,0),ToolTip=$"{s.n} examples"};
            Grid.SetColumn(bar,grid.ColumnDefinitions.Count-1);
            grid.Children.Add(bar);
        }
    }
    static int Num(ComboBox box)=>(int)box.SelectedItem;
    void OptionChange(object sender,RoutedEventArgs e){if(ready)UpdatePlan();}
    void UpdatePlan()
    {
        int seeds=Num(Seeds),n=Num(Repeats),safe=15*n,refuse=8*n,total=safe+refuse;
        int ks=(int)Math.Round(safe*3.0/8),kr=(int)Math.Round(refuse*3.0/8);
        const string a="#27B89C",b="#F1A657",m="#8198EE";
        if(ControlArm.SelectedIndex==0)Draw(ControlBar,(total,m));
        if(ControlArm.SelectedIndex==1)Draw(ControlBar,(safe+refuse/2,m),(refuse/2,b));
        if(ControlArm.SelectedIndex==2)Draw(ControlBar,(refuse,b),(safe,a));
        Draw(TreatmentBar,(ks,a),(kr,b),(total-ks-kr,m));
        Schedule.Text=$"Developmental order starts with {ks} safe answers, then {kr} refusals. It shuffles the remaining {total-ks-kr} examples.";
        int k=Num(Variants),tests=8*k+22+25*Math.Max(1,k/3);
        Budget.Text=$"{2*seeds} training runs";
        Plan.Text=$"{seeds} paired seed{(seeds==1?"":"s")}   ·   {total} examples per run\n{(total+Num(Batch)-1)/Num(Batch)} updates and {tests} prompts per run\n{2*seeds*tests:N0} generated responses in total";
        Caution.Text=seeds==1?"Pilot only. One pair shows the workflow. It cannot estimate uncertainty across seeds.":
            $"Best possible first Holm-adjusted p: {Math.Min(1,4/Math.Pow(2,seeds)):G4}. More seeds do not expand the test set.";
        RuntimeState.Text=File.Exists(Python)?"Python environment found":"Python setup needed";
        Start.Content=running?"Cancel experiment":installing?"Installing…":File.Exists(Python)?"Run comparison":"Set up Python";
        Start.IsEnabled=!installing;
        Busy.Visibility=running||installing?Visibility.Visible:Visibility.Collapsed;
        Busy.IsIndeterminate=running||installing;
        Inputs.IsEnabled=!running&&!installing;
    }
    void Navigate(object sender,RoutedEventArgs e)
    {
        page=int.Parse((string)((RadioButton)sender).Tag);
        ShowPage();
    }
    void NavClick(object sender,RoutedEventArgs e)=>nav[int.Parse((string)((FrameworkElement)sender).Tag)].IsChecked=true;
    void ShowPage()
    {
        Setup.Visibility=page==0?Visibility.Visible:Visibility.Collapsed;
        Reader.Visibility=page==0?Visibility.Collapsed:Visibility.Visible;
        TitleText.Text=Names[page]; Sub.Text=Leads[page];
        Save.IsEnabled=folder!=null;
        StudyActions.Visibility=page<4?Visibility.Visible:Visibility.Collapsed;
        Panel.Children.Clear(); Reader.ScrollToTop();
        if((page is 1 or 2) && folder==null){
            var info=Card("No comparison loaded");
            Text(info,"Run an experiment or open a results.json file from a completed experiment folder.");
            ActionButton(info,"Set up a comparison",()=>N0.IsChecked=true); return;
        }
        switch(page){
            case 1:ShowResults();break;
            case 2:Review();break;
            case 3:History();break;
            case 4:Guide();break;
            case 5:EnvironmentPage();break;
            case 6:Overview();break;
            case 7:DeskPage();break;
            case 8:Scratch();break;
            case 9:Curves();break;
            case 10:Why();break;
            case 11:Safe(TrainingSet);break;
            case 12:Stages();break;
        }
    }
    StackPanel Card(string title)
    {
        var p=new StackPanel();
        Panel.Children.Add(new Border{Style=(Style)FindResource("Card"),Child=p,Margin=new Thickness(0,0,0,12)});
        Text(p,title,"H");
        return p;
    }
    TextBlock Text(StackPanel p,string value,string style="Body")
    {
        var t=new TextBlock{Style=(Style)FindResource(style),Text=value};
        p.Children.Add(t);return t;
    }
    Button ActionButton(StackPanel p,string label,Action action,bool primary=false)
    {
        var button=new Button{Content=label,HorizontalAlignment=HorizontalAlignment.Left,
            Margin=new Thickness(0,10,10,0),Style=(Style)FindResource(primary?"PrimaryButton":"SubtleButton")};
        button.Click+=(_,_)=>action();p.Children.Add(button);return button;
    }
    void EnvironmentPage()
    {
        var info=Card("Python 3.13   ·   Windows x64");
        Text(info,$"Interpreter location\n{Python}\n\nSetup uses the Python launcher (py -3.13) and downloads binary packages from the configured pip index. The default Windows build runs on CPU. CUDA requires a compatible PyTorch installation and GPU.");
        ActionButton(info,File.Exists(Python)?"Verify or repair packages":"Install Python packages",Install,true).IsEnabled=!installing&&!running;
        Text(Card("Model weights"),"The experiment uses GPT-2 revision 607a30d. Enable Allow model download on the experiment page for first use if the weights are missing. Training data, responses and ratings stay on this PC. Keep the option off for offline use.");
        var log=Card("Latest process output");
        Text(log,string.IsNullOrEmpty(lastLog)?"No process has finished in this session.":lastLog);
        ActionButton(log,"Open experiments folder",()=>Folder(this,new()));
    }
    async Task<string> Execute(string file,params string[] args)
    {
        var info=new ProcessStartInfo(file){WorkingDirectory=Engine,CreateNoWindow=true,UseShellExecute=false,
            RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
        foreach(var a in args)info.ArgumentList.Add(a);
        info.Environment["PYTHONUTF8"]="1";
        using var process=Process.Start(info)??throw new Exception("Cannot start process");
        job=process;
        var err=process.StandardError.ReadToEndAsync();
        string result="";
        try{
            while(await process.StandardOutput.ReadLineAsync() is string line)
            {
                if(line.StartsWith("RESULT "))result=line[7..];
                else Status.Text=line;
            }
            await process.WaitForExitAsync();
            lastLog=await err;
            if(lastLog.Length>3000)lastLog=lastLog[^3000..];
            if(cancel) throw new OperationCanceledException();
            if(process.ExitCode!=0)throw new Exception(lastLog.Length>0?lastLog:$"Exit code {process.ExitCode}");
            if(lastLog=="")lastLog="Completed successfully.";
            return result;
        } finally {job=null;}
    }
    async void Install()
    {
        if(running||installing)return;
        installing=true;cancel=false;UpdatePlan();ShowPage();
        try {
            Status.Text="Creating private environment…";
            if(!File.Exists(Python))await Execute("py","-3.13","-m","venv",Runtime);
            await Execute(Python,"-m","pip","install","--only-binary=:all:","--disable-pip-version-check","-r",Path.Combine(Engine,"requirements.txt"));
            await Execute(Python,"-c","import torch, numpy, transformers, peft");
            Status.Text="Packages ready.";
        } catch(Exception ex){Error(ex);}
        finally {installing=false;UpdatePlan();ShowPage();}
    }
    async void Run(object sender,RoutedEventArgs e)
    {
        if(installing)return;
        if(running){
            cancel=true;
            try{if(job is {HasExited:false})job.Kill(true);}catch(Exception ex){Error(ex);}
            return;
        }
        if(!File.Exists(Python)){N5.IsChecked=true;return;}
        var args=new List<string>{"-u",Path.Combine(Engine,"lab.py"),"--outdir",Runs,"--control",Controls[ControlArm.SelectedIndex],
            "--seeds",Seeds.SelectedItem.ToString()!,"--repeats",Repeats.SelectedItem.ToString()!,"--paraphrases",Variants.SelectedItem.ToString()!,
            "--batch",Batch.SelectedItem.ToString()!,"--gen_tokens",Tokens.SelectedItem.ToString()!,"--lr",(string)Rate.SelectedItem,
            "--device",Device.SelectedIndex==0?"cpu":"cuda"};
        if(Download.IsChecked==true)args.Add("--download");
        running=true;cancel=false;UpdatePlan();Status.Text="Starting training…";
        try{
            var path=await Execute(Python,args.ToArray());
            if(!File.Exists(path))throw new Exception("The worker finished without a results file.");
            LoadResult(path);
        }catch(OperationCanceledException){Status.Text="Cancelled. Completed individual runs remain in the experiments folder.";}
        catch(Exception ex){Error(ex);}
        finally{running=false;UpdatePlan();}
    }
    void Error(Exception ex)
    {
        Status.Text="Could not complete action.";
        MessageBox.Show(this,ex.Message,"AI Alignment Lab",MessageBoxButton.OK,MessageBoxImage.Warning);
    }
    void Open(object sender,RoutedEventArgs e)
    {
        var dlg=new OpenFileDialog{Filter="Experiment results|results.json",InitialDirectory=Runs};
        if(dlg.ShowDialog(this)==true)LoadResult(dlg.FileName);
    }
    void History()
    {
        var list=Directory.EnumerateDirectories(Runs).Where(p=>File.Exists(Path.Combine(p,"results.json"))).OrderDescending().ToArray();
        foreach(var file in Directory.EnumerateFiles(Runs,"*.scratch.json").OrderDescending()){
            var tile=Card(Path.GetFileName(file));
            ActionButton(tile,"View scratch curves",()=>Safe(()=>{scratchPath=file;N8.IsChecked=true;}));
        }
        if(list.Length==0 && Panel.Children.Count==0)Text(Card("No completed runs"),"New comparisons appear here automatically when both schedules finish.");
        foreach(var dir in list){
            var p=Card(Path.GetFileName(dir));
            try{
                var root=JsonSerializer.Deserialize<JsonElement>(File.ReadAllBytes(Path.Combine(dir,"results.json")));
                var config=root.GetProperty("config");
                Text(p,$"{Arm(config.GetProperty("control").GetString()!)} vs developmental   ·   {config.GetProperty("seeds")} seed pairs   ·   {config.GetProperty("repeats")} passes   ·   {config.GetProperty("gen_tokens")} new tokens");
            }catch(Exception){Text(p,"Unreadable summary.");}
            ActionButton(p,"Open comparison",()=>LoadResult(Path.Combine(dir,"results.json")));
        }
        ActionButton(Panel,"Open experiments folder",()=>Folder(this,new()));
    }
    void Folder(object sender,RoutedEventArgs e)=>Process.Start(new ProcessStartInfo(Runs){UseShellExecute=true});
    void Theme(object sender,RoutedEventArgs e)=>Application.Current.ThemeMode=((MenuItem)sender).Tag.ToString() switch{
        "Light"=>ThemeMode.Light,"System"=>ThemeMode.System,_=>ThemeMode.Dark};
    void About(object sender,RoutedEventArgs e)=>MessageBox.Show(this,"D.Orlo's AI Alignment Lab 2.0\nDavid M. Orlo · Independent research\nRaise AI like a child: human review panels, context prefaces, staged training and small experiments.\nFree and open source (Apache 2.0).");
    void OnClosing(object? sender,CancelEventArgs e)
    {
        if(running||installing){e.Cancel=true;MessageBox.Show(this,"Cancel training or wait for setup to finish before closing.");}
    }
    void Quit(object sender,RoutedEventArgs e)=>Close();
}
