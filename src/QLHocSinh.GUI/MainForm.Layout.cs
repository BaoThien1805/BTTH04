namespace QLHocSinh.GUI;

public sealed partial class MainForm
{
    private void BuildLayout()
    {
        var root = _layout;
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 250));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        Controls.Add(root);

        var header = new Panel { Dock = DockStyle.Fill };
        header.Controls.Add(new Panel { BackColor = Color.FromArgb(30, 103, 190), Location = new Point(0, 5), Size = new Size(5, 54) });
        header.Controls.Add(new Label { Text = "QUẢN LÝ HỌC SINH", AutoSize = true, Location = new Point(17, 0), ForeColor = Color.FromArgb(25, 49, 83), Font = new Font("Segoe UI Semibold", 21F, FontStyle.Bold) });
        header.Controls.Add(new Label { Text = "Hồ sơ học sinh và danh sách lớp học  ·  Kiến trúc 3 lớp", AutoSize = true, Location = new Point(19, 43), ForeColor = Color.FromArgb(98, 112, 132), Font = new Font("Segoe UI", 9.5F) });
        root.Controls.Add(header, 0, 0);

        var formCard = Card();
        var formLayout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(18, 12, 18, 10), ColumnCount = 4, RowCount = 4 };
        for (var i = 0; i < 4; i++) formLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        formLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        for (var i = 0; i < 3; i++) formLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 33.333F));
        var title = new Label { Text = "THÔNG TIN HỒ SƠ", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold), ForeColor = Color.FromArgb(25, 49, 83) };
        formLayout.Controls.Add(title, 0, 0);
        _maHs.MaxLength = 20;
        _hoTen.MaxLength = 50;
        _diaChi.MaxLength = 150;
        AddField(formLayout, "Mã học sinh", _maHs, 0, 1);
        AddField(formLayout, "Họ tên", _hoTen, 1, 1);
        AddField(formLayout, "Ngày sinh", _ngaySinh, 2, 1);
        AddField(formLayout, "Giới tính", _gioiTinh, 3, 1);
        AddField(formLayout, "Địa chỉ", _diaChi, 0, 2, 2);
        AddField(formLayout, "Điểm trung bình", _diemTb, 2, 2);
        AddField(formLayout, "Lớp", _lop, 3, 2);

        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Padding = new Padding(3, 4, 0, 0) };
        var search = ActionButton("Tìm theo mã", Color.FromArgb(239, 244, 250), Color.FromArgb(46, 64, 87));
        var addNew = ActionButton("Thêm mới", Color.FromArgb(239, 244, 250), Color.FromArgb(46, 64, 87));
        var refresh = ActionButton("Tải lại danh sách", Color.FromArgb(239, 244, 250), Color.FromArgb(46, 64, 87));
        search.Name="actionSearch";
        addNew.Name="actionNew";
        _saveButton.Click += async (_, _) => await RunAsync(SaveStudentAsync);
        _deleteButton.Click += async (_, _) => await RunAsync(DeleteStudentAsync);
        search.Click += async (_, _) => await RunAsync(FindStudentAsync);
        addNew.Click += (_, _) => ClearForm();
        refresh.Click += async (_, _) => await RunAsync(RefreshGridAsync);
        actions.Controls.Add(search);
        actions.Controls.Add(addNew);
        actions.Controls.Add(_saveButton);
        actions.Controls.Add(_deleteButton);
        actions.Controls.Add(refresh);
        formLayout.Controls.Add(actions, 0, 3);
        formLayout.SetColumnSpan(actions, 4);
        formCard.Controls.Add(formLayout);
        root.Controls.Add(formCard, 0, 1);

        var listCard = Card();
        var listLayout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(14, 9, 14, 12), ColumnCount = 1, RowCount = 2 };
        listLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 37));
        listLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var listTitle = new Label { Text = "Lọc danh sách theo lớp", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold), ForeColor = Color.FromArgb(25, 49, 83) };
        ConfigureGrid();
        var listHeader = new TableLayoutPanel { Dock=DockStyle.Fill, ColumnCount=2 };
        listHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        listHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        listHeader.Controls.Add(listTitle, 0, 0);
        _filter.Dock = DockStyle.Fill;
        _filter.DropDownStyle = ComboBoxStyle.DropDownList;
        _filter.AccessibleName = "Lọc theo lớp";
        _filter.SelectionChangeCommitted += async (_, _) => await RunAsync(async () =>
        {
            ClearForm();
            await RefreshGridAsync();
        });
        listHeader.Controls.Add(_filter, 1, 0);
        listLayout.Controls.Add(listHeader, 0, 0);
        listLayout.Controls.Add(_grid, 0, 1);
        listCard.Controls.Add(listLayout);
        root.Controls.Add(listCard, 0, 2);

        _status.Dock = DockStyle.Fill;
        _status.TextAlign = ContentAlignment.MiddleLeft;
        _status.ForeColor = Color.FromArgb(98, 112, 132);
        _status.Font = new Font("Segoe UI", 8.5F);
        root.Controls.Add(_status, 0, 3);
    }

    private void ConfigureGrid()
    {
        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.AllowUserToResizeRows = false;
        _grid.AutoGenerateColumns = false;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.BackgroundColor = Color.White;
        _grid.BorderStyle = BorderStyle.None;
        _grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        _grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        _grid.EnableHeadersVisualStyles = false;
        _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(239, 244, 250);
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(46, 64, 87);
        _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
        _grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(7, 0, 0, 0);
        _grid.ColumnHeadersHeight = 38;
        _grid.DefaultCellStyle.Font = new Font("Segoe UI", 9F);
        _grid.DefaultCellStyle.ForeColor = Color.FromArgb(44, 59, 79);
        _grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 252);
        _grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(25, 49, 83);
        _grid.DefaultCellStyle.Padding = new Padding(6, 2, 4, 2);
        _grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 253);
        _grid.RowTemplate.Height = 34;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = false;
        _grid.RowHeadersVisible = false;
        var studentCodeColumn = AddTextColumn("MaHS", "Mã học sinh", 20);
        studentCodeColumn.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
        studentCodeColumn.Width = 190;
        studentCodeColumn.MinimumWidth = 190;
        AddTextColumn("HoTen", "Họ tên", 23);
        AddTextColumn("GioiTinh", "Giới tính", 10);
        AddTextColumn("NgaySinh", "Ngày sinh", 14, "dd/MM/yyyy");
        AddTextColumn("DiaChi", "Địa chỉ", 24);
        AddTextColumn("DiemTB", "Điểm TB", 11, "0.00");
        AddTextColumn("MaLop", "Mã lớp", 12).Visible = false;
        AddTextColumn("TenLop", "Lớp", 18);
        _grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && _grid.Columns[e.ColumnIndex].Name == "GioiTinh" && e.Value is bool isMale)
            {
                e.Value = isMale ? "Nam" : "Nữ";
                e.FormattingApplied = true;
            }
        };
        _grid.SelectionChanged += (_, _) => PopulateFromSelectedRow();
        _grid.CellClick += (_, e) =>
        {
            if (e.RowIndex >= 0) PopulateFromSelectedRow();
        };
    }

    private DataGridViewTextBoxColumn AddTextColumn(string name, string header, float fillWeight, string? format = null)
    {
        var column = new DataGridViewTextBoxColumn
        {
            Name = name,
            DataPropertyName = name,
            HeaderText = header,
            FillWeight = fillWeight,
            SortMode = DataGridViewColumnSortMode.Automatic
        };
        if (format is not null) column.DefaultCellStyle.Format = format;
        _grid.Columns.Add(column);
        return column;
    }



}
