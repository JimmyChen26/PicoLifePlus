using System.Data;
using System.IO;
using CampusLifePlus.Controls;
using CampusLifePlus.Models;
using CampusLifePlus.Services;

namespace CampusLifePlus.Forms;

public sealed class MainShellForm : Form
{
    private readonly AppSession _session;

    private readonly Panel _main = new()
    {
        Dock = DockStyle.Fill,
        BackColor = Color.White
    };

    private readonly FlowLayoutPanel _side = new()
    {
        Dock = DockStyle.Left,
        Width = 220,
        BackColor = Color.FromArgb(30, 41, 59),
        Padding = new Padding(12, 88, 12, 10),
        FlowDirection = FlowDirection.TopDown,
        WrapContents = false,
        AutoScroll = true
    };

    private readonly ComboBox _mode = new()
    {
        Width = 176,
        DropDownStyle = ComboBoxStyle.DropDownList
    };

    private readonly ComboBox _scope = new()
    {
        Width = 150,
        DropDownStyle = ComboBoxStyle.DropDownList
    };

    private bool _isRefreshingHeader;

    public MainShellForm(AppSession session)
    {
        _session = session;

        Text = $"PicoLife+ - {ModeText(session.CurrentMode)}";
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1180, 760);
        Font = new Font("Microsoft JhengHei UI", 10);
        BackColor = Color.White;
        AutoScaleMode = AutoScaleMode.Dpi;

        var icon = LoadAppIcon();
        if (icon != null)
        {
            Icon = icon;
        }

        Controls.Add(_main);
        Controls.Add(_side);
        Controls.Add(Header());

        BuildSidebar();
        ShowControl("Dashboard", new DashboardControl(_session));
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

    private static Image? LoadLogoImage()
    {
        var possiblePaths = new[]
        {
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "picolife_logo_full.png"),
            Path.Combine(Application.StartupPath, "Assets", "picolife_logo_full.png")
        };

        foreach (var path in possiblePaths)
        {
            if (!File.Exists(path)) continue;

            try
            {
                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var image = Image.FromStream(stream);
                return new Bitmap(image);
            }
            catch
            {
                // 圖片讀取失敗時改用文字 Logo，不讓整個主畫面壞掉。
            }
        }

