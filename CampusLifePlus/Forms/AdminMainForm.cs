using CampusLifePlus.Data;
using CampusLifePlus.Models;
using CampusLifePlus.Services;
using System.IO;

namespace CampusLifePlus.Forms;

public sealed class AdminMainForm : Form
{
    private readonly User _admin;
    private readonly Panel _main = new() { Dock = DockStyle.Fill, Padding = new Padding(12) };

    public AdminMainForm(User admin)
    {
        _admin = admin;
        Text = "PicoLife+ 管理者";
        WindowState = FormWindowState.Maximized;

        var icon = LoadAppIcon();
        if (icon != null)
        {
            Icon = icon;
        }

        Controls.Add(_main);
        Controls.Add(Menu());
        ShowDashboard();
    }

    private static Icon? LoadAppIcon()
    {
        var possiblePaths = new[]
        {
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "PicoLife.ico"),
            Path.Combine(Application.StartupPath, "Assets", "PicoLife.ico")
        };

        foreach (var path in possiblePaths)
        {
            if (File.Exists(path))
            {
                return new Icon(path);
            }
        }

        try
        {
            return Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        }
        catch
        {
            return null;
        }
    }

    private Control Menu()
    {
        var side = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            Width = 190,
            BackColor = Color.FromArgb(15, 23, 42),
            Padding = new Padding(10),
            FlowDirection = FlowDirection.TopDown
        };

        Add("Dashboard", ShowDashboard);
        Add("帳號管理", ShowUsers);
        Add("家庭與綁定管理", () => ShowTable("SELECT * FROM Families; SELECT * FROM ParentStudentLinks"));
        Add("公告管理", ShowAnnouncements);
        Add("操作紀錄", () => ShowGrid(DatabaseHelper.ExecuteQuery("SELECT * FROM AuditLogs ORDER BY LogId DESC")));
        Add("資料備份", Backup);
        Add("系統統計", ShowDashboard);
        Add("登出", Close);

        return side;

        void Add(string t, Action a)
        {
            var b = Ui.Button(t);
            b.Width = 160;
            b.BackColor = Color.FromArgb(51, 65, 85);
            b.Click += (_, _) => a();
            side.Controls.Add(b);
        }
    }

    private void ShowDashboard()
    {
        var users = Convert.ToInt32(DatabaseHelper.ExecuteScalar("SELECT COUNT(*) FROM Users"));
        var students = Convert.ToInt32(DatabaseHelper.ExecuteScalar("SELECT COUNT(*) FROM Users WHERE Role='Student'"));
        var parents = Convert.ToInt32(DatabaseHelper.ExecuteScalar("SELECT COUNT(*) FROM Users WHERE Role='Parent'"));
        var families = Convert.ToInt32(DatabaseHelper.ExecuteScalar("SELECT COUNT(*) FROM Families"));

        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16) };

        foreach (var card in new[] { $"使用者總數\n{users}", $"學生數\n{students}", $"家長數\n{parents}", $"家庭數\n{families}" })
        {
            panel.Controls.Add(Card(card));
        }

        Replace(panel);
    }

    private void ShowUsers()
    {
        var grid = Ui.Grid();
        grid.DataSource = AdminService.Users();

        var active = Ui.Button("啟用/停用");
        var reset = Ui.Button("重設密碼 1234");

        active.Click += (_, _) =>
        {
            if (grid.CurrentRow == null) return;

            var id = Convert.ToInt32(grid.CurrentRow.Cells["編號"].Value);

            if (id == _admin.UserId)
            {
                MessageBox.Show("管理者不能停用自己。");
                return;
            }

            AdminService.SetActive(id, Convert.ToInt32(grid.CurrentRow.Cells["啟用"].Value) == 0);
            grid.DataSource = AdminService.Users();
        };

        reset.Click += (_, _) =>
        {
            if (grid.CurrentRow == null) return;

            AdminService.ResetPassword(Convert.ToInt32(grid.CurrentRow.Cells["編號"].Value));
            MessageBox.Show("密碼已重設為 1234。");
        };

        var page = new Panel { Dock = DockStyle.Fill };
        page.Controls.Add(grid);
        page.Controls.Add(Ui.Row(active, reset));

        Replace(page);
    }

    private void ShowAnnouncements()
    {
        var title = new TextBox { Width = 260 };
        var content = new TextBox { Width = 420 };
        var add = Ui.Button("新增公告");
        var grid = Ui.Grid();

        void Load() => grid.DataSource = DatabaseHelper.ExecuteQuery(
            "SELECT AnnouncementId AS 編號, Title AS 標題, Content AS 內容, IsActive AS 啟用, CreatedAt AS 建立時間 FROM Announcements ORDER BY AnnouncementId DESC");

        add.Click += (_, _) =>
        {
            if (title.Text.Trim() == "") return;

            DatabaseHelper.ExecuteNonQuery(
                "INSERT INTO Announcements(AdminUserId,Title,Content,CreatedAt,IsActive) VALUES(@u,@t,@c,@n,1)",
                DatabaseHelper.P(
                    "@u", _admin.UserId,
                    "@t", title.Text,
                    "@c", content.Text,
                    "@n", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));

            Load();
        };

        var top = Ui.Row(Ui.Label("標題"), title, Ui.Label("內容"), content, add);
        var page = new Panel { Dock = DockStyle.Fill };

        page.Controls.Add(grid);
        page.Controls.Add(top);

        Load();
        Replace(page);
    }

    private void Backup()
    {
        using var save = new SaveFileDialog
        {
            Filter = "SQLite DB|*.db",
            FileName = $"campus_life_plus_backup_{DateTime.Now:yyyyMMdd}.db"
        };

        if (save.ShowDialog(this) == DialogResult.OK)
        {
            File.Copy(DatabaseHelper.DatabasePath, save.FileName, true);
            MessageBox.Show("備份完成。");
        }
    }

    private void ShowTable(string _) => ShowGrid(DatabaseHelper.ExecuteQuery(
        "SELECT FamilyId AS 家庭編號, FamilyName AS 家庭名稱, CreatedAt AS 建立時間 FROM Families"));

    private void ShowGrid(object data)
    {
        var grid = Ui.Grid();
        grid.DataSource = data;
        Replace(grid);
    }

    private void Replace(Control c)
    {
        _main.Controls.Clear();
        c.Dock = DockStyle.Fill;
        _main.Controls.Add(c);
    }

    private static Control Card(string text) => new Label
    {
        Text = text,
        Width = 180,
        Height = 100,
        TextAlign = ContentAlignment.MiddleCenter,
        BackColor = Color.FromArgb(239, 246, 255),
        Font = new Font("Microsoft JhengHei UI", 13, FontStyle.Bold),
        Margin = new Padding(10)
    };
}
