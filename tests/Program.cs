using AIAlignmentLab;
using System.Text.Json;

int passed=0;
void Assert(bool ok,string what){if(!ok)throw new Exception("Failed: "+what);passed++;}
void Reject(Action action,string what)
{
    try{action();}catch(InvalidDataException){passed++;return;}
    throw new Exception("Accepted something invalid: "+what);
}

// Passages
Assert(Desk.Split("One.\r\n\r\nTwo.\n  \nThree.").Length==3,"blank lines split passages");
Assert(Desk.Split("One line\nsame passage").Length==1,"single newline stays in a passage");

// A full round
var d=Desk.Create("Bus","test","Rude intro.\n\n\"Perfect timing,\" Sam said.");
Assert(Desk.Status(d)==Step.Write,"new document waits for Panel 1");
Reject(()=>Desk.Request(d,"A"),"edit request before a rewrite");
d=Desk.Write(d,"P1","\"Perfect timing,\" Sam said.\n\nThe bus left early.","removed insult","Sarcasm",4,"This is sarcasm.");
Assert(Desk.Status(d)==Step.EditA,"rewrite moves to edit panels");
Reject(()=>Desk.Write(d,"P1","again","","Sarcasm",4,"x"),"second rewrite in one round");
Reject(()=>Desk.Write(Desk.Create("t","s","o"),"P1","text","","Sarcasm",4,""),"missing preface below stage 6");
Assert(Desk.Write(Desk.Create("t","s","o"),"P1","text","","Real world",6,"")!=null,"stage 6 needs no preface");

var req=Desk.Request(d,"A");
string json=JsonSerializer.Serialize(req);
Assert(!json.Contains("Rude intro"),"edit request never contains the original");
Assert(req.Passages.Length==2,"edit request carries the rewrite passages");

Reject(()=>Desk.Edit(d,"A","P1",req.Passages,"",req.Basis),"Panel 1 member on an edit panel");
Reject(()=>Desk.Edit(d,"A","P2",["only one"],"",req.Basis),"changing the passage count");
Reject(()=>Desk.Edit(d,"A","P2",req.Passages,"","wrong-basis"),"edits to a different rewrite");
d=Desk.Edit(d,"A","P2",["\"Perfect timing,\" Sam said.","The bus left two minutes early."],"",req.Basis);
Reject(()=>Desk.Edit(d,"B","p2",req.Passages,"",req.Basis),"same people on both edit panels (case-insensitive)");
Reject(()=>Desk.Edit(d,"A","P5",req.Passages,"",req.Basis),"second Edit A");
d=Desk.Edit(d,"B","P3",req.Passages,"",req.Basis);
Assert(Desk.Status(d)==Step.Decide,"both edits move to Panel 4");

// Votes
Assert(Desk.Winner(new(2,1,0,0),3)==0,"2 of 3 keeps the rewrite");
Assert(Desk.Winner(new(1,1,1,0),3)==3,"three-way split holds");
Assert(Desk.Winner(new(2,2,1,0),5)==3,"no majority of 5 holds");
Assert(Desk.Winner(new(0,0,3,2),5)==2,"3 of 5 takes Edit B");
Reject(()=>Desk.Winner(new(1,1,0,0),3),"missing votes");
Reject(()=>Desk.Decide(d,"P4",4,[new(4,0,0,0),new(4,0,0,0)],"Sarcasm",4,"x",""),"even panel size");
Reject(()=>Desk.Decide(d,"P2",3,[new(3,0,0,0),new(3,0,0,0)],"Sarcasm",4,"x",""),"edit panel member on Panel 4");
Reject(()=>Desk.Decide(d,"P4",3,[new(3,0,0,0)],"Sarcasm",4,"x",""),"a passage without votes");

var approved=Desk.Decide(d,"P4",3,[new(3,0,0,0),new(1,2,0,0)],"Sarcasm",4,"This is sarcasm.","");
Assert(Desk.Status(approved)==Step.Approved,"majorities approve");
var final=Desk.Final(approved)!;
Assert(final[0]=="\"Perfect timing,\" Sam said."&&final[1]=="The bus left two minutes early.","per-passage choices are applied");
var rows=Desk.Corpus([approved]);
Assert(rows.Length==2&&rows.All(r=>r.Stage==4&&r.Preface=="This is sarcasm."),"corpus rows per passage with preface and stage");
Assert(!JsonSerializer.Serialize(rows).Contains("Rude intro")&&!JsonSerializer.Serialize(rows).Contains("P4"),"corpus leaves out originals and panel names");

var held=Desk.Decide(d,"P4",3,[new(3,0,0,0),new(1,1,1,0)],"Sarcasm",4,"This is sarcasm.","");
Assert(Desk.Status(held)==Step.Held&&Desk.Final(held)==null,"one held passage holds the document");
Assert(Desk.Corpus([held]).Length==0,"held documents never enter training");
Reject(()=>Desk.Restart(approved),"restarting an approved document");
var again=Desk.Restart(held);
Assert(again.Rounds.Length==2&&Desk.Status(again)==Step.Write&&again.Rounds[0]==held.Rounds[0],"new round keeps the old one unchanged");

// Diff
var diff=Diff.Words("The bus left early.","The bus left two minutes early.");
Assert(diff.Any(p=>p.Kind==Change.Added&&p.Text.Contains("two minutes"))&&!diff.Any(p=>p.Kind==Change.Removed),"word diff finds an insertion");

var swap=Diff.Words("In my view, the park","I think the park");
Assert(swap.Count==3&&swap[0]==(Change.Removed,"In my view, ")&&swap[1]==(Change.Added,"I think ")&&swap[2]==(Change.Same,"the park"),"replaced words stay grouped");
Assert(string.Concat(swap.Where(p=>p.Kind!=Change.Removed).Select(p=>p.Text))=="I think the park","added and unchanged text rebuild the edit");

// Files round-trip
string dir=Path.Combine(Path.GetTempPath(),"ai-alignment-lab-test-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(dir);
try{
    Desk.Save(dir,approved);
    var back=Desk.Load(dir).Single();
    Assert(JsonSerializer.Serialize(back)==JsonSerializer.Serialize(approved),"documents survive saving");
}finally{Directory.Delete(dir,true);}

Console.WriteLine($"{passed} review-desk checks passed");
