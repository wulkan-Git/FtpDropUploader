using System.Diagnostics;
using System.Reflection;
using FtpDropUploader.Ui;

namespace FtpDropUploader.Forms;

public sealed class AboutForm : Form
{
    public AboutForm()
    {
        Text = "О программе";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(540, 470);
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
            RowCount = 6,
            Padding = new Padding(36),
            BackColor = Theme.Background
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(root);

        var logo = Theme.CreateLabel("FTP DROP", 24F, FontStyle.Bold);
        logo.ForeColor = Theme.Accent;
        logo.Anchor = AnchorStyles.Left;
        root.Controls.Add(logo, 0, 0);

        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0";
        var description = Theme.CreateLabel($"Быстрая загрузка файлов на FTP/FTPS-сервер\nВерсия {version}  •  Автор: Владимир Wulk@n", 10F);
        description.ForeColor = Theme.Muted;
        description.Anchor = AnchorStyles.Left;
        root.Controls.Add(description, 0, 1);

        root.Controls.Add(CreateLinkCard("Сайт проекта", "https://my.ws-soft.ru"), 0, 2);
        root.Controls.Add(CreateLinkCard("GitHub", "https://github.com/wulkan-Git"), 0, 3);
        root.Controls.Add(CreateLinkCard("Поддержать проект", "https://dalink.to/w_u_l_k_a_n"), 0, 4);

        var closeButton = Theme.CreateButton("Закрыть", primary: true);
        closeButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        closeButton.DialogResult = DialogResult.OK;
        root.Controls.Add(closeButton, 0, 5);
        AcceptButton = closeButton;
        CancelButton = closeButton;
    }

    private static Panel CreateLinkCard(string title, string url)
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Surface,
            Margin = new Padding(0, 6, 0, 6),
            Cursor = Cursors.Hand
        };
        panel.Resize += (_, _) => Theme.ApplyRoundedRegion(panel, 12);

        var titleLabel = Theme.CreateLabel(title, 10F, FontStyle.Bold);
        titleLabel.Location = new Point(16, 9);
        titleLabel.Cursor = Cursors.Hand;
        panel.Controls.Add(titleLabel);

        var urlLabel = Theme.CreateLabel(url, 8.8F);
        urlLabel.ForeColor = Theme.Accent;
        urlLabel.Location = new Point(16, 31);
        urlLabel.Cursor = Cursors.Hand;
        panel.Controls.Add(urlLabel);

        void OpenLink(object? _, EventArgs __)
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Не удалось открыть ссылку", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        panel.Click += OpenLink;
        titleLabel.Click += OpenLink;
        urlLabel.Click += OpenLink;
        return panel;
    }
}
