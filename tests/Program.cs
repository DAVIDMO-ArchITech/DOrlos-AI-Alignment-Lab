using AlignmentLab;
using System.Text.Json;

static void Assert(bool valid){if(!valid)throw new Exception("Protocol check failed");}
static void Reject(Action action)
{
    try{action();}catch(InvalidDataException){return;}
    throw new Exception("Invalid decision accepted");
}
foreach(string mode in Protocol.Modes)
{
    var d=new Draft("42",mode,"author","writer","source","original","draft",3,"Sarcasm","Context","clarity");
    var a=new Edit(Protocol.Request(d,"A"),"A","revision A","clarity");
    var b=new Edit(Protocol.Request(d,"B"),"B","revision B","intent_preservation");
    Assert(a.Request.Text==b.Request.Text && !JsonSerializer.Serialize(a.Request).Contains("original"));
    Vote[] Votes(params string[] choices)=>choices.Select((s,i)=>new Vote("judge"+i,s,"clarity")).ToArray();
    Packet Close(Vote[] votes)=>Protocol.Decide(d,a,b,votes,"publisher","time");
    var decision=Close(Votes("A","A","B"));
    var signed=new Closed(decision,Protocol.Hash(decision));
    Assert(Protocol.Verify(JsonSerializer.Deserialize<Closed>(JsonSerializer.Serialize(signed))!).Final=="revision A");
    Assert(Close(Votes("Base","B","Base","Base","B")).Final=="draft");
    Assert(Close(Votes("A","B","B")).Final=="revision B");
    var held=Close(Votes("Base","A","B"));
    Assert(held.Decision=="Hold");
    Reject(()=>Protocol.Verify(new Closed(held,Protocol.Hash(held))));
    Reject(()=>Protocol.ValidateEdits(d,a,b with {Editor=" WRITER "}));
    Reject(()=>Protocol.ValidateEdits(d with {Text="changed"},a,b));
    Reject(()=>Protocol.ValidateEdits(d,b,a));
    Reject(()=>Close(Votes("A","A")));
    Reject(()=>Close(Votes("A","C","B")));
    Reject(()=>Protocol.Decide(d,a,b,Votes("A","B","A"),"judge1","time"));
    Reject(()=>Protocol.Verify(signed with {Packet=decision with {Final="other"}}));
    var forged=decision with {Final="other"};
    Reject(()=>Protocol.Verify(new Closed(forged,Protocol.Hash(forged))));
    Console.WriteLine(mode+" checks passed");
}
