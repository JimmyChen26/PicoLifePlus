using CampusLifePlus.Services;

namespace CampusLifePlus.Forms;

public sealed class RegisterForm : Form
{
    private readonly TextBox _username = new() { Width = 260 };
    private readonly TextBox _password = new() { Width = 260, UseSystemPasswordChar = true };
    private readonly ComboBox _role = new() { Width = 260, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Label _message = new() { AutoSize = false, Width = 320, Height = 40, ForeColor = Color.Firebrick };

    public RegisterForm()
    {
        Text = "註冊 CampusLife+";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(500, 430);
        Font = new Font("Microsoft JhengHei UI", 10);
        _role.Items.AddRange(["Student", "Parent"]);
        _role.SelectedIndex = 0;

        var save = Ui.Button("建立帳號");
        save.Width = 130;
        save.Click += (_, _) =>
        {
            if (AuthService.Register(_username.Text, _password.Text, _role.Text, out var msg))
            {
                MessageBox.Show(msg, "註冊成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();
            }
            else _message.Text = msg;
        };

        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(48), AutoSize = true };
        panel.Controls.Add(Ui.Label("註冊新帳號", 20, true));
        panel.Controls.Add(Ui.Help("一般使用者只能註冊 Student 或 Parent。Admin 請由系統管理者建立。"));
        panel.Controls.Add(Ui.Field("帳號", _username));
        panel.Controls.Add(Ui.Field("密碼", _password));
        panel.Controls.Add(Ui.Field("角色", _role));
        panel.Controls.Add(save);
        panel.Controls.Add(_message);
        Controls.Add(panel);
    }
}
