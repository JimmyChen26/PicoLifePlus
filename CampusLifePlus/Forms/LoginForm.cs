using CampusLifePlus.Services;
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace CampusLifePlus.Forms;

public sealed class LoginForm : Form
{
    private readonly TextBox _username = new()
    {
        Font = new Font("Microsoft JhengHei UI", 12),
        BorderStyle = BorderStyle.FixedSingle
    };

    private readonly TextBox _password = new()
    {
        Font = new Font("Microsoft JhengHei UI", 12),
        BorderStyle = BorderStyle.FixedSingle,
        UseSystemPasswordChar = true
    };

    private readonly ComboBox _role = new()
    {
        Font = new Font("Microsoft JhengHei UI", 12),
        DropDownStyle = ComboBoxStyle.DropDownList
    };

    private readonly Label _error = new()
    {
        ForeColor = Color.Firebrick,
        AutoSize = false,
        Height = 34,
        Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold),
        TextAlign = ContentAlignment.MiddleLeft,
        BackColor = Color.Transparent
    };

    public LoginForm()
    {
        Text = "PicoLife+ | 登入入口";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1120, 720);
        Size = new Size(1220, 760);
        BackColor = Color.FromArgb(240, 246, 255);
        Font = new Font("Microsoft JhengHei UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;

        var icon = LoadAppIcon();
        if (icon != null)
        {
            Icon = icon;
        }

        _role.Items.AddRange(new object[] { "Student", "Parent", "Admin" });
        _role.SelectedIndex = 0;

        BuildUi();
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

    private void BuildUi()
    {
        Controls.Clear();

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.FromArgb(240, 246, 255),
            Margin = new Padding(0),
            Padding = new Padding(0)
        };

        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 410));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        root.Controls.Add(BuildLeftPanel(), 0, 0);
        root.Controls.Add(BuildRightPanel(), 1, 0);

        Controls.Add(root);
    }

    private Control BuildLeftPanel()
    {
        var left = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(24, 39, 68),
            Padding = new Padding(46, 52, 38, 40)
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 7,
            BackColor = Color.Transparent
        };

        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 126));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 128));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 136));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 108));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

        var brandBox = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent
        };

        var logo = new Label
        {
            Text = "PicoLife+",
            AutoSize = false,
            Location = new Point(0, 0),
            Size = new Size(340, 78),
            Font = new Font("Segoe UI", 25, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.TopLeft,
            Padding = new Padding(0, 8, 0, 0)
        };

        var slogan = new Label
        {
            Text = "小日通",
            AutoSize = false,
            Location = new Point(0, 72),
            Size = new Size(350, 42),
            Font = new Font("Microsoft JhengHei UI", 14, FontStyle.Bold),
            ForeColor = Color.FromArgb(191, 219, 254),
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft
        };

        brandBox.Controls.Add(logo);
        brandBox.Controls.Add(slogan);

        var intro = new Label
        {
            Text =
                "把記帳、待辦、課表\n" +
                "和家庭互動整合在一起。\n" +
                "讓日常安排更清楚。",
            Dock = DockStyle.Fill,
            AutoSize = false,
            Font = new Font("Microsoft JhengHei UI", 14.2f, FontStyle.Regular),
            ForeColor = Color.White,
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var dividerHost = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 20, 0, 20)
        };

        var divider = new Panel
        {
            Dock = DockStyle.Top,
            Height = 2,
            BackColor = Color.FromArgb(71, 85, 105)
        };

        dividerHost.Controls.Add(divider);

        var flowBox = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent
        };

        var flowTitle = new Label
        {
            Text = "使用流程",
            Dock = DockStyle.Top,
            AutoSize = false,
            Height = 38,
            Font = new Font("Microsoft JhengHei UI", 14, FontStyle.Bold),
            ForeColor = Color.FromArgb(219, 234, 254),
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var flow = new Label
        {
            Text =
                "1. 選擇角色並登入\n" +
                "2. 選擇本次使用模式\n" +
                "3. 進入主畫面管理資料",
            Dock = DockStyle.Fill,
            AutoSize = false,
            Font = new Font("Microsoft JhengHei UI", 12.5f, FontStyle.Regular),
            ForeColor = Color.White,
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.TopLeft
        };

        flowBox.Controls.Add(flow);
        flowBox.Controls.Add(flowTitle);

        var accountBox = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent
        };

        var accountTitle = new Label
        {
            Text = "預設體驗帳號",
            Dock = DockStyle.Top,
            AutoSize = false,
            Height = 36,
            Font = new Font("Microsoft JhengHei UI", 14, FontStyle.Bold),
            ForeColor = Color.FromArgb(219, 234, 254),
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var account = new Label
        {
            Text =
                "學生    student / 1234\n" +
                "家長    parent  / 1234",
            Dock = DockStyle.Fill,
            AutoSize = false,
            Font = new Font("Microsoft JhengHei UI", 12.5f, FontStyle.Regular),
            ForeColor = Color.White,
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.TopLeft
        };

        accountBox.Controls.Add(account);
        accountBox.Controls.Add(accountTitle);

        var adminTip = new Label
        {
            Text = "管理者帳號請見 Demo 說明",
            Dock = DockStyle.Fill,
            AutoSize = false,
            Font = new Font("Microsoft JhengHei UI", 9.2f, FontStyle.Regular),
            ForeColor = Color.FromArgb(191, 219, 254),
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.BottomLeft
        };

        layout.Controls.Add(brandBox, 0, 0);
        layout.Controls.Add(intro, 0, 1);
        layout.Controls.Add(dividerHost, 0, 2);
        layout.Controls.Add(flowBox, 0, 3);
        layout.Controls.Add(new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent }, 0, 4);
        layout.Controls.Add(accountBox, 0, 5);
        layout.Controls.Add(adminTip, 0, 6);

        left.Controls.Add(layout);

        return left;
    }

    private Control BuildRightPanel()
    {
        var host = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(240, 246, 255)
        };

        var shadow = new Panel
        {
            Size = new Size(590, 638),
            BackColor = Color.FromArgb(219, 230, 245)
        };

        var card = new Panel
        {
            Size = new Size(578, 626),
            Location = new Point(0, 0),
            BackColor = Color.White
        };

        void CenterCard()
        {
            shadow.Location = new Point(
                Math.Max(36, (host.ClientSize.Width - shadow.Width) / 2),
                Math.Max(36, (host.ClientSize.Height - shadow.Height) / 2)
            );
        }

        host.Resize += (_, _) => CenterCard();

        var badge = new Label
        {
            Text = "PicoLife+ Login",
            AutoSize = false,
            Location = new Point(64, 48),
            Size = new Size(210, 28),
            Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
            ForeColor = Color.FromArgb(37, 99, 235),
            BackColor = Color.FromArgb(219, 234, 254),
            TextAlign = ContentAlignment.MiddleCenter
        };

        var title = new Label
        {
            Text = "歡迎回來",
            AutoSize = false,
            Location = new Point(64, 92),
            Size = new Size(440, 62),
            Font = new Font("Microsoft JhengHei UI", 27, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42),
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var hint = new Label
        {
            Text = "輸入帳號、密碼並選擇角色後，即可進入模式選擇頁。",
            AutoSize = false,
            Location = new Point(68, 158),
            Size = new Size(450, 42),
            Font = new Font("Microsoft JhengHei UI", 10.3f, FontStyle.Regular),
            ForeColor = Color.FromArgb(100, 116, 139),
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var usernameTitle = FieldTitle("帳號", 68, 222);
        _username.Location = new Point(68, 256);
        _username.Width = 440;

        var passwordTitle = FieldTitle("密碼", 68, 316);
        _password.Location = new Point(68, 350);
        _password.Width = 440;

        var show = new CheckBox
        {
            Text = "顯示密碼",
            AutoSize = false,
            Size = new Size(160, 30),
            Location = new Point(68, 398),
            Font = new Font("Microsoft JhengHei UI", 10.2f, FontStyle.Regular),
            ForeColor = Color.FromArgb(51, 65, 85),
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft
        };

        show.CheckedChanged += (_, _) =>
        {
            _password.UseSystemPasswordChar = !show.Checked;
        };

        var roleTitle = FieldTitle("角色", 68, 438);
        _role.Location = new Point(68, 472);
        _role.Width = 440;

        var login = Ui.Button("登入");
        login.Size = new Size(184, 48);
        login.Location = new Point(68, 560);
        login.Font = new Font("Microsoft JhengHei UI", 12, FontStyle.Bold);
        login.BackColor = Color.FromArgb(37, 99, 235);
        login.ForeColor = Color.White;
        login.Click += Login;

        var register = Ui.SecondaryButton("註冊新帳號");
        register.Size = new Size(184, 48);
        register.Location = new Point(324, 560);
        register.Font = new Font("Microsoft JhengHei UI", 12, FontStyle.Bold);
        register.Click += (_, _) =>
        {
            using var form = new RegisterForm();
            form.ShowDialog(this);
        };

        // 錯誤提示放在按鈕上方，避免被卡片底部裁切。
        _error.Location = new Point(68, 512);
        _error.Size = new Size(440, 38);

        card.Controls.Add(badge);
        card.Controls.Add(title);
        card.Controls.Add(hint);

        card.Controls.Add(usernameTitle);
        card.Controls.Add(_username);

        card.Controls.Add(passwordTitle);
        card.Controls.Add(_password);
        card.Controls.Add(show);

        card.Controls.Add(roleTitle);
        card.Controls.Add(_role);

        card.Controls.Add(login);
        card.Controls.Add(register);
        card.Controls.Add(_error);

        shadow.Controls.Add(card);
        host.Controls.Add(shadow);

        Shown += (_, _) => CenterCard();

        AcceptButton = login;

        return host;
    }

    private static Label FieldTitle(string text, int x, int y)
    {
        return new Label
        {
            Text = text,
            AutoSize = false,
            Location = new Point(x, y),
            Size = new Size(120, 28),
            Font = new Font("Microsoft JhengHei UI", 11.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42),
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft
        };
    }

    private void Login(object? sender, EventArgs e)
    {
        _error.Text = "";

        if (string.IsNullOrWhiteSpace(_username.Text) || string.IsNullOrWhiteSpace(_password.Text))
        {
            _error.Text = "帳號與密碼不可空白。";
            return;
        }

        var user = AuthService.Login(_username.Text.Trim(), _password.Text, _role.Text, out var error);

        if (user == null)
        {
            _error.Text = string.IsNullOrWhiteSpace(error) ? "登入失敗，請確認帳號、密碼與角色。" : error;
            return;
        }

        Hide();

        try
        {
            using (var mode = new ModeSelectForm(user))
            {
                mode.ShowDialog(this);
            }
        }
        finally
        {
            // 登出或主畫面關閉後，回到最初的登入畫面，而不是結束整個程式。
            _password.Clear();
            _error.Text = "";
            if (!IsDisposed)
            {
                Show();
                WindowState = FormWindowState.Normal;
                Activate();
                _password.Focus();
            }
        }
    }
}

