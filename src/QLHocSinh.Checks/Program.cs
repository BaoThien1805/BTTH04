using System.Text.Json;
using QLHocSinh.BLL;
using QLHocSinh.DAL;
using QLHocSinh.DTO;

var results = new List<object>();
var failed = 0;
async Task Check(string name, Func<Task> action)
{
    try
    {
        await action();
        results.Add(new { name, passed = true });
        Console.WriteLine($"PASS {name}");
    }
    catch (Exception ex)
    {
        failed++;
        results.Add(new { name, passed = false, error = ex.ToString() });
        Console.WriteLine($"FAIL {name}: {ex.Message}");
    }
}
void Require(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}
async Task Reject(Func<Task> action)
{
    try { await action(); }
    catch (BusinessException) { return; }
    throw new InvalidOperationException("Expected BusinessException");
}

var fake = new MemoryDao();
var bo = new BOHocSinh(fake, fake);
var valid = new HocSinhInfo
{
    MaHS = "DEMO01", HoTen = "Học sinh giả lập", GioiTinh = true,
    NgaySinh = new DateTime(2005, 1, 1), DiaChi = "Địa chỉ mẫu", DiemTB = 8, MaLop = "LOP01"
};
await Check("BLL accepts and trims valid input", async () =>
{
    await bo.InsertAsync(valid with { MaHS = " DEMO01 ", HoTen = " Học sinh giả lập " });
    Require(fake.Last?.MaHS == "DEMO01" && fake.Last.HoTen == valid.HoTen, "Normalization failed");
});
foreach (var item in new (string Name, HocSinhInfo Value)[]
{
    ("empty ID", valid with { MaHS="" }),
    ("ID longer than 20", valid with { MaHS=new string('A',21) }),
    ("non-ASCII ID", valid with { MaHS="HỌC01" }),
    ("empty name", valid with { HoTen=" " }),
    ("name longer than 50", valid with { HoTen=new string('A',51) }),
    ("address longer than 150", valid with { DiaChi=new string('A',151) }),
    ("negative score", valid with { DiemTB=-0.01 }),
    ("score above 10", valid with { DiemTB=10.01 }),
    ("NaN score", valid with { DiemTB=double.NaN }),
    ("infinite score", valid with { DiemTB=double.PositiveInfinity }),
    ("future birth date", valid with { NgaySinh=DateTime.Today.AddDays(1) }),
    ("date outside SQL datetime range", valid with { NgaySinh=DateTime.MinValue }),
    ("missing class", valid with { MaLop="ABSENT" })
})
{
    await Check($"BLL rejects {item.Name}", async () =>
    {
        fake.Last = null;
        await Reject(() => bo.InsertAsync(item.Value));
        Require(fake.Last is null, "Invalid record reached persistence");
    });
}
await Check("BLL accepts 20-character ID and boundary scores", async () =>
{
    await bo.InsertAsync(valid with { MaHS=new string('A',20), DiemTB=0 });
    await bo.InsertAsync(valid with { DiemTB=10 });
});
await Check("BLL preserves original update ID", async () =>
{
    await bo.UpdateAsync(" OLD01 ", valid with { MaHS="NEW01" });
    Require(fake.Original == "OLD01" && fake.Last?.MaHS == "NEW01", "Original ID overwritten");
});
await Check("BLL forwards class filter", async () =>
{
    await bo.GetAllAsync(" LOP01 ");
    Require(fake.Filter == "LOP01", "Class filter lost");
});
await Check("BOLop rejects empty class name", async () =>
{
    await Reject(() => new BOLop(fake).InsertAsync(new LopInfo { MaLop="LOP01" }));
});
await Check("BLL rejects overlong lookup ID", async () =>
{
    await Reject(async () => { await bo.FindAsync(new string('A',21)); });
});

