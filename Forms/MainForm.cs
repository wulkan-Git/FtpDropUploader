using System.ComponentModel;
using FtpDropUploader.Models;
using FtpDropUploader.Services;
using FtpDropUploader.Ui;

namespace FtpDropUploader.Forms;

public sealed class MainForm : Form
{
    private readonly SettingsService _settingsService = new();
    private readonly FtpUploadService _uploadService = new();
    private readonly BindingList<UploadItem> _items = [];

    private ConnectionStore _connectionStore;
    private AppSettings _settings;
    private CancellationTokenSource? _uploadCancellation;
    private bool _updatingServerSelector;

    private readonly Label _connectionLabel;
    private readonly ComboBox _serverBox;
    private readonly Label _summaryLabel;
    private readonly Label _dropHintLabel;
    private readonly DataGridView _grid;
    private readonly Button _addButton;
    private readonly Button _clearButton;
    private readonly Button _uploadButton;
    private readonly Button _cancelButton;
    private readonly ProgressBar _overallProgress;

    public MainForm()
    {
        _connectionStore = _settingsService.Load();
        _settings = _connectionStore.SelectedConnection?.Clone() ?? new AppSettings();

        Text = "FTP Drop Uploader";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = true;
        ClientSize = new Size(1000, 680);
        BackColor = Theme.Background;
        ForeColor = Theme.Text;
        Font = new Font("Segoe UI", 10F);
        AutoScaleMode = AutoScaleMode.Dpi;
        AllowDrop = true;
        Icon = AppIcon.Load();
        ShowIcon = true;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(24),
            BackColor = Theme.Background
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 190));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 86));
        Controls.Add(root);

        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            Margin = new Padding(0),
            BackColor = Theme.Background
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 230));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 136));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 144));
        root.Controls.Add(header, 0, 0);

        var headingPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0),
            BackColor = Theme.Background
        };
        headingPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        headingPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        header.Controls.Add(headingPanel, 0, 0);

        var title = Theme.CreateLabel("FTP Drop Uploader", 20F, FontStyle.Bold);
        title.Anchor = AnchorStyles.Left;
        title.Margin = new Padding(0);
        headingPanel.Controls.Add(title, 0, 0);

        _connectionLabel = Theme.CreateLabel(string.Empty, 9.5F);
        _connectionLabel.ForeColor = Theme.Muted;
        _connectionLabel.Anchor = AnchorStyles.Left;
        _connectionLabel.AutoEllipsis = true;
        _connectionLabel.Margin = new Padding(2, 0, 10, 8);
        headingPanel.Controls.Add(_connectionLabel, 0, 1);

        _serverBox = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = Theme.SurfaceLight,
            ForeColor = Theme.Text,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10F),
            Margin = new Padding(8, 13, 8, 29)
        };
        _serverBox.SelectedIndexChanged += (_, _) => SelectServerFromComboBox();
        header.Controls.Add(_serverBox, 1, 0);

        var settingsButton = Theme.CreateButton("Серверы");
        settingsButton.Dock = DockStyle.Fill;
        settingsButton.Margin = new Padding(4, 12, 4, 28);
        settingsButton.Click += (_, _) => OpenSettings();
        header.Controls.Add(settingsButton, 2, 0);

        var aboutButton = Theme.CreateButton("О программе");
        aboutButton.Dock = DockStyle.Fill;
        aboutButton.Margin = new Padding(4, 12, 0, 28);
        aboutButton.Click += (_, _) => new AboutForm().ShowDialog(this);
        header.Controls.Add(aboutButton, 3, 0);

        var dropZone = new DropZonePanel { Dock = DockStyle.Fill, Margin = new Padding(0, 6, 0, 14) };
        root.Controls.Add(dropZone, 0, 1);

        var dropContent = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Color.Transparent
        };
        dropContent.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        dropContent.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        dropContent.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        dropZone.Controls.Add(dropContent);

        var icon = Theme.CreateLabel("⇧", 34F, FontStyle.Bold);
        icon.ForeColor = Theme.Accent;
        icon.Anchor = AnchorStyles.None;
        dropContent.Controls.Add(icon, 0, 0);

        _dropHintLabel = Theme.CreateLabel("Перетащите файлы сюда", 15F, FontStyle.Bold);
        _dropHintLabel.Anchor = AnchorStyles.None;
        dropContent.Controls.Add(_dropHintLabel, 0, 1);

        var dropSubHint = Theme.CreateLabel("или выберите их кнопкой ниже", 9.5F);
        dropSubHint.ForeColor = Theme.Muted;
        dropSubHint.Anchor = AnchorStyles.None;
        dropContent.Controls.Add(dropSubHint, 0, 2);

        ConfigureDropTarget(dropZone);
        ConfigureDropTarget(dropContent);
        ConfigureDropTarget(icon);
        ConfigureDropTarget(_dropHintLabel);
        ConfigureDropTarget(dropSubHint);
        ConfigureDropTarget(this);

        _grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            DataSource = _items,
            AutoGenerateColumns = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            MultiSelect = true,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            ReadOnly = true,
            BackgroundColor = Theme.Surface,
            BorderStyle = BorderStyle.None,
            GridColor = Theme.Border,
            RowHeadersVisible = false,
            EnableHeadersVisualStyles = false,
            ColumnHeadersHeight = 42,
            RowTemplate = { Height = 42 },
            Margin = new Padding(0)
        };

        _grid.DefaultCellStyle.BackColor = Theme.Surface;
        _grid.DefaultCellStyle.ForeColor = Theme.Text;
        _grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(42, 61, 97);
        _grid.DefaultCellStyle.SelectionForeColor = Theme.Text;
        _grid.DefaultCellStyle.Font = new Font("Segoe UI", 9.5F);
        _grid.ColumnHeadersDefaultCellStyle.BackColor = Theme.SurfaceLight;
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = Theme.Muted;
        _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);

        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(UploadItem.FileName),
            HeaderText = "Файл",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            FillWeight = 55
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(UploadItem.SizeText),
            HeaderText = "Размер",
            Width = 110
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(UploadItem.Status),
            HeaderText = "Статус",
            Width = 150
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(UploadItem.Progress),
            HeaderText = "Прогресс",
            Width = 170
        });
        _grid.CellPainting += GridOnCellPainting;
        root.Controls.Add(_grid, 0, 2);

        var footer = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0),
            Padding = new Padding(0, 12, 0, 0),
            BackColor = Theme.Background
        };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 620));
        root.Controls.Add(footer, 0, 3);

        var progressPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0),
            BackColor = Theme.Background
        };
        progressPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        progressPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 16));
        footer.Controls.Add(progressPanel, 0, 0);

        _summaryLabel = Theme.CreateLabel("Файлы не выбраны", 9.5F);
        _summaryLabel.ForeColor = Theme.Muted;
        _summaryLabel.Anchor = AnchorStyles.Left;
        _summaryLabel.AutoEllipsis = true;
        _summaryLabel.Margin = new Padding(0);
        progressPanel.Controls.Add(_summaryLabel, 0, 0);

        _overallProgress = new ProgressBar
        {
            Anchor = AnchorStyles.Left | AnchorStyles.Right,
            Height = 8,
            Minimum = 0,
            Maximum = 100,
            Style = ProgressBarStyle.Continuous,
            Margin = new Padding(0, 0, 24, 0)
        };
        progressPanel.Controls.Add(_overallProgress, 0, 1);

        var actionPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Margin = new Padding(0),
            Padding = new Padding(0, 0, 0, 0),
            BackColor = Theme.Background
        };
        footer.Controls.Add(actionPanel, 1, 0);

        _uploadButton = Theme.CreateButton("Загрузить", primary: true);
        _uploadButton.Margin = new Padding(8, 0, 0, 0);
        _uploadButton.Click += async (_, _) => await UploadFilesAsync();
        actionPanel.Controls.Add(_uploadButton);

        _cancelButton = Theme.CreateButton("Отмена");
        _cancelButton.Enabled = false;
        _cancelButton.Margin = new Padding(8, 0, 0, 0);
        _cancelButton.Click += (_, _) => _uploadCancellation?.Cancel();
        actionPanel.Controls.Add(_cancelButton);

        _clearButton = Theme.CreateButton("Очистить");
        _clearButton.Margin = new Padding(8, 0, 0, 0);
        _clearButton.Click += (_, _) => ClearFiles();
        actionPanel.Controls.Add(_clearButton);

        _addButton = Theme.CreateButton("Выбрать файлы");
        _addButton.Width = 170;
        _addButton.Margin = new Padding(8, 0, 0, 0);
        _addButton.Click += (_, _) => SelectFiles();
        actionPanel.Controls.Add(_addButton);

        _items.ListChanged += (_, _) => RefreshSummary();
        RefreshServerSelector();
        UpdateConnectionLabel();
        RefreshSummary();
    }

    private void ConfigureDropTarget(Control control)
    {
        control.AllowDrop = true;
        control.DragEnter += (_, e) =>
        {
            e.Effect = e.Data?.GetDataPresent(DataFormats.FileDrop) == true
                ? DragDropEffects.Copy
                : DragDropEffects.None;
        };
        control.DragDrop += (_, e) =>
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] paths)
                AddFiles(paths);
        };
    }

    private void SelectFiles()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Выберите файлы для загрузки",
            Filter = "Все файлы (*.*)|*.*",
            Multiselect = true,
            CheckFileExists = true,
            RestoreDirectory = true
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
            AddFiles(dialog.FileNames);
    }

    private void AddFiles(IEnumerable<string> paths)
    {
        if (_uploadCancellation is not null)
            return;

        var existing = new HashSet<string>(_items.Select(x => x.FullPath), StringComparer.OrdinalIgnoreCase);
        foreach (var path in paths)
        {
            if (!File.Exists(path))
                continue;

            var fullPath = Path.GetFullPath(path);
            if (existing.Add(fullPath))
                _items.Add(new UploadItem(fullPath));
        }

        _grid.ClearSelection();
        RefreshSummary();
    }

    private void ClearFiles()
    {
        if (_uploadCancellation is not null)
            return;

        _items.Clear();
        _overallProgress.Value = 0;
    }

    private async Task UploadFilesAsync()
    {
        if (_items.Count == 0)
        {
            MessageBox.Show(this, "Сначала добавьте хотя бы один файл.", "Нет файлов", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (!_settings.IsConfigured)
        {
            MessageBox.Show(this, "Сначала заполните настройки подключения.", "Нужно подключение", MessageBoxButtons.OK, MessageBoxIcon.Information);
            OpenSettings();
            if (!_settings.IsConfigured)
                return;
        }

        SetBusy(true);
        _uploadCancellation = new CancellationTokenSource();
        _overallProgress.Value = 0;

        foreach (var item in _items)
        {
            item.Progress = 0;
            item.Status = "Ожидает";
        }

        try
        {
            var files = _items.Select(x => x.FullPath).ToArray();
            var results = await _uploadService.UploadBatchAsync(
                _settings,
                files,
                (index, status) =>
                {
                    if (index >= 0 && index < _items.Count)
                        _items[index].Status = status;
                    else
                        _summaryLabel.Text = status;
                },
                (index, progress) =>
                {
                    if (index >= 0 && index < _items.Count)
                        _items[index].Progress = progress;
                    UpdateOverallProgress();
                    _grid.Invalidate();
                },
                _uploadCancellation.Token);

            var succeeded = results.Count(x => x.Success);
            var failed = results.Count - succeeded;
            _summaryLabel.Text = failed == 0
                ? $"Готово: загружено {succeeded} из {results.Count}"
                : $"Готово: {succeeded} успешно, {failed} с ошибкой";

            if (failed > 0)
            {
                var details = string.Join(Environment.NewLine,
                    results.Where(x => !x.Success)
                        .Take(8)
                        .Select(x => $"• {_items[x.Index].FileName}: {x.Message}"));

                MessageBox.Show(this, details, "Некоторые файлы не загрузились", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        catch (OperationCanceledException)
        {
            foreach (var item in _items.Where(x => x.Status is "Ожидает" or "Загрузка..."))
                item.Status = "Отменён";

            _summaryLabel.Text = "Загрузка отменена";
        }
        catch (Exception ex)
        {
            _summaryLabel.Text = "Ошибка подключения";
            MessageBox.Show(this, ex.GetBaseException().Message, "Не удалось подключиться", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _uploadCancellation?.Dispose();
            _uploadCancellation = null;
            SetBusy(false);
            UpdateOverallProgress();
        }
    }

    private void OpenSettings()
    {
        using var form = new SettingsForm(_connectionStore.Clone(), _settingsService, _uploadService);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            _connectionStore = form.Settings.Clone();
            _settings = _connectionStore.SelectedConnection?.Clone() ?? new AppSettings();
            RefreshServerSelector();
            UpdateConnectionLabel();
        }
    }

    private void RefreshServerSelector()
    {
        _updatingServerSelector = true;
        try
        {
            _serverBox.DataSource = null;
            _serverBox.Items.Clear();

            if (_connectionStore.Connections.Count == 0)
            {
                _serverBox.Items.Add("Нет сохранённых серверов");
                _serverBox.SelectedIndex = 0;
                _serverBox.Enabled = false;
                return;
            }

            _serverBox.Enabled = _uploadCancellation is null;
            foreach (var connection in _connectionStore.Connections)
                _serverBox.Items.Add(connection);

            var selectedIndex = _connectionStore.Connections.FindIndex(x =>
                string.Equals(x.Id, _connectionStore.SelectedConnectionId, StringComparison.OrdinalIgnoreCase));

            _serverBox.SelectedIndex = selectedIndex >= 0 ? selectedIndex : 0;
        }
        finally
        {
            _updatingServerSelector = false;
        }
    }

    private void SelectServerFromComboBox()
    {
        if (_updatingServerSelector || _serverBox.SelectedItem is not AppSettings selected)
            return;

        var connection = _connectionStore.Connections.FirstOrDefault(x =>
            string.Equals(x.Id, selected.Id, StringComparison.OrdinalIgnoreCase));
        if (connection is null)
            return;

        _connectionStore.SelectedConnectionId = connection.Id;
        _settings = connection.Clone();
        UpdateConnectionLabel();

        try
        {
            _settingsService.Save(_connectionStore);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Не удалось сохранить выбранный сервер", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void SetBusy(bool busy)
    {
        _addButton.Enabled = !busy;
        _clearButton.Enabled = !busy;
        _uploadButton.Enabled = !busy;
        _cancelButton.Enabled = busy;
        _grid.Enabled = !busy;
        _serverBox.Enabled = !busy && _connectionStore.Connections.Count > 0;
        _dropHintLabel.Text = busy ? "Идёт загрузка файлов" : "Перетащите файлы сюда";
    }

    private void UpdateConnectionLabel()
    {
        _connectionLabel.Text = _settings.IsConfigured
            ? $"{_settings.ConnectionName}  •  {_settings.Host}:{_settings.Port}  •  {(_settings.Protocol == TransferProtocol.FtpsExplicit ? "FTPS" : "FTP")}"
            : "Подключение не настроено";

        _connectionLabel.ForeColor = _settings.IsConfigured ? Theme.Success : Theme.Warning;
    }

    private void RefreshSummary()
    {
        if (_uploadCancellation is not null)
            return;

        _summaryLabel.Text = _items.Count == 0
            ? "Файлы не выбраны"
            : $"Выбрано файлов: {_items.Count}  •  общий размер: {FormatTotalSize(_items.Sum(x => x.Size))}";
    }

    private void UpdateOverallProgress()
    {
        if (_items.Count == 0)
        {
            _overallProgress.Value = 0;
            return;
        }

        var average = (int)Math.Round(_items.Average(x => x.Progress));
        _overallProgress.Value = Math.Clamp(average, 0, 100);
    }

    private void GridOnCellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex != 3)
            return;

        e.PaintBackground(e.CellBounds, true);
        var progress = Convert.ToDouble(e.FormattedValue ?? 0d);
        var barBounds = new Rectangle(e.CellBounds.X + 10, e.CellBounds.Y + 12, e.CellBounds.Width - 20, e.CellBounds.Height - 24);

        using var backgroundBrush = new SolidBrush(Theme.SurfaceLight);
        e.Graphics.FillRectangle(backgroundBrush, barBounds);

        var fillWidth = (int)Math.Round(barBounds.Width * Math.Clamp(progress, 0, 100) / 100d);
        if (fillWidth > 0)
        {
            using var fillBrush = new SolidBrush(progress >= 100 ? Theme.Success : Theme.Accent);
            e.Graphics.FillRectangle(fillBrush, new Rectangle(barBounds.X, barBounds.Y, fillWidth, barBounds.Height));
        }

        TextRenderer.DrawText(
            e.Graphics,
            $"{progress:0}%",
            _grid.Font,
            e.CellBounds,
            Theme.Text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

        e.Handled = true;
    }

    private static string FormatTotalSize(long bytes)
    {
        string[] units = ["Б", "КБ", "МБ", "ГБ", "ТБ"];
        double size = bytes;
        var unit = 0;
        while (size >= 1024 && unit < units.Length - 1)
        {
            size /= 1024;
            unit++;
        }
        return unit == 0 ? $"{size:0} {units[unit]}" : $"{size:0.##} {units[unit]}";
    }
}
