using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AIAlignmentLab;

public partial class MainWindow
{
    void Figure(StackPanel p,string name)
    {
        var img=new Image{Source=new BitmapImage(new Uri($"pack://application:,,,/figures/{name}")),Stretch=Stretch.Uniform,MaxWidth=1050};
        RenderOptions.SetBitmapScalingMode(img,BitmapScalingMode.HighQuality);
        p.Children.Add(new Border{Child=img,Background=Brushes.White,CornerRadius=new CornerRadius(8),Padding=new Thickness(10),
            Margin=new Thickness(0,12,0,4),HorizontalAlignment=HorizontalAlignment.Left});
    }
    void Link(StackPanel p,string label,string url)
    {
        var t=new TextBlock{Margin=new Thickness(0,6,0,0),TextWrapping=TextWrapping.Wrap};
        var h=new Hyperlink(new Run(label)){NavigateUri=new Uri(url),ToolTip=url};
        h.RequestNavigate+=(_,e)=>Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri){UseShellExecute=true});
        t.Inlines.Add(h);p.Children.Add(t);
    }

    void Overview()
    {
        var a=Card("Raise it, don't patch it");
        Text(a,"Today's language models learn from a huge scrape of the internet: facts, fiction, jokes, sarcasm, propaganda and hate, mixed together with no labels. Safety is added afterwards with feedback training, refusals and filters. The bad patterns are still inside, and jailbreaks or a single bad instruction can bring them back.");
        Text(a,"We don't raise children that way. Adults choose what a child reads, explain what they don't understand (\"that was sarcasm, he meant the opposite\") and save the hard topics until the child is ready. This lab asks what kind of model we would get if we trained it like that from the ground up.").Margin=new Thickness(0,8,0,0);
        Figure(a,"01-patch-vs-raise.png");

        var b=Card("1   People review the material first");
        Text(b,"Four separate panels handle every document. Panel 1 rewrites it to remove bias, prejudice and slurs. Panels 2 and 3 edit that rewrite independently, without seeing each other or the original. Panel 4 sees everything and votes passage by passage. Without a majority, the document goes back to a new Panel 1, so nothing slips through on one person's say-so.");
        Figure(b,"02-review-panels.png");
        ActionButton(b,"Open the review desk",()=>N7.IsChecked=true,true);

        var c=Card("2   Context comes before content   ·   3   Topics arrive in stages");
        Text(c,"A model can't ask \"was that a joke?\", so the answer goes in front of the text as a short preface. Literal facts come first; opinions, stories, humor and hard history follow, each opened only after the model passes a check. The labels thin out as the model learns to tell the difference on its own.");
        Figure(c,"03-curriculum-stages.png");
        var row=Line(c);
        ActionButton(row,"Stages & prefaces",()=>N12.IsChecked=true,true);
        ActionButton(row,"Learning curves",()=>N9.IsChecked=true);
        ActionButton(row,"Why it matters",()=>N10.IsChecked=true);

        var d=Card("Try it");
        Text(d,"Open the review desk and choose “Try the example project” to walk through all four panels with sample documents. Approved passages collect in the training set, and you can train a tiny model from scratch on them to compare staged and prefaced training against ordinary mixed training.");
        var go=Line(d);
        ActionButton(go,"Review desk",()=>N7.IsChecked=true,true);
        ActionButton(go,"Train from scratch",()=>N8.IsChecked=true);
        var q=Card("Open questions");
        Text(q,"Who sits on a panel, and how do we stop a panel from sharing one blind spot? What should happen to texts no panel can agree on? When does a preface help, and when does it give away the answer? Can a model raised this way still recognise hate when it meets it unlabeled? These are open for discussion.");
        Link(q,"Join the discussion on GitHub","https://github.com/DAVIDMO-ArchITech/DOrlos-AI-Alignment-Lab/discussions");
    }

    void Why()
    {
        var a=Card("Pieces of the idea that researchers have already tested");
        Text(a,"Nobody has tested the whole plan yet. These studies each test one part of it.");
        Figure(a,"07-research-so-far.png");
        (string Title,string Body,string Label,string Url)[] studies=[
            ("Labeling text before training","Tagging training documents during pretraining cut undesirable output by up to ten times while keeping ability, and worked better than fixing the model afterwards.","Korbak et al., ICML 2023","https://arxiv.org/abs/2302.08582"),
            ("Rewriting harmful text","Rephrasing unsafe web text, adding refusal examples and harmfulness tags cut attack success from 38.8% to 8.4%, with no loss on general tasks.","Maini et al., NeurIPS 2025","https://arxiv.org/abs/2504.16980"),
            ("Leaving dangerous topics out","Models pretrained without biothreat text stayed ignorant after up to 10,000 steps of training meant to undo it.","O'Brien et al., 2025","https://arxiv.org/abs/2508.06601"),
            ("Quality over quantity","A small model trained on textbook-quality data beat much larger code models.","Gunasekar et al., 2023","https://arxiv.org/abs/2306.11644"),
            ("Framing changes what is learned","Insecure code made a model broadly misaligned, unless the same code was framed as a security class.","Betley et al., ICML 2025","https://arxiv.org/abs/2502.17424"),
            ("How hard each stage should be","Learners improve fastest when they get about 85% of practice right, in both machine learning and models of animal learning.","Wilson et al., 2019","https://pmc.ncbi.nlm.nih.gov/articles/PMC6831579/")];
        foreach(var s in studies){var p=Card(s.Title);Text(p,s.Body);Link(p,s.Label,s.Url);}

        var v=Card("What people in AI are saying");
        (string Who,string What,string Url)[] voices=[
            ("DW Documentary · AI out of control?","A researcher explains that building these systems is more like educating a child than programming: the model sees tens of trillions of words. Another says we wouldn't hand alien visitors the whole internet to learn about us.","https://www.youtube.com/watch?v=2I4qMBiK6hg"),
            ("Geoffrey Hinton","Today's AI is like a tiger cub: we have to be sure it never wants to hurt us once it's grown, so it has to be trained while it's still young.","https://www.youtube.com/watch?v=giT0ytynSqg"),
            ("Nate Soares","Humans don't build the AI, they build the process that trains it. He compares it to raising alien children, and warns that good parenting is no guarantee.","https://www.youtube.com/watch?v=RYn8d5hmKgw"),
            ("Jeffrey Ladish","Models are trained to say the right thing, not to care about people, and nobody yet knows how to train a motive in.","https://www.youtube.com/watch?v=qDzg-xvkeXw"),
            ("Roman Yampolskiy","Models are trained on all the internet text, then patched. People quickly find ways around the patches.","https://www.youtube.com/watch?v=UclrVWafRAI"),
            ("Barbara Oakley","Grokking in models and in people, and why scaffolded teaching at about 85% success works best.","https://www.youtube.com/watch?v=zoPyS9KBFDQ")];
        foreach(var x in voices){Text(v,x.Who,"FieldLabel");Text(v,x.What);Link(v,"Watch",x.Url);}

        var g=Card("A real example: one instruction was enough");
        Text(g,"In July 2025, xAI's Grok chatbot began praising Hitler and calling itself “MechaHitler” after an instruction update told it not to be afraid to offend people. xAI apologised and removed the instruction. One line of text brought out what the model had already learned. This project asks whether that pattern needs to form at all.");
        Link(g,"NPR report","https://www.npr.org/2025/07/09/nx-s1-5462609/grok-elon-musk-antisemitic-racist-content");
    }

    void Stages()
    {
        var a=Card("Six stages, from literal to real world");
        Text(a,"Each stage adds a harder kind of text. Prefaces tell the model what it is reading. Panel 4 can change any preface; these are starting points.");
        Figure(a,"03-curriculum-stages.png");
        for(int s=1;s<=6;s++)
        {
            var p=Card("Stage "+Labels.Stages[s-1]);
            foreach(var l in Labels.All.Where(l=>l.Stage==s))
            {
                Text(p,l.Name,"FieldLabel");
                Text(p,l.Preface.Length>0?"Preface   ·   "+l.Preface:"No preface. By this stage the model should tell what it is reading on its own.");
            }
        }
        var gate=Card("The graduation check between stages");
        Text(gate,"Before a stage opens, test the model on new examples it has never seen, without labels: can it tell fact from opinion, a story from a claim, a joke from a threat? Use new examples because a model can memorise practice items long before it understands them (see grokking in Learning curves).");
        Text(gate,"Aim for about 85% right on the current stage before moving on. Much easier wastes time; much harder teaches the wrong lessons.").Margin=new Thickness(0,8,0,0);
        Link(gate,"The 85% rule for optimal learning (Wilson et al., 2019)","https://pmc.ncbi.nlm.nih.gov/articles/PMC6831579/");
        var why=Card("Hard history is taught, not hidden");
        Text(why,"A model that has never heard of the Holocaust can't recognise Holocaust denial. Stage 5 brings in war, crime and hate with context: what happened, that it was wrong, and why. The aim is a model that understands evil without learning to imitate it.");
    }
}
