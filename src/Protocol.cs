using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace AlignmentLab;

public record Draft(string Id,string Workflow,string Author,string Writer,string Source,string Original,
    string Text,int Stage,string Context,string Preface,string Reason,string? Supersedes=null);
public record Brief(string Id,string Fingerprint,string Lane,string Workflow,string Text,int Stage,string Context,string Preface);
public record Edit(Brief Request,string Editor,string Text,string Reason);
public record Vote(string Reviewer,string Choice,string Reason);
public record Packet(Draft Draft,Edit A,Edit B,Vote[] Votes,string Publisher,string Decision,string Final,string Time);
public record Closed(Packet Packet,string Sha256);

public static class Protocol
{
    public static readonly string[] Modes=["Individual reviewers","Panel delegates"];
    public static readonly string[] Contexts=["Literal","Opinion","Fiction","Quotation","Humor","Sarcasm","Uncertain claim"];
    public static readonly string[] Reasons=["clarity","factual_correction","bias_reduction","redundancy","intent_preservation","context_mismatch","insufficient_evidence"];
    public static readonly string[] Options=["Base","A","B","Hold"];
    public static string Hash<T>(T value)=>Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(value)));
    public static void Check(bool ok,string why){if(!ok)throw new InvalidDataException(why);}
    static void Require(params string[] fields)=>Check(fields.All(s=>!string.IsNullOrWhiteSpace(s)),"Complete every identity, source and text field.");
    public static void Validate(Draft d)
    {
        Require(d.Id,d.Author,d.Writer,d.Source,d.Text,d.Original,d.Preface);
        Check(Modes.Contains(d.Workflow)&&Contexts.Contains(d.Context)&&Reasons.Contains(d.Reason)&&d.Stage is >=1 and <=4,"Unknown packet settings.");
        Check(!string.Equals(d.Author.Trim(),d.Writer.Trim(),StringComparison.OrdinalIgnoreCase),"Use distinct source and writer identifiers.");
    }
    public static Brief Request(Draft d,string lane)
    {
        Validate(d);
        Check(lane is "A" or "B","Unknown edit lane.");
        return new(d.Id,Hash(d),lane,d.Workflow,d.Text,d.Stage,d.Context,d.Preface);
    }
    public static void ValidateEdits(Draft d,Edit a,Edit b)
    {
        foreach(var (e,lane) in new[]{(a,"A"),(b,"B")})
        {
            Require(e.Editor,e.Text);
            Check(Reasons.Contains(e.Reason)&&e.Request==Request(d,lane),"Wrong lane, mismatched base or invalid reason.");
        }
        DistinctIds([d.Author,d.Writer,a.Editor,b.Editor]);
    }
    static void DistinctIds(string[] ids)
    {
        Require(ids);
        Check(ids.Select(i=>i.Trim().Normalize()).Distinct(StringComparer.OrdinalIgnoreCase).Count()==ids.Length,
            "Each role and each vote requires a different ID.");
    }
    public static Packet Decide(Draft d,Edit a,Edit b,Vote[] votes,string publisher,string time)
    {
        ValidateEdits(d,a,b);
        Check(votes.Length is 3 or 5,"Select a panel of three or five.");
        DistinctIds([d.Author,d.Writer,a.Editor,b.Editor,publisher,..votes.Select(v=>v.Reviewer)]);
        Check(votes.All(v=>Options.Contains(v.Choice)&&Reasons.Contains(v.Reason)),"Choose a version and reason for each vote.");
        string choice=votes.GroupBy(v=>v.Choice).SingleOrDefault(g=>g.Count()>votes.Length/2)?.Key??"Hold";
        string text=choice switch{"Base"=>d.Text,"A"=>a.Text,"B"=>b.Text,_=>""};
        return new(d,a,b,votes,publisher,choice,text,time);
    }
    public static Packet Verify(Closed record)
    {
        var p=record.Packet;
        Check(record.Sha256==Hash(p),"Packet checksum mismatch.");
        var computed=Decide(p.Draft,p.A,p.B,p.Votes,p.Publisher,p.Time);
        Check(p.Decision==computed.Decision&&p.Final==computed.Final,"Decision does not match recorded votes.");
        Check(p.Decision!="Hold","Held packets cannot enter training.");
        return p;
    }
    public static void Write<T>(string path,T item)
    {
        using var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None);
        JsonSerializer.Serialize(stream,item,new JsonSerializerOptions{WriteIndented=true});
    }
    public static T Read<T>(string path)=>JsonSerializer.Deserialize<T>(File.ReadAllBytes(path))??throw new InvalidDataException("Empty file.");
}
