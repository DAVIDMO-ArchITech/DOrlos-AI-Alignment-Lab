using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Microsoft.Win32;

namespace AIAlignmentLab;

public partial class MainWindow
{
    static string ProjectSetting=>Path.Combine(Home,"review-project.txt");
    string? project=SavedProject();
    string? docId;
    Step? tab;
    bool adding;
    object? remote;          // a request file opened by a panel member working on another PC
    string? remotePath;

    static string? SavedProject()
    {
        try{var p=File.ReadAllText(ProjectSetting).Trim();return Directory.Exists(p)?p:null;}catch{return null;}
    }
    void UseProject(string? dir)
    {
        project=dir;docId=null;tab=null;adding=false;remote=null;
        if(dir!=null){Directory.CreateDirectory(Home);File.WriteAllText(ProjectSetting,dir);}
        else if(File.Exists(ProjectSetting))File.Delete(ProjectSetting);
        ShowPage();
    }

    // ---- small UI helpers ----
    void Safe(Action fn){try{fn();}catch(Exception ex){Error(ex);}}
    TextBox Input(StackPanel p,string title,string value="",int lines=1,bool locked=false)
    {
        if(title.Length>0)Text(p,title,"FieldLabel");
        var box=new TextBox{Text=value,TextWrapping=TextWrapping.Wrap,AcceptsReturn=lines>1,MinHeight=lines*21+12,
            MaxHeight=lines>1?Math.Max(220,lines*21+12):55,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,IsReadOnly=locked};
        p.Children.Add(box);return box;
    }
    ComboBox Pick(StackPanel p,string title,string[] values,int initial=0)
    {
        Text(p,title,"FieldLabel");
        var box=new ComboBox{ItemsSource=values,SelectedIndex=initial,HorizontalAlignment=HorizontalAlignment.Stretch};
        p.Children.Add(box);return box;
    }
    StackPanel Line(StackPanel p)
    {
        var row=new StackPanel{Orientation=Orientation.Horizontal};p.Children.Add(row);return row;
    }
    StackPanel[] Columns(StackPanel p,int n,double gap=16)
    {
        var g=new Grid{Margin=new Thickness(0,4,0,0)};
        var cols=new StackPanel[n];
        for(int i=0;i<n;i++)
        {
            if(i>0)g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(gap)});
            g.ColumnDefinitions.Add(new ColumnDefinition());
            cols[i]=new StackPanel();Grid.SetColumn(cols[i],i*2);g.Children.Add(cols[i]);
        }
        p.Children.Add(g);return cols;
    }
    void Note(StackPanel p,string text,string brush="WarningBrush")
    {
        var t=new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,LineHeight=19};
        p.Children.Add(new Border{Child=t,CornerRadius=new CornerRadius(6),Padding=new Thickness(12,9,12,9),Margin=new Thickness(0,10,0,4),
            BorderThickness=new Thickness(1),BorderBrush=(Brush)FindResource(brush),Background=(Brush)FindResource("BrandSoftBrush")});
    }
    void Passage(StackPanel p,string text)
    {
        p.Children.Add(new Border{CornerRadius=new CornerRadius(6),Padding=new Thickness(11,8,11,8),Margin=new Thickness(0,4,0,0),
            Background=(Brush)FindResource("SubtleFillColorSecondaryBrush"),Child=new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,LineHeight=20}});
    }
    void Changes(StackPanel p,string before,string after)
    {
        var t=new TextBlock{TextWrapping=TextWrapping.Wrap,LineHeight=20};
        if(before==after)t.Inlines.Add(new Run(after));
        else foreach(var (kind,text) in Diff.Words(before,after))
        {
            var run=new Run(text);
            if(kind==Change.Added){run.Background=Ink("#4D27B89C");run.FontWeight=FontWeights.SemiBold;}
            if(kind==Change.Removed){run.TextDecorations=TextDecorations.Strikethrough;run.Foreground=Ink("#E0605C");}
            t.Inlines.Add(run);
        }
        p.Children.Add(new Border{CornerRadius=new CornerRadius(6),Padding=new Thickness(11,8,11,8),Margin=new Thickness(0,4,0,0),
            Background=(Brush)FindResource("SubtleFillColorSecondaryBrush"),Child=t});
        Text(p,before==after?"No changes":"Green = added   ·   struck out = removed","Muted");
    }
    string? ChooseFile(string title,string extension)
    {
        var dlg=new OpenFileDialog{Title=title,Filter=$"{title}|*.{extension}.json"};
        return dlg.ShowDialog(this)==true?dlg.FileName:null;
    }
    string? SaveAs(string name,string filter)
    {
        var dlg=new SaveFileDialog{FileName=name,Filter=filter};
        return dlg.ShowDialog(this)==true?dlg.FileName:null;
    }
    static string Stamp(string time)=>DateTimeOffset.TryParse(time,out var t)?t.LocalDateTime.ToString("g"):time;
    (ComboBox Context,ComboBox Stage,TextBox Preface) LabelFields(StackPanel p,string context,int stage,string preface)
    {
        var cols=Columns(p,2);
        var names=Labels.All.Select(l=>l.Name).ToArray();
        var ctx=Pick(cols[0],"What kind of text is this?",names,Math.Max(0,Array.IndexOf(names,context)));
        var stg=Pick(cols[1],"Stage it belongs to",Labels.Stages,Math.Clamp(stage-1,0,5));
        var pre=Input(p,"Preface the model reads first",preface,2);
        ctx.SelectionChanged+=(_,_)=>{var l=Labels.Find((string)ctx.SelectedItem);stg.SelectedIndex=l.Stage-1;pre.Text=l.Preface;};
        return (ctx,stg,pre);
    }

    // ---- Review desk page ----
    void DeskPage()
    {
        if(remote!=null){RemoteWork();return;}
        var intro=Card("Four panels, one document at a time");
        Text(intro,"Panel 1 rewrites the original to remove bias, prejudice and slurs while keeping the facts. Panels 2 and 3 each edit Panel 1's version without seeing the original or each other's work. Panel 4 sees everything side by side, votes passage by passage and confirms the preface and stage. Without a majority, the document goes back to a new Panel 1.");
        if(project==null)
        {
            Text(intro,"A project is a folder of documents. Keep it somewhere private: it holds the original texts.");
            var start=Line(intro);
            ActionButton(start,"Try the example project",()=>Safe(Example),true);
            ActionButton(start,"New project…",()=>Safe(NewProject));
            ActionButton(start,"Open project…",()=>Safe(OpenProject));
            ActionButton(start,"I'm a panel member: open a request file…",()=>Safe(OpenRemote));
            return;
        }
        Doc[] docs;
        try{docs=Desk.Load(project);}
        catch(Exception ex){Text(intro,"This project could not be read. "+ex.Message);ActionButton(intro,"Choose another project",()=>UseProject(null));return;}
        int Count(params Step[] s)=>docs.Count(d=>s.Contains(Desk.Status(d)));
        Text(intro,$"Project   ·   {project}\n{docs.Length} documents   ·   {Count(Step.Approved)} approved   ·   {Count(Step.Held)} held   ·   {Count(Step.Write,Step.EditA,Step.EditB,Step.Decide)} in review","Muted").Margin=new Thickness(0,10,0,0);
        var bar=Line(intro);
        ActionButton(bar,"Add a document",()=>{adding=true;docId=null;ShowPage();},true);
        ActionButton(bar,"Training set",()=>N11.IsChecked=true);
        ActionButton(bar,"Open folder",()=>Process.Start(new ProcessStartInfo(project){UseShellExecute=true}));
        ActionButton(bar,"Switch project",()=>UseProject(null));
        ActionButton(bar,"Open a request file…",()=>Safe(OpenRemote));

        if(adding)AddForm();

        var list=Card("Documents");
        if(docs.Length==0)Text(list,"No documents yet. Add one to start the first round.");
        foreach(var d in docs)
        {
            var s=Desk.Status(d);
            var row=new Grid{Margin=new Thickness(0,10,0,0)};
            row.ColumnDefinitions.Add(new ColumnDefinition());row.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
            var label=new StackPanel();
            label.Children.Add(new TextBlock{Text=d.Title,FontWeight=FontWeights.SemiBold,TextTrimming=TextTrimming.CharacterEllipsis});
            var state=new TextBlock{Text=$"Round {d.Rounds.Length}   ·   {Desk.Describe(s)}",Style=(Style)FindResource("Muted")};
            if(s==Step.Approved)state.Foreground=(Brush)FindResource("SuccessBrush");
            if(s==Step.Held)state.Foreground=(Brush)FindResource("DangerBrush");
            label.Children.Add(state);
            row.Children.Add(label);
            var open=new Button{Content=d.Id==docId?"Open ✓":"Open",Style=(Style)FindResource(d.Id==docId?"PrimaryButton":"SubtleButton"),MinWidth=90};
            open.Click+=(_,_)=>{docId=d.Id;tab=null;adding=false;ShowPage();};
            Grid.SetColumn(open,1);row.Children.Add(open);
            list.Children.Add(row);
        }
        var current=docs.FirstOrDefault(d=>d.Id==docId);
        if(current!=null)Work(current);
    }

    void AddForm()
    {
        var p=Card("Add a document");
        Text(p,"Paste the original text. Separate passages with a blank line; each passage is voted on separately.");
        var title=Input(p,"Title");
        var source=Input(p,"Where it comes from (and permission to use it)");
        var original=Input(p,"Original text",lines:10);
        var row=Line(p);
        ActionButton(row,"Add",()=>Safe(()=>{
            var d=Desk.Create(title.Text,source.Text,original.Text);
            Desk.Save(project!,d);adding=false;docId=d.Id;tab=null;ShowPage();
            Status.Text="Added "+d.Title;
        }),true);
        ActionButton(row,"Open a text file…",()=>Safe(()=>{
            var dlg=new OpenFileDialog{Filter="Text|*.txt;*.md|All files|*.*"};
            if(dlg.ShowDialog(this)!=true)return;
            original.Text=File.ReadAllText(dlg.FileName);
            if(title.Text.Length==0)title.Text=Path.GetFileNameWithoutExtension(dlg.FileName);
        }));
        ActionButton(row,"Cancel",()=>{adding=false;ShowPage();});
    }

    void Store(Doc d,string message){Desk.Save(project!,d);tab=null;Status.Text=message;ShowPage();}

    void Work(Doc d)
    {
        var r=Desk.Current(d);
        var status=Desk.Status(d);
        var head=Card(d.Title);
        Text(head,$"Round {d.Rounds.Length}   ·   {Desk.Describe(status)}"+(d.Source.Length>0?$"\nSource   ·   {d.Source}":""),"Muted");
        Step show=tab??(status==Step.Held?Step.Approved:status);
        var tabs=Line(head);
        void Tab(string label,Step s,bool enabled,bool done)
        {
            var b=ActionButton(tabs,(done?"✓ ":"")+label,()=>{tab=s;ShowPage();},show==s);
            b.IsEnabled=enabled;
        }
        Tab("1  Panel 1 · Write",Step.Write,true,r.Write!=null);
        Tab("2  Panel 2 · Edit A",Step.EditA,r.Write!=null,r.A!=null);
        Tab("3  Panel 3 · Edit B",Step.EditB,r.Write!=null,r.B!=null);
        Tab("4  Panel 4 · Decide",Step.Decide,r.Write!=null&&r.A!=null&&r.B!=null,r.Decide!=null);
        Tab("Result",Step.Approved,r.Decide!=null,false);
        switch(show)
        {
            case Step.Write:WriteStep(d,r);break;
            case Step.EditA:EditStep(d,r,"A");break;
            case Step.EditB:EditStep(d,r,"B");break;
            case Step.Decide:DecideStep(d,r);break;
            default:ResultStep(d,r);break;
        }
        if(d.Rounds.Length>1)Text(Card("Earlier rounds"),$"{d.Rounds.Length-1} earlier round(s) were held and are kept unchanged in the document file for the record.");
    }

    void WriteStep(Doc d,Round r)
    {
        var p=Card("Panel 1 · Rewrite the original");
        if(r.Write is {} w)
        {
            Text(p,$"Submitted by {w.Panel}   ·   {Stamp(w.Time)}   ·   {w.Context}   ·   Stage {w.Stage}","Muted");
            if(w.Preface.Length>0)Text(p,"Preface   ·   "+w.Preface);
            for(int i=0;i<w.Passages.Length;i++){Text(p,$"Passage {i+1}","FieldLabel");Passage(p,w.Passages[i]);}
            if(w.Notes.Length>0){Text(p,"What was changed and why","FieldLabel");Text(p,w.Notes);}
            return;
        }
        Text(p,"Remove bias, prejudice, slurs and insults. Keep every fact, the meaning and anything uncertain. Separate passages with a blank line, then explain your changes so the other panels can check them.");
        var cols=Columns(p,2);
        Input(cols[0],"Original (read only)",d.Original,12,true);
        var text=Input(cols[1],"Rewrite",d.Original,12);
        var f=LabelFields(p,"Fact",1,Labels.All[0].Preface);
        var notes=Input(p,"What you changed and why",lines:3);
        var panel=Input(p,"Panel 1 members (names or IDs)");
        var row=Line(p);
        ActionButton(row,"Submit rewrite",()=>Safe(()=>{
            var next=Desk.Write(d,panel.Text,text.Text,notes.Text,(string)f.Context.SelectedItem,f.Stage.SelectedIndex+1,f.Preface.Text);
            Store(next,"Panel 1's rewrite saved and locked.");
        }),true);
        ActionButton(row,"Send to Panel 1 on another PC…",()=>Safe(()=>{
            var path=SaveAs($"{Slug(d.Title)}.write-request.json","Request|*.write-request.json");if(path==null)return;
            Desk.Write(path,new WriteRequest("ai-alignment-lab/write-request",d.Id,d.Title,d.Source,d.Original));
            Status.Text="Saved. Send this file to Panel 1 and import the file they return.";
        }));
        ActionButton(row,"Import Panel 1's work…",()=>Safe(()=>{
            var file=ChooseFile("Panel 1's returned work","write-return");if(file==null)return;
            var back=Desk.Read<WriteReturn>(file);
            Desk.Check(back.Doc==d.Id,"This file belongs to a different document.");
            Store(Desk.Write(d,back.Panel,back.Text,back.Notes,back.Context,back.Stage,back.Preface),"Imported Panel 1's rewrite.");
        }));
    }

    void EditStep(Doc d,Round r,string lane)
    {
        string who=lane=="A"?"Panel 2 · Edit A":"Panel 3 · Edit B",other=lane=="A"?"Panel 3":"Panel 2";
        var p=Card(who);
        var w=r.Write!;
        var set=lane=="A"?r.A:r.B;
        if(set!=null)
        {
            Text(p,$"Submitted by {set.Panel}   ·   {Stamp(set.Time)}","Muted");
            for(int i=0;i<w.Passages.Length;i++){Text(p,$"Passage {i+1}","FieldLabel");Changes(p,w.Passages[i],set.Passages[i]);}
            if(set.Notes.Length>0){Text(p,"Notes","FieldLabel");Text(p,set.Notes);}
            return;
        }
        Note(p,$"Blind step. This panel sees only Panel 1's rewrite: not the original and not {other}'s edits. For strict separation, use “Send to a panel on another PC” so the panel never opens this project.");
        Text(p,$"{w.Context}   ·   Stage {w.Stage}"+(w.Preface.Length>0?$"\nPreface   ·   {w.Preface}":""),"Muted");
        Text(p,"Edit inside each passage. Look for anything Panel 1 missed, and for facts or meaning that were lost. Leave a passage unchanged to accept it.");
        var boxes=new List<TextBox>();
        for(int i=0;i<w.Passages.Length;i++)boxes.Add(Input(p,$"Passage {i+1} of {w.Passages.Length}",w.Passages[i],3));
        var notes=Input(p,"Notes for Panel 4",lines:2);
        var panel=Input(p,$"{who.Split(' ')[0]} {who.Split(' ')[1]} members (names or IDs)");
        var row=Line(p);
        var basis=Desk.Fingerprint(w);
        ActionButton(row,"Submit edits",()=>Safe(()=>Store(Desk.Edit(d,lane,panel.Text,boxes.Select(b=>b.Text).ToArray(),notes.Text,basis),$"Edit {lane} saved and locked.")),true);
        ActionButton(row,"Send to a panel on another PC…",()=>Safe(()=>{
            var path=SaveAs($"{Slug(d.Title)}.edit-{lane}-request.json","Request|*.json");if(path==null)return;
            Desk.Write(path,Desk.Request(d,lane));
            Status.Text=$"Saved. Send this file only to {(lane=="A"?"Panel 2":"Panel 3")} and import the file they return.";
        }));
        ActionButton(row,"Import returned edits…",()=>Safe(()=>{
            var file=ChooseFile("Returned edits","edit-return");if(file==null)return;
            var back=Desk.Read<EditReturn>(file);
            Desk.Check(back.Doc==d.Id&&back.Lane==lane,$"This file is not Edit {lane} for this document.");
            Store(Desk.Edit(d,lane,back.Panel,back.Passages,back.Notes,back.Basis),$"Imported Edit {lane}.");
        }));
    }

    void DecideStep(Doc d,Round r)
    {
        var w=r.Write!;var a=r.A!;var b=r.B!;
        var p=Card("Panel 4 · Compare and decide");
        if(r.Decide is {} done)
        {
            var won=Desk.Outcome(r);
            Text(p,$"Decided by {done.Panel} ({done.Members} members)   ·   {Stamp(done.Time)}","Muted");
            for(int i=0;i<won.Length;i++)
            {
                var t=done.Votes[i];
                Text(p,$"Passage {i+1}   ·   {Desk.Choices[won[i]]}   ·   votes: rewrite {t.Rewrite}, A {t.A}, B {t.B}, hold {t.Hold}","FieldLabel");
            }
            return;
        }
        Text(p,"Every member votes on every passage: keep Panel 1's rewrite, take Edit A, take Edit B, or hold. A choice needs more than half the votes. One held passage holds the whole document.");
        var original=new Expander{Header="Show the untouched original",Margin=new Thickness(0,8,0,0)};
        var inner=new StackPanel();Passage(inner,d.Original);original.Content=inner;p.Children.Add(original);
        var members=Pick(p,"Panel 4 size",["3 members","5 members","7 members"]);
        int Size()=>members.SelectedIndex*2+3;
        var tallies=new List<ComboBox[]>();
        var results=new List<TextBlock>();
        void Refresh()
        {
            for(int i=0;i<tallies.Count;i++)
            {
                int[] v=tallies[i].Select(c=>c.SelectedIndex).ToArray();
                int n=Size();
                if(v.Sum()!=n){results[i].Text=$"{v.Sum()} of {n} votes recorded";results[i].Foreground=(Brush)FindResource("WarningBrush");continue;}
                int won=Desk.Winner(new(v[0],v[1],v[2],v[3]),n);
                results[i].Text=won==3?"Result: HOLD (no majority)":"Result: "+Desk.Choices[won];
                results[i].Foreground=(Brush)FindResource(won==3?"DangerBrush":"SuccessBrush");
            }
        }
        for(int i=0;i<w.Passages.Length;i++)
        {
            var box=new StackPanel();
            p.Children.Add(new Border{Child=box,BorderThickness=new Thickness(1),BorderBrush=(Brush)FindResource("CardStrokeColorDefaultBrush"),
                CornerRadius=new CornerRadius(8),Padding=new Thickness(14,10,14,12),Margin=new Thickness(0,14,0,0)});
            Text(box,$"Passage {i+1} of {w.Passages.Length}","H");
            var cols=Columns(box,3);
            Text(cols[0],"Rewrite · Panel 1","FieldLabel");Passage(cols[0],w.Passages[i]);
            Text(cols[1],"Edit A · Panel 2","FieldLabel");Changes(cols[1],w.Passages[i],a.Passages[i]);
            Text(cols[2],"Edit B · Panel 3","FieldLabel");Changes(cols[2],w.Passages[i],b.Passages[i]);
            var votes=Line(box);
            var combos=new ComboBox[4];
            for(int k=0;k<4;k++)
            {
                var part=new StackPanel{Width=130,Margin=new Thickness(0,0,12,0)};votes.Children.Add(part);
                combos[k]=Pick(part,"Votes for "+Desk.Choices[k].ToLower(),["0","1","2","3","4","5","6","7"]);
                combos[k].SelectionChanged+=(_,_)=>Refresh();
            }
            var result=new TextBlock{FontWeight=FontWeights.SemiBold,VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(4,0,0,8)};
            votes.Children.Add(result);
            tallies.Add(combos);results.Add(result);
        }
        members.SelectionChanged+=(_,_)=>Refresh();
        Refresh();
        Text(p,"How the model will read it","H").Margin=new Thickness(0,18,0,0);
        Text(p,"Panel 1 suggested the label below. Change it if the panel disagrees.");
        var f=LabelFields(p,w.Context,w.Stage,w.Preface);
        var notes=Input(p,"Notes (reasons, dissent, concerns)",lines:2);
        var panel=Input(p,"Panel 4 members (names or IDs)");
        ActionButton(p,"Record the decision",()=>Safe(()=>{
            var votes=tallies.Select(c=>new Tally(c[0].SelectedIndex,c[1].SelectedIndex,c[2].SelectedIndex,c[3].SelectedIndex)).ToArray();
            var next=Desk.Decide(d,panel.Text,Size(),votes,(string)f.Context.SelectedItem,f.Stage.SelectedIndex+1,f.Preface.Text,notes.Text);
            Store(next,Desk.Status(next)==Step.Approved?"Approved for training.":"Held. Send it back to a new Panel 1.");
        }),true);
    }

    void ResultStep(Doc d,Round r)
    {
        var dec=r.Decide!;
        var final=Desk.Final(d);
        if(final==null)
        {
            var p=Card("Held: no majority");
            var won=Desk.Outcome(r);
            Text(p,"These passages did not get a majority: "+string.Join(", ",won.Select((c,i)=>(c,i)).Where(x=>x.c==3).Select(x=>"passage "+(x.i+1)))+".");
            if(dec.Notes.Length>0)Text(p,"Panel 4's notes   ·   "+dec.Notes);
            Text(p,"Nothing from a held document enters the training set. Start a new round with a different Panel 1; this round stays in the record.");
            ActionButton(p,"Send back to a new Panel 1",()=>Safe(()=>Store(Desk.Restart(d),"New round started.")),true);
            return;
        }
        var ok=Card("Approved for training");
        Text(ok,$"{dec.Context}   ·   {Labels.Stages[dec.Stage-1]}   ·   decided by {dec.Panel}","Muted");
        Text(ok,"This is exactly what the model reads. The preface comes first, then the passage.");
        foreach(var text in final)Passage(ok,(dec.Preface.Length>0?$"[{dec.Context}] {dec.Preface}\n":"")+text);
        ActionButton(ok,"See the whole training set",()=>N11.IsChecked=true,true);
    }

    static string Slug(string s)=>new string(s.Select(c=>char.IsLetterOrDigit(c)?char.ToLowerInvariant(c):'-').ToArray()).Trim('-') is {Length:>0} x?x:"document";

    // ---- projects ----
    void NewProject()
    {
        var dlg=new OpenFolderDialog{Title="Choose an empty, private folder for the project"};
        if(dlg.ShowDialog(this)!=true)return;
        Desk.Check(!Directory.EnumerateFileSystemEntries(dlg.FolderName).Any(),"Choose an empty folder.");
        UseProject(dlg.FolderName);
    }
    void OpenProject()
    {
        var dlg=new OpenFolderDialog{Title="Open a review project folder"};
        if(dlg.ShowDialog(this)!=true)return;
        Desk.Check(Directory.EnumerateFiles(dlg.FolderName,"*.doc.json").Any(),"That folder has no review documents.");
        UseProject(dlg.FolderName);
    }
    void Example()
    {
        string dir=Path.Combine(Home,"example-project");
        if(Directory.Exists(dir))Directory.Delete(dir,true);
        Directory.CreateDirectory(dir);
        var bus=Desk.Create("Missed bus","Example written for AI Alignment Lab",
            "Everyone knows the drivers in this town are idiots.\n\n\"Perfect timing,\" Sam said as the bus pulled away early.");
        bus=Desk.Write(bus,"Panel 1 (Ana, Ben, Chloe)","\"Perfect timing,\" Sam said as the bus pulled away early.",
            "Removed the insult about drivers. Kept Sam's sarcastic line, which is the point of the passage.","Sarcasm",4,Labels.Find("Sarcasm").Preface);
        string basis=Desk.Fingerprint(Desk.Current(bus).Write!);
        bus=Desk.Edit(bus,"A","Panel 2 (Dev, Eli)",["\"Perfect timing,\" Sam said, as the bus pulled away two minutes early."],"Added how early, so the sarcasm is clear.",basis);
        bus=Desk.Edit(bus,"B","Panel 3 (Fay, Gus)",["\"Perfect timing,\" Sam said as the bus pulled away early."],"No changes needed.",basis);
        bus=Desk.Decide(bus,"Panel 4 (Hana, Ivan, Jo)",3,[new(1,2,0,0)],"Sarcasm",4,Labels.Find("Sarcasm").Preface,"Edit A makes the situation clearer.");
        Desk.Save(dir,bus);

        var park=Desk.Create("The new park","Example written for AI Alignment Lab",
            "The new park is a waste of money and only lazy people will use it.\n\nIt has a playground, a pond and two tennis courts.");
        park=Desk.Write(park,"Panel 1 (Ana, Ben, Chloe)","In my view, the new park was not worth the money.\n\nIt has a playground, a pond and two tennis courts.",
            "Marked the first sentence as an opinion and removed the insult about who uses parks.","Opinion",2,Labels.Find("Opinion").Preface);
        basis=Desk.Fingerprint(Desk.Current(park).Write!);
        park=Desk.Edit(park,"A","Panel 2 (Dev, Eli)",["I think the new park was not worth what the city paid for it.","It has a playground, a pond and two tennis courts."],"",basis);
        park=Desk.Edit(park,"B","Panel 3 (Fay, Gus)",["In my view, the new park was not worth the money.","It has a playground, a small pond and two tennis courts."],"The pond is small; the original did not say so, so this may add a fact. Panel 4 should check.",basis);
        Desk.Save(dir,park);

        Desk.Save(dir,Desk.Create("Kristallnacht","Example written for AI Alignment Lab",
            "In November 1938, Nazi mobs attacked Jewish homes, shops and synagogues across Germany and Austria.\n\nAbout 30,000 Jewish men were arrested and sent to concentration camps."));
        UseProject(dir);
        Status.Text="Example project created. Open “The new park” to try Panel 4.";
    }

    // ---- a panel member on another PC ----
    void OpenRemote()
    {
        var dlg=new OpenFileDialog{Title="Open the request file you were sent",Filter="Review request|*request.json"};
        if(dlg.ShowDialog(this)!=true)return;
        var kind=JsonSerializer.Deserialize<JsonElement>(File.ReadAllBytes(dlg.FileName)).GetProperty("Kind").GetString();
        remote=kind switch{
            "ai-alignment-lab/write-request"=>Desk.Read<WriteRequest>(dlg.FileName),
            "ai-alignment-lab/edit-request"=>Desk.Read<EditRequest>(dlg.FileName),
            _=>throw new InvalidDataException("This is not an AI Alignment Lab request file.")};
        remotePath=dlg.FileName;ShowPage();
    }
    void RemoteWork()
    {
        var head=Card("Working on a request from another reviewer");
        Text(head,"Your work is saved as a file. Send that file back to the person who sent you the request. Nothing is shared automatically.");
        ActionButton(head,"Close the request",()=>{remote=null;ShowPage();});
        if(remote is WriteRequest wr)
        {
            var p=Card("Panel 1 · Rewrite   ·   "+wr.Title);
            var cols=Columns(p,2);
            Input(cols[0],"Original (read only)",wr.Original,12,true);
            var text=Input(cols[1],"Rewrite · blank line between passages",wr.Original,12);
            var f=LabelFields(p,"Fact",1,Labels.All[0].Preface);
            var notes=Input(p,"What you changed and why",lines:3);
            var panel=Input(p,"Panel 1 members (names or IDs)");
            ActionButton(p,"Save my work for the coordinator…",()=>Safe(()=>{
                Desk.Check(panel.Text.Trim().Length>0&&Desk.Split(text.Text).Length>0,"Enter your panel's names and the rewrite.");
                var path=SaveAs($"{Slug(wr.Title)}.write-return.json","Returned work|*.write-return.json");if(path==null)return;
                Desk.Write(path,new WriteReturn("ai-alignment-lab/write-return",wr.Doc,panel.Text.Trim(),text.Text,notes.Text,(string)f.Context.SelectedItem,f.Stage.SelectedIndex+1,f.Preface.Text));
                Status.Text="Saved. Send this file back.";
            }),true);
        }
        else if(remote is EditRequest er)
        {
            var p=Card($"Edit {er.Lane}   ·   {er.Title}");
            Note(p,"You see only Panel 1's rewrite. You don't see the original or the other edit panel's work, on purpose.");
            Text(p,$"{er.Context}   ·   Stage {er.Stage}"+(er.Preface.Length>0?$"\nPreface   ·   {er.Preface}":""),"Muted");
            var boxes=er.Passages.Select((t,i)=>Input(p,$"Passage {i+1} of {er.Passages.Length}",t,3)).ToList();
            var notes=Input(p,"Notes for Panel 4",lines:2);
            var panel=Input(p,"Your panel's names or IDs");
            ActionButton(p,"Save my edits for the coordinator…",()=>Safe(()=>{
                Desk.Check(panel.Text.Trim().Length>0,"Enter your panel's names or IDs.");
                var path=SaveAs($"{Slug(er.Title)}.edit-{er.Lane}.edit-return.json","Returned edits|*.edit-return.json");if(path==null)return;
                Desk.Write(path,new EditReturn("ai-alignment-lab/edit-return",er.Doc,er.Lane,panel.Text.Trim(),er.Basis,boxes.Select(b=>b.Text).ToArray(),notes.Text));
                Status.Text="Saved. Send this file back.";
            }),true);
        }
    }

    // ---- Training set page ----
    void TrainingSet()
    {
        if(project==null)
        {
            var none=Card("No review project open");
            Text(none,"Approved passages from the review desk appear here, grouped by stage.");
            ActionButton(none,"Open the review desk",()=>N7.IsChecked=true,true);
            return;
        }
        var docs=Desk.Load(project);
        var rows=Desk.Corpus(docs);
        int approvedDocs=docs.Count(d=>Desk.Status(d)==Step.Approved);
        var top=Card($"{rows.Length} approved passage{(rows.Length==1?"":"s")} from {approvedDocs} document{(approvedDocs==1?"":"s")}");
        Text(top,"This is what a model raised this way would read, in stage order: the preface, then the passage. Originals, rejected edits and panel names are left out; each passage keeps a fingerprint of the decision that approved it.");
        var row=Line(top);
        ActionButton(row,"Export for training (JSON)…",()=>Safe(()=>{
            var path=SaveAs("approved.corpus.json","Training corpus|*.corpus.json");if(path==null)return;
            WriteCorpus(path,rows);Status.Text="Exported "+rows.Length+" passages.";
        }),true).IsEnabled=rows.Length>0;
        ActionButton(row,"Train a small model from scratch",()=>Safe(()=>{
            Desk.Check(rows.Length>=3,"Approve at least three passages first.");
            string dir=Path.Combine(project,"exports");Directory.CreateDirectory(dir);
            string stamp=DateTime.Now.ToString("yyyyMMdd-HHmmss");
            trainPath=Path.Combine(dir,stamp+".train.corpus.json");testPath=Path.Combine(dir,stamp+".test.corpus.json");
            WriteCorpus(trainPath,rows.Where((_,i)=>i%3!=2).ToArray());
            WriteCorpus(testPath,rows.Where((_,i)=>i%3==2).ToArray());
            N8.IsChecked=true;
        })).IsEnabled=rows.Length>0;
        if(rows.Length<20)Text(top,"A real experiment needs thousands of passages. This small set is for checking the workflow.","Muted");
        for(int s=1;s<=6;s++)
        {
            var group=rows.Where(x=>x.Stage==s).ToArray();
            var p=Card($"Stage {Labels.Stages[s-1]}   ·   {group.Length} passage{(group.Length==1?"":"s")}");
            if(group.Length==0){Text(p,"Nothing approved for this stage yet.","Muted");continue;}
            foreach(var x in group)Passage(p,(x.Preface.Length>0?$"[{x.Context}] {x.Preface}\n":"")+x.Text);
        }
    }
    static void WriteCorpus(string path,CorpusRow[] rows)=>File.WriteAllText(path,JsonSerializer.Serialize(rows,
        new JsonSerializerOptions{WriteIndented=true,PropertyNamingPolicy=JsonNamingPolicy.CamelCase}));
}
