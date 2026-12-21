using GamePublishing.Data;
using GamePublishing.Services;
using GamePublishing.Utils;

namespace GamePublishing.UI;

/// <summary>
/// Cửa sổ chính, 7 tab. Phần này lo khung cửa sổ, vòng đời (hỏi nạp khi mở, hỏi lưu khi đóng),
/// tab Báo cáo và tab Dữ liệu; 5 tab quản lý nằm ở MainForm.Tabs.cs.
/// </summary>
public partial class MainForm : Form
{
    private Publisher _publisher;

    /// <summary>true khi đang nạp lại ComboBox, để sự kiện đổi lựa chọn không gọi lại chính việc nạp.</summary>
    private bool _busy;

    private SheetData? _report;

    private readonly TabControl tabs = new() { Name = "tabs", Dock = DockStyle.Fill };
    private readonly StatusStrip status = new() { Name = "status" };
    private readonly ToolStripStatusLabel lblStatus = new() { Name = "lblStatus", Text = "Sẵn sàng." };

    private readonly ComboBox cboReport = new() { Name = "cboReport", DropDownStyle = ComboBoxStyle.DropDownList, Width = 240 };
    private readonly NumericUpDown numTopN = new() { Name = "numTopN", Minimum = 1, Maximum = 100, Value = 10, Width = 60 };
    private readonly Label lblReport = new() { Name = "lblReport", AutoSize = true, Margin = new Padding(3, 8, 3, 3) };
    private readonly DataGridView gridReport = UiHelper.NewGrid("gridReport");

    private readonly Label lblImport = new() { Name = "lblImport", AutoSize = true, Margin = new Padding(3, 8, 3, 3) };
    private readonly DataGridView gridImportErrors = UiHelper.NewGrid("gridImportErrors");

    public Publisher Publisher => _publisher;

    public MainForm()
    {
        _publisher = SampleData.CreatePublisher();

        Name = "MainForm";
        Font = new Font("Segoe UI", 10F);
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1240, 700);
        MinimumSize = new Size(960, 560);

        tabs.TabPages.AddRange(new[]
        {
            BuildGameTab(), BuildStudioTab(), BuildPlayerTab(), BuildServerTab(), BuildChannelTab(),
            BuildReportTab(), BuildDataTab()
        });
        status.Items.Add(lblStatus);
        Controls.Add(tabs);
        Controls.Add(status);

