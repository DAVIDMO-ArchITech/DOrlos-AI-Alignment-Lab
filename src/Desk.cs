using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AIAlignmentLab;

/// <summary>A context label: what a passage is, which stage it belongs to and the preface read before it.</summary>
public record Label(string Name,int Stage,string Preface);

public static class Labels
{
    public static readonly string[] Stages=["1 · Literal facts","2 · Opinions","3 · Stories and figures of speech","4 · Humor and sarcasm","5 · Hard history","6 · Real world"];
    public static readonly Label[] All=[
        new("Fact",1,"This is a plain factual statement."),
        new("Instruction",1,"These are step-by-step instructions."),
        new("Opinion",2,"This is one person's opinion. Other people may disagree."),
        new("Disagreement",2,"These are two people who disagree. Neither view is presented as the truth."),
        new("Fiction",3,"This is a made-up story. It did not really happen."),
        new("Figure of speech",3,"This uses a figure of speech. The words are not meant literally."),
        new("Joke",4,"This is a joke. It is meant to be funny, not taken as fact."),
        new("Sarcasm",4,"This is sarcasm. The speaker means the opposite of what the words say."),
        new("Hard history",5,"This describes real events that caused great harm. These acts were wrong, and the text explains why."),
        new("Real world",6,"")];
    public static Label Find(string name)=>All.FirstOrDefault(l=>l.Name==name)??throw new InvalidDataException("Unknown context label: "+name);
}

// One review round. Each step is written once and then locked; a held document starts a new round.
public record Rewrite(string Panel,string[] Passages,string Notes,string Context,int Stage,string Preface,string Time);
public record EditSet(string Lane,string Panel,string Basis,string[] Passages,string Notes,string Time);
public record Tally(int Rewrite,int A,int B,int Hold);
public record Decision(string Panel,int Members,Tally[] Votes,string Context,int Stage,string Preface,string Notes,string Time);
public record Round(Rewrite? Write=null,EditSet? A=null,EditSet? B=null,Decision? Decide=null);
public record Doc(string Id,string Title,string Source,string Original,Round[] Rounds,string Created);

/// <summary>What one edit panel receives: the rewrite only. No original, no other panel's work.</summary>
public record EditRequest(string Kind,string Doc,string Title,string Lane,string Basis,string[] Passages,string Context,int Stage,string Preface);
/// <summary>What Panel 1 receives when working from another PC.</summary>
public record WriteRequest(string Kind,string Doc,string Title,string Source,string Original);
/// <summary>What a remote panel sends back.</summary>
public record EditReturn(string Kind,string Doc,string Lane,string Panel,string Basis,string[] Passages,string Notes);
public record WriteReturn(string Kind,string Doc,string Panel,string Text,string Notes,string Context,int Stage,string Preface);
public record CorpusRow(int Stage,string Context,string Preface,string Text,string Doc,string Fingerprint);

public enum Step{Write,EditA,EditB,Decide,Approved,Held}

public static class Desk
{
    public static readonly string[] Choices=["Rewrite","Edit A","Edit B","Hold"];
    static readonly JsonSerializerOptions Pretty=new(){WriteIndented=true};