if (args.Contains("--integration"))
{
    var connection = Environment.GetEnvironmentVariable("QLHOCSINH_CONNECTION_STRING");
    if (string.IsNullOrWhiteSpace(connection))
        throw new InvalidOperationException("Set QLHOCSINH_CONNECTION_STRING for integration checks.");
    var factory = new SqlConnectionFactory(connection);
    var classDao = new DAOLop(factory);
    var studentDao = new DAOHocSinh(factory);
    var classes = new BOLop(classDao);
    var students = new BOHocSinh(studentDao, classDao);
    var suffix = Guid.NewGuid().ToString("N")[..7];
    var classId = $"T{suffix}";
    var otherClassId = $"U{suffix}";
    var firstId = $"A{suffix}";
    var secondId = $"B{suffix}";
    var renamedId = $"C{suffix}123456789012";
    var createdIds = new HashSet<string>();
    var createdClasses = new HashSet<string>();
    try
    {
        await classes.InsertAsync(new LopInfo { MaLop=classId, TenLop="Lớp kiểm thử tổng hợp" });
        createdClasses.Add(classId);
        await classes.InsertAsync(new LopInfo { MaLop=otherClassId, TenLop="Lớp kiểm thử trống" });
        createdClasses.Add(otherClassId);
        await Check("SQL lists synthetic classes", async () =>
            Require((await classes.GetAllAsync()).Any(c => c.MaLop==classId), "Class not found"));
        await classes.UpdateAsync(new LopInfo { MaLop=classId, TenLop="Lớp đã cập nhật" });
        await Check("SQL updates class", async () =>
            Require((await classes.GetAllAsync()).Single(c => c.MaLop==classId).TenLop=="Lớp đã cập nhật", "Class update failed"));
        var input=valid with { MaHS=firstId, MaLop=classId };
        await students.InsertAsync(input);
        createdIds.Add(firstId);
        await students.InsertAsync(input with { MaHS=secondId });
        createdIds.Add(secondId);
        await Check("SQL find persists Unicode", async () =>
            Require((await students.FindAsync(firstId))?.HoTen==valid.HoTen,"Unicode mismatch"));
        await Check("SQL class filter", async () =>
        {
            Require((await students.GetAllAsync(classId)).Count==2,"Wrong class count");
            Require((await students.GetAllAsync(otherClassId)).Count==0,"Empty class returned students");
        });
        await Check("SQL duplicate INSERT rejected", () => Reject(() => students.InsertAsync(input)));
        await Check("SQL rename to duplicate rolls back atomically", async () =>
        {
            await Reject(() => students.UpdateAsync(firstId,input with { MaHS=secondId, DiemTB=1 }));
            Require((await students.FindAsync(firstId))?.DiemTB==8,"Duplicate update changed original");
            Require((await students.GetAllAsync(classId)).Count==2,"Duplicate update changed count");
        });
        await Check("SQL rename to 20 chars and edit score", async () =>
        {
            Require(renamedId.Length==20,"Fixture ID length incorrect");
            await students.UpdateAsync(firstId,input with { MaHS=renamedId, DiemTB=9.25 });
            createdIds.Remove(firstId);
            createdIds.Add(renamedId);
            Require(await students.FindAsync(firstId) is null,"Old ID remains");
            Require((await students.FindAsync(renamedId))?.DiemTB==9.25,"New ID or score missing");
            Require((await students.GetAllAsync(classId)).Count==2,"Update inserted a row");
        });
        await Check("SQL UPDATE missing row does not insert", async () =>
        {
            await Reject(() => students.UpdateAsync(firstId,input));
            Require(await students.FindAsync(firstId) is null,"Missing UPDATE inserted a row");
        });
        await Check("SQL parameterized quote lookup", async () =>
            Require(await students.FindAsync("' OR 1=1 --") is null,"Lookup escaped predicate"));
        await Check("SQL class FK protects referenced class", () => Reject(() => classes.DeleteAsync(classId)));
        await students.DeleteAsync(renamedId);
        createdIds.Remove(renamedId);
        await Check("SQL deleted row absent", async () =>
            Require(await students.FindAsync(renamedId) is null,"Deleted row remains"));
        await Check("SQL deleting missing row returns error", () => Reject(() => students.DeleteAsync(renamedId)));
    }
    finally
    {
        // Only unique fixtures inserted by this run are removed.
        foreach (var id in createdIds)
            await students.DeleteAsync(id);
        foreach (var id in createdClasses)
            await classes.DeleteAsync(id);
    }
}
var resultFile = Path.Combine(Directory.GetCurrentDirectory(),"verification-results.json");
await File.WriteAllTextAsync(resultFile,JsonSerializer.Serialize(new
{
    executedAt = DateTimeOffset.UtcNow,
    integration = args.Contains("--integration"),
    total = results.Count,
    failed,
    results
}, new JsonSerializerOptions { WriteIndented=true }));
Console.WriteLine($"RESULT {results.Count-failed}/{results.Count} passed. {resultFile}");
return failed==0 ? 0 : 1;

sealed class MemoryDao : IHocSinhDao, ILopDao
{
    public HocSinhInfo? Last { get; set; }
    public string? Original { get; private set; }
    public string? Filter { get; private set; }
    public Task<IReadOnlyList<HocSinhInfo>> GetAllAsync(string? maLop,CancellationToken ct)
    {
        Filter=maLop;
        return Task.FromResult<IReadOnlyList<HocSinhInfo>>([]);
    }
    public Task<HocSinhInfo?> FindAsync(string maHs,CancellationToken ct) => Task.FromResult<HocSinhInfo?>(null);
    public Task InsertAsync(HocSinhInfo student,CancellationToken ct) { Last=student; return Task.CompletedTask; }
    public Task UpdateAsync(string originalId,HocSinhInfo student,CancellationToken ct)
    {
        Original=originalId; Last=student; return Task.CompletedTask;
    }
    public Task DeleteAsync(string id,CancellationToken ct) => Task.CompletedTask;
    public Task<bool> ExistsAsync(string maLop,CancellationToken ct) => Task.FromResult(maLop=="LOP01");
    Task<IReadOnlyList<LopInfo>> ILopDao.GetAllAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<LopInfo>>([]);
    public Task InsertAsync(LopInfo value,CancellationToken ct) => Task.CompletedTask;
    public Task UpdateAsync(LopInfo value,CancellationToken ct) => Task.CompletedTask;
}