        Load += (s, e) =>
        {
            AskLoadOnStart();
            RefreshAll();
        };
        FormClosing += AskSaveOnClose;
    }

    /// <summary>Vẽ lại mọi lưới và danh sách chọn theo Publisher đang dùng.</summary>
    public void RefreshAll()
    {
        Text = $"{UiHelper.AppTitle} · {_publisher.Name}";
        _busy = true;
        UiHelper.FillCombo(cboServerGame, _publisher.Games.GetAll(), "Tất cả game");
        UiHelper.FillCombo(cboTxChannel, _publisher.Channels, "Tất cả kênh");
        _busy = false;
        RefreshGames();
        RefreshStudios();
        RefreshPlayers();
        RefreshServers();
        RefreshChannels();
    }

    public void SaveTo(string path)
    {
        ExcelStorage.Save(_publisher, path);
        SetStatus($"Đã lưu toàn bộ dữ liệu vào {path}");
    }

    /// <summary>Load ném lỗi thì phép gán không chạy, dữ liệu đang dùng còn nguyên.</summary>
    public void LoadFrom(string path)
    {
        Publisher loaded = ExcelStorage.Load(path);
        _publisher = loaded;
        SetStatus($"Đã nạp: {_publisher.Studios.Count} studio, {_publisher.Games.Count} game, "
                  + $"{_publisher.Players.Count} người chơi, {_publisher.Servers.Count} máy chủ, "
                  + $"{_publisher.Servers.Sum(s => s.Count)} nhân vật, {_publisher.AllTransactions().Count} giao dịch.");
    }

    public void ImportFrom(string path)
    {
        var (ok, errors) = ExcelStorage.ImportPlayers(_publisher, path);
        lblImport.Text = $"Nhập thành công {ok} người chơi."
                         + (errors.Count == 0 ? "" : $" Có {errors.Count} dòng lỗi (đã bỏ qua):");
        UiHelper.Fill(gridImportErrors, new SheetData("Errors", "Dòng lỗi", new[] { "Chi tiết lỗi" },
            errors.Select(e => new[] { e }).ToList()));
        SetStatus(lblImport.Text);
    }

    public void RestoreSample()
    {
        _publisher = SampleData.CreatePublisher();
        SetStatus("Đã khôi phục dữ liệu mẫu.");
    }

    public void ShowReport()
    {
        Publisher p = _publisher;
        SheetData report = cboReport.SelectedIndex switch
        {
            0 => StatisticsReport.RevenueByGame(p),
            1 => StatisticsReport.RevenueByStudio(p),
            2 => StatisticsReport.RevenueByGenre(p),
            3 => StatisticsReport.TopPlayers(p, (int)numTopN.Value),
            4 => StatisticsReport.VipTiers(p),
            5 => StatisticsReport.ChannelStats(p),
            6 => StatisticsReport.TopUpDistribution(p),
            7 => StatisticsReport.ServerStats(p),
            8 => StatisticsReport.MinorTopUp(p),
            _ => throw new BusinessRuleException("Chưa chọn báo cáo.")
        };
        _report = report;
        lblReport.Text = report.Title;
        UiHelper.Fill(gridReport, report);
    }

    private TabPage BuildReportTab()
    {
        cboReport.Items.AddRange(StatisticsReport.Names);
        cboReport.SelectedIndex = 0;
        var bar = NewBar(
            Caption("Báo cáo:"), cboReport, Caption("N:"), numTopN,
            NewButton("btnReportView", "Xem", ShowReport, refresh: false),
            NewButton("btnReportExport", "Xuất Excel", () =>
            {
                if (_report == null) throw new BusinessRuleException("Chưa có báo cáo nào đang xem.");
                Exported(ExcelExporter.ExportSheets($"Report_{_report.SheetName}.xlsx", _report));
            }, refresh: false),
            NewButton("btnReportExportAll", "Xuất tất cả",
                () => Exported(StatisticsReport.ExportAll(_publisher, (int)numTopN.Value)), refresh: false));
        return NewTab("tabReport", "Báo cáo", gridReport, bar, NewBar(lblReport));
    }

    private TabPage BuildDataTab()
    {
        var bar = NewBar(
            NewButton("btnDataSave", "Lưu toàn bộ", () => SaveTo(ExcelStorage.DefaultPath), refresh: false),
            NewButton("btnDataLoad", "Nạp từ file", () =>
            {
                if (PickFile(ExcelStorage.DefaultPath) is not string path) return;
                LoadFrom(path);
                UiHelper.Info(lblStatus.Text!);
            }),
            NewButton("btnDataTemplate", "Tạo file mẫu",
                () => Exported(ExcelStorage.CreatePlayerTemplate()), refresh: false),
            NewButton("btnDataImport", "Nhập người chơi từ Excel", () =>
            {
                if (PickFile(ExcelStorage.TemplatePath) is not string path) return;
                ImportFrom(path);
                UiHelper.Info(lblImport.Text);
            }),
            NewButton("btnDataSample", "Khôi phục dữ liệu mẫu", () =>
            {
                if (UiHelper.Confirm("Bỏ dữ liệu đang dùng và quay về bộ dữ liệu mẫu?")) RestoreSample();
            }),
            NewButton("btnDataExport", "Xuất dữ liệu hiển thị ra Excel",
                () => Exported(StatisticsReport.ExportData(_publisher)), refresh: false));
        lblImport.Text = $"File dữ liệu mặc định: {ExcelStorage.DefaultPath}";
        return NewTab("tabData", "Dữ liệu", gridImportErrors, bar, NewBar(lblImport));
    }

    private void AskLoadOnStart()
    {
        if (!File.Exists(ExcelStorage.DefaultPath)) return;
        if (!UiHelper.Confirm("Tìm thấy file dữ liệu đã lưu. Nạp dữ liệu từ file này?")) return;
        try
        {
            LoadFrom(ExcelStorage.DefaultPath);
        }
        catch (DataFileException ex)
        {
            UiHelper.Error($"Lỗi dữ liệu file: {ex.Message}\nChương trình dùng dữ liệu mẫu.");
        }
    }

    private void AskSaveOnClose(object? sender, FormClosingEventArgs e)
    {
        DialogResult answer = UiHelper.ShowBox("Lưu dữ liệu trước khi thoát?",
            MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
        if (answer == DialogResult.Cancel)
            e.Cancel = true;
        else if (answer == DialogResult.Yes && !UiHelper.Run(() => SaveTo(ExcelStorage.DefaultPath)))
            e.Cancel = true;
    }

    private string? PickFile(string suggested)
    {
        using var dialog = new OpenFileDialog { Filter = "Excel (*.xlsx)|*.xlsx", Title = "Chọn file Excel" };
        if (File.Exists(suggested))
        {
            dialog.InitialDirectory = Path.GetDirectoryName(suggested);
            dialog.FileName = Path.GetFileName(suggested);
        }
        return dialog.ShowDialog(this) == DialogResult.OK ? dialog.FileName : null;
    }

    private void Exported(string path)
    {
        SetStatus($"Đã ghi file {path}");
        UiHelper.Info($"Đã ghi file:\n{path}");
    }

    private void SetStatus(string text) => lblStatus.Text = text;

    private bool ShowEntry(EntryForm form)
    {
        using (form) return form.ShowDialog(this) == DialogResult.OK;
    }

    /// <summary>Mọi nút bấm chạy qua UiHelper.Run; thao tác thành công thì vẽ lại các lưới.</summary>
    private Button NewButton(string name, string text, Action action, bool refresh = true)
    {
        var button = new Button { Name = name, Text = text, AutoSize = true, MinimumSize = new Size(0, 32), Margin = new Padding(3) };
        button.Click += (s, e) =>
        {
            if (UiHelper.Run(action) && refresh) RefreshAll();
        };
        return button;
    }

    private static Label Caption(string text) => new() { Text = text, AutoSize = true, Margin = new Padding(8, 9, 0, 3) };

    private static FlowLayoutPanel NewBar(params Control[] controls)
    {
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(0, 0, 0, 4) };
        bar.Controls.AddRange(controls);
        return bar;
    }

    /// <summary>Một tab gồm các thanh điều khiển xếp từ trên xuống và phần thân chiếm chỗ còn lại.</summary>
    private static TabPage NewTab(string name, string text, Control body, params Control[] bars)
    {
        var page = new TabPage(text) { Name = name, Padding = new Padding(8) };
        body.Dock = DockStyle.Fill;
        page.Controls.Add(body);
        // Control thêm sau được dock trước, nên thêm ngược để thanh đầu tiên nằm trên cùng.
        for (int i = bars.Length - 1; i >= 0; i--) page.Controls.Add(bars[i]);
        return page;
    }

    /// <summary>Lưới nằm phía trên với chiều cao cố định, dành chỗ còn lại cho lưới chi tiết bên dưới.</summary>
    private static DataGridView NewTopGrid(string name, int height)
    {
        DataGridView grid = UiHelper.NewGrid(name);
        grid.Dock = DockStyle.Top;
        grid.Height = height;
        return grid;
    }
}