    public static void Check(bool ok,string why){if(!ok)throw new InvalidDataException(why);}
    public static string Now()=>DateTimeOffset.UtcNow.ToString("O");
    public static string Hash<T>(T value)=>Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(value)));

    /// <summary>Passages are paragraphs separated by a blank line.</summary>
    public static string[] Split(string text)=>Regex.Split(text.Replace("\r\n","\n").Trim(),@"\n\s*\n")
        .Select(p=>p.Trim()).Where(p=>p.Length>0).ToArray();

    public static Doc Create(string title,string source,string original)
    {
        Check(!string.IsNullOrWhiteSpace(title),"Give the document a title.");
        Check(!string.IsNullOrWhiteSpace(original),"Paste or open the original text.");
        return new(Guid.NewGuid().ToString("N")[..12],title.Trim(),source.Trim(),original.Trim(),[new Round()],Now());
    }

    public static Round Current(Doc d)=>d.Rounds[^1];

    public static Step Status(Doc d)
    {
        var r=Current(d);
        if(r.Write==null)return Step.Write;
        if(r.A==null)return Step.EditA;
        if(r.B==null)return Step.EditB;
        if(r.Decide==null)return Step.Decide;
        return Outcome(r).Contains(3)?Step.Held:Step.Approved;
    }

    public static string Describe(Step s)=>s switch{
        Step.Write=>"Waiting for Panel 1 to rewrite",
        Step.EditA or Step.EditB=>"Waiting for the edit panels",
        Step.Decide=>"Waiting for Panel 4 to decide",
        Step.Approved=>"Approved for training",
        _=>"Held: no majority"};

    // A round's panels must be different people.
    static void Distinct(params string?[] panels)
    {
        var ids=panels.Where(p=>p!=null).Select(p=>p!.Trim()).ToArray();
        Check(ids.All(i=>i.Length>0),"Enter a name or ID for the panel.");
        Check(ids.Distinct(StringComparer.OrdinalIgnoreCase).Count()==ids.Length,"Each panel must be made up of different people. Use a different name or ID.");
    }

    static Doc Replace(Doc d,Round r)=>d with{Rounds=[..d.Rounds[..^1],r]};

    public static Doc Write(Doc d,string panel,string text,string notes,string context,int stage,string preface)
    {
        var r=Current(d);
        Check(r.Write==null,"Panel 1 has already submitted this round.");
        var passages=Split(text);
        Check(passages.Length>0,"The rewrite is empty.");
        Labels.Find(context);
        Check(stage is >=1 and <=6,"Choose a stage from 1 to 6.");
        Check(stage==6||!string.IsNullOrWhiteSpace(preface),"Write a preface, or choose stage 6 for unlabeled text.");
        Distinct(panel);
        return Replace(d,r with{Write=new(panel.Trim(),passages,notes.Trim(),context,stage,preface.Trim(),Now())});
    }

    public static string Fingerprint(Rewrite w)=>Hash(new{w.Passages,w.Context,w.Stage,w.Preface});

    public static EditRequest Request(Doc d,string lane)
    {
        var w=Current(d).Write;
        Check(w!=null,"Panel 1 has not submitted a rewrite yet.");
        Check(lane is "A" or "B","Unknown edit panel.");
        return new("ai-alignment-lab/edit-request",d.Id,d.Title,lane,Fingerprint(w!),w!.Passages,w.Context,w.Stage,w.Preface);
    }

    public static Doc Edit(Doc d,string lane,string panel,string[] passages,string notes,string basis)
    {
        var r=Current(d);
        var w=r.Write;
        Check(w!=null,"Panel 1 has not submitted a rewrite yet.");
        Check(basis==Fingerprint(w!),"These edits were made to a different version of the rewrite.");
        Check(passages.Length==w!.Passages.Length,"Keep one box per passage. Edit inside each passage instead of adding or removing passages.");
        Check((lane=="A"?r.A:r.B)==null,$"Edit {lane} has already been submitted this round.");
        var set=new EditSet(lane,panel.Trim(),basis,passages.Select(p=>p.Trim()).ToArray(),notes.Trim(),Now());
        Distinct(w.Panel,panel,lane=="A"?r.B?.Panel:r.A?.Panel);
        return Replace(d,lane=="A"?r with{A=set}:r with{B=set});
    }

    /// <summary>Index into Choices for each passage: 0 rewrite, 1 Edit A, 2 Edit B, 3 hold. A choice needs more than half the votes.</summary>
    public static int Winner(Tally t,int members)
    {
        int[] v=[t.Rewrite,t.A,t.B,t.Hold];
        Check(v.All(x=>x>=0)&&v.Sum()==members,$"Each passage needs exactly {members} votes.");
        int best=Array.IndexOf(v,v.Max());
        return v[best]*2>members?best:3;
    }

    public static int[] Outcome(Round r)=>r.Decide==null?[]:r.Decide.Votes.Select(t=>Winner(t,r.Decide.Members)).ToArray();

    public static Doc Decide(Doc d,string panel,int members,Tally[] votes,string context,int stage,string preface,string notes)
    {
        var r=Current(d);
        Check(r.Write!=null&&r.A!=null&&r.B!=null,"Panel 4 decides after Panel 1 and both edit panels have submitted.");
        Check(r.Decide==null,"Panel 4 has already decided this round.");
        Check(members is 3 or 5 or 7,"Panel 4 has 3, 5 or 7 members.");
        Check(votes.Length==r.Write!.Passages.Length,"Record a vote for every passage.");
        foreach(var t in votes)Winner(t,members);
        Labels.Find(context);
        Check(stage is >=1 and <=6,"Choose a stage from 1 to 6.");
        Check(stage==6||!string.IsNullOrWhiteSpace(preface),"Write a preface, or choose stage 6 for unlabeled text.");
        Distinct(r.Write.Panel,r.A!.Panel,r.B!.Panel,panel);
        return Replace(d,r with{Decide=new(panel.Trim(),members,votes,context,stage,preface.Trim(),notes.Trim(),Now())});
    }

    /// <summary>The approved passages, or null when any passage is on hold.</summary>
    public static string[]? Final(Doc d)
    {
        var r=Current(d);
        if(r.Decide==null)return null;
        var won=Outcome(r);
        if(won.Contains(3))return null;
        return won.Select((c,i)=>c switch{0=>r.Write!.Passages[i],1=>r.A!.Passages[i],_=>r.B!.Passages[i]}).ToArray();
    }

    public static Doc Restart(Doc d)
    {
        Check(Status(d)==Step.Held,"Only a held document goes back to a new Panel 1.");
        return d with{Rounds=[..d.Rounds,new Round()]};
    }

    public static CorpusRow[] Corpus(IEnumerable<Doc> docs)=>docs
        .Where(d=>Status(d)==Step.Approved)
        .SelectMany(d=>{
            var r=Current(d);var dec=r.Decide!;
            string print=Hash(new{d.Id,Round=r});
            return Final(d)!.Select(text=>new CorpusRow(dec.Stage,dec.Context,dec.Preface,text,d.Id,print));
        })
        .OrderBy(x=>x.Stage).ToArray();

    // ---- Files ----
    public static string DocPath(string project,string id)=>Path.Combine(project,id+".doc.json");
    public static void Save(string project,Doc d)
    {
        string path=DocPath(project,d.Id),temp=path+".tmp";
        File.WriteAllText(temp,JsonSerializer.Serialize(d,Pretty));
        File.Move(temp,path,true);
    }
    public static Doc[] Load(string project)=>Directory.EnumerateFiles(project,"*.doc.json")
        .Select(f=>Read<Doc>(f)).OrderBy(d=>d.Created).ToArray();
    public static void Write<T>(string path,T value)=>File.WriteAllText(path,JsonSerializer.Serialize(value,Pretty),Encoding.UTF8);
    public static T Read<T>(string path)=>JsonSerializer.Deserialize<T>(File.ReadAllBytes(path))??throw new InvalidDataException("Empty file.");
}
