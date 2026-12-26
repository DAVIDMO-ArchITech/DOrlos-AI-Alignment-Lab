using System.Text.RegularExpressions;

namespace AIAlignmentLab;

public enum Change{Same,Added,Removed}

/// <summary>Word-level comparison of two passages, for showing what an edit panel changed.</summary>
public static class Diff
{
    // Each word or mark carries the spaces after it, so changed words stay grouped instead of interleaving around shared spaces.
    static string[] Tokens(string s)=>Regex.Matches(s,@"^\s+|[\p{L}\p{N}'’-]+\s*|[^\s\p{L}\p{N}]\s*").Select(m=>m.Value).ToArray();

    public static List<(Change Kind,string Text)> Words(string before,string after)
    {
        var a=Tokens(before);var b=Tokens(after);
        var lcs=new int[a.Length+1,b.Length+1];
        for(int i=a.Length-1;i>=0;i--)
            for(int j=b.Length-1;j>=0;j--)
                lcs[i,j]=a[i]==b[j]?lcs[i+1,j+1]+1:Math.Max(lcs[i+1,j],lcs[i,j+1]);
        var parts=new List<(Change,string)>();
        void Add(Change kind,string text)
        {
            if(parts.Count>0&&parts[^1].Item1==kind)parts[^1]=(kind,parts[^1].Item2+text);
            else parts.Add((kind,text));
        }
        int x=0,y=0;
        while(x<a.Length&&y<b.Length)
        {
            if(a[x]==b[y]){Add(Change.Same,a[x]);x++;y++;}
            else if(lcs[x+1,y]>=lcs[x,y+1]){Add(Change.Removed,a[x]);x++;}
            else{Add(Change.Added,b[y]);y++;}
        }
        while(x<a.Length)Add(Change.Removed,a[x++]);
        while(y<b.Length)Add(Change.Added,b[y++]);
        return parts;
    }
}
