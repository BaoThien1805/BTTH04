using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace QLHocSinh.UiChecks;

// A small supervised multinomial Naive Bayes classifier. It learns token counts
// from synthetic labelled examples. Posterior scores are not calibrated probabilities.
internal sealed class IntentModel
{
    private readonly Dictionary<string, Dictionary<string, int>> _counts=[];
    private readonly Dictionary<string, int> _totals=[];
    private readonly HashSet<string> _vocabulary=[];

    public IntentModel(string path)
    {
        using var json=JsonDocument.Parse(File.ReadAllText(path));
        foreach (var role in json.RootElement.GetProperty("examples").EnumerateObject())
        {
            _counts[role.Name]=[];
            _totals[role.Name]=0;
            foreach (var sample in role.Value.EnumerateArray())
            foreach (var token in Tokens(sample.GetString() ?? ""))
            {
                _vocabulary.Add(token);
                _counts[role.Name][token]=_counts[role.Name].GetValueOrDefault(token)+1;
                _totals[role.Name]++;
            }
        }
    }

    public double Score(string role, string text)
    {
        if (!_counts.ContainsKey(role)) throw new InvalidOperationException("Unknown semantic role.");
        var tokens=Tokens(text).Where(_vocabulary.Contains).ToArray();
        if (tokens.Length==0) return 0;
        var logs=_counts.ToDictionary(x=>x.Key, x=>tokens.Sum(t=>
            Math.Log((x.Value.GetValueOrDefault(t)+1.0)/(_totals[x.Key]+_vocabulary.Count))));
        var max=logs.Values.Max();
        return Math.Exp(logs[role]-max)/logs.Values.Sum(v=>Math.Exp(v-max));
    }

    private static IEnumerable<string> Tokens(string value)
    {
        var plain=new string(value.Normalize(NormalizationForm.FormD)
            .Where(c=>CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark).ToArray())
            .ToLowerInvariant().Replace('đ','d');
        return Regex.Matches(plain,"[a-z0-9]+").Select(m=>m.Value);
    }
}

internal sealed class SemanticLocator(IntentModel model)
{
    private static readonly HashSet<string> Allowed=["studentId","fullName","score","save","search"];
    public List<object> Repairs { get; }=[];

    public T Resolve<T>(Control root, string role, string expectedName) where T:Control
    {
        if (!Allowed.Contains(role)) throw new InvalidOperationException("Role is not on the safe allowlist.");
        var all=Descendants(root).OfType<T>().Where(c=>c.Visible && c.Enabled).ToArray();
        var exact=all.Where(c=>c.Name==expectedName).ToArray();
        if (exact.Length==1) return exact[0];
        if (exact.Length>1) throw new InvalidOperationException("Ambiguous exact locator.");
        var ranked=all.Select(c=>new {Control=c,Score=model.Score(role,c.AccessibleName ?? c.Text)})
            .OrderByDescending(x=>x.Score).ToArray();
        if (ranked.Length==0 || ranked[0].Score<.60 ||
            (ranked.Length>1 && ranked[0].Score-ranked[1].Score<.18))
            throw new InvalidOperationException("Semantic repair refused: low confidence or ambiguous candidates.");
        var best=ranked[0];
        Repairs.Add(new {role,oldName=expectedName,newName=best.Control.Name,
            observedLabel=best.Control.AccessibleName,score=Math.Round(best.Score,4),
            runner="in-process WinForms integration",model="multinomial-naive-bayes",at=DateTimeOffset.UtcNow});
        return best.Control;
    }

    internal static IEnumerable<Control> Descendants(Control root)
    {
        foreach (Control child in root.Controls)
        {
            yield return child;
            foreach (var nested in Descendants(child)) yield return nested;
        }
    }
}
