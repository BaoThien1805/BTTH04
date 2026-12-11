using System.Globalization;
using System.Text.Json;
using QLHocSinh.BLL;
using QLHocSinh.GUI;

namespace QLHocSinh.UiChecks;

internal static class Program
{
    private static readonly List<object> Results=[];
    private static int _failed;
    private static readonly string Output=Path.Combine(Environment.CurrentDirectory,"artifacts","advanced");

    [STAThread]
    private static int Main()
    {
        ApplicationConfiguration.Initialize();
        Directory.CreateDirectory(Output);
        var repository=new MemoryRepository();
        using var form=new MainForm(new BOHocSinh(repository,repository),new BOLop(repository));
        var locator=new SemanticLocator(new IntentModel(Path.Combine(AppContext.BaseDirectory,"selector-training.json")));
        form.Shown+=async (_,_)=>
        {
            try
            {
                await Task.Delay(80);
                var original=SemanticLocator.Descendants(form).OfType<TextBox>().Single(c=>c.Name=="inputStudentId");
                var name=SemanticLocator.Descendants(form).OfType<TextBox>().Single(c=>c.Name=="inputFullName");
                var score=SemanticLocator.Descendants(form).OfType<TextBox>().Single(c=>c.Name=="inputScore");
                var save=SemanticLocator.Descendants(form).OfType<Button>().Single(c=>c.Name=="actionSave");
                Check("Strict locator works on baseline Form",()=>Require(locator.Resolve<TextBox>(form,"studentId","inputStudentId")==original));

                // Deliberate UI mutation in this test instance only, never in the production Form.
                original.Name="StudentCodeV2";original.AccessibleName="Mã số học sinh";
                name.Name="FullNameV2";name.AccessibleName="Họ và tên";
                save.Name="SaveRecordV2";save.Text="Lưu hồ sơ";save.AccessibleName="Lưu hồ sơ";
                Check("Old exact selector is absent after UI change",()=>Require(!SemanticLocator.Descendants(form).Any(c=>c.Name=="inputStudentId")));
                Check("Learnt locator repairs renamed student ID",()=>Require(locator.Resolve<TextBox>(form,"studentId","inputStudentId")==original));
                Check("Learnt locator repairs renamed full name",()=>Require(locator.Resolve<TextBox>(form,"fullName","inputFullName")==name));
                Check("Learnt locator repairs renamed save button",()=>Require(locator.Resolve<Button>(form,"save","actionSave")==save));

                locator.Resolve<TextBox>(form,"studentId","inputStudentId").Text="UIFIXTURE01";
                locator.Resolve<TextBox>(form,"fullName","inputFullName").Text="Học sinh tổng hợp";
                score.Text=8.25.ToString(CultureInfo.CurrentCulture);
                SemanticLocator.Descendants(form).OfType<DateTimePicker>().Single().Value=new DateTime(2008,1,2);
                locator.Resolve<Button>(form,"save","actionSave").PerformClick();
                await WaitForAsync(()=>repository.Students.Count==1);
                Check("Repaired save executes real Form INSERT event",()=>Require(repository.Students["UIFIXTURE01"].DiemTB==8.25));
                original.Text=new string('A',20);score.Text=9.5.ToString(CultureInfo.CurrentCulture);
                locator.Resolve<Button>(form,"save","actionSave").PerformClick();
                await WaitForAsync(()=>repository.Students.ContainsKey(new string('A',20)));
                Check("Form UPDATE changes ID without inserting another row",()=>Require(repository.Students.Count==1 && repository.Students.Values.Single().DiemTB==9.5));
                Check("Full 20-character ID remains visible in control",()=>Require(original.Text.Length==20));
                SemanticLocator.Descendants(form).OfType<Button>().Single(c=>c.Name=="actionNew").PerformClick();
                original.Text=new string('A',20);
                locator.Resolve<Button>(form,"search","actionSearch").PerformClick();
                await WaitForAsync(()=>name.Text=="Học sinh tổng hợp");
                Check("Search button executes real Form FIND event",()=>Require(score.Text==9.5.ToString("0.##",CultureInfo.CurrentCulture)));
                Check("Grid formats boolean gender as text without type error",()=>Require(
                    SemanticLocator.Descendants(form).OfType<DataGridView>().Single().Rows[0].Cells["GioiTinh"].FormattedValue?.ToString()=="Nữ"));
                using var clone=new TextBox {Name="DuplicateStudentCode",AccessibleName=original.AccessibleName};
                form.Controls.Add(clone);clone.BringToFront();
                Check("Ambiguous semantic candidates are refused",()=>Reject(()=>locator.Resolve<TextBox>(form,"studentId","missing")));
                form.Controls.Remove(clone);
                Check("Unknown or destructive semantic role is refused",()=>Reject(()=>locator.Resolve<Button>(form,"delete","missing")));
                using var empty=new Panel();form.Controls.Add(empty);
                Check("No candidate does not fabricate a locator",()=>Reject(()=>locator.Resolve<TextBox>(empty,"studentId","missing")));
                form.Controls.Remove(empty);
                Check("Repair evidence contains observed replacement names",()=>Require(locator.Repairs.Count>=3));
            }
            catch(Exception ex) { Record("UI scenario",false,ex.ToString()); }
            finally
            {
                File.WriteAllText(Path.Combine(Output,"ui-self-healing.json"),JsonSerializer.Serialize(new
                {
                    executedAt=DateTimeOffset.UtcNow,runner="in-process WinForms integration",
                    dataSource="isolated in-memory synthetic repository; no SQL writes",
                    model="supervised multinomial Naive Bayes trained on synthetic labelled UI text",
                    total=Results.Count,failed=_failed,results=Results,repairs=locator.Repairs,
                    limitation="Not a cross-process mouse/keyboard or browser end-to-end runner. Scores are uncalibrated."
                },new JsonSerializerOptions {WriteIndented=true}));
                form.Close();
            }
        };
        Application.Run(form);
        return _failed==0 ? 0:1;
    }

    private static async Task WaitForAsync(Func<bool> condition)
    {
        using var deadline=new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while(!condition()) await Task.Delay(20,deadline.Token);
    }
    private static void Require(bool condition)
    { if(!condition) throw new InvalidOperationException("Assertion failed."); }
    private static void Reject(Action action)
    {
        try { action(); }
        catch(InvalidOperationException) {return;}
        throw new InvalidOperationException("Expected fail-closed semantic lookup.");
    }
    private static void Check(string name,Action action)
    { try {action();Record(name,true,null);} catch(Exception ex) {Record(name,false,ex.ToString());} }
    private static void Record(string name,bool passed,string? error)
    {
        if(!passed) _failed++;
        Results.Add(new {name,passed,error});
        Console.WriteLine(JsonSerializer.Serialize(new {level=passed?"INFO":"ERROR",name,passed,error}));
    }
}
