using FtpDropUploader.Models;
using FtpDropUploader.Services;
using FtpDropUploader.Ui;

namespace FtpDropUploader.Forms;

/// <summary>
/// Управление всеми сохранёнными FTP/FTPS-подключениями.
/// Изменения применяются только после нажатия «Сохранить».
/// </summary>
public sealed class SettingsForm : Form
{
    private readonly SettingsService _settingsService;
    private readonly FtpUploadService _uploadService;

    private readonly ComboBox _profileBox;
    private readonly Button _newProfileButton;
    private readonly Button _deleteProfileButton;
    private readonly TextBox _connectionNameBox;
    private readonly TextBox _hostBox;
    private readonly NumericUpDown _portBox;
    private readonly TextBox _usernameBox;
    private readonly TextBox _passwordBox;
    private readonly TextBox _directoryBox;
    private readonly ComboBox _protocolBox;
    private readonly Label _testStatus;
    private readonly Button _testButton;
    private readonly Button _saveButton;

    private string? _currentProfileId;
    private bool _loadingProfile;

    public ConnectionStore Settings { get; private set; }

    public SettingsForm(ConnectionStore settings, SettingsService settingsService, FtpUploadService uploadService)
    {
        Settings = settings.Clone();
        _settingsService = settingsService;
        _uploadService = uploadService;

        Text = "Настройки подключений";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(700, 720);
        BackColor = Theme.Background;
        ForeColor = Theme.Text;
        Font = new Font("Segoe UI", 10F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Icon = AppIcon.Load();
        ShowIcon = true;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(22),
            BackColor = Theme.Background
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        Controls.Add(root);

        var titlePanel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };
        root.Controls.Add(titlePanel, 0, 0);
        var title = Theme.CreateLabel("Сохранённые серверы", 19F, FontStyle.Bold);
        title.Location = new Point(0, 0);
        titlePanel.Controls.Add(title);
        var subtitle = Theme.CreateLabel("Добавляйте несколько подключений и переключайтесь между ними", 9.5F);
        subtitle.ForeColor = Theme.Muted;
        subtitle.Location = new Point(2, 34);
        titlePanel.Controls.Add(subtitle);

        var selectorPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 2,
            BackColor = Theme.Surface,
            Padding = new Padding(16, 10, 16, 10),
            Margin = new Padding(0, 0, 0, 12)
        };
        selectorPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        selectorPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112));
        selectorPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112));
        selectorPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        selectorPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        selectorPanel.Resize += (_, _) => Theme.ApplyRoundedRegion(selectorPanel, 14);
        root.Controls.Add(selectorPanel, 0, 1);

        var selectorCaption = Theme.CreateLabel("Активное подключение", 9F, FontStyle.Bold);
        selectorCaption.ForeColor = Theme.Muted;
        selectorPanel.Controls.Add(selectorCaption, 0, 0);

        _profileBox = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = Theme.SurfaceLight,
            ForeColor = Theme.Text,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10F),
            Margin = new Padding(0, 0, 10, 0)
        };
        _profileBox.SelectedIndexChanged += (_, _) => SwitchProfile();
        selectorPanel.Controls.Add(_profileBox, 0, 1);

        _newProfileButton = Theme.CreateButton("Добавить");
        _newProfileButton.Dock = DockStyle.Fill;
        _newProfileButton.Margin = new Padding(0, 0, 8, 0);
        _newProfileButton.Click += (_, _) => AddProfile();
        selectorPanel.Controls.Add(_newProfileButton, 1, 1);

        _deleteProfileButton = Theme.CreateButton("Удалить");
        _deleteProfileButton.Dock = DockStyle.Fill;
        _deleteProfileButton.Margin = new Padding(0);
        _deleteProfileButton.Click += (_, _) => DeleteCurrentProfile();
        selectorPanel.Controls.Add(_deleteProfileButton, 2, 1);

        var formPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 8,
            BackColor = Theme.Surface,
            Padding = new Padding(18),
            Margin = new Padding(0)
        };
        formPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        formPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        int[] rowHeights = [54, 54, 54, 54, 50, 30, 60, 50];
        foreach (var height in rowHeights)
            formPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        formPanel.Resize += (_, _) => Theme.ApplyRoundedRegion(formPanel, 16);
        root.Controls.Add(formPanel, 0, 2);

        _connectionNameBox = AddField(formPanel, "Имя подключения", string.Empty, 0, 0, 2);
        _hostBox = AddField(formPanel, "Хост", string.Empty, 1, 0, 1);

        var portContainer = CreateFieldContainer("Порт");
        _portBox = new NumericUpDown
        {
            Minimum = 1,
            Maximum = 65535,
            Value = 21,
            Dock = DockStyle.Fill,
            BackColor = Theme.SurfaceLight,
            ForeColor = Theme.Text,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 10F)
        };
        portContainer.Controls.Add(_portBox);
        formPanel.Controls.Add(portContainer, 1, 1);

        _usernameBox = AddField(formPanel, "Имя пользователя", string.Empty, 2, 0, 1);
        _passwordBox = AddField(formPanel, "Пароль", string.Empty, 2, 1, 1, password: true);
        _directoryBox = AddField(formPanel, "Папка на сервере", "/", 3, 0, 2);

        var protocolContainer = CreateFieldContainer("Тип подключения");
        _protocolBox = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = Theme.SurfaceLight,
            ForeColor = Theme.Text,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10F)
        };
        _protocolBox.Items.AddRange(["FTP — без шифрования", "FTPS — TLS (явный режим)"]);
        _protocolBox.SelectedIndex = 1;
        protocolContainer.Controls.Add(_protocolBox);
        formPanel.Controls.Add(protocolContainer, 0, 4);
        formPanel.SetColumnSpan(protocolContainer, 2);

        var showPassword = new CheckBox
        {
            Text = "Показать пароль",
            AutoSize = true,
            ForeColor = Theme.Muted,
            BackColor = Color.Transparent,
            Margin = new Padding(0, 8, 0, 0)
        };
        showPassword.CheckedChanged += (_, _) => _passwordBox.UseSystemPasswordChar = !showPassword.Checked;
        formPanel.Controls.Add(showPassword, 0, 5);
        formPanel.SetColumnSpan(showPassword, 2);

        var note = Theme.CreateLabel("Пароли сохраняются зашифрованными средствами Windows. Для FTPS сертификат сервера должен быть действующим.", 9F);
        note.ForeColor = Theme.Muted;
        note.MaximumSize = new Size(570, 0);
        note.Margin = new Padding(0, 8, 0, 0);
        formPanel.Controls.Add(note, 0, 6);
        formPanel.SetColumnSpan(note, 2);

        _testStatus = Theme.CreateLabel(string.Empty, 9.5F, FontStyle.Bold);
        _testStatus.AutoSize = false;
        _testStatus.Dock = DockStyle.Fill;
        _testStatus.TextAlign = ContentAlignment.MiddleLeft;
        _testStatus.AutoEllipsis = true;
        _testStatus.Margin = new Padding(0, 0, 12, 0);
        formPanel.Controls.Add(_testStatus, 0, 7);

        _testButton = Theme.CreateButton("Проверить подключение");
        _testButton.Width = 190;
        _testButton.Anchor = AnchorStyles.Right;
        _testButton.Margin = new Padding(0);
        _testButton.Click += async (_, _) => await TestConnectionAsync();
        formPanel.Controls.Add(_testButton, 1, 7);

        var footer = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0),
            BackColor = Theme.Background
        };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 306));
        root.Controls.Add(footer, 0, 3);

        var actionPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Margin = new Padding(0),
            Padding = new Padding(0, 12, 0, 0),
            BackColor = Theme.Background
        };
        footer.Controls.Add(actionPanel, 1, 0);

        _saveButton = Theme.CreateButton("Сохранить все", primary: true);
        _saveButton.Width = 154;
        _saveButton.Margin = new Padding(10, 0, 0, 0);
        _saveButton.Click += (_, _) => SaveSettings();
        actionPanel.Controls.Add(_saveButton);

        var cancelButton = Theme.CreateButton("Отмена");
        cancelButton.DialogResult = DialogResult.Cancel;
        cancelButton.Margin = new Padding(10, 0, 0, 0);
        actionPanel.Controls.Add(cancelButton);

        AcceptButton = _saveButton;
        CancelButton = cancelButton;

        if (Settings.Connections.Count == 0)
        {
            var first = CreateNewProfile();
            Settings.Connections.Add(first);
            Settings.SelectedConnectionId = first.Id;
        }

        RefreshProfileList(Settings.SelectedConnectionId);
    }

    private TextBox AddField(TableLayoutPanel table, string label, string value, int row, int column, int span, bool password = false)
    {
        var container = CreateFieldContainer(label);
        var box = Theme.CreateTextBox(password);
        box.Text = value;
        box.Dock = DockStyle.Fill;
        container.Controls.Add(box);
        table.Controls.Add(container, column, row);
        if (span > 1)
            table.SetColumnSpan(container, span);
        return box;
    }

    private static TableLayoutPanel CreateFieldContainer(string label)
    {
        var container = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0, 0, 12, 8),
            BackColor = Color.Transparent
        };
        container.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        container.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var caption = Theme.CreateLabel(label, 9F, FontStyle.Bold);
        caption.ForeColor = Theme.Muted;
        container.Controls.Add(caption, 0, 0);
        return container;
    }

    private void RefreshProfileList(string? selectedId)
    {
        _loadingProfile = true;
        try
        {
            _profileBox.Items.Clear();
            foreach (var profile in Settings.Connections)
                _profileBox.Items.Add(profile);

            var index = Settings.Connections.FindIndex(x =>
                string.Equals(x.Id, selectedId, StringComparison.OrdinalIgnoreCase));
            _profileBox.SelectedIndex = index >= 0 ? index : 0;
        }
        finally
        {
            _loadingProfile = false;
        }

        if (_profileBox.SelectedItem is AppSettings selected)
            LoadProfile(selected);

        _deleteProfileButton.Enabled = Settings.Connections.Count > 0;
    }

    private void SwitchProfile()
    {
        if (_loadingProfile || _profileBox.SelectedItem is not AppSettings selected)
            return;

        CommitCurrentProfile();
        LoadProfile(selected);
        Settings.SelectedConnectionId = selected.Id;
        _profileBox.Refresh();
    }

    private void LoadProfile(AppSettings profile)
    {
        _loadingProfile = true;
        try
        {
            _currentProfileId = profile.Id;
            _connectionNameBox.Text = profile.ConnectionName;
            _hostBox.Text = profile.Host;
            _portBox.Value = profile.Port is > 0 and <= 65535 ? profile.Port : 21;
            _usernameBox.Text = profile.Username;
            _passwordBox.Text = profile.Password;
            _directoryBox.Text = profile.RemoteDirectory;
            _protocolBox.SelectedIndex = profile.Protocol == TransferProtocol.FtpsExplicit ? 1 : 0;
            _testStatus.Text = string.Empty;
        }
        finally
        {
            _loadingProfile = false;
        }
    }

    private void CommitCurrentProfile()
    {
        if (_loadingProfile || string.IsNullOrWhiteSpace(_currentProfileId))
            return;

        var profile = Settings.Connections.FirstOrDefault(x =>
            string.Equals(x.Id, _currentProfileId, StringComparison.OrdinalIgnoreCase));
        if (profile is null)
            return;

        profile.ConnectionName = _connectionNameBox.Text.Trim();
        profile.Host = _hostBox.Text.Trim();
        profile.Port = (int)_portBox.Value;
        profile.Username = _usernameBox.Text.Trim();
        profile.Password = _passwordBox.Text;
        profile.RemoteDirectory = _directoryBox.Text.Trim();
        profile.Protocol = _protocolBox.SelectedIndex == 1
            ? TransferProtocol.FtpsExplicit
            : TransferProtocol.Ftp;
    }

    private AppSettings ReadCurrentProfileFromForm()
    {
        return new AppSettings
        {
            Id = _currentProfileId ?? Guid.NewGuid().ToString("N"),
            ConnectionName = _connectionNameBox.Text.Trim(),
            Host = _hostBox.Text.Trim(),
            Port = (int)_portBox.Value,
            Username = _usernameBox.Text.Trim(),
            Password = _passwordBox.Text,
            RemoteDirectory = _directoryBox.Text.Trim(),
            Protocol = _protocolBox.SelectedIndex == 1 ? TransferProtocol.FtpsExplicit : TransferProtocol.Ftp
        };
    }

    private void AddProfile()
    {
        CommitCurrentProfile();
        var profile = CreateNewProfile();
        Settings.Connections.Add(profile);
        Settings.SelectedConnectionId = profile.Id;
        RefreshProfileList(profile.Id);
        _connectionNameBox.SelectAll();
        _connectionNameBox.Focus();
    }

    private AppSettings CreateNewProfile()
    {
        var number = 1;
        string name;
        do
        {
            name = number == 1 ? "Новый сервер" : $"Новый сервер {number}";
            number++;
        }
        while (Settings.Connections.Any(x =>
            string.Equals(x.ConnectionName, name, StringComparison.OrdinalIgnoreCase)));

        return new AppSettings
        {
            ConnectionName = name,
            Port = 21,
            RemoteDirectory = "/",
            Protocol = TransferProtocol.FtpsExplicit
        };
    }

    private void DeleteCurrentProfile()
    {
        if (_profileBox.SelectedItem is not AppSettings selected)
            return;

        var answer = MessageBox.Show(
            this,
            $"Удалить подключение «{selected.ConnectionName}»?",
            "Удаление сервера",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (answer != DialogResult.Yes)
            return;

        Settings.Connections.RemoveAll(x =>
            string.Equals(x.Id, selected.Id, StringComparison.OrdinalIgnoreCase));

        if (Settings.Connections.Count == 0)
            Settings.Connections.Add(CreateNewProfile());

        var next = Settings.Connections[0];
        Settings.SelectedConnectionId = next.Id;
        _currentProfileId = null;
        RefreshProfileList(next.Id);
    }

    private bool ValidateProfile(AppSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.ConnectionName))
        {
            ShowValidation("Укажите имя подключения.", _connectionNameBox);
            return false;
        }

        if (string.IsNullOrWhiteSpace(settings.Host))
        {
            ShowValidation("Укажите хост сервера.", _hostBox);
            return false;
        }

        if (string.IsNullOrWhiteSpace(settings.Username))
        {
            ShowValidation("Укажите имя пользователя.", _usernameBox);
            return false;
        }

        return true;
    }

    private bool ValidateAllProfiles()
    {
        var duplicateName = Settings.Connections
            .GroupBy(x => x.ConnectionName.Trim(), StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault(group => !string.IsNullOrWhiteSpace(group.Key) && group.Count() > 1);

        if (duplicateName is not null)
        {
            var duplicate = duplicateName.First();
            SelectProfile(duplicate.Id);
            ShowValidation("Имена сохранённых подключений должны отличаться.", _connectionNameBox);
            return false;
        }

        foreach (var profile in Settings.Connections)
        {
            if (profile.IsConfigured && !string.IsNullOrWhiteSpace(profile.ConnectionName))
                continue;

            SelectProfile(profile.Id);
            return ValidateProfile(profile);
        }

        return true;
    }

    private void SelectProfile(string id)
    {
        CommitCurrentProfile();
        var index = Settings.Connections.FindIndex(x =>
            string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
            return;

        _loadingProfile = true;
        _profileBox.SelectedIndex = index;
        _loadingProfile = false;
        LoadProfile(Settings.Connections[index]);
        Settings.SelectedConnectionId = id;
    }

    private void ShowValidation(string message, Control control)
    {
        MessageBox.Show(this, message, "Проверьте настройки", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        control.Focus();
    }

    private async Task TestConnectionAsync()
    {
        var candidate = ReadCurrentProfileFromForm();
        if (!ValidateProfile(candidate))
            return;

        SetConnectionTestBusy(true);
        _testStatus.Text = $"Подключение к {candidate.Host}:{candidate.Port}...";
        _testStatus.ForeColor = Theme.Warning;
        _testStatus.Refresh();

        // Даём форме перерисовать надпись до начала сетевой операции.
        await Task.Yield();

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        try
        {
            await _uploadService.TestConnectionAsync(candidate, timeout.Token);
            CommitCurrentProfile();

            _testStatus.Text = "Подключение успешно";
            _testStatus.ForeColor = Theme.Success;

            MessageBox.Show(
                this,
                $"Соединение с сервером «{candidate.ConnectionName}» установлено." + Environment.NewLine + Environment.NewLine +
                $"Адрес: {candidate.Host}:{candidate.Port}" + Environment.NewLine +
                $"Тип: {(candidate.Protocol == TransferProtocol.FtpsExplicit ? "FTPS" : "FTP")}",
                "Проверка подключения",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (OperationCanceledException)
        {
            _testStatus.Text = "Превышено время ожидания";
            _testStatus.ForeColor = Theme.Danger;
            MessageBox.Show(
                this,
                "Сервер не ответил за 20 секунд. Проверьте хост, порт, тип подключения и доступность сервера.",
                "Проверка не пройдена",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            _testStatus.Text = "Ошибка подключения";
            _testStatus.ForeColor = Theme.Danger;
            MessageBox.Show(
                this,
                $"Не удалось подключиться к {candidate.Host}:{candidate.Port}." + Environment.NewLine + Environment.NewLine +
                ex.GetBaseException().Message,
                "Проверка не пройдена",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            SetConnectionTestBusy(false);
        }
    }

    private void SetConnectionTestBusy(bool busy)
    {
        _testButton.Enabled = !busy;
        _testButton.Text = busy ? "Проверяется..." : "Проверить подключение";
        _saveButton.Enabled = !busy;
        _newProfileButton.Enabled = !busy;
        _deleteProfileButton.Enabled = !busy && Settings.Connections.Count > 0;
        _profileBox.Enabled = !busy;
        _connectionNameBox.Enabled = !busy;
        _hostBox.Enabled = !busy;
        _portBox.Enabled = !busy;
        _usernameBox.Enabled = !busy;
        _passwordBox.Enabled = !busy;
        _directoryBox.Enabled = !busy;
        _protocolBox.Enabled = !busy;
        UseWaitCursor = busy;
    }

    private void SaveSettings()
    {
        CommitCurrentProfile();
        if (!ValidateAllProfiles())
            return;

        Settings.SelectedConnectionId = _currentProfileId ?? Settings.Connections[0].Id;

        try
        {
            _settingsService.Save(Settings);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Не удалось сохранить настройки", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
