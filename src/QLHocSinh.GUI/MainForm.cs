using System.Globalization;
using QLHocSinh.BLL;
using QLHocSinh.DTO;

namespace QLHocSinh.GUI;

public sealed partial class MainForm : Form
{
    private readonly BOHocSinh _students;
    private readonly BOLop _classes;
    private readonly TextBox _maHs = new();
    private readonly TextBox _hoTen = new();
    private readonly TextBox _diaChi = new();
    private readonly TextBox _diemTb = new();
    private readonly CheckBox _gioiTinh = new();
    private readonly DateTimePicker _ngaySinh = new();
    private readonly ComboBox _lop = new();
    private readonly ComboBox _filter = new();
    private readonly DataGridView _grid = new();
    private readonly Label _status = new();
    private readonly Button _saveButton;
    private readonly Button _deleteButton;
    private readonly TableLayoutPanel _layout = new()
    {
        Dock=DockStyle.Fill, Padding=new Padding(30,20,30,18), ColumnCount=1, RowCount=4
    };
    private bool _loading;
    private bool _busy;
    private string? _editingMaHs;

    public MainForm(BOHocSinh students, BOLop classes)
    {
        _students=students;
        _classes=classes;
        Text = "Quản lý học sinh BTTH04";
        StartPosition=FormStartPosition.CenterScreen;
        ClientSize=new Size(1120,820);
        MinimumSize=new Size(950,720);
        Font=new Font("Segoe UI",9.5F);
        BackColor=Color.FromArgb(244,247,251);
        _saveButton=ActionButton("Lưu thông tin",Color.FromArgb(30,103,190),Color.White);
        _deleteButton=ActionButton("Xóa học sinh",Color.White,Color.FromArgb(166,53,53));
        BuildLayout();
        _maHs.Name="inputStudentId";
        _hoTen.Name="inputFullName";
        _diemTb.Name="inputScore";
        _saveButton.Name="actionSave";
        _grid.Name="studentGrid";
        _status.Name="statusMessage";
        Shown += async (_, _) => await RunAsync(LoadScreenAsync);
        FormClosing += (_, e) =>
        {
            if (_busy)
            {
                e.Cancel=true;
                SetStatus("Đang xử lý dữ liệu. Vui lòng chờ trước khi đóng cửa sổ.");
            }
        };
    }
    private async Task RunAsync(Func<Task> action)
    {
        if (_busy) return;
        _busy=true;
        _layout.Enabled=false;
        UseWaitCursor=true;
        try { await action(); }
        catch (BusinessException ex)
        {
            if (ex.InnerException is not null) AppLog.Error(ex);
            ShowError(ex.Message, ex.Field);
        }
        catch (Exception ex)
        {
            AppLog.Error(ex);
            ShowError("Đã xảy ra lỗi. Xem nhật ký trong thư mục logs để biết chi tiết.");
        }
        finally
        {
            _layout.Enabled=true;
            UseWaitCursor=false;
            _busy=false;
        }
    }

    private async Task LoadScreenAsync()
    {
        var classes=await _classes.GetAllAsync();
        _loading=true;
        try
        {
            _lop.DisplayMember=nameof(LopInfo.TenLop);
            _lop.ValueMember=nameof(LopInfo.MaLop);
            _lop.DropDownStyle=ComboBoxStyle.DropDownList;
            _lop.DataSource=classes.ToList();
            _filter.DisplayMember=nameof(LopInfo.TenLop);
            _filter.ValueMember=nameof(LopInfo.MaLop);
            _filter.DataSource=new[] { new LopInfo { TenLop="Tất cả các lớp" } }.Concat(classes).ToList();
        }
        finally { _loading=false; }
        ClearForm();
        await RefreshGridAsync();
        if (classes.Count == 0) SetStatus("Chưa có lớp học. Chạy script SQL rồi mở lại ứng dụng.");
    }

    private async Task RefreshGridAsync()
    {
        var filter=_filter.SelectedValue as string;
        var students=await _students.GetAllAsync(filter);
        _loading=true;
        try
        {
            _grid.DataSource=students.ToList();
            _grid.ClearSelection();
        }
        finally { _loading=false; }
        SetStatus($"Danh sách đang hiển thị {students.Count} học sinh.");
    }

    private async Task FindStudentAsync()
    {
        var student=await _students.FindAsync(_maHs.Text);
        if (student is null)
        {
            ShowError("Không tìm thấy học sinh theo mã đã nhập.", "MaHS");
            return;
        }
        _filter.SelectedIndex=0;
        await RefreshGridAsync();
        SelectGridRow(student.MaHS);
        PopulateForm(student);
        SetStatus($"Đã tìm thấy {student.MaHS}. Có thể sửa thông tin và mã học sinh.");
    }