internal static class Ui
{
    public static Button Button(string text) => new()
    {
        Text = text,
        Width = 116,
        Height = 38,
        BackColor = Color.FromArgb(66, 133, 244),
        ForeColor = Color.White,
        FlatStyle = FlatStyle.Flat,
        Margin = new Padding(6),
        UseVisualStyleBackColor = false,
        Cursor = Cursors.Hand
    };

    public static Button SecondaryButton(string text) => new()
    {
        Text = text,
        Width = 116,
        Height = 38,
        BackColor = Color.FromArgb(232, 240, 254),
        ForeColor = Color.FromArgb(15, 23, 42),
        FlatStyle = FlatStyle.Flat,
        Margin = new Padding(6),
        UseVisualStyleBackColor = false,
        Cursor = Cursors.Hand
    };

    public static Label Label(string text, float size = 10, bool bold = false) => new()
    {
        Text = text,
        AutoSize = true,
        Font = new Font("Microsoft JhengHei UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
        Margin = new Padding(4, 8, 4, 4),
        ForeColor = Color.FromArgb(15, 23, 42),
        BackColor = Color.Transparent
    };

    public static Label Help(string text) => new()
    {
        Text = text,
        AutoSize = false,
        Height = 62,
        Dock = DockStyle.Top,
        Padding = new Padding(14, 9, 14, 9),
        BackColor = Color.FromArgb(232, 240, 254),
        ForeColor = Color.FromArgb(25, 103, 210),
        Font = new Font("Microsoft JhengHei UI", 10)
    };

    public static TextBox Field(string? placeholder = null) => new()
    {
        Font = new Font("Microsoft JhengHei UI", 11),
        BorderStyle = BorderStyle.FixedSingle,
        Width = 220,
        PlaceholderText = placeholder ?? string.Empty
    };

    public static Control Field(string label, Control input)
    {
        var p = new TableLayoutPanel
        {
            AutoSize = true,
            ColumnCount = 1,
            Margin = new Padding(0, 12, 0, 0),
            BackColor = Color.Transparent
        };

        p.Controls.Add(Label(label, 10, true));
        p.Controls.Add(input);

        return p;
    }

    public static FlowLayoutPanel Row(params Control[] controls)
    {
        var p = new FlowLayoutPanel
        {
            AutoSize = true,
            Margin = new Padding(0, 12, 0, 0),
            BackColor = Color.Transparent
        };

        p.Controls.AddRange(controls);
        return p;
    }

    public static DataGridView Grid() => new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        AllowUserToAddRows = false,
        BackgroundColor = Color.White,
        RowHeadersVisible = false
    };

    public static TableLayoutPanel Grid(int columns, params Control[] controls)
    {
        var safeColumns = Math.Max(1, columns);

        var grid = new TableLayoutPanel
        {
            AutoSize = true,
            ColumnCount = safeColumns,
            RowCount = (int)Math.Ceiling(controls.Length / (double)safeColumns),
            Margin = new Padding(0),
            Padding = new Padding(0),
            BackColor = Color.Transparent
        };

        for (int i = 0; i < safeColumns; i++)
        {
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / safeColumns));
        }

        int index = 0;
        for (int r = 0; r < grid.RowCount; r++)
        {
            grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            for (int c = 0; c < safeColumns && index < controls.Length; c++, index++)
            {
                grid.Controls.Add(controls[index], c, r);
            }
        }

        return grid;
    }

    public static GroupBox Group(string title, Control content)
    {
        var g = new GroupBox
        {
            Text = title,
            Dock = DockStyle.Top,
            Height = 180,
            Padding = new Padding(10),
            Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold)
        };

        content.Dock = DockStyle.Fill;
        g.Controls.Add(content);
        return g;
    }
}