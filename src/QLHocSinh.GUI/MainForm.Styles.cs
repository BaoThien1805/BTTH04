namespace QLHocSinh.GUI;

public sealed partial class MainForm
{
    private static Panel Card() => new()
    {
        Dock = DockStyle.Fill,
        BackColor = Color.White,
        BorderStyle = BorderStyle.FixedSingle,
        Margin = new Padding(0, 4, 0, 7)
    };

    private static Button ActionButton(string text, Color background, Color foreground)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            MinimumSize = new Size(94, 38),
            Height = 38,
            BackColor = background,
            ForeColor = foreground,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold),
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 0, 8, 0),
            Padding = new Padding(7, 0, 7, 0)
        };
        button.FlatAppearance.BorderColor = Color.FromArgb(210, 219, 230);
        button.FlatAppearance.MouseOverBackColor = background == Color.FromArgb(30, 103, 190) ? Color.FromArgb(24, 86, 160) : Color.FromArgb(232, 239, 247);
        if (background == Color.FromArgb(30, 103, 190)) button.FlatAppearance.BorderSize = 0;
        button.AccessibleName = text;
        return button;
    }

    private static void AddField(TableLayoutPanel grid, string labelText, Control input, int column, int row, int columnSpan = 1)
    {
        var wrapper = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = new Padding(5, 1, 10, 1) };
        wrapper.RowStyles.Add(new RowStyle(SizeType.Absolute, 23));
        wrapper.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        wrapper.Controls.Add(new Label
        {
            Text = labelText,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(70, 84, 104),
            Font = new Font("Segoe UI", 8.5F)
        }, 0, 0);
        input.AccessibleName = labelText;
        input.Dock = DockStyle.Fill;
        input.Margin = new Padding(0, 1, 0, 2);
        if (input is TextBox textBox)
        {
            textBox.BorderStyle = BorderStyle.FixedSingle;
            textBox.Font = new Font("Segoe UI", 9.5F);
        }
        if (input is DateTimePicker datePicker)
        {
            datePicker.Format = DateTimePickerFormat.Custom;
            datePicker.CustomFormat = "dd/MM/yyyy";
            datePicker.MinDate = new DateTime(1753, 1, 1);
            datePicker.MaxDate = DateTime.Today;
            datePicker.Font = new Font("Segoe UI", 9F);
        }
        if (input is CheckBox checkBox)
        {
            checkBox.Text = "Nam";
            checkBox.Font = new Font("Segoe UI", 9F);
            checkBox.ForeColor = Color.FromArgb(46, 64, 87);
            checkBox.TextAlign = ContentAlignment.MiddleLeft;
            checkBox.Padding = new Padding(4, 0, 0, 0);
        }
        if (input is ComboBox comboBox)
        {
            comboBox.Font = new Font("Segoe UI", 9F);
            comboBox.FlatStyle = FlatStyle.Flat;
        }
        wrapper.Controls.Add(input, 0, 1);
        grid.Controls.Add(wrapper, column, row);
        if (columnSpan > 1) grid.SetColumnSpan(wrapper, columnSpan);
    }
}