    private async Task SaveStudentAsync()
    {
        if (!double.TryParse(_diemTb.Text.Trim(), NumberStyles.Float, CultureInfo.CurrentCulture, out var score))
            throw new BusinessException("Điểm trung bình phải là số hợp lệ theo định dạng số của Windows.", "DiemTB");
        var student=new HocSinhInfo
        {
            MaHS=_maHs.Text, HoTen=_hoTen.Text, DiaChi=_diaChi.Text, GioiTinh=_gioiTinh.Checked,
            NgaySinh=_ngaySinh.Value.Date, DiemTB=score, MaLop=_lop.SelectedValue as string ?? ""
        };
        var original=_editingMaHs;
        if (original is null)
            await _students.InsertAsync(student);
        else
            await _students.UpdateAsync(original, student);
        // Canonical values returned by BLL are reloaded from SQL after the write.
        var saved=await _students.FindAsync(student.MaHS);
        if (saved is null) throw new BusinessException("Hồ sơ vừa lưu đã bị thay đổi. Hãy tải lại.");
        _filter.SelectedIndex=0;
        await RefreshGridAsync();
        SelectGridRow(saved.MaHS);
        PopulateForm(saved);
        SetStatus(original is null ? $"Đã thêm học sinh {saved.MaHS}." : $"Đã cập nhật học sinh {saved.MaHS}.");
    }

    private async Task DeleteStudentAsync()
    {
        var id=_editingMaHs ?? _maHs.Text.Trim();
        if (string.IsNullOrWhiteSpace(id)) throw new BusinessException("Chọn hoặc tìm học sinh cần xóa.", "MaHS");
        if (MessageBox.Show(this,$"Xóa hồ sơ {id}?","Xác nhận xóa",MessageBoxButtons.YesNo,MessageBoxIcon.Warning) != DialogResult.Yes)
            return;
        await _students.DeleteAsync(id);
        ClearForm();
        await RefreshGridAsync();
        SetStatus($"Đã xóa học sinh {id}.");
    }

    private void PopulateFromSelectedRow()
    {
        if (_loading || _busy || _grid.SelectedRows.Count != 1) return;
        if (_grid.SelectedRows[0].DataBoundItem is HocSinhInfo student) PopulateForm(student);
    }

    private void PopulateForm(HocSinhInfo student)
    {
        _loading=true;
        try
        {
            _editingMaHs=student.MaHS;
            _maHs.Text=student.MaHS;
            _hoTen.Text=student.HoTen;
            _diaChi.Text=student.DiaChi;
            _gioiTinh.Checked=student.GioiTinh;
            _ngaySinh.Value=student.NgaySinh.Date;
            _diemTb.Text=student.DiemTB.ToString("0.##",CultureInfo.CurrentCulture);
            _lop.SelectedValue=student.MaLop;
            _saveButton.Text="Cập nhật";
        }
        finally { _loading=false; }
    }

    private void SelectGridRow(string id)
    {
        foreach (DataGridViewRow row in _grid.Rows)
        {
            if (row.DataBoundItem is HocSinhInfo student && string.Equals(student.MaHS,id,StringComparison.OrdinalIgnoreCase))
            {
                _grid.CurrentCell=row.Cells["MaHS"];
                row.Selected=true;
                return;
            }
        }
    }

    private void ClearForm()
    {
        _loading=true;
        try
        {
            _editingMaHs=null;
            _maHs.Clear();
            _hoTen.Clear();
            _diaChi.Clear();
            _diemTb.Clear();
            _gioiTinh.Checked=false;
            _ngaySinh.Value=DateTime.Today;
            if (_lop.Items.Count > 0) _lop.SelectedIndex=0;
            _grid.ClearSelection();
            _saveButton.Text="Lưu thông tin";
        }
        finally { _loading=false; }
        _maHs.Focus();
        SetStatus("Sẵn sàng nhập hồ sơ mới.");
    }

    private void ShowError(string message, string? field=null)
    {
        SetStatus(message);
        MessageBox.Show(this,message,"Thông tin",MessageBoxButtons.OK,MessageBoxIcon.Warning);
        Control? input=field switch
        {
            "MaHS"=>_maHs, "HoTen"=>_hoTen, "DiaChi"=>_diaChi,
            "DiemTB"=>_diemTb, "NgaySinh"=>_ngaySinh, "MaLop"=>_lop, _=>null
        };
        input?.Focus();
    }

    private void SetStatus(string message) => _status.Text=message;

}
