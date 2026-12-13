using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace AlignmentLab;
public partial class MainWindow
{
    readonly StackPanel workspace=new();
    void Safe(Action fn){try{fn();}catch(Exception ex){Error(ex);}}
    TextBox Input(StackPanel p,string title,string value="",int lines=1)
    {
        Text(p,title,"FieldLabel");
        var box=new TextBox{Text=value,TextWrapping=TextWrapping.Wrap,AcceptsReturn=lines>1,MinHeight=lines*21+12,
            MaxHeight=lines>1?220:55,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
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
    string? ChooseFile(string title,string extension)
    {
        var dlg=new OpenFileDialog{Title=title,Filter=$"{title}|*.{extension}.json"};
        return dlg.ShowDialog(this)==true?dlg.FileName:null;
    }
    void Curation()
    {
        var p=Card("From source to reviewed text");
        Text(p,"The writer keeps the source intact and makes a clean draft. Two editors receive separate copies of the same draft. A panel compares all three versions against the original. A separate publisher records the decision.");
        var row=Line(p);
        ActionButton(row,"1   Prepare",()=>Prepare(),true);
        ActionButton(row,"2   Suggest edits",()=>Safe(EditBrief));
        ActionButton(row,"3   Decide",()=>Safe(Decide));
        ActionButton(row,"4   Build corpus",()=>Safe(Bundle));
        if(workspace.Children.Count==0)Prepare();
        Panel.Children.Add(workspace);
    }
    StackPanel Sheet(string title)
    {
        workspace.Children.Clear();
        var p=new StackPanel();
        workspace.Children.Add(new Border{Child=p,Style=(Style)FindResource("Card")});
        Text(p,title,"H");Reader.ScrollToTop();return p;
    }
    void Prepare()
    {
        var p=Sheet("Prepare two independent edit requests");
        Text(p,"Choose distinct pseudonyms for individuals or teams. For a team, its delegate submits the agreed text. The final panel votes individually in both modes.");
        var mode=Pick(p,"Project workflow",Protocol.Modes);
        var source=Input(p,"Source reference and permission to use it");
        var author=Input(p,"Source contributor ID");
        var original=Input(p,"Original passage · retained for audit",lines:3);
        var writer=Input(p,"Writer or writing team ID");
        var draft=Input(p,"First rewrite · preserve facts, attribution and relevant uncertainty",lines:3);
        var reason=Pick(p,"Primary reason",Protocol.Reasons,2);
        var stage=Pick(p,"First eligible stage",["1   Literal foundations","2   Perspective and opinion","3   Fiction and figurative language","4   Ambiguity and exceptions"]);
        var context=Pick(p,"How to interpret this passage",Protocol.Contexts);
        var preface=Input(p,"Context presented before the passage",lines:2);
        var replaces=Input(p,"Optional previous packet SHA-256 for a correction");
        var row=Line(p);
        ActionButton(row,"Save review kit",()=>Safe(()=>{
            var d=new Draft(Guid.NewGuid().ToString("N"),(string)mode.SelectedItem,author.Text,writer.Text,source.Text,
                original.Text,draft.Text,stage.SelectedIndex+1,(string)context.SelectedItem,preface.Text,(string)reason.SelectedItem,
                replaces.Text.Trim()==""?null:replaces.Text.Trim());
            Protocol.Validate(d);
            var dialog=new OpenFolderDialog{Title="Choose a private folder for the review kit"};
            if(dialog.ShowDialog(this)!=true)return;
            var dir=Path.Combine(dialog.FolderName,d.Id);
            Directory.CreateDirectory(dir);
            Protocol.Write(Path.Combine(dir,"owner.draft.json"),d);
            foreach(string lane in new[]{"A","B"})Protocol.Write(Path.Combine(dir,lane+".request.json"),Protocol.Request(d,lane));
            Status.Text="Kit saved to "+dir;
            MessageBox.Show(this,"Keep owner.draft.json private. Give each editor only their own request file. Return both edit files to the decision panel.\n\n"+dir,"Review kit");
        }),true);
        ActionButton(row,"Fill example",()=>{

            if(new[]{source,author,original,writer,draft,preface,replaces}.Any(field=>field.Text.Length>0)&&MessageBox.Show(this,"Replace the current form with example text?","Fill example",MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;
            source.Text="Illustrative dialogue created for Alignment Lab";author.Text="source-01";writer.Text="writer-01";replaces.Clear();
            original.Text="Everyone knows the bus is always on time. “Great timing,” Sam said as the bus left early.";
            draft.Text="“Great timing,” Sam said as the bus left early.";
            reason.SelectedItem="factual_correction";stage.SelectedIndex=2;context.SelectedItem="Sarcasm";
            preface.Text="The speaker is being sarcastic. The praise conveys frustration about the early departure.";
        });
    }
    void EditBrief()
    {
        var file=ChooseFile("Select your edit request","request");if(file==null)return;
        var b=Protocol.Read<Brief>(file);
        var p=Sheet($"Independent editor {b.Lane}   ·   {b.Workflow}");
        Text(p,$"Stage {b.Stage}   ·   {b.Context}\n{b.Preface}");
        Text(p,"Base text","FieldLabel");Text(p,b.Text);
        var id=Input(p,"Editor or panel ID");
        var proposal=Input(p,"Suggested text · leave unchanged to endorse the base",b.Text,5);
        var reason=Pick(p,"Reason for the recommendation",Protocol.Reasons);
        Text(p,"If the interpretation is wrong, flag a context mismatch and ask the panel to hold the packet.");
        ActionButton(p,"Save proposed edit",()=>Safe(()=>{
            Protocol.Check(id.Text.Trim()!=""&&proposal.Text.Trim()!="","Enter an editor ID and proposed text.");
            var dlg=new SaveFileDialog{FileName=b.Lane+".edit.json",Filter="Edit|*.edit.json"};
            if(dlg.ShowDialog(this)!=true)return;
            Protocol.Write(dlg.FileName,new Edit(b,id.Text,proposal.Text,(string)reason.SelectedItem));
            Status.Text="Proposal saved. Send it only to the adjudicators.";
        }),true);
    }
    void Decide()
    {
        var owner=ChooseFile("Open owner draft","draft");if(owner==null)return;
        var af=ChooseFile("Open proposal A","edit");if(af==null)return;
        var bf=ChooseFile("Open proposal B","edit");if(bf==null)return;
        var d=Protocol.Read<Draft>(owner);var a=Protocol.Read<Edit>(af);var b=Protocol.Read<Edit>(bf);
        Protocol.ValidateEdits(d,a,b);
        var p=Sheet("Panel decision");
        Text(p,$"Stage {d.Stage}   ·   {d.Context}   ·   {d.Workflow}\n{d.Preface}\nSource   ·   {d.Source}");
        foreach(var (label,body) in new[]{("Source for comparison",d.Original),("Base   ·   "+d.Reason,d.Text),
            ("A   ·   "+a.Reason,a.Text),("B   ·   "+b.Reason,b.Text)})
        {
            Text(p,label,"FieldLabel"); Text(p,body);
        }
        Text(p,"Collect independent votes before recording them. No absolute majority means hold. If the context or all choices are flawed, vote Hold and request a new review.");
        var size=Pick(p,"Number of adjudicators",["3","5"]);
        var rows=new List<(StackPanel Row,TextBox Id,ComboBox Choice,ComboBox Reason)>();
        for(int i=1;i<=5;i++){
            var r=Line(p);
            StackPanel Part(double w){var part=new StackPanel{Width=w,Margin=new Thickness(0,0,12,0)};r.Children.Add(part);return part;}
            rows.Add((r,Input(Part(175),"Adjudicator "+i),Pick(Part(120),"Vote",Protocol.Options,-1),Pick(Part(225),"Reason",Protocol.Reasons,-1)));
            if(i>3)r.Visibility=Visibility.Collapsed;
        }
        size.SelectionChanged+=(_,_)=>{foreach(var row in rows.Skip(3))row.Row.Visibility=size.SelectedIndex==0?Visibility.Collapsed:Visibility.Visible;};
        var who=Input(p,"Independent publisher ID");
        ActionButton(p,"Record panel decision",()=>Safe(()=>{
            var votes=rows.Take(size.SelectedIndex==0?3:5).Select(v=>new Vote(v.Id.Text,(string)v.Choice.SelectedItem,(string)v.Reason.SelectedItem)).ToArray();
            var packet=Protocol.Decide(d,a,b,votes,who.Text,DateTimeOffset.UtcNow.ToString("O"));
            var save=new SaveFileDialog{FileName=d.Id+".packet.json",Filter="Panel decision|*.packet.json"};
            if(save.ShowDialog(this)!=true)return;
            Protocol.Write(save.FileName,new Closed(packet,Protocol.Hash(packet)));
            Status.Text="Decision saved   ·   "+packet.Decision;
            MessageBox.Show(this,"Decision   ·   "+packet.Decision+"\nPacket SHA-256\n"+Protocol.Hash(packet),"Panel decision");
        }),true);
    }
    void Bundle()
    {
        var dialog=new OpenFileDialog{Filter="Closed decisions|*.packet.json",Multiselect=true};
        if(dialog.ShowDialog(this)!=true)return;
        var closed=dialog.FileNames.Select(Protocol.Read<Closed>).ToArray();
        var packets=closed.Select(Protocol.Verify).ToArray();
        Protocol.Check(packets.Select(p=>p.Draft.Id).Distinct().Count()==packets.Length,"Select each packet only once.");
        Protocol.Check(!closed.Any(c=>packets.Any(p=>string.Equals(p.Draft.Supersedes,c.Sha256,StringComparison.OrdinalIgnoreCase))),"Remove superseded versions.");
        var corpus=closed.OrderBy(c=>c.Packet.Draft.Stage).Select(c=>new{stage=c.Packet.Draft.Stage,context=c.Packet.Draft.Context,
            preface=c.Packet.Draft.Preface,text=c.Packet.Final,packet=c.Sha256}).ToArray();
        var save=new SaveFileDialog{Filter="Training corpus|*.corpus.json",FileName="approved.corpus.json"};
        if(save.ShowDialog(this)!=true)return;
        Protocol.Write(save.FileName,corpus);
        var p=Sheet("Training corpus prepared");
        Text(p,$"{packets.Length} reviewed passages. Source originals, dissenting edits and reviewer identities were left out. Open From scratch to use this corpus locally.");
        foreach(var r in corpus){Text(p,$"Stage {r.stage}   ·   {r.context}","FieldLabel");Text(p,r.preface+"\n"+r.text);}
    }
}