        return null;
    }

    private static Control BuildHeaderLogo()
    {
        var logoImage = LoadLogoImage();

        if (logoImage != null)
        {
            return new PictureBox
            {
                Image = logoImage,
                Width = 160,
                Height = 42,
                SizeMode = PictureBoxSizeMode.Zoom,
                Margin = new Padding(0, 0, 18, 0),
                BackColor = Color.Transparent
            };
        }

        var fallback = Ui.Label("PicoLife+", 18, true);
        fallback.Width = 130;
        fallback.Height = 42;
        fallback.Margin = new Padding(0, 0, 18, 0);
        fallback.ForeColor = Color.FromArgb(30, 64, 175);
        fallback.TextAlign = ContentAlignment.MiddleLeft;
        return fallback;
    }

    private Control Header()
    {
        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 72,
            BackColor = Color.FromArgb(248, 250, 252),
            Padding = new Padding(18, 12, 18, 8)
        };

        var title = BuildHeaderLogo();

        var logout = Ui.Button("登出");
        logout.Width = 82;
        logout.Height = 34;
        logout.BackColor = Color.FromArgb(220, 38, 38);
        logout.Click += (_, _) => Close();

        _mode.SelectedIndexChanged += (_, _) =>
        {
            if (_isRefreshingHeader) return;
            if (_mode.SelectedItem is not ModeOption option) return;
            SwitchMode(option.Mode);
        };

        _scope.SelectedIndexChanged += (_, _) =>
        {
            if (_isRefreshingHeader) return;
            _session.DataScope = _scope.Text;
            ShowControl("Dashboard", new DashboardControl(_session));
        };

        RefreshHeaderCombos();

        var row = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoScroll = false,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 4, 0, 0)
        };

        row.Controls.Add(title);
        row.Controls.Add(Ui.Label($"使用者：{_session.CurrentUser.Username}"));
        row.Controls.Add(Ui.Label($"角色：{_session.CurrentUser.Role}"));
        row.Controls.Add(Ui.Label("模式"));
        row.Controls.Add(_mode);
        row.Controls.Add(Ui.Label("資料範圍"));
        row.Controls.Add(_scope);
        row.Controls.Add(logout);

        header.Controls.Add(row);
        return header;
    }

    private void RefreshHeaderCombos()
    {
        _isRefreshingHeader = true;

        try
        {
            _mode.Items.Clear();

            foreach (var option in ModeOptions())
            {
                _mode.Items.Add(option);
            }

            SelectCurrentModeInCombo();

            _scope.Items.Clear();

            foreach (var item in ScopeItems())
            {
                _scope.Items.Add(item);
            }

            _scope.SelectedItem = _session.DataScope;

            if (_scope.SelectedIndex < 0 && _scope.Items.Count > 0)
            {
                _scope.SelectedIndex = 0;
            }

            _scope.Enabled = _scope.Items.Count > 1;
            _session.DataScope = _scope.SelectedItem?.ToString() ?? _session.DataScope;
        }
        finally
        {
            _isRefreshingHeader = false;
        }
    }

    private void SelectCurrentModeInCombo()
    {
        for (var i = 0; i < _mode.Items.Count; i++)
        {
            if (_mode.Items[i] is ModeOption option && option.Mode == _session.CurrentMode)
            {
                _mode.SelectedIndex = i;
                return;
            }
        }

        if (_mode.Items.Count > 0)
        {
            _mode.SelectedIndex = 0;
        }
    }

    private IEnumerable<ModeOption> ModeOptions()
    {
        if (_session.CurrentUser.Role == "Student")
        {
            yield return new ModeOption("學生個人模式", "StudentPersonalMode");

            if (FamilyService.GetFamilyId(_session.CurrentUser.UserId) != null)
            {
                yield return new ModeOption("家庭模式", "FamilyIntegratedMode");
            }

            if (PartnerService.HasActivePartner(_session.CurrentUser.UserId))
            {
                yield return new ModeOption("伴侶模式", "PartnerMode");
            }

            yield break;
        }

        if (_session.CurrentUser.Role == "Parent")
        {
            yield return new ModeOption("家長個人模式", "ParentPersonalMode");

            if (FamilyService.GetLinkedStudents(_session.CurrentUser.UserId).Rows.Count > 0)
            {
                yield return new ModeOption("查看學生模式", "ParentViewStudentMode");
            }

            if (FamilyService.GetFamilyId(_session.CurrentUser.UserId) != null)
            {
                yield return new ModeOption("家庭模式", "FamilyIntegratedMode");
            }

            if (PartnerService.HasActivePartner(_session.CurrentUser.UserId))
            {
                yield return new ModeOption("伴侶模式", "PartnerMode");
            }

            yield break;
        }

        yield return new ModeOption(ModeText(_session.CurrentMode), _session.CurrentMode);
    }

    private void SwitchMode(string nextMode)
    {
        if (nextMode == _session.CurrentMode)
        {
            return;
        }

        var oldMode = _session.CurrentMode;
        var oldTargetUserId = _session.SelectedTargetUserId;
        var oldFamilyId = _session.SelectedFamilyId;
        var oldScope = _session.DataScope;

        try
        {
            if (nextMode == "ParentViewStudentMode")
            {
                if (!SelectStudentForParent())
                {
                    RestoreHeaderSelection();
                    return;
                }
            }
            else
            {
                _session.SelectedTargetUserId = _session.CurrentUser.UserId;
            }

            _session.CurrentMode = nextMode;
            _session.SelectedFamilyId = nextMode == "PartnerMode"
                ? PartnerService.GetPartnerSpaceId(_session.CurrentUser.UserId)
                : FamilyService.GetFamilyId(_session.CurrentUser.UserId);
            _session.DataScope = DefaultScope(nextMode);

            Text = $"PicoLife+ - {ModeText(_session.CurrentMode)}";
            RefreshHeaderCombos();
            BuildSidebar();
            ShowControl("Dashboard", new DashboardControl(_session));
        }
        catch (Exception ex)
        {
            _session.CurrentMode = oldMode;
            _session.SelectedTargetUserId = oldTargetUserId;
            _session.SelectedFamilyId = oldFamilyId;
            _session.DataScope = oldScope;
            RefreshHeaderCombos();

            MessageBox.Show($"切換模式失敗：{ex.Message}", "模式切換", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void RestoreHeaderSelection()
    {
        _isRefreshingHeader = true;
        try
        {
            SelectCurrentModeInCombo();
        }
        finally
        {
            _isRefreshingHeader = false;
        }
    }

    private bool SelectStudentForParent()
    {
        var students = FamilyService.GetLinkedStudents(_session.CurrentUser.UserId);

        if (students.Rows.Count == 0)
        {
            MessageBox.Show("目前沒有已綁定學生，無法切換到查看學生模式。", "尚未綁定學生", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return false;
        }

        if (students.Rows.Count == 1)
        {
            _session.SelectedTargetUserId = Convert.ToInt32(students.Rows[0]["UserId"]);
            return true;
        }

        using var dialog = new SelectStudentDialog(students);

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return false;
        }

        _session.SelectedTargetUserId = dialog.SelectedStudentId;
        return true;
    }

    private IEnumerable<string> ScopeItems()
    {
        switch (_session.CurrentMode)
        {
            case "StudentPersonalMode":
            case "ParentPersonalMode":
                yield return "只看自己";
                yield break;

            case "ParentViewStudentMode":
                yield return "只看學生";
                yield break;

            case "FamilyIntegratedMode":
                yield return "家庭整合";
                yield break;

            case "PartnerMode":
                yield return "伴侶共享";
                yield break;

            default:
                yield return "全部可見資料";
                yield break;
        }
    }

    private static string DefaultScope(string mode)
    {
        return mode switch
        {
            "ParentViewStudentMode" => "只看學生",
            "FamilyIntegratedMode" => "家庭整合",
            "PartnerMode" => "伴侶共享",
            _ => "只看自己"
        };
    }

    private void BuildSidebar()
    {
        _side.SuspendLayout();
        _side.Controls.Clear();

        switch (_session.CurrentMode)
        {
            case "ParentPersonalMode":
                BuildParentPersonalSidebar();
                break;

            case "ParentViewStudentMode":
                BuildParentViewStudentSidebar();
                break;

            case "FamilyIntegratedMode":
                BuildFamilySidebar();
                break;

            case "PartnerMode":
                BuildPartnerSidebar();
                break;

            case "StudentPersonalMode":
            default:
                BuildStudentPersonalSidebar();
                break;
        }

        _side.ResumeLayout(true);
    }

    private void BuildStudentPersonalSidebar()
    {
        Add("Dashboard", "學生總覽、統計與提醒", () => new DashboardControl(_session));
        Add("個人/家庭行事曆", "自己的行程與家庭共同行程", () => new CalendarControl(_session));
        Add("我的記帳", "個人收入、支出、查詢與 CRUD", () => new ExpenseControl(_session));
        Add("我的預算", "個人預算使用率與月報表", () => new BudgetAnalysisControl(_session));
        Add("我的待辦", "個人任務、作業、完成狀態", () => new TodoControl(_session));
        Add("課表管理", "學生課程與上課時間", () => new CourseControl(_session));
        Add("甘特圖", "個人任務時間範圍視覺化", () => new GanttChartControl(_session));
        Add("成就中心", "成就解鎖與進度", () => new AchievementControl(_session));
        Add("獎勵紀錄", "加分原因與紀錄", () => new RewardLogControl(_session));
        Add("設定", "目前模式與資料庫資訊", () => new SettingsControl(_session));
    }

    private void BuildParentPersonalSidebar()
    {
        Add("Dashboard", "家長個人總覽、統計與提醒", () => new DashboardControl(_session));
        Add("我的/家庭行事曆", "家長自己的行程與家庭共同行程", () => new CalendarControl(_session));
        Add("我的記帳", "家長個人收入、支出、查詢與 CRUD", () => new ExpenseControl(_session));
        Add("我的預算", "家長個人預算使用率與月報表", () => new BudgetAnalysisControl(_session));
        Add("我的待辦", "家長個人任務、完成狀態", () => new TodoControl(_session));
        Add("我的甘特圖", "家長個人任務時間範圍視覺化", () => new GanttChartControl(_session));
        Add("我的成就", "家長個人成就解鎖與進度", () => new AchievementControl(_session));
        Add("我的獎勵", "家長個人獎勵紀錄", () => new RewardLogControl(_session));
        Add("設定", "目前模式與資料庫資訊", () => new SettingsControl(_session));
    }

    private void BuildParentViewStudentSidebar()
    {
        Add("Dashboard", "學生總覽、統計與提醒", () => new DashboardControl(_session));
        Add("學生行事曆", "查看學生行程與家庭共同行程", () => new CalendarControl(_session));
        Add("學生記帳", "查看學生收入、支出與查詢", () => new ExpenseControl(_session));
        Add("學生預算", "查看學生預算使用率與月報表", () => new BudgetAnalysisControl(_session));
        Add("學生待辦", "查看學生任務、作業、完成狀態", () => new TodoControl(_session));
        Add("學生課表", "查看學生課程與上課時間", () => new CourseControl(_session));
        Add("學生甘特圖", "查看學生任務時間範圍", () => new GanttChartControl(_session));
        Add("學生成就", "查看學生成就解鎖與進度", () => new AchievementControl(_session));
        Add("學生獎勵", "查看或鼓勵學生的獎勵紀錄", () => new RewardLogControl(_session));
        Add("家庭訊息", "家長留言與家庭提醒", () => new FamilyMessageControl(_session));
        Add("設定", "目前模式與資料庫資訊", () => new SettingsControl(_session));
    }

    private void BuildFamilySidebar()
    {
        Add("Dashboard", "家庭共同總覽、統計與提醒", () => new DashboardControl(_session));
        Add("家庭行事曆", "家族聚餐、家庭旅遊與共同事件", () => new CalendarControl(_session));
        Add("家庭記帳", "家庭收入、支出、查詢與 CRUD", () => new ExpenseControl(_session));
        Add("家庭預算", "家庭預算使用率與月報表", () => new BudgetAnalysisControl(_session));
        Add("家庭待辦", "家庭任務、完成狀態", () => new TodoControl(_session));
        Add("家庭甘特圖", "家庭任務時間範圍視覺化", () => new GanttChartControl(_session));
        Add("家庭訊息", "家庭留言與共同提醒", () => new FamilyMessageControl(_session));
        Add("設定", "目前模式與資料庫資訊", () => new SettingsControl(_session));
    }

    private void BuildPartnerSidebar()
    {
        Add("Dashboard", "伴侶共同總覽、統計與提醒", () => new DashboardControl(_session));
        Add("情侶行事曆", "約會、紀念日與共同事件", () => new CalendarControl(_session));
        Add("情侶記帳", "伴侶共同收入、支出、查詢與 CRUD", () => new ExpenseControl(_session));
        Add("情侶預算", "伴侶共同預算使用率與月報表", () => new BudgetAnalysisControl(_session));
        Add("情侶待辦", "伴侶共同任務、完成狀態", () => new TodoControl(_session));
        Add("情侶甘特圖", "伴侶共同任務時間範圍視覺化", () => new GanttChartControl(_session));
        Add("情侶佈告欄", "兩人的便利貼與提醒", () => new FamilyMessageControl(_session));
        Add("設定", "目前模式與資料庫資訊", () => new SettingsControl(_session));
    }

    private void Add(string text, string tip, Func<UserControl> factory)
    {
        var b = Ui.Button(text);
        b.Width = 188;
        b.Height = 42;
        b.Margin = new Padding(0, 0, 0, 8);
        b.BackColor = Color.FromArgb(51, 65, 85);
        b.TextAlign = ContentAlignment.MiddleLeft;
        b.FlatAppearance.BorderSize = 0;
        b.Tag = tip;
        b.Click += (_, _) => ShowControl(text, factory());
        _side.Controls.Add(b);
    }

    private void ShowControl(string title, UserControl control)
    {
        if (_scope.SelectedItem != null)
        {
            _session.DataScope = _scope.SelectedItem.ToString() ?? _session.DataScope;
        }

        Text = $"PicoLife+ - {ModeText(_session.CurrentMode)} - {title}";
        _main.Controls.Clear();
        control.Dock = DockStyle.Fill;
        _main.Controls.Add(control);
    }

    private static string ModeText(string mode) => mode switch
    {
        "StudentPersonalMode" => "學生個人模式",
        "ParentPersonalMode" => "家長個人模式",
        "ParentViewStudentMode" => "查看學生模式",
        "FamilyIntegratedMode" => "家庭模式",
        "PartnerMode" => "伴侶模式",
        _ => mode
    };

    private sealed class ModeOption
    {
        public string Text { get; }
        public string Mode { get; }

        public ModeOption(string text, string mode)
        {
            Text = text;
            Mode = mode;
        }

        public override string ToString() => Text;
    }

    private sealed class SelectStudentDialog : Form
    {
        private readonly ComboBox _students = new()
        {
            Width = 320,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Microsoft JhengHei UI", 11)
        };

        public int SelectedStudentId => _students.SelectedItem is StudentOption item ? item.UserId : 0;

        public SelectStudentDialog(DataTable students)
        {
            Text = "選擇學生";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(460, 220);
            BackColor = Color.FromArgb(248, 250, 252);
            Font = new Font("Microsoft JhengHei UI", 10);

            var icon = MainShellForm.LoadAppIcon();
            if (icon != null)
            {
                Icon = icon;
            }

            var title = new Label
            {
                Text = "請選擇要查看的學生",
                AutoSize = false,
                Location = new Point(42, 28),
                Size = new Size(360, 36),
                Font = new Font("Microsoft JhengHei UI", 16, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                TextAlign = ContentAlignment.MiddleLeft
            };

            var label = new Label
            {
                Text = "已綁定學生",
                AutoSize = false,
                Location = new Point(44, 82),
                Size = new Size(160, 28),
                Font = new Font("Microsoft JhengHei UI", 10.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                TextAlign = ContentAlignment.MiddleLeft
            };

            _students.Location = new Point(44, 116);

            foreach (DataRow row in students.Rows)
            {
                _students.Items.Add(new StudentOption(
                    Convert.ToInt32(row["UserId"]),
                    row["Username"].ToString() ?? "學生"
                ));
            }

            if (_students.Items.Count > 0)
            {
                _students.SelectedIndex = 0;
            }

            var ok = Ui.Button("進入");
            ok.Size = new Size(110, 40);
            ok.Location = new Point(196, 166);
            ok.BackColor = Color.FromArgb(22, 163, 74);
            ok.DialogResult = DialogResult.OK;

            var cancel = Ui.SecondaryButton("取消");
            cancel.Size = new Size(110, 40);
            cancel.Location = new Point(320, 166);
            cancel.DialogResult = DialogResult.Cancel;

            Controls.Add(title);
            Controls.Add(label);
            Controls.Add(_students);
            Controls.Add(ok);
            Controls.Add(cancel);

            AcceptButton = ok;
            CancelButton = cancel;
        }

        private sealed class StudentOption
        {
            public int UserId { get; }
            private string Username { get; }

            public StudentOption(int userId, string username)
            {
                UserId = userId;
                Username = username;
            }

            public override string ToString() => Username;
        }
    }
}
