using CampusLifePlus.Models;
using CampusLifePlus.Services;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace CampusLifePlus.Forms;

public sealed class ModeSelectForm : Form
{
    private readonly User _user;
    private FlowLayoutPanel? _cardsPanel;

    public ModeSelectForm(User user)
    {
        _user = user;

        Text = "PicoLife+ 選擇功能";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(980, 720);
        Size = new Size(1120, 780);
        BackColor = Color.FromArgb(238, 246, 255);
        Font = new Font("Microsoft JhengHei UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;

        var icon = LoadAppIcon();
        if (icon != null)
        {
            Icon = icon;
        }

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
            BackColor = Color.FromArgb(238, 246, 255),
            Padding = new Padding(46, 44, 46, 38),
            ColumnCount = 1,
            RowCount = 4
        };

        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 110));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 112));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        root.Controls.Add(BuildHeader(), 0, 0);
        root.Controls.Add(BuildTipBox(), 0, 1);
        root.Controls.Add(BuildSectionTitle(), 0, 2);

        _cardsPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(0, 8, 20, 8),
            BackColor = Color.Transparent
        };

        foreach (var item in Actions())
        {
            _cardsPanel.Controls.Add(ActionCard(
                item.title,
                item.desc,
                item.action,
                item.color,
                item.icon,
                item.tag
            ));
        }

        root.Controls.Add(_cardsPanel, 0, 3);
        Controls.Add(root);

        Shown += (_, _) => ResizeCards();
        Resize += (_, _) => ResizeCards();
    }

    private Control BuildHeader()
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent
        };

        var avatar = new Label
        {
            Text = _user.Role == "Parent" ? "👪" : _user.Role == "Admin" ? "🛠️" : "🎓",
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI Emoji", 26, FontStyle.Regular),
            BackColor = Color.FromArgb(219, 234, 254),
            ForeColor = Color.FromArgb(37, 99, 235),
            Size = new Size(66, 66),
            Location = new Point(0, 20)
        };

        var title = new Label
        {
            Text = $"歡迎，{_user.Username}",
            AutoSize = false,
            Size = new Size(760, 48),
            Location = new Point(92, 14),
            Font = new Font("Microsoft JhengHei UI", 23, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42),
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var subtitle = new Label
        {
            Text = "選擇本次要使用的功能，開始管理你的 PicoLife+ 小日通。",
            AutoSize = false,
            Size = new Size(820, 34),
            Location = new Point(94, 66),
            Font = new Font("Microsoft JhengHei UI", 10.5f, FontStyle.Regular),
            ForeColor = Color.FromArgb(71, 85, 105),
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft
        };

        panel.Controls.Add(avatar);
        panel.Controls.Add(title);
        panel.Controls.Add(subtitle);

        return panel;
    }

    private Control BuildTipBox()
    {
        var box = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(219, 234, 254),
            Padding = new Padding(24, 14, 24, 14),
            Margin = new Padding(0, 4, 0, 16)
        };

        var title = new Label
        {
            Text = "✨ 功能選擇小提示",
            Dock = DockStyle.Top,
            Height = 38,
            Font = new Font("Microsoft JhengHei UI", 10.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 64, 175),
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var help = new Label
        {
            Text = _user.Role switch
            {
                "Student" => "學生可以管理自己的資料，也可以新增伴侶並使用伴侶模式；若成年後成為家長，可在關係管理中轉換角色。",
                "Parent" => "家長可以管理自己的資料、查看多個孩子，也可以使用家庭模式與伴侶模式，並管理孩子、配偶與伴侶關係。",
                "Admin" => "管理者進入後台，管理使用者、公告、家庭綁定與操作紀錄。",
                _ => "請選擇本次要使用的功能。"
            },
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 10.5f, FontStyle.Regular),
            ForeColor = Color.FromArgb(37, 99, 235),
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.TopLeft
        };

        box.Controls.Add(help);
        box.Controls.Add(title);

        return box;
    }

    private Control BuildSectionTitle()
    {
        return new Label
        {
            Dock = DockStyle.Fill,
            Text = "請選擇本次要進入的功能",
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Microsoft JhengHei UI", 13, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 41, 59),
            BackColor = Color.Transparent,
            Padding = new Padding(6, 0, 0, 0)
        };
    }

    private IEnumerable<(string title, string desc, string action, Color color, string icon, string tag)> Actions()
    {
        if (_user.Role == "Student")
        {
            yield return (
                "學生模式",
                "管理自己的 Dashboard、記帳、預算與待辦\n課表、行事曆與成就也能一起查看",
                "StudentPersonalMode",
                Color.FromArgb(37, 99, 235),
                "🎓",
                "Student"
            );

            if (FamilyService.GetFamilyId(_user.UserId) != null)
            {
                yield return (
                    "家庭模式",
                    "查看家庭共同行事曆、家庭待辦與家庭預算\n例如家庭聚餐、家庭旅遊可由家長或學生新增",
                    "FamilyIntegratedMode",
                    Color.FromArgb(126, 34, 206),
                    "🏠",
                    "Family"
                );
            }

            if (PartnerService.HasActivePartner(_user.UserId))
            {
                yield return (
                    "伴侶模式",
                    "和伴侶共用行事曆、記帳、預算與待辦\n適合約會、旅遊、共同存錢與分工提醒",
                    "PartnerMode",
                    Color.FromArgb(219, 39, 119),
                    "💞",
                    "Couple"
                );
            }

            yield return (
                "關係管理",
                "新增或解除伴侶關係\n成年後也可以把學生帳號轉成家長帳號",
                "ManageRelationships",
                Color.FromArgb(219, 39, 119),
                "🤝",
                "Relation"
            );

            yield break;
        }

        if (_user.Role == "Parent")
        {
            yield return (
                "家長模式",
                "管理家長自己的記帳、預算與待辦\n也能查看個人行事曆與成就紀錄",
                "ParentPersonalMode",
                Color.FromArgb(37, 99, 235),
                "👤",
                "Parent"
            );

            yield return (
                "查看學生",
                "查看已綁定學生的支出、待辦與課表\n也可以查看成就並送出鼓勵留言",
                "ParentViewStudentMode",
                Color.FromArgb(22, 163, 74),
                "🔍",
                "View"
            );

            if (FamilyService.GetFamilyId(_user.UserId) != null)
            {
                yield return (
                    "家庭模式",
                    "管理家庭共同行事曆、家庭待辦與家庭預算\n適合新增家族聚餐、家庭旅遊等共同事件",
                    "FamilyIntegratedMode",
                    Color.FromArgb(126, 34, 206),
                    "🏠",
                    "Family"
                );
            }

            if (PartnerService.HasActivePartner(_user.UserId))
            {
                yield return (
                    "伴侶模式",
                    "和伴侶共用行事曆、記帳、預算與待辦\n家長也可以保留自己的伴侶共同生活空間",
                    "PartnerMode",
                    Color.FromArgb(219, 39, 119),
                    "💞",
                    "Couple"
                );
            }

            yield return (
                "關係管理",
                "管理多個孩子、配偶/共同家長與伴侶\n也可以解除不需要的家庭或伴侶關係",
                "ManageRelationships",
                Color.FromArgb(126, 34, 206),
                "👪",
                "Relation"
            );

            yield break;
        }

        yield return (
            "管理者模式",
            "管理使用者帳號、公告與操作紀錄\n查看系統統計並進行資料備份",
            "AdminMode",
            Color.FromArgb(15, 23, 42),
            "🛠️",
            "Admin"
        );
    }

    private Control ActionCard(string title, string desc, string action, Color color, string icon, string tag)
    {
        var card = new Panel
        {
            Width = 880,
            Height = 178,
            BackColor = Color.White,
            Margin = new Padding(0, 10, 0, 20),
            Padding = new Padding(0)
        };

        var accent = new Panel
        {
            Dock = DockStyle.Left,
            Width = 12,
            BackColor = color
        };

        var iconBox = new Label
        {
            Text = icon,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI Emoji", 27, FontStyle.Regular),
            BackColor = SoftColor(color),
            ForeColor = color,
            Size = new Size(76, 76),
            Location = new Point(34, 52)
        };

        var tagLabel = new Label
        {
            Text = tag,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            ForeColor = color,
            BackColor = SoftColor(color),
            Size = new Size(106, 30),
            Location = new Point(136, 30)
        };

        var titleLabel = new Label
        {
            Text = title,
            AutoSize = false,
            Location = new Point(136, 68),
            Size = new Size(520, 38),
            Font = new Font("Microsoft JhengHei UI", 14, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42),
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var descLabel = new Label
        {
            Text = desc,
            AutoSize = false,
            Location = new Point(136, 112),
            Size = new Size(540, 56),
            Font = new Font("Microsoft JhengHei UI", 9.7f, FontStyle.Regular),
            ForeColor = Color.FromArgb(71, 85, 105),
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.TopLeft
        };

        var open = new Button
        {
            Text = action == "ManageRelationships" ? "管理  →" : "進入  →",
            Width = 130,
            Height = 50,
            Location = new Point(card.Width - 170, 64),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            FlatStyle = FlatStyle.Flat,
            BackColor = color,
            ForeColor = Color.White,
            Font = new Font("Microsoft JhengHei UI", 11.5f, FontStyle.Bold),
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };

        open.FlatAppearance.BorderSize = 0;
        open.Click += (_, _) => OpenAction(action);

        open.MouseEnter += (_, _) =>
        {
            open.BackColor = Darken(color, 18);
        };

        open.MouseLeave += (_, _) =>
        {
            open.BackColor = color;
        };

        card.MouseEnter += (_, _) =>
        {
            card.BackColor = Color.FromArgb(248, 250, 252);
        };

        card.MouseLeave += (_, _) =>
        {
            card.BackColor = Color.White;
        };

        card.Resize += (_, _) =>
        {
            open.Location = new Point(card.Width - 170, 64);
            titleLabel.Width = Math.Max(320, card.Width - 380);
            descLabel.Width = Math.Max(320, card.Width - 420);
        };

        card.Controls.Add(open);
        card.Controls.Add(descLabel);
        card.Controls.Add(titleLabel);
        card.Controls.Add(tagLabel);
        card.Controls.Add(iconBox);
        card.Controls.Add(accent);

        return card;
    }

    private void ResizeCards()
    {
        if (_cardsPanel == null) return;

        foreach (Control control in _cardsPanel.Controls)
        {
            control.Width = Math.Max(780, _cardsPanel.ClientSize.Width - 30);
        }
    }

    private void OpenAction(string action)
    {
        if (action == "AdminMode")
        {
            OpenNextFormAndCloseCurrent(new AdminMainForm(_user));
            return;
        }

        if (action == "ManageRelationships")
        {
            OpenRelationshipManager();
            return;
        }

        var session = new AppSession
        {
            CurrentUser = _user,
            CurrentMode = action,
            SelectedTargetUserId = _user.UserId,
            SelectedFamilyId = action == "PartnerMode"
                ? PartnerService.GetPartnerSpaceId(_user.UserId)
                : FamilyService.GetFamilyId(_user.UserId),
            DataScope = action switch
            {
                "ParentViewStudentMode" => "只看學生",
                "FamilyIntegratedMode" => "家庭整合",
                "PartnerMode" => "伴侶共享",
                _ => "只看自己"
            }
        };

        if (action == "ParentViewStudentMode" && !SelectStudentForParent(session))
        {
            return;
        }

        OpenNextFormAndCloseCurrent(new MainShellForm(session));
    }

    private void OpenNextFormAndCloseCurrent(Form nextForm)
    {
        Hide();

        try
        {
            nextForm.ShowDialog();
        }
        finally
        {
            nextForm.Dispose();
            Close();
        }
    }

    private bool SelectStudentForParent(AppSession session)
    {
        var students = FamilyService.GetLinkedStudents(_user.UserId);

        if (students.Rows.Count == 0)
        {
            var result = MessageBox.Show(
                "目前沒有已綁定學生。\n\n要現在到「關係管理」新增孩子嗎？",
                "尚未綁定學生",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Information
            );

            if (result == DialogResult.Yes)
            {
                OpenRelationshipManager();
            }

            return false;
        }

        if (students.Rows.Count == 1)
        {
            session.SelectedTargetUserId = Convert.ToInt32(students.Rows[0]["UserId"]);
            return true;
        }

        using var dialog = new SelectStudentDialog(students);

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return false;
        }

        session.SelectedTargetUserId = dialog.SelectedStudentId;
        return true;
    }

    private void OpenRelationshipManager()
    {
        using var dialog = new RelationshipManagerDialog(_user);
        dialog.ShowDialog(this);

        // 關係異動後重畫卡片，例如新增伴侶後顯示伴侶模式，新增孩子後顯示家庭模式。
        BuildUi();
    }

    private static Color SoftColor(Color color)
    {
        return Color.FromArgb(
            Math.Min(255, color.R + 175),
            Math.Min(255, color.G + 175),
            Math.Min(255, color.B + 175)
        );
    }

    private static Color Darken(Color color, int amount)
    {
        return Color.FromArgb(
            Math.Max(0, color.R - amount),
            Math.Max(0, color.G - amount),
            Math.Max(0, color.B - amount)
        );
    }

    private sealed class RelationshipManagerDialog : Form
    {
        private readonly User _user;

        private readonly Label _statusLine = new()
        {
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 10.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 64, 175),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        };

        private readonly ComboBox _relation = new()
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Microsoft JhengHei UI", 10.5f),
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 6, 10, 6)
        };

        private readonly TextBox _username = new()
        {
            Font = new Font("Microsoft JhengHei UI", 10.5f),
            Dock = DockStyle.Fill,
            PlaceholderText = "輸入對方帳號，例如 student2",
            Margin = new Padding(0, 6, 10, 6)
        };

        private readonly Label _selectionHint = new()
        {
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 10),
            ForeColor = Color.FromArgb(71, 85, 105),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        };

        private readonly DataGridView _grid = new()
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            RowHeadersVisible = false
        };

        private readonly Label _emptyHint = new()
        {
            Dock = DockStyle.Fill,
            Text = "目前還沒有其他關係。\n請在上方新增孩子、共同家長或伴侶。",
            Font = new Font("Microsoft JhengHei UI", 12),
            ForeColor = Color.FromArgb(100, 116, 139),
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Color.White,
            Visible = false
        };

        private readonly Button _removeButton = FlatButton("解除", Color.FromArgb(254, 226, 226), Color.FromArgb(153, 27, 27));
        private readonly Button _becomeParentButton = FlatButton("轉家長", Color.FromArgb(237, 233, 254), Color.FromArgb(91, 33, 182));

        public RelationshipManagerDialog(User user)
        {
            _user = user;

            Text = "關係管理";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(980, 640);
            MinimumSize = new Size(860, 560);
            BackColor = Color.FromArgb(248, 250, 252);
            Font = new Font("Microsoft JhengHei UI", 10);
            AutoScaleMode = AutoScaleMode.Dpi;

            var icon = ModeSelectForm.LoadAppIcon();
            if (icon != null)
            {
                Icon = icon;
            }

            ResetRelationItems();
            Controls.Add(BuildBody());
            LoadRelations();
        }

        private Control BuildBody()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5,
                Padding = new Padding(22, 18, 22, 20),
                BackColor = Color.FromArgb(248, 250, 252)
            };

            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            root.Controls.Add(BuildHeader(), 0, 0);
            root.Controls.Add(BuildStatusLine(), 0, 1);
            root.Controls.Add(BuildAddRow(), 0, 2);
            root.Controls.Add(BuildToolbar(), 0, 3);
            root.Controls.Add(BuildListArea(), 0, 4);

            return root;
        }

        private Control BuildHeader()
        {
            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent
            };

            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 86));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var title = new Label
            {
                Dock = DockStyle.Fill,
                Text = "🤝 關係管理",
                Font = new Font("Microsoft JhengHei UI", 18, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            };

            var close = FlatButton("關閉", Color.FromArgb(226, 232, 240), Color.FromArgb(15, 23, 42));
            close.Dock = DockStyle.Fill;
            close.Margin = new Padding(6, 5, 0, 5);
            close.Click += (_, _) => Close();

            panel.Controls.Add(title, 0, 0);
            panel.Controls.Add(close, 1, 0);

            return panel;
        }

        private Control BuildStatusLine()
        {
            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(239, 246, 255),
                Padding = new Padding(14, 0, 14, 0),
                Margin = new Padding(0, 0, 0, 8)
            };

            panel.Controls.Add(_statusLine);
            return panel;
        }

        private Control BuildAddRow()
        {
            var card = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 5,
                RowCount = 1,
                BackColor = Color.White,
                Padding = new Padding(14, 4, 14, 4),
                Margin = new Padding(0, 0, 0, 8)
            };

            card.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
            card.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 210));
            card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            card.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 86));
            card.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118));
            card.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            card.Controls.Add(new Label
            {
                Dock = DockStyle.Fill,
                Text = "新增關係",
                Font = new Font("Microsoft JhengHei UI", 12, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            }, 0, 0);

            card.Controls.Add(_relation, 1, 0);
            card.Controls.Add(_username, 2, 0);

            var add = FlatButton("新增", Color.FromArgb(37, 99, 235), Color.White);
            add.Dock = DockStyle.Fill;
            add.Margin = new Padding(0, 6, 10, 6);
            add.Click += (_, _) => AddRelation();
            card.Controls.Add(add, 3, 0);

            card.Controls.Add(new Label
            {
                Dock = DockStyle.Fill,
                Text = _user.Role == "Parent" ? "孩子/共同家長/伴侶" : "伴侶",
                Font = new Font("Microsoft JhengHei UI", 9),
                ForeColor = Color.FromArgb(100, 116, 139),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            }, 4, 0);

            return card;
        }

        private Control BuildToolbar()
        {
            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent,
                Margin = new Padding(0, 0, 0, 8)
            };

            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, _user.Role == "Student" ? 270 : 180));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            _selectionHint.Text = "請在下方清單選取一筆關係。";
            panel.Controls.Add(_selectionHint, 0, 0);

            var tools = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                AutoScroll = false,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 4, 0, 4)
            };

            var refresh = FlatButton("整理", Color.FromArgb(226, 232, 240), Color.FromArgb(15, 23, 42));
            refresh.Size = new Size(76, 30);
            refresh.Click += (_, _) => LoadRelations();

            _removeButton.Size = new Size(76, 30);
            _removeButton.Enabled = false;
            _removeButton.Click += (_, _) => RemoveSelected();

            _becomeParentButton.Size = new Size(86, 30);
            _becomeParentButton.Visible = _user.Role == "Student";
            _becomeParentButton.Click += (_, _) => ConvertToParent();

            tools.Controls.Add(refresh);
            if (_user.Role == "Student") tools.Controls.Add(_becomeParentButton);
            tools.Controls.Add(_removeButton);

            panel.Controls.Add(tools, 1, 0);
            return panel;
        }

        private Control BuildListArea()
        {
            var card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(16, 10, 16, 16)
            };

            var title = new Label
            {
                Text = "目前已建立的關係",
                Dock = DockStyle.Top,
                Height = 34,
                Font = new Font("Microsoft JhengHei UI", 12.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                TextAlign = ContentAlignment.MiddleLeft
            };

            var body = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White
            };

            _grid.SelectionChanged += (_, _) => UpdateSelectionHint();
            _grid.DataBindingComplete += (_, _) => FormatGrid();

            body.Controls.Add(_grid);
            body.Controls.Add(_emptyHint);

            card.Controls.Add(body);
            card.Controls.Add(title);

            return card;
        }

        private void ResetRelationItems()
        {
            _relation.Items.Clear();

            if (_user.Role == "Parent")
            {
                _relation.Items.AddRange(new object[]
                {
                    "孩子 Student",
                    "共同家長 Parent",
                    "伴侶 Partner"
                });
            }
            else
            {
                _relation.Items.Add("伴侶 Partner");
            }

            if (_relation.Items.Count > 0)
            {
                _relation.SelectedIndex = 0;
            }
        }

        private void LoadRelations()
        {
            var familyId = FamilyService.GetFamilyId(_user.UserId);
            var partnerSpaceId = PartnerService.GetPartnerSpaceId(_user.UserId);

            _statusLine.Text = $"家庭：{(familyId == null ? "尚未建立" : $"FamilyId = {familyId}")}　｜　伴侶：{(partnerSpaceId == null ? "尚未建立" : $"CoupleId = {partnerSpaceId}")}";

            var raw = RelationshipService.GetRelationshipOverview(_user.UserId);
            var visible = BuildVisibleRelationTable(raw);
            _grid.DataSource = visible;

            RenameColumn("Username", "帳號");
            RenameColumn("Role", "角色");
            RenameColumn("Relation", "關係");
            RenameColumn("ScopeId", "共享空間");

            if (_grid.Columns.Contains("UserId"))
            {
                _grid.Columns["UserId"].Visible = false;
            }

            _grid.Visible = visible.Rows.Count > 0;
            _emptyHint.Visible = visible.Rows.Count == 0;
            if (_emptyHint.Visible) _emptyHint.BringToFront();

            UpdateSelectionHint();
        }

        private DataTable BuildVisibleRelationTable(DataTable raw)
        {
            var table = raw.Clone();

            foreach (DataRow row in raw.Rows)
            {
                var username = raw.Columns.Contains("Username") ? Convert.ToString(row["Username"]) ?? "" : "";
                var userIdText = raw.Columns.Contains("UserId") ? Convert.ToString(row["UserId"]) ?? "" : "";

                var isSelf =
                    string.Equals(username, _user.Username, StringComparison.OrdinalIgnoreCase) ||
                    (int.TryParse(userIdText, out var id) && id == _user.UserId);

                if (isSelf)
                {
                    continue;
                }

                table.ImportRow(row);
            }

            return table;
        }

        private void FormatGrid()
        {
            if (_grid.Columns.Count == 0) return;

            _grid.EnableHeadersVisualStyles = false;
            _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(219, 234, 254);
            _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(15, 23, 42);
            _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft JhengHei UI", 10.5f, FontStyle.Bold);
            _grid.ColumnHeadersHeight = 38;
            _grid.DefaultCellStyle.Font = new Font("Microsoft JhengHei UI", 10.5f);
            _grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(37, 99, 235);
            _grid.DefaultCellStyle.SelectionForeColor = Color.White;
            _grid.RowTemplate.Height = 36;
            _grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);

            foreach (DataGridViewColumn col in _grid.Columns)
            {
                col.SortMode = DataGridViewColumnSortMode.NotSortable;
            }

            SetGridWeight("Username", 30);
            SetGridWeight("Role", 20);
            SetGridWeight("Relation", 28);
            SetGridWeight("ScopeId", 22);
            SetGridWeight("帳號", 30);
            SetGridWeight("角色", 20);
            SetGridWeight("關係", 28);
            SetGridWeight("共享空間", 22);
        }

        private void SetGridWeight(string columnName, float weight)
        {
            if (_grid.Columns.Contains(columnName))
            {
                _grid.Columns[columnName].FillWeight = weight;
            }
        }

        private void UpdateSelectionHint()
        {
            if (!_grid.Visible || _grid.CurrentRow == null || _grid.CurrentRow.IsNewRow || _grid.Rows.Count == 0)
            {
                _removeButton.Enabled = false;
                _selectionHint.Text = "請在下方清單選取一筆關係。";
                return;
            }

            var username = CellValue("Username");
            var relation = CellValue("Relation");
            var scopeId = CellValue("ScopeId");

            _removeButton.Enabled = true;
            _selectionHint.Text = $"目前選取：{username}｜{RelationText(relation)}｜共享空間 {scopeId}";
        }

        private string CellValue(string columnName)
        {
            if (_grid.CurrentRow == null) return "";

            if (_grid.Columns.Contains(columnName))
            {
                return Convert.ToString(_grid.CurrentRow.Cells[columnName].Value) ?? "";
            }

            var header = columnName switch
            {
                "Username" => "帳號",
                "Role" => "角色",
                "Relation" => "關係",
                "ScopeId" => "共享空間",
                "UserId" => "UserId",
                _ => columnName
            };

            if (_grid.Columns.Contains(header))
            {
                return Convert.ToString(_grid.CurrentRow.Cells[header].Value) ?? "";
            }

            return "";
        }

        private void RenameColumn(string columnName, string headerText)
        {
            if (_grid.Columns.Contains(columnName))
            {
                _grid.Columns[columnName].HeaderText = headerText;
            }
        }

        private void AddRelation()
        {
            if (string.IsNullOrWhiteSpace(_username.Text))
            {
                MessageBox.Show("請先輸入對方帳號。", "提醒", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _username.Focus();
                return;
            }

            try
            {
                var relationType = SelectedRelationType();
                var message = RelationshipService.AddRelation(_user.UserId, relationType, _username.Text);

                MessageBox.Show(message, "關係管理", MessageBoxButtons.OK, MessageBoxIcon.Information);
                _username.Clear();
                LoadRelations();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"新增關係失敗：{ex.Message}", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string SelectedRelationType()
        {
            var selected = _relation.Text;

            if (selected.StartsWith("孩子")) return "Child";
            if (selected.StartsWith("共同家長") || selected.StartsWith("配偶")) return "Spouse";
            return "Partner";
        }

        private void RemoveSelected()
        {
            if (!_grid.Visible || _grid.CurrentRow == null)
            {
                MessageBox.Show("請先選取要解除的關係。", "提醒", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var targetUserIdText = CellValue("UserId");

            if (!int.TryParse(targetUserIdText, out var targetUserId))
            {
                MessageBox.Show("目前關係資料不完整，無法解除。", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (targetUserId == _user.UserId)
            {
                MessageBox.Show("不能解除自己本人。", "提醒", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var relation = CellValue("Relation");
            var username = CellValue("Username");
            if (string.IsNullOrWhiteSpace(username)) username = "這位成員";

            var confirm = MessageBox.Show(
                $"確定要解除與「{username}」的「{RelationText(relation)}」關係嗎？\n\n這不會刪除任何人的個人記帳、待辦、課表或行事曆資料。",
                "確認解除關係",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirm != DialogResult.Yes) return;

            try
            {
                var message = RelationshipService.RemoveRelation(_user.UserId, targetUserId, relation);
                MessageBox.Show(message, "關係管理", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadRelations();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"解除關係失敗：{ex.Message}", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ConvertToParent()
        {
            var confirm = MessageBox.Show(
                "確定要把目前 Student 帳號轉成 Parent 嗎？\n\n轉換後：\n1. 個人資料會保留。\n2. 父母不能再用查看學生模式查看你的私人資料。\n3. 原親子關係會保留為成年子女關係。\n4. 下次登入請選 Parent 角色。",
                "學生轉成家長",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes) return;

            try
            {
                var message = RelationshipService.ConvertStudentToParent(_user.UserId);
                _user.Role = "Parent";
                ResetRelationItems();
                MessageBox.Show(message, "角色已轉換", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadRelations();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"轉換失敗：{ex.Message}", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static Button FlatButton(string text, Color backColor, Color foreColor)
        {
            var button = new Button
            {
                Text = text,
                FlatStyle = FlatStyle.Flat,
                BackColor = backColor,
                ForeColor = foreColor,
                Font = new Font("Microsoft JhengHei UI", 9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Margin = new Padding(5, 0, 0, 0)
            };

            button.FlatAppearance.BorderSize = 0;
            return button;
        }

        private static string RelationText(string relation) => relation switch
        {
            "Parent" => "家長",
            "Spouse" => "共同家長",
            "Student" or "Child" => "孩子",
            "AdultChild" => "成年子女",
            "Partner" => "伴侶",
            _ => relation
        };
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

            var icon = ModeSelectForm.LoadAppIcon();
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
