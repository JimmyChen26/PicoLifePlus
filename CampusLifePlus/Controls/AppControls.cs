using System.ComponentModel;
using System.Data;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using CampusLifePlus.Data;
using CampusLifePlus.Forms;
using CampusLifePlus.Models;
using CampusLifePlus.Services;

namespace CampusLifePlus.Controls;

internal static class Page
{
    public static Panel Shell(string help, Control body, Control? tools = null)
    {
        var root = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16), BackColor = Color.White };
        UiSmooth.Enable(root);
        body.Dock = DockStyle.Fill;
        root.Controls.Add(body);
        if (tools != null)
        {
            tools.Dock = DockStyle.Top;
            root.Controls.Add(tools);
        }
        root.Controls.Add(Ui.Help(help));
        return root;
    }

    public static string Cell(DataGridViewRow row, int index) => row.Cells.Count > index ? row.Cells[index].Value?.ToString() ?? "" : "";

}

internal static class UiSmooth
{
    private const int WM_SETREDRAW = 0x000B;

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    public static void Enable(Control? root)
    {
        if (root == null) return;
        TrySetDoubleBuffered(root);
        foreach (Control child in root.Controls) Enable(child);
    }

    public static void Run(Control? target, Action action)
    {
        if (target == null || target.IsDisposed)
        {
            action();
            return;
        }

        var handleReady = target.IsHandleCreated;
        if (handleReady) SendMessage(target.Handle, WM_SETREDRAW, IntPtr.Zero, IntPtr.Zero);
        target.SuspendLayout();
        try
        {
            action();
        }
        finally
        {
            target.ResumeLayout(true);
            if (handleReady)
            {
                SendMessage(target.Handle, WM_SETREDRAW, new IntPtr(1), IntPtr.Zero);
                target.Invalidate(true);
            }
        }
    }

    private static void TrySetDoubleBuffered(Control control)
    {
        try
        {
            var property = typeof(Control).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            property?.SetValue(control, true, null);
        }
        catch
        {
            // Some controls do not allow setting this property. Ignore and keep the UI usable.
        }
    }
}

internal static class ScopeComboHelper
{
    public static void Fill(ComboBox comboBox, AppSession session)
    {
        comboBox.Items.Clear();
        comboBox.Items.Add("Personal");

        if (session.SelectedFamilyId != null || FamilyService.GetFamilyId(session.CurrentUser.UserId) != null)
        {
            comboBox.Items.Add("Family");
        }

        if (PartnerService.HasActivePartner(session.CurrentUser.UserId))
        {
            comboBox.Items.Add("Couple");
        }

        var preferred = session.CurrentMode switch
        {
            "FamilyIntegratedMode" => "Family",
            "PartnerMode" => "Couple",
            _ => "Personal"
        };

        comboBox.SelectedItem = comboBox.Items.Contains(preferred) ? preferred : "Personal";
    }
}

public sealed class DashboardControl : UserControl
{
    private readonly AppSession _session;

    private static readonly string[] MorningEncouragements =
    [
        "今天的你值得被好好期待，早安，今天也加油。",
        "今天的你值得被好好期待，早安，慢慢來也沒關係。",
        "今天的你值得被好好期待，早安，你做得到。",
        "今天的你值得被好好期待，早安，願你順順利利。",
        "今天的你值得被好好期待，早安，今天會比想像中更好。",
        "今天的你值得被好好期待，早安，先完成最重要的一件事。",
        "今天的你值得被好好期待，早安，把握現在就好。",
        "今天的你值得被好好期待，早安，給自己一個好的開始。",
        "今天的你會慢慢累積成很棒的結果，早安，今天也加油。",
        "今天的你會慢慢累積成很棒的結果，早安，慢慢來也沒關係。",
        "今天的你會慢慢累積成很棒的結果，早安，你做得到。",
        "今天的你會慢慢累積成很棒的結果，早安，願你順順利利。",
        "今天的你會慢慢累積成很棒的結果，早安，今天會比想像中更好。",
        "今天的你會慢慢累積成很棒的結果，早安，先完成最重要的一件事。",
        "今天的你會慢慢累積成很棒的結果，早安，把握現在就好。",
        "今天的你會慢慢累積成很棒的結果，早安，給自己一個好的開始。",
        "今天的你可以從一件小事開始變好，早安，今天也加油。",
        "今天的你可以從一件小事開始變好，早安，慢慢來也沒關係。",
        "今天的你可以從一件小事開始變好，早安，你做得到。",
        "今天的你可以從一件小事開始變好，早安，願你順順利利。",
        "今天的你可以從一件小事開始變好，早安，今天會比想像中更好。",
        "今天的你可以從一件小事開始變好，早安，先完成最重要的一件事。",
        "今天的你可以從一件小事開始變好，早安，把握現在就好。",
        "今天的你可以從一件小事開始變好，早安，給自己一個好的開始。",
        "今天的你會帶你靠近想去的地方，早安，今天也加油。",
        "今天的你會帶你靠近想去的地方，早安，慢慢來也沒關係。",
        "今天的你會帶你靠近想去的地方，早安，你做得到。",
        "今天的你會帶你靠近想去的地方，早安，願你順順利利。",
        "今天的你會帶你靠近想去的地方，早安，今天會比想像中更好。",
        "今天的你會帶你靠近想去的地方，早安，先完成最重要的一件事。",
        "今天的你會帶你靠近想去的地方，早安，把握現在就好。",
        "今天的你會帶你靠近想去的地方，早安，給自己一個好的開始。",
        "今天的你不用完美，只要比昨天多前進一點，早安，今天也加油。",
        "今天的你不用完美，只要比昨天多前進一點，早安，慢慢來也沒關係。",
        "今天的你不用完美，只要比昨天多前進一點，早安，你做得到。",
        "今天的你不用完美，只要比昨天多前進一點，早安，願你順順利利。",
        "今天的你不用完美，只要比昨天多前進一點，早安，今天會比想像中更好。",
        "今天的你不用完美，只要比昨天多前進一點，早安，先完成最重要的一件事。",
        "今天的你不用完美，只要比昨天多前進一點，早安，把握現在就好。",
        "今天的你不用完美，只要比昨天多前進一點，早安，給自己一個好的開始。",
        "今天的你先穩住節奏，再把事情一件件完成，早安，今天也加油。",
        "今天的你先穩住節奏，再把事情一件件完成，早安，慢慢來也沒關係。",
        "今天的你先穩住節奏，再把事情一件件完成，早安，你做得到。",
        "今天的你先穩住節奏，再把事情一件件完成，早安，願你順順利利。",
        "今天的你先穩住節奏，再把事情一件件完成，早安，今天會比想像中更好。",
        "今天的你先穩住節奏，再把事情一件件完成，早安，先完成最重要的一件事。",
        "今天的你先穩住節奏，再把事情一件件完成，早安，把握現在就好。",
        "今天的你先穩住節奏，再把事情一件件完成，早安，給自己一個好的開始。",
        "今天的你把心打開，讓好事有機會進來，早安，今天也加油。",
        "今天的你把心打開，讓好事有機會進來，早安，慢慢來也沒關係。",
        "今天的你把心打開，讓好事有機會進來，早安，你做得到。",
        "今天的你把心打開，讓好事有機會進來，早安，願你順順利利。",
        "今天的你把心打開，讓好事有機會進來，早安，今天會比想像中更好。",
        "今天的你把心打開，讓好事有機會進來，早安，先完成最重要的一件事。",
        "今天的你把心打開，讓好事有機會進來，早安，把握現在就好。",
        "今天的你把心打開，讓好事有機會進來，早安，給自己一個好的開始。",
        "今天的你給自己一點耐心，也給今天一點信心，早安，今天也加油。",
        "今天的你給自己一點耐心，也給今天一點信心，早安，慢慢來也沒關係。",
        "今天的你給自己一點耐心，也給今天一點信心，早安，你做得到。",
        "今天的你給自己一點耐心，也給今天一點信心，早安，願你順順利利。",
        "今天的你給自己一點耐心，也給今天一點信心，早安，今天會比想像中更好。",
        "今天的你給自己一點耐心，也給今天一點信心，早安，先完成最重要的一件事。",
        "今天的你給自己一點耐心，也給今天一點信心，早安，把握現在就好。",
        "今天的你給自己一點耐心，也給今天一點信心，早安，給自己一個好的開始。",
        "今天的你會因為你的行動變得更踏實，早安，今天也加油。",
        "今天的你會因為你的行動變得更踏實，早安，慢慢來也沒關係。",
        "今天的你會因為你的行動變得更踏實，早安，你做得到。",
        "今天的你會因為你的行動變得更踏實，早安，願你順順利利。",
        "今天的你會因為你的行動變得更踏實，早安，今天會比想像中更好。",
        "今天的你會因為你的行動變得更踏實，早安，先完成最重要的一件事。",
        "今天的你會因為你的行動變得更踏實，早安，把握現在就好。",
        "今天的你會因為你的行動變得更踏實，早安，給自己一個好的開始。",
        "今天的你從簡單開始，就已經很了不起，早安，今天也加油。",
        "今天的你從簡單開始，就已經很了不起，早安，慢慢來也沒關係。",
        "今天的你從簡單開始，就已經很了不起，早安，你做得到。",
        "今天的你從簡單開始，就已經很了不起，早安，願你順順利利。",
        "今天的你從簡單開始，就已經很了不起，早安，今天會比想像中更好。",
        "今天的你從簡單開始，就已經很了不起，早安，先完成最重要的一件事。",
        "今天的你從簡單開始，就已經很了不起，早安，把握現在就好。",
        "今天的你從簡單開始，就已經很了不起，早安，給自己一個好的開始。",
        "新的一天值得被好好期待，早安，今天也加油。",
        "新的一天值得被好好期待，早安，慢慢來也沒關係。",
        "新的一天值得被好好期待，早安，你做得到。",
        "新的一天值得被好好期待，早安，願你順順利利。",
        "新的一天值得被好好期待，早安，今天會比想像中更好。",
        "新的一天值得被好好期待，早安，先完成最重要的一件事。",
        "新的一天值得被好好期待，早安，把握現在就好。",
        "新的一天值得被好好期待，早安，給自己一個好的開始。",
        "新的一天會慢慢累積成很棒的結果，早安，今天也加油。",
        "新的一天會慢慢累積成很棒的結果，早安，慢慢來也沒關係。",
        "新的一天會慢慢累積成很棒的結果，早安，你做得到。",
        "新的一天會慢慢累積成很棒的結果，早安，願你順順利利。",
        "新的一天會慢慢累積成很棒的結果，早安，今天會比想像中更好。",
        "新的一天會慢慢累積成很棒的結果，早安，先完成最重要的一件事。",
        "新的一天會慢慢累積成很棒的結果，早安，把握現在就好。",
        "新的一天會慢慢累積成很棒的結果，早安，給自己一個好的開始。",
        "新的一天可以從一件小事開始變好，早安，今天也加油。",
        "新的一天可以從一件小事開始變好，早安，慢慢來也沒關係。",
        "新的一天可以從一件小事開始變好，早安，你做得到。",
        "新的一天可以從一件小事開始變好，早安，願你順順利利。",
        "新的一天可以從一件小事開始變好，早安，今天會比想像中更好。",
        "新的一天可以從一件小事開始變好，早安，先完成最重要的一件事。",
        "新的一天可以從一件小事開始變好，早安，把握現在就好。",
        "新的一天可以從一件小事開始變好，早安，給自己一個好的開始。",
        "新的一天會帶你靠近想去的地方，早安，今天也加油。",
        "新的一天會帶你靠近想去的地方，早安，慢慢來也沒關係。",
        "新的一天會帶你靠近想去的地方，早安，你做得到。",
        "新的一天會帶你靠近想去的地方，早安，願你順順利利。",
        "新的一天會帶你靠近想去的地方，早安，今天會比想像中更好。",
        "新的一天會帶你靠近想去的地方，早安，先完成最重要的一件事。",
        "新的一天會帶你靠近想去的地方，早安，把握現在就好。",
        "新的一天會帶你靠近想去的地方，早安，給自己一個好的開始。",
        "新的一天不用完美，只要比昨天多前進一點，早安，今天也加油。",
        "新的一天不用完美，只要比昨天多前進一點，早安，慢慢來也沒關係。",
        "新的一天不用完美，只要比昨天多前進一點，早安，你做得到。",
        "新的一天不用完美，只要比昨天多前進一點，早安，願你順順利利。",
        "新的一天不用完美，只要比昨天多前進一點，早安，今天會比想像中更好。",
        "新的一天不用完美，只要比昨天多前進一點，早安，先完成最重要的一件事。",
        "新的一天不用完美，只要比昨天多前進一點，早安，把握現在就好。",
        "新的一天不用完美，只要比昨天多前進一點，早安，給自己一個好的開始。",
    ];

    private static readonly string[] NightEncouragements =
    [
        "今天的你已經很值得被肯定，晚安，今天辛苦了。",
        "今天的你已經很值得被肯定，晚安，好好休息。",
        "今天的你已經很值得被肯定，晚安，明天再繼續就好。",
        "今天的你已經很值得被肯定，晚安，願你睡個好覺。",
        "今天的你已經很值得被肯定，晚安，把疲憊留在今晚。",
        "今天的你已經很值得被肯定，晚安，謝謝今天努力的自己。",
        "今天的你已經很值得被肯定，晚安，今天已經很棒了。",
        "今天的你已經很值得被肯定，晚安，明天會更穩。",
        "今天的你可以先放下了，晚安，今天辛苦了。",
        "今天的你可以先放下了，晚安，好好休息。",
        "今天的你可以先放下了，晚安，明天再繼續就好。",
        "今天的你可以先放下了，晚安，願你睡個好覺。",
        "今天的你可以先放下了，晚安，把疲憊留在今晚。",
        "今天的你可以先放下了，晚安，謝謝今天努力的自己。",
        "今天的你可以先放下了，晚安，今天已經很棒了。",
        "今天的你可以先放下了，晚安，明天會更穩。",
        "今天的你不用再責備自己，晚安，今天辛苦了。",
        "今天的你不用再責備自己，晚安，好好休息。",
        "今天的你不用再責備自己，晚安，明天再繼續就好。",
        "今天的你不用再責備自己，晚安，願你睡個好覺。",
        "今天的你不用再責備自己，晚安，把疲憊留在今晚。",
        "今天的你不用再責備自己，晚安，謝謝今天努力的自己。",
        "今天的你不用再責備自己，晚安，今天已經很棒了。",
        "今天的你不用再責備自己，晚安，明天會更穩。",
        "今天的你已經盡力了，晚安，今天辛苦了。",
        "今天的你已經盡力了，晚安，好好休息。",
        "今天的你已經盡力了，晚安，明天再繼續就好。",
        "今天的你已經盡力了，晚安，願你睡個好覺。",
        "今天的你已經盡力了，晚安，把疲憊留在今晚。",
        "今天的你已經盡力了，晚安，謝謝今天努力的自己。",
        "今天的你已經盡力了，晚安，今天已經很棒了。",
        "今天的你已經盡力了，晚安，明天會更穩。",
        "今天的你會在明天變成力量，晚安，今天辛苦了。",
        "今天的你會在明天變成力量，晚安，好好休息。",
        "今天的你會在明天變成力量，晚安，明天再繼續就好。",
        "今天的你會在明天變成力量，晚安，願你睡個好覺。",
        "今天的你會在明天變成力量，晚安，把疲憊留在今晚。",
        "今天的你會在明天變成力量，晚安，謝謝今天努力的自己。",
        "今天的你會在明天變成力量，晚安，今天已經很棒了。",
        "今天的你會在明天變成力量，晚安，明天會更穩。",
        "今天的你先交給睡眠修復，晚安，今天辛苦了。",
        "今天的你先交給睡眠修復，晚安，好好休息。",
        "今天的你先交給睡眠修復，晚安，明天再繼續就好。",
        "今天的你先交給睡眠修復，晚安，願你睡個好覺。",
        "今天的你先交給睡眠修復，晚安，把疲憊留在今晚。",
        "今天的你先交給睡眠修復，晚安，謝謝今天努力的自己。",
        "今天的你先交給睡眠修復，晚安，今天已經很棒了。",
        "今天的你先交給睡眠修復，晚安，明天會更穩。",
        "今天的你值得一句辛苦了，晚安，今天辛苦了。",
        "今天的你值得一句辛苦了，晚安，好好休息。",
        "今天的你值得一句辛苦了，晚安，明天再繼續就好。",
        "今天的你值得一句辛苦了，晚安，願你睡個好覺。",
        "今天的你值得一句辛苦了，晚安，把疲憊留在今晚。",
        "今天的你值得一句辛苦了，晚安，謝謝今天努力的自己。",
        "今天的你值得一句辛苦了，晚安，今天已經很棒了。",
        "今天的你值得一句辛苦了，晚安，明天會更穩。",
        "今天的你可以慢慢沉澱下來，晚安，今天辛苦了。",
        "今天的你可以慢慢沉澱下來，晚安，好好休息。",
        "今天的你可以慢慢沉澱下來，晚安，明天再繼續就好。",
        "今天的你可以慢慢沉澱下來，晚安，願你睡個好覺。",
        "今天的你可以慢慢沉澱下來，晚安，把疲憊留在今晚。",
        "今天的你可以慢慢沉澱下來，晚安，謝謝今天努力的自己。",
        "今天的你可以慢慢沉澱下來，晚安，今天已經很棒了。",
        "今天的你可以慢慢沉澱下來，晚安，明天會更穩。",
        "今天的你不用急著想完所有答案，晚安，今天辛苦了。",
        "今天的你不用急著想完所有答案，晚安，好好休息。",
        "今天的你不用急著想完所有答案，晚安，明天再繼續就好。",
        "今天的你不用急著想完所有答案，晚安，願你睡個好覺。",
        "今天的你不用急著想完所有答案，晚安，把疲憊留在今晚。",
        "今天的你不用急著想完所有答案，晚安，謝謝今天努力的自己。",
        "今天的你不用急著想完所有答案，晚安，今天已經很棒了。",
        "今天的你不用急著想完所有答案，晚安，明天會更穩。",
        "今天的你已經做得很好了，晚安，今天辛苦了。",
        "今天的你已經做得很好了，晚安，好好休息。",
        "今天的你已經做得很好了，晚安，明天再繼續就好。",
        "今天的你已經做得很好了，晚安，願你睡個好覺。",
        "今天的你已經做得很好了，晚安，把疲憊留在今晚。",
        "今天的你已經做得很好了，晚安，謝謝今天努力的自己。",
        "今天的你已經做得很好了，晚安，今天已經很棒了。",
        "今天的你已經做得很好了，晚安，明天會更穩。",
        "忙了一天的你已經很值得被肯定，晚安，今天辛苦了。",
        "忙了一天的你已經很值得被肯定，晚安，好好休息。",
        "忙了一天的你已經很值得被肯定，晚安，明天再繼續就好。",
        "忙了一天的你已經很值得被肯定，晚安，願你睡個好覺。",
        "忙了一天的你已經很值得被肯定，晚安，把疲憊留在今晚。",
        "忙了一天的你已經很值得被肯定，晚安，謝謝今天努力的自己。",
        "忙了一天的你已經很值得被肯定，晚安，今天已經很棒了。",
        "忙了一天的你已經很值得被肯定，晚安，明天會更穩。",
        "忙了一天的你可以先放下了，晚安，今天辛苦了。",
        "忙了一天的你可以先放下了，晚安，好好休息。",
        "忙了一天的你可以先放下了，晚安，明天再繼續就好。",
        "忙了一天的你可以先放下了，晚安，願你睡個好覺。",
        "忙了一天的你可以先放下了，晚安，把疲憊留在今晚。",
        "忙了一天的你可以先放下了，晚安，謝謝今天努力的自己。",
        "忙了一天的你可以先放下了，晚安，今天已經很棒了。",
        "忙了一天的你可以先放下了，晚安，明天會更穩。",
        "忙了一天的你不用再責備自己，晚安，今天辛苦了。",
        "忙了一天的你不用再責備自己，晚安，好好休息。",
        "忙了一天的你不用再責備自己，晚安，明天再繼續就好。",
        "忙了一天的你不用再責備自己，晚安，願你睡個好覺。",
        "忙了一天的你不用再責備自己，晚安，把疲憊留在今晚。",
        "忙了一天的你不用再責備自己，晚安，謝謝今天努力的自己。",
        "忙了一天的你不用再責備自己，晚安，今天已經很棒了。",
        "忙了一天的你不用再責備自己，晚安，明天會更穩。",
        "忙了一天的你已經盡力了，晚安，今天辛苦了。",
        "忙了一天的你已經盡力了，晚安，好好休息。",
        "忙了一天的你已經盡力了，晚安，明天再繼續就好。",
        "忙了一天的你已經盡力了，晚安，願你睡個好覺。",
        "忙了一天的你已經盡力了，晚安，把疲憊留在今晚。",
        "忙了一天的你已經盡力了，晚安，謝謝今天努力的自己。",
        "忙了一天的你已經盡力了，晚安，今天已經很棒了。",
        "忙了一天的你已經盡力了，晚安，明天會更穩。",
        "忙了一天的你會在明天變成力量，晚安，今天辛苦了。",
        "忙了一天的你會在明天變成力量，晚安，好好休息。",
        "忙了一天的你會在明天變成力量，晚安，明天再繼續就好。",
        "忙了一天的你會在明天變成力量，晚安，願你睡個好覺。",
        "忙了一天的你會在明天變成力量，晚安，把疲憊留在今晚。",
        "忙了一天的你會在明天變成力量，晚安，謝謝今天努力的自己。",
        "忙了一天的你會在明天變成力量，晚安，今天已經很棒了。",
        "忙了一天的你會在明天變成力量，晚安，明天會更穩。",
    ];

    public DashboardControl(AppSession session)
    {
        _session = session;
        Font = new Font("Microsoft JhengHei UI", 10);
        BackColor = Color.FromArgb(255, 250, 242);
        Controls.Add(BuildBody());
        UiSmooth.Enable(this);
    }

    private Control BuildBody()
    {
        var month = DateTime.Today.ToString("yyyy-MM");
        var titleMonth = DateTime.Today.ToString("yyyy 年 M 月");

        var summary = BudgetService.GetBudgetSummary(_session).Rows[0];
        var budget = Convert.ToInt32(summary[0]);
        var income = Convert.ToInt32(summary[1]);
        var expense = Convert.ToInt32(summary[2]);
        var balance = income - expense;
        var useRate = budget <= 0 ? 0 : Math.Min(100, expense * 100 / Math.Max(1, budget));

        var targetUser = _session.CurrentMode == "ParentViewStudentMode" ? _session.SelectedTargetUserId : _session.CurrentUser.UserId;
        var stats = DatabaseHelper.ExecuteQuery("SELECT TotalPoints,Level FROM UserStats WHERE UserId=@u", DatabaseHelper.P("@u", targetUser));
        var points = stats.Rows.Count == 0 ? 0 : Convert.ToInt32(stats.Rows[0]["TotalPoints"]);
        var level = stats.Rows.Count == 0 ? 1 : Convert.ToInt32(stats.Rows[0]["Level"]);

        var categoryData = ExpenseService.GetMonthlyCategorySummary(_session, month);
        var expenses = ExpenseService.GetExpenses(_session, month);
        var agenda = LoadTodayAgenda();

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(18),
            BackColor = Color.FromArgb(255, 250, 242)
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 168));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 124));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        root.Controls.Add(BuildHintBar(), 0, 0);
        root.Controls.Add(BuildHero(titleMonth, income, expense, balance, budget, useRate), 0, 1);
        root.Controls.Add(BuildMetricCards(income, expense, balance, budget, useRate, points, level), 0, 2);
        root.Controls.Add(BuildLowerArea(categoryData, expenses, agenda, income, expense, balance, budget, useRate), 0, 3);

        return root;
    }


    private DataTable LoadTodayAgenda()
    {
        try
        {
            return CalendarService.GetEvents(_session);
        }
        catch
        {
            var table = new DataTable();
            table.Columns.Add("日期");
            table.Columns.Add("開始");
            table.Columns.Add("結束");
            table.Columns.Add("標題");
            table.Columns.Add("類型");
            table.Columns.Add("備註");
            return table;
        }
    }

    private static Control BuildHintBar()
    {
        var isNight = IsNightGreetingTime();
        var card = WarmCard(
            isNight ? Color.FromArgb(239, 246, 255) : Color.FromArgb(255, 247, 237),
            isNight ? Color.FromArgb(191, 219, 254) : Color.FromArgb(253, 230, 138),
            new Padding(16, 0, 16, 0),
            new Padding(0, 0, 0, 10));

        var title = isNight ? "晚安提醒" : "早安提醒";
        card.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Text = $"{title}：{PickDailyEncouragement()}",
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Microsoft JhengHei UI", 10.5f, FontStyle.Bold),
            ForeColor = isNight ? Color.FromArgb(30, 64, 175) : Color.FromArgb(146, 64, 14),
            AutoEllipsis = true
        });
        return card;
    }

    private static bool IsNightGreetingTime()
    {
        var hour = DateTime.Now.Hour;
        return hour >= 18 || hour < 6;
    }

    private static string PickDailyEncouragement()
    {
        var isNight = IsNightGreetingTime();
        var source = isNight ? NightEncouragements : MorningEncouragements;
        var index = Math.Abs(DateTime.Today.DayOfYear + (isNight ? 37 : 0)) % source.Length;
        return source[index];
    }

    private static Control BuildHero(string titleMonth, int income, int expense, int balance, int budget, int useRate)
    {
        var card = WarmCard(Color.FromArgb(255, 251, 235), Color.FromArgb(253, 224, 171), new Padding(24, 14, 24, 14), new Padding(0, 0, 0, 12));

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.FromArgb(255, 251, 235)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));

        var left = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Color.FromArgb(255, 251, 235)
        };
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        left.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        left.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Text = $"{titleMonth} Dashboard",
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Microsoft JhengHei UI", 20.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(67, 56, 202),
            AutoEllipsis = true
        }, 0, 0);

        left.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Text = balance >= 0 ? $"目前結餘 NT$ {balance:N0}，本月還有空間可以安排。" : $"目前超支 NT$ {Math.Abs(balance):N0}，建議先檢查大項支出。",
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Microsoft JhengHei UI", 12.2f, FontStyle.Bold),
            ForeColor = balance >= 0 ? Color.FromArgb(21, 128, 61) : Color.FromArgb(185, 28, 28),
            AutoEllipsis = true
        }, 0, 1);

        left.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Text = "右側是本月預算進度；下方可以快速查看今日行程、分類花費與最近明細。",
            TextAlign = ContentAlignment.TopLeft,
            Font = new Font("Microsoft JhengHei UI", 10.5f),
            ForeColor = Color.FromArgb(100, 116, 139),
            AutoEllipsis = true
        }, 0, 2);

        var right = BuildBudgetProgress(budget, expense, useRate);

        layout.Controls.Add(left, 0, 0);
        layout.Controls.Add(right, 1, 0);
        card.Controls.Add(layout);
        return card;
    }

    private static Control BuildBudgetProgress(int budget, int expense, int useRate)
    {
        var box = WarmCard(Color.FromArgb(255, 255, 255), Color.FromArgb(254, 215, 170), new Padding(16), new Padding(8, 0, 0, 0));
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Color.White
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));

        layout.Controls.Add(new Label
        {
            Text = "本月預算使用率",
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 10.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(71, 85, 105),
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);

        layout.Controls.Add(new Label
        {
            Text = budget <= 0 ? "尚未設定預算" : $"{useRate}%  已用 NT$ {expense:N0} / NT$ {budget:N0}",
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 13.5f, FontStyle.Bold),
            ForeColor = useRate >= 90 ? Color.FromArgb(185, 28, 28) : Color.FromArgb(15, 23, 42),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        }, 0, 1);

        var progress = new ProgressBar
        {
            Dock = DockStyle.Fill,
            Minimum = 0,
            Maximum = 100,
            Value = Math.Max(0, Math.Min(100, useRate)),
            Margin = new Padding(0, 4, 0, 4)
        };
        layout.Controls.Add(progress, 0, 2);

        box.Controls.Add(layout);
        return box;
    }

    private static Control BuildMetricCards(int income, int expense, int balance, int budget, int useRate, int points, int level)
    {
        var cards = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 6,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 12),
            BackColor = Color.FromArgb(255, 250, 242)
        };
        for (var i = 0; i < 6; i++) cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 6f));
        cards.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        AddMetricCard(cards, 0, "收入", $"NT$ {income:N0}", "本月進帳", Color.FromArgb(220, 252, 231));
        AddMetricCard(cards, 1, "支出", $"NT$ {expense:N0}", "本月花費", Color.FromArgb(254, 226, 226));
        AddMetricCard(cards, 2, "結餘", $"NT$ {balance:N0}", balance >= 0 ? "目前剩餘" : "目前超支", Color.FromArgb(219, 234, 254));
        AddMetricCard(cards, 3, "預算", budget <= 0 ? "未設定" : $"NT$ {budget:N0}", "本月上限", Color.FromArgb(237, 233, 254));
        AddMetricCard(cards, 4, "使用率", budget <= 0 ? "-" : $"{useRate}%", "預算進度", Color.FromArgb(255, 247, 237));
        AddMetricCard(cards, 5, "等級", $"Lv.{level}", $"{points} pts", Color.FromArgb(240, 253, 250));

        return cards;
    }

    private static void AddMetricCard(TableLayoutPanel parent, int column, string title, string value, string subtitle, Color color)
    {
        var card = WarmCard(color, ControlPaint.Light(color), new Padding(14, 10, 14, 10), new Padding(6, 0, 6, 0));
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = color
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        layout.Controls.Add(new Label
        {
            Text = title,
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 10.2f, FontStyle.Bold),
            ForeColor = Color.FromArgb(71, 85, 105),
            TextAlign = ContentAlignment.MiddleCenter,
            AutoEllipsis = true
        }, 0, 0);
        layout.Controls.Add(new Label
        {
            Text = value,
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 12.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42),
            TextAlign = ContentAlignment.MiddleCenter,
            AutoEllipsis = true
        }, 0, 1);
        layout.Controls.Add(new Label
        {
            Text = subtitle,
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 9.2f),
            ForeColor = Color.FromArgb(100, 116, 139),
            TextAlign = ContentAlignment.TopCenter,
            AutoEllipsis = true
        }, 0, 2);

        card.Controls.Add(layout);
        parent.Controls.Add(card, column, 0);
    }

    private Control BuildLowerArea(DataTable categoryData, DataTable expenses, DataTable agenda, int income, int expense, int balance, int budget, int useRate)
    {
        var lower = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.FromArgb(255, 250, 242)
        };
        lower.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 43));
        lower.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 57));
        lower.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var left = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Color.FromArgb(255, 250, 242),
            Margin = new Padding(0, 0, 8, 0)
        };
        left.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
        left.RowStyles.Add(new RowStyle(SizeType.Percent, 30));
        left.RowStyles.Add(new RowStyle(SizeType.Percent, 25));

        left.Controls.Add(BuildCategoryCard(categoryData), 0, 0);
        left.Controls.Add(BuildTodayAgendaCard(agenda), 0, 1);
        left.Controls.Add(BuildInsightCard(categoryData, income, expense, balance, budget, useRate), 0, 2);

        lower.Controls.Add(left, 0, 0);
        lower.Controls.Add(BuildExpenseListCard(expenses), 1, 0);
        return lower;
    }

    private static Control BuildCategoryCard(DataTable data)
    {
        var card = WarmCard(Color.White, Color.FromArgb(254, 215, 170), new Padding(16), new Padding(0, 0, 0, 10));
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.White
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        layout.Controls.Add(SectionTitle("本月支出分類", "看出錢主要流向哪幾類。"), 0, 0);
        layout.Controls.Add(new WarmCategoryChart
        {
            Dock = DockStyle.Fill,
            Data = data,
            BackColor = Color.White,
            Margin = new Padding(0)
        }, 0, 1);
        card.Controls.Add(layout);
        return card;
    }


    private static Control BuildTodayAgendaCard(DataTable agenda)
    {
        var card = WarmCard(Color.FromArgb(255, 255, 255), Color.FromArgb(254, 215, 170), new Padding(16), new Padding(0, 0, 0, 10));
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.White
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        layout.Controls.Add(SectionTitle("今日行程", "從行事曆抓出今天要注意的事。"), 0, 0);

        var list = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = Color.White,
            Padding = new Padding(0)
        };

        var today = DateTime.Today.ToString("yyyy-MM-dd");
        var rows = agenda.AsEnumerable()
            .Where(row => AgendaText(row, "日期") == today)
            .OrderBy(row => AgendaText(row, "開始"))
            .Take(5)
            .ToList();

        if (rows.Count == 0)
        {
            list.Controls.Add(new Label
            {
                Text = "今天沒有行程。可以安排一件想完成的小事，讓今天更踏實。",
                Width = 520,
                Height = 48,
                Font = new Font("Microsoft JhengHei UI", 10.2f),
                ForeColor = Color.FromArgb(100, 116, 139),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(8, 0, 8, 0),
                AutoEllipsis = true
            });
        }
        else
        {
            foreach (var row in rows)
            {
                list.Controls.Add(MakeAgendaRow(row));
            }
        }

        layout.Controls.Add(list, 0, 1);
        card.Controls.Add(layout);
        card.Resize += (_, _) =>
        {
            foreach (Control c in list.Controls)
            {
                c.Width = Math.Max(120, list.ClientSize.Width - 8);
            }
        };
        return card;
    }

    private static Control MakeAgendaRow(DataRow row)
    {
        var type = AgendaText(row, "類型");
        var start = AgendaText(row, "開始");
        var end = AgendaText(row, "結束");
        var title = AgendaText(row, "標題");
        var note = AgendaText(row, "備註");

        var time = start == "待辦" || string.IsNullOrWhiteSpace(end)
            ? start
            : $"{start}–{end}";

        var panel = new Panel
        {
            Width = 520,
            Height = 54,
            BackColor = EventSoftColor(type),
            Margin = new Padding(0, 0, 0, 8),
            Padding = new Padding(10, 6, 10, 6)
        };

        panel.Controls.Add(new Label
        {
            Dock = DockStyle.Top,
            Height = 24,
            Text = $"{time}  {title}",
            Font = new Font("Microsoft JhengHei UI", 10.2f, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        });

        panel.Controls.Add(new Label
        {
            Dock = DockStyle.Bottom,
            Height = 20,
            Text = string.IsNullOrWhiteSpace(note) ? TypeDisplay(type) : note,
            Font = new Font("Microsoft JhengHei UI", 9.0f),
            ForeColor = Color.FromArgb(100, 116, 139),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        });

        return panel;
    }

    private static Color EventSoftColor(string type)
    {
        return type switch
        {
            "Todo" => Color.FromArgb(239, 246, 255),
            "Birthday" => Color.FromArgb(253, 242, 248),
            "Family" => Color.FromArgb(240, 253, 244),
            "Study" => Color.FromArgb(238, 242, 255),
            _ => Color.FromArgb(255, 247, 237)
        };
    }

    private static string TypeDisplay(string type)
    {
        return type switch
        {
            "Todo" => "待辦事項",
            "Birthday" => "生日提醒",
            "Family" => "家庭行程",
            "Study" => "讀書 / 課業",
            _ => "一般行程"
        };
    }

    private static string AgendaText(DataRow row, string column)
    {
        return row.Table.Columns.Contains(column) ? Convert.ToString(row[column]) ?? "" : "";
    }

    private static Control BuildInsightCard(DataTable data, int income, int expense, int balance, int budget, int useRate)
    {
        var topCategory = "尚無支出";
        var topAmount = 0;
        foreach (DataRow row in data.Rows)
        {
            var amount = SafeInt(row, "Total");
            if (amount > topAmount)
            {
                topAmount = amount;
                topCategory = Convert.ToString(row[0]) ?? "未分類";
            }
        }

        var card = WarmCard(Color.FromArgb(255, 247, 237), Color.FromArgb(254, 215, 170), new Padding(18, 14, 18, 14), new Padding(0));
        var text =
            $"分析重點\n\n" +
            $"• 最大支出分類：{topCategory} NT$ {topAmount:N0}\n" +
            $"• 本月收入：NT$ {income:N0}\n" +
            $"• 本月支出：NT$ {expense:N0}\n" +
            $"• 本月結餘：NT$ {balance:N0}\n" +
            $"• 預算使用率：{(budget <= 0 ? "尚未設定" : useRate + "%")}\n\n" +
            $"{BuildAdvice(balance, budget, useRate)}";

        card.Controls.Add(new Label
        {
            Text = text,
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 10.2f),
            ForeColor = Color.FromArgb(71, 85, 105),
            TextAlign = ContentAlignment.TopLeft
        });
        return card;
    }

    private static string BuildAdvice(int balance, int budget, int useRate)
    {
        if (budget <= 0) return "建議：先到預算分析設定本月預算，Dashboard 會更有參考價值。";
        if (balance < 0) return "建議：本月已經入不敷出，先檢查娛樂、餐飲與學習支出。";
        if (useRate >= 90) return "建議：預算快用完，接下來以必要支出為主。";
        if (useRate >= 60) return "建議：目前還可以，但下半月要注意大額支出。";
        return "建議：目前狀態健康，可以維持現在的消費節奏。";
    }

    private static Control BuildExpenseListCard(DataTable expenses)
    {
        var card = WarmCard(Color.White, Color.FromArgb(226, 232, 240), new Padding(16), new Padding(8, 0, 0, 0));
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.White
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        layout.Controls.Add(SectionTitle("本月記帳明細", "最近收支資料，點記帳管理可新增與修改。"), 0, 0);

        var grid = Ui.Grid();
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.ScrollBars = ScrollBars.Both;
        grid.BorderStyle = BorderStyle.None;
        grid.BackgroundColor = Color.White;
        grid.DataBindingComplete += (_, _) => FormatMonthlyExpenseGrid(grid);
        grid.DataSource = expenses;
        FormatMonthlyExpenseGrid(grid);
        layout.Controls.Add(grid, 0, 1);

        card.Controls.Add(layout);
        return card;
    }

    private static Control SectionTitle(string title, string subtitle)
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.Transparent,
            Margin = new Padding(0)
        };
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        panel.Controls.Add(new Label
        {
            Text = title,
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 12.2f, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42),
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);
        panel.Controls.Add(new Label
        {
            Text = subtitle,
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 9.2f),
            ForeColor = Color.FromArgb(100, 116, 139),
            TextAlign = ContentAlignment.TopLeft,
            AutoEllipsis = true
        }, 0, 1);
        return panel;
    }

    private static CutePanel WarmCard(Color backColor, Color borderColor, Padding padding, Padding margin)
    {
        return new CutePanel
        {
            Dock = DockStyle.Fill,
            BackColor = backColor,
            BorderColor = borderColor,
            BorderThickness = 1,
            CornerRadius = 18,
            Padding = padding,
            Margin = margin
        };
    }

    private static void FormatMonthlyExpenseGrid(DataGridView grid)
    {
        if (grid.Columns.Contains("編號")) grid.Columns["編號"].Visible = false;
        if (grid.Columns.Contains("範圍")) grid.Columns["範圍"].Visible = false;

        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(255, 237, 213);
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(67, 56, 202);
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft JhengHei UI", 10.2f, FontStyle.Bold);
        grid.ColumnHeadersHeight = 34;
        grid.DefaultCellStyle.Font = new Font("Microsoft JhengHei UI", 9.8f);
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(254, 215, 170);
        grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(15, 23, 42);
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(255, 251, 235);
        grid.GridColor = Color.FromArgb(226, 232, 240);

        SetColumn(grid, "日期", 96, DataGridViewAutoSizeColumnMode.None);
        SetColumn(grid, "類型", 80, DataGridViewAutoSizeColumnMode.None);
        SetColumn(grid, "分類", 105, DataGridViewAutoSizeColumnMode.None);
        SetColumn(grid, "金額", 90, DataGridViewAutoSizeColumnMode.None);
        SetColumn(grid, "備註", 180, DataGridViewAutoSizeColumnMode.Fill);

        if (grid.Columns.Contains("金額"))
        {
            grid.Columns["金額"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            grid.Columns["金額"].DefaultCellStyle.Format = "N0";
        }
    }

    private static int SafeInt(DataRow row, string columnName)
    {
        if (row.Table.Columns.Contains(columnName) && int.TryParse(Convert.ToString(row[columnName]), out var value)) return value;
        return 0;
    }

    private static void SetColumn(DataGridView grid, string name, int width, DataGridViewAutoSizeColumnMode mode)
    {
        if (!grid.Columns.Contains(name)) return;
        grid.Columns[name].AutoSizeMode = mode;
        grid.Columns[name].MinimumWidth = width;
        if (mode == DataGridViewAutoSizeColumnMode.None) grid.Columns[name].Width = width;
    }
}

public sealed class WarmCategoryChart : Control
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DataTable Data { get; set; } = new();

    private static readonly Color[] BarColors =
    [
        Color.FromArgb(251, 146, 60),
        Color.FromArgb(245, 158, 11),
        Color.FromArgb(134, 239, 172),
        Color.FromArgb(147, 197, 253),
        Color.FromArgb(196, 181, 253),
        Color.FromArgb(252, 165, 165),
        Color.FromArgb(45, 212, 191)
    ];

    public WarmCategoryChart()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        Font = new Font("Microsoft JhengHei UI", 10);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.Clear(BackColor);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        if (Data.Rows.Count == 0)
        {
            TextRenderer.DrawText(e.Graphics, "目前沒有支出資料", new Font("Microsoft JhengHei UI", 12, FontStyle.Bold),
                new Rectangle(12, 24, Width - 24, 32), Color.FromArgb(100, 116, 139),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            return;
        }

        var rows = new List<(string Category, int Value)>();
        foreach (DataRow row in Data.Rows)
        {
            var name = Convert.ToString(row[0]) ?? "未分類";
            var value = 0;
            if (row.Table.Columns.Contains("Total")) int.TryParse(Convert.ToString(row["Total"]), out value);
            else if (row.ItemArray.Length > 1) int.TryParse(Convert.ToString(row[1]), out value);
            if (value > 0) rows.Add((name, value));
        }

        if (rows.Count == 0)
        {
            TextRenderer.DrawText(e.Graphics, "目前沒有支出資料", Font,
                new Rectangle(12, 24, Width - 24, 32), Color.FromArgb(100, 116, 139),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            return;
        }

        var total = rows.Sum(x => x.Value);
        var max = rows.Max(x => x.Value);
        var top = 12;
        var rowH = Math.Max(30, Math.Min(42, (Height - 24) / Math.Max(1, rows.Count)));
        var labelW = Math.Min(110, Math.Max(72, Width / 5));
        var amountW = 112;
        var barX = labelW + 16;
        var barW = Math.Max(40, Width - barX - amountW - 16);

        for (var i = 0; i < rows.Count; i++)
        {
            var y = top + i * rowH;
            var row = rows[i];
            var color = BarColors[i % BarColors.Length];

            TextRenderer.DrawText(e.Graphics, row.Category, new Font("Microsoft JhengHei UI", 9.8f, FontStyle.Bold),
                new Rectangle(0, y, labelW, rowH), Color.FromArgb(51, 65, 85),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            using var track = new SolidBrush(Color.FromArgb(255, 247, 237));
            using var fill = new SolidBrush(color);
            var trackRect = new Rectangle(barX, y + rowH / 2 - 6, barW, 12);
            var fillRect = new Rectangle(barX, y + rowH / 2 - 6, Math.Max(4, row.Value * barW / Math.Max(1, max)), 12);
            e.Graphics.FillRectangle(track, trackRect);
            e.Graphics.FillRectangle(fill, fillRect);

            TextRenderer.DrawText(e.Graphics, $"NT$ {row.Value:N0}", new Font("Microsoft JhengHei UI", 9.2f),
                new Rectangle(barX + barW + 10, y, amountW, rowH), Color.FromArgb(100, 116, 139),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }
}



public sealed class ExpenseControl : UserControl
{
    private readonly AppSession _session;
    private readonly DataGridView _grid = Ui.Grid();

    private readonly DateTimePicker _date = new()
    {
        Value = DateTime.Today,
        Width = 286,
        Height = 42,
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "yyyy/MM/dd"
    };

    private readonly DateTimePicker _monthPicker = new()
    {
        Value = DateTime.Today,
        Width = 170,
        Height = 34,
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "yyyy 年  M 月",
        ShowUpDown = true
    };

    private readonly DateTimePicker _dayPicker = new()
    {
        Value = DateTime.Today,
        Width = 210,
        Height = 34,
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "yyyy-MM-dd"
    };

    private readonly ComboBox _category = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 286, Height = 42 };
    private readonly NumericUpDown _amount = new()
    {
        Maximum = 10000000,
        Width = 286,
        Height = 50,
        ThousandsSeparator = true,
        Increment = 10,
        Font = new Font("Microsoft JhengHei UI", 18, FontStyle.Bold)
    };

    private readonly ComboBox _currency = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 86, Height = 36 };
    private readonly NumericUpDown _rateToTwd = new()
    {
        DecimalPlaces = 4,
        Minimum = 0.0001M,
        Maximum = 100000M,
        Increment = 0.1M,
        Value = 1M,
        Width = 102,
        Height = 36,
        ThousandsSeparator = true
    };
    private readonly Button _fetchRateButton = new();
    private readonly Label _convertedHint = new()
    {
        AutoSize = false,
        Width = 330,
        Height = 36,
        ForeColor = Color.FromArgb(100, 116, 139),
        Font = new Font("Microsoft JhengHei UI", 9),
        TextAlign = ContentAlignment.MiddleLeft
    };

    private readonly TextBox _note = new() { Width = 286, Height = 42, PlaceholderText = "例如：午餐、捷運、教材" };

    private readonly TextBox _keyword = new() { Width = 220, Height = 36, PlaceholderText = "搜尋備註" };
    private readonly ComboBox _categoryFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 122, Height = 36 };

    private readonly Button _incomeBtn = new();
    private readonly Button _expenseBtn = new();
    private readonly Button _detailAllBtn = new();
    private readonly Button _detailIncomeBtn = new();
    private readonly Button _detailExpenseBtn = new();
    private readonly Button _monthScopeBtn = new();
    private readonly Button _dayScopeBtn = new();
    private readonly Button _detailPrevPeriodBtn = new CuteRoundButton { CornerRadius = 18 };
    private readonly Button _detailNextPeriodBtn = new CuteRoundButton { CornerRadius = 18 };
    private readonly Button _detailTodayBtn = new CuteRoundButton { CornerRadius = 18 };
    private readonly Button _detailPeriodButton = new CuteRoundButton { CornerRadius = 22 };
    private readonly Label _detailPeriodHint = new()
    {
        AutoSize = false,
        Width = 330,
        Height = 34,
        Font = new Font("Microsoft JhengHei UI", 9),
        ForeColor = Color.FromArgb(100, 116, 139),
        TextAlign = ContentAlignment.MiddleLeft
    };

    private readonly FlowLayoutPanel _quickCategories = new()
    {
        Dock = DockStyle.Fill,
        WrapContents = true,
        AutoScroll = true,
        Padding = new Padding(0, 4, 0, 0),
        BackColor = Color.White
    };

    private readonly MoneyCompositionDonut _moneyDonut = new() { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(0) };
    private readonly ExpenseCategoryBarList _categoryChart = new() { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(0) };
    private readonly AnnualIncomeExpenseChart _annualChart = new() { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(0) };
    private readonly ExpenseCategoryBarList _annualCategoryChart = new() { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(0) };
    private readonly AnnualExpensePieChart _annualCategoryPie = new() { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(0) };
    private readonly AnnualFundDonut _annualFundDonut = new() { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(0) };
    private readonly DataGridView _annualGrid = Ui.Grid();
    private readonly DateTimePicker _assetStartPicker = new()
    {
        Width = 172,
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "yyyy 年 M 月",
        ShowUpDown = true
    };
    private readonly DateTimePicker _assetEndPicker = new()
    {
        Width = 172,
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "yyyy 年 M 月",
        ShowUpDown = true
    };
    private readonly Label _assetRangeLabel = new()
    {
        AutoSize = false,
        Dock = DockStyle.Fill,
        Font = new Font("Microsoft JhengHei UI", 10.5f, FontStyle.Bold),
        ForeColor = Color.FromArgb(67, 56, 202),
        TextAlign = ContentAlignment.MiddleLeft
    };
    private readonly FlowLayoutPanel _assetSummaryCards = new()
    {
        Dock = DockStyle.Fill,
        WrapContents = false,
        AutoScroll = false,
        BackColor = Color.White,
        Padding = new Padding(0)
    };
    private readonly SavingsAssetDonut _assetDonut = new() { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(0) };
    private readonly SavingsTrendChart _assetTrendChart = new() { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(0) };
    private readonly DataGridView _assetGrid = Ui.Grid();
    private readonly Label _assetInsightLabel = new()
    {
        AutoSize = true,
        Dock = DockStyle.Top,
        Font = new Font("Microsoft JhengHei UI", 10.5f),
        ForeColor = Color.FromArgb(51, 65, 85),
        Padding = new Padding(14),
        BackColor = Color.FromArgb(248, 250, 252)
    };
    private readonly FlowLayoutPanel _annualSummaryCards = new()
    {
        Dock = DockStyle.Fill,
        WrapContents = false,
        AutoScroll = true,
        BackColor = Color.White,
        Padding = new Padding(0)
    };
    private readonly DateTimePicker _annualStartPicker = new()
    {
        Width = 172,
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "yyyy 年 M 月",
        ShowUpDown = true
    };
    private readonly DateTimePicker _annualEndPicker = new()
    {
        Width = 172,
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "yyyy 年 M 月",
        ShowUpDown = true
    };
    private readonly Label _annualRangeLabel = new()
    {
        AutoSize = false,
        Dock = DockStyle.Fill,
        Font = new Font("Microsoft JhengHei UI", 11, FontStyle.Bold),
        ForeColor = Color.FromArgb(30, 64, 175),
        TextAlign = ContentAlignment.MiddleLeft
    };
    private readonly Label _annualInsightLabel = new()
    {
        AutoSize = false,
        Dock = DockStyle.Fill,
        Font = new Font("Microsoft JhengHei UI", 10.5f),
        ForeColor = Color.FromArgb(51, 65, 85),
        Padding = new Padding(12),
        BackColor = Color.FromArgb(248, 250, 252)
    };
    private readonly FlowLayoutPanel _summaryCards = new()
    {
        Dock = DockStyle.Fill,
        WrapContents = false,
        AutoScroll = false,
        BackColor = Color.White,
        Padding = new Padding(0)
    };

    private readonly Label _monthTitle = new()
    {
        AutoSize = false,
        Dock = DockStyle.Fill,
        Font = new Font("Microsoft JhengHei UI", 22, FontStyle.Bold),
        ForeColor = Color.FromArgb(15, 23, 42),
        TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(2, 0, 0, 2),
        UseCompatibleTextRendering = true
    };

    private readonly Label _statusLine = new()
    {
        AutoSize = false,
        Dock = DockStyle.Fill,
        Font = new Font("Microsoft JhengHei UI", 10),
        ForeColor = Color.FromArgb(100, 116, 139),
        TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(3, 0, 0, 0),
        AutoEllipsis = true
    };

    private readonly Label _selectionHint = new()
    {
        AutoSize = false,
        Dock = DockStyle.Fill,
        Font = new Font("Microsoft JhengHei UI", 9),
        ForeColor = Color.FromArgb(100, 116, 139),
        TextAlign = ContentAlignment.MiddleLeft
    };

    private string _inputType = "Expense";
    private string _detailType = "All";
    private string _timeScope = "Month";
    private bool _isLoading;
    private bool _uiReady;
    private TabControl? _rightTabs;
    private readonly System.Windows.Forms.Timer _monthSwitchTimer = new() { Interval = 90 };

    private static readonly string[] ExpenseCategories = ["餐飲", "交通", "娛樂", "學習", "住宿", "生活用品", "醫療", "家庭", "孩子教育", "其他"];
    private static readonly string[] IncomeCategories = ["生活費", "打工", "獎學金", "薪水", "零用錢", "其他"];
    private static readonly string[] SavingsAssetTypes = ["活存", "定存", "緊急預備金", "ETF", "基金", "股票", "其他"];

    public ExpenseControl(AppSession session)
    {
        _session = session;
        Font = new Font("Microsoft JhengHei UI", 10);
        BackColor = Color.FromArgb(248, 250, 252);
        UiSmooth.Enable(this);
        UiSmooth.Enable(_grid);
        UiSmooth.Enable(_assetGrid);
        UiSmooth.Enable(_annualGrid);
        _monthSwitchTimer.Tick += (_, _) =>
        {
            _monthSwitchTimer.Stop();
            if (!_isLoading) LoadData();
        };

        ConfigureTypeButton(_expenseBtn, "💸 支出");
        ConfigureTypeButton(_incomeBtn, "💰 收入");
        _expenseBtn.Click += (_, _) => SetInputType("Expense");
        _incomeBtn.Click += (_, _) => SetInputType("Income");

        ConfigureCurrencyControls();
        ConfigureAnnualRangeControls();
        ConfigureAssetRangeControls();

        ConfigureSegmentButton(_detailAllBtn, "全部");
        ConfigureSegmentButton(_detailExpenseBtn, "支出");
        ConfigureSegmentButton(_detailIncomeBtn, "收入");
        _detailAllBtn.Click += (_, _) => SetDetailType("All");
        _detailExpenseBtn.Click += (_, _) => SetDetailType("Expense");
        _detailIncomeBtn.Click += (_, _) => SetDetailType("Income");

        ConfigureSegmentButton(_monthScopeBtn, "本月明細");
        ConfigureSegmentButton(_dayScopeBtn, "當日明細");
        _monthScopeBtn.Click += (_, _) => SetTimeScope("Month");
        _dayScopeBtn.Click += (_, _) => SetTimeScope("Day");
        ConfigureDetailDateNavigatorControls();

        _categoryFilter.Items.Add("全部");
        foreach (var c in ExpenseCategories.Concat(IncomeCategories).Distinct()) _categoryFilter.Items.Add(c);
        _categoryFilter.SelectedIndex = 0;
        _categoryFilter.SelectedIndexChanged += (_, _) =>
        {
            if (_isLoading) return;
            LoadData();
        };

        _monthPicker.ValueChanged += (_, _) =>
        {
            if (_isLoading) return;
            QueueSmoothLoadData();
        };
        _dayPicker.ValueChanged += (_, _) =>
        {
            if (_isLoading) return;
            if (_timeScope == "Day") QueueSmoothLoadData();
        };

        _grid.SelectionChanged += (_, _) => FillFromGrid();
        _grid.CellDoubleClick += Grid_CellDoubleClick;
        _grid.DataBindingComplete += (_, _) => FormatExpenseGrid();
        _grid.CellFormatting += Grid_CellFormatting;
        _grid.RowPostPaint += Grid_RowPostPaint;

        EnsureFinanceDemoData2024ToNow();

        // 初始化時不要讓 SetDetailType / SetTimeScope 提前呼叫 LoadData。
        // 上一版在 UI 尚未建好前就刷新年度 / 存款分析，切到「記帳管理」時容易出現 NullReference。
        _isLoading = true;
        try
        {
            SetInputType("Expense");
            _detailType = "All";
            _timeScope = "Month";
            RefreshDetailButtons();
        }
        finally
        {
            _isLoading = false;
        }

        Controls.Add(Page.Shell(
            "新手提示：左側快速記帳；右側總覽、明細、年度分析、存款分析分開。明細可切本月/當日；年度與存款預設從 2024/06 看到目前月份。",
            BuildBody()));

        _uiReady = true;
        LoadData();
    }

    private Control BuildBody()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(18),
            BackColor = Color.FromArgb(248, 250, 252)
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 132));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.Controls.Add(BuildMonthHeader(), 0, 0);
        root.Controls.Add(BuildWorkspace(), 0, 1);
        return root;
    }

    private Control BuildMonthHeader()
    {
        var card = Card(new Padding(22, 12, 18, 12), new Padding(0, 0, 0, 14));
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.White
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 500));

        var info = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.White
        };
        info.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        info.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        info.Controls.Add(_monthTitle, 0, 0);
        info.Controls.Add(_statusLine, 0, 1);

        var prev = NavButton("上月");
        var today = NavButton("本月");
        var next = NavButton("下月");
        var addEntry = HeaderPrimaryButton("＋ 新增");
        prev.Click += (_, _) => _monthPicker.Value = _monthPicker.Value.AddMonths(-1);
        today.Click += (_, _) => _monthPicker.Value = DateTime.Today;
        next.Click += (_, _) => _monthPicker.Value = _monthPicker.Value.AddMonths(1);
        addEntry.Click += (_, _) => PrepareNewExpenseEntry();

        _monthPicker.Width = 148;
        _monthPicker.Height = 34;
        _monthPicker.Margin = new Padding(6, 8, 6, 0);

        var tools = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 5,
            RowCount = 1,
            BackColor = Color.White,
            Padding = new Padding(0, 16, 0, 0),
            Margin = new Padding(0)
        };
        tools.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 68));
        tools.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 156));
        tools.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 68));
        tools.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 68));
        tools.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
        tools.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));

        tools.Controls.Add(prev, 0, 0);
        tools.Controls.Add(_monthPicker, 1, 0);
        tools.Controls.Add(next, 2, 0);
        tools.Controls.Add(today, 3, 0);
        tools.Controls.Add(addEntry, 4, 0);

        layout.Controls.Add(info, 0, 0);
        layout.Controls.Add(tools, 1, 0);
        card.Controls.Add(layout);
        return card;
    }

    private Control BuildWorkspace()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.FromArgb(248, 250, 252),
            Padding = new Padding(0)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 420));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var left = BuildQuickEntryCard();
        left.Dock = DockStyle.Fill;
        left.Margin = new Padding(0, 0, 14, 0);

        var right = BuildRightTabs();
        right.Dock = DockStyle.Fill;
        right.Margin = new Padding(0);

        layout.Controls.Add(left, 0, 0);
        layout.Controls.Add(right, 1, 0);
        return layout;
    }

    private Control BuildQuickEntryCard()
    {
        var card = Card(new Padding(22), new Padding(0));
        var panel = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.White };
        var content = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Color.White,
            Padding = new Padding(0),
            Width = 338
        };

        content.Controls.Add(SectionTitle("快速記帳", "先選收入/支出，再填日期、分類與金額。", 330));
        content.Controls.Add(BuildTypeToggle());
        content.Controls.Add(InputField("日期", _date));
        content.Controls.Add(InputField("分類", _category));
        content.Controls.Add(InputField("金額", _amount));
        content.Controls.Add(CurrencySection());
        content.Controls.Add(InputField("備註", _note));
        content.Controls.Add(QuickAmountSection());
        content.Controls.Add(QuickCategorySection());
        content.Controls.Add(ActionButtonSection());
        _selectionHint.Text = "提示：明細點一下會帶入左側；點兩下可直接修改。";
        _selectionHint.Width = 330;
        _selectionHint.Height = 34;
        _selectionHint.Margin = new Padding(0, 8, 0, 0);
        content.Controls.Add(_selectionHint);

        panel.Controls.Add(content);
        card.Controls.Add(panel);
        return card;
    }

    private Control BuildTypeToggle()
    {
        var row = new TableLayoutPanel { Width = 330, Height = 60, ColumnCount = 2, RowCount = 1, BackColor = Color.White, Margin = new Padding(0, 12, 0, 16) };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        row.Controls.Add(_expenseBtn, 0, 0);
        row.Controls.Add(_incomeBtn, 1, 0);
        return row;
    }

    private Control InputField(string caption, Control input)
    {
        input.Width = 306;
        input.Margin = new Padding(0);
        var box = new Panel { Width = 330, Height = caption.Contains("金額") ? 92 : 82, BackColor = Color.White, Margin = new Padding(0, 0, 0, 12) };
        var label = new Label
        {
            Text = caption,
            Dock = DockStyle.Top,
            Height = 26,
            Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold),
            ForeColor = Color.FromArgb(51, 65, 85)
        };
        input.Top = 32;
        input.Left = 0;
        box.Controls.Add(input);
        box.Controls.Add(label);
        return box;
    }

    private Control QuickAmountSection()
    {
        var box = new Panel { Width = 330, Height = 118, BackColor = Color.White, Margin = new Padding(0, 2, 0, 14) };
        box.Controls.Add(new Label
        {
            Text = "常用金額",
            Dock = DockStyle.Top,
            Height = 28,
            Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold),
            ForeColor = Color.FromArgb(51, 65, 85)
        });
        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 88,
            WrapContents = true,
            BackColor = Color.White,
            Padding = new Padding(0, 4, 0, 0)
        };
        foreach (var pair in new[] { ("50", 50), ("100", 100), ("300", 300), ("500", 500), ("1000", 1000), ("5000", 5000) })
        {
            flow.Controls.Add(QuickAmountButton(pair.Item1, pair.Item2));
        }
        box.Controls.Add(flow);
        return box;
    }

    private Control QuickCategorySection()
    {
        var box = new Panel { Width = 330, Height = 156, BackColor = Color.White, Margin = new Padding(0, 0, 0, 14) };
        box.Controls.Add(new Label
        {
            Text = "常用分類",
            Dock = DockStyle.Top,
            Height = 28,
            Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold),
            ForeColor = Color.FromArgb(51, 65, 85)
        });
        _quickCategories.Dock = DockStyle.Bottom;
        _quickCategories.Height = 124;
        _quickCategories.Width = 330;
        box.Controls.Add(_quickCategories);
        return box;
    }

    private Control ActionButtonSection()
    {
        var buttons = new TableLayoutPanel { Width = 330, Height = 116, ColumnCount = 2, RowCount = 2, BackColor = Color.White, Margin = new Padding(0, 2, 0, 0) };
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        buttons.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        buttons.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        var add = PrimaryButton("＋ 新增");
        var update = SecondaryActionButton("修改");
        var del = SecondaryActionButton("刪除");
        var clear = SecondaryActionButton("清空");
        add.Click += (_, _) => Add();
        update.Click += (_, _) => UpdateExpense();
        del.Click += (_, _) => Delete();
        clear.Click += (_, _) => ClearForm();

        buttons.Controls.Add(add, 0, 0);
        buttons.Controls.Add(update, 1, 0);
        buttons.Controls.Add(del, 0, 1);
        buttons.Controls.Add(clear, 1, 1);
        return buttons;
    }

    private Control BuildRightTabs()
    {
        var tabs = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 11, FontStyle.Bold),
            Padding = new Point(18, 8)
        };
        _rightTabs = tabs;
        UiSmooth.Enable(tabs);
        var overview = new TabPage("總覽") { BackColor = Color.FromArgb(248, 250, 252), Padding = new Padding(0) };
        var details = new TabPage("明細") { BackColor = Color.FromArgb(248, 250, 252), Padding = new Padding(0) };
        var annual = new TabPage("年度分析") { BackColor = Color.FromArgb(248, 250, 252), Padding = new Padding(0) };
        var assets = new TabPage("存款分析") { BackColor = Color.FromArgb(248, 250, 252), Padding = new Padding(0) };
        overview.Controls.Add(BuildOverviewPage());
        details.Controls.Add(BuildDetailsPage());
        annual.Controls.Add(BuildAnnualAnalysisPage());
        assets.Controls.Add(BuildSavingsAnalysisPage());
        tabs.TabPages.Add(overview);
        tabs.TabPages.Add(details);
        tabs.TabPages.Add(annual);
        tabs.TabPages.Add(assets);
        tabs.SelectedIndexChanged += (_, _) =>
        {
            if (!_uiReady || _isLoading) return;
            UiSmooth.Run(tabs, () =>
            {
                if (tabs.SelectedTab == details) LoadData();
                else if (tabs.SelectedTab == annual) RefreshAnnualAnalysis();
                else if (tabs.SelectedTab == assets) RefreshSavingsAnalysis();
            });
        };
        return tabs;
    }

    private Control BuildOverviewPage()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(0, 14, 0, 0),
            BackColor = Color.FromArgb(248, 250, 252)
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 54));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 46));

        root.Controls.Add(BuildSummaryStrip(), 0, 0);
        root.Controls.Add(OverviewCard("資金組成", "收入、支出、剩餘比例一次看清楚。", _moneyDonut), 0, 1);
        root.Controls.Add(OverviewCard("支出分類", "快速看出本月錢主要花在哪裡。", _categoryChart), 0, 2);
        return root;
    }

    private Control BuildAnnualAnalysisPage()
    {
        var scroll = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Color.FromArgb(248, 250, 252),
            Padding = new Padding(0, 12, 0, 16)
        };

        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = Color.FromArgb(248, 250, 252),
            Padding = new Padding(0),
            MinimumSize = new Size(960, 0)
        };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 156));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 118));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 430));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 450));

        // 讓年度分析在視窗縮放時跟著撐滿寬度，避免右邊卡片被吃掉或產生奇怪留白。
        scroll.Resize += (_, _) =>
        {
            content.Width = Math.Max(960, scroll.ClientSize.Width - 4);
            ResizeAnnualSummaryCards();
        };

        content.Controls.Add(BuildAnnualRangeCard(), 0, 0);
        content.Controls.Add(BuildAnnualSummaryStrip(), 0, 1);

        var charts = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.FromArgb(248, 250, 252),
            Margin = new Padding(0, 0, 0, 14)
        };
        charts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        charts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        charts.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        charts.Controls.Add(OverviewCard("年度資金圓形圖", "收入、支出、結餘比例。", _annualFundDonut), 0, 0);
        charts.Controls.Add(OverviewCard("支出分類圓餅圖", "這段期間主要花在哪些分類。", _annualCategoryPie), 1, 0);
        content.Controls.Add(charts, 0, 2);

        var bottom = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.FromArgb(248, 250, 252),
            Margin = new Padding(0)
        };
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        bottom.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        bottom.Controls.Add(BuildAnnualMonthTableCard(), 0, 0);
        bottom.Controls.Add(BuildAnnualInsightCard(), 1, 0);
        content.Controls.Add(bottom, 0, 3);

        scroll.Controls.Add(content);
        return scroll;
    }


    private Control BuildSavingsAnalysisPage()
    {
        var scroll = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Color.FromArgb(248, 250, 252),
            Padding = new Padding(0, 12, 0, 16)
        };

        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = Color.FromArgb(248, 250, 252),
            Padding = new Padding(0),
            MinimumSize = new Size(1040, 0)
        };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 124));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 390));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 440));

        scroll.Resize += (_, _) =>
        {
            content.Width = Math.Max(1040, scroll.ClientSize.Width - 4);
            ResizeAssetSummaryCards();
        };

        content.Controls.Add(BuildSavingsRangeCard(), 0, 0);
        content.Controls.Add(BuildSavingsSummaryStrip(), 0, 1);

        var charts = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.FromArgb(248, 250, 252),
            Margin = new Padding(0, 0, 0, 14)
        };
        charts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        charts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        charts.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        charts.Controls.Add(OverviewCard("存款成長趨勢", "從 2024/06 到目前月份，觀察資產累積速度。", _assetTrendChart), 0, 0);
        charts.Controls.Add(OverviewCard("目前資產配置", "活存、定存、股票、基金與 ETF 比例。", _assetDonut), 1, 0);
        content.Controls.Add(charts, 0, 2);

        var bottom = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.FromArgb(248, 250, 252),
            Margin = new Padding(0)
        };
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        bottom.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        bottom.Controls.Add(BuildSavingsAssetTableCard(), 0, 0);
        bottom.Controls.Add(BuildSavingsInsightCard(), 1, 0);
        content.Controls.Add(bottom, 0, 3);

        scroll.Controls.Add(content);
        return scroll;
    }

    private Control BuildSavingsRangeCard()
    {
        var card = Card(new Padding(22, 12, 22, 12), new Padding(0, 0, 0, 12));
        card.MinimumSize = new Size(0, 136);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Color.White
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var title = new Label
        {
            Text = "目前存款分析",
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 14, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42),
            TextAlign = ContentAlignment.MiddleLeft
        };

        var apply = PrimaryButton("套用分析");
        apply.Width = 116;
        apply.Height = 36;
        apply.Dock = DockStyle.None;
        apply.Margin = new Padding(8, 2, 0, 2);
        apply.Click += (_, _) => RefreshSavingsAnalysis();

        var fullRange = SecondaryActionButton("2024/06 至今");
        fullRange.Width = 132;
        fullRange.Height = 36;
        fullRange.Dock = DockStyle.None;
        fullRange.Margin = new Padding(8, 2, 0, 2);
        fullRange.Click += (_, _) =>
        {
            _assetStartPicker.Value = DemoStartMonth();
            _assetEndPicker.Value = DemoEndMonth();
            RefreshSavingsAnalysis();
        };

        var last12 = SecondaryActionButton("最近一年");
        last12.Width = 116;
        last12.Height = 36;
        last12.Dock = DockStyle.None;
        last12.Margin = new Padding(8, 2, 0, 2);
        last12.Click += (_, _) =>
        {
            var endMonth = DemoEndMonth();
            _assetStartPicker.Value = endMonth.AddMonths(-11);
            _assetEndPicker.Value = endMonth;
            RefreshSavingsAnalysis();
        };

        _assetStartPicker.Margin = new Padding(0, 2, 0, 2);
        _assetEndPicker.Margin = new Padding(0, 2, 0, 2);

        var controls = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoScroll = false,
            BackColor = Color.White,
            Padding = new Padding(0, 4, 0, 0)
        };
        controls.Controls.Add(new Label
        {
            Text = "分析區間",
            Width = 92,
            Height = 36,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Microsoft JhengHei UI", 10.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(51, 65, 85),
            Margin = new Padding(0, 2, 4, 2)
        });
        controls.Controls.Add(_assetStartPicker);
        controls.Controls.Add(new Label
        {
            Text = "～",
            Width = 28,
            Height = 36,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Microsoft JhengHei UI", 11, FontStyle.Bold),
            ForeColor = Color.FromArgb(71, 85, 105),
            Margin = new Padding(2)
        });
        controls.Controls.Add(_assetEndPicker);
        controls.Controls.Add(fullRange);
        controls.Controls.Add(last12);
        controls.Controls.Add(apply);

        _assetRangeLabel.AutoEllipsis = true;
        _assetRangeLabel.Padding = new Padding(0, 4, 0, 0);

        layout.Controls.Add(title, 0, 0);
        layout.Controls.Add(controls, 0, 1);
        layout.Controls.Add(_assetRangeLabel, 0, 2);
        card.Controls.Add(layout);
        return card;
    }

    private Control BuildSavingsSummaryStrip()
    {
        var card = Card(new Padding(18, 14, 18, 14), new Padding(0, 0, 0, 14));
        _assetSummaryCards.WrapContents = false;
        _assetSummaryCards.Dock = DockStyle.Fill;
        _assetSummaryCards.AutoScroll = false;
        _assetSummaryCards.Padding = new Padding(0);
        _assetSummaryCards.BackColor = Color.White;
        card.Controls.Add(_assetSummaryCards);
        return card;
    }

    private Control BuildSavingsAssetTableCard()
    {
        var card = Card(new Padding(18), new Padding(0, 0, 14, 0));
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.White
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 330));

        header.Controls.Add(SectionTitle("目前資產明細", "未實現損益＝目前金額－投入成本；要調整請選取資料後按「修改」。", 760), 0, 0);

        var add = HeaderPrimaryButton("＋ 新增資產");
        add.Width = 126;
        add.Height = 34;
        add.Click += (_, _) => OpenSavingsAssetEditor(isNew: true);

        var edit = SecondaryActionButton("修改");
        edit.Width = 78;
        edit.Height = 34;
        edit.Dock = DockStyle.None;
        edit.Margin = new Padding(8, 0, 0, 0);
        edit.Click += (_, _) => OpenSavingsAssetEditor(isNew: false);

        var delete = SecondaryActionButton("刪除");
        delete.Width = 78;
        delete.Height = 34;
        delete.Dock = DockStyle.None;
        delete.Margin = new Padding(8, 0, 0, 0);
        delete.Click += (_, _) => DeleteSelectedSavingsAsset();

        var tools = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            AutoScroll = false,
            BackColor = Color.White,
            Padding = new Padding(0, 14, 0, 0)
        };
        tools.Controls.Add(delete);
        tools.Controls.Add(edit);
        tools.Controls.Add(add);
        header.Controls.Add(tools, 1, 0);
        layout.Controls.Add(header, 0, 0);

        _assetGrid.Dock = DockStyle.Fill;
        _assetGrid.BorderStyle = BorderStyle.None;
        _assetGrid.BackgroundColor = Color.White;
        _assetGrid.RowHeadersVisible = false;
        _assetGrid.AllowUserToAddRows = false;
        _assetGrid.AllowUserToDeleteRows = false;
        _assetGrid.ReadOnly = true;
        _assetGrid.MultiSelect = false;
        _assetGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _assetGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _assetGrid.RowTemplate.Height = 38;
        _assetGrid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0) OpenSavingsAssetEditor(isNew: false);
        };
        layout.Controls.Add(_assetGrid, 0, 1);

        card.Controls.Add(layout);
        return card;
    }

    private Control BuildSavingsInsightCard()
    {
        var card = Card(new Padding(18), new Padding(0));
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(SectionTitle("存款分析重點", "自動整理資產成長、配置比例與建議。", 540), 0, 0);

        var scroll = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Color.FromArgb(248, 250, 252),
            Padding = new Padding(0)
        };
        _assetInsightLabel.Dock = DockStyle.Top;
        _assetInsightLabel.AutoSize = true;
        _assetInsightLabel.Padding = new Padding(14);
        _assetInsightLabel.BackColor = Color.FromArgb(248, 250, 252);
        scroll.Resize += (_, _) => _assetInsightLabel.MaximumSize = new Size(Math.Max(120, scroll.ClientSize.Width - 24), 0);
        scroll.Controls.Add(_assetInsightLabel);

        layout.Controls.Add(scroll, 0, 1);
        card.Controls.Add(layout);
        return card;
    }

    private Control BuildAnnualRangeCard()
    {
        var card = Card(new Padding(22, 12, 22, 12), new Padding(0, 0, 0, 12));
        card.MinimumSize = new Size(0, 140);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Color.White
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var title = new Label
        {
            Text = "年度收支分析",
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 14, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42),
            TextAlign = ContentAlignment.MiddleLeft
        };

        var apply = PrimaryButton("套用分析");
        apply.Width = 116;
        apply.Height = 36;
        apply.Dock = DockStyle.None;
        apply.Margin = new Padding(8, 2, 0, 2);
        apply.Click += (_, _) => RefreshAnnualAnalysis();

        var last12 = SecondaryActionButton("最近一年");
        last12.Width = 116;
        last12.Height = 36;
        last12.Dock = DockStyle.None;
        last12.Margin = new Padding(8, 2, 0, 2);
        last12.Click += (_, _) =>
        {
            var endMonth = new DateTime(_monthPicker.Value.Year, _monthPicker.Value.Month, 1);
            _annualStartPicker.Value = endMonth.AddMonths(-11);
            _annualEndPicker.Value = endMonth;
            RefreshAnnualAnalysis();
        };

        _annualStartPicker.Margin = new Padding(0, 2, 0, 2);
        _annualEndPicker.Margin = new Padding(0, 2, 0, 2);

        var controls = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoScroll = false,
            BackColor = Color.White,
            Padding = new Padding(0, 4, 0, 0)
        };
        controls.Controls.Add(new Label
        {
            Text = "分析區間",
            Width = 92,
            Height = 36,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Microsoft JhengHei UI", 10.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(51, 65, 85),
            Margin = new Padding(0, 2, 4, 2)
        });
        controls.Controls.Add(_annualStartPicker);
        controls.Controls.Add(new Label
        {
            Text = "～",
            Width = 28,
            Height = 36,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Microsoft JhengHei UI", 11, FontStyle.Bold),
            ForeColor = Color.FromArgb(71, 85, 105),
            Margin = new Padding(2, 2, 2, 2)
        });
        controls.Controls.Add(_annualEndPicker);
        controls.Controls.Add(last12);
        controls.Controls.Add(apply);

        _annualRangeLabel.Dock = DockStyle.Fill;
        _annualRangeLabel.Font = new Font("Microsoft JhengHei UI", 10.5f, FontStyle.Bold);
        _annualRangeLabel.ForeColor = Color.FromArgb(30, 64, 175);
        _annualRangeLabel.TextAlign = ContentAlignment.MiddleLeft;
        _annualRangeLabel.AutoEllipsis = true;
        _annualRangeLabel.Padding = new Padding(0, 4, 0, 0);

        layout.Controls.Add(title, 0, 0);
        layout.Controls.Add(controls, 0, 1);
        layout.Controls.Add(_annualRangeLabel, 0, 2);
        card.Controls.Add(layout);
        return card;
    }


    private Control BuildAnnualSummaryStrip()
    {
        var card = Card(new Padding(18, 12, 18, 12), new Padding(0, 0, 0, 12));
        _annualSummaryCards.WrapContents = false;
        _annualSummaryCards.Dock = DockStyle.Fill;
        _annualSummaryCards.AutoScroll = false;
        _annualSummaryCards.Padding = new Padding(0);
        _annualSummaryCards.Margin = new Padding(0);
        _annualSummaryCards.BackColor = Color.White;
        _annualSummaryCards.Resize += (_, _) => ResizeAnnualSummaryCards();
        card.Controls.Add(_annualSummaryCards);
        return card;
    }

    private void ResizeAnnualSummaryCards()
    {
        if (_annualSummaryCards.IsDisposed || _annualSummaryCards.Controls.Count == 0) return;

        var count = _annualSummaryCards.Controls.Count;
        var gap = 12;
        var availableWidth = Math.Max(720, _annualSummaryCards.ClientSize.Width);
        var cardWidth = Math.Max(160, (availableWidth - gap * (count - 1)) / count);
        var cardHeight = Math.Max(78, _annualSummaryCards.ClientSize.Height - 2);

        foreach (Control control in _annualSummaryCards.Controls)
        {
            control.Width = cardWidth;
            control.Height = cardHeight;
            control.Margin = new Padding(0, 0, gap, 0);
        }
    }

    private Control BuildAnnualMonthTableCard()
    {
        var card = Card(new Padding(18), new Padding(0, 0, 12, 0));
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(SectionTitle("月份明細表", "每個月的收入、支出、結餘與支出率，方便比較。", 760), 0, 0);

        _annualGrid.Dock = DockStyle.Fill;
        _annualGrid.BorderStyle = BorderStyle.None;
        _annualGrid.BackgroundColor = Color.White;
        _annualGrid.RowHeadersVisible = false;
        _annualGrid.AllowUserToAddRows = false;
        _annualGrid.AllowUserToDeleteRows = false;
        _annualGrid.ReadOnly = true;
        _annualGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _annualGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _annualGrid.RowTemplate.Height = 36;
        _annualGrid.ScrollBars = ScrollBars.Vertical;
        layout.Controls.Add(_annualGrid, 0, 1);

        card.Controls.Add(layout);
        return card;
    }


    private Control BuildAnnualInsightCard()
    {
        var card = Card(new Padding(18), new Padding(0));
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(SectionTitle("分析重點", "系統自動整理最高月份、最大分類與整體狀態。", 540), 0, 0);

        var scroll = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Color.FromArgb(248, 250, 252),
            Padding = new Padding(0)
        };
        _annualInsightLabel.AutoSize = true;
        _annualInsightLabel.Dock = DockStyle.Top;
        _annualInsightLabel.Padding = new Padding(14);
        _annualInsightLabel.Font = new Font("Microsoft JhengHei UI", 10.2f);
        _annualInsightLabel.BackColor = Color.FromArgb(248, 250, 252);
        scroll.Resize += (_, _) => _annualInsightLabel.MaximumSize = new Size(Math.Max(120, scroll.ClientSize.Width - 24), 0);
        scroll.Controls.Add(_annualInsightLabel);

        layout.Controls.Add(scroll, 0, 1);
        card.Controls.Add(layout);
        return card;
    }


    private Control BuildSummaryStrip()
    {
        var card = Card(new Padding(18), new Padding(0, 0, 0, 14));
        _summaryCards.WrapContents = false;
        _summaryCards.Height = 100;
        _summaryCards.Dock = DockStyle.Fill;
        card.Controls.Add(_summaryCards);
        return card;
    }

    private Control OverviewCard(string title, string hint, Control body)
    {
        var card = Card(new Padding(20), new Padding(0, 0, 0, 14));
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(SectionTitle(title, hint, 900), 0, 0);
        layout.Controls.Add(body, 0, 1);
        card.Controls.Add(layout);
        return card;
    }

    private Control BuildDetailsPage()
    {
        var card = Card(new Padding(18), new Padding(0, 14, 0, 0));
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.White };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 192));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        layout.Controls.Add(SectionTitle("記帳明細", "日期做成一整塊 App 風格切換卡；中間日期可直接開啟日曆，左右可快速換月 / 換日。", 900), 0, 0);
        layout.Controls.Add(BuildFilterArea(), 0, 1);

        _grid.Dock = DockStyle.Fill;
        _grid.BorderStyle = BorderStyle.None;
        _grid.BackgroundColor = Color.White;
        _grid.RowHeadersVisible = false;
        layout.Controls.Add(_grid, 0, 2);
        card.Controls.Add(layout);
        return card;
    }

    private Control BuildFilterArea()
    {
        var area = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Color.White,
            Padding = new Padding(0, 8, 0, 6)
        };
        area.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        area.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        area.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));

        area.Controls.Add(BuildDetailDateNavigator(), 0, 0);

        var row1 = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false,
            AutoScroll = false,
            BackColor = Color.White,
            Padding = new Padding(0, 2, 0, 0)
        };
        row1.Controls.AddRange(new Control[]
        {
            Caption("類型"), _detailAllBtn, _detailExpenseBtn, _detailIncomeBtn,
            new Label { Width = 20 },
            Caption("範圍"), _monthScopeBtn, _dayScopeBtn,
            _detailPeriodHint
        });

        var row2 = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false,
            AutoScroll = false,
            BackColor = Color.White,
            Padding = new Padding(0, 2, 0, 0)
        };
        var search = PrimaryButton("查詢");
        var reset = SecondaryActionButton("重設");
        search.Width = 92;
        reset.Width = 92;
        search.Height = 36;
        reset.Height = 36;
        search.Dock = DockStyle.None;
        reset.Dock = DockStyle.None;
        search.Margin = new Padding(8, 0, 0, 0);
        reset.Margin = new Padding(8, 0, 0, 0);
        search.Click += (_, _) => LoadData();
        reset.Click += (_, _) =>
        {
            _isLoading = true;
            try
            {
                _detailType = "All";
                _timeScope = "Month";
                _monthPicker.Value = DateTime.Today;
                _dayPicker.Value = DateTime.Today;
                _categoryFilter.SelectedIndex = 0;
                _keyword.Clear();
            }
            finally
            {
                _isLoading = false;
            }
            RefreshDetailButtons();
            LoadData();
        };
        row2.Controls.AddRange(new Control[]
        {
            Caption("分類"), _categoryFilter,
            Caption("備註"), _keyword,
            search, reset
        });

        area.Controls.Add(row1, 0, 1);
        area.Controls.Add(row2, 0, 2);
        return area;
    }

    private Control BuildDetailDateNavigator()
    {
        var card = new CutePanel
        {
            Dock = DockStyle.Fill,
            CornerRadius = 22,
            BorderColor = Color.FromArgb(253, 224, 71),
            BorderThickness = 2,
            BackColor = Color.FromArgb(255, 251, 235),
            Padding = new Padding(14, 10, 14, 10),
            Margin = new Padding(0, 0, 0, 8)
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 6,
            RowCount = 1,
            BackColor = Color.Transparent,
            Padding = new Padding(0)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 190));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 310));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var titleBox = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.Transparent,
            Margin = new Padding(0, 0, 10, 0)
        };
        titleBox.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        titleBox.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        titleBox.Controls.Add(new Label
        {
            Text = "📅 日期切換",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Microsoft JhengHei UI", 12.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(39, 39, 42),
            BackColor = Color.Transparent
        }, 0, 0);
        titleBox.Controls.Add(new Label
        {
            Text = "每個月份都有小插圖\n同日資料像一張小卡片",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Microsoft JhengHei UI", 8.8f),
            ForeColor = Color.FromArgb(120, 113, 108),
            BackColor = Color.Transparent
        }, 0, 1);

        var hint = new Label
        {
            Text = "✨ 中間卡片可開日曆；收入/支出保留綠紅語意，同一天會用月份主色粗框圈成一塊。",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Microsoft JhengHei UI", 9.2f, FontStyle.Bold),
            ForeColor = Color.FromArgb(120, 113, 108),
            BackColor = Color.Transparent,
            Padding = new Padding(12, 0, 0, 0)
        };

        layout.Controls.Add(titleBox, 0, 0);
        layout.Controls.Add(_detailPrevPeriodBtn, 1, 0);
        layout.Controls.Add(_detailPeriodButton, 2, 0);
        layout.Controls.Add(_detailNextPeriodBtn, 3, 0);
        layout.Controls.Add(_detailTodayBtn, 4, 0);
        layout.Controls.Add(hint, 5, 0);

        card.Controls.Add(layout);
        RefreshDetailButtons();
        return card;
    }

    private void ConfigureDetailDateNavigatorControls()
    {
        ConfigureDetailNavButton(_detailPrevPeriodBtn, "◀ 上月", 104);
        ConfigureDetailNavButton(_detailNextPeriodBtn, "下月 ▶", 104);
        ConfigureDetailNavButton(_detailTodayBtn, "回今天", 90);

        _detailPeriodButton.Width = 300;
        _detailPeriodButton.Height = 56;
        _detailPeriodButton.Dock = DockStyle.Fill;
        _detailPeriodButton.Margin = new Padding(6, 0, 6, 0);
        _detailPeriodButton.FlatStyle = FlatStyle.Flat;
        _detailPeriodButton.BackColor = Color.FromArgb(253, 224, 71);
        _detailPeriodButton.ForeColor = Color.FromArgb(39, 39, 42);
        _detailPeriodButton.Font = new Font("Microsoft JhengHei UI", 15.5f, FontStyle.Bold);
        _detailPeriodButton.FlatAppearance.BorderSize = 0;
        _detailPeriodButton.UseVisualStyleBackColor = false;
        _detailPeriodButton.Cursor = Cursors.Hand;

        _detailPrevPeriodBtn.Click += (_, _) => MoveDetailPeriod(-1);
        _detailNextPeriodBtn.Click += (_, _) => MoveDetailPeriod(1);
        _detailTodayBtn.Click += (_, _) => JumpDetailToToday();
        _detailPeriodButton.Click += (_, _) => ShowDetailDateSelector();
    }

    private static void ConfigureDetailNavButton(Button button, string text, int width)
    {
        button.Text = text;
        button.Width = width;
        button.Height = 56;
        button.Dock = DockStyle.Fill;
        button.Margin = new Padding(4, 0, 4, 0);
        button.FlatStyle = FlatStyle.Flat;
        button.BackColor = Color.White;
        button.ForeColor = Color.FromArgb(39, 39, 42);
        button.Font = new Font("Microsoft JhengHei UI", 10.5f, FontStyle.Bold);
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.BorderColor = Color.FromArgb(253, 224, 71);
        button.UseVisualStyleBackColor = false;
        button.Cursor = Cursors.Hand;
    }

    private void MoveDetailPeriod(int delta)
    {
        if (_timeScope == "Day")
        {
            ApplyDetailPeriod(_dayPicker.Value.Date.AddDays(delta));
        }
        else
        {
            var currentMonth = new DateTime(_monthPicker.Value.Year, _monthPicker.Value.Month, 1);
            ApplyDetailPeriod(currentMonth.AddMonths(delta));
        }
    }

    private void JumpDetailToToday()
    {
        ApplyDetailPeriod(DateTime.Today);
    }

    private void ApplyDetailPeriod(DateTime date)
    {
        _isLoading = true;
        try
        {
            var safeDate = date.Date;
            _dayPicker.Value = safeDate;
            _monthPicker.Value = new DateTime(safeDate.Year, safeDate.Month, 1);
        }
        finally
        {
            _isLoading = false;
        }
        RefreshDetailButtons();
        LoadData();
    }

    private void ShowDetailDateSelector()
    {
        var drop = new ToolStripDropDown { Padding = Padding.Empty };
        var selectorDate = _timeScope == "Day" ? _dayPicker.Value.Date : _monthPicker.Value.Date;
        var selectorAccent = MonthAccentColor(selectorDate.Month);
        var panel = new CutePanel
        {
            Width = 330,
            Height = 306,
            Padding = new Padding(14),
            BackColor = MonthSoftColor(selectorDate.Month),
            BorderColor = selectorAccent,
            BorderThickness = 2,
            CornerRadius = 18
        };

        var title = new Label
        {
            Text = _timeScope == "Day"
                ? $"{MonthIllustration(_dayPicker.Value.Month)} 選擇日期"
                : $"{MonthIllustration(_monthPicker.Value.Month)} 選擇月份中的任一天",
            Dock = DockStyle.Top,
            Height = 30,
            Font = new Font("Microsoft JhengHei UI", 11, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42),
            TextAlign = ContentAlignment.MiddleLeft
        };

        var calendar = new MonthCalendar
        {
            Dock = DockStyle.Top,
            MaxSelectionCount = 1,
            ShowToday = true,
            ShowTodayCircle = true,
            TodayDate = DateTime.Today,
            SelectionStart = _timeScope == "Day" ? _dayPicker.Value.Date : _monthPicker.Value.Date
        };
        calendar.SelectionEnd = calendar.SelectionStart;
        calendar.DateSelected += (_, e) =>
        {
            drop.Close();
            ApplyDetailPeriod(e.Start.Date);
        };

        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 42,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Color.White,
            Padding = new Padding(0, 6, 0, 0)
        };
        var today = SecondaryActionButton("今天");
        today.Width = 76;
        today.Height = 30;
        today.Dock = DockStyle.None;
        today.Margin = new Padding(6, 0, 0, 0);
        today.Click += (_, _) =>
        {
            drop.Close();
            ApplyDetailPeriod(DateTime.Today);
        };
        var thisMonth = SecondaryActionButton("本月");
        thisMonth.Width = 76;
        thisMonth.Height = 30;
        thisMonth.Dock = DockStyle.None;
        thisMonth.Margin = new Padding(6, 0, 0, 0);
        thisMonth.Click += (_, _) =>
        {
            drop.Close();
            ApplyDetailPeriod(new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1));
        };
        actions.Controls.Add(today);
        actions.Controls.Add(thisMonth);

        panel.Controls.Add(actions);
        panel.Controls.Add(calendar);
        panel.Controls.Add(title);

        drop.Items.Add(new ToolStripControlHost(panel)
        {
            Padding = Padding.Empty,
            Margin = Padding.Empty,
            AutoSize = false,
            Size = panel.Size
        });
        drop.Show(_detailPeriodButton, new Point(0, _detailPeriodButton.Height + 4));
    }

    private string DetailPeriodText()
    {
        var date = _timeScope == "Day" ? _dayPicker.Value.Date : _monthPicker.Value.Date;
        var art = MonthIllustration(date.Month);
        return _timeScope == "Day"
            ? $"{art} {date:yyyy/MM/dd} ▼"
            : $"{art} {date:yyyy 年 M 月} ▼";
    }

    private static string MonthIllustration(int month) => month switch
    {
        1 => "❄️",
        2 => "🪁",
        3 => "🦋",
        4 => "☔",
        5 => "🐝",
        6 => "☀️",
        7 => "🍦",
        8 => "🌊",
        9 => "📚",
        10 => "🦇",
        11 => "🍂",
        12 => "⛄",
        _ => "📅"
    };

    // 明細頁月份主色：用於日期切換卡、同日粗邊框與空白背景。
    // 收入 / 支出列另外維持綠色 / 紅色語意，但改成更柔和的 App 風格配色。
    private static Color MonthAccentColor(int month) => month switch
    {
        1 => Color.FromArgb(96, 165, 250),
        2 => Color.FromArgb(168, 85, 247),
        3 => Color.FromArgb(129, 140, 248),
        4 => Color.FromArgb(14, 165, 233),
        5 => Color.FromArgb(245, 158, 11),
        6 => Color.FromArgb(234, 179, 8),
        7 => Color.FromArgb(249, 115, 22),
        8 => Color.FromArgb(56, 189, 248),
        9 => Color.FromArgb(59, 130, 246),
        10 => Color.FromArgb(251, 146, 60),
        11 => Color.FromArgb(180, 83, 9),
        12 => Color.FromArgb(139, 92, 246),
        _ => Color.FromArgb(96, 165, 250)
    };

    private static Color MonthSoftColor(int month) => month switch
    {
        1 => Color.FromArgb(239, 246, 255),
        2 => Color.FromArgb(245, 243, 255),
        3 => Color.FromArgb(238, 242, 255),
        4 => Color.FromArgb(224, 242, 254),
        5 => Color.FromArgb(255, 251, 235),
        6 => Color.FromArgb(254, 249, 195),
        7 => Color.FromArgb(255, 247, 237),
        8 => Color.FromArgb(240, 249, 255),
        9 => Color.FromArgb(219, 234, 254),
        10 => Color.FromArgb(255, 237, 213),
        11 => Color.FromArgb(254, 243, 199),
        12 => Color.FromArgb(243, 232, 255),
        _ => Color.FromArgb(248, 250, 252)
    };

    private static Color MonthCanvasColor(int month) => month switch
    {
        1 => Color.FromArgb(248, 250, 255),
        2 => Color.FromArgb(250, 245, 255),
        3 => Color.FromArgb(248, 249, 255),
        4 => Color.FromArgb(240, 249, 255),
        5 => Color.FromArgb(255, 252, 242),
        6 => Color.FromArgb(255, 251, 235),
        7 => Color.FromArgb(255, 247, 237),
        8 => Color.FromArgb(245, 251, 255),
        9 => Color.FromArgb(239, 246, 255),
        10 => Color.FromArgb(255, 247, 237),
        11 => Color.FromArgb(255, 251, 235),
        12 => Color.FromArgb(250, 245, 255),
        _ => Color.FromArgb(248, 250, 252)
    };

    private static Color MonthTableRowColor(int month) => month switch
    {
        1 => Color.FromArgb(239, 246, 255),
        2 => Color.FromArgb(245, 243, 255),
        3 => Color.FromArgb(238, 242, 255),
        4 => Color.FromArgb(224, 242, 254),
        5 => Color.FromArgb(255, 251, 235),
        6 => Color.FromArgb(254, 249, 195),
        7 => Color.FromArgb(255, 247, 237),
        8 => Color.FromArgb(240, 249, 255),
        9 => Color.FromArgb(219, 234, 254),
        10 => Color.FromArgb(255, 237, 213),
        11 => Color.FromArgb(254, 243, 199),
        12 => Color.FromArgb(243, 232, 255),
        _ => Color.FromArgb(248, 250, 252)
    };

    private static Color MonthTableCellColor(int month) => month switch
    {
        1 => Color.FromArgb(219, 234, 254),
        2 => Color.FromArgb(237, 233, 254),
        3 => Color.FromArgb(224, 231, 255),
        4 => Color.FromArgb(186, 230, 253),
        5 => Color.FromArgb(254, 243, 199),
        6 => Color.FromArgb(254, 240, 138),
        7 => Color.FromArgb(255, 237, 213),
        8 => Color.FromArgb(224, 242, 254),
        9 => Color.FromArgb(191, 219, 254),
        10 => Color.FromArgb(254, 215, 170),
        11 => Color.FromArgb(253, 230, 138),
        12 => Color.FromArgb(233, 213, 255),
        _ => Color.FromArgb(226, 232, 240)
    };

    private static Color MonthSelectionColor(int month) => month switch
    {
        1 => Color.FromArgb(191, 219, 254),
        2 => Color.FromArgb(221, 214, 254),
        3 => Color.FromArgb(199, 210, 254),
        4 => Color.FromArgb(125, 211, 252),
        5 => Color.FromArgb(253, 230, 138),
        6 => Color.FromArgb(253, 224, 71),
        7 => Color.FromArgb(254, 215, 170),
        8 => Color.FromArgb(186, 230, 253),
        9 => Color.FromArgb(147, 197, 253),
        10 => Color.FromArgb(253, 186, 116),
        11 => Color.FromArgb(252, 211, 77),
        12 => Color.FromArgb(216, 180, 254),
        _ => Color.FromArgb(203, 213, 225)
    };

    private static Color MonthBorderColor(int month) => MonthAccentColor(month);

    private int CurrentDetailMonthNumber()
    {
        var date = _timeScope == "Day" ? _dayPicker.Value.Date : _monthPicker.Value.Date;
        return date.Month;
    }

    private static Color DateDividerColor(DateTime date) => MonthBorderColor(date.Month);

    private static Color ExpenseRowBackColor() => Color.FromArgb(255, 241, 242);
    private static Color ExpenseLeftCellBackColor() => Color.FromArgb(255, 228, 230);
    private static Color ExpenseBadgeBackColor() => Color.FromArgb(254, 205, 211);
    private static Color ExpenseSelectedBackColor() => Color.FromArgb(254, 202, 202);
    private static Color ExpenseTextColor() => Color.FromArgb(159, 18, 57);

    private static Color IncomeRowBackColor() => Color.FromArgb(236, 253, 245);
    private static Color IncomeLeftCellBackColor() => Color.FromArgb(209, 250, 229);
    private static Color IncomeBadgeBackColor() => Color.FromArgb(167, 243, 208);
    private static Color IncomeSelectedBackColor() => Color.FromArgb(187, 247, 208);
    private static Color IncomeTextColor() => Color.FromArgb(6, 95, 70);

    private void ConfigureAnnualRangeControls()
    {
        var startMonth = DemoStartMonth();
        var endMonth = DemoEndMonth();
        _annualStartPicker.Value = startMonth;
        _annualEndPicker.Value = endMonth;

        _annualStartPicker.ValueChanged += (_, _) =>
        {
            if (_isLoading) return;
            RefreshAnnualAnalysis();
        };
        _annualEndPicker.ValueChanged += (_, _) =>
        {
            if (_isLoading) return;
            RefreshAnnualAnalysis();
        };
    }

    private void ConfigureAssetRangeControls()
    {
        _assetStartPicker.Value = DemoStartMonth();
        _assetEndPicker.Value = DemoEndMonth();

        _assetStartPicker.ValueChanged += (_, _) =>
        {
            if (_isLoading) return;
            RefreshSavingsAnalysis();
        };
        _assetEndPicker.ValueChanged += (_, _) =>
        {
            if (_isLoading) return;
            RefreshSavingsAnalysis();
        };
    }

    private void ConfigureCurrencyControls()
    {
        _currency.Items.AddRange(new object[] { "TWD", "USD", "JPY", "KRW", "CNY", "HKD", "EUR", "GBP", "AUD", "CAD", "SGD", "THB" });
        _currency.SelectedItem = "TWD";

        _fetchRateButton.Text = "更新";
        _fetchRateButton.Width = 82;
        _fetchRateButton.Height = 34;
        _fetchRateButton.FlatStyle = FlatStyle.Flat;
        _fetchRateButton.BackColor = Color.FromArgb(239, 246, 255);
        _fetchRateButton.ForeColor = Color.FromArgb(30, 64, 175);
        _fetchRateButton.Font = new Font("Microsoft JhengHei UI", 9, FontStyle.Bold);
        _fetchRateButton.FlatAppearance.BorderColor = Color.FromArgb(191, 219, 254);
        _fetchRateButton.Click += async (_, _) => await RefreshExchangeRateAsync(showMessage: true);

        _currency.SelectedIndexChanged += async (_, _) =>
        {
            UpdateCurrencyUi();
            if (_currency.Text != "TWD") await RefreshExchangeRateAsync(showMessage: false);
        };
        _rateToTwd.ValueChanged += (_, _) => UpdateConvertedHint();
        _amount.ValueChanged += (_, _) => UpdateConvertedHint();
        UpdateCurrencyUi();
    }

    private Control CurrencySection()
    {
        var box = new Panel
        {
            Width = 330,
            Height = 128,
            BackColor = Color.White,
            Margin = new Padding(0, 0, 0, 12)
        };

        box.Controls.Add(new Label
        {
            Text = "幣別 / 匯率",
            Dock = DockStyle.Top,
            Height = 26,
            Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold),
            ForeColor = Color.FromArgb(51, 65, 85)
        });

        var grid = new TableLayoutPanel
        {
            Left = 0,
            Top = 30,
            Width = 330,
            Height = 66,
            ColumnCount = 3,
            RowCount = 2,
            BackColor = Color.White
        };

        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 86));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 142));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
        grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        grid.Controls.Add(new Label
        {
            Text = "幣別",
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 9, FontStyle.Bold),
            ForeColor = Color.FromArgb(71, 85, 105),
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);

        grid.Controls.Add(new Label
        {
            Text = "1 外幣 = NT$",
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 9, FontStyle.Bold),
            ForeColor = Color.FromArgb(71, 85, 105),
            TextAlign = ContentAlignment.MiddleLeft
        }, 1, 0);

        _currency.Dock = DockStyle.Fill;
        _currency.Margin = new Padding(0, 2, 8, 2);

        _rateToTwd.Dock = DockStyle.Fill;
        _rateToTwd.Margin = new Padding(0, 2, 8, 2);

        _fetchRateButton.Dock = DockStyle.Fill;
        _fetchRateButton.Margin = new Padding(0, 2, 0, 2);

        grid.Controls.Add(_currency, 0, 1);
        grid.Controls.Add(_rateToTwd, 1, 1);
        grid.Controls.Add(_fetchRateButton, 2, 1);

        _convertedHint.Left = 0;
        _convertedHint.Top = 98;
        _convertedHint.Width = 330;
        _convertedHint.Height = 26;

        box.Controls.Add(_convertedHint);
        box.Controls.Add(grid);
        return box;
    }

    private void UpdateCurrencyUi()
    {
        if (_currency.Text == "TWD")
        {
            _rateToTwd.Value = 1M;
            _rateToTwd.Enabled = false;
            _fetchRateButton.Enabled = false;
        }
        else
        {
            _rateToTwd.Enabled = true;
            _fetchRateButton.Enabled = true;
        }
        UpdateConvertedHint();
    }

    private async Task RefreshExchangeRateAsync(bool showMessage)
    {
        var code = _currency.Text;
        if (string.IsNullOrWhiteSpace(code) || code == "TWD") return;
        try
        {
            _fetchRateButton.Enabled = false;
            _fetchRateButton.Text = "更新中";
            var rate = await ExchangeRateClient.GetRateToTwdAsync(code);
            _rateToTwd.Value = Math.Min(_rateToTwd.Maximum, Math.Max(_rateToTwd.Minimum, rate));
            UpdateConvertedHint();
            if (showMessage) MessageBox.Show($"已更新：1 {code} ≈ NT$ {rate:N4}", "匯率更新", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            if (showMessage) MessageBox.Show($"匯率更新失敗，可先手動輸入匯率。\n{ex.Message}", "匯率更新失敗", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            _fetchRateButton.Text = "抓匯率";
            _fetchRateButton.Enabled = _currency.Text != "TWD";
        }
    }

    private void UpdateConvertedHint()
    {
        var code = string.IsNullOrWhiteSpace(_currency.Text) ? "TWD" : _currency.Text;
        if (code == "TWD")
        {
            _convertedHint.Text = "預設以新台幣 NT$ 記帳。";
            return;
        }

        var nt = Math.Round(_amount.Value * _rateToTwd.Value, 0, MidpointRounding.AwayFromZero);
        _convertedHint.Text = $"{_amount.Value:N2} {code} × {_rateToTwd.Value:N4} ≈ NT$ {nt:N0}，存入明細時以新台幣計算。";
    }

    private int StorageAmountNtd()
    {
        var rate = _currency.Text == "TWD" ? 1M : _rateToTwd.Value;
        return (int)Math.Round(_amount.Value * rate, 0, MidpointRounding.AwayFromZero);
    }

    private string BuildStoredNote()
    {
        var note = StripCurrencyMeta(_note.Text.Trim());
        if (_currency.Text == "TWD") return note;

        var source = _amount.Value;
        var rate = _rateToTwd.Value;
        var nt = StorageAmountNtd();
        var meta = $"原幣 {_currency.Text} {source:N2} × 匯率 {rate:N4} = NT$ {nt:N0}";
        return string.IsNullOrWhiteSpace(note) ? $"（{meta}）" : $"{note}（{meta}）";
    }

    private bool TryLoadCurrencyMeta(string note)
    {
        var match = Regex.Match(note, @"原幣 (?<code>[A-Z]{3}) (?<amount>[\d,.]+) × 匯率 (?<rate>[\d,.]+) = NT\$", RegexOptions.CultureInvariant);
        if (!match.Success) return false;

        var code = match.Groups["code"].Value;
        if (!_currency.Items.Contains(code)) return false;
        if (!decimal.TryParse(match.Groups["amount"].Value.Replace(",", ""), NumberStyles.Number, CultureInfo.InvariantCulture, out var sourceAmount)) return false;
        if (!decimal.TryParse(match.Groups["rate"].Value.Replace(",", ""), NumberStyles.Number, CultureInfo.InvariantCulture, out var rate)) return false;

        _currency.SelectedItem = code;
        _rateToTwd.Value = Math.Min(_rateToTwd.Maximum, Math.Max(_rateToTwd.Minimum, rate));
        _amount.Value = Math.Min(_amount.Maximum, Math.Max(0, sourceAmount));
        _note.Text = StripCurrencyMeta(note);
        UpdateConvertedHint();
        return true;
    }

    private static string StripCurrencyMeta(string note)
    {
        return Regex.Replace(note ?? "", @"\s*（原幣 [A-Z]{3} [^）]+）", "").Trim();
    }

    private void SetInputType(string typeValue)
    {
        _inputType = ToTypeValue(typeValue);
        var isIncome = _inputType == "Income";

        _incomeBtn.BackColor = isIncome ? Color.FromArgb(34, 197, 94) : Color.FromArgb(240, 253, 244);
        _incomeBtn.ForeColor = isIncome ? Color.White : Color.FromArgb(22, 101, 52);
        _expenseBtn.BackColor = isIncome ? Color.FromArgb(254, 242, 242) : Color.FromArgb(239, 68, 68);
        _expenseBtn.ForeColor = isIncome ? Color.FromArgb(153, 27, 27) : Color.White;
        _incomeBtn.FlatAppearance.BorderSize = isIncome ? 0 : 1;
        _expenseBtn.FlatAppearance.BorderSize = isIncome ? 1 : 0;
        _incomeBtn.FlatAppearance.BorderColor = Color.FromArgb(187, 247, 208);
        _expenseBtn.FlatAppearance.BorderColor = Color.FromArgb(254, 202, 202);

        RefreshInputCategories(isIncome);
        RefreshQuickCategoryButtons(isIncome);
    }

    private void SetDetailType(string type)
    {
        _detailType = type;
        RefreshDetailButtons();
        if (_uiReady && !_isLoading) LoadData();
    }

    private void SetTimeScope(string scope)
    {
        _timeScope = scope;
        if (_timeScope == "Day")
        {
            var currentMonth = new DateTime(_monthPicker.Value.Year, _monthPicker.Value.Month, 1);
            if (_dayPicker.Value.Year != currentMonth.Year || _dayPicker.Value.Month != currentMonth.Month)
            {
                var preferredDay = DateTime.Today.Year == currentMonth.Year && DateTime.Today.Month == currentMonth.Month
                    ? DateTime.Today.Day
                    : 1;
                var safeDay = Math.Min(preferredDay, DateTime.DaysInMonth(currentMonth.Year, currentMonth.Month));
                var oldLoading = _isLoading;
                _isLoading = true;
                try
                {
                    _dayPicker.Value = new DateTime(currentMonth.Year, currentMonth.Month, safeDay);
                }
                finally
                {
                    _isLoading = oldLoading;
                }
            }
        }
        RefreshDetailButtons();
        if (_uiReady && !_isLoading) LoadData();
    }

    private void RefreshDetailButtons()
    {
        var activeDate = _timeScope == "Day" ? _dayPicker.Value.Date : _monthPicker.Value.Date;
        var activeAccent = MonthAccentColor(activeDate.Month);
        var activeSoft = MonthSoftColor(activeDate.Month);
        var activeChipBack = MonthTableCellColor(activeDate.Month);
        var activeChipFore = Color.FromArgb(30, 41, 59);

        // 明細頁的類型 / 範圍切換也統一成當月色系，不再用收入綠、支出紅。
        ApplySegmentState(_detailAllBtn, _detailType == "All", activeChipBack, activeChipFore);
        ApplySegmentState(_detailExpenseBtn, _detailType == "Expense", activeChipBack, activeChipFore);
        ApplySegmentState(_detailIncomeBtn, _detailType == "Income", activeChipBack, activeChipFore);
        ApplySegmentState(_monthScopeBtn, _timeScope == "Month", activeChipBack, activeChipFore);
        ApplySegmentState(_dayScopeBtn, _timeScope == "Day", activeChipBack, activeChipFore);
        _dayPicker.Enabled = _timeScope == "Day";

        _detailPeriodButton.Text = DetailPeriodText();
        _detailPeriodButton.BackColor = activeAccent;
        _detailPeriodButton.ForeColor = Color.FromArgb(39, 39, 42);
        _detailPeriodButton.FlatAppearance.BorderColor = activeAccent;

        _detailPrevPeriodBtn.Text = _timeScope == "Day" ? "◀ 昨天" : "◀ 上月";
        _detailNextPeriodBtn.Text = _timeScope == "Day" ? "明天 ▶" : "下月 ▶";
        _detailTodayBtn.Text = _timeScope == "Day" ? "今天" : "本月";

        _detailPrevPeriodBtn.BackColor = activeSoft;
        _detailNextPeriodBtn.BackColor = activeSoft;
        _detailPrevPeriodBtn.ForeColor = Color.FromArgb(39, 39, 42);
        _detailNextPeriodBtn.ForeColor = Color.FromArgb(39, 39, 42);
        _detailTodayBtn.BackColor = Color.FromArgb(219, 234, 254);
        _detailTodayBtn.ForeColor = Color.FromArgb(30, 64, 175);

        _detailPeriodHint.Text = _timeScope == "Day"
            ? $"{MonthIllustration(_dayPicker.Value.Month)} 目前查看：{_dayPicker.Value:yyyy-MM-dd} 當日資料"
            : $"{MonthIllustration(_monthPicker.Value.Month)} 目前查看：{_monthPicker.Value:yyyy 年 M 月} 整月資料";
    }

    private static void ApplySegmentState(Button b, bool active, Color activeBack, Color activeFore)
    {
        b.BackColor = active ? activeBack : Color.FromArgb(248, 250, 252);
        b.ForeColor = active ? activeFore : Color.FromArgb(51, 65, 85);
        b.FlatAppearance.BorderColor = active ? activeFore : Color.FromArgb(203, 213, 225);
    }

    private void RefreshInputCategories(bool isIncome)
    {
        var old = _category.Text;
        _category.Items.Clear();
        _category.Items.AddRange(isIncome ? IncomeCategories : ExpenseCategories);
        if (!string.IsNullOrWhiteSpace(old) && _category.Items.Contains(old)) _category.Text = old;
        else if (_category.Items.Count > 0) _category.SelectedIndex = 0;
    }

    private void RefreshQuickCategoryButtons(bool isIncome)
    {
        _quickCategories.Controls.Clear();
        foreach (var c in (isIncome ? IncomeCategories : ExpenseCategories))
        {
            var b = ChipButton(c, isIncome ? Color.FromArgb(220, 252, 231) : Color.FromArgb(254, 226, 226));
            b.Click += (_, _) => _category.Text = c;
            _quickCategories.Controls.Add(b);
        }
    }

    private static DateTime DemoStartMonth() => new(2024, 6, 1);
    private static DateTime DemoEndMonth() => new(DateTime.Today.Year, DateTime.Today.Month, 1);

    private static void EnsureFinanceDemoData2024ToNow()
    {
        try
        {
            EnsureSavingsAssetTable();

            var studentId = TryGetUserId("student");
            var parentId = TryGetUserId("parent");
            var familyId = TryGetFirstFamilyId();
            var start = DemoStartMonth();
            var end = DemoEndMonth();

            if (studentId > 0)
            {
                SeedPersonalExpenses(studentId, "Student", start, end);
                SeedPersonalSavingsAssets(studentId, "Student", start, end);
                SeedPersonalBudgets(studentId, "Student", start, end);
            }

            if (parentId > 0)
            {
                SeedPersonalExpenses(parentId, "Parent", start, end);
                SeedPersonalSavingsAssets(parentId, "Parent", start, end);
                SeedPersonalBudgets(parentId, "Parent", start, end);
            }

            if (parentId > 0 && familyId.HasValue)
            {
                SeedFamilyExpenses(parentId, familyId.Value, start, end);
                SeedFamilySavingsAssets(parentId, familyId.Value, start, end);
                SeedFamilyBudgets(familyId.Value, start, end);
            }
        }
        catch
        {
            // Demo data is only for presentation convenience. If the database is locked or not ready, keep the page usable.
        }
    }

    private static int TryGetUserId(string username)
    {
        var obj = DatabaseHelper.ExecuteScalar("SELECT UserId FROM Users WHERE Username=@name", DatabaseHelper.P("@name", username));
        return obj == null || obj == DBNull.Value ? 0 : Convert.ToInt32(obj);
    }

    private static int? TryGetFirstFamilyId()
    {
        var obj = DatabaseHelper.ExecuteScalar("SELECT FamilyId FROM Families ORDER BY FamilyId LIMIT 1");
        return obj == null || obj == DBNull.Value ? null : Convert.ToInt32(obj);
    }

    private static void EnsureSavingsAssetTable()
    {
        DatabaseHelper.ExecuteNonQuery(
            "CREATE TABLE IF NOT EXISTS SavingsAssets (" +
            "AssetId INTEGER PRIMARY KEY AUTOINCREMENT, " +
            "UserId INTEGER NULL, " +
            "FamilyId INTEGER NULL, " +
            "Scope TEXT NOT NULL, " +
            "Month TEXT NOT NULL, " +
            "AssetType TEXT NOT NULL, " +
            "AssetName TEXT NOT NULL, " +
            "Amount INTEGER NOT NULL, " +
            "CostAmount INTEGER NOT NULL, " +
            "MonthlyContribution INTEGER DEFAULT 0, " +
            "ReturnRate REAL DEFAULT 0, " +
            "Note TEXT, " +
            "CreatedAt TEXT NOT NULL)");
    }

    private static void SeedPersonalExpenses(int userId, string profile, DateTime start, DateTime end)
    {
        var monthIndex = 0;
        for (var month = start; month <= end; month = month.AddMonths(1), monthIndex++)
        {
            var ym = month.ToString("yyyy-MM");
            // Do not skip the whole month just because the user already has a few manual rows.
            // InsertDemoExpense is idempotent per date/type/category/amount/note, so it safely fills only missing demo rows.

            if (profile == "Student")
            {
                var living = 9200 + (monthIndex % 5) * 400;
                InsertDemoExpense(userId, null, "Personal", SafeMonthDate(month, 5), "Income", "生活費", living, "月生活費");
                if (monthIndex % 3 == 1) InsertDemoExpense(userId, null, "Personal", SafeMonthDate(month, 16), "Income", "打工", 2600 + (monthIndex % 4) * 350, "校內工讀");
                if (month.Month is 1 or 6 or 9) InsertDemoExpense(userId, null, "Personal", SafeMonthDate(month, 20), "Income", "獎學金", 3000 + (monthIndex % 3) * 1000, "獎學金 / 專題補助");

                InsertDemoExpense(userId, null, "Personal", SafeMonthDate(month, 1), "Expense", "餐飲", 110 + (monthIndex % 5) * 10, "午餐");
                InsertDemoExpense(userId, null, "Personal", SafeMonthDate(month, 3), "Expense", "餐飲", 85 + (monthIndex % 4) * 15, "晚餐");
                InsertDemoExpense(userId, null, "Personal", SafeMonthDate(month, 8), "Expense", "交通", 55 + (monthIndex % 3) * 10, "捷運 / 公車");
                InsertDemoExpense(userId, null, "Personal", SafeMonthDate(month, 12), "Expense", "學習", 650 + (monthIndex % 5) * 90, "課本與講義");
                InsertDemoExpense(userId, null, "Personal", SafeMonthDate(month, 18), "Expense", "娛樂", 260 + (monthIndex % 4) * 60, "休閒娛樂");
                InsertDemoExpense(userId, null, "Personal", SafeMonthDate(month, 23), "Expense", "生活用品", 170 + (monthIndex % 6) * 35, "生活用品");
                if (monthIndex % 2 == 0) InsertDemoExpense(userId, null, "Personal", SafeMonthDate(month, 26), "Expense", "學習", 350 + (monthIndex % 4) * 80, "線上課程 / 印講義");
                if (monthIndex % 4 == 0) InsertDemoExpense(userId, null, "Personal", SafeMonthDate(month, 28), "Expense", "醫療", 250 + (monthIndex % 3) * 80, "藥品與保健");
            }
            else
            {
                var salary = 52000 + (monthIndex % 6) * 1500;
                InsertDemoExpense(userId, null, "Personal", SafeMonthDate(month, 5), "Income", "薪水", salary, "薪資入帳");
                if (month.Month is 1 or 6 or 12) InsertDemoExpense(userId, null, "Personal", SafeMonthDate(month, 10), "Income", "其他", 16000 + (monthIndex % 4) * 4000, "獎金 / 年節補助");

                InsertDemoExpense(userId, null, "Personal", SafeMonthDate(month, 2), "Expense", "家庭", 3600 + (monthIndex % 5) * 250, "家庭日常採買");
                InsertDemoExpense(userId, null, "Personal", SafeMonthDate(month, 6), "Expense", "孩子教育", 2200 + (monthIndex % 4) * 350, "教材與補習");
                InsertDemoExpense(userId, null, "Personal", SafeMonthDate(month, 9), "Expense", "餐飲", 1850 + (monthIndex % 6) * 120, "家庭餐飲");
                InsertDemoExpense(userId, null, "Personal", SafeMonthDate(month, 13), "Expense", "交通", 1250 + (monthIndex % 4) * 90, "通勤與油資");
                InsertDemoExpense(userId, null, "Personal", SafeMonthDate(month, 17), "Expense", "生活用品", 1450 + (monthIndex % 5) * 150, "生活用品與清潔用品");
                InsertDemoExpense(userId, null, "Personal", SafeMonthDate(month, 21), "Expense", "醫療", 900 + (monthIndex % 3) * 200, "保健與門診");
                if (monthIndex % 3 == 0) InsertDemoExpense(userId, null, "Personal", SafeMonthDate(month, 25), "Expense", "娛樂", 2300 + (monthIndex % 4) * 300, "家庭出遊 / 聚餐");
                if (monthIndex % 4 == 2) InsertDemoExpense(userId, null, "Personal", SafeMonthDate(month, 27), "Expense", "其他", 1800 + (monthIndex % 4) * 260, "保險 / 雜費");
            }
        }
    }

    private static void SeedFamilyExpenses(int parentId, int familyId, DateTime start, DateTime end)
    {
        var monthIndex = 0;
        for (var month = start; month <= end; month = month.AddMonths(1), monthIndex++)
        {
            var ym = month.ToString("yyyy-MM");
            // Safely fill missing family demo rows without skipping a month that already has manual entries.

            InsertDemoExpense(parentId, familyId, "Family", SafeMonthDate(month, 7), "Expense", "家庭", 2600 + (monthIndex % 4) * 300, "家庭聚餐 / 採買");
            InsertDemoExpense(parentId, familyId, "Family", SafeMonthDate(month, 14), "Expense", "孩子教育", 1600 + (monthIndex % 5) * 250, "孩子教育共同支出");
            InsertDemoExpense(parentId, familyId, "Family", SafeMonthDate(month, 22), "Expense", "生活用品", 900 + (monthIndex % 4) * 160, "家庭共同生活用品");
            if (monthIndex % 3 == 0) InsertDemoExpense(parentId, familyId, "Family", SafeMonthDate(month, 27), "Expense", "娛樂", 1800 + (monthIndex % 5) * 280, "週末家庭活動");
        }
    }

    private static void InsertDemoExpense(int userId, int? familyId, string scope, DateTime date, string type, string category, int amount, string note)
    {
        var exists = Convert.ToInt32(DatabaseHelper.ExecuteScalar(
            "SELECT COUNT(*) FROM Expenses WHERE UserId=@u AND IFNULL(FamilyId,0)=IFNULL(@f,0) AND Scope=@s AND Date=@d AND Type=@t AND Category=@c AND Amount=@a AND Note=@note",
            DatabaseHelper.P("@u", userId, "@f", familyId, "@s", scope, "@d", date.ToString("yyyy-MM-dd"), "@t", type, "@c", category, "@a", amount, "@note", note)));
        if (exists > 0) return;

        var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        DatabaseHelper.ExecuteNonQuery(
            "INSERT INTO Expenses(UserId,FamilyId,Scope,Date,Type,Category,Amount,Note,CreatedAt) " +
            "VALUES(@u,@f,@s,@d,@t,@c,@a,@note,@n)",
            DatabaseHelper.P(
                "@u", userId,
                "@f", familyId,
                "@s", scope,
                "@d", date.ToString("yyyy-MM-dd"),
                "@t", type,
                "@c", category,
                "@a", amount,
                "@note", note,
                "@n", now));
    }

    private static void SeedPersonalBudgets(int userId, string profile, DateTime start, DateTime end)
    {
        var monthIndex = 0;
        for (var month = start; month <= end; month = month.AddMonths(1), monthIndex++)
        {
            var ym = month.ToString("yyyy-MM");
            var exists = Convert.ToInt32(DatabaseHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM Budgets WHERE UserId=@u AND Scope='Personal' AND Month=@m",
                DatabaseHelper.P("@u", userId, "@m", ym)));
            if (exists > 0) continue;

            var budget = profile == "Student" ? 6200 + (monthIndex % 4) * 450 : 26000 + (monthIndex % 5) * 1600;
            DatabaseHelper.ExecuteNonQuery(
                "INSERT INTO Budgets(UserId,FamilyId,Scope,Month,TotalBudget,FoodBudget,TrafficBudget,StudyBudget,EntertainmentBudget,FamilyBudget,OtherBudget,CreatedAt) " +
                "VALUES(@u,NULL,'Personal',@m,@total,@food,@traffic,@study,@ent,@family,@other,@n)",
                DatabaseHelper.P(
                    "@u", userId,
                    "@m", ym,
                    "@total", budget,
                    "@food", profile == "Student" ? 2600 : 6500,
                    "@traffic", profile == "Student" ? 900 : 3000,
                    "@study", profile == "Student" ? 1800 : 3600,
                    "@ent", profile == "Student" ? 900 : 4600,
                    "@family", profile == "Student" ? 0 : 7000,
                    "@other", profile == "Student" ? 800 : 5200,
                    "@n", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
        }
    }

    private static void SeedFamilyBudgets(int familyId, DateTime start, DateTime end)
    {
        var monthIndex = 0;
        for (var month = start; month <= end; month = month.AddMonths(1), monthIndex++)
        {
            var ym = month.ToString("yyyy-MM");
            var exists = Convert.ToInt32(DatabaseHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM Budgets WHERE FamilyId=@f AND Scope='Family' AND Month=@m",
                DatabaseHelper.P("@f", familyId, "@m", ym)));
            if (exists > 0) continue;

            DatabaseHelper.ExecuteNonQuery(
                "INSERT INTO Budgets(UserId,FamilyId,Scope,Month,TotalBudget,FamilyBudget,OtherBudget,CreatedAt) VALUES(NULL,@f,'Family',@m,@total,@family,@other,@n)",
                DatabaseHelper.P("@f", familyId, "@m", ym, "@total", 18000 + (monthIndex % 4) * 1200, "@family", 13000, "@other", 5000, "@n", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
        }
    }

    private static void SeedPersonalSavingsAssets(int userId, string profile, DateTime start, DateTime end)
    {
        var monthIndex = 0;
        for (var month = start; month <= end; month = month.AddMonths(1), monthIndex++)
        {
            var ym = month.ToString("yyyy-MM");
            var count = Convert.ToInt32(DatabaseHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM SavingsAssets WHERE UserId=@u AND Scope='Personal' AND Month=@m",
                DatabaseHelper.P("@u", userId, "@m", ym)));
            if (count >= 5) continue;

            if (profile == "Student")
            {
                InsertSavingsAsset(userId, null, "Personal", ym, "活存", "日常帳戶", 18000 + monthIndex * 420 + (monthIndex % 4) * 150, 18000 + monthIndex * 420, 450, 0.0, "日常可動用資金");
                InsertSavingsAsset(userId, null, "Personal", ym, "定存", "三個月定存", 12000 + monthIndex * 760, 12000 + monthIndex * 760, 800, 1.4, "穩定存款，期末展示用");
                InsertSavingsAsset(userId, null, "Personal", ym, "股票", "科技股零股", 7000 + monthIndex * 420 + Wave(monthIndex, 850), 6800 + monthIndex * 390, 500, 0, "小額零股投資");
                InsertSavingsAsset(userId, null, "Personal", ym, "基金", "全球平衡基金", 6000 + monthIndex * 520 + Wave(monthIndex + 2, 620), 5900 + monthIndex * 500, 600, 0, "每月定期定額");
                InsertSavingsAsset(userId, null, "Personal", ym, "ETF", "台股 ETF", 5000 + monthIndex * 480 + Wave(monthIndex + 4, 540), 4800 + monthIndex * 455, 500, 0, "長期累積型 ETF");
                InsertSavingsAsset(userId, null, "Personal", ym, "緊急預備金", "備用金信封", 9000 + monthIndex * 360, 9000 + monthIndex * 360, 350, 0, "至少保留一個月生活費");
            }
            else
            {
                InsertSavingsAsset(userId, null, "Personal", ym, "活存", "薪轉活存", 85000 + monthIndex * 1500 + (monthIndex % 5) * 800, 85000 + monthIndex * 1500, 1800, 0.0, "家庭週轉金");
                InsertSavingsAsset(userId, null, "Personal", ym, "定存", "一年期定存", 260000 + monthIndex * 6500, 260000 + monthIndex * 6500, 7000, 1.6, "穩定保本資金");
                InsertSavingsAsset(userId, null, "Personal", ym, "股票", "大型權值股", 180000 + monthIndex * 4200 + Wave(monthIndex, 9000), 170000 + monthIndex * 3900, 4000, 0, "股票部位，波動較高");
                InsertSavingsAsset(userId, null, "Personal", ym, "基金", "全球股票基金", 150000 + monthIndex * 4600 + Wave(monthIndex + 3, 6500), 145000 + monthIndex * 4300, 4500, 0, "分散式基金投資");
                InsertSavingsAsset(userId, null, "Personal", ym, "ETF", "指數 ETF", 120000 + monthIndex * 5200 + Wave(monthIndex + 5, 7200), 115000 + monthIndex * 4900, 5200, 0, "長期核心投資");
                InsertSavingsAsset(userId, null, "Personal", ym, "緊急預備金", "家庭預備金", 160000 + monthIndex * 2500, 160000 + monthIndex * 2500, 2500, 0, "保留家庭緊急支出");
            }
        }
    }

    private static void SeedFamilySavingsAssets(int parentId, int familyId, DateTime start, DateTime end)
    {
        var monthIndex = 0;
        for (var month = start; month <= end; month = month.AddMonths(1), monthIndex++)
        {
            var ym = month.ToString("yyyy-MM");
            var count = Convert.ToInt32(DatabaseHelper.ExecuteScalar(
                "SELECT COUNT(*) FROM SavingsAssets WHERE FamilyId=@f AND Scope='Family' AND Month=@m",
                DatabaseHelper.P("@f", familyId, "@m", ym)));
            if (count >= 4) continue;

            InsertSavingsAsset(parentId, familyId, "Family", ym, "活存", "家庭共同帳戶", 60000 + monthIndex * 1400, 60000 + monthIndex * 1400, 1500, 0, "家庭共同週轉金");
            InsertSavingsAsset(parentId, familyId, "Family", ym, "定存", "教育準備定存", 180000 + monthIndex * 5200, 180000 + monthIndex * 5200, 5200, 1.5, "孩子教育準備金");
            InsertSavingsAsset(parentId, familyId, "Family", ym, "基金", "教育基金", 95000 + monthIndex * 3600 + Wave(monthIndex + 1, 4200), 92000 + monthIndex * 3400, 3500, 0, "家庭教育基金");
            InsertSavingsAsset(parentId, familyId, "Family", ym, "ETF", "家庭 ETF", 88000 + monthIndex * 3900 + Wave(monthIndex + 4, 4800), 85000 + monthIndex * 3600, 3800, 0, "長期家庭資產配置");
        }
    }

    private static int Wave(int index, int amplitude)
    {
        // Deterministic pseudo-market fluctuation without using Random, so demo data is stable every run.
        var phase = index % 12;
        var table = new[] { -4, -2, 1, 3, 5, 2, -1, -3, 0, 4, 6, 2 };
        return table[phase] * amplitude / 6;
    }

    private static void InsertSavingsAsset(int userId, int? familyId, string scope, string month, string assetType, string assetName, int amount, int costAmount, int monthlyContribution, double returnRate, string note)
    {
        var exists = Convert.ToInt32(DatabaseHelper.ExecuteScalar(
            "SELECT COUNT(*) FROM SavingsAssets WHERE IFNULL(UserId,0)=IFNULL(@u,0) AND IFNULL(FamilyId,0)=IFNULL(@f,0) AND Scope=@s AND Month=@m AND AssetType=@t AND AssetName=@name",
            DatabaseHelper.P("@u", scope is "Family" or "Couple" ? null : userId, "@f", familyId, "@s", scope, "@m", month, "@t", assetType, "@name", assetName)));
        if (exists > 0) return;

        var safeAmount = Math.Max(0, amount);
        var safeCost = Math.Max(0, costAmount);
        var derivedRate = safeCost <= 0 ? returnRate : (safeAmount - safeCost) * 100.0 / safeCost;
        DatabaseHelper.ExecuteNonQuery(
            "INSERT INTO SavingsAssets(UserId,FamilyId,Scope,Month,AssetType,AssetName,Amount,CostAmount,MonthlyContribution,ReturnRate,Note,CreatedAt) " +
            "VALUES(@u,@f,@s,@m,@t,@name,@a,@c,@contrib,@rate,@note,@n)",
            DatabaseHelper.P(
                "@u", scope is "Family" or "Couple" ? null : userId,
                "@f", familyId,
                "@s", scope,
                "@m", month,
                "@t", assetType,
                "@name", assetName,
                "@a", safeAmount,
                "@c", safeCost,
                "@contrib", monthlyContribution,
                "@rate", derivedRate,
                "@note", note,
                "@n", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
    }

    private static DateTime SafeMonthDate(DateTime month, int day)
    {
        return new DateTime(month.Year, month.Month, Math.Min(day, DateTime.DaysInMonth(month.Year, month.Month)));
    }

    private bool CanEdit() => QueryService.CanEdit(_session);
    private int RowId() => _grid.CurrentRow == null || _grid.CurrentRow.IsNewRow ? 0 : Convert.ToInt32(_grid.CurrentRow.Cells[0].Value);
    private string CurrentMonth() => _monthPicker.Value.ToString("yyyy-MM");
    private string SourceMonthForDetails() => _timeScope == "Day" ? _dayPicker.Value.ToString("yyyy-MM") : CurrentMonth();
    private string SelectedCategoryFilter() => _categoryFilter.Text == "全部" ? "" : _categoryFilter.Text;

    private void QueueSmoothLoadData()
    {
        if (!_uiReady || _isLoading) return;
        try
        {
            UpdateMonthHeader();
            RefreshDetailButtons();
        }
        catch
        {
            // Keep month switching responsive even if a label update fails.
        }
        _monthSwitchTimer.Stop();
        _monthSwitchTimer.Start();
    }

    private bool IsRightTabSelected(string tabText)
    {
        return _rightTabs == null || string.Equals(_rightTabs.SelectedTab?.Text, tabText, StringComparison.Ordinal);
    }

    private void LoadData()
    {
        UiSmooth.Run(this, () =>
        {
            if (!_uiReady || _grid.IsDisposed) return;
            _isLoading = true;
            try
            {
                try
                {
                    UpdateMonthHeader();
                    RefreshDetailButtons();
                }
                catch
                {
                    // Header refresh should never prevent the detail table from showing.
                }

                try
                {
                    var raw = ExpenseService.GetExpenses(_session, SourceMonthForDetails(), SelectedCategoryFilter(), _keyword.Text.Trim());
                    var filtered = ApplyDetailFilters(raw);

                    // If the database already had a few manual rows, the older demo seeding logic could skip that month.
                    // Re-run the idempotent seeder once so the first click into 明細 is not an empty beige panel.
                    if (filtered.Rows.Count == 0 && ShouldAutoReseedDetails())
                    {
                        EnsureFinanceDemoData2024ToNow();
                        raw = ExpenseService.GetExpenses(_session, SourceMonthForDetails(), SelectedCategoryFilter(), _keyword.Text.Trim());
                        filtered = ApplyDetailFilters(raw);
                    }

                    _grid.DataSource = filtered;
                    FormatExpenseGrid();
                }
                catch (Exception ex)
                {
                    _selectionHint.Text = "明細載入時發生問題：" + ex.Message;
                    _grid.DataSource = BuildEmptyExpenseTable();
                    FormatExpenseGrid();
                }

                try
                {
                    var monthData = ExpenseService.GetExpenses(_session, CurrentMonth());
                    RefreshSummaryCards(monthData);
                    RefreshCategoryChart(monthData);
                }
                catch (Exception ex)
                {
                    _statusLine.Text = "月摘要載入時發生問題：" + ex.Message;
                }

                if (IsRightTabSelected("年度分析"))
                {
                    try { RefreshAnnualAnalysis(); }
                    catch (Exception ex) { _annualInsightLabel.Text = "年度分析載入時發生問題：" + ex.Message; }
                }

                if (IsRightTabSelected("存款分析"))
                {
                    try { RefreshSavingsAnalysis(); }
                    catch (Exception ex) { _assetInsightLabel.Text = "存款分析載入時發生問題：" + ex.Message; }
                }
            }
            finally
            {
                _isLoading = false;
            }

        });
    }

    private bool ShouldAutoReseedDetails()
    {
        return _timeScope == "Month"
            && _detailType == "All"
            && string.IsNullOrWhiteSpace(SelectedCategoryFilter())
            && string.IsNullOrWhiteSpace(_keyword.Text.Trim());
    }

    private static DataTable BuildEmptyExpenseTable()
    {
        var table = new DataTable();
        table.Columns.Add("編號");
        table.Columns.Add("日期");
        table.Columns.Add("類型");
        table.Columns.Add("分類");
        table.Columns.Add("金額");
        table.Columns.Add("範圍");
        table.Columns.Add("備註");
        return table;
    }

    private DataTable ApplyDetailFilters(DataTable data)
    {
        var result = data.Clone();
        foreach (DataRow row in data.Rows)
        {
            if (_detailType != "All" && row["類型"].ToString() != _detailType) continue;
            if (_timeScope == "Day")
            {
                DateTime.TryParse(row["日期"].ToString(), out var d);
                if (d.Date != _dayPicker.Value.Date) continue;
            }
            result.ImportRow(row);
        }
        return result;
    }

    private void UpdateMonthHeader()
    {
        _monthTitle.Text = _monthPicker.Value.ToString("yyyy 年 M 月");
        var scopeText = _timeScope == "Day" ? $"目前明細：{_dayPicker.Value:yyyy-MM-dd} 當日" : "目前明細：本月";
        var typeText = _detailType == "Income" ? "收入" : _detailType == "Expense" ? "支出" : "全部";
        _statusLine.Text = $"{scopeText} / {typeText}。點一下資料會帶入左側，點兩下可以直接開啟修改視窗。";
    }

    private void RefreshSummaryCards(DataTable data)
    {
        _summaryCards.Controls.Clear();

        var income = SumAmount(data, "Income");
        var expense = SumAmount(data, "Expense");
        var balance = income - expense;
        var count = data.Rows.Count;
        var topCategory = data.AsEnumerable()
            .Where(r => r["類型"].ToString() == "Expense")
            .GroupBy(r => r["分類"].ToString() ?? "其他")
            .Select(g => new { Category = g.Key, Total = g.Sum(r => SafeInt(r["金額"])) })
            .OrderByDescending(x => x.Total)
            .FirstOrDefault();

        _moneyDonut.Income = income;
        _moneyDonut.Expense = expense;
        _moneyDonut.Balance = balance;
        _moneyDonut.MonthText = _monthPicker.Value.ToString("M 月");
        _moneyDonut.Invalidate();

        _summaryCards.Controls.Add(MakeSummaryCard("收入", $"NT$ {income:N0}", Color.FromArgb(220, 252, 231)));
        _summaryCards.Controls.Add(MakeSummaryCard("支出", $"NT$ {expense:N0}", Color.FromArgb(254, 226, 226)));
        _summaryCards.Controls.Add(MakeSummaryCard("結餘", $"NT$ {balance:N0}", balance >= 0 ? Color.FromArgb(219, 234, 254) : Color.FromArgb(255, 237, 213)));
        _summaryCards.Controls.Add(MakeSummaryCard("筆數", $"{count} 筆", Color.FromArgb(237, 233, 254)));
    }

    private Control MakeSummaryCard(string title, string value, Color backColor)
    {
        var card = new Panel
        {
            Width = 270,
            Height = 96,
            Margin = new Padding(0, 0, 18, 0),
            Padding = new Padding(20, 14, 20, 12),
            BackColor = backColor
        };
        var titleLabel = new Label
        {
            Text = title,
            Dock = DockStyle.Top,
            Height = 28,
            Font = new Font("Microsoft JhengHei UI", 11, FontStyle.Bold),
            ForeColor = Color.FromArgb(51, 65, 85),
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft
        };
        var valueLabel = new Label
        {
            Text = value,
            Dock = DockStyle.Fill,
            Font = FitMoneyFont(value),
            ForeColor = Color.FromArgb(15, 23, 42),
            BackColor = Color.Transparent,
            AutoEllipsis = false,
            TextAlign = ContentAlignment.MiddleLeft
        };
        card.Controls.Add(valueLabel);
        card.Controls.Add(titleLabel);
        return card;
    }


    private Control MakeAnnualSummaryCard(string title, string value, Color backColor)
    {
        var card = new Panel
        {
            Width = 190,
            Height = 82,
            Margin = new Padding(0, 0, 12, 0),
            Padding = new Padding(14, 10, 14, 10),
            BackColor = backColor
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.Transparent
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var titleLabel = new Label
        {
            Text = title,
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 10.2f, FontStyle.Bold),
            ForeColor = Color.FromArgb(51, 65, 85),
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        };
        var valueLabel = new Label
        {
            Text = value,
            Dock = DockStyle.Fill,
            Font = FitAnnualSummaryFont(value),
            ForeColor = Color.FromArgb(15, 23, 42),
            BackColor = Color.Transparent,
            AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft,
            UseCompatibleTextRendering = true
        };

        layout.Controls.Add(titleLabel, 0, 0);
        layout.Controls.Add(valueLabel, 0, 1);
        card.Controls.Add(layout);
        return card;
    }

    private static Font FitAnnualSummaryFont(string value)
    {
        var len = (value ?? "").Length;
        var size = len >= 18 ? 10.5f : len >= 15 ? 11.5f : len >= 12 ? 12.8f : 15.2f;
        return new Font("Microsoft JhengHei UI", size, FontStyle.Bold);
    }

    private void RefreshCategoryChart(DataTable data)
    {
        var rows = data.AsEnumerable()
            .Where(r => r["類型"].ToString() == "Expense")
            .GroupBy(r => r["分類"].ToString() ?? "其他")
            .Select(g => new KeyValuePair<string, int>(g.Key, g.Sum(r => SafeInt(r["金額"]))))
            .OrderByDescending(x => x.Value)
            .Take(8)
            .ToList();
        _categoryChart.Items = rows;
        _categoryChart.Invalidate();
    }

    private void RefreshSavingsAnalysis()
    {
        if (!_uiReady || _assetGrid.IsDisposed) return;

        try
        {
            EnsureSavingsAssetTable();
        }
        catch
        {
            // 若資料庫暫時無法建立表格，不中斷整個記帳頁。
            return;
        }

        var months = GetSavingsMonthSummaries();
        if (months.Count == 0)
        {
            _assetRangeLabel.Text = "目前沒有可分析的存款 / 投資資料。";
            _assetSummaryCards.Controls.Clear();
            _assetDonut.Items = new List<KeyValuePair<string, int>>();
            _assetTrendChart.Items = new List<SavingsMonthSummary>();
            _assetDonut.Invalidate();
            _assetTrendChart.Invalidate();
            _assetGrid.DataSource = null;
            _assetInsightLabel.Text = "目前沒有資料。";
            return;
        }

        var first = months.First().Month;
        var last = months.Last().Month;
        _assetRangeLabel.Text = $"分析區間：{first:yyyy/MM} ～ {last:yyyy/MM}，共 {months.Count} 個月。預設展示 2024/06 至目前月份，適合期末 Demo 直接說明長期累積效果。";

        var latest = months.Last();
        var earliest = months.First();
        var growth = latest.Total - earliest.Total;
        var gainLoss = latest.Total - latest.Cost;
        var gainRate = latest.Cost <= 0 ? 0 : gainLoss * 100.0 / latest.Cost;
        var avgContribution = months.Count == 0 ? 0 : (int)Math.Round(months.Average(x => x.Contribution), 0);
        var latestRows = GetSavingsLatestAssetRows(last);
        var byType = latestRows.AsEnumerable()
            .GroupBy(r => r["類型"].ToString() ?? "其他")
            .Select(g => new KeyValuePair<string, int>(g.Key, g.Sum(r => SafeInt(r["目前金額"]))))
            .OrderByDescending(x => x.Value)
            .ToList();

        var fixedAndCash = byType.Where(x => x.Key is "活存" or "定存" or "緊急預備金").Sum(x => x.Value);
        var investment = Math.Max(0, latest.Total - fixedAndCash);
        var investmentRate = latest.Total <= 0 ? 0 : investment * 100.0 / latest.Total;
        var emergency = byType.FirstOrDefault(x => x.Key == "緊急預備金").Value;
        var topType = byType.FirstOrDefault();

        _assetSummaryCards.Controls.Clear();
        _assetSummaryCards.Controls.Add(MakeAssetSummaryCard("目前總資產", $"NT$ {latest.Total:N0}", Color.FromArgb(238, 242, 255)));
        _assetSummaryCards.Controls.Add(MakeAssetSummaryCard("總成長", $"NT$ {growth:N0}", Color.FromArgb(224, 242, 254)));
        _assetSummaryCards.Controls.Add(MakeAssetSummaryCard("定存/現金", $"NT$ {fixedAndCash:N0}", Color.FromArgb(254, 249, 195)));
        _assetSummaryCards.Controls.Add(MakeAssetSummaryCard("股票基金ETF", $"NT$ {investment:N0}", Color.FromArgb(243, 232, 255)));
        _assetSummaryCards.Controls.Add(MakeAssetSummaryCard("未實現損益", $"NT$ {gainLoss:N0}", gainLoss >= 0 ? Color.FromArgb(220, 252, 231) : Color.FromArgb(255, 228, 230)));
        _assetSummaryCards.Controls.Add(MakeAssetSummaryCard("月均投入", $"NT$ {avgContribution:N0}", Color.FromArgb(241, 245, 249)));
        ResizeAssetSummaryCards();

        _assetTrendChart.Items = months;
        _assetTrendChart.Invalidate();
        _assetDonut.Items = byType;
        _assetDonut.CenterTitle = "目前總資產";
        _assetDonut.CenterValue = $"NT$ {latest.Total:N0}";
        _assetDonut.Invalidate();

        _assetGrid.DataSource = BuildSavingsLatestTable(latestRows);
        FormatSavingsGrid();

        var stability = latest.Total <= 0 ? 0 : fixedAndCash * 100.0 / latest.Total;
        var status = investmentRate <= 35
            ? "配置偏保守，現金與定存比例高，適合學生或低風險展示。"
            : investmentRate <= 60
                ? "配置均衡，定存與投資都有累積，風險分散狀態良好。"
                : "投資部位比例偏高，建議保留足夠緊急預備金並注意波動。";

        _assetInsightLabel.Text =
            $"● 資產狀態：{status}\n\n" +
            $"● 目前總資產：NT$ {latest.Total:N0}\n" +
            $"● 從 {first:yyyy/MM} 到 {last:yyyy/MM} 累積成長：NT$ {growth:N0}\n" +
            $"● 投入成本：NT$ {latest.Cost:N0}\n" +
            $"● 未實現損益：NT$ {gainLoss:N0}（{gainRate:0.#}%）\n" +
            $"● 現金 / 定存 / 預備金：NT$ {fixedAndCash:N0}（{stability:0.#}%）\n" +
            $"● 股票 / 基金 / ETF：NT$ {investment:N0}（{investmentRate:0.#}%）\n" +
            $"● 最大資產類別：{(string.IsNullOrWhiteSpace(topType.Key) ? "無" : topType.Key)}，NT$ {topType.Value:N0}\n" +
            $"● 緊急預備金：NT$ {emergency:N0}\n\n";
    }

    private int SelectedSavingsAssetId()
    {
        if (_assetGrid.CurrentRow == null || _assetGrid.CurrentRow.IsNewRow) return 0;
        if (!_assetGrid.Columns.Contains("AssetId")) return 0;
        return SafeInt(_assetGrid.CurrentRow.Cells["AssetId"].Value);
    }

    private DateTime CurrentSavingsEditMonth()
    {
        var startMonth = new DateTime(_assetStartPicker.Value.Year, _assetStartPicker.Value.Month, 1);
        var endMonth = new DateTime(_assetEndPicker.Value.Year, _assetEndPicker.Value.Month, 1);
        return startMonth > endMonth ? startMonth : endMonth;
    }

    private void OpenSavingsAssetEditor(bool isNew)
    {
        if (!CanEdit())
        {
            MessageBox.Show(QueryService.ReadOnlyMessage, "目前不可編輯", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        EnsureSavingsAssetTable();

        var assetId = isNew ? 0 : SelectedSavingsAssetId();
        DataRow? source = null;
        if (!isNew)
        {
            if (assetId == 0)
            {
                MessageBox.Show("請先在目前資產明細中選取一筆資料，或直接雙擊該列。", "尚未選取資產", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var raw = DatabaseHelper.ExecuteQuery(
                "SELECT AssetId, Month, AssetType, AssetName, Amount, CostAmount, MonthlyContribution, Note FROM SavingsAssets WHERE AssetId=@id",
                DatabaseHelper.P("@id", assetId));
            if (raw.Rows.Count == 0)
            {
                MessageBox.Show("找不到這筆資產資料，請重新整理後再試一次。", "資料不存在", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                RefreshSavingsAnalysis();
                return;
            }
            source = raw.Rows[0];
        }

        using var f = new Form
        {
            Text = isNew ? "新增資產" : "修改資產",
            Size = new Size(620, 780),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            Font = new Font("Microsoft JhengHei UI", 10),
            BackColor = Color.White
        };

        var month = new DateTimePicker
        {
            Width = 340,
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "yyyy 年 M 月",
            ShowUpDown = true,
            Value = isNew
                ? CurrentSavingsEditMonth()
                : DateTime.TryParse(((source == null ? "" : source["Month"]?.ToString()) ?? "") + "-01", out var sourceMonth) ? sourceMonth : CurrentSavingsEditMonth()
        };

        var type = new ComboBox
        {
            Width = 340,
            DropDownStyle = ComboBoxStyle.DropDown,
            AutoCompleteMode = AutoCompleteMode.SuggestAppend,
            AutoCompleteSource = AutoCompleteSource.ListItems
        };
        type.Items.AddRange(SavingsAssetTypes.Cast<object>().ToArray());
        type.Text = isNew ? "活存" : source == null ? "活存" : source["AssetType"]?.ToString() ?? "活存";

        var name = new TextBox
        {
            Width = 340,
            PlaceholderText = "例如：日常帳戶、台股 ETF、科技股零股",
            Text = isNew ? "" : source == null ? "" : source["AssetName"]?.ToString() ?? ""
        };

        var amount = AssetMoneyBox(isNew || source == null ? 0 : SafeInt(source["Amount"]));
        var cost = AssetMoneyBox(isNew || source == null ? 0 : SafeInt(source["CostAmount"]));
        var contribution = AssetMoneyBox(isNew || source == null ? 0 : SafeInt(source["MonthlyContribution"]));
        var note = new TextBox
        {
            Width = 340,
            Height = 76,
            Multiline = true,
            PlaceholderText = "備註，例如：每月定期定額、緊急預備金、低風險資金",
            Text = isNew ? "" : source == null ? "" : source["Note"]?.ToString() ?? ""
        };

        var preview = new Label
        {
            Width = 480,
            Height = 44,
            Font = new Font("Microsoft JhengHei UI", 9.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(67, 56, 202),
            TextAlign = ContentAlignment.MiddleLeft,
            BackColor = Color.FromArgb(238, 242, 255),
            Padding = new Padding(12, 0, 12, 0),
            Margin = new Padding(0, 0, 0, 12)
        };

        void UpdatePreview()
        {
            var gain = amount.Value - cost.Value;
            var rate = cost.Value <= 0 ? 0 : gain * 100M / cost.Value;
            preview.Text = $"預覽：目前金額 NT$ {amount.Value:N0}，投入成本 NT$ {cost.Value:N0}，未實現損益 NT$ {gain:N0}（{rate:0.#}%）";
        }

        amount.ValueChanged += (_, _) => UpdatePreview();
        cost.ValueChanged += (_, _) => UpdatePreview();
        UpdatePreview();

        var save = PrimaryButton(isNew ? "儲存新增資產" : "儲存修改");
        save.Width = 180;
        save.Height = 42;
        save.Margin = new Padding(10, 12, 0, 12);
        save.Click += (_, _) =>
        {
            var cleanType = type.Text.Trim();
            var cleanName = name.Text.Trim();
            if (string.IsNullOrWhiteSpace(cleanType))
            {
                MessageBox.Show("請輸入資產類型。", "欄位未完成", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(cleanName))
            {
                MessageBox.Show("請輸入資產項目名稱。", "欄位未完成", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var saveMonth = new DateTime(month.Value.Year, month.Value.Month, 1);
            var saveAmount = DecimalToInt(amount.Value);
            var saveCost = DecimalToInt(cost.Value);
            var saveContribution = DecimalToInt(contribution.Value);
            var saveNote = note.Text.Trim();

            if (isNew)
            {
                InsertSavingsAssetRecord(saveMonth, cleanType, cleanName, saveAmount, saveCost, saveContribution, saveNote);
                MessageBox.Show("資產新增完成，圖表與分析已更新。", "新增完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                UpdateSavingsAssetRecord(assetId, saveMonth, cleanType, cleanName, saveAmount, saveCost, saveContribution, saveNote);
                MessageBox.Show("資產修改完成，圖表與分析已更新。", "修改完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            _assetEndPicker.Value = saveMonth;
            if (_assetStartPicker.Value > _assetEndPicker.Value) _assetStartPicker.Value = saveMonth;
            f.DialogResult = DialogResult.OK;
            f.Close();
        };

        var cancel = Ui.SecondaryButton("取消");
        cancel.Width = 110;
        cancel.Height = 42;
        cancel.Margin = new Padding(10, 12, 0, 12);
        cancel.Click += (_, _) => f.Close();

        var body = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(34, 28, 34, 18),
            BackColor = Color.White,
            AutoScroll = true
        };
        body.Controls.Add(SectionTitle(isNew ? "新增存款 / 投資資產" : "修改存款 / 投資資產", "未實現損益會自動由「目前金額－投入成本」計算，不需要另外輸入。", 520));
        body.Controls.Add(DialogField("月份", month));
        body.Controls.Add(DialogField("類型", type));
        body.Controls.Add(DialogField("項目名稱", name));
        body.Controls.Add(DialogField("目前金額", amount));
        body.Controls.Add(DialogField("投入成本", cost));
        body.Controls.Add(DialogField("月投入", contribution));
        body.Controls.Add(DialogField("備註", note));
        body.Controls.Add(preview);
        body.Controls.Add(new Label
        {
            Width = 480,
            Height = 34,
            Text = "說明：未實現損益不是獨立欄位；修改「目前金額」或「投入成本」後會自動更新。",
            Font = new Font("Microsoft JhengHei UI", 9.2f),
            ForeColor = Color.FromArgb(71, 85, 105),
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(0, 0, 0, 12)
        });

        var footer = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 72,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Color.FromArgb(248, 250, 252),
            Padding = new Padding(24, 0, 30, 0)
        };
        footer.Controls.Add(save);
        footer.Controls.Add(cancel);

        // 內容區可以捲動，但儲存 / 取消按鈕固定在底部，避免被捲到看不到。
        f.Controls.Add(body);
        f.Controls.Add(footer);
        f.AcceptButton = save;
        f.CancelButton = cancel;

        if (f.ShowDialog(this) == DialogResult.OK)
        {
            RefreshSavingsAnalysis();
        }
    }

    private static NumericUpDown AssetMoneyBox(int value)
    {
        return new NumericUpDown
        {
            Width = 340,
            Maximum = 1000000000,
            Minimum = 0,
            Increment = 100,
            ThousandsSeparator = true,
            Value = Math.Min(1000000000, Math.Max(0, value)),
            Font = new Font("Microsoft JhengHei UI", 15, FontStyle.Bold)
        };
    }

    private static int DecimalToInt(decimal value)
    {
        return (int)Math.Round(value, 0, MidpointRounding.AwayFromZero);
    }

    private void InsertSavingsAssetRecord(DateTime month, string assetType, string assetName, int amount, int costAmount, int monthlyContribution, string note)
    {
        var r = QueryService.Resolve(_session);
        var safeCost = Math.Max(0, costAmount);
        var returnRate = safeCost <= 0 ? 0 : (amount - safeCost) * 100.0 / safeCost;
        DatabaseHelper.ExecuteNonQuery(
            "INSERT INTO SavingsAssets(UserId,FamilyId,Scope,Month,AssetType,AssetName,Amount,CostAmount,MonthlyContribution,ReturnRate,Note,CreatedAt) " +
            "VALUES(@u,@f,@s,@m,@t,@name,@a,@c,@contrib,@rate,@note,@n)",
            DatabaseHelper.P(
                "@u", r.scope is "Family" or "Couple" ? null : r.userId,
                "@f", r.familyId,
                "@s", r.scope,
                "@m", month.ToString("yyyy-MM"),
                "@t", assetType,
                "@name", assetName,
                "@a", Math.Max(0, amount),
                "@c", safeCost,
                "@contrib", Math.Max(0, monthlyContribution),
                "@rate", returnRate,
                "@note", note,
                "@n", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
    }

    private void UpdateSavingsAssetRecord(int assetId, DateTime month, string assetType, string assetName, int amount, int costAmount, int monthlyContribution, string note)
    {
        var r = QueryService.Resolve(_session);
        var where = QueryService.BuildScopeWhere(r);
        var safeCost = Math.Max(0, costAmount);
        var returnRate = safeCost <= 0 ? 0 : (amount - safeCost) * 100.0 / safeCost;
        DatabaseHelper.ExecuteNonQuery(
            $"UPDATE SavingsAssets SET Month=@m, AssetType=@t, AssetName=@name, Amount=@a, CostAmount=@c, MonthlyContribution=@contrib, ReturnRate=@rate, Note=@note WHERE AssetId=@id AND {where}",
            DatabaseHelper.P(
                "@id", assetId,
                "@u", r.userId,
                "@f", r.familyId,
                "@scope", r.scope,
                "@m", month.ToString("yyyy-MM"),
                "@t", assetType,
                "@name", assetName,
                "@a", Math.Max(0, amount),
                "@c", safeCost,
                "@contrib", Math.Max(0, monthlyContribution),
                "@rate", returnRate,
                "@note", note));
    }

    private void DeleteSelectedSavingsAsset()
    {
        if (!CanEdit())
        {
            MessageBox.Show(QueryService.ReadOnlyMessage, "目前不可編輯", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var assetId = SelectedSavingsAssetId();
        if (assetId == 0)
        {
            MessageBox.Show("請先在目前資產明細中選取一筆資料。", "尚未選取資產", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var name = _assetGrid.CurrentRow?.Cells["項目"].Value?.ToString() ?? "這筆資產";
        if (MessageBox.Show($"確定刪除「{name}」？\n刪除後會重新計算存款分析。", "確認刪除", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        var r = QueryService.Resolve(_session);
        var where = QueryService.BuildScopeWhere(r);
        DatabaseHelper.ExecuteNonQuery(
            $"DELETE FROM SavingsAssets WHERE AssetId=@id AND {where}",
            DatabaseHelper.P("@id", assetId, "@u", r.userId, "@f", r.familyId, "@scope", r.scope));
        RefreshSavingsAnalysis();
        MessageBox.Show("資產已刪除，圖表與分析已更新。", "刪除完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private Control MakeAssetSummaryCard(string title, string value, Color backColor)
    {
        var card = new Panel
        {
            Width = 198,
            Height = 88,
            Margin = new Padding(0, 0, 14, 0),
            Padding = new Padding(15, 10, 15, 10),
            BackColor = backColor
        };
        var titleLabel = new Label
        {
            Text = title,
            Dock = DockStyle.Top,
            Height = 26,
            Font = new Font("Microsoft JhengHei UI", 10.2f, FontStyle.Bold),
            ForeColor = Color.FromArgb(51, 65, 85),
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft
        };
        var valueLabel = new Label
        {
            Text = value,
            Dock = DockStyle.Fill,
            Font = FitAnnualSummaryFont(value),
            ForeColor = Color.FromArgb(15, 23, 42),
            BackColor = Color.Transparent,
            AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft
        };
        card.Controls.Add(valueLabel);
        card.Controls.Add(titleLabel);
        return card;
    }

    private void ResizeAssetSummaryCards()
    {
        if (_assetSummaryCards.Width <= 0 || _assetSummaryCards.Controls.Count == 0) return;
        var count = Math.Max(1, _assetSummaryCards.Controls.Count);
        var gap = 14;
        var width = Math.Max(150, (_assetSummaryCards.ClientSize.Width - gap * (count - 1)) / count);
        foreach (Control c in _assetSummaryCards.Controls)
        {
            c.Width = width;
            c.Height = 88;
            c.Margin = new Padding(0, 0, gap, 0);
        }
    }

    private List<SavingsMonthSummary> GetSavingsMonthSummaries()
    {
        var startMonth = new DateTime(_assetStartPicker.Value.Year, _assetStartPicker.Value.Month, 1);
        var endMonth = new DateTime(_assetEndPicker.Value.Year, _assetEndPicker.Value.Month, 1);
        if (startMonth > endMonth)
        {
            var tmp = startMonth;
            startMonth = endMonth;
            endMonth = tmp;
        }

        var r = QueryService.Resolve(_session);
        var where = QueryService.BuildScopeWhere(r);
        var table = DatabaseHelper.ExecuteQuery(
            $"SELECT Month, SUM(Amount) AS Total, SUM(CostAmount) AS Cost, SUM(MonthlyContribution) AS Contribution FROM SavingsAssets WHERE {where} AND Month>=@s AND Month<=@e GROUP BY Month ORDER BY Month",
            DatabaseHelper.P("@u", r.userId, "@f", r.familyId, "@scope", r.scope, "@s", startMonth.ToString("yyyy-MM"), "@e", endMonth.ToString("yyyy-MM")));

        var result = new List<SavingsMonthSummary>();
        foreach (DataRow row in table.Rows)
        {
            if (!DateTime.TryParse((row["Month"]?.ToString() ?? "") + "-01", out var month)) continue;
            result.Add(new SavingsMonthSummary
            {
                Month = month,
                Total = SafeInt(row["Total"]),
                Cost = SafeInt(row["Cost"]),
                Contribution = SafeInt(row["Contribution"])
            });
        }
        return result;
    }

    private DataTable GetSavingsLatestAssetRows(DateTime month)
    {
        var r = QueryService.Resolve(_session);
        var where = QueryService.BuildScopeWhere(r);
        return DatabaseHelper.ExecuteQuery(
            $"SELECT AssetId, Month AS 月份, AssetType AS 類型, AssetName AS 項目, Amount AS 目前金額, CostAmount AS 投入成本, (Amount-CostAmount) AS 未實現損益, MonthlyContribution AS 月投入, Note AS 備註 FROM SavingsAssets WHERE {where} AND Month=@m ORDER BY CASE AssetType WHEN '活存' THEN 1 WHEN '緊急預備金' THEN 2 WHEN '定存' THEN 3 WHEN 'ETF' THEN 4 WHEN '基金' THEN 5 WHEN '股票' THEN 6 ELSE 9 END, AssetName",
            DatabaseHelper.P("@u", r.userId, "@f", r.familyId, "@scope", r.scope, "@m", month.ToString("yyyy-MM")));
    }

    private static DataTable BuildSavingsLatestTable(DataTable raw)
    {
        var table = new DataTable();
        table.Columns.Add("AssetId", typeof(int));
        table.Columns.Add("月份");
        table.Columns.Add("類型");
        table.Columns.Add("項目");
        table.Columns.Add("目前金額");
        table.Columns.Add("投入成本");
        table.Columns.Add("未實現損益");
        table.Columns.Add("月投入");
        table.Columns.Add("備註");

        foreach (DataRow row in raw.Rows)
        {
            table.Rows.Add(
                SafeInt(row["AssetId"]),
                row["月份"]?.ToString() ?? "",
                row["類型"]?.ToString() ?? "",
                row["項目"]?.ToString() ?? "",
                $"NT$ {SafeInt(row["目前金額"]):N0}",
                $"NT$ {SafeInt(row["投入成本"]):N0}",
                $"NT$ {SafeInt(row["未實現損益"]):N0}",
                $"NT$ {SafeInt(row["月投入"]):N0}",
                row["備註"]?.ToString() ?? "");
        }
        return table;
    }

    private void FormatSavingsGrid()
    {
        if (_assetGrid.Columns.Count == 0) return;
        _assetGrid.EnableHeadersVisualStyles = false;
        _assetGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(224, 231, 255);
        _assetGrid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(15, 23, 42);
        _assetGrid.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold);
        _assetGrid.ColumnHeadersHeight = 42;
        _assetGrid.DefaultCellStyle.Font = new Font("Microsoft JhengHei UI", 10);
        _assetGrid.DefaultCellStyle.Padding = new Padding(8, 4, 8, 4);
        _assetGrid.RowTemplate.Height = 40;
        _assetGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        _assetGrid.ScrollBars = ScrollBars.Both;
        _assetGrid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);

        if (_assetGrid.Columns.Contains("AssetId")) _assetGrid.Columns["AssetId"].Visible = false;

        foreach (DataGridViewColumn col in _assetGrid.Columns)
        {
            col.SortMode = DataGridViewColumnSortMode.NotSortable;
            col.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            col.MinimumWidth = 70;
        }

        SetAssetGridColumn("月份", 94, DataGridViewAutoSizeColumnMode.None);
        SetAssetGridColumn("類型", 118, DataGridViewAutoSizeColumnMode.None);
        SetAssetGridColumn("項目", 180, DataGridViewAutoSizeColumnMode.None);
        SetAssetGridColumn("目前金額", 150, DataGridViewAutoSizeColumnMode.None);
        SetAssetGridColumn("投入成本", 150, DataGridViewAutoSizeColumnMode.None);
        SetAssetGridColumn("未實現損益", 165, DataGridViewAutoSizeColumnMode.None);
        if (_assetGrid.Columns.Contains("未實現損益"))
        {
            _assetGrid.Columns["未實現損益"].HeaderText = "未實現損益\n(自動)";
            _assetGrid.Columns["未實現損益"].ToolTipText = "自動計算：目前金額 - 投入成本。請用「修改」調整目前金額或投入成本。";
        }
        SetAssetGridColumn("月投入", 125, DataGridViewAutoSizeColumnMode.None);
        SetAssetGridColumn("備註", 220, DataGridViewAutoSizeColumnMode.Fill);

        foreach (DataGridViewRow row in _assetGrid.Rows)
        {
            if (row.IsNewRow) continue;
            var type = row.Cells["類型"].Value?.ToString() ?? "";
            var back = AssetTypeSoftColor(type);
            row.DefaultCellStyle.BackColor = back;
            row.DefaultCellStyle.SelectionBackColor = Color.FromArgb(199, 210, 254);
            row.DefaultCellStyle.SelectionForeColor = Color.FromArgb(15, 23, 42);
            if (_assetGrid.Columns.Contains("類型")) row.Cells["類型"].Style.Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold);
            foreach (var name in new[] { "目前金額", "投入成本", "未實現損益", "月投入" })
            {
                if (!_assetGrid.Columns.Contains(name)) continue;
                row.Cells[name].Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                row.Cells[name].Style.Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold);
            }
        }
    }

    private void SetAssetGridColumn(string name, int width, DataGridViewAutoSizeColumnMode mode)
    {
        if (!_assetGrid.Columns.Contains(name)) return;
        _assetGrid.Columns[name].AutoSizeMode = mode;
        _assetGrid.Columns[name].MinimumWidth = Math.Min(width, 90);
        if (mode == DataGridViewAutoSizeColumnMode.None) _assetGrid.Columns[name].Width = width;
    }

    private static Color AssetTypeSoftColor(string type) => type switch
    {
        "活存" => Color.FromArgb(239, 246, 255),
        "定存" => Color.FromArgb(254, 249, 195),
        "股票" => Color.FromArgb(243, 232, 255),
        "基金" => Color.FromArgb(237, 233, 254),
        "ETF" => Color.FromArgb(224, 242, 254),
        "緊急預備金" => Color.FromArgb(241, 245, 249),
        _ => Color.White
    };

    private void RefreshAnnualAnalysis()
    {
        if (!_uiReady || _annualGrid.IsDisposed) return;
        var months = GetAnnualMonthSummaries();
        if (months.Count == 0)
        {
            _annualRangeLabel.Text = "請選擇有效的分析區間。";
            _annualSummaryCards.Controls.Clear();
            _annualInsightLabel.Text = "目前沒有可分析的資料。";
            _annualGrid.DataSource = null;
            return;
        }

        var first = months.First().Month;
        var last = months.Last().Month;
        _annualRangeLabel.Text = $"分析區間：{first:yyyy/MM} ～ {last:yyyy/MM}，共 {months.Count} 個月。可用上方欄位自由調整起訖月份。";

        var totalIncome = months.Sum(x => x.Income);
        var totalExpense = months.Sum(x => x.Expense);
        var balance = totalIncome - totalExpense;
        var avgIncome = months.Count == 0 ? 0 : (int)Math.Round(months.Average(x => x.Income), 0);
        var avgExpense = months.Count == 0 ? 0 : (int)Math.Round(months.Average(x => x.Expense), 0);
        var topExpenseMonth = months.OrderByDescending(x => x.Expense).FirstOrDefault();
        var topIncomeMonth = months.OrderByDescending(x => x.Income).FirstOrDefault();
        var bestBalanceMonth = months.OrderByDescending(x => x.Balance).FirstOrDefault();

        _annualSummaryCards.Controls.Clear();
        _annualSummaryCards.Controls.Add(MakeAnnualSummaryCard("區間收入", $"NT$ {totalIncome:N0}", Color.FromArgb(220, 252, 231)));
        _annualSummaryCards.Controls.Add(MakeAnnualSummaryCard("區間支出", $"NT$ {totalExpense:N0}", Color.FromArgb(254, 226, 226)));
        _annualSummaryCards.Controls.Add(MakeAnnualSummaryCard("區間結餘", $"NT$ {balance:N0}", balance >= 0 ? Color.FromArgb(219, 234, 254) : Color.FromArgb(255, 237, 213)));
        _annualSummaryCards.Controls.Add(MakeAnnualSummaryCard("月均支出", $"NT$ {avgExpense:N0}", Color.FromArgb(237, 233, 254)));
        _annualSummaryCards.Controls.Add(MakeAnnualSummaryCard("最高支出月", $"{topExpenseMonth.Month:yyyy/MM}", Color.FromArgb(255, 247, 237)));
        ResizeAnnualSummaryCards();

        var categoryTotals = GetAnnualCategoryTotals(months);
        var topCategory = categoryTotals.OrderByDescending(x => x.Value).FirstOrDefault();

        _annualFundDonut.Income = totalIncome;
        _annualFundDonut.Expense = totalExpense;
        _annualFundDonut.Balance = balance;
        _annualFundDonut.RangeText = $"{first:yyyy/MM}～{last:yyyy/MM}";
        _annualFundDonut.Invalidate();

        _annualCategoryPie.Items = categoryTotals
            .OrderByDescending(x => x.Value)
            .Take(10)
            .Select(x => new KeyValuePair<string, int>(x.Key, x.Value))
            .ToList();
        _annualCategoryPie.Invalidate();

        _annualChart.Items = months;
        _annualChart.Invalidate();

        _annualCategoryChart.Items = _annualCategoryPie.Items;
        _annualCategoryChart.Invalidate();

        _annualGrid.DataSource = BuildAnnualMonthTable(months);
        FormatAnnualGrid();

        var spendRate = totalIncome <= 0 ? 0 : totalExpense * 100.0 / totalIncome;
        var status = balance >= 0
            ? spendRate <= 60 ? "整體很安全，支出占收入比例偏低。"
            : spendRate <= 85 ? "整體正常，但仍可觀察高支出分類。"
            : "接近高支出狀態，建議檢查非必要花費。"
            : "此區間支出大於收入，已出現超支。";

        _annualInsightLabel.Text =
            $"● 收支狀態：{status}\n\n" +
            $"● 平均每月收入：NT$ {avgIncome:N0}\n" +
            $"● 平均每月支出：NT$ {avgExpense:N0}\n" +
            $"● 最高收入月份：{topIncomeMonth.Month:yyyy/MM}，收入 NT$ {topIncomeMonth.Income:N0}\n" +
            $"● 最高支出月份：{topExpenseMonth.Month:yyyy/MM}，支出 NT$ {topExpenseMonth.Expense:N0}\n" +
            $"● 最佳結餘月份：{bestBalanceMonth.Month:yyyy/MM}，結餘 NT$ {bestBalanceMonth.Balance:N0}\n" +
            $"● 最大支出分類：{(string.IsNullOrWhiteSpace(topCategory.Key) ? "無" : topCategory.Key)}，共 NT$ {topCategory.Value:N0}\n\n" +
            $"建議：先從最大支出分類開始檢查，若是必要支出可保留；若是娛樂、零食或衝動消費，最適合設定下月預算上限。";
    }

    private List<AnnualMonthFinance> GetAnnualMonthSummaries()
    {
        var startMonth = new DateTime(_annualStartPicker.Value.Year, _annualStartPicker.Value.Month, 1);
        var endMonth = new DateTime(_annualEndPicker.Value.Year, _annualEndPicker.Value.Month, 1);

        if (startMonth > endMonth)
        {
            var tmp = startMonth;
            startMonth = endMonth;
            endMonth = tmp;
        }

        var months = new List<AnnualMonthFinance>();
        var monthCount = ((endMonth.Year - startMonth.Year) * 12) + endMonth.Month - startMonth.Month + 1;
        if (monthCount > 60)
        {
            endMonth = startMonth.AddMonths(59);
            monthCount = 60;
        }

        for (var i = 0; i < monthCount; i++)
        {
            var m = startMonth.AddMonths(i);
            var data = ExpenseService.GetExpenses(_session, m.ToString("yyyy-MM"));
            months.Add(new AnnualMonthFinance
            {
                Month = m,
                Income = SumAmount(data, "Income"),
                Expense = SumAmount(data, "Expense")
            });
        }
        return months;
    }

    private Dictionary<string, int> GetAnnualCategoryTotals(List<AnnualMonthFinance> months)
    {
        var categoryTotals = new Dictionary<string, int>();
        foreach (var month in months)
        {
            var data = ExpenseService.GetExpenses(_session, month.Month.ToString("yyyy-MM"));
            foreach (DataRow row in data.Rows)
            {
                if (row["類型"].ToString() != "Expense") continue;
                var category = row["分類"].ToString() ?? "其他";
                categoryTotals[category] = categoryTotals.TryGetValue(category, out var old) ? old + SafeInt(row["金額"]) : SafeInt(row["金額"]);
            }
        }
        return categoryTotals;
    }

    private static DataTable BuildAnnualMonthTable(List<AnnualMonthFinance> months)
    {
        var table = new DataTable();
        table.Columns.Add("月份");
        table.Columns.Add("收入");
        table.Columns.Add("支出");
        table.Columns.Add("結餘");
        table.Columns.Add("支出率");

        foreach (var m in months)
        {
            var rate = m.Income <= 0 ? "-" : $"{m.Expense * 100.0 / m.Income:0}%";
            table.Rows.Add(
                m.Month.ToString("yyyy/MM"),
                $"NT$ {m.Income:N0}",
                $"NT$ {m.Expense:N0}",
                $"NT$ {m.Balance:N0}",
                rate);
        }

        return table;
    }

    private void FormatAnnualGrid()
    {
        _annualGrid.EnableHeadersVisualStyles = false;
        _annualGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(226, 232, 240);
        _annualGrid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(15, 23, 42);
        _annualGrid.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold);
        _annualGrid.DefaultCellStyle.Font = new Font("Microsoft JhengHei UI", 10);
        _annualGrid.DefaultCellStyle.Padding = new Padding(8, 4, 8, 4);
        _annualGrid.RowTemplate.Height = 36;
        _annualGrid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);

        foreach (DataGridViewColumn col in _annualGrid.Columns)
        {
            col.SortMode = DataGridViewColumnSortMode.NotSortable;
            col.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        }

        foreach (DataGridViewRow row in _annualGrid.Rows)
        {
            if (row.IsNewRow) continue;
            var balanceText = row.Cells["結餘"].Value?.ToString() ?? "";
            if (balanceText.Contains("-"))
            {
                row.DefaultCellStyle.BackColor = Color.FromArgb(255, 237, 213);
                row.DefaultCellStyle.ForeColor = Color.FromArgb(154, 52, 18);
            }
        }
    }

    private void PrepareNewExpenseEntry()
    {
        ClearForm();
        SetInputType("Expense");
        _date.Value = DateTime.Today;
        _monthPicker.Value = DateTime.Today;
        _dayPicker.Value = DateTime.Today;
        _timeScope = "Month";
        _detailType = "All";
        RefreshDetailButtons();
        LoadData();
        _selectionHint.Text = "已切換成新增模式：填金額與備註後，按左側「＋ 新增」即可儲存。";
        _amount.Focus();
    }

    private void Add()
    {
        if (!CanEdit()) { MessageBox.Show("目前模式是唯讀，不能修改個人私人資料。"); return; }
        if (_amount.Value <= 0) { MessageBox.Show("金額必須大於 0。"); return; }
        if (string.IsNullOrWhiteSpace(_category.Text)) { MessageBox.Show("請選擇分類。"); return; }

        ExpenseService.Add(_session, _date.Value, _inputType, _category.Text, StorageAmountNtd(), BuildStoredNote());
        MessageBox.Show(RewardService.GetRandomEncouragement("Accounting"));
        if (_timeScope == "Day") _dayPicker.Value = _date.Value.Date;
        ClearForm(keepTypeAndCategory: true);
        LoadData();
    }

    private void UpdateExpense()
    {
        if (!CanEdit()) { MessageBox.Show("目前模式是唯讀。"); return; }
        if (RowId() == 0) { MessageBox.Show("請先在右側明細分頁選取一筆資料。"); return; }
        if (_amount.Value <= 0) { MessageBox.Show("金額必須大於 0。"); return; }
        var savedAmount = StorageAmountNtd();
        ExpenseService.Update(RowId(), _date.Value, _inputType, _category.Text, savedAmount, BuildStoredNote());
        LoadData();
        _selectionHint.Text = $"修改完成：已儲存為 NT$ {savedAmount:N0}。";
        MessageBox.Show($"修改完成，已儲存為 NT$ {savedAmount:N0}。", "記帳已更新", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void Delete()
    {
        if (!CanEdit()) { MessageBox.Show("目前模式是唯讀。"); return; }
        if (RowId() == 0) { MessageBox.Show("請先在右側明細分頁選取一筆資料。"); return; }
        if (MessageBox.Show("確定刪除這筆記帳？", "確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        {
            ExpenseService.Delete(RowId());
            ClearForm();
            LoadData();
        }
    }

    private void ClearForm(bool keepTypeAndCategory = false)
    {
        _amount.Value = 0;
        _note.Clear();
        _date.Value = DateTime.Today;
        _currency.SelectedItem = "TWD";
        _rateToTwd.Value = 1M;
        UpdateConvertedHint();
        if (!keepTypeAndCategory) SetInputType("Expense");
    }

    private void FillFromGrid()
    {
        if (_grid.CurrentRow == null || _grid.CurrentRow.IsNewRow) return;
        DateTime.TryParse(Page.Cell(_grid.CurrentRow, 1), out var d);
        if (d.Year > 1900) _date.Value = d;
        SetInputType(Page.Cell(_grid.CurrentRow, 2) == "Income" || Page.Cell(_grid.CurrentRow, 2) == "收入" ? "Income" : "Expense");
        _category.Text = Page.Cell(_grid.CurrentRow, 3);
        var rawNote = Page.Cell(_grid.CurrentRow, 6);
        if (!TryLoadCurrencyMeta(rawNote))
        {
            _currency.SelectedItem = "TWD";
            _rateToTwd.Value = 1M;
            if (decimal.TryParse(Page.Cell(_grid.CurrentRow, 4).Replace("NT$", "").Replace(",", "").Trim(), out var amount))
            {
                _amount.Value = Math.Min(_amount.Maximum, Math.Max(0, amount));
            }
            _note.Text = rawNote;
            UpdateConvertedHint();
        }
        _selectionHint.Text = "已選取一筆資料：可按左側修改/刪除，也可雙擊資料列直接編輯。";
    }

    private void Grid_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _grid.Rows.Count) return;
        _grid.CurrentCell = _grid.Rows[e.RowIndex].Cells[Math.Max(0, e.ColumnIndex)];
        FillFromGrid();
        OpenEditDialogFromCurrentRow();
    }

    private void OpenEditDialogFromCurrentRow()
    {
        var id = RowId();
        if (id == 0) return;
        if (!CanEdit()) { MessageBox.Show("目前模式是唯讀，不能修改。"); return; }

        var editDate = _date.Value;
        var editType = _inputType;
        var editCategory = _category.Text;
        var editAmount = _amount.Value;
        var editCurrency = string.IsNullOrWhiteSpace(_currency.Text) ? "TWD" : _currency.Text;
        var editRate = _rateToTwd.Value;
        var editNote = _note.Text;

        using var f = new Form
        {
            Text = "修改記帳",
            Size = new Size(600, 760),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            Font = new Font("Microsoft JhengHei UI", 10),
            BackColor = Color.White
        };

        var date = new DateTimePicker
        {
            Value = editDate,
            Width = 320,
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "yyyy/MM/dd"
        };
        var type = new ComboBox { Width = 320, DropDownStyle = ComboBoxStyle.DropDownList };
        type.Items.AddRange(["支出", "收入"]);
        type.SelectedItem = editType == "Income" ? "收入" : "支出";
        var category = new ComboBox { Width = 320, DropDownStyle = ComboBoxStyle.DropDownList };
        var amount = new NumericUpDown
        {
            Width = 320,
            Maximum = 10000000,
            ThousandsSeparator = true,
            Value = Math.Min(10000000, Math.Max(0, editAmount)),
            Font = new Font("Microsoft JhengHei UI", 16, FontStyle.Bold)
        };
        var note = new TextBox { Width = 320, Text = editNote };

        var currency = new ComboBox { Width = 90, DropDownStyle = ComboBoxStyle.DropDownList };
        currency.Items.AddRange(new object[] { "TWD", "USD", "JPY", "KRW", "CNY", "HKD", "EUR", "GBP", "AUD", "CAD", "SGD", "THB" });
        currency.SelectedItem = currency.Items.Contains(editCurrency) ? editCurrency : "TWD";
        var rate = new NumericUpDown
        {
            DecimalPlaces = 4,
            Minimum = 0.0001M,
            Maximum = 100000M,
            Increment = 0.1M,
            Value = Math.Min(100000M, Math.Max(0.0001M, editCurrency == "TWD" ? 1M : editRate)),
            Width = 110,
            ThousandsSeparator = true
        };
        var fetch = SecondaryActionButton("抓匯率");
        fetch.Width = 88;
        fetch.Height = 34;
        fetch.Dock = DockStyle.None;
        fetch.Margin = new Padding(8, 0, 0, 0);
        var convertHint = new Label
        {
            Width = 420,
            Height = 28,
            ForeColor = Color.FromArgb(100, 116, 139),
            Font = new Font("Microsoft JhengHei UI", 9),
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(0, 4, 0, 0)
        };

        void UpdateDialogCurrencyHint()
        {
            var code = currency.Text;
            if (code == "TWD")
            {
                rate.Value = 1M;
                rate.Enabled = false;
                fetch.Enabled = false;
                convertHint.Text = "以新台幣 NT$ 記帳。";
                return;
            }
            rate.Enabled = true;
            fetch.Enabled = true;
            var nt = Math.Round(amount.Value * rate.Value, 0, MidpointRounding.AwayFromZero);
            convertHint.Text = $"{amount.Value:N2} {code} × {rate.Value:N4} ≈ NT$ {nt:N0}。";
        }

        var currencyRow = new FlowLayoutPanel
        {
            Width = 420,
            Height = 72,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
            BackColor = Color.White
        };
        currencyRow.Controls.Add(currency);
        currencyRow.Controls.Add(new Label
        {
            Text = "→ NT$",
            Width = 58,
            Height = 34,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Microsoft JhengHei UI", 9, FontStyle.Bold),
            ForeColor = Color.FromArgb(71, 85, 105)
        });
        currencyRow.Controls.Add(rate);
        currencyRow.Controls.Add(fetch);
        currencyRow.Controls.Add(convertHint);

        currency.SelectedIndexChanged += (_, _) => UpdateDialogCurrencyHint();
        rate.ValueChanged += (_, _) => UpdateDialogCurrencyHint();
        amount.ValueChanged += (_, _) => UpdateDialogCurrencyHint();
        fetch.Click += async (_, _) =>
        {
            if (currency.Text == "TWD") return;
            try
            {
                fetch.Enabled = false;
                fetch.Text = "更新中";
                var latest = await ExchangeRateClient.GetRateToTwdAsync(currency.Text);
                rate.Value = Math.Min(rate.Maximum, Math.Max(rate.Minimum, latest));
                UpdateDialogCurrencyHint();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"匯率更新失敗，可先手動輸入匯率。\n{ex.Message}", "匯率更新失敗", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                fetch.Text = "抓匯率";
                fetch.Enabled = currency.Text != "TWD";
            }
        };
        UpdateDialogCurrencyHint();

        void RefreshEditCategories()
        {
            var old = category.Text;
            category.Items.Clear();
            category.Items.AddRange(type.Text == "收入" ? IncomeCategories : ExpenseCategories);
            if (!string.IsNullOrWhiteSpace(old) && category.Items.Contains(old)) category.Text = old;
            else if (!string.IsNullOrWhiteSpace(editCategory) && category.Items.Contains(editCategory)) category.Text = editCategory;
            else if (category.Items.Count > 0) category.SelectedIndex = 0;
        }
        type.SelectedIndexChanged += (_, _) => RefreshEditCategories();
        RefreshEditCategories();

        var save = PrimaryButton("儲存修改");
        save.Width = 320;
        save.Dock = DockStyle.None;
        save.Click += (_, _) =>
        {
            if (amount.Value <= 0) { MessageBox.Show("金額必須大於 0。"); return; }
            if (string.IsNullOrWhiteSpace(category.Text)) { MessageBox.Show("請選擇分類。"); return; }

            var code = currency.Text;
            var storageAmount = (int)Math.Round(amount.Value * (code == "TWD" ? 1M : rate.Value), 0, MidpointRounding.AwayFromZero);
            var cleanNote = StripCurrencyMeta(note.Text.Trim());
            var saveNote = cleanNote;
            if (code != "TWD")
            {
                var meta = $"原幣 {code} {amount.Value:N2} × 匯率 {rate.Value:N4} = NT$ {storageAmount:N0}";
                saveNote = string.IsNullOrWhiteSpace(cleanNote) ? $"（{meta}）" : $"{cleanNote}（{meta}）";
            }

            ExpenseService.Update(id, date.Value, type.Text == "收入" ? "Income" : "Expense", category.Text, storageAmount, saveNote);
            MessageBox.Show($"修改完成，已儲存為 NT$ {storageAmount:N0}。", "記帳已更新", MessageBoxButtons.OK, MessageBoxIcon.Information);
            f.DialogResult = DialogResult.OK;
            f.Close();
        };

        var body = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(34, 28, 34, 20),
            BackColor = Color.White
        };
        body.Controls.Add(SectionTitle("雙擊快速修改", "按「儲存修改」後會跳出完成提示，並更新右側明細。", 480));
        body.Controls.Add(DialogField("日期", date));
        body.Controls.Add(DialogField("類型", type));
        body.Controls.Add(DialogField("分類", category));
        body.Controls.Add(DialogField("金額", amount));
        body.Controls.Add(DialogField("幣別 / 匯率", currencyRow));
        body.Controls.Add(DialogField("備註", note));
        body.Controls.Add(save);
        f.Controls.Add(body);

        if (f.ShowDialog(this) == DialogResult.OK)
        {
            LoadData();
            _selectionHint.Text = "修改完成。";
        }
    }

    private static Control DialogField(string caption, Control input)
    {
        var boxHeight = input is TextBox textBox && textBox.Multiline
            ? 124
            : caption.Contains("幣別") ? 116 : caption.Contains("金額") ? 86 : 74;
        var box = new Panel { Width = 460, Height = boxHeight, BackColor = Color.White, Margin = new Padding(0, 0, 0, 12) };
        var label = new Label
        {
            Text = caption,
            Dock = DockStyle.Top,
            Height = 26,
            Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold),
            ForeColor = Color.FromArgb(51, 65, 85)
        };
        input.Left = 0;
        input.Top = 32;
        box.Controls.Add(input);
        box.Controls.Add(label);
        return box;
    }

    private void FormatExpenseGrid()
    {
        if (_grid.Columns.Count == 0) return;

        var month = CurrentDetailMonthNumber();
        var headerBack = MonthTableCellColor(month);
        var canvasBack = MonthCanvasColor(month);
        var border = MonthBorderColor(month);

        _grid.EnableHeadersVisualStyles = false;
        _grid.BackgroundColor = canvasBack;
        _grid.GridColor = Color.FromArgb(203, 213, 225);
        _grid.BorderStyle = BorderStyle.FixedSingle;
        _grid.ColumnHeadersDefaultCellStyle.BackColor = headerBack;
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(15, 23, 42);
        _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold);
        _grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = headerBack;
        _grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.FromArgb(15, 23, 42);
        _grid.ColumnHeadersHeight = 44;
        _grid.DefaultCellStyle.Font = new Font("Microsoft JhengHei UI", 10);
        _grid.DefaultCellStyle.Padding = new Padding(10, 5, 10, 5);
        _grid.RowTemplate.Height = 48;
        _grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = false;
        _grid.AlternatingRowsDefaultCellStyle.BackColor = MonthTableRowColor(month);
        _grid.AlternatingRowsDefaultCellStyle.SelectionBackColor = MonthSelectionColor(month);

        if (_grid.Columns.Contains("編號")) _grid.Columns["編號"].Visible = false;
        if (_grid.Columns.Contains("範圍")) _grid.Columns["範圍"].Visible = false;

        SetGridColumn("日期", 150, DataGridViewAutoSizeColumnMode.None);
        SetGridColumn("類型", 95, DataGridViewAutoSizeColumnMode.None);
        SetGridColumn("分類", 130, DataGridViewAutoSizeColumnMode.None);
        SetGridColumn("金額", 190, DataGridViewAutoSizeColumnMode.None);
        SetGridColumn("備註", 260, DataGridViewAutoSizeColumnMode.Fill);

        if (_grid.Columns.Contains("金額"))
        {
            _grid.Columns["金額"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _grid.Columns["金額"].DefaultCellStyle.Font = new Font("Microsoft JhengHei UI", 10.5f, FontStyle.Bold);
        }

        foreach (DataGridViewColumn col in _grid.Columns)
        {
            col.SortMode = DataGridViewColumnSortMode.NotSortable;
            col.DefaultCellStyle.SelectionBackColor = MonthSelectionColor(month);
            col.DefaultCellStyle.SelectionForeColor = Color.FromArgb(15, 23, 42);
        }

        ApplyExpenseRowColors();
    }

    private void ApplyExpenseRowColors()
    {
        if (!_grid.Columns.Contains("類型")) return;

        var month = CurrentDetailMonthNumber();
        var monthSelectedBack = MonthSelectionColor(month);

        using var boldFont = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold);
        using var typeFont = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold);

        foreach (DataGridViewRow row in _grid.Rows)
        {
            if (row.IsNewRow) continue;

            var typeText = row.Cells["類型"].Value?.ToString() ?? "";
            var isIncome = typeText == "Income" || typeText == "收入";
            var isExpense = typeText == "Expense" || typeText == "支出";
            if (!isIncome && !isExpense) continue;

            // 收入維持綠色語意、支出維持紅色語意，但改成低飽和、柔和的 App 卡片配色。
            var rowBack = isIncome ? IncomeRowBackColor() : ExpenseRowBackColor();
            var badgeBack = isIncome ? IncomeBadgeBackColor() : ExpenseBadgeBackColor();
            var badgeFore = isIncome ? IncomeTextColor() : ExpenseTextColor();
            var selectedBack = isIncome ? IncomeSelectedBackColor() : ExpenseSelectedBackColor();
            var leftCellBack = isIncome ? IncomeLeftCellBackColor() : ExpenseLeftCellBackColor();

            row.DefaultCellStyle.BackColor = rowBack;
            row.DefaultCellStyle.SelectionBackColor = selectedBack;
            row.DefaultCellStyle.ForeColor = Color.FromArgb(15, 23, 42);
            row.DefaultCellStyle.SelectionForeColor = Color.FromArgb(15, 23, 42);
            row.DefaultCellStyle.Font = (Font)boldFont.Clone();

            row.Cells["類型"].Style.BackColor = badgeBack;
            row.Cells["類型"].Style.SelectionBackColor = selectedBack;
            row.Cells["類型"].Style.ForeColor = badgeFore;
            row.Cells["類型"].Style.SelectionForeColor = badgeFore;
            row.Cells["類型"].Style.Font = (Font)typeFont.Clone();

            if (_grid.Columns.Contains("日期"))
            {
                row.Cells["日期"].Style.BackColor = leftCellBack;
                row.Cells["日期"].Style.SelectionBackColor = selectedBack;
                row.Cells["日期"].Style.ForeColor = Color.FromArgb(15, 23, 42);
                row.Cells["日期"].Style.SelectionForeColor = Color.FromArgb(15, 23, 42);
                row.Cells["日期"].Style.Font = (Font)typeFont.Clone();
            }

            if (_grid.Columns.Contains("分類"))
            {
                row.Cells["分類"].Style.ForeColor = Color.FromArgb(15, 23, 42);
                row.Cells["分類"].Style.Font = (Font)typeFont.Clone();
            }

            if (_grid.Columns.Contains("金額"))
            {
                row.Cells["金額"].Style.ForeColor = badgeFore;
                row.Cells["金額"].Style.SelectionForeColor = badgeFore;
                row.Cells["金額"].Style.Font = (Font)boldFont.Clone();
            }

            if (_grid.Columns.Contains("備註"))
            {
                row.Cells["備註"].Style.BackColor = rowBack;
                row.Cells["備註"].Style.SelectionBackColor = selectedBack;
            }
        }
    }

    private void SetGridColumn(string name, int width, DataGridViewAutoSizeColumnMode mode)
    {
        if (!_grid.Columns.Contains(name)) return;
        _grid.Columns[name].AutoSizeMode = mode;
        _grid.Columns[name].MinimumWidth = width;
        if (mode == DataGridViewAutoSizeColumnMode.None) _grid.Columns[name].Width = width;
    }


    private void Grid_RowPostPaint(object? sender, DataGridViewRowPostPaintEventArgs e)
    {
        if (_grid.Columns.Count == 0 || !_grid.Columns.Contains("日期")) return;
        if (e.RowIndex < 0 || e.RowIndex >= _grid.Rows.Count) return;
        var row = _grid.Rows[e.RowIndex];
        if (row.IsNewRow) return;

        var dateText = row.Cells["日期"].Value?.ToString() ?? "";
        if (!DateTime.TryParse(dateText, out var currentDate)) return;

        var isFirstRowOfDate = e.RowIndex == 0;
        if (!isFirstRowOfDate)
        {
            var previousText = _grid.Rows[e.RowIndex - 1].Cells["日期"].Value?.ToString() ?? "";
            isFirstRowOfDate = !DateTime.TryParse(previousText, out var previousDate) || previousDate.Date != currentDate.Date;
        }

        var isLastRowOfDate = e.RowIndex == _grid.Rows.Count - 1;
        if (!isLastRowOfDate)
        {
            var nextText = _grid.Rows[e.RowIndex + 1].Cells["日期"].Value?.ToString() ?? "";
            isLastRowOfDate = !DateTime.TryParse(nextText, out var nextDate) || nextDate.Date != currentDate.Date;
        }

        var left = _grid.RowHeadersVisible ? _grid.RowHeadersWidth : 0;
        var right = _grid.ClientSize.Width - 1;
        var width = Math.Max(1, right - left);
        var yTop = Math.Max(_grid.ColumnHeadersHeight, e.RowBounds.Top);
        var yBottom = Math.Max(yTop + 1, e.RowBounds.Bottom - 7);
        var rowHeight = Math.Max(1, e.RowBounds.Height);
        var topThickness = 8;
        var bottomThickness = 8;
        var sideThickness = 6;
        var borderColor = DateDividerColor(currentDate.Date);
        var darkColor = ControlPaint.Dark(borderColor);
        var deepShadowColor = ControlPaint.DarkDark(borderColor);
        var lightColor = ControlPaint.LightLight(borderColor);

        using var borderBrush = new SolidBrush(borderColor);
        using var darkBrush = new SolidBrush(Color.FromArgb(210, darkColor));
        using var deepShadowBrush = new SolidBrush(Color.FromArgb(95, deepShadowColor));
        using var highlightBrush = new SolidBrush(Color.FromArgb(190, lightColor));
        using var softBrush = new SolidBrush(Color.FromArgb(38, borderColor));

        // 同一天的資料視為同一張卡片：上下用「亮面 + 主色 + 陰影」做出立體分隔線。
        if (isFirstRowOfDate)
        {
            e.Graphics.FillRectangle(highlightBrush, left, yTop, width, 2);
            e.Graphics.FillRectangle(borderBrush, left, yTop + 2, width, 4);
            e.Graphics.FillRectangle(darkBrush, left, yTop + 6, width, 2);
            e.Graphics.FillRectangle(softBrush, left, yTop + topThickness, width, 2);
        }

        if (isLastRowOfDate)
        {
            e.Graphics.FillRectangle(highlightBrush, left, yBottom, width, 1);
            e.Graphics.FillRectangle(borderBrush, left, yBottom + 1, width, 4);
            e.Graphics.FillRectangle(darkBrush, left, yBottom + 5, width, 2);
            e.Graphics.FillRectangle(deepShadowBrush, left, yBottom + 7, width, 2);
        }

        // 左右也補上立體邊框，讓同日多筆資料更像一整塊卡片。
        e.Graphics.FillRectangle(darkBrush, left, yTop, 2, rowHeight);
        e.Graphics.FillRectangle(borderBrush, left + 2, yTop, sideThickness - 2, rowHeight);
        e.Graphics.FillRectangle(highlightBrush, left + sideThickness, yTop, 1, rowHeight);

        e.Graphics.FillRectangle(highlightBrush, right - sideThickness - 1, yTop, 1, rowHeight);
        e.Graphics.FillRectangle(borderBrush, right - sideThickness, yTop, sideThickness - 2, rowHeight);
        e.Graphics.FillRectangle(darkBrush, right - 2, yTop, 2, rowHeight);
    }

    private void Grid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.Value == null || e.ColumnIndex < 0) return;
        var col = _grid.Columns[e.ColumnIndex].Name;
        if (col == "類型")
        {
            var value = e.Value.ToString();
            e.Value = value == "Income" ? "收入" : value == "Expense" ? "支出" : value;
            e.FormattingApplied = true;
        }
        else if (col == "金額" && int.TryParse(e.Value.ToString(), out var amount))
        {
            e.Value = $"NT$ {amount:N0}";
            e.FormattingApplied = true;
        }
        else if (col == "日期" && DateTime.TryParse(e.Value.ToString(), out var date))
        {
            e.Value = date.ToString("yyyy-MM-dd");
            e.FormattingApplied = true;
        }
    }

    private static Panel Card(Padding padding, Padding margin)
    {
        return new Panel
        {
            Dock = DockStyle.Fill,
            Padding = padding,
            Margin = margin,
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };
    }

    private static Control SectionTitle(string title, string subtitle, int width)
    {
        var box = new Panel { Width = width, Height = 60, BackColor = Color.White, Margin = new Padding(0) };
        var t = new Label
        {
            Text = title,
            Dock = DockStyle.Top,
            Height = 32,
            Font = new Font("Microsoft JhengHei UI", 13, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42)
        };
        var s = new Label
        {
            Text = subtitle,
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 9),
            ForeColor = Color.FromArgb(100, 116, 139),
            AutoEllipsis = true
        };
        box.Controls.Add(s);
        box.Controls.Add(t);
        return box;
    }

    private Button QuickAmountButton(string text, int value)
    {
        var b = new Button
        {
            Text = text,
            Width = 96,
            Height = 38,
            Margin = new Padding(0, 0, 8, 8),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(239, 246, 255),
            ForeColor = Color.FromArgb(30, 64, 175),
            Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold)
        };
        b.FlatAppearance.BorderColor = Color.FromArgb(191, 219, 254);
        b.Click += (_, _) => _amount.Value = Math.Min(_amount.Maximum, value);
        return b;
    }

    private Button ChipButton(string text, Color backColor)
    {
        var b = new Button
        {
            Text = text,
            Width = 100,
            Height = 40,
            Margin = new Padding(0, 0, 8, 8),
            FlatStyle = FlatStyle.Flat,
            BackColor = backColor,
            ForeColor = Color.FromArgb(15, 23, 42),
            Font = new Font("Microsoft JhengHei UI", 9, FontStyle.Bold)
        };
        b.FlatAppearance.BorderSize = 0;
        return b;
    }

    private static Label Caption(string text)
    {
        return new Label
        {
            Text = text,
            AutoSize = false,
            Width = 48,
            Height = 36,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold),
            ForeColor = Color.FromArgb(51, 65, 85),
            Margin = new Padding(0, 0, 4, 0)
        };
    }

    private static Button PrimaryButton(string text)
    {
        var b = new Button
        {
            Text = text,
            Height = 40,
            Dock = DockStyle.Fill,
            Margin = new Padding(6),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(59, 130, 246),
            ForeColor = Color.White,
            Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold)
        };
        b.FlatAppearance.BorderSize = 0;
        return b;
    }

    private static Button SecondaryActionButton(string text)
    {
        var b = new Button
        {
            Text = text,
            Height = 40,
            Dock = DockStyle.Fill,
            Margin = new Padding(6),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(241, 245, 249),
            ForeColor = Color.FromArgb(15, 23, 42),
            Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold)
        };
        b.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        return b;
    }

    private static Button HeaderPrimaryButton(string text)
    {
        var b = new Button
        {
            Text = text,
            Height = 36,
            Dock = DockStyle.Fill,
            Margin = new Padding(4, 6, 0, 0),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(59, 130, 246),
            ForeColor = Color.White,
            Font = new Font("Microsoft JhengHei UI", 9.5f, FontStyle.Bold),
            UseVisualStyleBackColor = false
        };
        b.FlatAppearance.BorderSize = 0;
        return b;
    }

    private static Button NavButton(string text)
    {
        var b = SecondaryActionButton(text);
        b.Height = 34;
        b.Dock = DockStyle.Fill;
        b.Margin = new Padding(4, 6, 0, 0);
        b.Font = new Font("Microsoft JhengHei UI", 9.3f, FontStyle.Bold);
        return b;
    }

    private static void ConfigureTypeButton(Button button, string text)
    {
        button.Text = text;
        button.Dock = DockStyle.Fill;
        button.Margin = new Padding(0, 0, 8, 0);
        button.FlatStyle = FlatStyle.Flat;
        button.Font = new Font("Microsoft JhengHei UI", 13, FontStyle.Bold);
    }

    private static void ConfigureSegmentButton(Button button, string text)
    {
        button.Text = text;
        button.Width = text.Length >= 4 ? 102 : 74;
        button.Height = 34;
        button.Dock = DockStyle.None;
        button.Margin = new Padding(0, 0, 8, 0);
        button.FlatStyle = FlatStyle.Flat;
        button.Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold);
    }

    private static Font FitMoneyFont(string value)
    {
        var len = (value ?? "").Length;
        var size = len >= 18 ? 12f : len >= 15 ? 13f : len >= 12 ? 15f : 18f;
        return new Font("Microsoft JhengHei UI", size, FontStyle.Bold);
    }

    private static string ToTypeValue(string text) => text == "收入" || text == "Income" ? "Income" : "Expense";
    private static int SafeInt(object value) => int.TryParse(value?.ToString(), out var n) ? n : 0;
    private static int SumAmount(DataTable data, string type) => data.AsEnumerable().Where(r => r["類型"].ToString() == type).Sum(r => SafeInt(r["金額"]));
}


public static class ExchangeRateClient
{
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(8) };

    public static async Task<decimal> GetRateToTwdAsync(string currencyCode)
    {
        if (string.Equals(currencyCode, "TWD", StringComparison.OrdinalIgnoreCase)) return 1M;
        var code = currencyCode.Trim().ToUpperInvariant();
        var json = await Client.GetStringAsync($"https://open.er-api.com/v6/latest/{Uri.EscapeDataString(code)}");
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (root.TryGetProperty("result", out var result) && result.GetString() != "success")
        {
            throw new InvalidOperationException("匯率 API 回傳失敗，請稍後再試或手動輸入匯率。");
        }
        if (!root.TryGetProperty("rates", out var rates) || !rates.TryGetProperty("TWD", out var twd))
        {
            throw new InvalidOperationException("找不到 TWD 匯率資料。");
        }
        return (decimal)twd.GetDouble();
    }
}



public sealed class AnnualFundDonut : Control
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Income { get; set; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Expense { get; set; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Balance { get; set; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string RangeText { get; set; } = "";

    public AnnualFundDonut()
    {
        DoubleBuffered = true;
        // 原本 420x260 會在卡片高度不足時把圓形圖硬撐大，造成底部被 parent 裁掉。
        MinimumSize = new Size(320, 190);
        Font = new Font("Microsoft JhengHei UI", 10);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.Clear(Color.White);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        using var dark = new SolidBrush(Color.FromArgb(15, 23, 42));
        using var muted = new SolidBrush(Color.FromArgb(100, 116, 139));
        using var expenseBrush = new SolidBrush(Color.FromArgb(248, 113, 113));
        using var remainBrush = new SolidBrush(Color.FromArgb(96, 165, 250));
        using var overBrush = new SolidBrush(Color.FromArgb(251, 146, 60));
        using var trackBrush = new SolidBrush(Color.FromArgb(226, 232, 240));
        using var titleFont = new Font("Microsoft JhengHei UI", 12, FontStyle.Bold);
        using var valueFont = new Font("Microsoft JhengHei UI", FitAnnualAmountFont(Math.Abs(Balance)), FontStyle.Bold);
        using var smallFont = new Font("Microsoft JhengHei UI", 9.5f);
        using var legendTitleFont = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold);
        using var legendValueFont = new Font("Microsoft JhengHei UI", 10);

        if (Income <= 0 && Expense <= 0)
        {
            e.Graphics.DrawString("這段期間沒有收入或支出資料。", titleFont, muted, 20, 20);
            return;
        }

        if (Width < 260 || Height < 150)
        {
            e.Graphics.DrawString($"結餘 NT$ {Balance:N0}", titleFont, dark, 12, 16);
            e.Graphics.DrawString($"支出 NT$ {Expense:N0}", smallFont, muted, 12, 48);
            return;
        }

        var padding = 18;
        var legendWidth = Math.Max(190, Math.Min(270, Width / 2));
        var drawableWidth = Width - legendWidth - padding * 3;
        var drawableHeight = Height - padding * 2;
        var size = Math.Min(210, Math.Min(drawableWidth, drawableHeight));
        size = Math.Max(120, size);

        // 保證 box 的 bottom 永遠小於 Height，不再被切成平底。
        var boxX = padding;
        var boxY = Math.Max(padding, (Height - size) / 2);
        if (boxY + size > Height - padding) boxY = Math.Max(8, Height - padding - size);
        var box = new Rectangle(boxX, boxY, size, size);

        var spentPart = Math.Max(0, Expense);
        var remainPart = Math.Max(0, Balance);
        var overPart = Math.Max(0, -Balance);
        var total = Math.Max(1, spentPart + remainPart + overPart);

        e.Graphics.FillEllipse(trackBrush, box);
        var start = -90f;
        if (remainPart > 0)
        {
            var angle = 360f * remainPart / total;
            e.Graphics.FillPie(remainBrush, box, start, angle);
            start += angle;
        }
        if (spentPart > 0)
        {
            var angle = 360f * spentPart / total;
            e.Graphics.FillPie(expenseBrush, box, start, angle);
            start += angle;
        }
        if (overPart > 0)
        {
            var angle = 360f * overPart / total;
            e.Graphics.FillPie(overBrush, box, start, angle);
        }

        using var centerBrush = new SolidBrush(Color.White);
        var inner = Rectangle.Inflate(box, -box.Width / 4, -box.Height / 4);
        e.Graphics.FillEllipse(centerBrush, inner);

        var centerTitle = Balance >= 0 ? "區間結餘" : "區間超支";
        DrawCenterText(e.Graphics, centerTitle, titleFont, dark, inner.X, inner.Y + inner.Height / 2 - 30, inner.Width);
        DrawCenterText(e.Graphics, $"NT$ {Math.Abs(Balance):N0}", valueFont, dark, inner.X, inner.Y + inner.Height / 2 - 4, inner.Width);

        var legendX = box.Right + 26;
        var legendAreaWidth = Math.Max(160, Width - legendX - padding);
        var legendValueWidth = Math.Min(140, Math.Max(96, legendAreaWidth / 2));
        var legendLabelWidth = Math.Max(60, legendAreaWidth - legendValueWidth - 26);

        var y = Math.Max(12, boxY);
        e.Graphics.DrawString("收入中的使用狀況", titleFont, dark, legendX, y);
        e.Graphics.DrawString(RangeText, smallFont, muted, new RectangleF(legendX, y + 30, legendAreaWidth, 24));
        y += 66;

        DrawLegend(e.Graphics, legendX, y, legendLabelWidth, legendValueWidth, Color.FromArgb(96, 165, 250), "剩餘 / 結餘", $"NT$ {Math.Max(0, Balance):N0}", legendTitleFont, legendValueFont);
        y += 34;
        DrawLegend(e.Graphics, legendX, y, legendLabelWidth, legendValueWidth, Color.FromArgb(248, 113, 113), "已支出", $"NT$ {Expense:N0}", legendTitleFont, legendValueFont);
        y += 34;
        if (Balance < 0)
        {
            DrawLegend(e.Graphics, legendX, y, legendLabelWidth, legendValueWidth, Color.FromArgb(251, 146, 60), "超支", $"NT$ {Math.Abs(Balance):N0}", legendTitleFont, legendValueFont);
            y += 34;
        }

        var rate = Income <= 0 ? 0 : Expense * 100.0 / Income;
        e.Graphics.DrawString($"支出率：{rate:0.#}%", smallFont, muted, legendX, y + 6);
    }

    private static float FitAnnualAmountFont(int amount)
    {
        var len = $"NT$ {amount:N0}".Length;
        return len >= 16 ? 10.5f : len >= 13 ? 12f : 14.5f;
    }

    private static void DrawCenterText(Graphics g, string text, Font font, Brush brush, int x, int y, int width)
    {
        var size = g.MeasureString(text, font);
        g.DrawString(text, font, brush, x + (width - size.Width) / 2, y);
    }

    private static void DrawLegend(Graphics g, int x, int y, int labelWidth, int valueWidth, Color color, string title, string value, Font titleFont, Font valueFont)
    {
        using var b = new SolidBrush(color);
        using var dark = new SolidBrush(Color.FromArgb(15, 23, 42));
        using var muted = new SolidBrush(Color.FromArgb(71, 85, 105));
        g.FillEllipse(b, x, y + 5, 13, 13);
        g.DrawString(title, titleFont, dark, new RectangleF(x + 24, y, labelWidth, 22));
        using var sf = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Near };
        g.DrawString(value, valueFont, muted, new RectangleF(x + 24 + labelWidth, y, valueWidth, 22), sf);
    }
}

public sealed class AnnualExpensePieChart : Control
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public List<KeyValuePair<string, int>> Items { get; set; } = new();

    private static readonly Color[] Palette =
    [
        Color.FromArgb(125, 171, 255),
        Color.FromArgb(253, 186, 116),
        Color.FromArgb(134, 239, 172),
        Color.FromArgb(196, 181, 253),
        Color.FromArgb(249, 168, 212),
        Color.FromArgb(94, 234, 212),
        Color.FromArgb(253, 224, 71),
        Color.FromArgb(251, 146, 137),
        Color.FromArgb(165, 180, 252),
        Color.FromArgb(203, 213, 225)
    ];

    public AnnualExpensePieChart()
    {
        DoubleBuffered = true;
        // 原本 420x260 在年度分析卡片高度不足時會被裁切，改小並由 OnPaint 動態縮放。
        MinimumSize = new Size(320, 190);
        Font = new Font("Microsoft JhengHei UI", 10);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.Clear(Color.White);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        using var dark = new SolidBrush(Color.FromArgb(15, 23, 42));
        using var muted = new SolidBrush(Color.FromArgb(100, 116, 139));
        using var titleFont = new Font("Microsoft JhengHei UI", 12, FontStyle.Bold);
        using var valueFont = new Font("Microsoft JhengHei UI", 9.5f);

        if (Items.Count == 0 || Items.Sum(x => x.Value) <= 0)
        {
            e.Graphics.DrawString("這段期間沒有支出分類資料。", titleFont, muted, 20, 20);
            return;
        }

        var total = Items.Sum(x => x.Value);

        if (Width < 260 || Height < 150)
        {
            e.Graphics.DrawString($"總支出 NT$ {total:N0}", titleFont, dark, 12, 16);
            return;
        }

        var padding = 18;
        var legendWidth = Math.Max(220, Math.Min(330, Width / 2));
        var drawableWidth = Width - legendWidth - padding * 3;
        var drawableHeight = Height - padding * 2;
        var size = Math.Min(210, Math.Min(drawableWidth, drawableHeight));
        size = Math.Max(120, size);

        // 保證圓形圖一定在控制項內，不會再被卡片邊界切掉。
        var boxX = padding;
        var boxY = Math.Max(padding, (Height - size) / 2);
        if (boxY + size > Height - padding) boxY = Math.Max(8, Height - padding - size);
        var box = new Rectangle(boxX, boxY, size, size);

        var start = -90f;
        for (var i = 0; i < Items.Count; i++)
        {
            var value = Items[i].Value;
            if (value <= 0) continue;
            var angle = 360f * value / total;
            using var brush = new SolidBrush(Palette[i % Palette.Length]);
            e.Graphics.FillPie(brush, box, start, angle);
            start += angle;
        }

        using var borderPen = new Pen(Color.White, 2);
        e.Graphics.DrawEllipse(borderPen, box);

        var center = Rectangle.Inflate(box, -box.Width / 4, -box.Height / 4);
        using var centerBrush = new SolidBrush(Color.White);
        e.Graphics.FillEllipse(centerBrush, center);
        using var totalFont = new Font("Microsoft JhengHei UI", FitPieAmountFont(total), FontStyle.Bold);
        DrawCenterText(e.Graphics, "總支出", titleFont, dark, center.X, center.Y + center.Height / 2 - 28, center.Width);
        DrawCenterText(e.Graphics, $"NT$ {total:N0}", totalFont, dark, center.X, center.Y + center.Height / 2 - 4, center.Width);

        var x = box.Right + 26;
        var legendAreaWidth = Math.Max(190, Width - x - padding);
        var itemY = Math.Max(12, boxY);
        e.Graphics.DrawString("分類占比", titleFont, dark, x, itemY);
        itemY += 36;

        var itemCount = Math.Min(8, Items.Count);
        var lineHeight = Math.Max(24, Math.Min(30, (Height - itemY - 8) / Math.Max(1, itemCount)));
        var nameWidth = Math.Max(76, Math.Min(96, legendAreaWidth / 3));
        var valueWidth = Math.Max(100, legendAreaWidth - nameWidth - 30);

        for (var i = 0; i < itemCount; i++)
        {
            var item = Items[i];
            var percent = item.Value * 100.0 / total;
            using var b = new SolidBrush(Palette[i % Palette.Length]);
            e.Graphics.FillRectangle(b, x, itemY + 6, 12, 12);
            e.Graphics.DrawString(item.Key, valueFont, dark, new RectangleF(x + 22, itemY, nameWidth, lineHeight));
            e.Graphics.DrawString($"{percent:0.#}%  NT$ {item.Value:N0}", valueFont, muted, new RectangleF(x + 22 + nameWidth, itemY, valueWidth, lineHeight));
            itemY += lineHeight;
        }
    }

    private static float FitPieAmountFont(int amount)
    {
        var len = $"NT$ {amount:N0}".Length;
        return len >= 16 ? 10f : len >= 13 ? 11.5f : 13.5f;
    }

    private static void DrawCenterText(Graphics g, string text, Font font, Brush brush, int x, int y, int width)
    {
        var size = g.MeasureString(text, font);
        g.DrawString(text, font, brush, x + (width - size.Width) / 2, y);
    }
}

public sealed class SavingsMonthSummary
{
    public DateTime Month { get; set; }
    public int Total { get; set; }
    public int Cost { get; set; }
    public int Contribution { get; set; }
    public int GainLoss => Total - Cost;
}

public sealed class SavingsTrendChart : Control
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public List<SavingsMonthSummary> Items { get; set; } = new();

    public SavingsTrendChart()
    {
        DoubleBuffered = true;
        MinimumSize = new Size(520, 250);
        Font = new Font("Microsoft JhengHei UI", 10);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.Clear(Color.White);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        using var titleFont = new Font("Microsoft JhengHei UI", 11, FontStyle.Bold);
        using var smallFont = new Font("Microsoft JhengHei UI", 9);
        using var dark = new SolidBrush(Color.FromArgb(15, 23, 42));
        using var muted = new SolidBrush(Color.FromArgb(100, 116, 139));
        using var linePen = new Pen(Color.FromArgb(99, 102, 241), 3);
        using var costPen = new Pen(Color.FromArgb(148, 163, 184), 2) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash };
        using var fillBrush = new SolidBrush(Color.FromArgb(238, 242, 255));
        using var dotBrush = new SolidBrush(Color.FromArgb(79, 70, 229));
        using var gridPen = new Pen(Color.FromArgb(226, 232, 240), 1);

        if (Items.Count == 0)
        {
            e.Graphics.DrawString("目前沒有存款資料。", titleFont, muted, 14, 18);
            return;
        }

        var left = 72;
        var right = 34;
        var top = 36;
        var bottom = 58;
        var w = Math.Max(240, Width - left - right);
        var h = Math.Max(130, Height - top - bottom);
        var max = Math.Max(1, Items.Max(x => Math.Max(x.Total, x.Cost)));
        var min = Math.Max(0, Items.Min(x => Math.Min(x.Total, x.Cost)) - max / 10);
        var range = Math.Max(1, max - min);

        e.Graphics.DrawString("總資產", titleFont, dark, left, 8);
        e.Graphics.DrawString("投入成本", smallFont, muted, left + 82, 10);

        for (var i = 0; i <= 4; i++)
        {
            var y = top + i * h / 4;
            e.Graphics.DrawLine(gridPen, left, y, left + w, y);
            var value = max - i * range / 4;
            e.Graphics.DrawString($"{value / 1000.0:0.#}k", smallFont, muted, 8, y - 8);
        }

        PointF PointFor(int index, int value)
        {
            var x = Items.Count == 1 ? left + w / 2f : left + index * w / (Items.Count - 1f);
            var y = top + h - (value - min) * h / (float)range;
            return new PointF(x, y);
        }

        var totalPoints = Items.Select((x, i) => PointFor(i, x.Total)).ToArray();
        var costPoints = Items.Select((x, i) => PointFor(i, x.Cost)).ToArray();
        if (totalPoints.Length >= 2)
        {
            var area = new System.Drawing.Drawing2D.GraphicsPath();
            area.AddLines(totalPoints);
            area.AddLine(totalPoints[^1].X, top + h, totalPoints[0].X, top + h);
            area.CloseFigure();
            e.Graphics.FillPath(fillBrush, area);
            e.Graphics.DrawLines(costPen, costPoints);
            e.Graphics.DrawLines(linePen, totalPoints);
        }
        else
        {
            e.Graphics.FillEllipse(dotBrush, totalPoints[0].X - 5, totalPoints[0].Y - 5, 10, 10);
        }

        for (var i = 0; i < totalPoints.Length; i++)
        {
            if (i == 0 || i == totalPoints.Length - 1 || i % Math.Max(1, Items.Count / 6) == 0)
            {
                e.Graphics.FillEllipse(dotBrush, totalPoints[i].X - 4, totalPoints[i].Y - 4, 8, 8);
                var label = Items[i].Month.ToString("yy/MM");
                var size = e.Graphics.MeasureString(label, smallFont);
                e.Graphics.DrawString(label, smallFont, muted, totalPoints[i].X - size.Width / 2, top + h + 12);
            }
        }

        var first = Items.First();
        var last = Items.Last();
        var growth = last.Total - first.Total;
        var summary = $"{first.Month:yyyy/MM} → {last.Month:yyyy/MM}：成長 NT$ {growth:N0}，目前 NT$ {last.Total:N0}";
        e.Graphics.DrawString(summary, smallFont, muted, left, Height - 30);
    }
}

public sealed class SavingsAssetDonut : Control
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public List<KeyValuePair<string, int>> Items { get; set; } = new();

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string CenterTitle { get; set; } = "總資產";

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string CenterValue { get; set; } = "NT$ 0";

    private static readonly Color[] Palette =
    [
        Color.FromArgb(96, 165, 250),
        Color.FromArgb(245, 158, 11),
        Color.FromArgb(139, 92, 246),
        Color.FromArgb(14, 165, 233),
        Color.FromArgb(99, 102, 241),
        Color.FromArgb(148, 163, 184),
        Color.FromArgb(251, 191, 36)
    ];

    public SavingsAssetDonut()
    {
        DoubleBuffered = true;
        MinimumSize = new Size(400, 250);
        Font = new Font("Microsoft JhengHei UI", 10);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.Clear(Color.White);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        using var dark = new SolidBrush(Color.FromArgb(15, 23, 42));
        using var muted = new SolidBrush(Color.FromArgb(100, 116, 139));
        using var titleFont = new Font("Microsoft JhengHei UI", 11, FontStyle.Bold);
        using var smallFont = new Font("Microsoft JhengHei UI", 9.5f);

        var total = Items.Sum(x => x.Value);
        if (Items.Count == 0 || total <= 0)
        {
            e.Graphics.DrawString("目前沒有資產配置資料。", titleFont, muted, 18, 20);
            return;
        }

        var size = Math.Max(160, Math.Min(220, Math.Min(Height - 56, Width / 2 - 28)));
        var box = new Rectangle(28, 32, size, size);
        if (box.Bottom > Height - 16) box.Y = Math.Max(8, Height - 16 - size);

        var start = -90f;
        for (var i = 0; i < Items.Count; i++)
        {
            var value = Items[i].Value;
            if (value <= 0) continue;
            var angle = 360f * value / total;
            using var brush = new SolidBrush(Palette[i % Palette.Length]);
            e.Graphics.FillPie(brush, box, start, angle);
            start += angle;
        }

        using var borderPen = new Pen(Color.White, 2);
        e.Graphics.DrawEllipse(borderPen, box);
        var inner = Rectangle.Inflate(box, -box.Width / 4, -box.Height / 4);
        using var centerBrush = new SolidBrush(Color.White);
        e.Graphics.FillEllipse(centerBrush, inner);
        using var valueFont = new Font("Microsoft JhengHei UI", FitCenterFont(CenterValue), FontStyle.Bold);
        DrawCentered(e.Graphics, CenterTitle, titleFont, dark, inner.X, inner.Y + inner.Height / 2 - 28, inner.Width);
        DrawCentered(e.Graphics, CenterValue, valueFont, dark, inner.X, inner.Y + inner.Height / 2 - 4, inner.Width);

        var x = box.Right + 34;
        var y = 30;
        e.Graphics.DrawString("配置比例", titleFont, dark, x, y);
        y += 34;
        for (var i = 0; i < Math.Min(7, Items.Count); i++)
        {
            var item = Items[i];
            var percent = item.Value * 100.0 / total;
            using var b = new SolidBrush(Palette[i % Palette.Length]);
            e.Graphics.FillRectangle(b, x, y + 6, 14, 14);
            e.Graphics.DrawString(item.Key, smallFont, dark, x + 24, y);
            e.Graphics.DrawString($"{percent:0.#}%  NT$ {item.Value:N0}", smallFont, muted, x + 104, y);
            y += 29;
        }
    }

    private static float FitCenterFont(string text)
    {
        var len = (text ?? "").Length;
        return len >= 16 ? 10f : len >= 13 ? 11.5f : 13.5f;
    }

    private static void DrawCentered(Graphics g, string text, Font font, Brush brush, int x, int y, int width)
    {
        var size = g.MeasureString(text, font);
        g.DrawString(text, font, brush, x + (width - size.Width) / 2, y);
    }
}

public sealed class AnnualMonthFinance
{
    public DateTime Month { get; set; }
    public int Income { get; set; }
    public int Expense { get; set; }
    public int Balance => Income - Expense;
}

public sealed class AnnualIncomeExpenseChart : Control
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public List<AnnualMonthFinance> Items { get; set; } = new();

    public AnnualIncomeExpenseChart()
    {
        DoubleBuffered = true;
        Font = new Font("Microsoft JhengHei UI", 10);
        MinimumSize = new Size(640, 280);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.Clear(Color.White);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        using var titleFont = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold);
        using var smallFont = new Font("Microsoft JhengHei UI", 9);
        using var dark = new SolidBrush(Color.FromArgb(15, 23, 42));
        using var muted = new SolidBrush(Color.FromArgb(100, 116, 139));
        using var incomeBrush = new SolidBrush(Color.FromArgb(34, 197, 94));
        using var expenseBrush = new SolidBrush(Color.FromArgb(248, 113, 113));
        using var trackBrush = new SolidBrush(Color.FromArgb(226, 232, 240));

        if (Items.Count == 0)
        {
            e.Graphics.DrawString("目前沒有足夠資料。", titleFont, muted, 12, 20);
            return;
        }

        var left = 64;
        var right = 28;
        var top = 34;
        var bottom = 62;
        var chartW = Math.Max(200, Width - left - right);
        var chartH = Math.Max(120, Height - top - bottom);
        var max = Math.Max(1, Items.Max(x => Math.Max(x.Income, x.Expense)));

        e.Graphics.DrawString("收入", titleFont, incomeBrush, left, 8);
        e.Graphics.DrawString("支出", titleFont, expenseBrush, left + 72, 8);

        var slot = Math.Max(38, chartW / Math.Max(1, Items.Count));
        var barW = Math.Max(8, Math.Min(18, slot / 5));
        for (var i = 0; i < Items.Count; i++)
        {
            var item = Items[i];
            var baseX = left + i * chartW / Items.Count + slot / 2 - barW - 2;
            var baseY = top + chartH;

            var incomeH = item.Income * chartH / max;
            var expenseH = item.Expense * chartH / max;

            e.Graphics.FillRectangle(trackBrush, baseX, top, barW * 2 + 8, chartH);
            e.Graphics.FillRectangle(incomeBrush, baseX, baseY - incomeH, barW, Math.Max(2, incomeH));
            e.Graphics.FillRectangle(expenseBrush, baseX + barW + 4, baseY - expenseH, barW, Math.Max(2, expenseH));

            var label = item.Month.ToString("MM月");
            var labelSize = e.Graphics.MeasureString(label, smallFont);
            e.Graphics.DrawString(label, smallFont, dark, baseX - (labelSize.Width - barW * 2) / 2, baseY + 8);

            if (i == Items.Count - 1 || item.Expense == Items.Max(x => x.Expense))
            {
                var value = $"{item.Expense / 1000.0:0.#}k";
                e.Graphics.DrawString(value, smallFont, muted, baseX - 4, Math.Max(8, baseY - expenseH - 20));
            }
        }

        var note = "每月兩柱：左收入、右支出；紅色最高處可看出花費高峰。";
        e.Graphics.DrawString(note, smallFont, muted, left, Height - 30);
    }
}

public sealed class MoneyCompositionDonut : Control
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Income { get; set; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Expense { get; set; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Balance { get; set; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string MonthText { get; set; } = "本月";

    public MoneyCompositionDonut()
    {
        DoubleBuffered = true;
        MinimumSize = new Size(260, 220);
        Font = new Font("Microsoft JhengHei UI", 10);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.Clear(Color.White);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        var circleSize = Math.Max(150, Math.Min(190, Math.Min(Height - 46, Width / 2 - 20)));
        var box = new Rectangle(24, 26, circleSize, circleSize);

        var spending = Math.Max(0, Expense);
        var remaining = Math.Max(0, Balance);
        var total = Math.Max(1, spending + remaining);
        var expenseAngle = spending <= 0 ? 0 : 360f * spending / total;
        var remainAngle = remaining <= 0 ? 0 : 360f - expenseAngle;

        using var baseBrush = new SolidBrush(Color.FromArgb(226, 232, 240));
        using var expenseBrush = new SolidBrush(Color.FromArgb(248, 113, 113));
        using var remainBrush = new SolidBrush(Color.FromArgb(96, 165, 250));
        using var centerBrush = new SolidBrush(Color.White);
        e.Graphics.FillEllipse(baseBrush, box);
        if (remaining > 0) e.Graphics.FillPie(remainBrush, box, -90, remainAngle);
        if (spending > 0) e.Graphics.FillPie(expenseBrush, box, -90 + remainAngle, expenseAngle);

        var inner = Rectangle.Inflate(box, -box.Width / 4, -box.Height / 4);
        e.Graphics.FillEllipse(centerBrush, inner);

        using var titleFont = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold);
        using var valueFont = new Font("Microsoft JhengHei UI", amountTextFontSize(Math.Abs(Balance)), FontStyle.Bold);
        using var smallFont = new Font("Microsoft JhengHei UI", 9);
        using var dark = new SolidBrush(Color.FromArgb(15, 23, 42));
        using var muted = new SolidBrush(Color.FromArgb(100, 116, 139));
        var centerText = Balance >= 0 ? "剩餘" : "超支";
        var amountText = $"NT$ {Math.Abs(Balance):N0}";
        DrawCentered(e.Graphics, centerText, titleFont, dark, inner.X, inner.Y + inner.Height / 2 - 26, inner.Width);
        DrawCentered(e.Graphics, amountText, valueFont, dark, inner.X, inner.Y + inner.Height / 2 - 4, inner.Width);

        var x = box.Right + 30;
        var y = 34;
        e.Graphics.DrawString($"{MonthText} 資金", titleFont, dark, x, y);
        y += 36;
        DrawLegend(e.Graphics, x, y, Color.FromArgb(34, 197, 94), "收入", $"NT$ {Income:N0}");
        y += 40;
        DrawLegend(e.Graphics, x, y, Color.FromArgb(248, 113, 113), "支出", $"NT$ {Expense:N0}");
        y += 40;
        DrawLegend(e.Graphics, x, y, Balance >= 0 ? Color.FromArgb(96, 165, 250) : Color.FromArgb(251, 146, 60), Balance >= 0 ? "結餘" : "超支", $"NT$ {Math.Abs(Balance):N0}");
        y += 46;
        e.Graphics.DrawString("圓形圖 = 支出與剩餘比例", smallFont, muted, x, y);
    }

    private static float amountTextFontSize(int amount)
    {
        var len = $"NT$ {amount:N0}".Length;
        return len >= 16 ? 10.5f : len >= 13 ? 12f : 14f;
    }

    private static void DrawCentered(Graphics g, string text, Font font, Brush brush, int x, int y, int width)
    {
        var size = g.MeasureString(text, font);
        g.DrawString(text, font, brush, x + (width - size.Width) / 2, y);
    }

    private static void DrawLegend(Graphics g, int x, int y, Color color, string title, string value)
    {
        using var b = new SolidBrush(color);
        using var dark = new SolidBrush(Color.FromArgb(15, 23, 42));
        using var muted = new SolidBrush(Color.FromArgb(71, 85, 105));
        using var labelFont = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold);
        using var valueFont = new Font("Microsoft JhengHei UI", 10);
        g.FillEllipse(b, x, y + 4, 14, 14);
        g.DrawString(title, labelFont, dark, x + 24, y);
        g.DrawString(value, valueFont, muted, x + 82, y);
    }
}

public sealed class ExpenseCategoryBarList : Control
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public List<KeyValuePair<string, int>> Items { get; set; } = new();

    public ExpenseCategoryBarList()
    {
        DoubleBuffered = true;
        Font = new Font("Microsoft JhengHei UI", 10);
        MinimumSize = new Size(320, 240);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.Clear(Color.White);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        using var titleFont = new Font("Microsoft JhengHei UI", 11, FontStyle.Bold);
        using var valueFont = new Font("Microsoft JhengHei UI", 10);
        using var muted = new SolidBrush(Color.FromArgb(100, 116, 139));
        using var dark = new SolidBrush(Color.FromArgb(15, 23, 42));
        using var track = new SolidBrush(Color.FromArgb(226, 232, 240));
        using var fill = new SolidBrush(Color.FromArgb(96, 165, 250));

        if (Items.Count == 0)
        {
            e.Graphics.DrawString("本月還沒有支出資料。", titleFont, muted, 8, 20);
            e.Graphics.DrawString("新增支出後，這裡會顯示分類比例。", valueFont, muted, 8, 52);
            return;
        }

        var max = Math.Max(1, Items.Max(x => x.Value));
        var y = 14;
        var rowHeight = 58;
        var nameWidth = 96;
        var valueWidth = 120;
        var barX = nameWidth + 16;
        var barWidth = Math.Max(120, Width - barX - valueWidth - 20);
        foreach (var item in Items)
        {
            if (y + rowHeight > Height - 10) break;
            e.Graphics.DrawString(item.Key, titleFont, dark, 8, y + 8);
            var barY = y + 16;
            e.Graphics.FillRectangle(track, barX, barY, barWidth, 18);
            var w = Math.Max(10, item.Value * barWidth / max);
            e.Graphics.FillRectangle(fill, barX, barY, w, 18);

            var valueText = $"NT$ {item.Value:N0}";
            using var sf = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Near };
            e.Graphics.DrawString(valueText, valueFont, muted, new RectangleF(barX + barWidth + 8, y + 10, valueWidth, 24), sf);
            y += rowHeight;
        }
    }
}



public sealed class CutePanel : Panel
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CornerRadius { get; set; } = 18;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color BorderColor { get; set; } = Color.FromArgb(226, 232, 240);

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int BorderThickness { get; set; } = 1;

    public CutePanel()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
    }

    protected override void OnResize(EventArgs eventargs)
    {
        base.OnResize(eventargs);
        UpdateRegion();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using var path = RoundedPath(ClientRectangle, CornerRadius);
        using var brush = new SolidBrush(BackColor);
        e.Graphics.FillPath(brush, path);

        if (BorderThickness > 0)
        {
            using var pen = new Pen(BorderColor, BorderThickness);
            var borderRect = new Rectangle(
                BorderThickness / 2,
                BorderThickness / 2,
                Math.Max(1, Width - BorderThickness),
                Math.Max(1, Height - BorderThickness));
            using var borderPath = RoundedPath(borderRect, CornerRadius);
            e.Graphics.DrawPath(pen, borderPath);
        }

        base.OnPaint(e);
    }

    private void UpdateRegion()
    {
        if (Width <= 0 || Height <= 0) return;
        using var path = RoundedPath(ClientRectangle, CornerRadius);
        Region = new Region(path);
    }

    private static System.Drawing.Drawing2D.GraphicsPath RoundedPath(Rectangle rect, int radius)
    {
        var path = new System.Drawing.Drawing2D.GraphicsPath();
        var r = Math.Max(2, Math.Min(radius, Math.Min(rect.Width, rect.Height)));
        var d = r * 2;
        var arc = new Rectangle(rect.Left, rect.Top, d, d);
        path.AddArc(arc, 180, 90);
        arc.X = rect.Right - d;
        path.AddArc(arc, 270, 90);
        arc.Y = rect.Bottom - d;
        path.AddArc(arc, 0, 90);
        arc.X = rect.Left;
        path.AddArc(arc, 90, 90);
        path.CloseFigure();
        return path;
    }
}

public sealed class CuteRoundButton : Button
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CornerRadius { get; set; } = 16;

    public CuteRoundButton()
    {
        FlatStyle = FlatStyle.Flat;
        UseVisualStyleBackColor = false;
        Cursor = Cursors.Hand;
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (Width <= 0 || Height <= 0) return;
        using var path = RoundedPath(ClientRectangle, CornerRadius);
        Region = new Region(path);
    }

    private static System.Drawing.Drawing2D.GraphicsPath RoundedPath(Rectangle rect, int radius)
    {
        var path = new System.Drawing.Drawing2D.GraphicsPath();
        var r = Math.Max(2, Math.Min(radius, Math.Min(rect.Width, rect.Height)));
        var d = r * 2;
        var arc = new Rectangle(rect.Left, rect.Top, d, d);
        path.AddArc(arc, 180, 90);
        arc.X = rect.Right - d;
        path.AddArc(arc, 270, 90);
        arc.Y = rect.Bottom - d;
        path.AddArc(arc, 0, 90);
        arc.X = rect.Left;
        path.AddArc(arc, 90, 90);
        path.CloseFigure();
        return path;
    }
}


public sealed class TodoControl : UserControl
{
    private readonly AppSession _session;
    private readonly DataGridView _grid = Ui.Grid();
    private readonly TextBox _title = new() { Width = 420, PlaceholderText = "例如：完成期末 Demo 簡報" };
    private readonly DateTimePicker _start = new()
    {
        Value = DateTime.Today,
        Width = 160,
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "yyyy/MM/dd"
    };
    private readonly DateTimePicker _due = new()
    {
        Value = DateTime.Today.AddDays(3),
        Width = 160,
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "yyyy/MM/dd"
    };
    private readonly ComboBox _priority = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 112 };
    private readonly ComboBox _status = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 112 };
    private readonly NumericUpDown _cost = new() { Maximum = 1000000, Width = 120, ThousandsSeparator = true };
    private readonly TextBox _note = new() { Width = 420, PlaceholderText = "備註 / 下一步 / 注意事項" };
    private readonly CheckBox _calendar = new() { Text = "同步到行事曆", AutoSize = true };

    private readonly FlowLayoutPanel _summaryCards = new()
    {
        Dock = DockStyle.Fill,
        WrapContents = false,
        AutoScroll = false,
        BackColor = Color.White,
        Padding = new Padding(0)
    };
    private readonly ComboBox _statusFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 120 };
    private readonly ComboBox _priorityFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 120 };
    private readonly TextBox _keyword = new() { Width = 220, Height = 34, PlaceholderText = "搜尋標題 / 備註" };
    private readonly Label _listHint = new()
    {
        AutoSize = false,
        Dock = DockStyle.Fill,
        Font = new Font("Microsoft JhengHei UI", 9.4f),
        ForeColor = Color.FromArgb(100, 116, 139),
        TextAlign = ContentAlignment.MiddleLeft,
        AutoEllipsis = true
    };

    private DataTable _allTodos = new();
    private bool _isLoading;
    private const string ActionColumnName = "快速操作";

    public TodoControl(AppSession session)
    {
        _session = session;
        BackColor = Color.FromArgb(248, 250, 252);
        Font = new Font("Microsoft JhengHei UI", 10);

        _priority.Items.AddRange(new object[] { "High", "Medium", "Low" });
        _priority.SelectedIndex = 1;
        _status.Items.AddRange(new object[] { "未完成", "進行中", "已完成" });
        _status.SelectedIndex = 0;

        _statusFilter.Items.AddRange(new object[] { "全部狀態", "未完成", "進行中", "已完成", "逾期" });
        _statusFilter.SelectedIndex = 0;
        _priorityFilter.Items.AddRange(new object[] { "全部優先", "High", "Medium", "Low" });
        _priorityFilter.SelectedIndex = 0;
        _statusFilter.SelectedIndexChanged += (_, _) => ApplyCurrentFilter();
        _priorityFilter.SelectedIndexChanged += (_, _) => ApplyCurrentFilter();
        _keyword.TextChanged += (_, _) => ApplyCurrentFilter();

        EnsureDemoTodos();

        Controls.Add(BuildBody());
        UiSmooth.Enable(this);
        LoadData();
    }

    private Control BuildBody()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(18),
            BackColor = Color.FromArgb(248, 250, 252)
        };
        // 原本上方統計列與編輯區高度太小，在高 DPI 或字體放大時會把文字裁掉。
        // 這裡把每個區塊高度拉開，避免「待辦任務中心」、提示文字、表格說明被卡住。
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 154));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 312));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        root.Controls.Add(BuildOverviewCard(), 0, 0);
        root.Controls.Add(BuildEditorCard(), 0, 1);
        root.Controls.Add(BuildGridCard(), 0, 2);
        return root;
    }

    private Control BuildOverviewCard()
    {
        var card = TodoCard(Color.White, Color.FromArgb(219, 234, 254), new Padding(20, 16, 20, 16), new Padding(0, 0, 0, 12));
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.White
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 350));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var intro = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.White
        };
        intro.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        intro.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        intro.Controls.Add(new Label
        {
            Text = "✅ 待辦任務中心",
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 18.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(37, 99, 235),
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);
        intro.Controls.Add(new Label
        {
            Text = "像甘特圖一樣操作：點列表的狀態、操作鈕或右鍵任務，就能直接改成未完成 / 進行中 / 已完成。",
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 9.6f, FontStyle.Bold),
            ForeColor = Color.FromArgb(71, 85, 105),
            TextAlign = ContentAlignment.TopLeft,
            AutoEllipsis = false
        }, 0, 1);

        layout.Controls.Add(intro, 0, 0);
        layout.Controls.Add(_summaryCards, 1, 0);
        card.Controls.Add(layout);
        _summaryCards.Resize += (_, _) => ResizeSummaryCards();
        return card;
    }

    private Control BuildEditorCard()
    {
        var card = TodoCard(Color.White, Color.FromArgb(191, 219, 254), new Padding(20, 16, 20, 16), new Padding(0, 0, 0, 12));

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Color.White
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var titleRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.White
        };
        titleRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        titleRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 360));
        titleRow.Controls.Add(new Label
        {
            Text = "新增 / 編輯任務",
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 15.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        }, 0, 0);
        titleRow.Controls.Add(new Label
        {
            Text = "選取下方任務會自動帶入欄位",
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 9.3f, FontStyle.Bold),
            ForeColor = Color.FromArgb(100, 116, 139),
            TextAlign = ContentAlignment.MiddleRight,
            AutoEllipsis = true
        }, 1, 0);
        layout.Controls.Add(titleRow, 0, 0);

        var form = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 6,
            RowCount = 2,
            BackColor = Color.White,
            Padding = new Padding(0, 4, 0, 0),
            Margin = new Padding(0)
        };
        // 第一欄使用剩餘寬度，右側欄位固定寬度；縮放視窗時標題與備註不會被擠成一小條。
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 178));
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 178));
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 126));
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 126));
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 146));
        form.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        form.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));

        _start.Font = new Font("Microsoft JhengHei UI", 9.5f);
        _due.Font = new Font("Microsoft JhengHei UI", 9.5f);
        _priority.Font = new Font("Microsoft JhengHei UI", 9.5f, FontStyle.Bold);
        _status.Font = new Font("Microsoft JhengHei UI", 9.5f, FontStyle.Bold);
        _cost.Font = new Font("Microsoft JhengHei UI", 10.5f, FontStyle.Bold);

        form.Controls.Add(Field("標題", _title, 438), 0, 0);
        form.Controls.Add(Field("開始日", _start, 166), 1, 0);
        form.Controls.Add(Field("到期日", _due, 166), 2, 0);
        form.Controls.Add(Field("優先", _priority, 116), 3, 0);
        form.Controls.Add(Field("狀態", _status, 116), 4, 0);
        form.Controls.Add(Field("預估費用", _cost, 136), 5, 0);
        form.Controls.Add(Field("備註", _note, 438), 0, 1);

        var quick = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.White,
            Padding = new Padding(2, 21, 0, 0),
            Margin = new Padding(0)
        };
        quick.Controls.Add(new Label
        {
            Text = "快速狀態",
            Width = 72,
            Height = 32,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Microsoft JhengHei UI", 9.2f, FontStyle.Bold),
            ForeColor = Color.FromArgb(71, 85, 105),
            Margin = new Padding(0, 0, 6, 0)
        });
        var todo = ChipButton("未完成", Color.FromArgb(219, 234, 254), Color.FromArgb(30, 64, 175));
        var doing = ChipButton("進行中", Color.FromArgb(254, 249, 195), Color.FromArgb(133, 77, 14));
        var done = ChipButton("已完成", Color.FromArgb(220, 252, 231), Color.FromArgb(22, 101, 52));
        todo.Click += (_, _) => ChangeSelectedTodoStatus("未完成");
        doing.Click += (_, _) => ChangeSelectedTodoStatus("進行中");
        done.Click += (_, _) => ChangeSelectedTodoStatus("已完成");
        quick.Controls.Add(todo);
        quick.Controls.Add(doing);
        quick.Controls.Add(done);
        form.Controls.Add(quick, 1, 1);
        form.SetColumnSpan(quick, 5);

        layout.Controls.Add(form, 0, 1);

        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.White,
            Padding = new Padding(0, 12, 0, 0),
            Margin = new Padding(0)
        };

        var add = PrimaryButton("＋ 新增任務");
        var update = SoftButton("儲存修改");
        var del = DangerButton("刪除選取");
        var clear = SoftButton("清空欄位");

        add.Width = 132;
        update.Width = 118;
        del.Width = 118;
        clear.Width = 118;

        add.Click += (_, _) => Add();
        update.Click += (_, _) => UpdateTodo();
        del.Click += (_, _) => Delete();
        clear.Click += (_, _) => ClearForm();

        _calendar.Margin = new Padding(0, 8, 18, 0);
        actions.Controls.Add(_calendar);
        actions.Controls.Add(add);
        actions.Controls.Add(update);
        actions.Controls.Add(del);
        actions.Controls.Add(clear);
        actions.Controls.Add(new Label
        {
            Text = "小技巧：列表中按右鍵可直接改狀態，不用回上方表單。",
            Width = 520,
            Height = 36,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Microsoft JhengHei UI", 9.2f),
            ForeColor = Color.FromArgb(100, 116, 139),
            Margin = new Padding(8, 0, 0, 0)
        });

        layout.Controls.Add(actions, 0, 2);

        card.Controls.Add(layout);
        return card;
    }

    private Control BuildGridCard()
    {
        var card = TodoCard(Color.White, Color.FromArgb(226, 232, 240), new Padding(18), new Padding(0));
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.White
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 96));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.White
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 620));

        var titleBox = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.White
        };
        titleBox.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        titleBox.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        titleBox.Controls.Add(new Label
        {
            Text = "任務清單",
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 15.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42),
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);
        titleBox.Controls.Add(_listHint, 0, 1);
        header.Controls.Add(titleBox, 0, 0);

        var filters = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            AutoScroll = false,
            BackColor = Color.White,
            Padding = new Padding(0, 28, 0, 0)
        };
        var reset = SoftButton("重設");
        reset.Width = 76;
        reset.Height = 34;
        reset.Click += (_, _) => ResetFilters();
        _keyword.Height = 34;
        _keyword.Margin = new Padding(8, 0, 0, 0);
        _statusFilter.Height = 34;
        _priorityFilter.Height = 34;
        _statusFilter.Margin = new Padding(8, 0, 0, 0);
        _priorityFilter.Margin = new Padding(8, 0, 0, 0);
        filters.Controls.Add(reset);
        filters.Controls.Add(_keyword);
        filters.Controls.Add(_priorityFilter);
        filters.Controls.Add(_statusFilter);
        header.Controls.Add(filters, 1, 0);

        layout.Controls.Add(header, 0, 0);

        _grid.Dock = DockStyle.Fill;
        _grid.BorderStyle = BorderStyle.None;
        _grid.BackgroundColor = Color.White;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = false;
        _grid.RowHeadersVisible = false;
        _grid.SelectionChanged += (_, _) => Fill();
        _grid.DataBindingComplete += (_, _) => FormatGrid();
        _grid.CellClick += Grid_CellClick;
        _grid.CellContentClick += Grid_CellContentClick;
        _grid.CellDoubleClick += Grid_CellDoubleClick;
        _grid.MouseDown += Grid_MouseDown;
        layout.Controls.Add(_grid, 0, 1);

        card.Controls.Add(layout);
        return card;
    }

    private static Control Field(string caption, Control input, int width)
    {
        input.Margin = new Padding(0);
        input.BackColor = Color.White;
        var box = new Panel
        {
            Dock = DockStyle.Fill,
            Width = width,
            Height = 66,
            BackColor = Color.White,
            Margin = new Padding(0, 0, 12, 0)
        };

        box.Controls.Add(new Label
        {
            Text = caption,
            Dock = DockStyle.Top,
            Height = 24,
            Font = new Font("Microsoft JhengHei UI", 9.6f, FontStyle.Bold),
            ForeColor = Color.FromArgb(71, 85, 105),
            TextAlign = ContentAlignment.MiddleLeft
        });

        input.Left = 0;
        input.Top = 29;
        input.Height = Math.Max(input.Height, 30);
        input.Width = Math.Min(input.Width, Math.Max(80, width - 8));
        box.Resize += (_, _) => input.Width = Math.Max(80, box.ClientSize.Width - 8);
        box.Controls.Add(input);
        return box;
    }

    private static Button PrimaryButton(string text)
    {
        var b = ButtonBase(text, Color.FromArgb(59, 130, 246), Color.White, Color.FromArgb(59, 130, 246));
        b.FlatAppearance.BorderSize = 0;
        return b;
    }

    private static Button SoftButton(string text)
    {
        return ButtonBase(text, Color.FromArgb(239, 246, 255), Color.FromArgb(30, 64, 175), Color.FromArgb(191, 219, 254));
    }

    private static Button DangerButton(string text)
    {
        return ButtonBase(text, Color.FromArgb(255, 241, 242), Color.FromArgb(159, 18, 57), Color.FromArgb(254, 205, 211));
    }

    private static Button ChipButton(string text, Color back, Color fore)
    {
        var b = ButtonBase(text, back, fore, ControlPaint.Dark(back));
        b.Width = 86;
        b.Height = 32;
        b.Font = new Font("Microsoft JhengHei UI", 9.2f, FontStyle.Bold);
        return b;
    }

    private static Button ButtonBase(string text, Color back, Color fore, Color border)
    {
        var b = new CuteRoundButton
        {
            Text = text,
            Width = 106,
            Height = 36,
            Margin = new Padding(0, 0, 10, 0),
            FlatStyle = FlatStyle.Flat,
            BackColor = back,
            ForeColor = fore,
            Font = new Font("Microsoft JhengHei UI", 9.6f, FontStyle.Bold),
            UseVisualStyleBackColor = false,
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderColor = border;
        b.FlatAppearance.BorderSize = 1;
        return b;
    }

    private static CutePanel TodoCard(Color backColor, Color borderColor, Padding padding, Padding margin)
    {
        return new CutePanel
        {
            Dock = DockStyle.Fill,
            BackColor = backColor,
            BorderColor = borderColor,
            BorderThickness = 1,
            CornerRadius = 18,
            Padding = padding,
            Margin = margin
        };
    }

    private int RowId()
    {
        if (_grid.CurrentRow == null || _grid.CurrentRow.IsNewRow) return 0;
        if (_grid.Columns.Contains("編號") && int.TryParse(Convert.ToString(_grid.CurrentRow.Cells["編號"].Value), out var id)) return id;
        return 0;
    }

    private void LoadData()
    {
        _isLoading = true;
        try
        {
            _allTodos = TodoService.GetTodos(_session);
            RefreshSummaryCards();
            ApplyCurrentFilter();
        }
        finally
        {
            _isLoading = false;
        }
    }

    private void ApplyCurrentFilter()
    {
        if (_isLoading && _allTodos.Columns.Count == 0) return;
        if (_allTodos.Columns.Count == 0)
        {
            _grid.DataSource = _allTodos;
            return;
        }

        var view = BuildFilteredTable();
        _grid.DataSource = view;
        FormatGrid();
        _listHint.Text = $"目前顯示 {view.Rows.Count} / {_allTodos.Rows.Count} 項。點狀態欄、操作鈕或右鍵任務，可直接改狀態。";
    }

    private DataTable BuildFilteredTable()
    {
        var table = _allTodos.Clone();
        if (!table.Columns.Contains("提醒")) table.Columns.Add("提醒");

        var statusFilter = _statusFilter.Text;
        var priorityFilter = _priorityFilter.Text;
        var keyword = _keyword.Text.Trim();

        foreach (DataRow source in _allTodos.Rows)
        {
            var status = Convert.ToString(source["狀態"]) ?? "";
            var priority = Convert.ToString(source["優先"]) ?? "";
            var title = Convert.ToString(source["標題"]) ?? "";
            var note = Convert.ToString(source["備註"]) ?? "";
            var overdue = IsOverdue(source);

            if (statusFilter == "逾期" && !overdue) continue;
            if (statusFilter is "未完成" or "進行中" or "已完成" && status != statusFilter) continue;
            if (priorityFilter is "High" or "Medium" or "Low" && priority != priorityFilter) continue;
            if (!string.IsNullOrWhiteSpace(keyword) &&
                !title.Contains(keyword, StringComparison.OrdinalIgnoreCase) &&
                !note.Contains(keyword, StringComparison.OrdinalIgnoreCase)) continue;

            var row = table.NewRow();
            foreach (DataColumn col in _allTodos.Columns) row[col.ColumnName] = source[col.ColumnName];
            row["提醒"] = BuildReminderText(source);
            table.Rows.Add(row);
        }
        return table;
    }

    private static string RewardFallbackMessage(string action, int points)
    {
        return action switch
        {
            "每日登入" => "今天也登入整理生活，先從一件小事開始就很好。",
            "設定預算" => "預算已更新，這個月的花費方向更清楚了。",
            "記帳" or "新增記帳" or "餵食寵物" or "寵物補水" or "陪寵物玩" => "這筆操作已完成，系統已幫你記錄努力成果。",
            "解鎖寵物" => "新的寵物已加入收藏，可以到上方寵物區切換照顧。",
            _ => points > 0 ? $"完成「{action}」，獲得 {points} 點獎勵。" : $"完成「{action}」，已留下紀錄。"
        };
    }

    private void RefreshSummaryCards()
    {
        _summaryCards.Controls.Clear();
        var total = _allTodos.Rows.Count;
        var todo = 0;
        var doing = 0;
        var done = 0;
        var overdue = 0;
        var cost = 0;

        foreach (DataRow row in _allTodos.Rows)
        {
            var status = Convert.ToString(row["狀態"]) ?? "";
            if (status == "已完成") done++;
            else if (status == "進行中") doing++;
            else todo++;
            if (IsOverdue(row)) overdue++;
            cost += SafeInt(row["預估費用"]);
        }

        _summaryCards.Controls.Add(MakeSummaryCard("全部", $"{total} 項", Color.FromArgb(238, 242, 255), Color.FromArgb(67, 56, 202)));
        _summaryCards.Controls.Add(MakeSummaryCard("未完成", $"{todo} 項", Color.FromArgb(219, 234, 254), Color.FromArgb(30, 64, 175)));
        _summaryCards.Controls.Add(MakeSummaryCard("進行中", $"{doing} 項", Color.FromArgb(254, 249, 195), Color.FromArgb(133, 77, 14)));
        _summaryCards.Controls.Add(MakeSummaryCard("已完成", $"{done} 項", Color.FromArgb(220, 252, 231), Color.FromArgb(22, 101, 52)));
        _summaryCards.Controls.Add(MakeSummaryCard("逾期", $"{overdue} 項", Color.FromArgb(255, 228, 230), Color.FromArgb(159, 18, 57)));
        _summaryCards.Controls.Add(MakeSummaryCard("預估費用", $"NT$ {cost:N0}", Color.FromArgb(241, 245, 249), Color.FromArgb(51, 65, 85)));
        ResizeSummaryCards();
    }

    private static Control MakeSummaryCard(string title, string value, Color back, Color fore)
    {
        var card = new CutePanel
        {
            Width = 142,
            Height = 86,
            CornerRadius = 18,
            BorderThickness = 1,
            BorderColor = ControlPaint.Dark(back),
            BackColor = back,
            Padding = new Padding(14, 9, 14, 9),
            Margin = new Padding(0, 0, 12, 0)
        };
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = back
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(new Label
        {
            Text = title,
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 9.2f, FontStyle.Bold),
            ForeColor = Color.FromArgb(71, 85, 105),
            BackColor = back,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        }, 0, 0);
        layout.Controls.Add(new Label
        {
            Text = value,
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", value.Length > 12 ? 12.0f : 16.0f, FontStyle.Bold),
            ForeColor = fore,
            BackColor = back,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        }, 0, 1);
        card.Controls.Add(layout);
        return card;
    }

    private void ResizeSummaryCards()
    {
        if (_summaryCards.Width <= 0 || _summaryCards.Controls.Count == 0) return;
        var count = _summaryCards.Controls.Count;
        var gap = 12;
        var width = Math.Max(118, (_summaryCards.ClientSize.Width - gap * (count - 1)) / count);
        foreach (Control control in _summaryCards.Controls)
        {
            control.Width = width;
            control.Height = Math.Max(78, _summaryCards.ClientSize.Height - 2);
            control.Margin = new Padding(0, 0, gap, 0);
        }
    }

    private void FormatGrid()
    {
        if (_grid.Columns.Count == 0) return;
        _grid.EnableHeadersVisualStyles = false;
        _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(239, 246, 255);
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(30, 64, 175);
        _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft JhengHei UI", 10.4f, FontStyle.Bold);
        _grid.ColumnHeadersHeight = 42;
        _grid.DefaultCellStyle.Font = new Font("Microsoft JhengHei UI", 10.0f);
        _grid.DefaultCellStyle.Padding = new Padding(8, 4, 8, 4);
        _grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(191, 219, 254);
        _grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(15, 23, 42);
        _grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
        _grid.GridColor = Color.FromArgb(226, 232, 240);
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        _grid.ScrollBars = ScrollBars.Both;
        _grid.RowTemplate.Height = 40;

        if (_grid.Columns.Contains("編號")) _grid.Columns["編號"].Visible = false;
        SetColumn("標題", 320);
        SetColumn("開始日", 128);
        SetColumn("到期日", 128);
        SetColumn("優先", 104);
        SetColumn("狀態", 110);
        SetColumn("提醒", 132);
        SetColumn("預估費用", 116);
        if (_grid.Columns.Contains("備註"))
        {
            _grid.Columns["備註"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            _grid.Columns["備註"].MinimumWidth = 280;
        }

        if (!_grid.Columns.Contains(ActionColumnName))
        {
            var actionColumn = new DataGridViewButtonColumn
            {
                Name = ActionColumnName,
                HeaderText = "操作",
                Text = "改狀態",
                UseColumnTextForButtonValue = true,
                FlatStyle = FlatStyle.Flat,
                Width = 102,
                MinimumWidth = 102
            };
            _grid.Columns.Add(actionColumn);
        }
        _grid.Columns[ActionColumnName].Width = 102;
        _grid.Columns[ActionColumnName].MinimumWidth = 102;
        _grid.Columns[ActionColumnName].DisplayIndex = _grid.Columns.Count - 1;

        foreach (DataGridViewColumn col in _grid.Columns)
        {
            col.SortMode = DataGridViewColumnSortMode.NotSortable;
        }

        foreach (DataGridViewRow row in _grid.Rows)
        {
            if (row.IsNewRow) continue;
            var status = CellText(row, "狀態");
            var priority = CellText(row, "優先");
            var overdue = IsOverdue(row);

            row.DefaultCellStyle.BackColor = overdue ? Color.FromArgb(255, 241, 242) : RowBackColor(status);
            row.DefaultCellStyle.SelectionBackColor = overdue ? Color.FromArgb(254, 205, 211) : Color.FromArgb(191, 219, 254);
            row.DefaultCellStyle.SelectionForeColor = Color.FromArgb(15, 23, 42);

            if (_grid.Columns.Contains("狀態"))
            {
                row.Cells["狀態"].Style.BackColor = StatusBack(status, overdue);
                row.Cells["狀態"].Style.ForeColor = StatusFore(status, overdue);
                row.Cells["狀態"].Style.Font = new Font("Microsoft JhengHei UI", 10.0f, FontStyle.Bold);
                row.Cells["狀態"].ToolTipText = "點這格可直接切換狀態";
            }
            if (_grid.Columns.Contains("優先"))
            {
                row.Cells["優先"].Style.BackColor = PriorityBack(priority);
                row.Cells["優先"].Style.ForeColor = PriorityFore(priority);
                row.Cells["優先"].Style.Font = new Font("Microsoft JhengHei UI", 10.0f, FontStyle.Bold);
            }
            if (_grid.Columns.Contains("提醒"))
            {
                row.Cells["提醒"].Style.ForeColor = overdue ? Color.FromArgb(159, 18, 57) : Color.FromArgb(71, 85, 105);
                row.Cells["提醒"].Style.Font = new Font("Microsoft JhengHei UI", 9.5f, overdue ? FontStyle.Bold : FontStyle.Regular);
            }
            if (_grid.Columns.Contains("預估費用"))
            {
                row.Cells["預估費用"].Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
        }
    }

    private void SetColumn(string name, int width)
    {
        if (!_grid.Columns.Contains(name)) return;
        _grid.Columns[name].Width = width;
        _grid.Columns[name].MinimumWidth = Math.Min(width, 90);
        _grid.Columns[name].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
    }

    private void Grid_CellClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
        var name = _grid.Columns[e.ColumnIndex].Name;
        if (name != "狀態" && name != "提醒") return;
        _grid.CurrentCell = _grid.Rows[e.RowIndex].Cells[e.ColumnIndex];
        var rect = _grid.GetCellDisplayRectangle(e.ColumnIndex, e.RowIndex, true);
        ShowStatusMenu(_grid.Rows[e.RowIndex], new Point(rect.Left, rect.Bottom + 2));
    }

    private void Grid_CellContentClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
        var name = _grid.Columns[e.ColumnIndex].Name;
        if (name != ActionColumnName) return;
        _grid.CurrentCell = _grid.Rows[e.RowIndex].Cells[e.ColumnIndex];
        var rect = _grid.GetCellDisplayRectangle(e.ColumnIndex, e.RowIndex, true);
        ShowStatusMenu(_grid.Rows[e.RowIndex], new Point(rect.Left, rect.Bottom + 2));
    }

    private void Grid_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
        _grid.CurrentCell = _grid.Rows[e.RowIndex].Cells[e.ColumnIndex];
        var rect = _grid.GetCellDisplayRectangle(e.ColumnIndex, e.RowIndex, true);
        ShowStatusMenu(_grid.Rows[e.RowIndex], new Point(rect.Left, rect.Bottom + 2));
    }

    private void Grid_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Right) return;
        var hit = _grid.HitTest(e.X, e.Y);
        if (hit.RowIndex < 0) return;
        var colIndex = hit.ColumnIndex >= 0 ? hit.ColumnIndex : 0;
        _grid.CurrentCell = _grid.Rows[hit.RowIndex].Cells[colIndex];
        _grid.Rows[hit.RowIndex].Selected = true;
        ShowStatusMenu(_grid.Rows[hit.RowIndex], new Point(e.X, e.Y));
    }

    private void ShowStatusMenu(DataGridViewRow row, Point gridLocation)
    {
        var id = RowIdFromRow(row);
        if (id == 0) return;
        var current = CellText(row, "狀態");
        var due = RowDate(row, "到期日", DateTime.Today);
        var menu = new ContextMenuStrip
        {
            Font = new Font("Microsoft JhengHei UI", 10.0f),
            ShowImageMargin = false
        };
        AddStatusMenuItem(menu, id, due, current, "未完成");
        AddStatusMenuItem(menu, id, due, current, "進行中");
        AddStatusMenuItem(menu, id, due, current, "已完成");
        menu.Items.Add(new ToolStripSeparator());
        var edit = new ToolStripMenuItem("帶入上方表單") { Font = new Font("Microsoft JhengHei UI", 10.0f, FontStyle.Bold) };
        edit.Click += (_, _) => Fill();
        menu.Items.Add(edit);
        menu.Show(_grid, gridLocation);
    }

    private void AddStatusMenuItem(ContextMenuStrip menu, int id, DateTime due, string current, string status)
    {
        var text = status == current ? $"✓ {status}" : status;
        var item = new ToolStripMenuItem(text);
        item.Click += (_, _) => ChangeTodoStatus(id, due, status);
        menu.Items.Add(item);
    }

    private void ChangeSelectedTodoStatus(string status)
    {
        if (_grid.CurrentRow == null || _grid.CurrentRow.IsNewRow)
        {
            MessageBox.Show("請先選取一筆待辦。", "尚未選取", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        var id = RowIdFromRow(_grid.CurrentRow);
        if (id == 0) return;
        var due = RowDate(_grid.CurrentRow, "到期日", _due.Value);
        ChangeTodoStatus(id, due, status);
    }

    private void ChangeTodoStatus(int id, DateTime due, string newStatus)
    {
        if (!QueryService.CanEdit(_session))
        {
            MessageBox.Show(QueryService.ReadOnlyMessage, "目前不可編輯", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var oldStatus = _grid.CurrentRow == null ? "" : CellText(_grid.CurrentRow, "狀態");
        if (oldStatus == newStatus) return;

        try
        {
            if (newStatus == "已完成" && oldStatus != "已完成")
            {
                TodoService.Complete(_session, id, due);
            }
            else
            {
                var completedAt = newStatus == "已完成" ? DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") : null;
                DatabaseHelper.ExecuteNonQuery(
                    "UPDATE Todos SET Status=@status, CompletedAt=@done WHERE TodoId=@id",
                    DatabaseHelper.P("@status", newStatus, "@done", completedAt, "@id", id));
            }
            LoadData();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "狀態更新失敗", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ResetFilters()
    {
        _statusFilter.SelectedIndex = 0;
        _priorityFilter.SelectedIndex = 0;
        _keyword.Clear();
        ApplyCurrentFilter();
    }

    private void ClearForm()
    {
        _title.Clear();
        _start.Value = DateTime.Today;
        _due.Value = DateTime.Today.AddDays(3);
        _priority.SelectedIndex = 1;
        _status.SelectedIndex = 0;
        _cost.Value = 0;
        _note.Clear();
        _calendar.Checked = false;
        _title.Focus();
    }

    private void EnsureDemoTodos()
    {
        try
        {
            if (!QueryService.CanEdit(_session)) return;
            var r = QueryService.Resolve(_session);
            var where = QueryService.BuildScopeWhere(r);
            var existingCount = Convert.ToInt32(DatabaseHelper.ExecuteScalar(
                $"SELECT COUNT(*) FROM Todos WHERE {where}",
                DatabaseHelper.P("@u", r.userId, "@f", r.familyId, "@scope", r.scope)));

            if (existingCount >= 12) return;

            var today = DateTime.Today;
            var presets = new (string Title, int StartOffset, int DueOffset, string Priority, string Status, int Cost, string Note)[]
            {
                ("完成視窗程式預算頁 UI 美化", -2, 1, "High", "進行中", 0, "調整月份切換、摘要卡與圓餅圖排版"),
                ("整理期末專案 Demo 流程", -1, 2, "High", "進行中", 0, "準備展示順序：Dashboard、行事曆、記帳、預算、待辦"),
                ("補齊待辦事項預設資料", 0, 2, "Medium", "未完成", 0, "讓甘特圖與待辦列表展示起來更完整"),
                ("記帳管理測試資料檢查", 0, 3, "Medium", "未完成", 0, "確認收入、支出、分類與備註都有資料"),
                ("匯出本月報表測試", 1, 4, "Medium", "未完成", 0, "確認預算頁的匯出按鈕可正常產生報表"),
                ("行事曆月份切換測試", 1, 5, "Medium", "未完成", 0, "確認上月、下月、回本月按鈕不閃爍且不切字"),
                ("準備上台介紹稿", 2, 6, "High", "未完成", 0, "用 2～3 分鐘介紹系統特色與操作流程"),
                ("錄製功能展示短片", 3, 7, "Medium", "未完成", 0, "錄製新增記帳、預算分析、待辦完成的操作"),
                ("檢查資料庫初始帳號", 0, 7, "Low", "未完成", 0, "確認 student / parent / admin 測試帳號可以登入"),
                ("整理專案截圖", 2, 8, "Low", "未完成", 0, "擷取預算圓餅圖、行事曆與待辦甘特圖畫面"),
                ("最後編譯與錯誤檢查", 4, 9, "High", "未完成", 0, "用 Visual Studio 重新建置，確認沒有錯誤"),
                ("期末展示前總彩排", 5, 10, "High", "未完成", 0, "依照正式流程完整跑一次 Demo"),
                ("整理使用者操作說明", 6, 11, "Medium", "未完成", 0, "列出常用按鈕用途與資料輸入方式"),
                ("檢查預算頁高 DPI 顯示", 6, 12, "Medium", "未完成", 0, "確認摘要卡金額不被裁切"),
                ("備份完整專案資料夾", 7, 13, "Low", "未完成", 0, "把原始碼與資料庫備份到另一個資料夾"),
                ("準備 Q&A 可能問題", 8, 14, "Medium", "未完成", 0, "準備如何說明家庭模式、個人模式與資料範圍")
            };

            foreach (var item in presets)
            {
                InsertDemoTodoIfMissing(
                    r.userId,
                    r.familyId,
                    r.scope,
                    item.Title,
                    today.AddDays(item.StartOffset),
                    today.AddDays(item.DueOffset),
                    item.Priority,
                    item.Status,
                    item.Cost,
                    item.Note);
            }
        }
        catch
        {
        }
    }

    private static void InsertDemoTodoIfMissing(int userId, int? familyId, string scope, string title, DateTime start, DateTime due, string priority, string status, int cost, string note)
    {
        var exists = Convert.ToInt32(DatabaseHelper.ExecuteScalar(
            "SELECT COUNT(*) FROM Todos WHERE UserId=@u AND IFNULL(FamilyId,0)=IFNULL(@f,0) AND Scope=@scope AND Title=@title",
            DatabaseHelper.P("@u", userId, "@f", familyId, "@scope", scope, "@title", title)));
        if (exists > 0) return;

        DatabaseHelper.ExecuteNonQuery(
            "INSERT INTO Todos(UserId,FamilyId,Scope,Title,StartDate,DueDate,Priority,Status,EstimatedCost,Note,CreatedAt) " +
            "VALUES(@u,@f,@scope,@title,@st,@due,@p,@status,@cost,@note,@n)",
            DatabaseHelper.P(
                "@u", userId,
                "@f", familyId,
                "@scope", scope,
                "@title", title,
                "@st", start.ToString("yyyy-MM-dd"),
                "@due", due.ToString("yyyy-MM-dd"),
                "@p", priority,
                "@status", status,
                "@cost", cost,
                "@note", note,
                "@n", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
    }

    private bool ValidateInput()
    {
        if (_title.Text.Trim() == "") { MessageBox.Show("待辦標題不可空白。", "欄位未完成", MessageBoxButtons.OK, MessageBoxIcon.Warning); return false; }
        if (_start.Value.Date > _due.Value.Date) { MessageBox.Show("開始日期不可晚於到期日。", "日期設定錯誤", MessageBoxButtons.OK, MessageBoxIcon.Warning); return false; }
        return true;
    }

    private void Add()
    {
        if (!ValidateInput()) return;
        try
        {
            TodoService.Add(_session, _title.Text.Trim(), _start.Value, _due.Value, _priority.Text, _status.Text, (int)_cost.Value, _note.Text.Trim(), _calendar.Checked);
            LoadData();
            ClearForm();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "新增失敗", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void UpdateTodo()
    {
        if (!QueryService.CanEdit(_session))
        {
            MessageBox.Show(QueryService.ReadOnlyMessage, "目前不可編輯", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (RowId() == 0 || !ValidateInput()) return;
        try
        {
            TodoService.Update(RowId(), _title.Text.Trim(), _start.Value, _due.Value, _priority.Text, _status.Text, (int)_cost.Value, _note.Text.Trim());
            LoadData();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "修改失敗", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void Delete()
    {
        if (!QueryService.CanEdit(_session))
        {
            MessageBox.Show(QueryService.ReadOnlyMessage, "目前不可編輯", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (RowId() == 0)
        {
            MessageBox.Show("請先選取一筆待辦。", "尚未選取", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (MessageBox.Show("確定刪除這筆待辦？", "確認刪除", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        {
            TodoService.Delete(RowId());
            LoadData();
            ClearForm();
        }
    }

    private void Fill()
    {
        if (_grid.CurrentRow == null || _grid.CurrentRow.IsNewRow) return;
        _title.Text = CellText(_grid.CurrentRow, "標題");
        var st = RowDate(_grid.CurrentRow, "開始日", _start.Value);
        var due = RowDate(_grid.CurrentRow, "到期日", _due.Value);
        if (st.Year > 1900) _start.Value = st;
        if (due.Year > 1900) _due.Value = due;
        var priority = CellText(_grid.CurrentRow, "優先");
        var status = CellText(_grid.CurrentRow, "狀態");
        if (_priority.Items.Contains(priority)) _priority.Text = priority;
        if (_status.Items.Contains(status)) _status.Text = status;
        if (decimal.TryParse(CellText(_grid.CurrentRow, "預估費用"), out var cost)) _cost.Value = Math.Min(_cost.Maximum, Math.Max(_cost.Minimum, cost));
        _note.Text = CellText(_grid.CurrentRow, "備註");
    }

    private static string CellText(DataGridViewRow row, string columnName)
    {
        if (row.DataGridView == null || !row.DataGridView.Columns.Contains(columnName)) return "";
        return Convert.ToString(row.Cells[columnName].Value) ?? "";
    }

    private static int RowIdFromRow(DataGridViewRow row)
    {
        if (row.DataGridView == null || !row.DataGridView.Columns.Contains("編號")) return 0;
        return int.TryParse(Convert.ToString(row.Cells["編號"].Value), out var id) ? id : 0;
    }

    private static DateTime RowDate(DataGridViewRow row, string columnName, DateTime fallback)
    {
        return DateTime.TryParse(CellText(row, columnName), out var date) ? date.Date : fallback.Date;
    }

    private static DateTime RowDate(DataRow row, string columnName, DateTime fallback)
    {
        if (!row.Table.Columns.Contains(columnName)) return fallback.Date;
        return DateTime.TryParse(Convert.ToString(row[columnName]), out var date) ? date.Date : fallback.Date;
    }

    private static int SafeInt(object? value)
    {
        if (value == null || value == DBNull.Value) return 0;
        if (int.TryParse(Convert.ToString(value), out var v)) return v;
        if (decimal.TryParse(Convert.ToString(value), out var d)) return (int)Math.Round(d, 0, MidpointRounding.AwayFromZero);
        return 0;
    }

    private static bool IsDoneStatus(string status) => status == "已完成";

    private static bool IsOverdue(DataRow row)
    {
        var status = Convert.ToString(row["狀態"]) ?? "";
        if (IsDoneStatus(status)) return false;
        var due = RowDate(row, "到期日", DateTime.Today);
        return due.Date < DateTime.Today;
    }

    private static bool IsOverdue(DataGridViewRow row)
    {
        var status = CellText(row, "狀態");
        if (IsDoneStatus(status)) return false;
        var due = RowDate(row, "到期日", DateTime.Today);
        return due.Date < DateTime.Today;
    }

    private static string BuildReminderText(DataRow row)
    {
        var status = Convert.ToString(row["狀態"]) ?? "";
        if (status == "已完成") return "已完成";
        var due = RowDate(row, "到期日", DateTime.Today);
        var diff = (due.Date - DateTime.Today).Days;
        if (diff < 0) return $"逾期 {Math.Abs(diff)} 天";
        if (diff == 0) return "今天到期";
        if (diff == 1) return "明天到期";
        return $"剩 {diff} 天";
    }

    private static Color RowBackColor(string status) => status switch
    {
        "已完成" => Color.FromArgb(240, 253, 244),
        "進行中" => Color.FromArgb(239, 246, 255),
        _ => Color.White
    };

    private static Color StatusBack(string status, bool overdue) => overdue ? Color.FromArgb(255, 228, 230) : status switch
    {
        "已完成" => Color.FromArgb(220, 252, 231),
        "進行中" => Color.FromArgb(219, 234, 254),
        _ => Color.FromArgb(241, 245, 249)
    };

    private static Color StatusFore(string status, bool overdue) => overdue ? Color.FromArgb(159, 18, 57) : status switch
    {
        "已完成" => Color.FromArgb(22, 101, 52),
        "進行中" => Color.FromArgb(30, 64, 175),
        _ => Color.FromArgb(51, 65, 85)
    };

    private static Color PriorityBack(string priority) => priority switch
    {
        "High" => Color.FromArgb(255, 228, 230),
        "Medium" => Color.FromArgb(254, 249, 195),
        "Low" => Color.FromArgb(220, 252, 231),
        _ => Color.FromArgb(241, 245, 249)
    };

    private static Color PriorityFore(string priority) => priority switch
    {
        "High" => Color.FromArgb(159, 18, 57),
        "Medium" => Color.FromArgb(133, 77, 14),
        "Low" => Color.FromArgb(22, 101, 52),
        _ => Color.FromArgb(51, 65, 85)
    };
}

public sealed class CalendarControl : UserControl
{
    private readonly AppSession _session;
    private readonly Panel _body = new() { Dock = DockStyle.Fill, BackColor = Color.White };
    private readonly ComboBox _view = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 92 };
    private readonly Label _periodTitle = new()
    {
        AutoSize = false,
        Width = 260,
        Height = 50,
        Font = new Font("Microsoft JhengHei UI", 20, FontStyle.Bold),
        ForeColor = Color.FromArgb(15, 23, 42),
        TextAlign = ContentAlignment.MiddleLeft,
        BackColor = Color.Transparent,
        Padding = new Padding(6, 0, 0, 0),
        Margin = new Padding(0, 0, 14, 0)
    };
    private readonly Button _yearButton = Ui.SecondaryButton("年份");
    private readonly Button _monthButton = Ui.Button("月份");
    private readonly ToolTip _tip = new();
    private const string OriginalEventIdColumn = "原始編號";

    private DateTime _cursor = DateTime.Today;
    private DateTime _selectedDay = DateTime.Today;

    public CalendarControl(AppSession session)
    {
        _session = session;
        DoubleBuffered = true;
        UiSmooth.Enable(this);
        UiSmooth.Enable(_body);

        _view.Items.AddRange(new object[] { "月曆", "週", "清單" });
        _view.SelectedIndex = 0;
        _view.SelectedIndexChanged += (_, _) => Render();

        ConfigureYearMonthButtons();

        Controls.Add(Page.Shell(
            "新手提示：點年份可選更早年份；點月份會跳出 12 個月份按鈕。右側以分頁整理當日、本月與圖例，避免資訊一次全部塞在一起。",
            _body,
            BuildToolbar()));
        Render();
    }

    private static string CalendarMonthIllustration(int month) => month switch
    {
        1 => "❄️",
        2 => "🪁",
        3 => "🦋",
        4 => "☔",
        5 => "🐝",
        6 => "☀️",
        7 => "🍦",
        8 => "🌊",
        9 => "📚",
        10 => "🦇",
        11 => "🍂",
        12 => "⛄",
        _ => "📅"
    };

    private static Color CalendarMonthAccentColor(int month) => month switch
    {
        1 => Color.FromArgb(96, 165, 250),
        2 => Color.FromArgb(168, 85, 247),
        3 => Color.FromArgb(129, 140, 248),
        4 => Color.FromArgb(14, 165, 233),
        5 => Color.FromArgb(245, 158, 11),
        6 => Color.FromArgb(234, 179, 8),
        7 => Color.FromArgb(249, 115, 22),
        8 => Color.FromArgb(56, 189, 248),
        9 => Color.FromArgb(59, 130, 246),
        10 => Color.FromArgb(251, 146, 60),
        11 => Color.FromArgb(180, 83, 9),
        12 => Color.FromArgb(139, 92, 246),
        _ => Color.FromArgb(96, 165, 250)
    };

    private static Color CalendarMonthSoftColor(int month) => month switch
    {
        1 => Color.FromArgb(239, 246, 255),
        2 => Color.FromArgb(245, 243, 255),
        3 => Color.FromArgb(238, 242, 255),
        4 => Color.FromArgb(224, 242, 254),
        5 => Color.FromArgb(255, 251, 235),
        6 => Color.FromArgb(254, 249, 195),
        7 => Color.FromArgb(255, 247, 237),
        8 => Color.FromArgb(240, 249, 255),
        9 => Color.FromArgb(219, 234, 254),
        10 => Color.FromArgb(255, 237, 213),
        11 => Color.FromArgb(254, 243, 199),
        12 => Color.FromArgb(243, 232, 255),
        _ => Color.FromArgb(248, 250, 252)
    };

    private static Color CalendarMonthCanvasColor(int month) => month switch
    {
        1 => Color.FromArgb(248, 250, 255),
        2 => Color.FromArgb(250, 245, 255),
        3 => Color.FromArgb(248, 249, 255),
        4 => Color.FromArgb(240, 249, 255),
        5 => Color.FromArgb(255, 252, 242),
        6 => Color.FromArgb(255, 251, 235),
        7 => Color.FromArgb(255, 247, 237),
        8 => Color.FromArgb(245, 251, 255),
        9 => Color.FromArgb(239, 246, 255),
        10 => Color.FromArgb(255, 247, 237),
        11 => Color.FromArgb(255, 251, 235),
        12 => Color.FromArgb(250, 245, 255),
        _ => Color.FromArgb(248, 250, 252)
    };

    private static Color CalendarMonthSelectionColor(int month) => month switch
    {
        1 => Color.FromArgb(191, 219, 254),
        2 => Color.FromArgb(221, 214, 254),
        3 => Color.FromArgb(199, 210, 254),
        4 => Color.FromArgb(125, 211, 252),
        5 => Color.FromArgb(253, 230, 138),
        6 => Color.FromArgb(253, 224, 71),
        7 => Color.FromArgb(254, 215, 170),
        8 => Color.FromArgb(186, 230, 253),
        9 => Color.FromArgb(147, 197, 253),
        10 => Color.FromArgb(253, 186, 116),
        11 => Color.FromArgb(252, 211, 77),
        12 => Color.FromArgb(216, 180, 254),
        _ => Color.FromArgb(203, 213, 225)
    };

    private Control BuildToolbar()
    {
        var toolbar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 108,
            BackColor = Color.White,
            Padding = new Padding(8, 10, 8, 10)
        };

        var row1 = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 54,
            WrapContents = false,
            BackColor = Color.White,
            Padding = new Padding(4, 2, 0, 0),
            Margin = new Padding(0)
        };

        var minusYear = Ui.SecondaryButton("－年");
        var plusYear = Ui.SecondaryButton("＋年");
        var prevMonth = Ui.SecondaryButton("◀ 上月");
        var today = Ui.SecondaryButton("今天");
        var nextMonth = Ui.SecondaryButton("下月 ▶");
        var add = Ui.Button("＋ 新增事件");

        minusYear.Width = 72;
        plusYear.Width = 72;
        prevMonth.Width = 96;
        today.Width = 86;
        nextMonth.Width = 96;
        add.Width = 150;

        minusYear.Click += (_, _) => ChangeYear(-1);
        plusYear.Click += (_, _) => ChangeYear(1);
        prevMonth.Click += (_, _) => MovePeriod(-1);
        today.Click += (_, _) =>
        {
            _cursor = DateTime.Today;
            _selectedDay = DateTime.Today;
            Render();
        };
        nextMonth.Click += (_, _) => MovePeriod(1);
        add.Click += (_, _) => AddEventOnSelectedDay();

        row1.Controls.Add(_periodTitle);
        row1.Controls.Add(_yearButton);
        row1.Controls.Add(_monthButton);
        row1.Controls.Add(minusYear);
        row1.Controls.Add(plusYear);
        row1.Controls.Add(prevMonth);
        row1.Controls.Add(today);
        row1.Controls.Add(nextMonth);
        row1.Controls.Add(Ui.Label("檢視"));
        row1.Controls.Add(_view);
        row1.Controls.Add(add);

        var row2 = new Label
        {
            Dock = DockStyle.Fill,
            Height = 36,
            Text = "操作：點年份可滑動選年份，點月份可一次選 1～12 月；日期格已調整行距，事件會用分類標籤顯示。",
            ForeColor = Color.FromArgb(71, 85, 105),
            BackColor = Color.FromArgb(248, 250, 252),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(12, 0, 0, 0),
            Font = new Font("Microsoft JhengHei UI", 10)
        };

        toolbar.Controls.Add(row2);
        toolbar.Controls.Add(row1);
        return toolbar;
    }

    private void ConfigureYearMonthButtons()
    {
        _yearButton.Width = 130;
        _yearButton.Height = 42;
        _yearButton.Font = new Font("Microsoft JhengHei UI", 11, FontStyle.Bold);
        _yearButton.FlatAppearance.BorderSize = 1;
        _yearButton.MouseEnter += (_, _) => _yearButton.Focus();
        _yearButton.MouseWheel += (_, e) => ChangeYear(e.Delta > 0 ? 1 : -1);
        _yearButton.Click += (_, _) => ShowYearPicker();
        _tip.SetToolTip(_yearButton, "點這裡跳出可滾動年份清單，也可以直接輸入更早年份；滑鼠停在上面可用滾輪微調年份");

        _monthButton.Width = 130;
        _monthButton.Height = 42;
        _monthButton.Font = new Font("Microsoft JhengHei UI", 11, FontStyle.Bold);
        _monthButton.Click += (_, _) => ShowMonthPicker();
        _tip.SetToolTip(_monthButton, "點這裡跳出 12 個月份按鈕");
    }

    private void MovePeriod(int direction)
    {
        if (_view.Text == "週")
        {
            _cursor = _cursor.AddDays(direction * 7);
            _selectedDay = _selectedDay.AddDays(direction * 7);
        }
        else
        {
            _cursor = _cursor.AddMonths(direction);
            _selectedDay = new DateTime(_cursor.Year, _cursor.Month, Math.Min(_selectedDay.Day, DateTime.DaysInMonth(_cursor.Year, _cursor.Month)));
        }
        Render();
    }

    private void ChangeYear(int delta)
    {
        ChangeYearTo(Math.Clamp(_cursor.Year + delta, 1, 9999));
    }

    private void ChangeYearTo(int year)
    {
        var newYear = Math.Clamp(year, 1, 9999);
        var safeDay = Math.Min(_cursor.Day, DateTime.DaysInMonth(newYear, _cursor.Month));
        _cursor = new DateTime(newYear, _cursor.Month, safeDay);
        var selectedSafeDay = Math.Min(_selectedDay.Day, DateTime.DaysInMonth(newYear, _selectedDay.Month));
        _selectedDay = new DateTime(newYear, _selectedDay.Month, selectedSafeDay);
        Render();
    }

    private void ChangeMonth(int month)
    {
        var safeDay = Math.Min(_cursor.Day, DateTime.DaysInMonth(_cursor.Year, month));
        _cursor = new DateTime(_cursor.Year, month, safeDay);
        var selectedSafeDay = Math.Min(_selectedDay.Day, DateTime.DaysInMonth(_cursor.Year, month));
        _selectedDay = new DateTime(_cursor.Year, month, selectedSafeDay);
        Render();
    }

    private void ShowYearPicker()
    {
        var drop = new ToolStripDropDown { Padding = Padding.Empty };

        var outer = new Panel
        {
            Width = 430,
            Height = 500,
            Padding = new Padding(12),
            BackColor = Color.White
        };

        var title = new Label
        {
            Text = $"選擇年份：目前 {_cursor.Year} 年",
            Dock = DockStyle.Top,
            Height = 36,
            Font = new Font("Microsoft JhengHei UI", 12, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42),
            TextAlign = ContentAlignment.MiddleLeft
        };

        var hint = new Label
        {
            Text = "可直接輸入 1～9999 年；下方常用年份 1900～2100 可用滾輪往下滑選。",
            Dock = DockStyle.Top,
            Height = 32,
            Font = new Font("Microsoft JhengHei UI", 9),
            ForeColor = Color.FromArgb(71, 85, 105),
            TextAlign = ContentAlignment.MiddleLeft
        };

        var inputRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 46,
            WrapContents = false,
            BackColor = Color.White,
            Padding = new Padding(0, 4, 0, 4)
        };

        var yearInput = new NumericUpDown
        {
            Minimum = 1,
            Maximum = 9999,
            Value = Math.Clamp(_cursor.Year, 1, 9999),
            Width = 110,
            Height = 32,
            Font = new Font("Microsoft JhengHei UI", 11, FontStyle.Bold)
        };

        var jump = Ui.Button("跳到年份");
        jump.Width = 96;
        jump.Height = 32;
        jump.Click += (_, _) =>
        {
            drop.Close();
            ChangeYearTo((int)yearInput.Value);
        };

        var tenYearsAgo = Ui.SecondaryButton("－10 年");
        var tenYearsLater = Ui.SecondaryButton("＋10 年");
        tenYearsAgo.Width = 80;
        tenYearsLater.Width = 80;
        tenYearsAgo.Height = 32;
        tenYearsLater.Height = 32;
        tenYearsAgo.Click += (_, _) =>
        {
            drop.Close();
            ChangeYearTo(Math.Clamp(_cursor.Year - 10, 1, 9999));
        };
        tenYearsLater.Click += (_, _) =>
        {
            drop.Close();
            ChangeYearTo(Math.Clamp(_cursor.Year + 10, 1, 9999));
        };

        inputRow.Controls.Add(Ui.Label("年份"));
        inputRow.Controls.Add(yearInput);
        inputRow.Controls.Add(jump);
        inputRow.Controls.Add(tenYearsAgo);
        inputRow.Controls.Add(tenYearsLater);

        var quick = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 48,
            WrapContents = false,
            BackColor = Color.White,
            Padding = new Padding(0, 8, 0, 0)
        };

        var thisYear = Ui.Button("今年");
        var y2000 = Ui.SecondaryButton("2000");
        var y2010 = Ui.SecondaryButton("2010");
        var y2020 = Ui.SecondaryButton("2020");
        thisYear.Width = 74;
        y2000.Width = 74;
        y2010.Width = 74;
        y2020.Width = 74;

        thisYear.Click += (_, _) => { drop.Close(); ChangeYearTo(DateTime.Today.Year); };
        y2000.Click += (_, _) => { drop.Close(); ChangeYearTo(2000); };
        y2010.Click += (_, _) => { drop.Close(); ChangeYearTo(2010); };
        y2020.Click += (_, _) => { drop.Close(); ChangeYearTo(2020); };

        quick.Controls.Add(thisYear);
        quick.Controls.Add(y2000);
        quick.Controls.Add(y2010);
        quick.Controls.Add(y2020);

        var scroll = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Color.White,
            Padding = new Padding(0, 6, 0, 0)
        };

        var grid = new TableLayoutPanel
        {
            ColumnCount = 5,
            RowCount = 41,
            AutoSize = true,
            BackColor = Color.White
        };
        for (var c = 0; c < 5; c++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 78));
        for (var r = 0; r < 41; r++) grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));

        var index = 0;
        for (var year = 1900; year <= 2100; year++)
        {
            var y = year;
            var b = new Button
            {
                Text = $"{y}",
                Width = 70,
                Height = 30,
                Margin = new Padding(4),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Font = new Font("Microsoft JhengHei UI", 9, FontStyle.Bold),
                BackColor = y == _cursor.Year ? Color.FromArgb(66, 133, 244) : Color.FromArgb(232, 240, 254),
                ForeColor = y == _cursor.Year ? Color.White : Color.FromArgb(15, 23, 42),
                UseVisualStyleBackColor = false
            };
            b.FlatAppearance.BorderSize = 0;
            b.Click += (_, _) =>
            {
                drop.Close();
                ChangeYearTo(y);
            };
            grid.Controls.Add(b, index % 5, index / 5);
            index++;
        }

        scroll.Controls.Add(grid);

        outer.Controls.Add(scroll);
        outer.Controls.Add(quick);
        outer.Controls.Add(inputRow);
        outer.Controls.Add(hint);
        outer.Controls.Add(title);

        drop.Items.Add(new ToolStripControlHost(outer)
        {
            Padding = Padding.Empty,
            Margin = Padding.Empty,
            AutoSize = false,
            Size = outer.Size
        });
        drop.Show(_yearButton, new Point(0, _yearButton.Height));
    }

    private void ShowMonthPicker()
    {
        var drop = new ToolStripDropDown { Padding = Padding.Empty };
        var panel = new TableLayoutPanel
        {
            ColumnCount = 3,
            RowCount = 4,
            Padding = new Padding(10),
            BackColor = Color.White,
            AutoSize = true
        };

        for (var c = 0; c < 3; c++) panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
        for (var r = 0; r < 4; r++) panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));

        for (var m = 1; m <= 12; m++)
        {
            var month = m;
            var b = new Button
            {
                Text = $"{month} 月",
                Dock = DockStyle.Fill,
                Margin = new Padding(5),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold),
                BackColor = month == _cursor.Month ? CalendarMonthAccentColor(month) : CalendarMonthSoftColor(month),
                ForeColor = Color.FromArgb(15, 23, 42),
                UseVisualStyleBackColor = false
            };
            b.FlatAppearance.BorderSize = 0;
            b.Click += (_, _) =>
            {
                drop.Close();
                ChangeMonth(month);
            };
            panel.Controls.Add(b, (m - 1) % 3, (m - 1) / 3);
        }

        drop.Items.Add(new ToolStripControlHost(panel)
        {
            Padding = Padding.Empty,
            Margin = Padding.Empty,
            AutoSize = true
        });
        drop.Show(_monthButton, new Point(0, _monthButton.Height));
    }

    private void AddEventOnSelectedDay()
    {
        if (!QueryService.CanEdit(_session))
        {
            MessageBox.Show(QueryService.ReadOnlyMessage, "目前不可編輯", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var f = new QuickEventForm(_session, _selectedDay == default ? DateTime.Today : _selectedDay);
        if (f.ShowDialog(this) == DialogResult.OK)
        {
            _cursor = f.CreatedStart.Date;
            _selectedDay = f.CreatedStart.Date;
            Render();
        }
    }

    private void AddBirthdayOnSelectedDay()
    {
        if (!QueryService.CanEdit(_session))
        {
            MessageBox.Show(QueryService.ReadOnlyMessage, "目前不可編輯", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var f = new BirthdayEventForm(_session, _selectedDay == default ? DateTime.Today : _selectedDay);
        if (f.ShowDialog(this) == DialogResult.OK)
        {
            _cursor = f.CreatedStart.Date;
            _selectedDay = f.CreatedStart.Date;
            Render();
        }
    }

    private void AddPeriodOnSelectedDay()
    {
        if (!QueryService.CanEdit(_session))
        {
            MessageBox.Show(QueryService.ReadOnlyMessage, "目前不可編輯", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var f = new PeriodPredictionForm(_session, _selectedDay == default ? DateTime.Today : _selectedDay);
        if (f.ShowDialog(this) == DialogResult.OK)
        {
            _cursor = f.CreatedStart.Date;
            _selectedDay = f.CreatedStart.Date;
            Render();
        }
    }

    private void Render()
    {
        UiSmooth.Run(_body, () =>
        {
            UpdateToolbarText();
            _body.Controls.Clear();

            var monthCanvas = CalendarMonthCanvasColor(_cursor.Month);
            _body.BackColor = monthCanvas;

            var events = AddHolidayEvents(ExpandPeriodEvents(ExpandBirthdayEvents(CalendarService.GetEvents(_session))));
            if (_view.Text == "清單")
            {
                var listView = BuildListView(events);
                UiSmooth.Enable(listView);
                _body.Controls.Add(listView);
                return;
            }

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = monthCanvas,
                Padding = new Padding(0)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 480));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var calendarPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = monthCanvas,
                Padding = new Padding(0, 0, 10, 0)
            };
            calendarPanel.Controls.Add(_view.Text == "週" ? BuildWeekCalendar(events) : BuildMonthCalendar(events));

            layout.Controls.Add(calendarPanel, 0, 0);
            layout.Controls.Add(BuildDayAgenda(events), 1, 0);
            UiSmooth.Enable(layout);
            _body.Controls.Add(layout);
        });
    }

    private void UpdateToolbarText()
    {
        var accent = CalendarMonthAccentColor(_cursor.Month);
        var soft = CalendarMonthSoftColor(_cursor.Month);

        _periodTitle.Text = _view.Text == "週"
            ? $"{WeekStart(_cursor):yyyy/MM/dd} 這週"
            : $"{_cursor:yyyy 年 M 月}";

        _periodTitle.ForeColor = Color.FromArgb(15, 23, 42);
        _yearButton.Text = $"{_cursor:yyyy} 年\n選年份";
        _monthButton.Text = $"{_cursor:M} 月\n點我選月份";

        _yearButton.BackColor = soft;
        _yearButton.ForeColor = Color.FromArgb(30, 41, 59);
        _yearButton.FlatAppearance.BorderColor = accent;
        _monthButton.BackColor = accent;
        _monthButton.ForeColor = Color.FromArgb(15, 23, 42);
        _monthButton.FlatAppearance.BorderColor = accent;
    }

    private Control BuildListView(DataTable events)
    {
        var panel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(8) };
        var grid = Ui.Grid();
        grid.DataSource = events;
        grid.DataBindingComplete += (_, _) =>
        {
            if (grid.Columns.Contains("編號")) grid.Columns["編號"].Visible = false;
            if (grid.Columns.Contains(OriginalEventIdColumn)) grid.Columns[OriginalEventIdColumn].Visible = false;
            if (grid.Columns.Contains("日期")) grid.Columns["日期"].Width = 110;
            if (grid.Columns.Contains("標題")) grid.Columns["標題"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        };
        panel.Controls.Add(grid);
        return panel;
    }

    private Control BuildMonthCalendar(DataTable events)
    {
        var firstOfMonth = new DateTime(_cursor.Year, _cursor.Month, 1);
        var start = firstOfMonth.AddDays(-(((int)firstOfMonth.DayOfWeek + 6) % 7));
        return BuildCalendarTable(events, start, 42);
    }

    private Control BuildWeekCalendar(DataTable events)
    {
        return BuildCalendarTable(events, WeekStart(_cursor), 7);
    }

    private Control BuildCalendarTable(DataTable events, DateTime start, int dayCount)
    {
        var weekRows = dayCount / 7;
        var accent = CalendarMonthAccentColor(_cursor.Month);
        var soft = CalendarMonthSoftColor(_cursor.Month);
        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 7,
            RowCount = weekRows + 1,
            CellBorderStyle = TableLayoutPanelCellBorderStyle.Single,
            BackColor = accent
        };

        for (var c = 0; c < 7; c++) table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 7f));
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        for (var r = 1; r <= weekRows; r++) table.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / weekRows));

        string[] weekNames = { "週一", "週二", "週三", "週四", "週五", "週六", "週日" };
        for (var c = 0; c < 7; c++)
        {
            table.Controls.Add(new Label
            {
                Text = weekNames[c],
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold),
                BackColor = soft,
                ForeColor = c >= 5 ? Color.FromArgb(185, 28, 28) : Color.FromArgb(51, 65, 85)
            }, c, 0);
        }

        for (var i = 0; i < dayCount; i++)
        {
            var day = start.AddDays(i);
            var rows = events.AsEnumerable()
                .Where(x => RowText(x, 1) == day.ToString("yyyy-MM-dd"))
                .OrderBy(x => RowText(x, 2))
                .ToList();
            table.Controls.Add(BuildDayCell(day, rows), i % 7, i / 7 + 1);
        }

        return table;
    }

    private Control BuildDayCell(DateTime day, List<DataRow> rows)
    {
        var isToday = day.Date == DateTime.Today;
        var isSelected = day.Date == _selectedDay.Date;
        var inCurrentMonth = day.Month == _cursor.Month;

        var cell = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = isSelected
                ? CalendarMonthSelectionColor(day.Month)
                : isToday
                    ? CalendarMonthSoftColor(day.Month)
                    : inCurrentMonth
                        ? Color.White
                        : Color.FromArgb(248, 250, 252),
            Padding = new Padding(9),
            Cursor = Cursors.Hand
        };

        var lunarText = GetLunarShortText(day);
        var holidayText = string.Join("、", GetHolidayInfos(day).Select(x => x.ShortTitle).Distinct().Take(2));

        var dateHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 54,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 0, 0, 0)
        };

        var dateLine = new Label
        {
            Text = $"{day:MM/dd ddd}",
            Dock = DockStyle.Top,
            Height = 27,
            Font = new Font("Microsoft JhengHei UI", 10.8f, FontStyle.Bold),
            ForeColor = isSelected || isToday ? CalendarMonthAccentColor(day.Month) : inCurrentMonth ? Color.FromArgb(30, 41, 59) : Color.FromArgb(148, 163, 184),
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var lunarLine = new Label
        {
            Text = lunarText,
            Dock = DockStyle.Top,
            Height = 23,
            Font = new Font("Microsoft JhengHei UI", 8.8f, FontStyle.Regular),
            ForeColor = inCurrentMonth ? Color.FromArgb(71, 85, 105) : Color.FromArgb(148, 163, 184),
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Cursor = Cursors.Hand
        };

        // 日期文字本身也是子控制項；如果只綁 Panel.Click，點在日期文字上不會觸發選取。
        dateLine.Cursor = Cursors.Hand;
        dateLine.Click += (_, _) => SelectDay(day);
        lunarLine.Click += (_, _) => SelectDay(day);

        dateHeader.Controls.Add(lunarLine);
        dateHeader.Controls.Add(dateLine);

        var holidayInfos = GetHolidayInfos(day);
        if (holidayInfos.Count > 0)
        {
            var iconText = HolidayIllustration(holidayInfos);
            var iconFont = new Font("Segoe UI Emoji", 10.5f, FontStyle.Regular);
            var measured = TextRenderer.MeasureText(
                iconText,
                iconFont,
                new Size(160, 28),
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            var iconWidth = Math.Min(82, Math.Max(36, measured.Width + 16));

            var holidayIcon = new Label
            {
                Text = iconText,
                Width = iconWidth,
                Height = 26,
                Font = iconFont,
                ForeColor = Color.FromArgb(146, 64, 14),
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter,
                AutoEllipsis = false,
                Cursor = Cursors.Hand,
                UseCompatibleTextRendering = true
            };

            void PlaceHolidayIcon()
            {
                holidayIcon.Location = new Point(
                    Math.Max(0, dateHeader.ClientSize.Width - holidayIcon.Width - 5),
                    1);
            }

            PlaceHolidayIcon();
            holidayIcon.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            holidayIcon.Click += (_, _) => ShowHolidayHint(day, holidayText);
            dateHeader.Resize += (_, _) => PlaceHolidayIcon();
            dateHeader.Controls.Add(holidayIcon);
            holidayIcon.BringToFront();
        }

        var eventArea = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = false,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 8, 0, 0)
        };

        var visibleRows = rows
            .Where(x => RowText(x, 5) != "Holiday" && RowText(x, 5) != "LunarHoliday")
            .ToList();

        foreach (var row in visibleRows.Take(2))
        {
            var chip = MakeEventChip(row, compact: true);
            eventArea.Controls.Add(chip);
        }

        if (visibleRows.Count > 2)
        {
            var more = new Label
            {
                Text = $"＋ 還有 {visibleRows.Count - 2} 件",
                Height = 24,
                Width = 180,
                ForeColor = Color.FromArgb(37, 99, 235),
                Font = new Font("Microsoft JhengHei UI", 9, FontStyle.Bold | FontStyle.Underline),
                BackColor = Color.Transparent,
                AutoEllipsis = true,
                Cursor = Cursors.Hand
            };

            // 這個 Label 之前沒有 Click，所以點「還有 N 件」看起來沒有反應。
            // 現在點它會選取當天，右側「當日行程」會列出完整事件。
            more.Click += (_, _) => SelectDay(day);
            more.DoubleClick += (_, _) => ShowDayEventListDialog(day, visibleRows);
            eventArea.Controls.Add(more);
        }

        eventArea.Resize += (_, _) => ResizeEventChips(eventArea);
        cell.Controls.Add(eventArea);
        cell.Controls.Add(dateHeader);

        cell.Click += (_, _) => SelectDay(day);
        dateHeader.Click += (_, _) => SelectDay(day);
        eventArea.Click += (_, _) => SelectDay(day);
        cell.DoubleClick += (_, _) => ShowDayEventListDialog(day, visibleRows);
        dateHeader.DoubleClick += (_, _) => ShowDayEventListDialog(day, visibleRows);
        eventArea.DoubleClick += (_, _) => ShowDayEventListDialog(day, visibleRows);
        return cell;
    }

    private void ShowDayEventListDialog(DateTime day, List<DataRow> rows)
    {
        var realRows = rows
            .Where(x => RowText(x, 5) != "Holiday" && RowText(x, 5) != "LunarHoliday")
            .OrderBy(x => RowText(x, 2))
            .ToList();

        if (realRows.Count == 0)
        {
            SelectDay(day);
            return;
        }

        using var dialog = new Form
        {
            Text = $"{day:yyyy-MM-dd} 當日行程",
            StartPosition = FormStartPosition.CenterParent,
            Size = new Size(520, 640),
            MinimumSize = new Size(480, 520),
            Font = new Font("Microsoft JhengHei UI", 10),
            BackColor = Color.White,
            AutoScaleMode = AutoScaleMode.Dpi
        };

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(22, 18, 22, 18),
            BackColor = Color.White
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));

        root.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Text = $"{day:yyyy-MM-dd}  共有 {realRows.Count} 件行程",
            Font = new Font("Microsoft JhengHei UI", 15, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42),
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);

        var list = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = Color.FromArgb(248, 250, 252),
            Padding = new Padding(10)
        };

        foreach (var row in realRows)
        {
            var chip = MakeEventChip(row, compact: false);
            chip.Width = 430;
            chip.Margin = new Padding(0, 0, 0, 10);
            list.Controls.Add(chip);
        }

        list.Resize += (_, _) =>
        {
            foreach (Control c in list.Controls)
            {
                c.Width = Math.Max(280, list.ClientSize.Width - 24);
            }
        };

        var footer = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Color.White,
            Padding = new Padding(0, 10, 0, 0)
        };

        var close = Ui.SecondaryButton("關閉");
        close.Width = 100;
        close.Height = 38;
        close.Click += (_, _) => dialog.Close();
        footer.Controls.Add(close);

        root.Controls.Add(list, 0, 1);
        root.Controls.Add(footer, 0, 2);
        dialog.Controls.Add(root);
        dialog.ShowDialog(this);
    }

    private static string HolidayIllustration(List<HolidayInfo> holidays)
    {
        var icons = holidays
            .Select(h => HolidayEmojiForTitle(h.ShortTitle, h.Type))
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct()
            .Take(3)
            .ToList();
        return icons.Count == 0 ? "✨" : string.Join("", icons);
    }

    private static string HolidayEmojiForTitle(string title, string type = "Holiday")
    {
        var text = StripCalendarEmoji(title);

        if (text.Contains("端午")) return "🐉";
        if (text.Contains("中秋")) return "🌕";
        if (text.Contains("春節") || text.Contains("農曆新年")) return "🧧";
        if (text.Contains("除夕")) return "🧨";
        if (text.Contains("大年初二") || text.Contains("大年初三")) return "🧧";
        if (text.Contains("元宵")) return "🏮";
        if (text.Contains("七夕")) return "💞";
        if (text.Contains("中元")) return "🕯️";
        if (text.Contains("重陽")) return "⛰️";
        if (text.Contains("臘八")) return "🥣";
        if (text.Contains("小年")) return "🧹";

        if (text.Contains("元旦")) return "🎆";
        if (text.Contains("情人")) return "💝";
        if (text.Contains("和平紀念")) return "🕊️";
        if (text.Contains("兒童")) return "🎈";
        if (text.Contains("勞動")) return "💼";
        if (text.Contains("清明")) return "🌿";
        if (text.Contains("母親")) return "🌷";
        if (text.Contains("父親")) return "👔";
        if (text.Contains("教師")) return "🍎";
        if (text.Contains("國慶")) return "🇹🇼";
        if (text.Contains("萬聖")) return "🎃";
        if (text.Contains("平安夜")) return "🌟";
        if (text.Contains("聖誕")) return "🎄";
        if (text.Contains("跨年")) return "🎆";

        return type == "LunarHoliday" ? "🧧" : "✨";
    }

    private static string StripCalendarEmoji(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";

        var tokens = new[]
        {
            "🎂", "🎉", "🧧", "🌙", "🐉", "🌕", "🏮", "💝", "💞", "🌷", "👔", "🍎", "🎄", "🎆",
            "🌿", "🎈", "🕊️", "💼", "🇹🇼", "🎃", "🌟", "🧨", "🕯️", "⛰️", "🥣", "🧹", "✨"
        };
        foreach (var token in tokens) text = text.Replace(token, "");
        return text.Trim();
    }

    private void ShowHolidayHint(DateTime day, string holidayText)
    {
        SelectDay(day);
        if (!string.IsNullOrWhiteSpace(holidayText))
        {
            MessageBox.Show($"{day:yyyy-MM-dd} 的重要日：{holidayText}", "重要日", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private void ResizeEventChips(FlowLayoutPanel area)
    {
        foreach (Control c in area.Controls)
        {
            c.Width = Math.Max(40, area.ClientSize.Width - 8);
        }
    }

    private Label MakeEventChip(DataRow row, bool compact)
    {
        var type = RowText(row, 5);
        var rawTitle = RowText(row, 4);
        var cleanTitle = StripCalendarEmoji(rawTitle);
        var start = RowText(row, 2);
        var tag = EventTagText(type);

        string text;
        if (type == "Birthday")
        {
            text = compact
                ? $"🎂 生日｜{cleanTitle}"
                : $"🎂 重要生日\n{start} - {RowText(row, 3)}\n{cleanTitle}\n記得準備祝福 / 禮物";
        }
        else if (type == "PeriodPrediction")
        {
            text = compact
                ? $"🌙 生理期｜{cleanTitle.Replace("生理期預測", "預測")}"
                : $"🌙 生理期預測\n{cleanTitle}\n依週期推估，僅作提醒，可依實際狀況調整。";
        }
        else if (type == "Holiday" || type == "LunarHoliday")
        {
            var icon = HolidayEmojiForTitle(cleanTitle, type);
            text = compact
                ? $"{icon} {cleanTitle}"
                : $"{icon} {TypeText(type)}\n{cleanTitle}\n{RowText(row, 7)}";
        }
        else
        {
            var displayTitle = string.IsNullOrWhiteSpace(rawTitle) ? TypeText(type) : rawTitle;
            var timePrefix = string.IsNullOrWhiteSpace(start) ? "" : $"{start} ";

            // 月曆格子空間很小，只顯示「時間 + 事件名稱」。
            // 不把 CoupleEvent / FamilyEvent / StudentEvent 這種內部分類字串放在前面，
            // 使用者看行事曆時應該直接看到「要做什麼」。
            text = compact
                ? $"{timePrefix}{displayTitle}"
                : $"{displayTitle}\n{start} - {RowText(row, 3)}\n{ScopeText(RowText(row, 6))} / {TypeText(type)}";
        }

        var chip = new Label
        {
            Text = text,
            AutoSize = false,
            Width = compact ? 190 : 310,
            Height = compact ? CompactChipHeight(type) : FullChipHeight(type),
            Padding = compact ? new Padding(8, 6, 8, 5) : new Padding(12, 11, 12, 9),
            BackColor = EventColor(type),
            ForeColor = EventForeColor(type),
            AutoEllipsis = true,
            Margin = new Padding(0, 0, 0, compact ? 8 : 10),
            Font = new Font("Microsoft JhengHei UI", compact ? 9.4f : 10.6f, IsSpecialEvent(type) ? FontStyle.Bold : FontStyle.Regular),
            Cursor = Cursors.Hand,
            BorderStyle = compact && (type == "Holiday" || type == "LunarHoliday") ? BorderStyle.None : IsSpecialEvent(type) ? BorderStyle.FixedSingle : BorderStyle.None
        };

        chip.Click += (_, _) => ShowEventDetail(row);
        return chip;
    }

    private static int CompactChipHeight(string eventType) => eventType switch
    {
        "Birthday" => 38,
        "Holiday" => 34,
        "LunarHoliday" => 34,
        "PeriodPrediction" => 38,
        _ => 34
    };

    private static int FullChipHeight(string eventType) => eventType switch
    {
        "Birthday" => 104,
        "Holiday" => 88,
        "LunarHoliday" => 88,
        "PeriodPrediction" => 96,
        _ => 82
    };

    private static bool IsSpecialEvent(string eventType) => eventType is "Birthday" or "Holiday" or "LunarHoliday" or "PeriodPrediction" or "Exam" or "Payment" or "Health" or "Anniversary";

    private static Color EventForeColor(string eventType) => eventType switch
    {
        "Birthday" => Color.FromArgb(124, 45, 18),
        "Holiday" => Color.FromArgb(113, 63, 18),
        "LunarHoliday" => Color.FromArgb(113, 63, 18),
        "PeriodPrediction" => Color.FromArgb(131, 24, 67),
        "CoupleEvent" => Color.FromArgb(157, 23, 77),
        "Exam" => Color.FromArgb(127, 29, 29),
        "Payment" => Color.FromArgb(120, 53, 15),
        "Health" => Color.FromArgb(22, 78, 99),
        _ => Color.FromArgb(15, 23, 42)
    };

    private static string EventTagText(string eventType) => eventType switch
    {
        "Todo" => "待辦",
        "FamilyEvent" => "家庭",
        "CoupleEvent" => "伴侶",
        "Reminder" => "提醒",
        "StudentEvent" => "個人",
        "ParentEvent" => "家長",
        "Budget" => "預算",
        "Exam" => "考試",
        "Payment" => "繳費",
        "Health" => "健康",
        "Club" => "社團",
        "Anniversary" => "紀念日",
        "PeriodPrediction" => "生理期",
        _ => TypeText(eventType)
    };

    private Control BuildDayAgenda(DataTable events)
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(14),
            BackColor = CalendarMonthCanvasColor(_cursor.Month)
        };
        // 右側上方資訊卡需要足夠高度，避免農曆 / 節日文字被裁切。
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 190));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 104));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        root.Controls.Add(BuildSelectedDateCard(), 0, 0);
        root.Controls.Add(BuildQuickActionCard(), 0, 1);
        root.Controls.Add(BuildSidebarTabs(events), 0, 2);
        return root;
    }

    private Control BuildSelectedDateCard()
    {
        var card = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(14, 12, 14, 12),
            Margin = new Padding(0, 0, 0, 10),
            BackColor = CalendarMonthSoftColor(_selectedDay.Month),
            BorderStyle = BorderStyle.FixedSingle
        };

        card.Controls.Add(new Label
        {
            Text = "選取日期",
            Width = 420,
            Height = 24,
            Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold),
            ForeColor = Color.FromArgb(71, 85, 105),
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft
        });

        card.Controls.Add(new Label
        {
            Text = _selectedDay.ToString("yyyy-MM-dd  dddd"),
            Width = 420,
            Height = 40,
            Font = new Font("Microsoft JhengHei UI", 17, FontStyle.Bold),
            ForeColor = CalendarMonthAccentColor(_selectedDay.Month),
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Margin = new Padding(0, 0, 0, 4)
        });

        card.Controls.Add(new Label
        {
            Text = $"農曆：{GetLunarFullText(_selectedDay)}",
            Width = 420,
            Height = 38,
            Font = new Font("Microsoft JhengHei UI", 10.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(124, 45, 18),
            BackColor = Color.White,
            Padding = new Padding(10, 8, 10, 0),
            AutoEllipsis = true,
            Margin = new Padding(0, 0, 0, 6)
        });

        var holidays = GetHolidayInfos(_selectedDay);
        var holidayText = string.Join("、", holidays.Select(x => $"{HolidayEmojiForTitle(x.ShortTitle, x.Type)} {StripCalendarEmoji(x.Title)}").Distinct());
        if (string.IsNullOrWhiteSpace(holidayText)) holidayText = "今天沒有系統預設重要節日";
        card.Controls.Add(new Label
        {
            Text = holidayText,
            Width = 420,
            Height = 46,
            Font = new Font("Microsoft JhengHei UI", 10.2f, FontStyle.Bold),
            ForeColor = holidays.Count > 0 ? Color.FromArgb(113, 63, 18) : Color.FromArgb(100, 116, 139),
            BackColor = holidays.Count > 0 ? Color.White : CalendarMonthCanvasColor(_selectedDay.Month),
            Padding = new Padding(10, 8, 10, 0),
            AutoEllipsis = true
        });

        return card;
    }

    private Control BuildQuickActionCard()
    {
        var card = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            Padding = new Padding(0, 4, 0, 8),
            BackColor = CalendarMonthCanvasColor(_cursor.Month),
            Margin = new Padding(0, 0, 0, 8)
        };
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        card.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        card.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        var add = Ui.Button("＋ 新增事件");
        var birthday = Ui.SecondaryButton("🎂 新增生日");
        var period = Ui.SecondaryButton("🌙 生理期預測");
        var today = Ui.SecondaryButton("回到今天");

        foreach (var b in new[] { add, birthday, period, today })
        {
            b.Dock = DockStyle.Fill;
            b.Margin = new Padding(4);
            b.Height = 40;
            b.Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold);
        }

        add.Click += (_, _) => AddEventOnSelectedDay();
        birthday.Click += (_, _) => AddBirthdayOnSelectedDay();
        period.Click += (_, _) => AddPeriodOnSelectedDay();
        today.Click += (_, _) =>
        {
            _cursor = DateTime.Today;
            _selectedDay = DateTime.Today;
            Render();
        };

        card.Controls.Add(add, 0, 0);
        card.Controls.Add(birthday, 1, 0);
        card.Controls.Add(period, 0, 1);
        card.Controls.Add(today, 1, 1);
        return card;
    }

    private Control BuildSidebarTabs(DataTable events)
    {
        var tabs = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold),
            Padding = new Point(16, 8)
        };

        tabs.TabPages.Add(BuildTodayTab(events));
        tabs.TabPages.Add(BuildMonthTab(events));
        tabs.TabPages.Add(BuildLegendTab());
        return tabs;
    }

    private TabPage BuildTodayTab(DataTable events)
    {
        var page = new TabPage("當日") { BackColor = Color.White, Padding = new Padding(0) };
        var list = MakeSidebarScrollPanel();

        list.Controls.Add(MakeSectionTitle("當日行程", "只放摘要，完整內容請點詳情；卡片保留較大行距避免擁擠。"));

        var rows = events.AsEnumerable()
            .Where(x => RowText(x, 1) == _selectedDay.ToString("yyyy-MM-dd"))
            .OrderBy(x => RowText(x, 2))
            .ToList();

        if (rows.Count == 0)
        {
            list.Controls.Add(MakeEmptyState("這一天沒有事件。\n可以用上方快速操作新增讀書、家庭、繳費、生日或生活提醒。"));
        }
        else
        {
            foreach (var row in rows)
            {
                list.Controls.Add(BuildAgendaEventCard(row));
            }
        }

        page.Controls.Add(list);
        return page;
    }

    private TabPage BuildMonthTab(DataTable events)
    {
        var page = new TabPage("本月") { BackColor = Color.White };
        var list = MakeSidebarScrollPanel();

        list.Controls.Add(BuildMonthOverview(events));
        list.Controls.Add(BuildSummarySection(
            $"{_cursor.Month} 月生日提醒",
            "🎂",
            events.AsEnumerable()
                .Where(x => RowText(x, 5) == "Birthday" && TryRowDate(x, out var d) && d.Year == _cursor.Year && d.Month == _cursor.Month)
                .OrderBy(x => RowText(x, 1))
                .ThenBy(x => RowText(x, 2))
                .Take(8)
                .Select(x => MakeSummaryRow($"{RowText(x, 1).Substring(5)}  {CleanDisplayTitle(x)}", EventColor("Birthday"), EventForeColor("Birthday")))
                .ToList(),
            "本月沒有生日提醒。"));

        list.Controls.Add(BuildSummarySection(
            $"{_cursor.Month} 月重要節日",
            "🎌",
            events.AsEnumerable()
                .Where(x => (RowText(x, 5) == "Holiday" || RowText(x, 5) == "LunarHoliday") && TryRowDate(x, out var d) && d.Year == _cursor.Year && d.Month == _cursor.Month)
                .OrderBy(x => RowText(x, 1))
                .ThenBy(x => RowText(x, 5))
                .Take(10)
                .Select(x => MakeSummaryRow($"{RowText(x, 1).Substring(5)}  {RowText(x, 4)}", EventColor(RowText(x, 5)), EventForeColor(RowText(x, 5))))
                .ToList(),
            "本月沒有預設重要節日。"));

        list.Controls.Add(BuildSummarySection(
            $"{_cursor.Month} 月生活提醒",
            "🌙",
            events.AsEnumerable()
                .Where(x => RowText(x, 5) == "PeriodPrediction" && TryRowDate(x, out var d) && d.Year == _cursor.Year && d.Month == _cursor.Month)
                .OrderBy(x => RowText(x, 1))
                .Take(8)
                .Select(x => MakeSummaryRow($"{RowText(x, 1).Substring(5)}  {CleanDisplayTitle(x)}", EventColor("PeriodPrediction"), EventForeColor("PeriodPrediction")))
                .ToList(),
            "本月沒有生理期預測。"));

        page.Controls.Add(list);
        return page;
    }

    private TabPage BuildLegendTab()
    {
        var page = new TabPage("圖例") { BackColor = Color.White };
        var list = MakeSidebarScrollPanel();
        list.Controls.Add(MakeSectionTitle("事件顏色圖例", "顏色只用來幫助辨識，不會影響資料內容。"));
        list.Controls.Add(MakeLegendRow("待辦 Todo", EventColor("Todo")));
        list.Controls.Add(MakeLegendRow("個人事件", EventColor("StudentEvent")));
        list.Controls.Add(MakeLegendRow("家庭事件", EventColor("FamilyEvent")));
        list.Controls.Add(MakeLegendRow("提醒", EventColor("Reminder")));
        list.Controls.Add(MakeLegendRow("考試 / 測驗", EventColor("Exam")));
        list.Controls.Add(MakeLegendRow("繳費 / 帳單", EventColor("Payment")));
        list.Controls.Add(MakeLegendRow("健康提醒", EventColor("Health")));
        list.Controls.Add(MakeLegendRow("🎂 重要生日", EventColor("Birthday")));
        list.Controls.Add(MakeLegendRow("🌙 生理期預測", EventColor("PeriodPrediction")));
        list.Controls.Add(MakeLegendRow("🎌 國定 / 重要節日", EventColor("Holiday")));
        list.Controls.Add(MakeLegendRow("🧧 農曆節日", EventColor("LunarHoliday")));
        page.Controls.Add(list);
        return page;
    }

    private FlowLayoutPanel MakeSidebarScrollPanel()
    {
        return new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(12, 12, 8, 12),
            BackColor = Color.White
        };
    }

    private Control MakeSectionTitle(string title, string subtitle)
    {
        var box = new FlowLayoutPanel
        {
            Width = 420,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Color.White,
            Margin = new Padding(0, 0, 0, 14)
        };
        box.Controls.Add(new Label
        {
            Text = title,
            Width = 400,
            Height = 34,
            Font = new Font("Microsoft JhengHei UI", 13.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42),
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft
        });
        box.Controls.Add(new Label
        {
            Text = subtitle,
            Width = 400,
            Height = 34,
            Font = new Font("Microsoft JhengHei UI", 9.5f),
            ForeColor = Color.FromArgb(100, 116, 139),
            BackColor = Color.Transparent,
            Padding = new Padding(0, 3, 0, 0)
        });
        return box;
    }

    private Control BuildAgendaEventCard(DataRow row)
    {
        var type = RowText(row, 5);
        var canDelete = CanDeleteEventRow(row);
        var isPeriod = type == "PeriodPrediction";
        var isHoliday = type == "Holiday" || type == "LunarHoliday";

        // 這裡改成 AutoSize 卡片：不再用固定高度切內容。
        // 右側只顯示摘要，完整資料放到「詳情」視窗，避免文字被裁掉。
        var card = new FlowLayoutPanel
        {
            Width = 420,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = EventColor(type),
            ForeColor = EventForeColor(type),
            BorderStyle = BorderStyle.FixedSingle,
            Padding = new Padding(16, 14, 16, 14),
            Margin = new Padding(0, 0, 0, 18),
            Cursor = Cursors.Hand
        };
        card.Click += (_, _) => ShowEventDetail(row);

        var textWidth = 382;
        var headerText = isPeriod
            ? "🌙 生活提醒"
            : $"{EventDetailIcon(type)}  {TypeText(type)}";

        AddCardLabel(card, headerText, textWidth, 10.5f, true, EventForeColor(type), 2, () => ShowEventDetail(row));
        AddCardLabel(card, CleanDisplayTitle(row), textWidth, 13.2f, true, EventForeColor(type), 6, () => ShowEventDetail(row));

        var summary = BuildCompactCardLine(row);
        if (isHoliday) summary = $"{RowText(row, 1)}・系統預設重要日，點詳情查看說明。";
        AddCardLabel(card, summary, textWidth, 10.2f, true, Color.FromArgb(51, 65, 85), 12, () => ShowEventDetail(row));

        var actions = new FlowLayoutPanel
        {
            Width = textWidth,
            Height = 34,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0, 2, 0, 0),
            Padding = new Padding(0)
        };

        var detail = MakeSmallActionButton("詳情", Color.White, Color.FromArgb(30, 41, 59));
        detail.Click += (_, _) => ShowEventDetail(row);
        actions.Controls.Add(detail);

        if (canDelete)
        {
            var removeText = type == "Birthday" ? "移除系列" : "移除";
            var remove = MakeSmallActionButton(removeText, Color.FromArgb(254, 226, 226), Color.FromArgb(153, 27, 27));
            remove.Width = type == "Birthday" ? 88 : 62;
            remove.Click += (_, _) => DeleteEventFromRow(row);
            actions.Controls.Add(remove);
        }

        if (isPeriod)
        {
            var correct = MakeSmallActionButton("勘誤", Color.FromArgb(252, 231, 243), Color.FromArgb(131, 24, 67));
            correct.Click += (_, _) => CorrectPeriodFromRow(row);
            actions.Controls.Add(correct);
        }

        card.Controls.Add(actions);
        return card;
    }

    private static void AddCardLabel(FlowLayoutPanel card, string text, int width, float fontSize, bool bold, Color foreColor, int bottomMargin, Action? click = null)
    {
        var label = new Label
        {
            Text = string.IsNullOrWhiteSpace(text) ? "無內容" : text,
            AutoSize = true,
            MaximumSize = new Size(width, 0),
            MinimumSize = new Size(width, 0),
            Font = new Font("Microsoft JhengHei UI", fontSize, bold ? FontStyle.Bold : FontStyle.Regular),
            ForeColor = foreColor,
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.TopLeft,
            Padding = new Padding(0, 2, 0, 2),
            Margin = new Padding(0, 0, 0, bottomMargin),
            Cursor = Cursors.Hand
        };
        label.Click += (_, _) => click?.Invoke();
        card.Controls.Add(label);
    }

    private string BuildCompactCardLine(DataRow row)
    {
        var type = RowText(row, 5);
        if (type == "PeriodPrediction") return "可依實際狀況勘誤，僅作生活提醒。";
        if (type == "Holiday" || type == "LunarHoliday") return $"{RowText(row, 1)}・系統重要日";
        if (type == "Birthday")
        {
            var relation = DescriptionValue(RowText(row, 7), "Relation", "關係");
            var birthday = ReadBirthdayInfo(row);
            var parts = new List<string> { FormatEventTime(row) };
            if (!string.IsNullOrWhiteSpace(relation)) parts.Add($"關係：{relation}");
            if (birthday.KnownBirthYear && birthday.Date != default && TryRowDate(row, out var eventDate))
            {
                var age = eventDate.Year - birthday.Date.Year;
                if (age >= 0 && age <= 120) parts.Add($"{age} 歲生日");
            }
            return string.Join("・", parts.Where(x => !string.IsNullOrWhiteSpace(x)));
        }

        var memo = CleanDescriptionForDisplay(RowText(row, 7));
        return string.IsNullOrWhiteSpace(memo) ? FormatEventTime(row) : $"{FormatEventTime(row)}・{memo}";
    }

    private Button MakeSmallActionButton(string text, Color backColor, Color foreColor)
    {
        var b = new Button
        {
            Text = text,
            Width = text.Length >= 4 ? 84 : 62,
            Height = 28,
            BackColor = backColor,
            ForeColor = foreColor,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Microsoft JhengHei UI", 9, FontStyle.Bold),
            Margin = new Padding(6, 0, 0, 0),
            UseVisualStyleBackColor = false,
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        return b;
    }

    private string BuildCardMeta(DataRow row)
    {
        var type = RowText(row, 5);
        if (type == "Holiday" || type == "LunarHoliday") return RowText(row, 1);
        if (type == "PeriodPrediction") return "生活提醒・可依實際狀況勘誤";
        if (type == "Birthday") return FormatEventTime(row);
        return FormatEventTime(row);
    }

    private string BuildCardMemo(DataRow row)
    {
        var type = RowText(row, 5);
        if (type == "Birthday")
        {
            var relation = DescriptionValue(RowText(row, 7), "Relation", "關係");
            var birthday = ReadBirthdayInfo(row);
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(relation)) parts.Add($"關係：{relation}");
            if (birthday.KnownBirthYear && birthday.Date != default && TryRowDate(row, out var eventDate))
            {
                var age = eventDate.Year - birthday.Date.Year;
                if (age >= 0 && age <= 120) parts.Add($"{age} 歲生日");
            }
            return parts.Count == 0 ? "生日提醒・記得準備祝福" : string.Join("・", parts);
        }
        if (type == "PeriodPrediction") return "僅供生活提醒，不作醫療判斷；日期不準時請按勘誤。";
        if (type == "Holiday" || type == "LunarHoliday") return "系統預設重要日；點詳情可查看說明。";

        var memo = CleanDescriptionForDisplay(RowText(row, 7));
        if (string.IsNullOrWhiteSpace(memo)) return "點詳情查看完整內容。";
        return memo;
    }

    private Control BuildMonthOverview(DataTable events)
    {
        var monthRows = events.AsEnumerable()
            .Where(x => TryRowDate(x, out var d) && d.Year == _cursor.Year && d.Month == _cursor.Month)
            .ToList();
        var normalCount = monthRows.Count(x => RowText(x, 5) != "Holiday" && RowText(x, 5) != "LunarHoliday");
        var birthdayCount = monthRows.Count(x => RowText(x, 5) == "Birthday");
        var holidayCount = monthRows.Count(x => RowText(x, 5) == "Holiday" || RowText(x, 5) == "LunarHoliday");
        var periodCount = monthRows.Count(x => RowText(x, 5) == "PeriodPrediction");

        var section = new FlowLayoutPanel
        {
            Width = 420,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Padding = new Padding(12),
            Margin = new Padding(0, 0, 0, 14)
        };
        section.Controls.Add(new Label
        {
            Text = $"{_cursor:yyyy 年 M 月} 摘要",
            Width = 390,
            Height = 30,
            Font = new Font("Microsoft JhengHei UI", 12, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42),
            BackColor = Color.Transparent
        });
        section.Controls.Add(MakeSummaryRow($"個人 / 家庭事件：{normalCount} 件", Color.FromArgb(232, 240, 254), Color.FromArgb(30, 64, 175)));
        section.Controls.Add(MakeSummaryRow($"重要生日：{birthdayCount} 件", EventColor("Birthday"), EventForeColor("Birthday")));
        section.Controls.Add(MakeSummaryRow($"重要節日：{holidayCount} 件", EventColor("Holiday"), EventForeColor("Holiday")));
        section.Controls.Add(MakeSummaryRow($"生活提醒：{periodCount} 天", EventColor("PeriodPrediction"), EventForeColor("PeriodPrediction")));
        return section;
    }

    private Control BuildSummarySection(string title, string icon, List<Control> rows, string emptyText)
    {
        var section = new FlowLayoutPanel
        {
            Width = 420,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Padding = new Padding(12),
            Margin = new Padding(0, 0, 0, 14)
        };
        section.Controls.Add(new Label
        {
            Text = $"{icon}  {title}",
            Width = 390,
            Height = 32,
            Font = new Font("Microsoft JhengHei UI", 12, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42),
            BackColor = Color.Transparent
        });
        if (rows.Count == 0)
        {
            section.Controls.Add(MakeEmptyState(emptyText, 390, 60));
        }
        else
        {
            foreach (var row in rows) section.Controls.Add(row);
        }
        return section;
    }

    private Control MakeSummaryRow(string text, Color backColor, Color foreColor)
    {
        return new Label
        {
            Text = text,
            Width = 390,
            Height = 36,
            Padding = new Padding(10, 7, 10, 0),
            BackColor = backColor,
            ForeColor = foreColor,
            AutoEllipsis = true,
            Font = new Font("Microsoft JhengHei UI", 9.5f, FontStyle.Bold),
            Margin = new Padding(0, 0, 0, 8)
        };
    }

    private Control MakeEmptyState(string text, int width = 400, int height = 82)
    {
        return new Label
        {
            Text = text,
            Width = width,
            Height = height,
            ForeColor = Color.FromArgb(100, 116, 139),
            BackColor = Color.FromArgb(248, 250, 252),
            Font = new Font("Microsoft JhengHei UI", 10),
            Padding = new Padding(12, 10, 12, 8),
            Margin = new Padding(0, 0, 0, 10)
        };
    }

    private static Control MakeLegendRow(string text, Color color)
    {
        var row = new FlowLayoutPanel
        {
            Width = 400,
            Height = 34,
            WrapContents = false,
            BackColor = Color.White,
            Margin = new Padding(0, 0, 0, 8)
        };
        row.Controls.Add(new Label
        {
            Width = 22,
            Height = 22,
            BackColor = color,
            Margin = new Padding(0, 6, 12, 0)
        });
        row.Controls.Add(new Label
        {
            Text = text,
            Width = 340,
            Height = 34,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(51, 65, 85),
            BackColor = Color.White,
            Font = new Font("Microsoft JhengHei UI", 10)
        });
        return row;
    }

    private static bool TryRowDate(DataRow row, out DateTime date)
    {
        return DateTime.TryParse(RowText(row, 1), out date);
    }

    private void SelectDay(DateTime day)
    {
        _selectedDay = day.Date;
        if (_view.Text != "週")
        {
            _cursor = new DateTime(day.Year, day.Month, 1);
        }
        else
        {
            _cursor = day.Date;
        }
        Render();
    }

    private void ShowEventDetail(DataRow row)
    {
        using var dialog = BuildCleanEventDetailDialog(row);
        if (dialog.ShowDialog(this) == DialogResult.Yes)
        {
            DeleteEventFromRow(row);
        }
    }

    private Form BuildCleanEventDetailDialog(DataRow row)
    {
        var type = RowText(row, 5);
        var canDelete = CanDeleteEventRow(row);
        var title = CleanDisplayTitle(row);
        var deleteText = type switch
        {
            "Birthday" => "移除生日系列",
            "PeriodPrediction" => "移除預測規則",
            _ => "移除事件"
        };

        var dialog = new Form
        {
            Text = "事件詳情",
            StartPosition = FormStartPosition.CenterParent,
            Size = new Size(560, 520),
            MinimumSize = new Size(520, 420),
            Font = new Font("Microsoft JhengHei UI", 10),
            BackColor = Color.White,
            MinimizeBox = false,
            MaximizeBox = false,
            ShowIcon = false
        };

        var footer = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 70,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(16, 14, 16, 14),
            BackColor = Color.FromArgb(248, 250, 252),
            WrapContents = false
        };

        var close = new Button
        {
            Text = "關閉",
            Width = 112,
            Height = 36,
            DialogResult = DialogResult.Cancel,
            BackColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        close.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        footer.Controls.Add(close);

        if (canDelete)
        {
            var remove = new Button
            {
                Text = deleteText,
                Width = type == "PeriodPrediction" || type == "Birthday" ? 150 : 112,
                Height = 36,
                DialogResult = DialogResult.Yes,
                BackColor = Color.FromArgb(254, 226, 226),
                ForeColor = Color.FromArgb(153, 27, 27),
                FlatStyle = FlatStyle.Flat
            };
            remove.FlatAppearance.BorderColor = Color.FromArgb(248, 113, 113);
            footer.Controls.Add(remove);
        }

        var scroll = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(24, 22, 24, 18),
            BackColor = Color.White
        };

        var content = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Color.White
        };
        scroll.Controls.Add(content);

        var header = new Label
        {
            Text = $"{EventDetailIcon(type)}  {title}",
            Width = 480,
            Height = 42,
            Font = new Font("Microsoft JhengHei UI", 15, FontStyle.Bold),
            ForeColor = EventForeColor(type),
            BackColor = Color.Transparent,
            AutoEllipsis = true
        };
        content.Controls.Add(header);

        var subtitle = new Label
        {
            Text = EventDetailSubtitle(row),
            Width = 480,
            Height = 34,
            Font = new Font("Microsoft JhengHei UI", 10),
            ForeColor = Color.FromArgb(71, 85, 105),
            BackColor = Color.Transparent,
            Margin = new Padding(0, 0, 0, 10),
            AutoEllipsis = true
        };
        content.Controls.Add(subtitle);

        foreach (var item in BuildCleanEventDetailRows(row))
        {
            content.Controls.Add(MakeDetailRow(item.Name, item.Value));
        }

        var hint = EventDetailHint(row);
        if (!string.IsNullOrWhiteSpace(hint))
        {
            content.Controls.Add(new Label
            {
                Text = hint,
                Width = 480,
                Height = 54,
                Font = new Font("Microsoft JhengHei UI", 9.5f),
                ForeColor = Color.FromArgb(71, 85, 105),
                BackColor = Color.FromArgb(241, 245, 249),
                Padding = new Padding(10, 8, 10, 6),
                Margin = new Padding(0, 8, 0, 0)
            });
        }

        dialog.Controls.Add(scroll);
        dialog.Controls.Add(footer);
        dialog.CancelButton = close;
        return dialog;
    }

    private static Control MakeDetailRow(string name, string value)
    {
        var box = new TableLayoutPanel
        {
            Width = 480,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.White,
            Margin = new Padding(0, 0, 0, 8)
        };
        box.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
        box.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var title = new Label
        {
            Text = name,
            Width = 86,
            Height = 28,
            Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold),
            ForeColor = Color.FromArgb(51, 65, 85),
            TextAlign = ContentAlignment.TopRight,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 4, 8, 0)
        };

        var valueLabel = new Label
        {
            Text = string.IsNullOrWhiteSpace(value) ? "無" : value,
            Width = 372,
            AutoSize = true,
            MinimumSize = new Size(372, 30),
            MaximumSize = new Size(372, 0),
            Font = new Font("Microsoft JhengHei UI", 10),
            ForeColor = Color.FromArgb(15, 23, 42),
            BackColor = Color.FromArgb(248, 250, 252),
            Padding = new Padding(10, 6, 10, 6),
            BorderStyle = BorderStyle.FixedSingle
        };

        box.Controls.Add(title, 0, 0);
        box.Controls.Add(valueLabel, 1, 0);
        return box;
    }

    private List<(string Name, string Value)> BuildCleanEventDetailRows(DataRow row)
    {
        var type = RowText(row, 5);
        var description = RowText(row, 7);
        var rows = new List<(string Name, string Value)>
        {
            ("日期", RowText(row, 1)),
            ("時間", FormatEventTime(row)),
            ("類型", TypeText(type))
        };

        if (type != "Holiday" && type != "LunarHoliday")
        {
            rows.Add(("範圍", ScopeText(RowText(row, 6))));
        }

        if (type == "Birthday")
        {
            DateTime.TryParse(RowText(row, 1), out var eventDate);
            var birthday = ReadBirthdayInfo(row);
            var relation = DescriptionValue(description, "Relation", "關係");
            var userNote = CleanDescriptionForDisplay(description, "關係", "Relation", "出生日期", "原生日", "提醒規則");

            if (!string.IsNullOrWhiteSpace(relation)) rows.Add(("關係", relation));
            if (birthday.Date != default) rows.Add(("出生日期", birthday.Date.ToString("yyyy-MM-dd")));
            if (birthday.KnownBirthYear && birthday.Date != default && eventDate != default)
            {
                var age = eventDate.Year - birthday.Date.Year;
                if (age >= 0 && age <= 120) rows.Add(("今年年齡", $"{age} 歲生日"));
            }
            rows.Add(("提醒規則", birthday.KnownBirthYear
                ? "出生當年開始，每年同月同日提醒，最多提醒到 120 歲。"
                : "每年同月同日提醒，不計算年齡。"));
            rows.Add(("備註", userNote));
            return rows;
        }

        if (type == "PeriodPrediction")
        {
            var periodInfo = ReadPeriodInfo(row);
            rows.Add(("推估依據", $"最後一次開始日：{periodInfo.LastStart:yyyy-MM-dd}\n平均週期：{periodInfo.CycleLength} 天\n經期天數：{periodInfo.PeriodDays} 天"));
            rows.Add(("提醒", "這只是生活提醒與週期推估，不等於醫療診斷，也不能作為避孕依據。若不準，可在右側按「勘誤」更新規則。"));
            rows.Add(("備註", CleanDescriptionForDisplay(description)));
            return rows;
        }

        if (type == "Holiday" || type == "LunarHoliday")
        {
            rows.Add(("說明", CleanDescriptionForDisplay(description)));
            return rows;
        }

        rows.Add(("備註", CleanDescriptionForDisplay(description)));
        return rows;
    }

    private static string FormatEventTime(DataRow row)
    {
        var start = RowText(row, 2);
        var end = RowText(row, 3);
        if (string.IsNullOrWhiteSpace(start) && string.IsNullOrWhiteSpace(end)) return "全天";
        if (string.IsNullOrWhiteSpace(end)) return start;
        return $"{start} - {end}";
    }

    private static string CleanDisplayTitle(DataRow row)
    {
        var title = StripCalendarEmoji(RemoveAgeSuffix(RowText(row, 4))).Trim();
        return string.IsNullOrWhiteSpace(title) ? "未命名事件" : title;
    }

    private static string EventDetailIcon(string type) => type switch
    {
        "Birthday" => "🎂",
        "PeriodPrediction" => "🌙",
        "Holiday" => "🎌",
        "LunarHoliday" => "🧧",
        "Todo" => "✅",
        "Exam" => "📝",
        "Payment" => "💳",
        "Health" => "💊",
        "Club" => "🎒",
        "Anniversary" => "💐",
        _ => "📌"
    };

    private static string EventDetailSubtitle(DataRow row)
    {
        var type = RowText(row, 5);
        if (type == "Birthday") return "重要人物生日提醒";
        if (type == "PeriodPrediction") return "生理期預測提醒，可依實際狀況勘誤修正";
        if (type == "Holiday" || type == "LunarHoliday") return "系統預設重要日，不會寫入個人資料";
        return "行事曆事件";
    }

    private static string EventDetailHint(DataRow row)
    {
        var type = RowText(row, 5);
        if (type == "Birthday") return "按「移除生日系列」會刪除這個人的生日提醒規則，之後每一年都不會再自動提醒。";
        if (type == "PeriodPrediction") return "按「移除預測規則」會刪除整個生理期預測規則；若只是日期不準，建議使用右側的「勘誤」。";
        if (type == "Todo") return "這筆資料來自待辦事項，請到「待辦事項」頁面修改或刪除。";
        if (type == "Holiday" || type == "LunarHoliday") return "這是系統產生的重要節日，只能查看，不能移除。";
        return "";
    }

    private static string ScopeText(string scope) => scope switch
    {
        "Personal" => "個人",
        "Family" => "家庭",
        "Public" => "公開",
        _ => string.IsNullOrWhiteSpace(scope) ? "未設定" : scope
    };

    private static string DescriptionValue(string description, params string[] keys)
    {
        foreach (var rawLine in description.Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.Length == 0) continue;

            foreach (var key in keys)
            {
                if (line.StartsWith(key + "=", StringComparison.OrdinalIgnoreCase))
                {
                    return line[(key.Length + 1)..].Trim();
                }
                if (line.StartsWith(key + "：", StringComparison.OrdinalIgnoreCase))
                {
                    return line[(key.Length + 1)..].Trim();
                }
                if (line.StartsWith(key + ":", StringComparison.OrdinalIgnoreCase))
                {
                    return line[(key.Length + 1)..].Trim();
                }
            }
        }
        return "";
    }

    private static string CleanDescriptionForDisplay(string description, params string[] extraHiddenPrefixes)
    {
        if (string.IsNullOrWhiteSpace(description)) return "無";

        var lines = new List<string>();
        foreach (var rawLine in description.Replace("\r", "").Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.Length == 0) continue;
            if (IsInternalDescriptionLine(line)) continue;
            if (extraHiddenPrefixes.Any(prefix =>
                    line.StartsWith(prefix + "=", StringComparison.OrdinalIgnoreCase) ||
                    line.StartsWith(prefix + "：", StringComparison.OrdinalIgnoreCase) ||
                    line.StartsWith(prefix + ":", StringComparison.OrdinalIgnoreCase))) continue;

            if (line.StartsWith("備註：", StringComparison.OrdinalIgnoreCase))
            {
                line = line[3..].Trim();
                if (line.Length == 0) continue;
            }
            else if (line.StartsWith("Note=", StringComparison.OrdinalIgnoreCase))
            {
                line = line[5..].Trim();
                if (line.Length == 0) continue;
            }

            lines.Add(line);
        }

        return lines.Count == 0 ? "無" : string.Join("\n", lines.Distinct());
    }

    private static bool IsInternalDescriptionLine(string line)
    {
        var internalPrefixes = new[]
        {
            "BirthYearKnown=", "BirthDate=", "CycleFeature=", "LastPeriod=", "CycleLength=", "PeriodDays=",
            "LastCorrection=", "CorrectionPredictedDate=", "CorrectionActualDate=", "CorrectionOffsetDays=",
            "PreviousLastPeriod=", "PreviousCycleLength=", "CorrectionReason="
        };

        return internalPrefixes.Any(prefix => line.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
    }

    private void CorrectPeriodFromRow(DataRow row)
    {
        if (!QueryService.CanEdit(_session))
        {
            MessageBox.Show(QueryService.ReadOnlyMessage, "目前不可編輯", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var id = GetOriginalEventId(row);
        if (id <= 0)
        {
            MessageBox.Show("找不到原始生理期預測規則，無法勘誤。", "無法勘誤", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var data = DatabaseHelper.ExecuteQuery(
            "SELECT StartDateTime, Description FROM CalendarEvents WHERE EventId=@id",
            DatabaseHelper.P("@id", id));
        if (data.Rows.Count == 0)
        {
            MessageBox.Show("這筆生理期預測規則已不存在。", "無法勘誤", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            Render();
            return;
        }

        DateTime.TryParse(data.Rows[0]["StartDateTime"]?.ToString(), out var fallbackStart);
        var description = data.Rows[0]["Description"]?.ToString() ?? "";
        var current = ReadPeriodInfoFromValues(fallbackStart == default ? DateTime.Today : fallbackStart, description);
        var predictedDate = DateTime.TryParse(RowText(row, 1), out var parsedPredicted) ? parsedPredicted.Date : _selectedDay.Date;

        using var f = new PeriodCorrectionForm(predictedDate, current.LastStart, current.CycleLength, current.PeriodDays);
        if (f.ShowDialog(this) != DialogResult.OK) return;

        var correctionOffset = (f.ActualStart.Date - predictedDate.Date).Days;
        var newDescription =
            "CycleFeature=PeriodPrediction\n" +
            $"LastPeriod={f.ActualStart:yyyy-MM-dd}\n" +
            $"CycleLength={f.NewCycleLength}\n" +
            $"PeriodDays={f.ActualPeriodDays}\n" +
            "提醒規則：依最近一次勘誤後的實際開始日、修正後平均週期與經期天數推估，只作生活提醒，不等於醫療判斷。\n" +
            $"LastCorrection={DateTime.Now:yyyy-MM-dd HH:mm:ss}\n" +
            $"CorrectionPredictedDate={predictedDate:yyyy-MM-dd}\n" +
            $"CorrectionActualDate={f.ActualStart:yyyy-MM-dd}\n" +
            $"CorrectionOffsetDays={correctionOffset}\n" +
            $"PreviousLastPeriod={current.LastStart:yyyy-MM-dd}\n" +
            $"PreviousCycleLength={current.CycleLength}\n" +
            $"CorrectionReason={f.CorrectionNote}";

        var newStart = f.ActualStart.Date.AddHours(8);
        DatabaseHelper.ExecuteNonQuery(
            "UPDATE CalendarEvents SET StartDateTime=@st, EndDateTime=@en, Description=@d WHERE EventId=@id",
            DatabaseHelper.P(
                "@st", newStart.ToString("yyyy-MM-dd HH:mm:ss"),
                "@en", newStart.AddHours(1).ToString("yyyy-MM-dd HH:mm:ss"),
                "@d", newDescription,
                "@id", id));

        _cursor = new DateTime(f.ActualStart.Year, f.ActualStart.Month, 1);
        _selectedDay = f.ActualStart.Date;
        MessageBox.Show(
            $"已完成勘誤。\n\n原本預測：{predictedDate:yyyy-MM-dd}\n實際開始：{f.ActualStart:yyyy-MM-dd}\n誤差：{FormatOffsetDays(correctionOffset)}\n新的平均週期：{f.NewCycleLength} 天\n經期天數：{f.ActualPeriodDays} 天",
            "生理期預測已更新",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
        Render();
    }

    private static string FormatOffsetDays(int days)
    {
        if (days == 0) return "準時";
        return days > 0 ? $"晚 {days} 天" : $"早 {Math.Abs(days)} 天";
    }

    private bool CanDeleteEventRow(DataRow row)
    {
        var type = RowText(row, 5);
        return type != "Todo" && type != "Holiday" && type != "LunarHoliday" && GetOriginalEventId(row) > 0;
    }

    private int GetOriginalEventId(DataRow row)
    {
        if (row.Table.Columns.Contains(OriginalEventIdColumn) && int.TryParse(row[OriginalEventIdColumn]?.ToString(), out var originalId))
        {
            return originalId;
        }

        return int.TryParse(RowText(row, 0), out var id) ? id : 0;
    }

    private void DeleteEventFromRow(DataRow row)
    {
        if (!QueryService.CanEdit(_session))
        {
            MessageBox.Show(QueryService.ReadOnlyMessage, "目前不可編輯", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var id = GetOriginalEventId(row);
        if (id <= 0) return;

        var type = RowText(row, 5);
        var title = CleanDisplayTitle(row);
        var message = type switch
        {
            "Birthday" => $"要移除「{title}」的生日提醒嗎？\n\n這會刪除這個人的生日規則，之後每一年都不會再自動提醒。\n其他行事曆事件不會受到影響。",
            "PeriodPrediction" => $"要移除「{title}」的生理期預測規則嗎？\n\n這會刪除整個推估規則，不只是目前選到的這一天。\n如果只是預測日期不準，建議改用「勘誤」。",
            _ => $"要刪除「{title}」這筆事件嗎？\n\n刪除後無法在行事曆中復原。"
        };

        if (MessageBox.Show(message, "確認移除", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

        CalendarService.Delete(id);
        Render();
    }

    private static DateTime WeekStart(DateTime date)
    {
        return date.Date.AddDays(-(((int)date.DayOfWeek + 6) % 7));
    }

    private static string RowText(DataRow row, int index)
    {
        return row.ItemArray.Length > index ? row[index]?.ToString() ?? "" : "";
    }

    private DataTable ExpandBirthdayEvents(DataTable source)
    {
        var result = source.Clone();
        RemoveResultConstraints(result);
        EnsureOriginalEventIdColumn(result);

        var visibleYears = GetVisibleYears();
        var syntheticId = -1;

        foreach (DataRow row in source.Rows)
        {
            if (RowText(row, 5) != "Birthday")
            {
                AddCopiedRow(result, row, GetSourceEventId(row), GetOriginalEventId(row));
                continue;
            }

            var birthday = ReadBirthdayInfo(row);
            if (birthday.Date == default) continue;

            foreach (var year in visibleYears)
            {
                if (!ShouldShowBirthdayInYear(birthday, year)) continue;

                var displayDay = SafeBirthdayDate(year, birthday.Date.Month, birthday.Date.Day);
                var copy = AddCopiedRow(result, row, syntheticId--, GetSourceEventId(row));
                copy["日期"] = displayDay.ToString("yyyy-MM-dd");
                copy["標題"] = BuildBirthdayTitle(row, birthday, year);
            }
        }

        var view = result.DefaultView;
        view.Sort = "日期 ASC, 開始 ASC";
        return view.ToTable();
    }

    private static void RemoveResultConstraints(DataTable table)
    {
        table.PrimaryKey = Array.Empty<DataColumn>();
        while (table.Constraints.Count > 0) table.Constraints.RemoveAt(0);
        foreach (DataColumn column in table.Columns)
        {
            column.Unique = false;
        }
    }

    private static void EnsureOriginalEventIdColumn(DataTable table)
    {
        if (!table.Columns.Contains(OriginalEventIdColumn))
        {
            table.Columns.Add(OriginalEventIdColumn, typeof(int));
        }
    }

    private static DataRow AddCopiedRow(DataTable target, DataRow source, int displayId, int originalId)
    {
        var copy = target.NewRow();
        foreach (DataColumn column in source.Table.Columns)
        {
            copy[column.ColumnName] = source[column.ColumnName];
        }

        if (target.Columns.Contains("編號")) copy["編號"] = displayId;
        copy[OriginalEventIdColumn] = originalId;
        target.Rows.Add(copy);
        return copy;
    }

    private HashSet<int> GetVisibleYears()
    {
        var years = new HashSet<int> { _cursor.Year, _selectedDay.Year };

        if (_view.Text == "週")
        {
            var start = WeekStart(_cursor);
            for (var i = 0; i < 7; i++) years.Add(start.AddDays(i).Year);
        }
        else
        {
            var firstOfMonth = new DateTime(_cursor.Year, _cursor.Month, 1);
            var start = firstOfMonth.AddDays(-(((int)firstOfMonth.DayOfWeek + 6) % 7));
            for (var i = 0; i < 42; i++) years.Add(start.AddDays(i).Year);
        }

        years.Add(Math.Clamp(_cursor.Year - 1, 1, 9999));
        years.Add(Math.Clamp(_cursor.Year + 1, 1, 9999));
        return years.Where(y => y >= 1 && y <= 9999).ToHashSet();
    }

    private static int GetSourceEventId(DataRow row)
    {
        return int.TryParse(RowText(row, 0), out var id) ? id : 0;
    }

    private static bool ShouldShowBirthdayInYear(BirthdayInfo birthday, int year)
    {
        if (year < 1 || year > 9999) return false;
        if (!birthday.KnownBirthYear) return true;

        var age = year - birthday.Date.Year;
        return age >= 0 && age <= 120;
    }

    private static DateTime SafeBirthdayDate(int year, int month, int day)
    {
        return new DateTime(year, month, Math.Min(day, DateTime.DaysInMonth(year, month)));
    }

    private static string BuildBirthdayTitle(DataRow row, BirthdayInfo birthday, int year)
    {
        var title = RemoveAgeSuffix(RowText(row, 4));
        if (!title.StartsWith("🎂")) title = "🎂 " + title;
        if (!birthday.KnownBirthYear) return title;

        var age = year - birthday.Date.Year;
        return age >= 0 && age <= 120 ? $"{title}（{age}歲）" : title;
    }

    private static BirthdayInfo ReadBirthdayInfo(DataRow row)
    {
        DateTime.TryParse(RowText(row, 1), out var eventDate);
        var description = RowText(row, 7);
        var knownBirthYear = !description.Contains("BirthYearKnown=False", StringComparison.OrdinalIgnoreCase) && !description.Contains("出生年份：未設定");
        var birthdayDate = eventDate;

        foreach (var rawLine in description.Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.StartsWith("BirthDate=", StringComparison.OrdinalIgnoreCase))
            {
                if (DateTime.TryParse(line["BirthDate=".Length..], out var parsed)) birthdayDate = parsed.Date;
            }
            else if (line.StartsWith("出生日期：") || line.StartsWith("原生日："))
            {
                var value = line[(line.IndexOf('：') + 1)..].Trim();
                if (DateTime.TryParse(value, out var parsed)) birthdayDate = parsed.Date;
            }
        }

        if (birthdayDate == default && eventDate != default) birthdayDate = eventDate.Date;
        return new BirthdayInfo(birthdayDate, knownBirthYear);
    }

    private readonly record struct BirthdayInfo(DateTime Date, bool KnownBirthYear);

    private static string RemoveAgeSuffix(string title)
    {
        var normalized = title.Trim();
        while (true)
        {
            var index = normalized.LastIndexOf('（');
            if (index <= 0 || !normalized.EndsWith("歲）")) return normalized;
            normalized = normalized[..index].TrimEnd();
        }
    }

    private DataTable ExpandPeriodEvents(DataTable source)
    {
        var result = source.Clone();
        RemoveResultConstraints(result);
        EnsureOriginalEventIdColumn(result);

        var visibleDates = GetVisibleDates().Distinct().OrderBy(x => x.Date).ToList();
        var syntheticId = -500000;

        foreach (DataRow row in source.Rows)
        {
            if (RowText(row, 5) != "PeriodCycle")
            {
                AddCopiedRow(result, row, GetSourceEventId(row), GetOriginalEventId(row));
                continue;
            }

            var period = ReadPeriodInfo(row);
            if (period.LastStart == default || period.CycleLength <= 0 || period.PeriodDays <= 0) continue;

            foreach (var day in visibleDates)
            {
                if (day.Date < period.LastStart.Date) continue;
                var daysSinceStart = (day.Date - period.LastStart.Date).Days;
                var dayInCycle = daysSinceStart % period.CycleLength;
                if (dayInCycle < 0 || dayInCycle >= period.PeriodDays) continue;

                var copy = AddCopiedRow(result, row, syntheticId--, GetOriginalEventId(row));
                copy["日期"] = day.ToString("yyyy-MM-dd");
                copy["開始"] = dayInCycle == 0 ? "開始" : $"第{dayInCycle + 1}天";
                copy["結束"] = "";
                copy["標題"] = $"🌙 預測第{dayInCycle + 1}天";
                copy["類型"] = "PeriodPrediction";
                copy["備註"] = $"依最後一次開始日 {period.LastStart:yyyy-MM-dd}、平均週期 {period.CycleLength} 天、經期 {period.PeriodDays} 天推估。若預測不準，可在右側按『勘誤』輸入實際開始日重新推估。此功能只作生活提醒，不等於醫療判斷。";
            }
        }

        var view = result.DefaultView;
        view.Sort = "日期 ASC, 開始 ASC";
        return view.ToTable();
    }

    private static PeriodInfo ReadPeriodInfo(DataRow row)
    {
        DateTime.TryParse(RowText(row, 1), out var fallbackDate);
        return ReadPeriodInfoFromValues(fallbackDate == default ? DateTime.Today : fallbackDate.Date, RowText(row, 7));
    }

    private static PeriodInfo ReadPeriodInfoFromValues(DateTime fallbackDate, string description)
    {
        var lastStart = fallbackDate == default ? DateTime.Today : fallbackDate.Date;
        var cycleLength = 28;
        var periodDays = 5;

        foreach (var rawLine in description.Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.StartsWith("LastPeriod=", StringComparison.OrdinalIgnoreCase))
            {
                if (DateTime.TryParse(line["LastPeriod=".Length..], out var parsed)) lastStart = parsed.Date;
            }
            else if (line.StartsWith("CycleLength=", StringComparison.OrdinalIgnoreCase))
            {
                if (int.TryParse(line["CycleLength=".Length..], out var parsed)) cycleLength = Math.Clamp(parsed, 15, 90);
            }
            else if (line.StartsWith("PeriodDays=", StringComparison.OrdinalIgnoreCase))
            {
                if (int.TryParse(line["PeriodDays=".Length..], out var parsed)) periodDays = Math.Clamp(parsed, 1, 14);
            }
        }

        return new PeriodInfo(lastStart, cycleLength, periodDays);
    }

    private readonly record struct PeriodInfo(DateTime LastStart, int CycleLength, int PeriodDays);

    private DataTable AddHolidayEvents(DataTable source)
    {
        var result = source.Copy();
        RemoveResultConstraints(result);
        EnsureOriginalEventIdColumn(result);

        var syntheticId = -1000000;
        foreach (var day in GetVisibleDates().Distinct().OrderBy(x => x))
        {
            foreach (var holiday in GetHolidayInfos(day))
            {
                var row = result.NewRow();
                if (result.Columns.Contains("編號")) row["編號"] = syntheticId--;
                if (result.Columns.Contains("日期")) row["日期"] = day.ToString("yyyy-MM-dd");
                if (result.Columns.Contains("開始")) row["開始"] = holiday.Type == "LunarHoliday" ? "農曆" : "節日";
                if (result.Columns.Contains("結束")) row["結束"] = "";
                if (result.Columns.Contains("標題")) row["標題"] = holiday.Title;
                if (result.Columns.Contains("類型")) row["類型"] = holiday.Type;
                if (result.Columns.Contains("範圍")) row["範圍"] = "System";
                if (result.Columns.Contains("備註")) row["備註"] = holiday.Description;
                row[OriginalEventIdColumn] = 0;
                result.Rows.Add(row);
            }
        }

        var view = result.DefaultView;
        view.Sort = "日期 ASC, 開始 ASC";
        return view.ToTable();
    }

    private IEnumerable<DateTime> GetVisibleDates()
    {
        if (_view.Text == "週")
        {
            var start = WeekStart(_cursor);
            for (var i = 0; i < 7; i++) yield return start.AddDays(i);
            yield break;
        }

        var firstOfMonth = new DateTime(_cursor.Year, _cursor.Month, 1);
        var monthStart = firstOfMonth.AddDays(-(((int)firstOfMonth.DayOfWeek + 6) % 7));
        for (var i = 0; i < 42; i++) yield return monthStart.AddDays(i);
    }

    private static List<HolidayInfo> GetHolidayInfos(DateTime date)
    {
        var list = new List<HolidayInfo>();

        void AddSolar(int month, int day, string title, string desc)
        {
            if (date.Month == month && date.Day == day)
            {
                list.Add(new HolidayInfo($"{HolidayEmojiForTitle(title)} {title}", title, "Holiday", desc));
            }
        }

        AddSolar(1, 1, "元旦", "新的一年開始，可以整理本月目標與年度計畫。");
        AddSolar(2, 14, "情人節", "適合提醒重要的人、朋友或伴侶。");
        AddSolar(2, 28, "和平紀念日", "台灣重要紀念日。");
        AddSolar(4, 4, "兒童節", "兒童節與春假附近，可安排家庭活動。");
        AddSolar(5, 1, "勞動節", "勞動節提醒。");
        AddSolar(8, 8, "父親節", "記得向爸爸或家人表達感謝。");
        AddSolar(9, 28, "教師節", "可以向老師表達感謝。");
        AddSolar(10, 10, "國慶日", "國慶日提醒。");
        AddSolar(10, 31, "萬聖節", "可作為活動或聚會提醒。");
        AddSolar(12, 24, "平安夜", "聖誕節前夕提醒。");
        AddSolar(12, 25, "聖誕節", "聖誕節提醒。");
        AddSolar(12, 31, "跨年", "一年結束，可以回顧與規劃。");

        var qingMing = GetQingMingDate(date.Year);
        if (date.Date == qingMing.Date) list.Add(new HolidayInfo($"{HolidayEmojiForTitle("清明節")} 清明節", "清明", "Holiday", "清明節日期依年份略有不同，這裡用常見公式估算。"));

        if (date.Month == 5 && date.DayOfWeek == DayOfWeek.Sunday && date.Day >= 8 && date.Day <= 14)
        {
            list.Add(new HolidayInfo($"{HolidayEmojiForTitle("母親節")} 母親節", "母親節", "Holiday", "每年 5 月第二個星期日。"));
        }

        var lunarHoliday = GetLunarHolidayTitle(date);
        if (!string.IsNullOrWhiteSpace(lunarHoliday))
        {
            list.Add(new HolidayInfo($"{HolidayEmojiForTitle(lunarHoliday, "LunarHoliday")} {lunarHoliday}", lunarHoliday, "LunarHoliday", $"農曆：{GetLunarFullText(date)}"));
        }

        return list;
    }

    private static string ShortHolidayTitle(string title)
    {
        return StripCalendarEmoji(title);
    }

    private static DateTime GetQingMingDate(int year)
    {
        if (year < 1900 || year > 2099) return new DateTime(year, 4, 4);
        var y = year % 100;
        var constant = year < 2000 ? 5.59 : 4.81;
        var day = (int)(y * 0.2422 + constant) - (int)((y - 1) / 4.0);
        day = Math.Clamp(day, 4, 6);
        return new DateTime(year, 4, day);
    }

    private static string GetLunarHolidayTitle(DateTime date)
    {
        if (IsLunarNewYearEve(date)) return "除夕";
        if (!TryGetLunarParts(date, out _, out var lunarMonth, out var lunarDay, out var isLeapMonth)) return "";
        if (isLeapMonth) return "";

        return (lunarMonth, lunarDay) switch
        {
            (1, 1) => "春節 / 農曆新年",
            (1, 2) => "大年初二",
            (1, 3) => "大年初三",
            (1, 15) => "元宵節",
            (5, 5) => "端午節",
            (7, 7) => "七夕",
            (7, 15) => "中元節",
            (8, 15) => "中秋節",
            (9, 9) => "重陽節",
            (12, 8) => "臘八節",
            (12, 23) => "小年",
            _ => ""
        };
    }

    private static bool IsLunarNewYearEve(DateTime date)
    {
        var tomorrow = date.AddDays(1);
        return TryGetLunarParts(tomorrow, out _, out var month, out var day, out var isLeapMonth)
            && !isLeapMonth
            && month == 1
            && day == 1;
    }

    private static string GetLunarShortText(DateTime date)
    {
        if (!TryGetLunarParts(date, out _, out var month, out var day, out var isLeapMonth)) return "農曆 --";
        return $"農曆 {(isLeapMonth ? "閏" : "")}{LunarMonthName(month)}{LunarDayName(day)}";
    }

    private static string GetLunarFullText(DateTime date)
    {
        if (!TryGetLunarParts(date, out var lunarYear, out var month, out var day, out var isLeapMonth)) return "此年份暫無農曆資料";
        return $"{SexagenaryYear(lunarYear)}年（{ZodiacYear(lunarYear)}年）{(isLeapMonth ? "閏" : "")}{LunarMonthName(month)}{LunarDayName(day)}";
    }

    private static bool TryGetLunarParts(DateTime date, out int lunarYear, out int lunarMonth, out int lunarDay, out bool isLeapMonth)
    {
        lunarYear = 0;
        lunarMonth = 0;
        lunarDay = 0;
        isLeapMonth = false;

        try
        {
            var calendar = new ChineseLunisolarCalendar();
            lunarYear = calendar.GetYear(date);
            var month = calendar.GetMonth(date);
            lunarDay = calendar.GetDayOfMonth(date);
            var leapMonth = calendar.GetLeapMonth(lunarYear);
            isLeapMonth = leapMonth > 0 && month == leapMonth;
            lunarMonth = leapMonth > 0 && month >= leapMonth ? month - 1 : month;
            return lunarMonth >= 1 && lunarMonth <= 12;
        }
        catch
        {
            return false;
        }
    }

    private static string LunarMonthName(int month)
    {
        string[] names = { "正月", "二月", "三月", "四月", "五月", "六月", "七月", "八月", "九月", "十月", "冬月", "臘月" };
        return month >= 1 && month <= 12 ? names[month - 1] : $"{month}月";
    }

    private static string LunarDayName(int day)
    {
        string[] names =
        {
            "初一", "初二", "初三", "初四", "初五", "初六", "初七", "初八", "初九", "初十",
            "十一", "十二", "十三", "十四", "十五", "十六", "十七", "十八", "十九", "二十",
            "廿一", "廿二", "廿三", "廿四", "廿五", "廿六", "廿七", "廿八", "廿九", "三十"
        };
        return day >= 1 && day <= 30 ? names[day - 1] : $"{day}日";
    }

    private static string SexagenaryYear(int year)
    {
        string[] heavenly = { "甲", "乙", "丙", "丁", "戊", "己", "庚", "辛", "壬", "癸" };
        string[] earthly = { "子", "丑", "寅", "卯", "辰", "巳", "午", "未", "申", "酉", "戌", "亥" };
        var h = ((year - 4) % 10 + 10) % 10;
        var e = ((year - 4) % 12 + 12) % 12;
        return heavenly[h] + earthly[e];
    }

    private static string ZodiacYear(int year)
    {
        string[] zodiac = { "鼠", "牛", "虎", "兔", "龍", "蛇", "馬", "羊", "猴", "雞", "狗", "豬" };
        var index = ((year - 4) % 12 + 12) % 12;
        return zodiac[index];
    }

    private readonly record struct HolidayInfo(string Title, string ShortTitle, string Type, string Description);

    private static string TypeText(string eventType) => eventType switch
    {
        "Todo" => "待辦",
        "FamilyEvent" => "家庭事件",
        "CoupleEvent" => "伴侶事件",
        "Reminder" => "提醒",
        "StudentEvent" => "個人事件",
        "ParentEvent" => "家長事件",
        "Budget" => "預算",
        "Exam" => "考試 / 測驗",
        "Payment" => "繳費 / 帳單",
        "Health" => "健康提醒",
        "Club" => "社團活動",
        "Anniversary" => "紀念日",
        "Birthday" => "重要生日",
        "PeriodCycle" => "生理期預測規則",
        "PeriodPrediction" => "生理期預測",
        "Holiday" => "重要節日",
        "LunarHoliday" => "農曆節日",
        _ => eventType
    };

    private static Color EventColor(string eventType) => eventType switch
    {
        "Todo" => Color.FromArgb(187, 247, 208),
        "FamilyEvent" => Color.FromArgb(221, 214, 254),
        "CoupleEvent" => Color.FromArgb(252, 231, 243),
        "Reminder" => Color.FromArgb(254, 240, 138),
        "StudentEvent" => Color.FromArgb(191, 219, 254),
        "ParentEvent" => Color.FromArgb(254, 215, 170),
        "Budget" => Color.FromArgb(252, 231, 243),
        "Exam" => Color.FromArgb(254, 202, 202),
        "Payment" => Color.FromArgb(253, 230, 138),
        "Health" => Color.FromArgb(207, 250, 254),
        "Club" => Color.FromArgb(216, 180, 254),
        "Anniversary" => Color.FromArgb(251, 207, 232),
        "Birthday" => Color.FromArgb(255, 213, 166),
        "PeriodCycle" => Color.FromArgb(251, 207, 232),
        "PeriodPrediction" => Color.FromArgb(251, 207, 232),
        "Holiday" => Color.FromArgb(254, 243, 199),
        "LunarHoliday" => Color.FromArgb(254, 226, 226),
        _ => Color.FromArgb(224, 242, 254)
    };
}

public sealed class QuickEventForm : Form
{
    private readonly DateTimePicker _start = new();
    public DateTime CreatedStart { get; private set; } = DateTime.Today;

    public QuickEventForm(AppSession session, DateTime defaultDate)
    {
        Text = "新增行事曆事件";
        Size = new Size(980, 680);
        MinimumSize = new Size(900, 620);
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Microsoft JhengHei UI", 10);
        BackColor = Color.FromArgb(248, 250, 252);

        var title = new TextBox
        {
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 14, FontStyle.Bold),
            BorderStyle = BorderStyle.FixedSingle,
            Margin = new Padding(0, 6, 0, 16)
        };

        var desc = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Microsoft JhengHei UI", 11),
            BorderStyle = BorderStyle.FixedSingle,
            Margin = new Padding(0, 6, 0, 18)
        };

        var type = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Microsoft JhengHei UI", 11),
            Margin = new Padding(0, 6, 14, 0)
        };
        type.Items.AddRange(["Reminder", "FamilyEvent", "ParentEvent", "StudentEvent", "Todo", "Budget", "Exam", "Payment", "Health", "Club", "Anniversary", "Birthday"]);
        type.SelectedIndex = 0;

        _start.Dock = DockStyle.Fill;
        _start.Format = DateTimePickerFormat.Custom;
        _start.CustomFormat = "yyyy-MM-dd HH:mm";
        _start.Value = defaultDate.Date.AddHours(9);
        _start.Font = new Font("Microsoft JhengHei UI", 11);
        _start.Margin = new Padding(0, 6, 14, 0);

        var end = new DateTimePicker
        {
            Dock = DockStyle.Fill,
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "yyyy-MM-dd HH:mm",
            Value = defaultDate.Date.AddHours(10),
            Font = new Font("Microsoft JhengHei UI", 11),
            Margin = new Padding(0, 6, 14, 0)
        };

        var scope = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Microsoft JhengHei UI", 11),
            Margin = new Padding(0, 6, 0, 0)
        };
        ScopeComboHelper.Fill(scope, session);

        var save = Ui.Button("新增事件");
        save.Height = 46;
        save.Width = 180;
        save.Font = new Font("Microsoft JhengHei UI", 12, FontStyle.Bold);
        save.Click += (_, _) =>
        {
            if (title.Text.Trim() == "")
            {
                MessageBox.Show("標題不可空白。", "提醒", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                title.Focus();
                return;
            }
            if (end.Value < _start.Value)
            {
                MessageBox.Show("結束時間不可早於開始時間。", "提醒", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                end.Focus();
                return;
            }
            CalendarService.Add(session, title.Text.Trim(), type.Text, _start.Value, end.Value, scope.Text, desc.Text.Trim());
            CreatedStart = _start.Value.Date;
            DialogResult = DialogResult.OK;
        };

        var cancel = Ui.SecondaryButton("取消");
        cancel.Height = 46;
        cancel.Width = 140;
        cancel.Font = new Font("Microsoft JhengHei UI", 11, FontStyle.Bold);
        cancel.Click += (_, _) => DialogResult = DialogResult.Cancel;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(30),
            BackColor = Color.White
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));

        var header = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(239, 246, 255),
            Padding = new Padding(26, 8, 26, 8),
            Margin = new Padding(0, 0, 0, 16)
        };
        header.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Text = "＋ 新增行事曆事件",
            Font = new Font("Microsoft JhengHei UI", 20, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 64, 175),
            TextAlign = ContentAlignment.MiddleLeft
        });

        var form = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 6,
            BackColor = Color.White,
            Padding = new Padding(4, 8, 4, 6)
        };
        form.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        form.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        form.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        form.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        form.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        form.RowStyles.Add(new RowStyle(SizeType.Absolute, 96));

        form.Controls.Add(FormLabel("標題"), 0, 0);
        form.Controls.Add(title, 0, 1);
        form.Controls.Add(FormLabel("描述 / 備註"), 0, 2);
        form.Controls.Add(desc, 0, 3);
        form.Controls.Add(FormLabel("時間與分類"), 0, 4);

        var optionGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            BackColor = Color.White,
            Margin = new Padding(0, 0, 0, 0)
        };
        optionGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 31));
        optionGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 31));
        optionGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
        optionGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18));
        optionGrid.Controls.Add(FieldBox("開始時間", _start), 0, 0);
        optionGrid.Controls.Add(FieldBox("結束時間", end), 1, 0);
        optionGrid.Controls.Add(FieldBox("類型", type), 2, 0);
        optionGrid.Controls.Add(FieldBox("資料範圍", scope), 3, 0);
        form.Controls.Add(optionGrid, 0, 5);

        var buttons = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Color.White,
            Padding = new Padding(0, 18, 0, 0)
        };
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 154));
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 196));
        buttons.Controls.Add(new Panel { Dock = DockStyle.Fill, BackColor = Color.White }, 0, 0);
        buttons.Controls.Add(cancel, 1, 0);
        buttons.Controls.Add(save, 2, 0);

        root.Controls.Add(header, 0, 0);
        root.Controls.Add(form, 0, 1);
        root.Controls.Add(buttons, 0, 2);
        Controls.Add(root);

        AcceptButton = save;
        CancelButton = cancel;
    }

    private static Label FormLabel(string text)
    {
        return new Label
        {
            Text = text,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.BottomLeft,
            Font = new Font("Microsoft JhengHei UI", 11.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42),
            Padding = new Padding(0, 0, 0, 4)
        };
    }

    private static Control FieldBox(string label, Control input)
    {
        var box = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(0, 0, 10, 0),
            BackColor = Color.White
        };
        box.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        box.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        box.Controls.Add(new Label
        {
            Text = label,
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 10.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 41, 59),
            TextAlign = ContentAlignment.BottomLeft
        }, 0, 0);
        box.Controls.Add(input, 0, 1);
        return box;
    }
}

public sealed class BirthdayEventForm : Form
{
    private readonly DateTimePicker _birthday = new();
    public DateTime CreatedStart { get; private set; } = DateTime.Today;

    public BirthdayEventForm(AppSession session, DateTime defaultDate)
    {
        Text = "新增重要人物生日";
        Size = new Size(590, 560);
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Microsoft JhengHei UI", 10);

        var name = new TextBox { Width = 310 };
        var relation = new ComboBox { Width = 170, DropDownStyle = ComboBoxStyle.DropDownList };
        relation.Items.AddRange(new object[] { "家人", "朋友", "同學", "老師", "重要人物", "其他" });
        relation.SelectedIndex = 0;

        var note = new TextBox { Width = 310 };
        _birthday.Width = 240;
        _birthday.Format = DateTimePickerFormat.Custom;
        _birthday.CustomFormat = "yyyy-MM-dd";
        _birthday.Value = defaultDate.Date;

        var useBirthYear = new CheckBox
        {
            Text = "知道出生年份，計算幾歲生日（提醒到 120 歲）",
            Checked = true,
            AutoSize = true,
            Margin = new Padding(0, 6, 0, 6)
        };

        var remindTime = new DateTimePicker
        {
            Width = 120,
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "HH:mm",
            ShowUpDown = true,
            Value = defaultDate.Date.AddHours(9)
        };

        var scope = new ComboBox { Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };
        ScopeComboHelper.Fill(scope, session);

        var preview = new Label
        {
            Width = 500,
            Height = 70,
            BackColor = Color.FromArgb(255, 247, 237),
            ForeColor = Color.FromArgb(124, 45, 18),
            Padding = new Padding(10),
            Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold),
            Margin = new Padding(0, 6, 0, 8)
        };

        void RefreshPreview()
        {
            if (useBirthYear.Checked)
            {
                var ageThisYear = DateTime.Today.Year - _birthday.Value.Year;
                var untilYear = Math.Min(9999, _birthday.Value.Year + 120);
                preview.Text = $"會從 {_birthday.Value:yyyy/MM/dd} 開始，每年提醒一次，最多提醒到 {untilYear} 年。\n今年生日年齡約為 {Math.Max(0, ageThisYear)} 歲。";
            }
            else
            {
                preview.Text = $"不計算年齡，只會每年 {_birthday.Value:MM/dd} 提醒生日。";
            }
        }

        _birthday.ValueChanged += (_, _) => RefreshPreview();
        useBirthYear.CheckedChanged += (_, _) => RefreshPreview();
        RefreshPreview();

        var save = Ui.Button("新增生日提醒");
        save.Width = 150;
        save.Click += (_, _) =>
        {
            if (name.Text.Trim() == "") { MessageBox.Show("請輸入人物姓名。"); return; }

            var rawBirthday = _birthday.Value.Date;
            var startForDatabase = rawBirthday.AddHours(remindTime.Value.Hour).AddMinutes(remindTime.Value.Minute);
            if (!useBirthYear.Checked)
            {
                var safeDay = Math.Min(rawBirthday.Day, DateTime.DaysInMonth(defaultDate.Year, rawBirthday.Month));
                startForDatabase = new DateTime(defaultDate.Year, rawBirthday.Month, safeDay, remindTime.Value.Hour, remindTime.Value.Minute, 0);
            }

            var end = startForDatabase.AddHours(1);
            var title = $"🎂 {name.Text.Trim()} 生日";
            var description = useBirthYear.Checked
                ? $"關係：{relation.Text}\nBirthYearKnown=True\nBirthDate={rawBirthday:yyyy-MM-dd}\n出生日期：{rawBirthday:yyyy-MM-dd}\n提醒規則：出生當年開始，每年同月同日提醒，最多到 120 歲。\n備註：{note.Text}"
                : $"關係：{relation.Text}\nBirthYearKnown=False\n出生年份：未設定\n生日月日：{rawBirthday:MM-dd}\n提醒規則：每年同月同日提醒，不計算歲數。\n備註：{note.Text}";

            CalendarService.Add(session, title, "Birthday", startForDatabase, end, scope.Text, description);

            var displayYear = useBirthYear.Checked
                ? Math.Clamp(defaultDate.Year, rawBirthday.Year, Math.Min(9999, rawBirthday.Year + 120))
                : defaultDate.Year;
            CreatedStart = SafeDisplayDate(displayYear, rawBirthday.Month, rawBirthday.Day);
            DialogResult = DialogResult.OK;
        };

        var p = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(28),
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true
        };

        p.Controls.AddRange(new Control[]
        {
            Ui.Help("生日提醒只會在資料庫存一筆。畫面會自動展開成每年的生日；若有出生年份，會顯示幾歲生日並只計算到 120 歲。"),
            Ui.Field("人物姓名", name),
            Ui.Field("關係", relation),
            Ui.Field("生日日期", _birthday),
            useBirthYear,
            Ui.Field("提醒時間", remindTime),
            Ui.Field("Scope", scope),
            Ui.Field("備註 / 禮物想法", note),
            preview,
            save
        });
        Controls.Add(p);
    }

    private static DateTime SafeDisplayDate(int year, int month, int day)
    {
        return new DateTime(year, month, Math.Min(day, DateTime.DaysInMonth(year, month)));
    }
}

public sealed class PeriodPredictionForm : Form
{
    private readonly DateTimePicker _lastStart = new();
    public DateTime CreatedStart { get; private set; } = DateTime.Today;

    public PeriodPredictionForm(AppSession session, DateTime defaultDate)
    {
        Text = "新增生理期預測";
        Size = new Size(620, 620);
        MinimumSize = new Size(560, 560);
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Microsoft JhengHei UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.White;

        _lastStart.Width = 240;
        _lastStart.Format = DateTimePickerFormat.Custom;
        _lastStart.CustomFormat = "yyyy-MM-dd";
        _lastStart.Value = defaultDate.Date;

        var cycleLength = new NumericUpDown
        {
            Minimum = 15,
            Maximum = 90,
            Value = 28,
            Width = 100
        };

        var periodDays = new NumericUpDown
        {
            Minimum = 1,
            Maximum = 14,
            Value = 5,
            Width = 100
        };

        var scope = new ComboBox { Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };
        ScopeComboHelper.Fill(scope, session);

        var note = new TextBox { Width = 340 };

        var preview = new Label
        {
            Width = 500,
            Height = 104,
            BackColor = Color.FromArgb(252, 231, 243),
            ForeColor = Color.FromArgb(131, 24, 67),
            Padding = new Padding(10),
            Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold),
            Margin = new Padding(0, 6, 0, 8)
        };

        void RefreshPreview()
        {
            var nextStart = _lastStart.Value.Date.AddDays((int)cycleLength.Value);
            preview.Text =
                $"會依最後一次開始日 {_lastStart.Value:yyyy/MM/dd} 推估。\n" +
                $"平均週期：{cycleLength.Value} 天，經期：{periodDays.Value} 天。\n" +
                $"下一次大約從 {nextStart:yyyy/MM/dd} 開始。\n" +
                "提醒：這只是生活提醒，不是醫療判斷。";
        }

        _lastStart.ValueChanged += (_, _) => RefreshPreview();
        cycleLength.ValueChanged += (_, _) => RefreshPreview();
        periodDays.ValueChanged += (_, _) => RefreshPreview();
        RefreshPreview();

        var save = Ui.Button("新增預測規則");
        save.Width = 150;
        save.Height = 42;
        save.Margin = new Padding(10, 12, 0, 12);
        save.BackColor = Color.FromArgb(219, 39, 119);
        save.Click += (_, _) =>
        {
            var startForDatabase = _lastStart.Value.Date.AddHours(8);
            var end = startForDatabase.AddHours(1);
            var title = "🌙 生理期預測";
            var description =
                "CycleFeature=PeriodPrediction\n" +
                $"LastPeriod={_lastStart.Value:yyyy-MM-dd}\n" +
                $"CycleLength={(int)cycleLength.Value}\n" +
                $"PeriodDays={(int)periodDays.Value}\n" +
                "提醒規則：依最後一次開始日、平均週期與經期天數推估，只作生活提醒，不等於醫療判斷。\n" +
                $"備註：{note.Text}";

            CalendarService.Add(session, title, "PeriodCycle", startForDatabase, end, scope.Text, description);
            CreatedStart = _lastStart.Value.Date;
            DialogResult = DialogResult.OK;
            Close();
        };

        var cancel = Ui.SecondaryButton("取消");
        cancel.Width = 110;
        cancel.Height = 42;
        cancel.Margin = new Padding(10, 12, 0, 12);
        cancel.Click += (_, _) => Close();

        var body = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(28, 24, 28, 12),
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = Color.White
        };

        body.Controls.AddRange(new Control[]
        {
            Ui.Help("此功能只作生活提醒，不等於醫療診斷。系統只存一筆預測規則，月曆會依週期自動展開。"),
            Ui.Field("最後一次開始日", _lastStart),
            Ui.Field("平均週期天數", cycleLength),
            Ui.Field("經期天數", periodDays),
            Ui.Field("Scope", scope),
            Ui.Field("備註", note),
            preview
        });

        var footer = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 72,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Color.FromArgb(248, 250, 252),
            Padding = new Padding(24, 0, 30, 0)
        };

        footer.Controls.Add(save);
        footer.Controls.Add(cancel);

        // 內容區可以捲動，但新增 / 取消按鈕固定在底部，避免在高 DPI 或小視窗時消失。
        Controls.Add(body);
        Controls.Add(footer);

        AcceptButton = save;
        CancelButton = cancel;
    }
}


public sealed class PeriodCorrectionForm : Form
{
    private readonly DateTime _predictedDate;
    private readonly DateTime _previousLastStart;
    private readonly int _previousCycleLength;
    private readonly DateTimePicker _actualStart = new();
    private readonly NumericUpDown _actualPeriodDays = new();
    private readonly NumericUpDown _newCycleLength = new();
    private readonly TextBox _note = new() { Width = 330 };

    public DateTime ActualStart => _actualStart.Value.Date;
    public int ActualPeriodDays => (int)_actualPeriodDays.Value;
    public int NewCycleLength => (int)_newCycleLength.Value;
    public string CorrectionNote => _note.Text.Trim();

    public PeriodCorrectionForm(DateTime predictedDate, DateTime previousLastStart, int previousCycleLength, int previousPeriodDays)
    {
        _predictedDate = predictedDate.Date;
        _previousLastStart = previousLastStart.Date;
        _previousCycleLength = Math.Clamp(previousCycleLength <= 0 ? 28 : previousCycleLength, 15, 90);

        Text = "生理期預測勘誤";
        Size = new Size(660, 700);
        MinimumSize = new Size(620, 620);
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Microsoft JhengHei UI", 10);

        _actualStart.Width = 240;
        _actualStart.Format = DateTimePickerFormat.Custom;
        _actualStart.CustomFormat = "yyyy-MM-dd";
        _actualStart.Value = predictedDate.Date;

        _actualPeriodDays.Minimum = 1;
        _actualPeriodDays.Maximum = 14;
        _actualPeriodDays.Value = Math.Clamp(previousPeriodDays <= 0 ? 5 : previousPeriodDays, 1, 14);
        _actualPeriodDays.Width = 100;

        _newCycleLength.Minimum = 15;
        _newCycleLength.Maximum = 90;
        _newCycleLength.Value = _previousCycleLength;
        _newCycleLength.Width = 100;

        var preview = new Label
        {
            Width = 540,
            Height = 112,
            BackColor = Color.FromArgb(252, 231, 243),
            ForeColor = Color.FromArgb(131, 24, 67),
            Padding = new Padding(10),
            Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold),
            Margin = new Padding(0, 6, 0, 8)
        };

        void RefreshSuggestion()
        {
            var actual = _actualStart.Value.Date;
            var offset = (actual - _predictedDate).Days;
            var daysSincePrevious = Math.Max(1, (actual - _previousLastStart).Days);
            var cyclesPassed = Math.Max(1, (int)Math.Round(daysSincePrevious / (double)_previousCycleLength));
            var observedCycle = Math.Clamp((int)Math.Round(daysSincePrevious / (double)cyclesPassed), 15, 90);
            var suggested = Math.Abs(observedCycle - _previousCycleLength) <= 10
                ? Math.Clamp((int)Math.Round(_previousCycleLength * 0.6 + observedCycle * 0.4), 15, 90)
                : observedCycle;
            _newCycleLength.Value = suggested;

            preview.Text =
                $"原預測：{_predictedDate:yyyy/MM/dd}，實際開始：{actual:yyyy/MM/dd}，誤差：{FormatOffsetDays(offset)}。\n" +
                $"上一筆開始日：{_previousLastStart:yyyy/MM/dd}，原平均週期：{_previousCycleLength} 天。\n" +
                $"本次觀察週期約 {observedCycle} 天，建議新平均週期：{suggested} 天。你也可以手動改下面的新週期。";
        }

        _actualStart.ValueChanged += (_, _) => RefreshSuggestion();
        RefreshSuggestion();

        var save = Ui.Button("套用勘誤");
        save.Width = 130;
        save.Click += (_, _) =>
        {
            if (_actualStart.Value.Date < _previousLastStart.Date)
            {
                var answer = MessageBox.Show(
                    "實際開始日早於目前規則記錄的最後一次開始日。仍要用這個日期覆蓋規則嗎？",
                    "日期確認",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);
                if (answer != DialogResult.Yes) return;
            }
            DialogResult = DialogResult.OK;
        };

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.White
        };
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 74));

        var p = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(28, 28, 28, 8),
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true
        };

        p.Controls.AddRange(new Control[]
        {
            Ui.Help("預測不準時，輸入實際開始日。系統會用這次勘誤重新估計平均週期，之後月曆會用新的規則展開。此功能只作生活提醒，不可作醫療或避孕判斷。"),
            Ui.Field("實際開始日", _actualStart),
            Ui.Field("實際經期天數", _actualPeriodDays),
            Ui.Field("修正後平均週期", _newCycleLength),
            Ui.Field("勘誤備註", _note),
            preview
        });

        var buttonBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(28, 12, 28, 12),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.White
        };
        buttonBar.Controls.Add(save);

        root.Controls.Add(p, 0, 0);
        root.Controls.Add(buttonBar, 0, 1);
        Controls.Add(root);
    }

    private static string FormatOffsetDays(int days)
    {
        if (days == 0) return "準時";
        return days > 0 ? $"晚 {days} 天" : $"早 {Math.Abs(days)} 天";
    }
}

public sealed class BudgetAnalysisControl : UserControl
{
    private readonly AppSession _session;
    private readonly DateTimePicker _monthPicker = new()
    {
        Value = DateTime.Today,
        Width = 178,
        Height = 38,
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "yyyy 年  M 月",
        ShowUpDown = true,
        Font = new Font("Microsoft JhengHei UI", 11, FontStyle.Bold)
    };
    private readonly NumericUpDown _budget = new()
    {
        Maximum = 10000000,
        Width = 286,
        Height = 50,
        ThousandsSeparator = true,
        Increment = 500,
        Font = new Font("Microsoft JhengHei UI", 18, FontStyle.Bold)
    };
    private readonly FlowLayoutPanel _summaryCards = new()
    {
        Dock = DockStyle.Fill,
        WrapContents = false,
        AutoScroll = false,
        BackColor = Color.White,
        Padding = new Padding(0)
    };
    private readonly BudgetUsageDonut _budgetDonut = new() { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(0) };
    private readonly AnnualExpensePieChart _categoryPie = new() { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(0) };
    private readonly DataGridView _grid = Ui.Grid();
    private readonly Label _title = new()
    {
        Dock = DockStyle.Fill,
        AutoSize = false,
        Font = new Font("Microsoft JhengHei UI", 20.5f, FontStyle.Bold),
        ForeColor = Color.FromArgb(30, 41, 59),
        TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(4, 0, 0, 0)
    };
    private readonly Label _status = new()
    {
        Dock = DockStyle.Fill,
        AutoSize = false,
        Font = new Font("Microsoft JhengHei UI", 10),
        ForeColor = Color.FromArgb(100, 116, 139),
        TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(6, 0, 0, 0)
    };
    private readonly Label _insight = new()
    {
        Dock = DockStyle.Top,
        AutoSize = true,
        Font = new Font("Microsoft JhengHei UI", 10.5f),
        ForeColor = Color.FromArgb(51, 65, 85),
        Padding = new Padding(16),
        BackColor = Color.FromArgb(250, 252, 255)
    };
    private readonly Label _budgetHint = new()
    {
        Width = 306,
        Height = 86,
        AutoSize = false,
        Font = new Font("Microsoft JhengHei UI", 10),
        ForeColor = Color.FromArgb(71, 85, 105),
        BackColor = Color.FromArgb(248, 250, 252),
        Padding = new Padding(12),
        TextAlign = ContentAlignment.MiddleLeft
    };
    private bool _isLoading;

    private static Color BudgetCanvas => Color.FromArgb(250, 247, 242);
    private static Color BudgetSoftBlue => Color.FromArgb(224, 242, 254);
    private static Color BudgetSoftGreen => Color.FromArgb(220, 252, 231);
    private static Color BudgetSoftRose => Color.FromArgb(255, 228, 230);
    private static Color BudgetSoftAmber => Color.FromArgb(254, 243, 199);
    private static Color BudgetSoftPurple => Color.FromArgb(237, 233, 254);
    private static Color BudgetSoftSlate => Color.FromArgb(241, 245, 249);

    public BudgetAnalysisControl(AppSession session)
    {
        _session = session;
        Font = new Font("Microsoft JhengHei UI", 10);
        BackColor = BudgetCanvas;

        _monthPicker.ValueChanged += (_, _) =>
        {
            if (_isLoading) return;
            LoadData();
        };
        _grid.CellFormatting += Grid_CellFormatting;
        _grid.DataBindingComplete += (_, _) => FormatBudgetGrid();

        Controls.Add(Page.Shell(
            "新手提示：先設定本月預算，再看預算使用率、支出分類圓餅圖與明細。超支會用柔和提醒色標示。",
            BuildBody()));
        LoadData();
    }

    private Control BuildBody()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(18),
            BackColor = BudgetCanvas
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 142));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.Controls.Add(BuildHeader(), 0, 0);
        root.Controls.Add(BuildWorkspace(), 0, 1);
        UiSmooth.Enable(root);
        return root;
    }

    private Control BuildHeader()
    {
        var card = BudgetCard(new Padding(22, 14, 20, 14), new Padding(0, 0, 0, 14));
        card.BackColor = Color.FromArgb(255, 252, 247);
        card.BorderColor = Color.FromArgb(254, 215, 170);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent,
            Padding = new Padding(0)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 720));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var info = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.Transparent,
            Padding = new Padding(2, 0, 0, 0)
        };
        info.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        info.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        info.Controls.Add(_title, 0, 0);
        info.Controls.Add(_status, 0, 1);

        var toolsShell = new CutePanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(255, 247, 237),
            BorderColor = Color.FromArgb(254, 215, 170),
            BorderThickness = 1,
            CornerRadius = 22,
            Padding = new Padding(16, 10, 16, 10),
            Margin = new Padding(12, 8, 0, 8)
        };

        var tools = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 5,
            RowCount = 1,
            BackColor = Color.Transparent,
            Padding = new Padding(0),
            Margin = new Padding(0)
        };
        tools.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 258));
        tools.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
        tools.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
        tools.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
        tools.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 128));
        tools.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var monthSelector = BuildBudgetMonthSelector();
        var prev = BudgetToolbarButton("上月", false);
        var today = BudgetToolbarButton("本月", false);
        var next = BudgetToolbarButton("下月", false);
        var export = BudgetToolbarButton("匯出報表", true);

        prev.Click += (_, _) => MoveMonth(-1);
        today.Click += (_, _) => JumpThisMonth();
        next.Click += (_, _) => MoveMonth(1);
        export.Click += (_, _) => MessageBox.Show($"已匯出：{ReportService.ExportMonthly(_session)}");

        tools.Controls.Add(monthSelector, 0, 0);
        tools.Controls.Add(prev, 1, 0);
        tools.Controls.Add(today, 2, 0);
        tools.Controls.Add(next, 3, 0);
        tools.Controls.Add(export, 4, 0);

        toolsShell.Controls.Add(tools);
        layout.Controls.Add(info, 0, 0);
        layout.Controls.Add(toolsShell, 1, 0);
        card.Controls.Add(layout);
        return card;
    }

    private Control BuildBudgetMonthSelector()
    {
        var box = new CutePanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            BorderColor = Color.FromArgb(254, 215, 170),
            BorderThickness = 1,
            CornerRadius = 18,
            Padding = new Padding(12, 6, 12, 6),
            Margin = new Padding(0, 0, 8, 0)
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent,
            Padding = new Padding(0),
            Margin = new Padding(0)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        layout.Controls.Add(new Label
        {
            Text = "分析月份",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Microsoft JhengHei UI", 9.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(146, 64, 14),
            BackColor = Color.Transparent,
            AutoSize = false
        }, 0, 0);

        _monthPicker.Dock = DockStyle.Fill;
        _monthPicker.Margin = new Padding(4, 2, 0, 2);
        _monthPicker.Font = new Font("Microsoft JhengHei UI", 10.5f, FontStyle.Bold);
        _monthPicker.Width = 150;

        layout.Controls.Add(_monthPicker, 1, 0);
        box.Controls.Add(layout);
        return box;
    }

    private static Button BudgetToolbarButton(string text, bool primary)
    {
        var b = new CuteRoundButton
        {
            Text = text,
            Dock = DockStyle.Fill,
            Height = 40,
            CornerRadius = 18,
            Margin = new Padding(6, 0, 0, 0),
            Padding = new Padding(6, 0, 6, 0),
            FlatStyle = FlatStyle.Flat,
            BackColor = primary ? Color.FromArgb(96, 165, 250) : Color.White,
            ForeColor = primary ? Color.White : Color.FromArgb(30, 41, 59),
            Font = new Font("Microsoft JhengHei UI", 10.2f, FontStyle.Bold),
            UseVisualStyleBackColor = false,
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderColor = primary ? Color.FromArgb(96, 165, 250) : Color.FromArgb(254, 215, 170);
        b.FlatAppearance.BorderSize = primary ? 0 : 1;
        b.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(59, 130, 246) : Color.FromArgb(255, 251, 235);
        b.FlatAppearance.MouseDownBackColor = primary ? Color.FromArgb(37, 99, 235) : Color.FromArgb(254, 243, 199);
        return b;
    }

    private Control BuildWorkspace()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = BudgetCanvas,
            Padding = new Padding(0)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 360));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var left = BuildBudgetSettingCard();
        left.Margin = new Padding(0, 0, 14, 0);
        var right = BuildBudgetDashboard();
        layout.Controls.Add(left, 0, 0);
        layout.Controls.Add(right, 1, 0);
        return layout;
    }

    private Control BuildBudgetSettingCard()
    {
        var card = BudgetCard(new Padding(22), new Padding(0));
        var panel = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.White };
        var content = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Color.White,
            Padding = new Padding(0),
            Width = 306
        };

        content.Controls.Add(BudgetSectionTitle("預算設定", "選月份與總預算。", 306));
        content.Controls.Add(BudgetInputField("本月總預算", _budget));
        content.Controls.Add(BuildPresetSection());

        var save = BudgetPrimaryButton("儲存預算");
        save.Width = 306;
        save.Height = 42;
        save.Margin = new Padding(0, 10, 0, 10);
        save.Click += (_, _) => SaveBudget();
        content.Controls.Add(save);

        _budgetHint.Margin = new Padding(0, 4, 0, 12);
        content.Controls.Add(_budgetHint);

        var tip = new Label
        {
            Width = 306,
            Height = 122,
            AutoSize = false,
            Text = "操作建議：\n1. 先用上方月份切換要設定的月份。\n2. 輸入總預算或點快速預算。\n3. 右側圓餅圖會同步顯示已支出與剩餘。",
            Font = new Font("Microsoft JhengHei UI", 10),
            ForeColor = Color.FromArgb(71, 85, 105),
            BackColor = Color.FromArgb(255, 251, 235),
            Padding = new Padding(12),
            TextAlign = ContentAlignment.MiddleLeft
        };
        content.Controls.Add(tip);

        panel.Controls.Add(content);
        card.Controls.Add(panel);
        return card;
    }

    private Control BuildPresetSection()
    {
        var box = new Panel { Width = 306, Height = 166, BackColor = Color.White, Margin = new Padding(0, 0, 0, 12) };
        box.Controls.Add(new Label
        {
            Text = "快速預算",
            Dock = DockStyle.Top,
            Height = 28,
            Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold),
            ForeColor = Color.FromArgb(51, 65, 85)
        });
        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 132,
            WrapContents = true,
            BackColor = Color.White,
            Padding = new Padding(0, 4, 0, 0)
        };
        foreach (var preset in new[]
        {
            ("5,000", 5000),
            ("8,000", 8000),
            ("10,000", 10000),
            ("15,000", 15000),
            ("20,000", 20000),
            ("30,000", 30000)
        })
        {
            var b = BudgetChipButton(preset.Item1);
            b.Click += (_, _) => _budget.Value = Math.Min(_budget.Maximum, preset.Item2);
            flow.Controls.Add(b);
        }
        box.Controls.Add(flow);
        return box;
    }

    private Control BuildBudgetDashboard()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(0),
            BackColor = BudgetCanvas
        };
        // 預算摘要卡需要較高的列高，避免在高 DPI 或大字體環境中金額被下緣裁切。
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 146));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 360));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        root.Controls.Add(BuildSummaryStrip(), 0, 0);

        var charts = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = BudgetCanvas,
            Margin = new Padding(0, 0, 0, 14)
        };
        charts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        charts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        charts.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        charts.Controls.Add(BudgetOverviewCard("預算使用圓餅圖", "已支出、剩餘與超支一眼看懂。", _budgetDonut), 0, 0);
        charts.Controls.Add(BudgetOverviewCard("支出分類圓餅圖", "看這個月錢主要花在哪些分類。", _categoryPie), 1, 0);
        root.Controls.Add(charts, 0, 1);

        var bottom = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = BudgetCanvas
        };
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        bottom.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        bottom.Controls.Add(BuildMonthlyDetailCard(), 0, 0);
        bottom.Controls.Add(BuildInsightCard(), 1, 0);
        root.Controls.Add(bottom, 0, 2);
        return root;
    }

    private Control BuildSummaryStrip()
    {
        var card = BudgetCard(new Padding(18, 16, 18, 16), new Padding(0, 0, 0, 14));
        _summaryCards.Dock = DockStyle.Fill;
        _summaryCards.WrapContents = false;
        _summaryCards.AutoScroll = false;
        _summaryCards.Padding = new Padding(0);
        _summaryCards.Margin = new Padding(0);
        _summaryCards.Resize += (_, _) => ResizeSummaryCards();
        card.Controls.Add(_summaryCards);
        return card;
    }

    private Control BuildMonthlyDetailCard()
    {
        var card = BudgetCard(new Padding(18), new Padding(0, 0, 14, 0));
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(BudgetSectionTitle("本月收支明細", "直接讀取記帳管理資料；收入與支出用柔和底色區分。", 760), 0, 0);

        _grid.Dock = DockStyle.Fill;
        _grid.BorderStyle = BorderStyle.None;
        _grid.BackgroundColor = Color.White;
        _grid.RowHeadersVisible = false;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.ReadOnly = true;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.RowTemplate.Height = 38;
        layout.Controls.Add(_grid, 0, 1);
        card.Controls.Add(layout);
        return card;
    }

    private Control BuildInsightCard()
    {
        var card = BudgetCard(new Padding(18), new Padding(0));
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(BudgetSectionTitle("預算分析重點", "自動整理使用率、剩餘金額與最大支出分類。", 540), 0, 0);

        var scroll = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Color.FromArgb(250, 252, 255),
            Padding = new Padding(0)
        };
        _insight.Dock = DockStyle.Top;
        _insight.AutoSize = true;
        _insight.Padding = new Padding(16);
        scroll.Resize += (_, _) => _insight.MaximumSize = new Size(Math.Max(120, scroll.ClientSize.Width - 24), 0);
        scroll.Controls.Add(_insight);
        layout.Controls.Add(scroll, 0, 1);
        card.Controls.Add(layout);
        return card;
    }

    private void MoveMonth(int delta)
    {
        _monthPicker.Value = new DateTime(_monthPicker.Value.Year, _monthPicker.Value.Month, 1).AddMonths(delta);
    }

    private void JumpThisMonth()
    {
        _monthPicker.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
    }

    private string CurrentMonth() => _monthPicker.Value.ToString("yyyy-MM");

    private void LoadData()
    {
        _isLoading = true;
        try
        {
            var month = CurrentMonth();
            var data = ExpenseService.GetExpenses(_session, month);
            var income = SumAmount(data, "Income");
            var expense = SumAmount(data, "Expense");
            var budget = GetBudgetForMonth(month);
            var remaining = budget - expense;
            var useRate = budget <= 0 ? 0 : expense * 100.0 / budget;
            var count = data.Rows.Count;

            _title.Text = $"{_monthPicker.Value:yyyy 年 M 月} 預算分析";
            _status.Text = budget <= 0
                ? "尚未設定本月預算。請在左側輸入金額後按「儲存預算」。"
                : $"目前支出 NT$ {expense:N0} / 預算 NT$ {budget:N0}，使用率 {useRate:0.#}%。";
            _budget.Value = Math.Min(_budget.Maximum, Math.Max(_budget.Minimum, budget));
            _budgetHint.Text = BuildBudgetHint(budget, expense, income);

            _summaryCards.Controls.Clear();
            _summaryCards.Controls.Add(MakeSummaryCard("本月預算", budget <= 0 ? "尚未設定" : $"NT$ {budget:N0}", BudgetSoftPurple));
            _summaryCards.Controls.Add(MakeSummaryCard("已支出", $"NT$ {expense:N0}", BudgetSoftRose));
            _summaryCards.Controls.Add(MakeSummaryCard(remaining >= 0 ? "剩餘預算" : "超支金額", $"NT$ {Math.Abs(remaining):N0}", remaining >= 0 ? BudgetSoftGreen : BudgetSoftAmber));
            _summaryCards.Controls.Add(MakeSummaryCard("使用率", budget <= 0 ? "--" : $"{useRate:0.#}%", useRate <= 80 ? BudgetSoftBlue : useRate <= 100 ? BudgetSoftAmber : BudgetSoftRose));
            _summaryCards.Controls.Add(MakeSummaryCard("本月收入", $"NT$ {income:N0}", Color.FromArgb(236, 253, 245)));
            ResizeSummaryCards();

            var categories = CategoryTotals(data);
            _budgetDonut.Budget = budget;
            _budgetDonut.Expense = expense;
            _budgetDonut.Income = income;
            _budgetDonut.MonthText = _monthPicker.Value.ToString("M 月");
            _budgetDonut.Invalidate();

            _categoryPie.Items = categories.Take(10).ToList();
            _categoryPie.Invalidate();

            _grid.DataSource = data;
            FormatBudgetGrid();
            _insight.Text = BuildInsightText(budget, income, expense, categories, count);
        }
        finally
        {
            _isLoading = false;
        }
    }

    private string BuildBudgetHint(int budget, int expense, int income)
    {
        if (budget <= 0) return "目前沒有設定預算。可先用快速預算，例如個人每月 8,000～10,000。";
        var remaining = budget - expense;
        var rate = expense * 100.0 / Math.Max(1, budget);
        if (remaining >= 0) return $"目前還剩 NT$ {remaining:N0}，使用率 {rate:0.#}%。收入 NT$ {income:N0} 可作為調整預算參考。";
        return $"已超支 NT$ {Math.Abs(remaining):N0}，使用率 {rate:0.#}%。建議先檢查右側最大支出分類。";
    }

    private void SaveBudget()
    {
        if (!QueryService.CanEdit(_session))
        {
            MessageBox.Show(QueryService.ReadOnlyMessage, "唯讀模式", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        var total = (int)_budget.Value;
        if (total <= 0)
        {
            MessageBox.Show("預算請輸入大於 0 的金額。", "預算金額不足", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        SaveBudgetForMonth(CurrentMonth(), total);
        RewardService.AddPoints(_session.CurrentUser.UserId, "設定預算", 10, "預算設定完成！");
        LoadData();
        MessageBox.Show($"已設定 {_monthPicker.Value:yyyy 年 M 月} 預算：NT$ {total:N0}", "預算已更新", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private int GetBudgetForMonth(string month)
    {
        var r = QueryService.Resolve(_session);
        var where = QueryService.BuildScopeWhere(r);
        var obj = DatabaseHelper.ExecuteScalar(
            $"SELECT IFNULL(TotalBudget,0) FROM Budgets WHERE {where} AND Month=@m ORDER BY BudgetId DESC LIMIT 1",
            DatabaseHelper.P("@u", r.userId, "@f", r.familyId, "@scope", r.scope, "@m", month));
        return obj == null || obj == DBNull.Value ? 0 : Convert.ToInt32(obj);
    }

    private void SaveBudgetForMonth(string month, int total)
    {
        var r = QueryService.Resolve(_session);
        DatabaseHelper.ExecuteNonQuery(
            "DELETE FROM Budgets WHERE IFNULL(UserId,0)=IFNULL(@u,0) AND IFNULL(FamilyId,0)=IFNULL(@f,0) AND Scope=@s AND Month=@m",
            DatabaseHelper.P("@u", r.scope is "Family" or "Couple" ? null : r.userId, "@f", r.familyId, "@s", r.scope, "@m", month));
        DatabaseHelper.ExecuteNonQuery(
            "INSERT INTO Budgets(UserId,FamilyId,Scope,Month,TotalBudget,CreatedAt) VALUES(@u,@f,@s,@m,@b,@n)",
            DatabaseHelper.P("@u", r.scope is "Family" or "Couple" ? null : r.userId, "@f", r.familyId, "@s", r.scope, "@m", month, "@b", total, "@n", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
    }

    private static List<KeyValuePair<string, int>> CategoryTotals(DataTable data)
    {
        return data.AsEnumerable()
            .Where(r => (r["類型"]?.ToString() ?? "") == "Expense")
            .GroupBy(r => r["分類"]?.ToString() ?? "其他")
            .Select(g => new KeyValuePair<string, int>(g.Key, g.Sum(r => SafeInt(r["金額"]))))
            .Where(x => x.Value > 0)
            .OrderByDescending(x => x.Value)
            .ToList();
    }

    private string BuildInsightText(int budget, int income, int expense, List<KeyValuePair<string, int>> categories, int count)
    {
        var balance = income - expense;
        var remaining = budget - expense;
        var useRate = budget <= 0 ? 0 : expense * 100.0 / budget;
        var top = categories.FirstOrDefault();
        var topText = string.IsNullOrWhiteSpace(top.Key) ? "目前沒有支出分類資料" : $"{top.Key}，NT$ {top.Value:N0}";
        var status = budget <= 0
            ? "尚未設定預算，建議先用左側快速預算建立目標。"
            : remaining >= 0 && useRate <= 70
                ? "預算使用健康，目前還有充足空間。"
                : remaining >= 0 && useRate <= 90
                    ? "預算使用接近中後段，建議留意接下來幾天的花費。"
                    : remaining >= 0
                        ? "快接近預算上限，建議暫緩非必要消費。"
                        : "已超過預算，建議優先檢查最大支出分類。";

        return
            $"● 預算狀態：{status}\n\n" +
            $"● 本月收入：NT$ {income:N0}\n" +
            $"● 本月支出：NT$ {expense:N0}\n" +
            $"● 本月結餘：NT$ {balance:N0}\n" +
            $"● 記帳筆數：{count} 筆\n" +
            $"● 預算總額：{(budget <= 0 ? "尚未設定" : $"NT$ {budget:N0}")}\n" +
            $"● 預算使用率：{(budget <= 0 ? "--" : $"{useRate:0.#}%")}\n" +
            $"● 剩餘 / 超支：{(budget <= 0 ? "--" : remaining >= 0 ? $"剩餘 NT$ {remaining:N0}" : $"超支 NT$ {Math.Abs(remaining):N0}")}\n" +
            $"● 最大支出分類：{topText}\n\n" +
            "建議：Demo 時可以先設定預算，再新增幾筆支出，右側圓餅圖會立即反映已支出與剩餘比例。";
    }

    private void ResizeSummaryCards()
    {
        if (_summaryCards.Controls.Count == 0 || _summaryCards.Width <= 0) return;
        var count = _summaryCards.Controls.Count;
        var gap = 12;
        var available = Math.Max(760, _summaryCards.ClientSize.Width);
        var width = Math.Max(152, (available - gap * (count - 1)) / count);
        var height = Math.Max(96, _summaryCards.ClientSize.Height - 2);
        foreach (Control c in _summaryCards.Controls)
        {
            c.Width = width;
            c.Height = height;
            c.Margin = new Padding(0, 0, gap, 0);
        }
    }

    private Control MakeSummaryCard(string title, string value, Color backColor)
    {
        var card = new CutePanel
        {
            Width = 180,
            Height = 96,
            Margin = new Padding(0, 0, 12, 0),
            Padding = new Padding(14, 10, 14, 12),
            BackColor = backColor,
            BorderColor = Color.FromArgb(226, 232, 240),
            BorderThickness = 0,
            CornerRadius = 14
        };

        // 不使用過小的 Fill row 來塞大金額，改成固定高度上下排，避免 NT$ 金額在高 DPI 下被裁切。
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.Transparent,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var titleLabel = new Label
        {
            Text = title,
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 10.2f, FontStyle.Bold),
            ForeColor = Color.FromArgb(51, 65, 85),
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Padding = new Padding(0, 0, 0, 0)
        };

        var valueLabel = new Label
        {
            Text = value,
            Dock = DockStyle.Fill,
            Font = BudgetValueFont(value),
            ForeColor = Color.FromArgb(15, 23, 42),
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.TopLeft,
            AutoEllipsis = true,
            Padding = new Padding(0, 0, 0, 4)
        };

        layout.Controls.Add(titleLabel, 0, 0);
        layout.Controls.Add(valueLabel, 0, 1);
        card.Controls.Add(layout);
        return card;
    }

    private static Font BudgetValueFont(string value)
    {
        var len = (value ?? "").Length;
        // 最大字級降低一點，視覺仍醒目，但不會在 Windows Forms Label 中被下緣裁掉。
        var size = len >= 18 ? 9.8f : len >= 15 ? 10.6f : len >= 12 ? 11.8f : 13.8f;
        return new Font("Microsoft JhengHei UI", size, FontStyle.Bold);
    }

    private void FormatBudgetGrid()
    {
        if (_grid.Columns.Count == 0) return;
        _grid.EnableHeadersVisualStyles = false;
        _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(232, 240, 254);
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(30, 41, 59);
        _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold);
        _grid.ColumnHeadersHeight = 42;
        _grid.DefaultCellStyle.Font = new Font("Microsoft JhengHei UI", 10);
        _grid.DefaultCellStyle.Padding = new Padding(8, 5, 8, 5);
        _grid.RowTemplate.Height = 38;
        _grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 252, 255);
        _grid.ScrollBars = ScrollBars.Both;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        _grid.GridColor = Color.FromArgb(226, 232, 240);
        _grid.BorderStyle = BorderStyle.None;

        if (_grid.Columns.Contains("編號")) _grid.Columns["編號"].Visible = false;
        if (_grid.Columns.Contains("範圍")) _grid.Columns["範圍"].Visible = false;

        SetGridColumn("日期", 128, DataGridViewAutoSizeColumnMode.None);
        SetGridColumn("類型", 86, DataGridViewAutoSizeColumnMode.None);
        SetGridColumn("分類", 118, DataGridViewAutoSizeColumnMode.None);
        SetGridColumn("金額", 132, DataGridViewAutoSizeColumnMode.None);
        SetGridColumn("備註", 260, DataGridViewAutoSizeColumnMode.Fill);

        foreach (DataGridViewColumn col in _grid.Columns)
        {
            col.SortMode = DataGridViewColumnSortMode.NotSortable;
            col.DefaultCellStyle.SelectionForeColor = Color.FromArgb(15, 23, 42);
        }

        foreach (DataGridViewRow row in _grid.Rows)
        {
            if (row.IsNewRow) continue;
            var type = row.Cells["類型"].Value?.ToString() ?? "";
            var isIncome = type == "Income" || type == "收入";
            var rowBack = isIncome ? Color.FromArgb(236, 253, 245) : Color.FromArgb(255, 241, 242);
            var selectedBack = isIncome ? Color.FromArgb(187, 247, 208) : Color.FromArgb(254, 205, 211);
            row.DefaultCellStyle.BackColor = rowBack;
            row.DefaultCellStyle.SelectionBackColor = selectedBack;
            row.DefaultCellStyle.SelectionForeColor = Color.FromArgb(15, 23, 42);
            if (_grid.Columns.Contains("類型"))
            {
                row.Cells["類型"].Style.Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold);
                row.Cells["類型"].Style.ForeColor = isIncome ? Color.FromArgb(6, 95, 70) : Color.FromArgb(159, 18, 57);
            }
            if (_grid.Columns.Contains("金額"))
            {
                row.Cells["金額"].Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                row.Cells["金額"].Style.Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold);
                row.Cells["金額"].Style.ForeColor = isIncome ? Color.FromArgb(6, 95, 70) : Color.FromArgb(159, 18, 57);
            }
        }
    }

    private void SetGridColumn(string name, int width, DataGridViewAutoSizeColumnMode mode)
    {
        if (!_grid.Columns.Contains(name)) return;
        _grid.Columns[name].AutoSizeMode = mode;
        _grid.Columns[name].MinimumWidth = Math.Min(width, 90);
        if (mode == DataGridViewAutoSizeColumnMode.None) _grid.Columns[name].Width = width;
    }

    private void Grid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.Value == null || e.ColumnIndex < 0) return;
        var col = _grid.Columns[e.ColumnIndex].Name;
        if (col == "類型")
        {
            var value = e.Value.ToString();
            e.Value = value == "Income" ? "收入" : value == "Expense" ? "支出" : value;
            e.FormattingApplied = true;
        }
        else if (col == "金額" && int.TryParse(e.Value.ToString(), out var amount))
        {
            e.Value = $"NT$ {amount:N0}";
            e.FormattingApplied = true;
        }
        else if (col == "日期" && DateTime.TryParse(e.Value.ToString(), out var date))
        {
            e.Value = date.ToString("yyyy-MM-dd");
            e.FormattingApplied = true;
        }
    }

    private static int SumAmount(DataTable data, string type)
    {
        return data.AsEnumerable()
            .Where(r => (r["類型"]?.ToString() ?? "") == type)
            .Sum(r => SafeInt(r["金額"]));
    }

    private static int SafeInt(object? value)
    {
        var s = (value?.ToString() ?? "").Replace("NT$", "").Replace(",", "").Trim();
        return int.TryParse(s, out var n) ? n : 0;
    }

    private static CutePanel BudgetCard(Padding padding, Padding margin)
    {
        return new CutePanel
        {
            Dock = DockStyle.Fill,
            Padding = padding,
            Margin = margin,
            BackColor = Color.White,
            BorderColor = Color.FromArgb(226, 232, 240),
            BorderThickness = 1,
            CornerRadius = 18
        };
    }

    private static Control BudgetSectionTitle(string title, string subtitle, int width)
    {
        var box = new Panel { Width = width, Height = 78, BackColor = Color.White, Margin = new Padding(0) };

        var t = new Label
        {
            Text = title,
            Dock = DockStyle.Top,
            Height = 38,
            Font = new Font("Microsoft JhengHei UI", 12.4f, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 41, 59),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Padding = new Padding(0, 2, 0, 0)
        };

        var s = new Label
        {
            Text = subtitle,
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 9.0f),
            ForeColor = Color.FromArgb(100, 116, 139),
            TextAlign = ContentAlignment.TopLeft,
            AutoEllipsis = true,
            Padding = new Padding(0, 2, 0, 0)
        };

        box.Controls.Add(s);
        box.Controls.Add(t);
        return box;
    }

    private static Control BudgetInputField(string caption, Control input)
    {
        input.Width = 286;
        input.Margin = new Padding(0);
        var box = new Panel { Width = 306, Height = 92, BackColor = Color.White, Margin = new Padding(0, 12, 0, 12) };
        box.Controls.Add(new Label
        {
            Text = caption,
            Dock = DockStyle.Top,
            Height = 26,
            Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold),
            ForeColor = Color.FromArgb(51, 65, 85)
        });
        input.Top = 34;
        input.Left = 0;
        box.Controls.Add(input);
        return box;
    }

    private static Button BudgetPrimaryButton(string text)
    {
        var b = new Button
        {
            Text = text,
            Height = 38,
            Width = 116,
            Dock = DockStyle.None,
            Margin = new Padding(6, 0, 0, 0),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(96, 165, 250),
            ForeColor = Color.White,
            Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderSize = 0;
        return b;
    }

    private static Button BudgetSecondaryButton(string text)
    {
        var b = new Button
        {
            Text = text,
            Height = 38,
            Width = 90,
            Dock = DockStyle.None,
            Margin = new Padding(6, 0, 0, 0),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(248, 250, 252),
            ForeColor = Color.FromArgb(51, 65, 85),
            Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        return b;
    }

    private static Button BudgetChipButton(string text)
    {
        var b = new Button
        {
            Text = text,
            Width = 94,
            Height = 38,
            Margin = new Padding(0, 0, 8, 8),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(239, 246, 255),
            ForeColor = Color.FromArgb(30, 64, 175),
            Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderColor = Color.FromArgb(191, 219, 254);
        return b;
    }

    private static Control BudgetOverviewCard(string title, string hint, Control body)
    {
        var card = BudgetCard(new Padding(20, 18, 20, 20), new Padding(0));
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.White,
            Padding = new Padding(0)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 86));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var header = BudgetSectionTitle(title, hint, 900);
        header.Dock = DockStyle.Fill;
        layout.Controls.Add(header, 0, 0);

        body.Dock = DockStyle.Fill;
        body.Margin = new Padding(0);
        layout.Controls.Add(body, 0, 1);

        card.Controls.Add(layout);
        return card;
    }
}

public sealed class BudgetUsageDonut : Control
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Budget { get; set; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Expense { get; set; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Income { get; set; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string MonthText { get; set; } = "本月";

    public BudgetUsageDonut()
    {
        DoubleBuffered = true;
        MinimumSize = new Size(340, 220);
        Font = new Font("Microsoft JhengHei UI", 10);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.Clear(Color.White);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        using var spentBrush = new SolidBrush(Color.FromArgb(251, 146, 137));
        using var remainBrush = new SolidBrush(Color.FromArgb(125, 171, 255));
        using var overBrush = new SolidBrush(Color.FromArgb(251, 191, 36));
        using var trackBrush = new SolidBrush(Color.FromArgb(226, 232, 240));

        using var titleFont = new Font("Microsoft JhengHei UI", 12.4f, FontStyle.Bold);
        using var legendTitle = new Font("Microsoft JhengHei UI", 10.3f, FontStyle.Bold);
        using var legendValue = new Font("Microsoft JhengHei UI", 9.6f);

        if (Budget <= 0 && Expense <= 0)
        {
            TextRenderer.DrawText(e.Graphics, "尚未設定預算，也沒有本月支出資料。", titleFont,
                new Rectangle(18, 20, Width - 36, 28), Color.FromArgb(100, 116, 139),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(e.Graphics, "設定預算後，這裡會顯示已支出與剩餘比例。", Font,
                new Rectangle(18, 54, Width - 36, 26), Color.FromArgb(100, 116, 139),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            return;
        }

        if (Width < 300 || Height < 170)
        {
            var compactText = Budget <= 0 ? $"支出 NT$ {Expense:N0}" : $"使用率 {Expense * 100.0 / Math.Max(1, Budget):0.#}%";
            TextRenderer.DrawText(e.Graphics, compactText, titleFont, new Rectangle(12, 16, Width - 24, 32),
                Color.FromArgb(15, 23, 42), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            return;
        }

        var padding = 18;
        var legendWidth = Math.Max(210, Math.Min(270, Width / 2));
        var drawableW = Width - legendWidth - padding * 3;
        var drawableH = Height - padding * 2;
        var size = Math.Min(170, Math.Min(drawableW, drawableH));
        size = Math.Max(126, size);

        var box = new Rectangle(padding, Math.Max(padding, (Height - size) / 2), size, size);

        var spentWithin = Budget <= 0 ? Expense : Math.Min(Expense, Budget);
        var remaining = Budget <= 0 ? 0 : Math.Max(0, Budget - Expense);
        var over = Budget <= 0 ? 0 : Math.Max(0, Expense - Budget);
        var total = Math.Max(1, spentWithin + remaining + over);

        e.Graphics.FillEllipse(trackBrush, box);

        var start = -90f;
        void DrawPart(int value, Brush brush)
        {
            if (value <= 0) return;
            var sweep = value * 360f / total;
            e.Graphics.FillPie(brush, box, start, sweep);
            start += sweep;
        }

        DrawPart(spentWithin, spentBrush);
        DrawPart(remaining, remainBrush);
        DrawPart(over, overBrush);

        // 中間白洞放大，文字依白洞大小自動縮放，避免「36.6%」壓到圓餅邊緣。
        var inner = Rectangle.Inflate(box, -(int)(size * 0.20), -(int)(size * 0.20));
        e.Graphics.FillEllipse(Brushes.White, inner);

        var rate = Budget <= 0 ? 0 : Expense * 100.0 / Math.Max(1, Budget);
        var rateText = $"{rate:0.#}%";

        DrawCenterTextFit(
            e.Graphics,
            "使用率",
            new Rectangle(inner.X + 6, inner.Y + inner.Height / 2 - 34, inner.Width - 12, 24),
            "Microsoft JhengHei UI",
            11.0f,
            8.8f,
            FontStyle.Bold,
            Color.FromArgb(15, 23, 42));

        DrawCenterTextFit(
            e.Graphics,
            rateText,
            new Rectangle(inner.X + 4, inner.Y + inner.Height / 2 - 8, inner.Width - 8, 40),
            "Microsoft JhengHei UI",
            18.0f,
            12.5f,
            FontStyle.Bold,
            Color.FromArgb(15, 23, 42));

        var legendX = box.Right + 26;
        var legendY = Math.Max(12, box.Y + 4);
        var legendArea = Math.Max(170, Width - legendX - 12);

        TextRenderer.DrawText(e.Graphics, $"{MonthText} 預算狀態", titleFont,
            new Rectangle(legendX, legendY, legendArea, 30),
            Color.FromArgb(15, 23, 42), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

        legendY += 42;
        DrawLegendRow(e.Graphics, legendX, legendY, legendArea, Color.FromArgb(251, 146, 137), "已支出", $"NT$ {Expense:N0}", legendTitle, legendValue);
        legendY += 48;
        DrawLegendRow(e.Graphics, legendX, legendY, legendArea, Color.FromArgb(125, 171, 255), "剩餘", $"NT$ {remaining:N0}", legendTitle, legendValue);
        legendY += 50;

        if (over > 0)
        {
            DrawLegendRow(e.Graphics, legendX, legendY, legendArea, Color.FromArgb(251, 191, 36), "超支", $"NT$ {over:N0}", legendTitle, legendValue);
            legendY += 44;
        }

        TextRenderer.DrawText(e.Graphics, $"預算：NT$ {Budget:N0}", legendValue,
            new Rectangle(legendX, legendY, legendArea, 24), Color.FromArgb(100, 116, 139),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        TextRenderer.DrawText(e.Graphics, $"收入：NT$ {Income:N0}", legendValue,
            new Rectangle(legendX, legendY + 24, legendArea, 24), Color.FromArgb(100, 116, 139),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }


    private static void DrawCenterTextFit(Graphics g, string text, Rectangle rect, string fontName, float maxSize, float minSize, FontStyle style, Color color)
    {
        var size = maxSize;
        using var brush = new SolidBrush(color);

        while (size > minSize)
        {
            using var testFont = new Font(fontName, size, style);
            var measured = g.MeasureString(text, testFont);
            if (measured.Width <= rect.Width && measured.Height <= rect.Height) break;
            size -= 0.5f;
        }

        using var font = new Font(fontName, Math.Max(minSize, size), style);
        var finalSize = g.MeasureString(text, font);
        var x = rect.X + (rect.Width - finalSize.Width) / 2f;
        var y = rect.Y + (rect.Height - finalSize.Height) / 2f;
        g.DrawString(text, font, brush, x, y);
    }

    private static void DrawLegendRow(Graphics g, int x, int y, int areaWidth, Color color, string title, string value, Font titleFont, Font valueFont)
    {
        using var dot = new SolidBrush(color);
        g.FillEllipse(dot, x, y + 8, 13, 13);

        TextRenderer.DrawText(g, title, titleFont,
            new Rectangle(x + 24, y, areaWidth - 24, 22),
            Color.FromArgb(15, 23, 42),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

        TextRenderer.DrawText(g, value, valueFont,
            new Rectangle(x + 24, y + 22, areaWidth - 24, 22),
            Color.FromArgb(100, 116, 139),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }

    private static float FitCenterFont(string text)
    {
        var len = (text ?? "").Length;
        return len >= 8 ? 13.5f : 16.5f;
    }

    private static void DrawCentered(Graphics g, string text, Font font, Brush brush, int x, int y, int width)
    {
        var size = g.MeasureString(text, font);
        g.DrawString(text, font, brush, x + (width - size.Width) / 2, y);
    }

    private static void DrawLegend(Graphics g, int x, int y, Color color, string title, string value, Font titleFont, Font valueFont, int areaWidth)
    {
        using var b = new SolidBrush(color);
        using var dark = new SolidBrush(Color.FromArgb(30, 41, 59));
        using var muted = new SolidBrush(Color.FromArgb(71, 85, 105));
        g.FillEllipse(b, x, y + 5, 13, 13);
        g.DrawString(title, titleFont, dark, new RectangleF(x + 24, y, areaWidth - 24, 20));
        g.DrawString(value, valueFont, muted, new RectangleF(x + 24, y + 20, areaWidth - 24, 20));
    }
}



public sealed class CourseControl : UserControl
{
    private const int FormWidth = 300;
    private static readonly string[] AllowedCourseRooms = ["1008", "1401A", "1501B", "60312"];

    private readonly AppSession _session;
    private readonly ComboBox _semester = new() { Width = FormWidth, DropDownStyle = ComboBoxStyle.DropDown };
    private readonly DateTimePicker _semesterStart = new()
    {
        Width = FormWidth,
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "yyyy/MM/dd"
    };
    private readonly DateTimePicker _semesterEnd = new()
    {
        Width = FormWidth,
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "yyyy/MM/dd"
    };
    private readonly DateTimePicker _referenceDate = new()
    {
        Width = 144,
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "yyyy/MM/dd"
    };
    private readonly DateTimePicker _referenceDateLeft = new()
    {
        Width = FormWidth,
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "yyyy/MM/dd"
    };

    private readonly TextBox _name = new() { Width = FormWidth, PlaceholderText = "例如：視窗程式設計" };
    private readonly TextBox _teacher = new() { Width = 146, PlaceholderText = "老師" };
    private readonly ComboBox _room = new() { Width = 146, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _weekday = new() { Width = 118, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _startTime = new() { Width = 66, Text = "14:10" };
    private readonly TextBox _endTime = new() { Width = 66, Text = "17:00" };
    private readonly TextBox _note = new() { Width = FormWidth, PlaceholderText = "備註，可空白" };

    private readonly Label _title = new()
    {
        AutoSize = false,
        Dock = DockStyle.Fill,
        Font = new Font("Microsoft JhengHei UI", 21, FontStyle.Bold),
        ForeColor = Color.FromArgb(15, 23, 42),
        TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(6, 0, 0, 0)
    };
    private readonly Label _weekInfo = new()
    {
        AutoSize = false,
        Dock = DockStyle.Fill,
        Font = new Font("Microsoft JhengHei UI", 10.5f, FontStyle.Bold),
        ForeColor = Color.FromArgb(67, 56, 202),
        TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(6, 0, 0, 0),
        AutoEllipsis = true
    };
    private readonly Label _status = new()
    {
        AutoSize = false,
        Dock = DockStyle.Fill,
        Font = new Font("Microsoft JhengHei UI", 10),
        ForeColor = Color.FromArgb(71, 85, 105),
        TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(12, 0, 12, 0),
        AutoEllipsis = true
    };

    private readonly CourseTimetableCanvas _timetable = new() { Dock = DockStyle.Fill, BackColor = Color.White };
    private readonly DataGridView _courseGrid = Ui.Grid();
    private readonly List<SemesterPlan> _semesterPlans = new();
    private int _selectedCourseId;
    private string _lastCourseGridKey = "";
    private bool _loading;
    private bool _syncingDatePickers;

    public CourseControl(AppSession session)
    {
        _session = session;
        Font = new Font("Microsoft JhengHei UI", 10);
        BackColor = Color.FromArgb(248, 250, 252);

        ConfigureInputs();
        _timetable.LessonClicked += lesson => BeginEditLesson(lesson.Id);
        _timetable.LessonDoubleClicked += lesson => BeginEditLesson(lesson.Id, showTip: true);
        EnsureDefaultSemesterCourses();
        LoadSemesterPlans();

        Controls.Add(BuildBody());
        UiSmooth.Enable(this);
        RefreshAll(resetDateIntoSemester: true);
    }

    private Control BuildBody()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(14),
            BackColor = Color.FromArgb(248, 250, 252)
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 104));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.Controls.Add(BuildHeader(), 0, 0);
        root.Controls.Add(BuildWorkspace(), 0, 1);
        return root;
    }

    private Control BuildHeader()
    {
        var card = SoftCard(new Padding(20, 10, 20, 10), new Padding(0, 0, 0, 12));
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            BackColor = Color.White
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 500));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        layout.Controls.Add(_title, 0, 0);
        layout.Controls.Add(_weekInfo, 0, 1);

        var tools = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 5,
            RowCount = 1,
            BackColor = Color.White,
            Padding = new Padding(0, 6, 0, 0),
            Margin = new Padding(0)
        };
        tools.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 146));
        tools.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 76));
        tools.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 76));
        tools.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 76));
        tools.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 82));
        tools.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));

        _referenceDate.Width = 138;
        _referenceDate.Dock = DockStyle.Fill;
        _referenceDate.Margin = new Padding(2, 4, 4, 0);

        var prev = HeaderButton("上週", Color.FromArgb(241, 245, 249), Color.FromArgb(30, 41, 59), 72);
        var today = HeaderButton("今天", Color.FromArgb(219, 234, 254), Color.FromArgb(30, 64, 175), 72);
        var next = HeaderButton("下週", Color.FromArgb(241, 245, 249), Color.FromArgb(30, 41, 59), 72);
        var apply = HeaderButton("套用", Color.FromArgb(59, 130, 246), Color.White, 78);

        prev.Click += (_, _) => SetReferenceDate(_referenceDate.Value.Date.AddDays(-7), refresh: true);
        today.Click += (_, _) => SetReferenceDate(DateTime.Today, refresh: true);
        next.Click += (_, _) => SetReferenceDate(_referenceDate.Value.Date.AddDays(7), refresh: true);
        apply.Click += (_, _) => ApplySemesterFromInputs();

        tools.Controls.Add(_referenceDate, 0, 0);
        tools.Controls.Add(prev, 1, 0);
        tools.Controls.Add(today, 2, 0);
        tools.Controls.Add(next, 3, 0);
        tools.Controls.Add(apply, 4, 0);

        layout.Controls.Add(tools, 1, 0);
        layout.SetRowSpan(tools, 2);
        card.Controls.Add(layout);
        return card;
    }

    private Control BuildWorkspace()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.FromArgb(248, 250, 252)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 348));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var left = BuildLeftPanel();
        left.Margin = new Padding(0, 0, 14, 0);
        layout.Controls.Add(left, 0, 0);
        layout.Controls.Add(BuildRightPanel(), 1, 0);
        return layout;
    }

    private Control BuildLeftPanel()
    {
        var card = SoftCard(new Padding(14), new Padding(0));
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.White };
        var content = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Color.White,
            Padding = new Padding(0),
            Width = FormWidth
        };

        content.Controls.Add(SectionTitle("學期與週別", "用上方按鈕切換週次；左邊可調整學期。", FormWidth));
        content.Controls.Add(Field("學期", _semester, 76));
        content.Controls.Add(Field("開始", _semesterStart, 76));
        content.Controls.Add(Field("結束", _semesterEnd, 76));
        content.Controls.Add(Field("查看日期", _referenceDateLeft, 76));
        content.Controls.Add(BuildQuickSemesterButtons());

        content.Controls.Add(SectionTitle("新增 / 編輯課程", "點課程卡後，資料會帶入左側。", FormWidth));
        content.Controls.Add(Field("課程名稱", _name, 80));
        content.Controls.Add(TwoColumnField("老師 / 教室", _teacher, _room));
        content.Controls.Add(TwoColumnField("星期 / 時間", _weekday, TimeRow()));
        content.Controls.Add(Field("備註", _note, 80));
        content.Controls.Add(BuildActionButtons());
        content.Controls.Add(BuildHelpBox());

        scroll.Controls.Add(content);
        card.Controls.Add(scroll);
        return card;
    }

    private Control BuildQuickSemesterButtons()
    {
        var quick = new TableLayoutPanel
        {
            Width = FormWidth,
            Height = 48,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.White,
            Margin = new Padding(0, 0, 0, 14)
        };
        quick.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        quick.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        var junior = SecondarySmallButton("大三下");
        var senior = SecondarySmallButton("大四上");
        junior.Click += (_, _) => SelectSemesterByName("大三下");
        senior.Click += (_, _) => SelectSemesterByName("大四上");
        quick.Controls.Add(junior, 0, 0);
        quick.Controls.Add(senior, 1, 0);
        return quick;
    }

    private Control BuildRightPanel()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.FromArgb(248, 250, 252),
            Padding = new Padding(0)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var statusCard = SoftCard(new Padding(0), new Padding(0, 0, 0, 6));
        _status.Padding = new Padding(14, 0, 14, 0);
        statusCard.Controls.Add(_status);
        layout.Controls.Add(statusCard, 0, 0);

        var timetableCard = SoftCard(new Padding(12, 10, 12, 12), new Padding(0));
        timetableCard.Controls.Add(_timetable);
        layout.Controls.Add(timetableCard, 0, 1);

        return layout;
    }

    private void ConfigureInputs()
    {
        _weekday.Items.AddRange(new object[] { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday" });
        _weekday.SelectedIndex = 2;
        _room.Items.AddRange(new object[] { "1008", "1401A", "1501B", "60312" });
        _room.SelectedItem = "1008";

        _referenceDate.Value = new DateTime(2026, 6, 15);
        _referenceDateLeft.Value = _referenceDate.Value;
        _semesterStart.Value = new DateTime(2026, 2, 24);
        _semesterEnd.Value = new DateTime(2026, 6, 26);

        _semester.SelectedIndexChanged += (_, _) =>
        {
            if (_loading) return;
            if (_semester.SelectedItem is SemesterPlan plan)
            {
                _semesterStart.Value = plan.Start;
                _semesterEnd.Value = plan.End;
                MoveReferenceDateIntoSemester(plan);
                RefreshAll(resetDateIntoSemester: false);
            }
        };
        _semesterStart.ValueChanged += (_, _) => { if (!_loading) RefreshAll(resetDateIntoSemester: false); };
        _semesterEnd.ValueChanged += (_, _) => { if (!_loading) RefreshAll(resetDateIntoSemester: false); };
        _referenceDate.ValueChanged += (_, _) =>
        {
            if (_syncingDatePickers) return;
            _syncingDatePickers = true;
            try { _referenceDateLeft.Value = _referenceDate.Value.Date; }
            finally { _syncingDatePickers = false; }
            if (!_loading) RefreshAll(resetDateIntoSemester: false);
        };
        _referenceDateLeft.ValueChanged += (_, _) =>
        {
            if (_syncingDatePickers) return;
            SetReferenceDate(_referenceDateLeft.Value.Date, refresh: !_loading);
        };
    }

    private Control BuildActionButtons()
    {
        var buttons = new TableLayoutPanel
        {
            Width = FormWidth,
            Height = 104,
            ColumnCount = 2,
            RowCount = 2,
            BackColor = Color.White,
            Margin = new Padding(0, 4, 0, 14)
        };
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        buttons.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        buttons.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        var add = PrimaryActionButton("＋ 新增課程");
        var update = PrimaryActionButton("儲存修改");
        update.BackColor = Color.FromArgb(16, 185, 129);
        var delete = SecondaryActionButton("刪除選取");
        var clear = SecondaryActionButton("清空輸入");
        add.Click += (_, _) => AddCourse();
        update.Click += (_, _) => UpdateSelectedCourse();
        delete.Click += (_, _) => DeleteSelectedCourse();
        clear.Click += (_, _) => ClearCourseInputs();

        buttons.Controls.Add(add, 0, 0);
        buttons.Controls.Add(update, 1, 0);
        buttons.Controls.Add(delete, 0, 1);
        buttons.Controls.Add(clear, 1, 1);
        return buttons;
    }

    private Control BuildHelpBox()
    {
        return new Label
        {
            Width = FormWidth,
            Height = 112,
            Margin = new Padding(0),
            Padding = new Padding(12),
            BackColor = Color.FromArgb(239, 246, 255),
            ForeColor = Color.FromArgb(71, 85, 105),
            Font = new Font("Microsoft JhengHei UI", 9.2f),
            Text = "怎麼用：\n1. 上方按「上週／今天／下週」切換週次。\n2. 點課程卡後，可在左側修改並儲存。"
        };
    }

    private Control TimeRow()
    {
        var row = new FlowLayoutPanel { Width = 176, Height = 34, WrapContents = false, BackColor = Color.White, Margin = new Padding(0) };
        _startTime.Margin = new Padding(0, 0, 3, 0);
        _endTime.Margin = new Padding(3, 0, 0, 0);
        row.Controls.Add(_startTime);
        row.Controls.Add(new Label { Text = "～", Width = 18, Height = 30, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.FromArgb(71, 85, 105) });
        row.Controls.Add(_endTime);
        return row;
    }

    private void RefreshAll(bool resetDateIntoSemester)
    {
        if (_loading) return;
        _loading = true;
        try
        {
            var plan = SelectedPlan();
            if (resetDateIntoSemester) MoveReferenceDateIntoSemester(plan);
            var all = LoadAllLessons();
            var semesterLessons = DeduplicateLessons(all.Where(x => BelongsToSemester(x, plan))).OrderBy(x => x.DayIndex).ThenBy(x => x.StartMinutes).ToList();
            var inSemester = IsInsideSemester(_referenceDate.Value.Date, plan);
            var visibleLessons = inSemester ? semesterLessons.Where(x => x.DayIndex is >= 1 and <= 5).ToList() : new List<CourseLesson>();

            _title.Text = $"{plan.Name} 課表";
            _weekInfo.Text = BuildWeekInfo(plan, _referenceDate.Value.Date, semesterLessons.Count);
            _status.Text = inSemester
                ? $"顯示週：{WeekRangeText(_referenceDate.Value.Date)}｜第 {SemesterWeek(plan, _referenceDate.Value.Date)} 週｜點課程卡可編輯"
                : $"{_referenceDate.Value:yyyy/MM/dd} 不在 {plan.Name} 區間內，課表已清空。";

            _timetable.SemesterName = plan.Name;
            _timetable.ReferenceDate = _referenceDate.Value.Date;
            _timetable.SemesterStart = plan.Start;
            _timetable.SemesterEnd = plan.End;
            _timetable.Lessons = visibleLessons;
            _timetable.SelectedLessonId = _selectedCourseId;
            _timetable.EmptyMessage = inSemester ? "這個學期目前沒有星期一到五的課程。" : "目前日期超出學期範圍，課表已清空。";
            _timetable.Invalidate();

            var gridKey = string.Join("|", semesterLessons.Select(x => $"{x.Id}:{x.Name}:{x.DayIndex}:{x.Start}:{x.End}:{x.Room}:{x.Teacher}:{x.Note}"));
            if (_courseGrid.DataSource == null || gridKey != _lastCourseGridKey)
            {
                _lastCourseGridKey = gridKey;
                UiSmooth.Run(_courseGrid, () =>
                {
                    _courseGrid.DataSource = BuildCourseTable(semesterLessons);
                    FormatCourseGrid();
                });
            }
        }
        finally
        {
            _loading = false;
        }
    }

    private void SetReferenceDate(DateTime date, bool refresh)
    {
        _syncingDatePickers = true;
        try
        {
            _referenceDate.Value = date.Date;
            _referenceDateLeft.Value = date.Date;
        }
        finally
        {
            _syncingDatePickers = false;
        }
        if (refresh) RefreshAll(resetDateIntoSemester: false);
    }

    private void MoveReferenceDateIntoSemester(SemesterPlan plan)
    {
        var today = DateTime.Today;
        var target = today >= plan.Start && today <= plan.End ? today : plan.Start;
        SetReferenceDate(target, refresh: false);
    }

    private void AddCourse()
    {
        var plan = SelectedPlan();
        var courseName = _name.Text.Trim();
        if (string.IsNullOrWhiteSpace(courseName))
        {
            MessageBox.Show("課程名稱不可空白。", "無法新增", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        var startText = NormalizeCourseStartTimeText(_startTime.Text);
        var endText = NormalizeTimeText(_endTime.Text);
        if (!TryParseTime(startText, out var start) || !TryParseTime(endText, out var end))
        {
            MessageBox.Show("請輸入正確時間，例如 14:10。", "時間格式錯誤", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (start >= end)
        {
            MessageBox.Show("開始時間不可晚於或等於結束時間。", "時間錯誤", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _startTime.Text = startText;
        _endTime.Text = endText;
        var note = ComposeNoteWithSemester(_note.Text.Trim(), plan);
        CourseService.Add(_session, courseName, _teacher.Text.Trim(), _room.Text.Trim(), _weekday.Text, startText, endText, note);
        _selectedCourseId = 0;
        ClearCourseInputs(keepSemester: true);
        LoadSemesterPlans(keepCurrent: true);
        RefreshAll(resetDateIntoSemester: false);
    }

    private void DeleteSelectedCourse()
    {
        var id = _selectedCourseId;
        if (id <= 0 && _courseGrid.CurrentRow != null && !_courseGrid.CurrentRow.IsNewRow)
        {
            var idText = _courseGrid.CurrentRow.Cells["編號"].Value?.ToString() ?? "";
            int.TryParse(idText, out id);
        }
        if (id <= 0)
        {
            MessageBox.Show("請先點選右側課程卡或下方課程清單。", "尚未選取課程", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (MessageBox.Show("確定刪除這門課？", "確認刪除", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        CourseService.Delete(id);
        _selectedCourseId = 0;
        ClearCourseInputs(keepSemester: true);
        RefreshAll(resetDateIntoSemester: false);
    }

    private void FillCourseInputsFromGrid()
    {
        if (_loading || _courseGrid.CurrentRow == null || _courseGrid.CurrentRow.IsNewRow) return;
        var row = _courseGrid.CurrentRow;
        var id = SafeInt(row.Cells["編號"].Value ?? 0);
        _selectedCourseId = id;
        if (_courseGrid.Columns.Contains("課程")) _name.Text = row.Cells["課程"].Value?.ToString() ?? "";
        if (_courseGrid.Columns.Contains("老師")) _teacher.Text = row.Cells["老師"].Value?.ToString() ?? "";
        if (_courseGrid.Columns.Contains("教室"))
        {
            var room = row.Cells["教室"].Value?.ToString() ?? "";
            _room.SelectedItem = AllowedCourseRooms.Any(x => string.Equals(x, room, StringComparison.OrdinalIgnoreCase)) ? room : "1008";
        }
        if (_courseGrid.Columns.Contains("星期"))
        {
            var dayText = row.Cells["星期"].Value?.ToString() ?? "";
            var english = DayEnglish(DayIndex(dayText));
            if (_weekday.Items.Contains(english)) _weekday.SelectedItem = english;
        }
        if (_courseGrid.Columns.Contains("時間"))
        {
            var time = row.Cells["時間"].Value?.ToString() ?? "";
            var parts = time.Split('–', '-');
            if (parts.Length >= 2)
            {
                _startTime.Text = parts[0].Trim();
                _endTime.Text = parts[1].Trim();
            }
        }
        if (_courseGrid.Columns.Contains("備註")) _note.Text = row.Cells["備註"].Value?.ToString() ?? "";
        _timetable.SelectedLessonId = _selectedCourseId;
        _timetable.Invalidate();
    }

    private void BeginEditLesson(int lessonId, bool showTip = false)
    {
        if (lessonId <= 0) return;
        _selectedCourseId = lessonId;
        SelectCourseRowById(lessonId);
        var lesson = LoadAllLessons().FirstOrDefault(x => x.Id == lessonId);
        if (lesson != null) FillCourseInputsFromLesson(lesson);
        _timetable.SelectedLessonId = lessonId;
        _timetable.Invalidate();
        if (showTip) MessageBox.Show("已帶入左側欄位，修改後按「儲存修改」。", "編輯課程", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void SelectCourseRowById(int lessonId)
    {
        if (_courseGrid.Columns.Count == 0 || !_courseGrid.Columns.Contains("編號")) return;
        foreach (DataGridViewRow row in _courseGrid.Rows)
        {
            if (row.IsNewRow) continue;
            if (SafeInt(row.Cells["編號"].Value ?? 0) != lessonId) continue;
            var visibleColumn = _courseGrid.Columns.Cast<DataGridViewColumn>().FirstOrDefault(c => c.Visible);
            if (visibleColumn != null) _courseGrid.CurrentCell = row.Cells[visibleColumn.Index];
            row.Selected = true;
            break;
        }
    }

    private void FillCourseInputsFromLesson(CourseLesson lesson)
    {
        _name.Text = lesson.Name;
        _teacher.Text = lesson.Teacher;
        _room.SelectedItem = AllowedCourseRooms.Any(x => string.Equals(x, lesson.Room, StringComparison.OrdinalIgnoreCase)) ? lesson.Room : "1008";
        var english = DayEnglish(lesson.DayIndex);
        if (_weekday.Items.Contains(english)) _weekday.SelectedItem = english;
        _startTime.Text = NormalizeTimeText(lesson.Start);
        _endTime.Text = NormalizeTimeText(lesson.End);
        _note.Text = StripSemesterTag(lesson.RawNote);
    }

    private void UpdateSelectedCourse()
    {
        if (_selectedCourseId <= 0)
        {
            MessageBox.Show("請先點選右側課程卡或下方課程清單，再按儲存修改。", "尚未選取課程", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (!QueryService.CanEdit(_session))
        {
            MessageBox.Show(QueryService.ReadOnlyMessage, "目前無法修改", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        var plan = SelectedPlan();
        var courseName = _name.Text.Trim();
        if (string.IsNullOrWhiteSpace(courseName))
        {
            MessageBox.Show("課程名稱不可空白。", "無法修改", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        var startText = NormalizeCourseStartTimeText(_startTime.Text);
        var endText = NormalizeTimeText(_endTime.Text);
        if (!TryParseTime(startText, out var start) || !TryParseTime(endText, out var end))
        {
            MessageBox.Show("請輸入正確時間，例如 14:10。", "時間格式錯誤", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (start >= end)
        {
            MessageBox.Show("開始時間不可晚於或等於結束時間。", "時間錯誤", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        _startTime.Text = startText;
        _endTime.Text = endText;
        var note = ComposeNoteWithSemester(_note.Text.Trim(), plan);
        DatabaseHelper.ExecuteNonQuery(
            "UPDATE Courses SET CourseName=@n, Teacher=@t, Classroom=@r, Weekday=@w, StartTime=@s, EndTime=@e, Note=@note WHERE CourseId=@id",
            DatabaseHelper.P("@id", _selectedCourseId, "@n", courseName, "@t", _teacher.Text.Trim(), "@r", _room.Text.Trim(), "@w", _weekday.Text, "@s", startText, "@e", endText, "@note", note));
        LoadSemesterPlans(keepCurrent: true);
        RefreshAll(resetDateIntoSemester: false);
        BeginEditLesson(_selectedCourseId);
    }

    private void ClearCourseInputs(bool keepSemester = false)
    {
        _selectedCourseId = 0;
        _name.Clear();
        _teacher.Clear();
        _room.SelectedItem = "1008";
        _weekday.SelectedIndex = 2;
        _startTime.Text = "14:10";
        _endTime.Text = "17:00";
        _note.Clear();
        _timetable.SelectedLessonId = 0;
        _timetable.Invalidate();
        if (!keepSemester) SelectSemesterByName("大三下");
    }

    private void ApplySemesterFromInputs()
    {
        var name = CleanSemesterName(_semester.Text);
        if (string.IsNullOrWhiteSpace(name)) name = "自訂學期";
        var start = _semesterStart.Value.Date;
        var end = _semesterEnd.Value.Date;
        if (start > end)
        {
            MessageBox.Show("學期開始日不可晚於結束日。", "學期日期錯誤", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var plan = new SemesterPlan(name, start, end, false);
        var oldLoading = _loading;
        _loading = true;
        try
        {
            if (_semesterPlans.All(x => !SameSemester(x, plan)))
            {
                _semesterPlans.Add(plan);
                _semester.Items.Add(plan);
            }
            var existing = _semesterPlans.FirstOrDefault(x => SameSemester(x, plan)) ?? plan;
            _semester.SelectedItem = existing;
            _semester.Text = existing.ToString();
            MoveReferenceDateIntoSemester(existing);
        }
        finally
        {
            _loading = oldLoading;
        }
        RefreshAll(resetDateIntoSemester: false);
    }

    private void SelectSemesterByName(string name)
    {
        var plan = _semesterPlans.FirstOrDefault(x => x.Name == name);
        if (plan == null) return;

        var oldLoading = _loading;
        _loading = true;
        try
        {
            _semester.SelectedItem = plan;
            _semester.Text = plan.ToString();
            _semesterStart.Value = plan.Start;
            _semesterEnd.Value = plan.End;
            MoveReferenceDateIntoSemester(plan);
            _lastCourseGridKey = "";
        }
        finally
        {
            _loading = oldLoading;
        }
        RefreshAll(resetDateIntoSemester: false);
    }

    private void LoadSemesterPlans(bool keepCurrent = false)
    {
        var current = keepCurrent ? SelectedPlanOrNull() : null;
        _semesterPlans.Clear();
        _semesterPlans.Add(new SemesterPlan("大三下", new DateTime(2026, 2, 24), new DateTime(2026, 6, 26), true));
        _semesterPlans.Add(new SemesterPlan("大四上", new DateTime(2026, 9, 7), new DateTime(2027, 1, 11), true));

        foreach (var lesson in LoadAllLessons())
        {
            if (TryParseSemesterFromNote(lesson.RawNote, out var plan) && _semesterPlans.All(x => !SameSemester(x, plan)))
            {
                _semesterPlans.Add(plan);
            }
        }

        _loading = true;
        try
        {
            _semester.DisplayMember = nameof(SemesterPlan.Name);
            _semester.Items.Clear();
            foreach (var plan in _semesterPlans) _semester.Items.Add(plan);
            var selected = current != null ? _semesterPlans.FirstOrDefault(x => SameSemester(x, current)) : null;
            selected ??= _semesterPlans.FirstOrDefault(x => x.Name == "大三下") ?? _semesterPlans.First();
            _semester.SelectedItem = selected;
            _semesterStart.Value = selected.Start;
            _semesterEnd.Value = selected.End;
            _semester.Text = selected.ToString();
        }
        finally
        {
            _loading = false;
        }
    }

    private List<CourseLesson> LoadAllLessons()
    {
        var table = CourseService.GetCourses(_session);
        var result = new List<CourseLesson>();
        foreach (DataRow row in table.Rows)
        {
            result.Add(CourseLessonFromRow(row));
        }
        return result;
    }

    private bool BelongsToSemester(CourseLesson lesson, SemesterPlan plan)
    {
        if (TryParseSemesterFromNote(lesson.RawNote, out var notePlan)) return SameSemester(notePlan, plan);
        return plan.Name == "大三下";
    }

    private void EnsureDefaultSemesterCourses()
    {
        try
        {
            var existing = CourseService.GetCourses(_session);
            var junior = new SemesterPlan("大三下", new DateTime(2026, 2, 24), new DateTime(2026, 6, 26), true);
            var senior = new SemesterPlan("大四上", new DateTime(2026, 9, 7), new DateTime(2027, 1, 11), true);

            CleanupOldJuniorDemoCourses(existing, junior);
            existing = CourseService.GetCourses(_session);
            CleanupOverlappingDuplicateCourses(existing, junior);
            CleanupOverlappingDuplicateCourses(existing, senior);
            existing = CourseService.GetCourses(_session);

            var juniorDefaults = new[]
            {
                new CourseSeed("作業系統", "林老師", "1401A", "Monday", "09:10", "12:00", "核心觀念與期末複習"),
                new CourseSeed("資料結構", "李老師", "1501B", "Tuesday", "13:10", "15:00", "演算法基礎"),
                new CourseSeed("機率統計", "陳老師", "60312", "Wednesday", "10:10", "12:00", "考前題型整理"),
                new CourseSeed("視窗程式設計", "陳崑老師", "1008", "Wednesday", "14:10", "17:00", "期末視窗程式專案"),
                new CourseSeed("資料庫系統", "黃老師", "1401A", "Thursday", "09:10", "11:00", "SQL 與 ER Model"),
                new CourseSeed("軟體工程", "周老師", "1501B", "Thursday", "13:10", "15:00", "團隊專案管理"),
                new CourseSeed("英文簡報", "Kenny", "60312", "Friday", "10:10", "12:00", "上台表達練習"),
                new CourseSeed("專題實作", "指導教授", "1008", "Friday", "14:10", "17:00", "期末展示準備")
            };

            var seniorDefaults = new[]
            {
                new CourseSeed("嵌入式系統", "吳老師", "1401A", "Monday", "10:10", "12:00", "硬體與韌體整合"),
                new CourseSeed("人工智慧", "張老師", "1501B", "Tuesday", "09:10", "12:00", "模型與應用"),
                new CourseSeed("雲端服務實務", "林老師", "60312", "Tuesday", "14:10", "16:00", "部署與維運"),
                new CourseSeed("編譯器設計", "陳老師", "1008", "Wednesday", "13:10", "15:00", "語法分析與最佳化"),
                new CourseSeed("網路安全", "許老師", "1401A", "Thursday", "10:10", "12:00", "攻防與防護"),
                new CourseSeed("專題研究", "指導教授", "1501B", "Thursday", "14:10", "17:00", "畢業專題進度"),
                new CourseSeed("資料探勘", "黃老師", "60312", "Friday", "09:10", "11:00", "資料分析實作"),
                new CourseSeed("職涯與面試", "業師", "1008", "Friday", "13:10", "15:00", "履歷與面試準備")
            };

            SeedCourses(existing, junior, juniorDefaults);
            existing = CourseService.GetCourses(_session);
            SeedCourses(existing, senior, seniorDefaults);

            // 前幾版 Demo 課表曾經留下同一門課差 10 分鐘、不同教室的舊資料。
            // 這裡實際清掉資料庫裡的重疊重複課程，避免課表同一門課畫成兩張卡片。
            existing = CourseService.GetCourses(_session);
            CleanupOverlappingDuplicateCourses(existing, junior);
            CleanupOverlappingDuplicateCourses(existing, senior);
        }
        catch
        {
            // 預設課表只是 Demo 便利資料，資料庫暫時不可用時不影響頁面開啟。
        }
    }

    private void CleanupOldJuniorDemoCourses(DataTable existing, SemesterPlan junior)
    {
        var expected = new Dictionary<string, (string Teacher, string Room, int Day, string Start, string End)>
        {
            ["作業系統"] = ("林老師", "1401A", 1, "09:10", "12:00"),
            ["資料結構"] = ("李老師", "1501B", 2, "13:10", "15:00"),
            ["機率統計"] = ("陳老師", "60312", 3, "10:10", "12:00"),
            ["視窗程式設計"] = ("陳崑老師", "1008", 3, "14:10", "17:00"),
            ["資料庫系統"] = ("黃老師", "1401A", 4, "09:10", "11:00"),
            ["軟體工程"] = ("周老師", "1501B", 4, "13:10", "15:00"),
            ["英文簡報"] = ("Kenny", "60312", 5, "10:10", "12:00"),
            ["專題實作"] = ("指導教授", "1008", 5, "14:10", "17:00")
        };

        foreach (DataRow row in existing.Rows)
        {
            var name = Cell(row, "課程");
            var teacher = Cell(row, "老師");
            var room = Cell(row, "教室");
            var rawNote = Cell(row, "備註");
            var sameSemester = TryParseSemesterFromNote(rawNote, out var plan) ? SameSemester(plan, junior) : true;
            if (!sameSemester || !expected.TryGetValue(name, out var target)) continue;

            var isOutdatedDemo = teacher != target.Teacher
                || room != target.Room
                || DayIndex(Cell(row, "星期")) != target.Day
                || NormalizeTimeText(Cell(row, "開始")) != target.Start
                || NormalizeTimeText(Cell(row, "結束")) != target.End;

            if (!isOutdatedDemo) continue;
            var id = SafeInt(Cell(row, "編號"));
            if (id > 0) CourseService.Delete(id);
        }
    }

    private void CleanupOverlappingDuplicateCourses(DataTable existing, SemesterPlan plan)
    {
        var lessons = new List<CourseLesson>();
        foreach (DataRow row in existing.Rows)
        {
            var lesson = CourseLessonFromRow(row);
            if (!BelongsToSemester(lesson, plan)) continue;
            lessons.Add(lesson);
        }

        foreach (var id in FindDuplicateCourseIds(lessons))
        {
            if (id > 0) CourseService.Delete(id);
        }
    }

    private static CourseLesson CourseLessonFromRow(DataRow row)
    {
        var lesson = new CourseLesson
        {
            Id = SafeInt(Cell(row, "編號")),
            Name = Cell(row, "課程"),
            Teacher = Cell(row, "老師"),
            Room = Cell(row, "教室"),
            Weekday = Cell(row, "星期"),
            Start = Cell(row, "開始"),
            End = Cell(row, "結束"),
            RawNote = Cell(row, "備註")
        };
        lesson.DayIndex = DayIndex(lesson.Weekday);
        lesson.StartMinutes = TimeMinutesOrDefault(lesson.Start, 9 * 60);
        lesson.EndMinutes = TimeMinutesOrDefault(lesson.End, lesson.StartMinutes + 60);
        lesson.Note = StripSemesterTag(lesson.RawNote);
        return lesson;
    }

    private void SeedCourses(DataTable existing, SemesterPlan plan, IEnumerable<CourseSeed> seeds)
    {
        foreach (var seed in seeds)
        {
            if (CourseExists(existing, seed.Name, seed.Weekday, seed.Start, seed.End, plan)) continue;
            CourseService.Add(_session, seed.Name, seed.Teacher, seed.Room, seed.Weekday, seed.Start, seed.End, ComposeNoteWithSemester(seed.Note, plan));
        }
    }

    private static bool CourseExists(DataTable table, string name, string weekday, string start, string end, SemesterPlan plan)
    {
        var seedDay = DayIndex(weekday);
        var seedStart = TimeMinutesOrDefault(start, 9 * 60);
        var seedEnd = TimeMinutesOrDefault(end, seedStart + 60);
        var seedName = NormalizeCourseKey(name);

        foreach (DataRow row in table.Rows)
        {
            if (NormalizeCourseKey(Cell(row, "課程")) != seedName) continue;
            if (DayIndex(Cell(row, "星期")) != seedDay) continue;

            var rawNote = Cell(row, "備註");
            var sameSemester = TryParseSemesterFromNote(rawNote, out var notePlan)
                ? SameSemester(notePlan, plan)
                : plan.Name == "大三下";
            if (!sameSemester) continue;

            var rowStart = TimeMinutesOrDefault(Cell(row, "開始"), seedStart);
            var rowEnd = TimeMinutesOrDefault(Cell(row, "結束"), seedEnd);
            var exactTime = NormalizeTimeText(Cell(row, "開始")) == NormalizeTimeText(start)
                && NormalizeTimeText(Cell(row, "結束")) == NormalizeTimeText(end);

            // 若已經有新版允許教室的同名同日重疊課程，就不要再補一筆；
            // 若只有舊版非允許教室資料，會先補新版，再由 CleanupOverlappingDuplicateCourses 刪掉舊版。
            if (exactTime || (IsAllowedCourseRoom(Cell(row, "教室")) && TimeOverlapMinutes(rowStart, rowEnd, seedStart, seedEnd) >= 30))
            {
                return true;
            }
        }
        return false;
    }

    private SemesterPlan SelectedPlan()
    {
        if (_semester.SelectedItem is SemesterPlan plan)
        {
            return new SemesterPlan(plan.Name, _semesterStart.Value.Date, _semesterEnd.Value.Date, plan.IsDefault);
        }
        var name = CleanSemesterName(_semester.Text);
        if (string.IsNullOrWhiteSpace(name)) name = "自訂學期";
        return new SemesterPlan(name, _semesterStart.Value.Date, _semesterEnd.Value.Date, false);
    }

    private SemesterPlan? SelectedPlanOrNull()
    {
        try { return SelectedPlan(); }
        catch { return null; }
    }

    private static List<CourseLesson> DeduplicateLessons(IEnumerable<CourseLesson> lessons)
    {
        var result = new List<CourseLesson>();
        foreach (var lesson in lessons
            .Where(x => x.EndMinutes > x.StartMinutes)
            .OrderBy(x => x.DayIndex)
            .ThenBy(x => x.StartMinutes)
            .ThenBy(x => x.EndMinutes)
            .ThenBy(x => x.Name)
            .ThenByDescending(x => PreferredLessonScore(x))
            .ThenByDescending(x => x.Id))
        {
            var duplicateIndex = result.FindIndex(x => IsDuplicateCourseCandidate(x, lesson));
            if (duplicateIndex < 0)
            {
                result.Add(lesson);
                continue;
            }

            if (ShouldPreferLesson(lesson, result[duplicateIndex]))
            {
                result[duplicateIndex] = lesson;
            }
        }

        return result
            .OrderBy(x => x.DayIndex)
            .ThenBy(x => x.StartMinutes)
            .ThenBy(x => x.EndMinutes)
            .ThenBy(x => x.Name)
            .ToList();
    }

    private static List<int> FindDuplicateCourseIds(IEnumerable<CourseLesson> lessons)
    {
        var keepers = new List<CourseLesson>();
        var deleteIds = new HashSet<int>();

        foreach (var lesson in lessons
            .Where(x => x.Id > 0 && x.EndMinutes > x.StartMinutes)
            .OrderBy(x => x.DayIndex)
            .ThenBy(x => x.StartMinutes)
            .ThenBy(x => x.EndMinutes)
            .ThenBy(x => x.Name)
            .ThenByDescending(x => PreferredLessonScore(x))
            .ThenByDescending(x => x.Id))
        {
            var duplicateIndex = keepers.FindIndex(x => IsDuplicateCourseCandidate(x, lesson));
            if (duplicateIndex < 0)
            {
                keepers.Add(lesson);
                continue;
            }

            var currentKeeper = keepers[duplicateIndex];
            if (ShouldPreferLesson(lesson, currentKeeper))
            {
                deleteIds.Add(currentKeeper.Id);
                keepers[duplicateIndex] = lesson;
            }
            else
            {
                deleteIds.Add(lesson.Id);
            }
        }

        return deleteIds.ToList();
    }

    private static bool IsDuplicateCourseCandidate(CourseLesson a, CourseLesson b)
    {
        if (a.DayIndex != b.DayIndex) return false;
        if (NormalizeCourseKey(a.Name) != NormalizeCourseKey(b.Name)) return false;
        if (TimeOverlapMinutes(a.StartMinutes, a.EndMinutes, b.StartMinutes, b.EndMinutes) < 30) return false;

        var aTeacher = (a.Teacher ?? "").Trim();
        var bTeacher = (b.Teacher ?? "").Trim();
        return string.IsNullOrWhiteSpace(aTeacher)
            || string.IsNullOrWhiteSpace(bTeacher)
            || string.Equals(aTeacher, bTeacher, StringComparison.OrdinalIgnoreCase);
    }

    private static bool ShouldPreferLesson(CourseLesson candidate, CourseLesson current)
    {
        var candidateScore = PreferredLessonScore(candidate);
        var currentScore = PreferredLessonScore(current);
        if (candidateScore != currentScore) return candidateScore > currentScore;
        return candidate.Id > current.Id;
    }

    private static int PreferredLessonScore(CourseLesson lesson)
    {
        var score = 0;
        if (IsAllowedCourseRoom(lesson.Room)) score += 1000;
        if (TryParseSemesterFromNote(lesson.RawNote, out _)) score += 120;
        if (lesson.StartMinutes % 60 == 10) score += 40;
        if (lesson.EndMinutes % 60 == 0) score += 20;
        if (!string.IsNullOrWhiteSpace(lesson.Teacher)) score += 10;
        if (!string.IsNullOrWhiteSpace(StripSemesterTag(lesson.RawNote))) score += 5;
        score += Math.Min(4, Math.Max(0, lesson.EndMinutes - lesson.StartMinutes) / 60);
        return score;
    }

    private static int TimeOverlapMinutes(int startA, int endA, int startB, int endB)
    {
        return Math.Max(0, Math.Min(endA, endB) - Math.Max(startA, startB));
    }

    private static string NormalizeCourseKey(string text)
    {
        return Regex.Replace(text ?? "", @"\s+", "").Trim().ToLowerInvariant();
    }

    private static bool IsAllowedCourseRoom(string room)
    {
        return AllowedCourseRooms.Any(x => string.Equals(x, room?.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    private static DataTable BuildCourseTable(List<CourseLesson> lessons)
    {
        var table = new DataTable();
        table.Columns.Add("編號");
        table.Columns.Add("星期");
        table.Columns.Add("時間");
        table.Columns.Add("課程");
        table.Columns.Add("老師");
        table.Columns.Add("教室");
        table.Columns.Add("備註");
        foreach (var lesson in lessons)
        {
            table.Rows.Add(
                lesson.Id,
                DayLabel(lesson.DayIndex),
                $"{NormalizeTimeText(lesson.Start)}–{NormalizeTimeText(lesson.End)}",
                lesson.Name,
                lesson.Teacher,
                lesson.Room,
                lesson.Note);
        }
        return table;
    }

    private void FormatCourseGrid()
    {
        if (_courseGrid.Columns.Count == 0) return;
        _courseGrid.EnableHeadersVisualStyles = false;
        _courseGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(219, 234, 254);
        _courseGrid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(15, 23, 42);
        _courseGrid.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft JhengHei UI", 10.5f, FontStyle.Bold);
        _courseGrid.ColumnHeadersHeight = 36;
        _courseGrid.DefaultCellStyle.Font = new Font("Microsoft JhengHei UI", 10.2f);
        _courseGrid.DefaultCellStyle.Padding = new Padding(8, 4, 8, 4);
        _courseGrid.RowTemplate.Height = 34;
        _courseGrid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
        _courseGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        _courseGrid.ScrollBars = ScrollBars.Vertical;
        _courseGrid.GridColor = Color.FromArgb(226, 232, 240);
        _courseGrid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);

        if (_courseGrid.Columns.Contains("編號")) _courseGrid.Columns["編號"].Visible = false;
        SetColumn("星期", 92, DataGridViewAutoSizeColumnMode.None);
        SetColumn("時間", 136, DataGridViewAutoSizeColumnMode.None);
        SetColumn("課程", 260, DataGridViewAutoSizeColumnMode.None);
        SetColumn("老師", 112, DataGridViewAutoSizeColumnMode.None);
        SetColumn("教室", 88, DataGridViewAutoSizeColumnMode.None);
        SetColumn("備註", 320, DataGridViewAutoSizeColumnMode.Fill);

        foreach (DataGridViewRow row in _courseGrid.Rows)
        {
            if (row.IsNewRow) continue;
            var day = row.Cells["星期"].Value?.ToString() ?? "";
            var color = DaySoftColor(DayIndex(day));
            row.DefaultCellStyle.BackColor = color;
            row.DefaultCellStyle.SelectionBackColor = Color.FromArgb(191, 219, 254);
            row.DefaultCellStyle.SelectionForeColor = Color.FromArgb(15, 23, 42);
            if (_courseGrid.Columns.Contains("課程")) row.Cells["課程"].Style.Font = new Font("Microsoft JhengHei UI", 10.5f, FontStyle.Bold);
            if (_courseGrid.Columns.Contains("教室")) row.Cells["教室"].Style.Font = new Font("Microsoft JhengHei UI", 10.5f, FontStyle.Bold);
        }
    }

    private void SetColumn(string name, int width, DataGridViewAutoSizeColumnMode mode)
    {
        if (!_courseGrid.Columns.Contains(name)) return;
        _courseGrid.Columns[name].AutoSizeMode = mode;
        _courseGrid.Columns[name].MinimumWidth = Math.Min(width, 80);
        if (mode == DataGridViewAutoSizeColumnMode.None) _courseGrid.Columns[name].Width = width;
    }

    private static string BuildWeekInfo(SemesterPlan plan, DateTime date, int courseCount)
    {
        if (!IsInsideSemester(date, plan))
        {
            return $"{plan.Name}｜目前日期不在學期內";
        }
        return $"第 {SemesterWeek(plan, date)} / {TotalSemesterWeeks(plan)} 週｜{plan.Start:yyyy/MM/dd} ～ {plan.End:yyyy/MM/dd}｜{courseCount} 門課";
    }

    private static int SemesterWeek(SemesterPlan plan, DateTime date)
    {
        return ((date.Date - plan.Start.Date).Days / 7) + 1;
    }

    private static int TotalSemesterWeeks(SemesterPlan plan)
    {
        return ((plan.End.Date - plan.Start.Date).Days / 7) + 1;
    }

    private static string WeekRangeText(DateTime date)
    {
        var monday = date.Date.AddDays(-(((int)date.DayOfWeek + 6) % 7));
        var friday = monday.AddDays(4);
        return $"{monday:yyyy/MM/dd} ～ {friday:yyyy/MM/dd}";
    }

    private static bool IsInsideSemester(DateTime date, SemesterPlan plan) => date.Date >= plan.Start.Date && date.Date <= plan.End.Date;

    private static string ComposeNoteWithSemester(string note, SemesterPlan plan)
    {
        var clean = StripSemesterTag(note ?? "").Trim();
        var tag = $"［學期:{plan.Name}|{plan.Start:yyyy-MM-dd}|{plan.End:yyyy-MM-dd}］";
        return string.IsNullOrWhiteSpace(clean) ? tag : $"{clean} {tag}";
    }

    private static bool TryParseSemesterFromNote(string note, out SemesterPlan plan)
    {
        plan = new SemesterPlan("", DateTime.Today, DateTime.Today, false);
        var match = Regex.Match(note ?? "", @"［學期:(?<name>[^|］]+)\|(?<start>\d{4}-\d{2}-\d{2})\|(?<end>\d{4}-\d{2}-\d{2})］");
        if (!match.Success) return false;
        if (!DateTime.TryParse(match.Groups["start"].Value, out var start)) return false;
        if (!DateTime.TryParse(match.Groups["end"].Value, out var end)) return false;
        plan = new SemesterPlan(match.Groups["name"].Value.Trim(), start.Date, end.Date, false);
        return true;
    }

    private static string StripSemesterTag(string note)
    {
        return Regex.Replace(note ?? "", @"\s*［學期:[^］]+］", "").Trim();
    }

    private static bool SameSemester(SemesterPlan a, SemesterPlan b)
    {
        return a.Name == b.Name && a.Start.Date == b.Start.Date && a.End.Date == b.End.Date;
    }

    private static string CleanSemesterName(string text)
    {
        var cleaned = Regex.Replace(text ?? "", @"\s*\d{4}/\d{2}/\d{2}.*$", "").Trim();
        cleaned = Regex.Replace(cleaned, @"\s{2,}", " ").Trim();
        return cleaned;
    }

    private static bool TryParseTime(string text, out TimeSpan time)
    {
        return TimeSpan.TryParseExact(text.Trim(), new[] { @"h\:mm", @"hh\:mm" }, CultureInfo.InvariantCulture, out time);
    }

    private static int TimeMinutesOrDefault(string text, int fallback)
    {
        return TryParseTime(text, out var t) ? (int)t.TotalMinutes : fallback;
    }

    private static string NormalizeTimeText(string text)
    {
        return TryParseTime(text, out var t) ? $"{(int)t.TotalHours:00}:{t.Minutes:00}" : text.Trim();
    }

    private static string NormalizeCourseStartTimeText(string text)
    {
        if (!TryParseTime(text, out var t)) return text.Trim();
        var hour = (int)t.TotalHours;
        var minute = t.Minutes == 0 ? 10 : t.Minutes;
        return $"{hour:00}:{minute:00}";
    }

    private static int DayIndex(string weekday)
    {
        var w = (weekday ?? "").Trim();
        return w switch
        {
            "Monday" or "Mon" or "星期一" or "週一" or "周一" => 1,
            "Tuesday" or "Tue" or "星期二" or "週二" or "周二" => 2,
            "Wednesday" or "Wed" or "星期三" or "週三" or "周三" => 3,
            "Thursday" or "Thu" or "星期四" or "週四" or "周四" => 4,
            "Friday" or "Fri" or "星期五" or "週五" or "周五" => 5,
            "Saturday" or "Sat" or "星期六" or "週六" or "周六" => 6,
            "Sunday" or "Sun" or "星期日" or "星期天" or "週日" or "周日" => 7,
            _ => 1
        };
    }

    private static string DayEnglish(int day) => day switch
    {
        1 => "Monday",
        2 => "Tuesday",
        3 => "Wednesday",
        4 => "Thursday",
        5 => "Friday",
        _ => "Monday"
    };

    private static string DayLabel(int day) => day switch
    {
        1 => "星期一",
        2 => "星期二",
        3 => "星期三",
        4 => "星期四",
        5 => "星期五",
        6 => "星期六",
        7 => "星期日",
        _ => "星期一"
    };

    private static Color DaySoftColor(int day) => day switch
    {
        1 => Color.FromArgb(239, 246, 255),
        2 => Color.FromArgb(240, 253, 250),
        3 => Color.FromArgb(255, 251, 235),
        4 => Color.FromArgb(245, 243, 255),
        5 => Color.FromArgb(254, 242, 242),
        _ => Color.FromArgb(248, 250, 252)
    };

    private static string Cell(DataRow row, string name)
    {
        return row.Table.Columns.Contains(name) ? row[name]?.ToString() ?? "" : "";
    }

    private static int SafeInt(object value) => int.TryParse(value?.ToString(), out var n) ? n : 0;

    private static CutePanel SoftCard(Padding padding, Padding margin)
    {
        return new CutePanel
        {
            Dock = DockStyle.Fill,
            Padding = padding,
            Margin = margin,
            BackColor = Color.White,
            BorderColor = Color.FromArgb(226, 232, 240),
            BorderThickness = 1,
            CornerRadius = 20
        };
    }

    private static Control SectionTitle(string title, string subtitle, int width)
    {
        var box = new Panel { Width = width, Height = 58, BackColor = Color.White, Margin = new Padding(0, 0, 0, 8) };
        var t = new Label
        {
            Text = title,
            Dock = DockStyle.Top,
            Height = 30,
            Font = new Font("Microsoft JhengHei UI", 12.2f, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42),
            TextAlign = ContentAlignment.MiddleLeft
        };
        var s = new Label
        {
            Text = subtitle,
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 8.8f),
            ForeColor = Color.FromArgb(100, 116, 139),
            AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft
        };
        box.Controls.Add(s);
        box.Controls.Add(t);
        return box;
    }

    private static Control Field(string caption, Control input, int height)
    {
        input.Margin = new Padding(0);
        input.Width = Math.Min(input.Width, FormWidth);
        var box = new Panel { Width = FormWidth, Height = height, BackColor = Color.White, Margin = new Padding(0, 0, 0, 8) };
        box.Controls.Add(new Label
        {
            Text = caption,
            Dock = DockStyle.Top,
            Height = 24,
            Font = new Font("Microsoft JhengHei UI", 9.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(51, 65, 85)
        });
        input.Left = 0;
        input.Top = 30;
        box.Controls.Add(input);
        return box;
    }

    private static Control TwoColumnField(string caption, Control left, Control right)
    {
        var row = new FlowLayoutPanel { Width = FormWidth, Height = 34, WrapContents = false, BackColor = Color.White, Margin = new Padding(0) };
        left.Margin = new Padding(0, 0, 8, 0);
        right.Margin = new Padding(0);
        row.Controls.Add(left);
        row.Controls.Add(right);
        return Field(caption, row, 80);
    }

    private static Button PrimaryActionButton(string text)
    {
        var b = new Button
        {
            Text = text,
            Dock = DockStyle.Fill,
            Height = 40,
            Margin = new Padding(5),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(59, 130, 246),
            ForeColor = Color.White,
            Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderSize = 0;
        return b;
    }

    private static Button SecondaryActionButton(string text)
    {
        var b = new Button
        {
            Text = text,
            Dock = DockStyle.Fill,
            Height = 40,
            Margin = new Padding(5),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(241, 245, 249),
            ForeColor = Color.FromArgb(15, 23, 42),
            Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        return b;
    }

    private static Button SecondarySmallButton(string text)
    {
        var b = SecondaryActionButton(text);
        b.Dock = DockStyle.Fill;
        b.Margin = new Padding(4);
        return b;
    }

    private static Button HeaderButton(string text, Color back, Color fore, int width)
    {
        var b = new Button
        {
            Text = text,
            Width = width,
            Height = 34,
            Dock = DockStyle.Fill,
            Margin = new Padding(4, 4, 0, 0),
            FlatStyle = FlatStyle.Flat,
            BackColor = back,
            ForeColor = fore,
            Font = new Font("Microsoft JhengHei UI", 9.2f, FontStyle.Bold),
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        b.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        if (fore == Color.White) b.FlatAppearance.BorderSize = 0;
        return b;
    }

    private sealed record CourseSeed(string Name, string Teacher, string Room, string Weekday, string Start, string End, string Note);
}

internal sealed class SemesterPlan
{
    public string Name { get; }
    public DateTime Start { get; }
    public DateTime End { get; }
    public bool IsDefault { get; }

    public SemesterPlan(string name, DateTime start, DateTime end, bool isDefault)
    {
        Name = name;
        Start = start.Date;
        End = end.Date;
        IsDefault = isDefault;
    }

    public override string ToString()
    {
        return Name;
    }
}

public sealed class CourseLesson
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Teacher { get; set; } = "";
    public string Room { get; set; } = "";
    public string Weekday { get; set; } = "";
    public string Start { get; set; } = "";
    public string End { get; set; } = "";
    public string Note { get; set; } = "";
    public string RawNote { get; set; } = "";
    public int DayIndex { get; set; }
    public int StartMinutes { get; set; }
    public int EndMinutes { get; set; }
}

public sealed class CourseTimetableCanvas : Control
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public List<CourseLesson> Lessons { get; set; } = new();

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string SemesterName { get; set; } = "本學期";

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime ReferenceDate { get; set; } = DateTime.Today;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime SemesterStart { get; set; } = DateTime.Today;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime SemesterEnd { get; set; } = DateTime.Today;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectedLessonId { get; set; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string EmptyMessage { get; set; } = "目前沒有課程。";

    public event Action<CourseLesson>? LessonClicked;
    public event Action<CourseLesson>? LessonDoubleClicked;

    private readonly List<(Rectangle Bounds, CourseLesson Lesson)> _hitTargets = new();

    private static readonly Color[] CourseColors =
    [
        Color.FromArgb(219, 234, 254),
        Color.FromArgb(204, 251, 241),
        Color.FromArgb(237, 233, 254),
        Color.FromArgb(220, 252, 231),
        Color.FromArgb(254, 226, 226),
        Color.FromArgb(254, 240, 138),
        Color.FromArgb(224, 242, 254)
    ];

    public CourseTimetableCanvas()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        MinimumSize = new Size(900, 560);
        Font = new Font("Microsoft JhengHei UI", 10);
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        for (var i = _hitTargets.Count - 1; i >= 0; i--)
        {
            var target = _hitTargets[i];
            if (!target.Bounds.Contains(e.Location)) continue;
            SelectedLessonId = target.Lesson.Id;
            Invalidate();
            LessonClicked?.Invoke(target.Lesson);
            return;
        }
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        for (var i = _hitTargets.Count - 1; i >= 0; i--)
        {
            var target = _hitTargets[i];
            if (!target.Bounds.Contains(e.Location)) continue;
            SelectedLessonId = target.Lesson.Id;
            Invalidate();
            LessonDoubleClicked?.Invoke(target.Lesson);
            return;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Cursor = _hitTargets.Any(x => x.Bounds.Contains(e.Location)) ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        _hitTargets.Clear();
        e.Graphics.Clear(Color.White);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        using var dark = new SolidBrush(Color.FromArgb(15, 23, 42));
        using var muted = new SolidBrush(Color.FromArgb(100, 116, 139));
        using var gridPen = new Pen(Color.FromArgb(226, 232, 240), 1);
        using var majorPen = new Pen(Color.FromArgb(203, 213, 225), 1.2f);
        using var timeFont = new Font("Microsoft JhengHei UI", 9.3f);
        using var dayFont = new Font("Microsoft JhengHei UI", 11.2f, FontStyle.Bold);
        using var emptyFont = new Font("Microsoft JhengHei UI", 13.5f, FontStyle.Bold);

        if (Width < 520 || Height < 320)
        {
            TextRenderer.DrawText(e.Graphics, $"{SemesterName} 課表", emptyFont, new Rectangle(12, 12, Width - 24, 28), Color.FromArgb(15, 23, 42), TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(e.Graphics, EmptyMessage, Font, new Rectangle(12, 46, Width - 24, 28), Color.FromArgb(100, 116, 139), TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            return;
        }

        var left = 92;
        var top = 8;
        var right = 12;
        var bottom = 16;
        var headerHeight = 34;
        var startHour = 8;
        var endHour = 18;
        var startMinute = startHour * 60;
        var endMinute = endHour * 60;
        var totalMinutes = endMinute - startMinute;
        var gridX = left;
        var gridY = top + headerHeight;
        var gridW = Width - left - right;
        var gridH = Height - gridY - bottom;
        var colW = gridW / 5f;

        var outer = new Rectangle(left, top, Width - left - right, Height - top - bottom);
        using var outerBack = new SolidBrush(Color.FromArgb(252, 252, 255));
        using var headerBrush = new SolidBrush(Color.FromArgb(248, 250, 252));
        using var outerPen = new Pen(Color.FromArgb(226, 232, 240), 1);
        FillRounded(e.Graphics, outer, 14, outerBack);
        DrawRounded(e.Graphics, outer, 14, outerPen);
        e.Graphics.FillRectangle(headerBrush, left + 1, top + 1, gridW - 2, headerHeight - 1);

        string[] days = ["星期一", "星期二", "星期三", "星期四", "星期五"];
        for (var i = 0; i < 5; i++)
        {
            var x = gridX + i * colW;
            e.Graphics.DrawLine(majorPen, x, top, x, top + headerHeight + gridH);
            DrawCentered(e.Graphics, days[i], dayFont, dark, x, top + 8, colW);
        }
        e.Graphics.DrawLine(majorPen, gridX + gridW, top, gridX + gridW, top + headerHeight + gridH);
        e.Graphics.DrawLine(majorPen, gridX, top + headerHeight, gridX + gridW, top + headerHeight);

        for (var h = startHour; h <= endHour; h++)
        {
            var y = gridY + (h * 60 - startMinute) * gridH / (float)totalMinutes;
            e.Graphics.DrawLine(h == startHour ? majorPen : gridPen, gridX, y, gridX + gridW, y);
            if (h < endHour)
            {
                TextRenderer.DrawText(e.Graphics, $"{h:00}:00", timeFont, new Rectangle(4, (int)y - 2, 82, 20), Color.FromArgb(100, 116, 139), TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoClipping);
            }
        }

        if (Lessons.Count == 0)
        {
            using var emptyBack = new SolidBrush(Color.FromArgb(248, 250, 252));
            var box = new Rectangle(left + 24, gridY + 40, Math.Max(280, gridW - 48), 94);
            FillRounded(e.Graphics, box, 16, emptyBack);
            DrawCentered(e.Graphics, EmptyMessage, emptyFont, muted, box.X, box.Y + 32, box.Width);
            return;
        }

        var ordered = Lessons
            .Where(x => x.DayIndex is >= 1 and <= 5)
            .OrderBy(x => x.DayIndex)
            .ThenBy(x => x.StartMinutes)
            .ThenBy(x => x.Name)
            .ToList();

        var globalIndex = 0;
        foreach (var dayGroup in ordered.GroupBy(x => x.DayIndex).OrderBy(g => g.Key))
        {
            var dayLessons = dayGroup.OrderBy(x => x.StartMinutes).ThenBy(x => x.EndMinutes).ThenBy(x => x.Name).ToList();
            var cluster = new List<CourseLesson>();
            var clusterEnd = -1;

            void DrawCluster(List<CourseLesson> items)
            {
                if (items.Count == 0) return;

                var lanes = new List<int>();
                var laneOf = new Dictionary<int, int>();

                foreach (var item in items.OrderBy(x => x.StartMinutes).ThenBy(x => x.EndMinutes))
                {
                    var start = Math.Max(startMinute, item.StartMinutes);
                    var placed = false;
                    for (var lane = 0; lane < lanes.Count; lane++)
                    {
                        if (start >= lanes[lane])
                        {
                            lanes[lane] = Math.Min(endMinute, item.EndMinutes);
                            laneOf[item.Id] = lane;
                            placed = true;
                            break;
                        }
                    }

                    if (!placed)
                    {
                        lanes.Add(Math.Min(endMinute, item.EndMinutes));
                        laneOf[item.Id] = lanes.Count - 1;
                    }
                }

                var laneCount = Math.Max(1, lanes.Count);
                var col = items[0].DayIndex - 1;
                var baseX = gridX + col * colW + 8;
                var availableW = colW - 16;
                var laneW = Math.Max(52, (availableW - (laneCount - 1) * 6) / laneCount);

                foreach (var lesson in items.OrderBy(x => x.StartMinutes).ThenBy(x => x.EndMinutes))
                {
                    var start = Math.Max(startMinute, lesson.StartMinutes);
                    var end = Math.Min(endMinute, lesson.EndMinutes);
                    if (end <= startMinute || start >= endMinute || end <= start) continue;

                    var lane = laneOf.TryGetValue(lesson.Id, out var savedLane) ? savedLane : 0;
                    var x = baseX + lane * (laneW + 6);
                    var y = gridY + (start - startMinute) * gridH / (float)totalMinutes + 6;
                    var h = Math.Max(64, (end - start) * gridH / (float)totalMinutes - 12);
                    var bounds = Rectangle.Round(new RectangleF(x, y, Math.Min(laneW, gridX + (col + 1) * colW - 8 - x), h));

                    _hitTargets.Add((bounds, lesson));
                    DrawCourseCard(e.Graphics, bounds, lesson, globalIndex++, lesson.Id == SelectedLessonId);
                }
            }

            foreach (var lesson in dayLessons)
            {
                var lessonStart = Math.Max(startMinute, lesson.StartMinutes);
                var lessonEnd = Math.Min(endMinute, lesson.EndMinutes);
                if (lessonEnd <= lessonStart) continue;

                if (cluster.Count == 0)
                {
                    cluster.Add(lesson);
                    clusterEnd = lessonEnd;
                }
                else if (lessonStart < clusterEnd)
                {
                    cluster.Add(lesson);
                    clusterEnd = Math.Max(clusterEnd, lessonEnd);
                }
                else
                {
                    DrawCluster(cluster);
                    cluster.Clear();
                    cluster.Add(lesson);
                    clusterEnd = lessonEnd;
                }
            }

            DrawCluster(cluster);
        }
    }

    private static void DrawCourseCard(Graphics g, Rectangle rect, CourseLesson lesson, int index, bool selected)
    {
        var fillColor = CourseColorFor(lesson, index);
        using var fill = new SolidBrush(fillColor);
        using var border = new Pen(selected ? Color.FromArgb(30, 64, 175) : ControlPaint.Dark(fillColor), selected ? 3.0f : 1.25f);
        FillRounded(g, rect, 12, fill);
        DrawRounded(g, rect, 12, border);

        var darkColor = Color.FromArgb(15, 23, 42);
        var mutedColor = Color.FromArgb(71, 85, 105);
        var accentColor = selected ? Color.FromArgb(30, 64, 175) : Color.FromArgb(51, 65, 85);

        using var titleFont = new Font("Microsoft JhengHei UI", rect.Height >= 116 ? 13.8f : 12.4f, FontStyle.Bold);
        using var detailFont = new Font("Microsoft JhengHei UI", 9.0f, FontStyle.Regular);
        using var roomFont = new Font("Microsoft JhengHei UI", 9.2f, FontStyle.Bold);
        using var timeFont = new Font("Microsoft JhengHei UI", 9.2f, FontStyle.Bold);
        using var badgeBack = new SolidBrush(Color.FromArgb(255, 255, 255, 210));
        using var badgeBorder = new Pen(Color.FromArgb(203, 213, 225), 1);

        var pad = 12;
        var content = Rectangle.Inflate(rect, -pad, -10);
        var timeText = $"{NormalizeTime(lesson.Start)}–{NormalizeTime(lesson.End)}";
        var roomText = string.IsNullOrWhiteSpace(lesson.Room) ? "未填教室" : lesson.Room;
        var teacherText = string.IsNullOrWhiteSpace(lesson.Teacher) ? "" : lesson.Teacher;
        var titleText = string.IsNullOrWhiteSpace(lesson.Name) ? "未命名課程" : lesson.Name;

        var titleRect = new Rectangle(content.X, content.Y + 2, content.Width, rect.Height >= 108 ? 38 : 30);
        TextRenderer.DrawText(g, titleText, titleFont, titleRect, darkColor,
            TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        var badgeY = titleRect.Bottom + 4;
        var badgeW = Math.Min(86, Math.Max(58, content.Width / 3));
        var badge = new Rectangle(content.X, badgeY, badgeW, 24);
        FillRounded(g, badge, 8, badgeBack);
        DrawRounded(g, badge, 8, badgeBorder);
        TextRenderer.DrawText(g, roomText, roomFont, badge, accentColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        if (!string.IsNullOrWhiteSpace(teacherText) && rect.Height >= 88)
        {
            var teacherRect = new Rectangle(badge.Right + 8, badgeY + 2, Math.Max(20, content.Right - badge.Right - 8), 22);
            TextRenderer.DrawText(g, teacherText, detailFont, teacherRect, mutedColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        var timeRect = new Rectangle(content.X, rect.Bottom - 34, content.Width, 22);
        TextRenderer.DrawText(g, timeText, timeFont, timeRect, mutedColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        if (selected)
        {
            using var selectedBrush = new SolidBrush(Color.FromArgb(30, 64, 175));
            g.FillEllipse(selectedBrush, rect.Right - 18, rect.Y + 10, 8, 8);
        }
    }

    private static Color CourseColorFor(CourseLesson lesson, int index)
    {
        if (lesson.Name.Contains("視窗")) return Color.FromArgb(255, 237, 213);
        return CourseColors[index % CourseColors.Length];
    }

    private static string NormalizeTime(string text)
    {
        if (TimeSpan.TryParse(text, out var t)) return $"{(int)t.TotalHours:00}:{t.Minutes:00}";
        return text;
    }

    private static void DrawCentered(Graphics g, string text, Font font, Brush brush, float x, float y, float width)
    {
        var size = g.MeasureString(text, font);
        g.DrawString(text, font, brush, x + (width - size.Width) / 2f, y);
    }

    private static void FillRounded(Graphics g, Rectangle rect, int radius, Brush brush)
    {
        using var path = RoundedPath(rect, radius);
        g.FillPath(brush, path);
    }

    private static void DrawRounded(Graphics g, Rectangle rect, int radius, Pen pen)
    {
        using var path = RoundedPath(rect, radius);
        g.DrawPath(pen, path);
    }

    private static System.Drawing.Drawing2D.GraphicsPath RoundedPath(Rectangle rect, int radius)
    {
        var path = new System.Drawing.Drawing2D.GraphicsPath();
        var r = Math.Max(2, Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2));
        var d = r * 2;
        var arc = new Rectangle(rect.Left, rect.Top, d, d);
        path.AddArc(arc, 180, 90);
        arc.X = rect.Right - d;
        path.AddArc(arc, 270, 90);
        arc.Y = rect.Bottom - d;
        path.AddArc(arc, 0, 90);
        arc.X = rect.Left;
        path.AddArc(arc, 90, 90);
        path.CloseFigure();
        return path;
    }
}


public sealed class GanttChartControl : UserControl
{
    private readonly AppSession _session;
    private readonly GanttCanvas _canvas = new();
    private readonly Panel _scrollHost = new() { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.FromArgb(255, 250, 242) };
    private readonly DateTimePicker _startPicker = new()
    {
        Width = 160,
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "yyyy/MM/dd"
    };
    private readonly DateTimePicker _endPicker = new()
    {
        Width = 160,
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "yyyy/MM/dd"
    };

    public GanttChartControl(AppSession session)
    {
        _session = session;
        BackColor = Color.FromArgb(255, 250, 242);
        Font = new Font("Microsoft JhengHei UI", 10);

        _startPicker.Value = DateTime.Today.AddDays(-3);
        _endPicker.Value = DateTime.Today.AddDays(14);
        _canvas.TaskStatusMenuRequested += ShowStatusMenuFromCanvas;

        Controls.Add(BuildPage());
        UiSmooth.Enable(this);
        LoadGantt(_startPicker.Value, _endPicker.Value);
    }

    private Control BuildPage()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(18),
            BackColor = Color.FromArgb(255, 250, 242)
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 132));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        root.Controls.Add(BuildToolbar(), 0, 0);

        _canvas.Dock = DockStyle.Top;
        _canvas.Margin = new Padding(0);
        _scrollHost.Controls.Add(_canvas);
        root.Controls.Add(_scrollHost, 0, 1);

        return root;
    }

    private Control BuildToolbar()
    {
        var card = new CutePanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            BorderColor = Color.FromArgb(254, 215, 170),
            CornerRadius = 18,
            Padding = new Padding(18, 14, 18, 14),
            Margin = new Padding(0, 0, 0, 12)
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.White
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 660));

        var titleBox = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.White,
            Padding = new Padding(0)
        };
        titleBox.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        titleBox.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        titleBox.Controls.Add(new Label
        {
            Text = "任務甘特圖",
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 18.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(67, 56, 202),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Padding = new Padding(0, 2, 0, 0)
        }, 0, 0);

        titleBox.Controls.Add(new Label
        {
            Text = "點甘特圖任務列、狀態膠囊或藍色進度條，就可以直接把狀態改成未完成 / 進行中 / 已完成。",
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 9.8f),
            ForeColor = Color.FromArgb(100, 116, 139),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        }, 0, 1);

        var tools = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 7,
            RowCount = 1,
            BackColor = Color.White,
            Padding = new Padding(0, 18, 0, 0),
            Margin = new Padding(0)
        };
        tools.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 32));
        tools.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
        tools.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 32));
        tools.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
        tools.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 82));
        tools.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 82));
        tools.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 82));
        tools.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));

        _startPicker.Width = 160;
        _startPicker.Height = 36;
        _startPicker.Margin = new Padding(0, 2, 8, 0);
        _startPicker.Font = new Font("Microsoft JhengHei UI", 9.2f);

        _endPicker.Width = 160;
        _endPicker.Height = 36;
        _endPicker.Margin = new Padding(0, 2, 8, 0);
        _endPicker.Font = new Font("Microsoft JhengHei UI", 9.2f);

        var refresh = HeaderButton("更新", Color.FromArgb(59, 130, 246), Color.White);
        var today = HeaderButton("今天", Color.FromArgb(219, 234, 254), Color.FromArgb(30, 64, 175));
        var month = HeaderButton("本月", Color.FromArgb(241, 245, 249), Color.FromArgb(30, 41, 59));

        refresh.Click += (_, _) => LoadGantt(_startPicker.Value, _endPicker.Value);
        today.Click += (_, _) =>
        {
            _startPicker.Value = DateTime.Today.AddDays(-3);
            _endPicker.Value = DateTime.Today.AddDays(14);
            LoadGantt(_startPicker.Value, _endPicker.Value);
        };
        month.Click += (_, _) =>
        {
            var first = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            _startPicker.Value = first;
            _endPicker.Value = first.AddMonths(1).AddDays(-1);
            LoadGantt(_startPicker.Value, _endPicker.Value);
        };

        tools.Controls.Add(ToolLabel("起"), 0, 0);
        tools.Controls.Add(_startPicker, 1, 0);
        tools.Controls.Add(ToolLabel("迄"), 2, 0);
        tools.Controls.Add(_endPicker, 3, 0);
        tools.Controls.Add(refresh, 4, 0);
        tools.Controls.Add(today, 5, 0);
        tools.Controls.Add(month, 6, 0);

        layout.Controls.Add(titleBox, 0, 0);
        layout.Controls.Add(tools, 1, 0);
        card.Controls.Add(layout);
        return card;
    }

    private static Label ToolLabel(string text)
    {
        return new Label
        {
            Text = text,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Padding = new Padding(0),
            Font = new Font("Microsoft JhengHei UI", 10.0f, FontStyle.Bold),
            ForeColor = Color.FromArgb(71, 85, 105)
        };
    }

    private static Button HeaderButton(string text, Color back, Color fore)
    {
        var b = new Button
        {
            Text = text,
            Dock = DockStyle.Fill,
            Height = 38,
            Margin = new Padding(6, 0, 0, 0),
            FlatStyle = FlatStyle.Flat,
            BackColor = back,
            ForeColor = fore,
            Font = new Font("Microsoft JhengHei UI", 9.4f, FontStyle.Bold),
            UseVisualStyleBackColor = false,
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        if (fore == Color.White) b.FlatAppearance.BorderSize = 0;
        return b;
    }

    private void LoadGantt(DateTime start, DateTime end)
    {
        if (end.Date < start.Date)
        {
            MessageBox.Show("結束日期不可早於起始日期。", "日期錯誤", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        UiSmooth.Run(_scrollHost, () =>
        {
            _canvas.Start = start.Date;
            _canvas.End = end.Date;
            _canvas.Items = TodoService.GetTodos(_session);
            _canvas.Height = _canvas.GetPreferredCanvasHeight();
            _canvas.Width = Math.Max(_scrollHost.ClientSize.Width - 24, 1560);
            _canvas.Invalidate();
        });
    }

    private void ShowStatusMenuFromCanvas(int todoId, string title, string currentStatus, DateTime dueDate, Point screenPoint)
    {
        if (todoId <= 0) return;

        if (!QueryService.CanEdit(_session))
        {
            MessageBox.Show(QueryService.ReadOnlyMessage, "目前不可編輯", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var menu = new ContextMenuStrip
        {
            Font = new Font("Microsoft JhengHei UI", 10.0f)
        };

        var titleItem = new ToolStripMenuItem($"任務：{title}")
        {
            Enabled = false,
            Font = new Font("Microsoft JhengHei UI", 10.0f, FontStyle.Bold)
        };
        menu.Items.Add(titleItem);
        menu.Items.Add(new ToolStripSeparator());

        AddStatusMenuItem(menu, todoId, dueDate, currentStatus, "未完成");
        AddStatusMenuItem(menu, todoId, dueDate, currentStatus, "進行中");
        AddStatusMenuItem(menu, todoId, dueDate, currentStatus, "已完成");

        menu.Show(screenPoint);
    }

    private void AddStatusMenuItem(ContextMenuStrip menu, int todoId, DateTime dueDate, string currentStatus, string newStatus)
    {
        var isCurrent = NormalizeTodoStatusForEdit(currentStatus) == newStatus;
        var item = new ToolStripMenuItem(isCurrent ? $"✓ {newStatus}" : $"　{newStatus}")
        {
            Enabled = !isCurrent,
            Font = new Font("Microsoft JhengHei UI", 10.0f, isCurrent ? FontStyle.Bold : FontStyle.Regular)
        };
        item.Click += (_, _) => ChangeTodoStatusFromGantt(todoId, dueDate, newStatus);
        menu.Items.Add(item);
    }

    private void ChangeTodoStatusFromGantt(int todoId, DateTime dueDate, string newStatus)
    {
        if (!QueryService.CanEdit(_session))
        {
            MessageBox.Show(QueryService.ReadOnlyMessage, "目前不可編輯", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            var r = QueryService.Resolve(_session);
            var where = r.scope is "Family" or "Couple"
                ? "TodoId=@id AND FamilyId=@f AND Scope=@scope"
                : "TodoId=@id AND UserId=@u AND Scope='Personal'";
            var parameters = DatabaseHelper.P("@id", todoId, "@u", r.userId, "@f", r.familyId, "@scope", r.scope);
            var oldStatusObj = DatabaseHelper.ExecuteScalar($"SELECT Status FROM Todos WHERE {where}", parameters);
            if (oldStatusObj == null || oldStatusObj == DBNull.Value)
            {
                MessageBox.Show("找不到這筆任務，可能已被刪除或目前模式沒有編輯權限。", "更新失敗", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                LoadGantt(_startPicker.Value, _endPicker.Value);
                return;
            }

            var oldStatus = Convert.ToString(oldStatusObj) ?? "";
            var completedAt = newStatus == "已完成" ? DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") : null;
            var updateParameters = DatabaseHelper.P("@id", todoId, "@u", r.userId, "@f", r.familyId, "@scope", r.scope, "@status", newStatus, "@done", completedAt);
            var affected = DatabaseHelper.ExecuteNonQuery($"UPDATE Todos SET Status=@status, CompletedAt=@done WHERE {where}", updateParameters);
            if (affected <= 0)
            {
                MessageBox.Show("任務狀態沒有更新，請重新整理後再試一次。", "更新失敗", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (newStatus == "已完成" && !IsDoneStatusForGanttEdit(oldStatus))
            {
                RewardService.AddPoints(_session.CurrentUser.UserId, "完成待辦", DateTime.Today <= dueDate.Date ? 15 : 10, RewardService.GetRandomEncouragement("Todo"));
                RewardService.UpdateTodoStreak(_session.CurrentUser.UserId);
                AchievementService.CheckAchievements(_session.CurrentUser.UserId);
            }

            LoadGantt(_startPicker.Value, _endPicker.Value);
        }
        catch (Exception ex)
        {
            MessageBox.Show("更新任務狀態失敗：" + ex.Message, "更新失敗", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static string NormalizeTodoStatusForEdit(string status)
    {
        if (IsDoneStatusForGanttEdit(status)) return "已完成";
        if ((status ?? "").Contains("進行")) return "進行中";
        return "未完成";
    }

    private static bool IsDoneStatusForGanttEdit(string status)
    {
        return (status ?? "").Contains("完成") && !(status ?? "").Contains("未完成");
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        _canvas.Width = Math.Max(_scrollHost.ClientSize.Width - 24, 1560);
        _canvas.Height = _canvas.GetPreferredCanvasHeight();
        _canvas.Invalidate();
    }
}


public sealed class AchievementControl : UserControl
{
    private readonly AppSession _session;
    private readonly int _targetUserId;
    private readonly DataGridView _grid = Ui.Grid();
    private readonly FlowLayoutPanel _summaryCards = new();
    private readonly ComboBox _categoryFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150, Height = 34 };
    private readonly ComboBox _statusFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 128, Height = 34 };
    private readonly TextBox _keyword = new() { Width = 250, Height = 34, PlaceholderText = "搜尋成就 / 說明" };
    private readonly Label _detailLabel = new()
    {
        Dock = DockStyle.Fill,
        AutoEllipsis = true,
        Font = new Font("Microsoft JhengHei UI", 10.2f),
        ForeColor = Color.FromArgb(51, 65, 85),
        BackColor = Color.FromArgb(248, 250, 252),
        Padding = new Padding(14, 8, 14, 8),
        TextAlign = ContentAlignment.MiddleLeft
    };
    private readonly Label _heroHint = new()
    {
        Dock = DockStyle.Fill,
        AutoEllipsis = true,
        Font = new Font("Microsoft JhengHei UI", 10.2f),
        ForeColor = Color.FromArgb(71, 85, 105),
        TextAlign = ContentAlignment.MiddleLeft
    };
    private DataTable _rawAchievements = new();

    public AchievementControl(AppSession session)
    {
        _session = session;
        _targetUserId = session.CurrentMode == "ParentViewStudentMode" ? session.SelectedTargetUserId : session.CurrentUser.UserId;
        Font = new Font("Microsoft JhengHei UI", 10);
        BackColor = Color.FromArgb(248, 250, 252);

        ConfigureControls();
        Controls.Add(BuildBody());
        LoadAchievements();
        UiSmooth.Enable(this);
    }

    private void ConfigureControls()
    {
        _categoryFilter.Items.AddRange(new object[] { "全部分類", "記帳財務", "待辦任務", "課表課程", "預算報表", "家庭協作", "行事曆", "寵物收藏", "獎勵點數", "長期養成", "其他" });
        _categoryFilter.SelectedIndex = 0;
        _categoryFilter.SelectedIndexChanged += (_, _) => ApplyFilters();

        _statusFilter.Items.AddRange(new object[] { "全部狀態", "已解鎖", "未解鎖" });
        _statusFilter.SelectedIndex = 0;
        _statusFilter.SelectedIndexChanged += (_, _) => ApplyFilters();

        _keyword.TextChanged += (_, _) => ApplyFilters();

        _grid.ReadOnly = true;
        _grid.MultiSelect = false;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.RowHeadersVisible = false;
        _grid.BackgroundColor = Color.White;
        _grid.BorderStyle = BorderStyle.None;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        _grid.ScrollBars = ScrollBars.Both;
        _grid.RowTemplate.Height = 40;
        _grid.DataBindingComplete += (_, _) => FormatAchievementGrid();
        _grid.SelectionChanged += (_, _) => UpdateSelectedAchievementDetail();
        _grid.CellDoubleClick += (_, _) => UpdateSelectedAchievementDetail(showMessage: true);
    }

    private Control BuildBody()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(18),
            BackColor = Color.FromArgb(248, 250, 252)
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 148));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        root.Controls.Add(BuildHeroCard(), 0, 0);
        root.Controls.Add(BuildSummaryStrip(), 0, 1);
        root.Controls.Add(BuildAchievementListCard(), 0, 2);
        return root;
    }

    private Control BuildHeroCard()
    {
        var card = Card(Color.White, Color.FromArgb(199, 210, 254), new Padding(22, 14, 22, 14), new Padding(0, 0, 0, 14));
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.White
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));

        var titleBox = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.White
        };
        titleBox.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        titleBox.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        titleBox.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Text = "🏆 成就中心",
            Font = new Font("Microsoft JhengHei UI", 22.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(67, 56, 202),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        }, 0, 0);
        titleBox.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Text = "內建 150 個階段成就，從一個月、三個月、六個月到一年養成，讓記帳、待辦、課表、報表、登入與寵物收藏都有循序漸進的目標。",
            Font = new Font("Microsoft JhengHei UI", 10.5f),
            ForeColor = Color.FromArgb(100, 116, 139),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        }, 0, 1);

        var hintCard = Card(Color.FromArgb(238, 242, 255), Color.FromArgb(199, 210, 254), new Padding(16, 10, 16, 10), new Padding(10, 0, 0, 0));
        _heroHint.Text = "小提示：下個目標卡只放寵物與差距；解鎖方法會在這裡提示。寵物 12 小時沒照顧，飽食與水分會降到 0%，餵食 / 補水最多 100%。";
        hintCard.Controls.Add(_heroHint);

        layout.Controls.Add(titleBox, 0, 0);
        layout.Controls.Add(hintCard, 1, 0);
        card.Controls.Add(layout);
        return card;
    }

    private Control BuildSummaryStrip()
    {
        var card = Card(Color.White, Color.FromArgb(226, 232, 240), new Padding(14, 10, 14, 10), new Padding(0, 0, 0, 12));
        _summaryCards.Dock = DockStyle.Fill;
        _summaryCards.WrapContents = false;
        _summaryCards.AutoScroll = false;
        _summaryCards.BackColor = Color.White;
        _summaryCards.Padding = new Padding(0);
        _summaryCards.Resize += (_, _) => ResizeSummaryCards();
        card.Controls.Add(_summaryCards);
        return card;
    }

    private Control BuildAchievementListCard()
    {
        var card = Card(Color.White, Color.FromArgb(226, 232, 240), new Padding(18), new Padding(0));
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Color.White
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));

        layout.Controls.Add(BuildToolbar(), 0, 0);
        layout.Controls.Add(_grid, 0, 1);
        layout.Controls.Add(_detailLabel, 0, 2);
        card.Controls.Add(layout);
        return card;
    }

    private Control BuildToolbar()
    {
        var bar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 6,
            RowCount = 1,
            BackColor = Color.White,
            Padding = new Padding(0, 4, 0, 10)
        };
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 158));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 136));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 94));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 94));
        bar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var title = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 1,
            BackColor = Color.White
        };
        title.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        title.Controls.Add(new Label
        {
            Text = "稱號 / 成就列表",
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 15.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        }, 0, 0);
        var reset = ToolButton("重設", Color.FromArgb(219, 234, 254), Color.FromArgb(30, 64, 175));
        var refresh = ToolButton("更新", Color.FromArgb(59, 130, 246), Color.White);
        reset.Click += (_, _) =>
        {
            _keyword.Clear();
            _categoryFilter.SelectedIndex = 0;
            _statusFilter.SelectedIndex = 0;
            ApplyFilters();
        };
        refresh.Click += (_, _) => LoadAchievements();

        _keyword.Margin = new Padding(8, 8, 8, 0);
        _categoryFilter.Margin = new Padding(8, 8, 8, 0);
        _statusFilter.Margin = new Padding(8, 8, 8, 0);
        reset.Margin = new Padding(8, 8, 0, 0);
        refresh.Margin = new Padding(8, 8, 0, 0);

        bar.Controls.Add(title, 0, 0);
        bar.Controls.Add(_keyword, 1, 0);
        bar.Controls.Add(_categoryFilter, 2, 0);
        bar.Controls.Add(_statusFilter, 3, 0);
        bar.Controls.Add(reset, 4, 0);
        bar.Controls.Add(refresh, 5, 0);
        return bar;
    }

    private void LoadAchievements()
    {
        try
        {
            // 每次進入都補齊 150 個階段成就，避免舊資料庫只看到原本少量成就。
            AchievementService.CreateDefaults(_targetUserId);
            AchievementService.CheckAchievements(_targetUserId);
        }
        catch
        {
            // 成就檢查只是輔助，不要讓頁面因為某個統計失敗而打不開。
        }

        _rawAchievements = DatabaseHelper.ExecuteQuery(
            "SELECT AchievementId, Name, Description, Category, IsUnlocked, IFNULL(UnlockDate,'') AS UnlockDate, Progress, Target " +
            "FROM Achievements WHERE UserId=@u ORDER BY IsUnlocked DESC, Category, Name",
            DatabaseHelper.P("@u", _targetUserId));

        RefreshSummaryCards();
        ApplyFilters();
    }

    private void ApplyFilters()
    {
        if (_rawAchievements.Columns.Count == 0) return;

        var view = new DataTable();
        view.Columns.Add("成就");
        view.Columns.Add("分類");
        view.Columns.Add("狀態");
        view.Columns.Add("進度");
        view.Columns.Add("解鎖日");
        view.Columns.Add("說明");
        view.Columns.Add("百分比", typeof(int));
        view.Columns.Add("AchievementId", typeof(int));

        var keyword = _keyword.Text.Trim();
        var categoryFilter = _categoryFilter.Text;
        var statusFilter = _statusFilter.Text;

        foreach (DataRow row in _rawAchievements.Rows)
        {
            var name = TextValue(row, "Name");
            var description = TextValue(row, "Description");
            var category = CategoryDisplay(TextValue(row, "Category"));
            var unlocked = SafeInt(row, "IsUnlocked") == 1;
            var status = unlocked ? "已解鎖" : "未解鎖";
            var progress = SafeInt(row, "Progress");
            var target = Math.Max(1, SafeInt(row, "Target"));
            var percent = unlocked ? 100 : Math.Max(0, Math.Min(100, progress * 100 / target));

            if (categoryFilter != "全部分類" && category != categoryFilter) continue;
            if (statusFilter != "全部狀態" && status != statusFilter) continue;
            if (!string.IsNullOrWhiteSpace(keyword) &&
                !name.Contains(keyword, StringComparison.OrdinalIgnoreCase) &&
                !description.Contains(keyword, StringComparison.OrdinalIgnoreCase) &&
                !category.Contains(keyword, StringComparison.OrdinalIgnoreCase)) continue;

            view.Rows.Add(
                name,
                category,
                status,
                unlocked ? "100%  已完成" : $"{Math.Min(progress, target)} / {target}  ({percent}%)",
                string.IsNullOrWhiteSpace(TextValue(row, "UnlockDate")) ? "—" : TextValue(row, "UnlockDate"),
                description,
                percent,
                SafeInt(row, "AchievementId"));
        }

        _grid.DataSource = view;
        FormatAchievementGrid();
        UpdateSelectedAchievementDetail();
    }

    private static string RewardFallbackMessage(string action, int points)
    {
        return action switch
        {
            "每日登入" => "今天也登入整理生活，先從一件小事開始就很好。",
            "設定預算" => "預算已更新，這個月的花費方向更清楚了。",
            "記帳" or "新增記帳" or "餵食寵物" or "寵物補水" or "陪寵物玩" => "這筆操作已完成，系統已幫你記錄努力成果。",
            "解鎖寵物" => "新的寵物已加入收藏，可以到上方寵物區切換照顧。",
            _ => points > 0 ? $"完成「{action}」，獲得 {points} 點獎勵。" : $"完成「{action}」，已留下紀錄。"
        };
    }

    private void RefreshSummaryCards()
    {
        var total = _rawAchievements.Rows.Count;
        var unlocked = _rawAchievements.AsEnumerable().Count(r => SafeInt(r, "IsUnlocked") == 1);
        var locked = Math.Max(0, total - unlocked);
        var rate = total <= 0 ? 0 : unlocked * 100 / Math.Max(1, total);
        var stats = DatabaseHelper.ExecuteQuery("SELECT TotalPoints, Level FROM UserStats WHERE UserId=@u", DatabaseHelper.P("@u", _targetUserId));
        var points = stats.Rows.Count == 0 ? 0 : SafeInt(stats.Rows[0], "TotalPoints");
        var level = stats.Rows.Count == 0 ? 1 : Math.Max(1, SafeInt(stats.Rows[0], "Level"));

        var nextPetName = "寵物全收集";
        var nextPetRarity = "";
        var nextPetSpecies = "Dragon";
        var remaining = 0;
        var estimate = "繼續累積點數。";
        try
        {
            var petGoal = RewardService.GetNextPetGoal(_targetUserId);
            if (petGoal.Rows.Count > 0)
            {
                var row = petGoal.Rows[0];
                nextPetName = Convert.ToString(row["PetName"]) ?? nextPetName;
                nextPetRarity = Convert.ToString(row["Rarity"]) ?? "";
                nextPetSpecies = Convert.ToString(row["Species"]) ?? nextPetSpecies;
                remaining = SafeInt(row["RemainingPoints"]);
                estimate = Convert.ToString(row["EstimateText"]) ?? estimate;
            }
        }
        catch
        {
            estimate = "寵物目標暫時無法讀取，先累積獎勵點數也可以。";
        }

        var nextAchievement = _rawAchievements.AsEnumerable()
            .Where(r => SafeInt(r, "IsUnlocked") == 0)
            .OrderByDescending(r => ProgressPercent(r))
            .FirstOrDefault();
        var nextAchievementName = nextAchievement == null ? "成就全完成" : TextValue(nextAchievement, "Name");

        var nextGoalName = remaining > 0 ? nextPetName : nextAchievementName;
        var pointLine = remaining > 0 ? $"差 {remaining:N0} pts" : "寵物已收集完";
        var actionLine = remaining > 0 ? CompactGoalActionText(estimate) : "改挑戰剩餘成就";
        _heroHint.Text = remaining > 0
            ? $"解鎖攻略：下一隻是「{nextPetName}」，還差 {remaining:N0} pts。{actionLine}。寵物 12 小時未照顧，飽食與水分會降到 0%；餵食 / 補水上限 100%。"
            : "解鎖攻略：寵物收藏已完成，可以改挑戰一年養成成就；家庭便利貼也可以自選底色。";

        _summaryCards.Controls.Clear();
        _summaryCards.Controls.Add(SummaryCard("已解鎖", $"{unlocked} / {total}", "已完成的成就", Color.FromArgb(220, 252, 231), Color.FromArgb(22, 101, 52)));
        _summaryCards.Controls.Add(SummaryCard("完成率", $"{rate}%", "整體解鎖進度", Color.FromArgb(219, 234, 254), Color.FromArgb(30, 64, 175)));
        _summaryCards.Controls.Add(SummaryCard("目前等級", $"Lv.{level}", "由獎勵點數累積", Color.FromArgb(237, 233, 254), Color.FromArgb(91, 33, 182)));
        _summaryCards.Controls.Add(SummaryCard("累積點數", $"{points:N0} pts", remaining > 0 ? $"還差 {remaining:N0} pts" : "寵物解鎖完成", Color.FromArgb(241, 245, 249), Color.FromArgb(15, 23, 42)));
        _summaryCards.Controls.Add(NextPetSummaryCard("下個目標", nextGoalName, nextPetSpecies, nextPetRarity, pointLine, actionLine));
        ResizeSummaryCards();
    }

    private void ResizeSummaryCards()
    {
        if (_summaryCards.Controls.Count == 0) return;

        var count = _summaryCards.Controls.Count;
        var gap = 12;
        var availableWidth = Math.Max(1, _summaryCards.ClientSize.Width);
        var availableHeight = Math.Max(1, _summaryCards.ClientSize.Height - 4);

        // 不再硬塞 78px 以上，避免父容器高度不足時卡到下緣。
        var width = Math.Max(144, (availableWidth - gap * (count - 1)) / Math.Max(1, count));
        var height = availableHeight;

        foreach (Control control in _summaryCards.Controls)
        {
            control.Width = width;
            control.Height = height;
            control.Margin = new Padding(0, 0, gap, 0);
        }
    }

    private void FormatAchievementGrid()
    {
        if (_grid.Columns.Count == 0) return;

        _grid.EnableHeadersVisualStyles = false;
        _grid.ColumnHeadersHeight = 40;
        _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(238, 242, 255);
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(67, 56, 202);
        _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft JhengHei UI", 10.2f, FontStyle.Bold);
        _grid.DefaultCellStyle.Font = new Font("Microsoft JhengHei UI", 10.0f);
        _grid.DefaultCellStyle.Padding = new Padding(8, 4, 8, 4);
        _grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(199, 210, 254);
        _grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(15, 23, 42);
        _grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
        _grid.GridColor = Color.FromArgb(226, 232, 240);
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;

        foreach (DataGridViewColumn col in _grid.Columns)
        {
            col.SortMode = DataGridViewColumnSortMode.NotSortable;
            col.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            col.MinimumWidth = 70;
        }

        SetColumn("成就", 230, DataGridViewAutoSizeColumnMode.None);
        SetColumn("分類", 116, DataGridViewAutoSizeColumnMode.None);
        SetColumn("狀態", 104, DataGridViewAutoSizeColumnMode.None);
        SetColumn("進度", 172, DataGridViewAutoSizeColumnMode.None);
        SetColumn("解鎖日", 124, DataGridViewAutoSizeColumnMode.None);
        SetColumn("說明", 460, DataGridViewAutoSizeColumnMode.Fill);
        if (_grid.Columns.Contains("百分比")) _grid.Columns["百分比"].Visible = false;
        if (_grid.Columns.Contains("AchievementId")) _grid.Columns["AchievementId"].Visible = false;

        foreach (DataGridViewRow row in _grid.Rows)
        {
            if (row.IsNewRow) continue;
            var unlocked = Convert.ToString(row.Cells["狀態"].Value) == "已解鎖";
            var percent = _grid.Columns.Contains("百分比") ? SafeInt(row.Cells["百分比"].Value) : 0;

            if (unlocked)
            {
                row.DefaultCellStyle.BackColor = Color.FromArgb(236, 253, 245);
                row.Cells["狀態"].Style.ForeColor = Color.FromArgb(6, 95, 70);
                row.Cells["狀態"].Style.Font = new Font("Microsoft JhengHei UI", 10.0f, FontStyle.Bold);
            }
            else if (percent > 0)
            {
                row.DefaultCellStyle.BackColor = Color.FromArgb(239, 246, 255);
                row.Cells["狀態"].Style.ForeColor = Color.FromArgb(30, 64, 175);
            }
            else
            {
                row.DefaultCellStyle.BackColor = Color.White;
                row.Cells["狀態"].Style.ForeColor = Color.FromArgb(71, 85, 105);
            }

            row.Cells["進度"].Style.Font = new Font("Microsoft JhengHei UI", 10.0f, FontStyle.Bold);
            row.Cells["進度"].Style.ForeColor = unlocked ? Color.FromArgb(22, 101, 52) : Color.FromArgb(67, 56, 202);
            row.Cells["說明"].Style.WrapMode = DataGridViewTriState.False;
        }
    }

    private void UpdateSelectedAchievementDetail(bool showMessage = false)
    {
        if (_grid.CurrentRow == null || _grid.CurrentRow.IsNewRow)
        {
            _detailLabel.Text = "點選任一成就，可在這裡看到完整說明、解鎖狀態與進度。";
            return;
        }

        var name = Convert.ToString(_grid.CurrentRow.Cells["成就"].Value) ?? "成就";
        var category = Convert.ToString(_grid.CurrentRow.Cells["分類"].Value) ?? "";
        var status = Convert.ToString(_grid.CurrentRow.Cells["狀態"].Value) ?? "";
        var progress = Convert.ToString(_grid.CurrentRow.Cells["進度"].Value) ?? "";
        var date = Convert.ToString(_grid.CurrentRow.Cells["解鎖日"].Value) ?? "—";
        var desc = Convert.ToString(_grid.CurrentRow.Cells["說明"].Value) ?? "";
        var text = $"{name}｜{category}｜{status}｜進度：{progress}｜解鎖日：{date}\n{desc}";
        _detailLabel.Text = text;
        if (showMessage) MessageBox.Show(text, "成就說明", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private static CutePanel Card(Color backColor, Color borderColor, Padding padding, Padding margin)
    {
        return new CutePanel
        {
            Dock = DockStyle.Fill,
            BackColor = backColor,
            BorderColor = borderColor,
            BorderThickness = 1,
            CornerRadius = 18,
            Padding = padding,
            Margin = margin
        };
    }

    private static Control SummaryCard(string title, string value, string subtitle, Color back, Color fore)
    {
        var card = new CutePanel
        {
            BackColor = back,
            BorderColor = ControlPaint.Light(fore),
            BorderThickness = 1,
            CornerRadius = 18,
            Padding = new Padding(14, 8, 14, 8),
            Margin = new Padding(0, 0, 12, 0),
            MinimumSize = new Size(0, 82)
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = back,
            Margin = new Padding(0)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 25));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        layout.Controls.Add(new Label
        {
            Text = title,
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 9.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(71, 85, 105),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            UseCompatibleTextRendering = true
        }, 0, 0);

        layout.Controls.Add(new Label
        {
            Text = value,
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", FitSummaryFont(value), FontStyle.Bold),
            ForeColor = fore,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            UseCompatibleTextRendering = true
        }, 0, 1);

        layout.Controls.Add(new Label
        {
            Text = subtitle,
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 8.6f),
            ForeColor = Color.FromArgb(100, 116, 139),
            TextAlign = ContentAlignment.TopLeft,
            AutoEllipsis = true,
            UseCompatibleTextRendering = true
        }, 0, 2);

        card.Controls.Add(layout);
        return card;
    }

    private static string CompactGoalActionText(string estimate)
    {
        if (string.IsNullOrWhiteSpace(estimate)) return "記帳+5｜待辦+10";
        return estimate
            .Replace("約再", "")
            .Replace("，或完成", "｜待辦+10 約")
            .Replace(" 個待辦，或照顧寵物", "個｜照顧+1 約")
            .Replace(" 筆", "筆")
            .Replace(" 次就能解鎖。", "次")
            .Replace("記帳 ", "記帳+5 約")
            .Trim();
    }

    private static Control NextPetSummaryCard(string title, string petName, string species, string rarity, string pointLine, string actionLine)
    {
        var back = Color.FromArgb(255, 247, 237);
        var fore = Color.FromArgb(154, 52, 18);
        var card = new CutePanel
        {
            BackColor = back,
            BorderColor = Color.FromArgb(251, 146, 60),
            BorderThickness = 1,
            CornerRadius = 18,
            Padding = new Padding(12, 8, 12, 8),
            Margin = new Padding(0, 0, 12, 0),
            MinimumSize = new Size(0, 82)
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = back,
            Margin = new Padding(0)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var avatarFrame = new CutePanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(255, 251, 235),
            BorderColor = Color.FromArgb(168, 85, 247),
            BorderThickness = 2,
            CornerRadius = 16,
            Padding = new Padding(4),
            Margin = new Padding(0, 4, 10, 4)
        };
        avatarFrame.Controls.Add(new PetAvatarArt
        {
            Dock = DockStyle.Fill,
            Species = string.IsNullOrWhiteSpace(species) ? "Dragon" : species,
            Rarity = string.IsNullOrWhiteSpace(rarity) ? "Epic" : rarity,
            PetName = petName,
            BackColor = Color.FromArgb(255, 251, 235),
            Margin = new Padding(0)
        });

        var labels = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = back,
            Margin = new Padding(0)
        };
        labels.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        labels.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        labels.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));

        labels.Controls.Add(new Label
        {
            Text = title,
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 10.2f, FontStyle.Bold),
            ForeColor = Color.FromArgb(71, 85, 105),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        }, 0, 0);
        labels.Controls.Add(new Label
        {
            Text = petName,
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", FitPetGoalFont(petName), FontStyle.Bold),
            ForeColor = fore,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            UseCompatibleTextRendering = true
        }, 0, 1);
        labels.Controls.Add(new Label
        {
            Text = pointLine,
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 10.2f, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 64, 175),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        }, 0, 2);

        layout.Controls.Add(avatarFrame, 0, 0);
        layout.Controls.Add(labels, 1, 0);
        card.Controls.Add(layout);
        return card;
    }

    private static float FitPetGoalFont(string value)
    {
        var len = (value ?? "").Length;
        return len <= 4 ? 15.2f : len <= 6 ? 13.2f : 11.4f;
    }

    private static Button ToolButton(string text, Color back, Color fore)
    {
        var b = new CuteRoundButton
        {
            Text = text,
            Dock = DockStyle.Fill,
            Height = 34,
            BackColor = back,
            ForeColor = fore,
            Font = new Font("Microsoft JhengHei UI", 9.6f, FontStyle.Bold),
            CornerRadius = 16,
            UseVisualStyleBackColor = false
        };
        b.FlatAppearance.BorderSize = fore == Color.White ? 0 : 1;
        b.FlatAppearance.BorderColor = Color.FromArgb(191, 219, 254);
        return b;
    }

    private void SetColumn(string name, int width, DataGridViewAutoSizeColumnMode mode)
    {
        if (!_grid.Columns.Contains(name)) return;
        _grid.Columns[name].MinimumWidth = Math.Min(width, 100);
        _grid.Columns[name].AutoSizeMode = mode;
        if (mode == DataGridViewAutoSizeColumnMode.None) _grid.Columns[name].Width = width;
    }

    private static int ProgressPercent(DataRow row)
    {
        if (SafeInt(row, "IsUnlocked") == 1) return 100;
        var target = Math.Max(1, SafeInt(row, "Target"));
        return Math.Max(0, Math.Min(100, SafeInt(row, "Progress") * 100 / target));
    }

    private static string CategoryDisplay(string category)
    {
        return category switch
        {
            "Finance" => "記帳財務",
            "Todo" => "待辦任務",
            "Course" => "課表課程",
            "Budget" => "預算報表",
            "Report" => "預算報表",
            "Family" => "家庭協作",
            "Calendar" => "行事曆",
            "Pet" => "寵物收藏",
            "Reward" => "獎勵點數",
            "LongTerm" => "長期養成",
            _ => "其他"
        };
    }

    private static float FitSummaryFont(string value)
    {
        var len = (value ?? "").Length;
        return len >= 14 ? 11.5f : len >= 10 ? 13.2f : 15.6f;
    }

    private static string TextValue(DataRow row, string column)
    {
        return row.Table.Columns.Contains(column) ? Convert.ToString(row[column]) ?? "" : "";
    }

    private static int SafeInt(DataRow row, string column)
    {
        if (row.Table.Columns.Contains(column) && int.TryParse(Convert.ToString(row[column]), out var v)) return v;
        return 0;
    }

    private static int SafeInt(object? value)
    {
        return int.TryParse(Convert.ToString(value), out var v) ? v : 0;
    }
}


public sealed class PetAvatarArt : Control
{
    public string Species { get; set; } = "Rabbit";
    public string Rarity { get; set; } = "Common";
    public string PetName { get; set; } = "";

    public PetAvatarArt()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        DoubleBuffered = true;
        ResizeRedraw = true;
        MinimumSize = new Size(42, 42);
        BackColor = Color.FromArgb(255, 247, 237);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        using (var canvas = new SolidBrush(BackColor))
        {
            g.FillRectangle(canvas, ClientRectangle);
        }
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        var side = Math.Max(10, Math.Min(ClientSize.Width, ClientSize.Height) - 6);
        var x = (ClientSize.Width - side) / 2f;
        var y = (ClientSize.Height - side) / 2f;
        var r = new RectangleF(x, y, side, side);

        using (var bg = new SolidBrush(RarityBackColor(Rarity)))
        using (var pen = new Pen(RarityBorderColor(Rarity), Math.Max(2f, side / 32f)))
        using (var path = RoundedRect(r, side * 0.22f))
        {
            g.FillPath(bg, path);
            g.DrawPath(pen, path);
        }

        var inner = RectangleF.Inflate(r, -side * 0.08f, -side * 0.08f);
        switch ((Species ?? "").Trim())
        {
            case "Rabbit": DrawRabbit(g, inner); break;
            case "Penguin": DrawPenguin(g, inner); break;
            case "Fox": DrawFox(g, inner); break;
            case "Dragon": DrawDragon(g, inner); break;
            case "Whale": DrawWhale(g, inner); break;
            case "Cat": DrawCat(g, inner); break;
            default: DrawPaw(g, inner); break;
        }
    }

    private static Color RarityBackColor(string rarity) => rarity switch
    {
        "Legendary" => Color.FromArgb(255, 251, 235),
        "Epic" => Color.FromArgb(245, 243, 255),
        "Rare" => Color.FromArgb(239, 246, 255),
        _ => Color.FromArgb(248, 250, 252)
    };

    private static Color RarityBorderColor(string rarity) => rarity switch
    {
        "Legendary" => Color.FromArgb(245, 158, 11),
        "Epic" => Color.FromArgb(139, 92, 246),
        "Rare" => Color.FromArgb(59, 130, 246),
        _ => Color.FromArgb(148, 163, 184)
    };

    private static System.Drawing.Drawing2D.GraphicsPath RoundedRect(RectangleF rect, float radius)
    {
        var path = new System.Drawing.Drawing2D.GraphicsPath();
        var d = radius * 2f;
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static RectangleF Rect(RectangleF r, float x, float y, float w, float h)
    {
        return new RectangleF(r.X + r.Width * x, r.Y + r.Height * y, r.Width * w, r.Height * h);
    }

    private static void FillEllipse(Graphics g, Color color, RectangleF rect)
    {
        using var b = new SolidBrush(color);
        g.FillEllipse(b, rect);
    }

    private static void FillPolygon(Graphics g, Color color, params PointF[] points)
    {
        using var b = new SolidBrush(color);
        g.FillPolygon(b, points);
    }

    private static void DrawLine(Graphics g, Color color, float width, PointF p1, PointF p2)
    {
        using var pen = new Pen(color, width)
        {
            StartCap = System.Drawing.Drawing2D.LineCap.Round,
            EndCap = System.Drawing.Drawing2D.LineCap.Round
        };
        g.DrawLine(pen, p1, p2);
    }

    private static void DrawRabbit(Graphics g, RectangleF r)
    {
        var white = Color.White;
        var pink = Color.FromArgb(251, 207, 232);
        var line = Color.FromArgb(120, 53, 15);
        FillEllipse(g, white, Rect(r, .22f, .28f, .56f, .58f));
        FillEllipse(g, white, Rect(r, .22f, .02f, .18f, .42f));
        FillEllipse(g, white, Rect(r, .60f, .02f, .18f, .42f));
        FillEllipse(g, pink, Rect(r, .265f, .09f, .09f, .28f));
        FillEllipse(g, pink, Rect(r, .645f, .09f, .09f, .28f));
        FillEllipse(g, Color.FromArgb(30, 41, 59), Rect(r, .38f, .48f, .07f, .08f));
        FillEllipse(g, Color.FromArgb(30, 41, 59), Rect(r, .56f, .48f, .07f, .08f));
        FillEllipse(g, Color.FromArgb(244, 114, 182), Rect(r, .475f, .57f, .06f, .045f));
        DrawLine(g, line, Math.Max(1.5f, r.Width / 42f), new PointF(r.X + r.Width * .505f, r.Y + r.Height * .61f), new PointF(r.X + r.Width * .505f, r.Y + r.Height * .68f));
        DrawLine(g, line, Math.Max(1.5f, r.Width / 42f), new PointF(r.X + r.Width * .505f, r.Y + r.Height * .68f), new PointF(r.X + r.Width * .43f, r.Y + r.Height * .72f));
        DrawLine(g, line, Math.Max(1.5f, r.Width / 42f), new PointF(r.X + r.Width * .505f, r.Y + r.Height * .68f), new PointF(r.X + r.Width * .58f, r.Y + r.Height * .72f));
        FillEllipse(g, Color.FromArgb(254, 205, 211), Rect(r, .27f, .59f, .10f, .07f));
        FillEllipse(g, Color.FromArgb(254, 205, 211), Rect(r, .64f, .59f, .10f, .07f));
    }

    private static void DrawPenguin(Graphics g, RectangleF r)
    {
        var dark = Color.FromArgb(30, 41, 59);
        var white = Color.White;
        var orange = Color.FromArgb(251, 146, 60);
        FillEllipse(g, dark, Rect(r, .19f, .12f, .62f, .74f));
        FillEllipse(g, white, Rect(r, .31f, .36f, .38f, .42f));
        FillEllipse(g, white, Rect(r, .34f, .25f, .13f, .14f));
        FillEllipse(g, white, Rect(r, .53f, .25f, .13f, .14f));
        FillEllipse(g, dark, Rect(r, .38f, .29f, .055f, .06f));
        FillEllipse(g, dark, Rect(r, .57f, .29f, .055f, .06f));
        FillPolygon(g, orange,
            new PointF(r.X + r.Width * .50f, r.Y + r.Height * .39f),
            new PointF(r.X + r.Width * .43f, r.Y + r.Height * .47f),
            new PointF(r.X + r.Width * .57f, r.Y + r.Height * .47f));
        FillEllipse(g, orange, Rect(r, .30f, .80f, .18f, .08f));
        FillEllipse(g, orange, Rect(r, .52f, .80f, .18f, .08f));
        FillEllipse(g, Color.FromArgb(15, 23, 42), Rect(r, .09f, .44f, .18f, .28f));
        FillEllipse(g, Color.FromArgb(15, 23, 42), Rect(r, .73f, .44f, .18f, .28f));
    }

    private static void DrawFox(Graphics g, RectangleF r)
    {
        var orange = Color.FromArgb(249, 115, 22);
        var cream = Color.FromArgb(255, 247, 237);
        var dark = Color.FromArgb(67, 56, 202);
        FillPolygon(g, orange,
            new PointF(r.X + r.Width * .16f, r.Y + r.Height * .32f),
            new PointF(r.X + r.Width * .31f, r.Y + r.Height * .05f),
            new PointF(r.X + r.Width * .50f, r.Y + r.Height * .22f),
            new PointF(r.X + r.Width * .69f, r.Y + r.Height * .05f),
            new PointF(r.X + r.Width * .84f, r.Y + r.Height * .32f),
            new PointF(r.X + r.Width * .74f, r.Y + r.Height * .76f),
            new PointF(r.X + r.Width * .50f, r.Y + r.Height * .90f),
            new PointF(r.X + r.Width * .26f, r.Y + r.Height * .76f));
        FillPolygon(g, cream,
            new PointF(r.X + r.Width * .30f, r.Y + r.Height * .45f),
            new PointF(r.X + r.Width * .50f, r.Y + r.Height * .61f),
            new PointF(r.X + r.Width * .70f, r.Y + r.Height * .45f),
            new PointF(r.X + r.Width * .60f, r.Y + r.Height * .79f),
            new PointF(r.X + r.Width * .50f, r.Y + r.Height * .87f),
            new PointF(r.X + r.Width * .40f, r.Y + r.Height * .79f));
        FillEllipse(g, Color.FromArgb(15, 23, 42), Rect(r, .36f, .42f, .07f, .075f));
        FillEllipse(g, Color.FromArgb(15, 23, 42), Rect(r, .57f, .42f, .07f, .075f));
        FillEllipse(g, Color.FromArgb(15, 23, 42), Rect(r, .47f, .61f, .06f, .045f));
        DrawLine(g, dark, Math.Max(1.5f, r.Width / 42f), new PointF(r.X + r.Width * .50f, r.Y + r.Height * .66f), new PointF(r.X + r.Width * .50f, r.Y + r.Height * .73f));
    }

    private static void DrawDragon(Graphics g, RectangleF r)
    {
        var green = Color.FromArgb(34, 197, 94);
        var darkGreen = Color.FromArgb(21, 128, 61);
        var yellow = Color.FromArgb(254, 240, 138);
        FillEllipse(g, green, Rect(r, .22f, .22f, .58f, .58f));
        FillPolygon(g, Color.FromArgb(254, 215, 170),
            new PointF(r.X + r.Width * .34f, r.Y + r.Height * .20f),
            new PointF(r.X + r.Width * .39f, r.Y + r.Height * .02f),
            new PointF(r.X + r.Width * .46f, r.Y + r.Height * .22f));
        FillPolygon(g, Color.FromArgb(254, 215, 170),
            new PointF(r.X + r.Width * .54f, r.Y + r.Height * .22f),
            new PointF(r.X + r.Width * .61f, r.Y + r.Height * .02f),
            new PointF(r.X + r.Width * .66f, r.Y + r.Height * .20f));
        FillPolygon(g, yellow,
            new PointF(r.X + r.Width * .50f, r.Y + r.Height * .13f),
            new PointF(r.X + r.Width * .44f, r.Y + r.Height * .24f),
            new PointF(r.X + r.Width * .56f, r.Y + r.Height * .24f));
        FillEllipse(g, Color.FromArgb(15, 23, 42), Rect(r, .38f, .45f, .065f, .075f));
        FillEllipse(g, Color.FromArgb(15, 23, 42), Rect(r, .56f, .45f, .065f, .075f));
        FillEllipse(g, Color.FromArgb(22, 101, 52), Rect(r, .45f, .58f, .04f, .035f));
        FillEllipse(g, Color.FromArgb(22, 101, 52), Rect(r, .53f, .58f, .04f, .035f));
        DrawLine(g, darkGreen, Math.Max(1.5f, r.Width / 40f), new PointF(r.X + r.Width * .43f, r.Y + r.Height * .68f), new PointF(r.X + r.Width * .57f, r.Y + r.Height * .68f));
        FillPolygon(g, Color.FromArgb(187, 247, 208),
            new PointF(r.X + r.Width * .17f, r.Y + r.Height * .44f),
            new PointF(r.X + r.Width * .02f, r.Y + r.Height * .30f),
            new PointF(r.X + r.Width * .11f, r.Y + r.Height * .67f));
        FillPolygon(g, Color.FromArgb(187, 247, 208),
            new PointF(r.X + r.Width * .83f, r.Y + r.Height * .44f),
            new PointF(r.X + r.Width * .98f, r.Y + r.Height * .30f),
            new PointF(r.X + r.Width * .89f, r.Y + r.Height * .67f));
    }

    private static void DrawWhale(Graphics g, RectangleF r)
    {
        var blue = Color.FromArgb(59, 130, 246);
        var light = Color.FromArgb(191, 219, 254);
        FillEllipse(g, blue, Rect(r, .12f, .32f, .70f, .42f));
        FillPolygon(g, blue,
            new PointF(r.X + r.Width * .78f, r.Y + r.Height * .50f),
            new PointF(r.X + r.Width * .96f, r.Y + r.Height * .34f),
            new PointF(r.X + r.Width * .93f, r.Y + r.Height * .53f),
            new PointF(r.X + r.Width * .98f, r.Y + r.Height * .72f));
        FillEllipse(g, light, Rect(r, .30f, .54f, .32f, .16f));
        FillEllipse(g, Color.FromArgb(15, 23, 42), Rect(r, .28f, .45f, .045f, .05f));
        DrawLine(g, Color.FromArgb(30, 64, 175), Math.Max(1.5f, r.Width / 44f), new PointF(r.X + r.Width * .41f, r.Y + r.Height * .40f), new PointF(r.X + r.Width * .57f, r.Y + r.Height * .40f));
        DrawLine(g, Color.FromArgb(96, 165, 250), Math.Max(2f, r.Width / 28f), new PointF(r.X + r.Width * .50f, r.Y + r.Height * .27f), new PointF(r.X + r.Width * .50f, r.Y + r.Height * .12f));
        DrawLine(g, Color.FromArgb(96, 165, 250), Math.Max(1.5f, r.Width / 36f), new PointF(r.X + r.Width * .50f, r.Y + r.Height * .13f), new PointF(r.X + r.Width * .43f, r.Y + r.Height * .07f));
        DrawLine(g, Color.FromArgb(96, 165, 250), Math.Max(1.5f, r.Width / 36f), new PointF(r.X + r.Width * .50f, r.Y + r.Height * .13f), new PointF(r.X + r.Width * .57f, r.Y + r.Height * .07f));
    }

    private static void DrawCat(Graphics g, RectangleF r)
    {
        var gray = Color.FromArgb(148, 163, 184);
        var pink = Color.FromArgb(251, 207, 232);
        FillPolygon(g, gray,
            new PointF(r.X + r.Width * .25f, r.Y + r.Height * .33f),
            new PointF(r.X + r.Width * .32f, r.Y + r.Height * .08f),
            new PointF(r.X + r.Width * .46f, r.Y + r.Height * .31f));
        FillPolygon(g, gray,
            new PointF(r.X + r.Width * .54f, r.Y + r.Height * .31f),
            new PointF(r.X + r.Width * .68f, r.Y + r.Height * .08f),
            new PointF(r.X + r.Width * .75f, r.Y + r.Height * .33f));
        FillEllipse(g, gray, Rect(r, .20f, .22f, .60f, .60f));
        FillPolygon(g, pink,
            new PointF(r.X + r.Width * .31f, r.Y + r.Height * .29f),
            new PointF(r.X + r.Width * .34f, r.Y + r.Height * .17f),
            new PointF(r.X + r.Width * .42f, r.Y + r.Height * .30f));
        FillPolygon(g, pink,
            new PointF(r.X + r.Width * .58f, r.Y + r.Height * .30f),
            new PointF(r.X + r.Width * .66f, r.Y + r.Height * .17f),
            new PointF(r.X + r.Width * .69f, r.Y + r.Height * .29f));
        FillEllipse(g, Color.FromArgb(15, 23, 42), Rect(r, .37f, .47f, .055f, .07f));
        FillEllipse(g, Color.FromArgb(15, 23, 42), Rect(r, .58f, .47f, .055f, .07f));
        FillEllipse(g, Color.FromArgb(244, 114, 182), Rect(r, .48f, .58f, .05f, .04f));
        DrawLine(g, Color.FromArgb(51, 65, 85), Math.Max(1.2f, r.Width / 48f), new PointF(r.X + r.Width * .35f, r.Y + r.Height * .62f), new PointF(r.X + r.Width * .20f, r.Y + r.Height * .58f));
        DrawLine(g, Color.FromArgb(51, 65, 85), Math.Max(1.2f, r.Width / 48f), new PointF(r.X + r.Width * .65f, r.Y + r.Height * .62f), new PointF(r.X + r.Width * .80f, r.Y + r.Height * .58f));
    }

    private static void DrawPaw(Graphics g, RectangleF r)
    {
        var brown = Color.FromArgb(154, 52, 18);
        FillEllipse(g, brown, Rect(r, .34f, .44f, .32f, .30f));
        FillEllipse(g, brown, Rect(r, .22f, .28f, .14f, .16f));
        FillEllipse(g, brown, Rect(r, .40f, .20f, .14f, .16f));
        FillEllipse(g, brown, Rect(r, .60f, .28f, .14f, .16f));
    }
}

public sealed class RewardLogControl : UserControl
{
    private readonly AppSession _session;
    private readonly int _targetUserId;
    private readonly DataGridView _grid = Ui.Grid();
    private readonly FlowLayoutPanel _summaryCards = new();
    private readonly ComboBox _rangeFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 124, Height = 34 };
    private readonly ComboBox _actionFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150, Height = 34 };
    private readonly TextBox _keyword = new() { Width = 250, Height = 34, PlaceholderText = "搜尋動作 / 訊息" };
    private readonly Label _detailLabel = new()
    {
        Dock = DockStyle.Fill,
        AutoEllipsis = true,
        Font = new Font("Microsoft JhengHei UI", 10.2f),
        ForeColor = Color.FromArgb(51, 65, 85),
        BackColor = Color.FromArgb(248, 250, 252),
        Padding = new Padding(14, 8, 14, 8),
        TextAlign = ContentAlignment.MiddleLeft
    };
    private readonly PetAvatarArt _petAvatarLabel = new()
    {
        Dock = DockStyle.Fill,
        BackColor = Color.FromArgb(255, 247, 237),
        Margin = new Padding(0)
    };
    private readonly Label _petNameLabel = new()
    {
        Dock = DockStyle.Fill,
        AutoEllipsis = true,
        Font = new Font("Microsoft JhengHei UI", 19.5f, FontStyle.Bold),
        ForeColor = Color.FromArgb(124, 45, 18),
        TextAlign = ContentAlignment.MiddleLeft
    };
    private readonly Label _petStatsLabel = new()
    {
        Dock = DockStyle.Fill,
        AutoEllipsis = false,
        Font = new Font("Microsoft JhengHei UI", 10.8f, FontStyle.Bold),
        ForeColor = Color.FromArgb(51, 65, 85),
        TextAlign = ContentAlignment.MiddleLeft,
        BackColor = Color.FromArgb(248, 250, 252)
    };
    private readonly Label _petSpeechLabel = new()
    {
        Dock = DockStyle.Fill,
        AutoEllipsis = false,
        Font = new Font("Microsoft JhengHei UI", 9.8f),
        ForeColor = Color.FromArgb(120, 53, 15),
        TextAlign = ContentAlignment.MiddleCenter,
        BackColor = Color.FromArgb(255, 247, 237)
    };
    private readonly Label _petHintLabel = new()
    {
        Dock = DockStyle.Fill,
        AutoEllipsis = false,
        Font = new Font("Microsoft JhengHei UI", 9.3f),
        ForeColor = Color.FromArgb(100, 116, 139),
        TextAlign = ContentAlignment.MiddleLeft
    };
    private readonly FlowLayoutPanel _petCollection = new()
    {
        Dock = DockStyle.Fill,
        WrapContents = true,
        AutoScroll = true,
        FlowDirection = FlowDirection.LeftToRight,
        BackColor = Color.White,
        Padding = new Padding(0, 4, 0, 0)
    };
    private string _activePetCode = "";
    private DataTable _rawLogs = new();

    public RewardLogControl(AppSession session)
    {
        _session = session;
        _targetUserId = session.CurrentMode == "ParentViewStudentMode" ? session.SelectedTargetUserId : session.CurrentUser.UserId;
        Font = new Font("Microsoft JhengHei UI", 10);
        BackColor = Color.FromArgb(248, 250, 252);

        ConfigureControls();
        Controls.Add(BuildBody());
        LoadLogs();
        UiSmooth.Enable(this);
    }

    private void ConfigureControls()
    {
        _rangeFilter.Items.AddRange(new object[] { "全部紀錄", "今天", "本月" });
        _rangeFilter.SelectedIndex = 0;
        _rangeFilter.SelectedIndexChanged += (_, _) => ApplyFilters();

        _actionFilter.Items.Add("全部動作");
        _actionFilter.SelectedIndex = 0;
        _actionFilter.SelectedIndexChanged += ActionFilterChanged;
        _keyword.TextChanged += (_, _) => ApplyFilters();

        _grid.ReadOnly = true;
        _grid.MultiSelect = false;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.RowHeadersVisible = false;
        _grid.BackgroundColor = Color.White;
        _grid.BorderStyle = BorderStyle.None;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        _grid.ScrollBars = ScrollBars.Both;
        _grid.RowTemplate.Height = 40;
        _grid.DataBindingComplete += (_, _) => FormatRewardGrid();
        _grid.SelectionChanged += (_, _) => UpdateSelectedRewardDetail();
        _grid.CellDoubleClick += (_, _) => CopySelectedRewardMessage();
    }

    private Control BuildBody()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(18),
            BackColor = Color.FromArgb(248, 250, 252)
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 410));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        root.Controls.Add(BuildHeroCard(), 0, 0);
        root.Controls.Add(BuildPetCard(), 0, 1);
        root.Controls.Add(BuildLogListCard(), 0, 2);
        return root;
    }

    private Control BuildHeroCard()
    {
        var card = Card(Color.White, Color.FromArgb(191, 219, 254), new Padding(22, 14, 22, 14), new Padding(0, 0, 0, 14));
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.White
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));

        var titleBox = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.White
        };
        titleBox.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        titleBox.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        titleBox.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Text = "✨ 獎勵訊息中心",
            Font = new Font("Microsoft JhengHei UI", 22.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(37, 99, 235),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        }, 0, 0);
        titleBox.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Text = "每次完成記帳、待辦、預算或報表操作，系統會留下點數、鼓勵訊息，也可能解鎖特別寵物。下方可以直接餵食、補水與陪玩。",
            Font = new Font("Microsoft JhengHei UI", 10.5f),
            ForeColor = Color.FromArgb(100, 116, 139),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        }, 0, 1);

        var hint = Card(Color.FromArgb(239, 246, 255), Color.FromArgb(191, 219, 254), new Padding(16, 10, 16, 10), new Padding(10, 0, 0, 0));
        hint.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Text = "操作：點數會解鎖寵物；寵物每 6 小時會自然消耗飽食 / 水分 / 心情，記得餵食、補水、陪玩。獎勵紀錄可依今天 / 本月篩選。",
            Font = new Font("Microsoft JhengHei UI", 10.2f),
            ForeColor = Color.FromArgb(30, 64, 175),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        });

        layout.Controls.Add(titleBox, 0, 0);
        layout.Controls.Add(hint, 1, 0);
        card.Controls.Add(layout);
        return card;
    }

    private Control BuildSummaryStrip()
    {
        var card = Card(Color.White, Color.FromArgb(226, 232, 240), new Padding(14, 10, 14, 10), new Padding(0, 0, 0, 12));
        _summaryCards.Dock = DockStyle.Fill;
        _summaryCards.WrapContents = false;
        _summaryCards.AutoScroll = false;
        _summaryCards.BackColor = Color.White;
        _summaryCards.Padding = new Padding(0);
        _summaryCards.Resize += (_, _) => ResizeSummaryCards();
        card.Controls.Add(_summaryCards);
        return card;
    }

    private Control BuildLogListCard()
    {
        var card = Card(Color.White, Color.FromArgb(226, 232, 240), new Padding(18), new Padding(0));
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Color.White
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));

        layout.Controls.Add(BuildToolbar(), 0, 0);
        layout.Controls.Add(_grid, 0, 1);
        layout.Controls.Add(_detailLabel, 0, 2);
        card.Controls.Add(layout);
        return card;
    }

    private Control BuildToolbar()
    {
        var bar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 7,
            RowCount = 1,
            BackColor = Color.White,
            Padding = new Padding(0, 4, 0, 10)
        };
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 132));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 158));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 94));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 116));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 94));
        bar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var title = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 1,
            BackColor = Color.White
        };
        title.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        title.Controls.Add(new Label
        {
            Text = "獎勵紀錄",
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 15.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        }, 0, 0);
        title.Controls.Add(new Label
        {
            Text = "訊息欄會自動撐滿寬度；完整訊息顯示在下方，不會再被表格裁切。",
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 9.6f),
            ForeColor = Color.FromArgb(100, 116, 139),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        }, 0, 1);

        var reset = ToolButton("重設", Color.FromArgb(219, 234, 254), Color.FromArgb(30, 64, 175));
        var copy = ToolButton("複製訊息", Color.FromArgb(254, 249, 195), Color.FromArgb(133, 77, 14));
        var refresh = ToolButton("更新", Color.FromArgb(59, 130, 246), Color.White);
        reset.Click += (_, _) =>
        {
            _keyword.Clear();
            _rangeFilter.SelectedIndex = 0;
            _actionFilter.SelectedIndex = 0;
            ApplyFilters();
        };
        copy.Click += (_, _) => CopySelectedRewardMessage();
        refresh.Click += (_, _) => LoadLogs();

        _keyword.Margin = new Padding(8, 8, 8, 0);
        _rangeFilter.Margin = new Padding(8, 16, 8, 0);
        _actionFilter.Margin = new Padding(8, 16, 8, 0);
        reset.Margin = new Padding(8, 8, 0, 0);
        copy.Margin = new Padding(8, 16, 0, 0);
        refresh.Margin = new Padding(8, 8, 0, 0);

        bar.Controls.Add(title, 0, 0);
        bar.Controls.Add(_keyword, 1, 0);
        bar.Controls.Add(_rangeFilter, 2, 0);
        bar.Controls.Add(_actionFilter, 3, 0);
        bar.Controls.Add(reset, 4, 0);
        bar.Controls.Add(copy, 5, 0);
        bar.Controls.Add(refresh, 6, 0);
        return bar;
    }

    private void LoadLogs()
    {
        try
        {
            RewardService.EnsurePetTables();
            RewardService.EnsureStarterPet(_targetUserId);
            RewardService.MaybeUnlockPetsForPoints(_targetUserId);
        }
        catch
        {
            // 寵物獎勵是輔助功能，載入失敗時仍保留獎勵紀錄頁可用。
        }

        _rawLogs = DatabaseHelper.ExecuteQuery(
            "SELECT RewardId, Date, ActionType, Points, IFNULL(Message,'') AS Message FROM RewardLogs WHERE UserId=@u ORDER BY RewardId DESC",
            DatabaseHelper.P("@u", _targetUserId));

        RefreshActionFilterItems();
        RefreshPetArea();
        ApplyFilters();
    }

    private void RefreshActionFilterItems()
    {
        var current = _actionFilter.Text;
        _actionFilter.SelectedIndexChanged -= ActionFilterChanged;
        _actionFilter.Items.Clear();
        _actionFilter.Items.Add("全部動作");
        foreach (var action in _rawLogs.AsEnumerable()
                     .Select(r => TextValue(r, "ActionType"))
                     .Where(x => !string.IsNullOrWhiteSpace(x))
                     .Distinct()
                     .OrderBy(x => x))
        {
            _actionFilter.Items.Add(action);
        }
        _actionFilter.SelectedIndex = _actionFilter.Items.Contains(current) ? _actionFilter.Items.IndexOf(current) : 0;
        _actionFilter.SelectedIndexChanged += ActionFilterChanged;
    }

    private void ActionFilterChanged(object? sender, EventArgs e) => ApplyFilters();

    private void ApplyFilters()
    {
        if (_rawLogs.Columns.Count == 0) return;

        var view = new DataTable();
        view.Columns.Add("日期");
        view.Columns.Add("動作");
        view.Columns.Add("點數", typeof(int));
        view.Columns.Add("訊息");
        view.Columns.Add("RewardId", typeof(int));

        var keyword = _keyword.Text.Trim();
        var actionFilter = _actionFilter.Text;
        var rangeFilter = _rangeFilter.Text;
        var today = DateTime.Today.ToString("yyyy-MM-dd");
        var month = DateTime.Today.ToString("yyyy-MM");

        foreach (DataRow row in _rawLogs.Rows)
        {
            var date = TextValue(row, "Date");
            var action = TextValue(row, "ActionType");
            var message = TextValue(row, "Message");
            var points = SafeInt(row, "Points");
            if (string.IsNullOrWhiteSpace(message)) message = RewardFallbackMessage(action, points);

            if (rangeFilter == "今天" && date != today) continue;
            if (rangeFilter == "本月" && !date.StartsWith(month, StringComparison.Ordinal)) continue;
            if (actionFilter != "全部動作" && action != actionFilter) continue;
            if (!string.IsNullOrWhiteSpace(keyword) &&
                !date.Contains(keyword, StringComparison.OrdinalIgnoreCase) &&
                !action.Contains(keyword, StringComparison.OrdinalIgnoreCase) &&
                !message.Contains(keyword, StringComparison.OrdinalIgnoreCase)) continue;

            view.Rows.Add(date, action, points, message, SafeInt(row, "RewardId"));
        }

        _grid.DataSource = view;
        FormatRewardGrid();
        UpdateSelectedRewardDetail();
    }

    private static string RewardFallbackMessage(string action, int points)
    {
        return action switch
        {
            "每日登入" => "今天也登入整理生活，先從一件小事開始就很好。",
            "設定預算" => "預算已更新，這個月的花費方向更清楚了。",
            "記帳" or "新增記帳" or "餵食寵物" or "寵物補水" or "陪寵物玩" => "這筆操作已完成，系統已幫你記錄努力成果。",
            "解鎖寵物" => "新的寵物已加入收藏，可以到上方寵物區切換照顧。",
            _ => points > 0 ? $"完成「{action}」，獲得 {points} 點獎勵。" : $"完成「{action}」，已留下紀錄。"
        };
    }

    private void RefreshSummaryCards()
    {
        var stats = DatabaseHelper.ExecuteQuery("SELECT TotalPoints, Level FROM UserStats WHERE UserId=@u", DatabaseHelper.P("@u", _targetUserId));
        var points = stats.Rows.Count == 0 ? 0 : SafeInt(stats.Rows[0], "TotalPoints");
        var level = stats.Rows.Count == 0 ? 1 : Math.Max(1, SafeInt(stats.Rows[0], "Level"));
        var today = DateTime.Today.ToString("yyyy-MM-dd");
        var month = DateTime.Today.ToString("yyyy-MM");
        var todayPoints = _rawLogs.AsEnumerable().Where(r => TextValue(r, "Date") == today).Sum(r => SafeInt(r, "Points"));
        var monthPoints = _rawLogs.AsEnumerable().Where(r => TextValue(r, "Date").StartsWith(month, StringComparison.Ordinal)).Sum(r => SafeInt(r, "Points"));
        _summaryCards.Controls.Clear();
        _summaryCards.Controls.Add(SummaryCard("累積點數", $"{points:N0} pts", "目前所有獎勵點數", Color.FromArgb(219, 234, 254), Color.FromArgb(30, 64, 175)));
        _summaryCards.Controls.Add(SummaryCard("目前等級", $"Lv.{level}", "等級會跟著點數提升", Color.FromArgb(237, 233, 254), Color.FromArgb(91, 33, 182)));
        _summaryCards.Controls.Add(SummaryCard("今天獲得", $"+{todayPoints:N0}", todayPoints > 0 ? "今天已經有新增點數" : "今天完成任務後會累積", Color.FromArgb(220, 252, 231), Color.FromArgb(22, 101, 52)));
        _summaryCards.Controls.Add(SummaryCard("本月獲得", $"+{monthPoints:N0}", "本月努力成果統計", Color.FromArgb(254, 249, 195), Color.FromArgb(133, 77, 14)));
        ResizeSummaryCards();
    }

    private void ResizeSummaryCards()
    {
        if (_summaryCards.Controls.Count == 0) return;

        var count = _summaryCards.Controls.Count;
        var gap = 12;
        var availableWidth = Math.Max(1, _summaryCards.ClientSize.Width);
        var availableHeight = Math.Max(1, _summaryCards.ClientSize.Height - 4);

        // 不再硬塞 78px 以上，避免父容器高度不足時卡到下緣。
        var width = Math.Max(144, (availableWidth - gap * (count - 1)) / Math.Max(1, count));
        var height = availableHeight;

        foreach (Control control in _summaryCards.Controls)
        {
            control.Width = width;
            control.Height = height;
            control.Margin = new Padding(0, 0, gap, 0);
        }
    }

    private void FormatRewardGrid()
    {
        if (_grid.Columns.Count == 0) return;

        _grid.EnableHeadersVisualStyles = false;
        _grid.ColumnHeadersHeight = 40;
        _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(239, 246, 255);
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(37, 99, 235);
        _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft JhengHei UI", 10.2f, FontStyle.Bold);
        _grid.DefaultCellStyle.Font = new Font("Microsoft JhengHei UI", 10.0f);
        _grid.DefaultCellStyle.Padding = new Padding(8, 4, 8, 4);
        _grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(191, 219, 254);
        _grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(15, 23, 42);
        _grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
        _grid.GridColor = Color.FromArgb(226, 232, 240);
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;

        foreach (DataGridViewColumn col in _grid.Columns)
        {
            col.SortMode = DataGridViewColumnSortMode.NotSortable;
            col.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            col.MinimumWidth = 70;
        }

        SetColumn("日期", 116, DataGridViewAutoSizeColumnMode.None);
        SetColumn("動作", 150, DataGridViewAutoSizeColumnMode.None);
        SetColumn("點數", 90, DataGridViewAutoSizeColumnMode.None);
        SetColumn("訊息", 520, DataGridViewAutoSizeColumnMode.Fill);
        if (_grid.Columns.Contains("RewardId")) _grid.Columns["RewardId"].Visible = false;

        if (_grid.Columns.Contains("點數"))
        {
            _grid.Columns["點數"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _grid.Columns["點數"].DefaultCellStyle.Format = "+#,##0;-#,##0;0";
        }

        foreach (DataGridViewRow row in _grid.Rows)
        {
            if (row.IsNewRow) continue;
            var action = Convert.ToString(row.Cells["動作"].Value) ?? "";
            row.DefaultCellStyle.BackColor = ActionSoftColor(action);
            row.Cells["動作"].Style.Font = new Font("Microsoft JhengHei UI", 10.0f, FontStyle.Bold);
            row.Cells["點數"].Style.Font = new Font("Microsoft JhengHei UI", 10.0f, FontStyle.Bold);
            row.Cells["點數"].Style.ForeColor = Color.FromArgb(22, 101, 52);
            row.Cells["訊息"].Style.WrapMode = DataGridViewTriState.False;
        }
    }

    private void UpdateSelectedRewardDetail()
    {
        if (_grid.CurrentRow == null || _grid.CurrentRow.IsNewRow)
        {
            _detailLabel.Text = "點選一筆獎勵紀錄，可在這裡看到完整鼓勵訊息；雙擊列可以直接複製。";
            return;
        }

        var date = Convert.ToString(_grid.CurrentRow.Cells["日期"].Value) ?? "";
        var action = Convert.ToString(_grid.CurrentRow.Cells["動作"].Value) ?? "";
        var points = SafeInt(_grid.CurrentRow.Cells["點數"].Value);
        var message = Convert.ToString(_grid.CurrentRow.Cells["訊息"].Value) ?? "";
        _detailLabel.Text = $"{date}｜{action}｜+{points:N0} 點\n{message}";
    }

    private void CopySelectedRewardMessage()
    {
        if (_grid.CurrentRow == null || _grid.CurrentRow.IsNewRow)
        {
            MessageBox.Show("請先選取一筆獎勵紀錄。", "尚未選取", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var date = Convert.ToString(_grid.CurrentRow.Cells["日期"].Value) ?? "";
        var action = Convert.ToString(_grid.CurrentRow.Cells["動作"].Value) ?? "";
        var points = SafeInt(_grid.CurrentRow.Cells["點數"].Value);
        var message = Convert.ToString(_grid.CurrentRow.Cells["訊息"].Value) ?? "";
        var copyText = $"{date}｜{action}｜+{points:N0} 點｜{message}";
        try
        {
            Clipboard.SetText(copyText);
            _detailLabel.Text = "已複製：" + copyText;
        }
        catch (Exception ex)
        {
            MessageBox.Show("複製失敗：" + ex.Message, "複製失敗", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private Control BuildPetCard()
    {
        var card = Card(Color.White, Color.FromArgb(253, 186, 116), new Padding(16, 12, 16, 12), new Padding(0, 0, 0, 12));
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.White
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));

        var activeBox = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = Color.White,
            Padding = new Padding(0, 0, 14, 0)
        };
        activeBox.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        activeBox.RowStyles.Add(new RowStyle(SizeType.Absolute, 174));
        activeBox.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        activeBox.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        activeBox.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Text = "🐾 目前照顧的寵物",
            Font = new Font("Microsoft JhengHei UI", 13.0f, FontStyle.Bold),
            ForeColor = Color.FromArgb(154, 52, 18),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        }, 0, 0);

        var heroLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.White,
            Margin = new Padding(0, 0, 0, 8)
        };
        heroLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 210));
        heroLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var petStage = new CutePanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(255, 247, 237),
            BorderColor = Color.FromArgb(253, 186, 116),
            BorderThickness = 1,
            CornerRadius = 22,
            Padding = new Padding(12, 10, 12, 10),
            Margin = new Padding(0, 0, 14, 0)
        };
        var petStageLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.FromArgb(255, 247, 237)
        };
        petStageLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        petStageLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        petStageLayout.Controls.Add(_petAvatarLabel, 0, 0);
        petStageLayout.Controls.Add(_petSpeechLabel, 0, 1);
        petStage.Controls.Add(petStageLayout);

        var petInfo = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = Color.White,
            Margin = new Padding(0)
        };
        petInfo.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        petInfo.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        petInfo.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        petInfo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        petInfo.Controls.Add(_petNameLabel, 0, 0);
        petInfo.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Text = "右側可以直接切換寵物；下方三個按鈕會作用在目前選中的寵物。",
            Font = new Font("Microsoft JhengHei UI", 9.4f),
            ForeColor = Color.FromArgb(120, 53, 15),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        }, 0, 1);

        var statPill = new CutePanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(248, 250, 252),
            BorderColor = Color.FromArgb(226, 232, 240),
            BorderThickness = 1,
            CornerRadius = 16,
            Padding = new Padding(12, 4, 12, 4),
            Margin = new Padding(0, 2, 0, 6)
        };
        statPill.Controls.Add(_petStatsLabel);
        petInfo.Controls.Add(statPill, 0, 2);
        petInfo.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Text = "橘色外框代表目前選中的寵物；點數越高，可以解鎖越稀有的夥伴。",
            Font = new Font("Microsoft JhengHei UI", 9.0f),
            ForeColor = Color.FromArgb(100, 116, 139),
            TextAlign = ContentAlignment.TopLeft,
            AutoEllipsis = true
        }, 0, 3);

        heroLayout.Controls.Add(petStage, 0, 0);
        heroLayout.Controls.Add(petInfo, 1, 0);
        activeBox.Controls.Add(heroLayout, 0, 1);

        var actionRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Color.White,
            Margin = new Padding(0, 0, 0, 8)
        };
        actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
        actionRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var feed = PetActionButton("🍚 餵食", Color.FromArgb(255, 237, 213), Color.FromArgb(154, 52, 18));
        var water = PetActionButton("💧 補水", Color.FromArgb(219, 234, 254), Color.FromArgb(30, 64, 175));
        var play = PetActionButton("🎾 陪玩", Color.FromArgb(220, 252, 231), Color.FromArgb(22, 101, 52));
        feed.Click += (_, _) => RunPetAction("Feed");
        water.Click += (_, _) => RunPetAction("Water");
        play.Click += (_, _) => RunPetAction("Play");
        actionRow.Controls.Add(feed, 0, 0);
        actionRow.Controls.Add(water, 1, 0);
        actionRow.Controls.Add(play, 2, 0);
        activeBox.Controls.Add(actionRow, 0, 2);

        var hintPanel = new CutePanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(248, 250, 252),
            BorderColor = Color.FromArgb(226, 232, 240),
            BorderThickness = 1,
            CornerRadius = 16,
            Padding = new Padding(12, 8, 12, 8),
            Margin = new Padding(0)
        };
        hintPanel.Controls.Add(_petHintLabel);
        activeBox.Controls.Add(hintPanel, 0, 3);

        var collectionBox = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Color.White,
            Padding = new Padding(8, 0, 0, 0)
        };
        collectionBox.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        collectionBox.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        collectionBox.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        collectionBox.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Text = "已解鎖寵物",
            Font = new Font("Microsoft JhengHei UI", 13.0f, FontStyle.Bold),
            ForeColor = Color.FromArgb(51, 65, 85),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        }, 0, 0);
        collectionBox.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Text = "點卡片就會切換。每張卡都有小圖、名稱、種類與稀有度。",
            Font = new Font("Microsoft JhengHei UI", 9.2f),
            ForeColor = Color.FromArgb(100, 116, 139),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        }, 0, 1);
        collectionBox.Controls.Add(_petCollection, 0, 2);

        layout.Controls.Add(activeBox, 0, 0);
        layout.Controls.Add(collectionBox, 1, 0);
        card.Controls.Add(layout);
        return card;
    }

    private void RefreshPetArea()
    {
        try
        {
            var dashboard = RewardService.GetPetDashboard(_targetUserId);
            if (dashboard.Rows.Count == 0)
            {
                _activePetCode = "";
                _petAvatarLabel.Species = "";
                _petAvatarLabel.Rarity = "Common";
                _petAvatarLabel.PetName = "";
                _petAvatarLabel.Invalidate();
                _petNameLabel.Text = "尚未領養寵物";
                _petSpeechLabel.Text = "努力做任務，第一隻夥伴很快就會來！";
                _petStatsLabel.Text = "🍚 飽食 0%    💧 水分 0%    🎾 心情 0%";
                _petHintLabel.Text = RewardService.GetPetCareRuleText();
                _petCollection.Controls.Clear();
                return;
            }

            var pet = dashboard.Rows[0];
            _activePetCode = TextValue(pet, "PetCode");
            var name = TextValue(pet, "PetName");
            var species = TextValue(pet, "Species");
            var rarity = TextValue(pet, "Rarity");
            var hunger = SafeInt(pet, "Hunger");
            var thirst = SafeInt(pet, "Thirst");
            var mood = SafeInt(pet, "Mood");
            var unlocked = SafeInt(pet, "UnlockedCount");
            var legendary = SafeInt(pet, "LegendaryCount");
            var careCount = SafeInt(pet, "CareCount");

            _petAvatarLabel.Species = species;
            _petAvatarLabel.Rarity = rarity;
            _petAvatarLabel.PetName = name;
            _petAvatarLabel.Invalidate();
            _petNameLabel.Text = $"{RarityIcon(rarity)} {name}｜{SpeciesDisplay(species)}";
            _petSpeechLabel.Text = PetSpeech(species, mood);
            _petStatsLabel.Text = $"🍚 飽食 {hunger}%    💧 水分 {thirst}%    🎾 心情 {mood}%";
            _petHintLabel.Text = $"目前收藏 {unlocked} 隻｜傳說寵物 {legendary} 隻｜照顧 {careCount} 次。\n{RewardService.GetPetCareRuleText()}";

            _petCollection.Controls.Clear();
            var pets = RewardService.GetPetCollection(_targetUserId);
            foreach (DataRow row in pets.Rows)
            {
                var code = TextValue(row, "PetCode");
                _petCollection.Controls.Add(PetChip(code, TextValue(row, "名稱"), TextValue(row, "種類"), TextValue(row, "稀有度"), code == _activePetCode));
            }
        }
        catch (Exception ex)
        {
            _activePetCode = "";
            _petAvatarLabel.Species = "";
            _petAvatarLabel.Rarity = "Common";
            _petAvatarLabel.PetName = "";
            _petAvatarLabel.Invalidate();
            _petNameLabel.Text = "寵物區暫時無法載入";
            _petSpeechLabel.Text = "等等再試一次看看。";
            _petStatsLabel.Text = "🍚 飽食 —    💧 水分 —    🎾 心情 —";
            _petHintLabel.Text = ex.Message;
        }
    }

    private void SelectPet(string petCode)
    {
        if (string.IsNullOrWhiteSpace(petCode) || petCode == _activePetCode) return;
        if (_targetUserId != _session.CurrentUser.UserId || _session.CurrentMode == "ParentViewStudentMode")
        {
            MessageBox.Show("目前是查看模式，只能查看寵物，不能切換這個帳號目前照顧的寵物。", "唯讀模式", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            RewardService.SetActivePet(_targetUserId, petCode);
            RefreshPetArea();
            _detailLabel.Text = "已切換目前照顧的寵物。接下來餵食、補水與陪玩都會套用在這隻寵物。";
        }
        catch (Exception ex)
        {
            MessageBox.Show("切換寵物失敗：" + ex.Message, "切換失敗", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void RunPetAction(string action)
    {
        if (_targetUserId != _session.CurrentUser.UserId || _session.CurrentMode == "ParentViewStudentMode")
        {
            MessageBox.Show("目前是查看模式，不能替這個帳號操作寵物。", "唯讀模式", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            if (action == "Feed") RewardService.FeedPet(_targetUserId);
            else if (action == "Water") RewardService.GiveWaterToPet(_targetUserId);
            else RewardService.PlayWithPet(_targetUserId);
            AchievementService.CheckAchievements(_targetUserId);
            LoadLogs();
            RefreshPetArea();
        }
        catch (Exception ex)
        {
            MessageBox.Show("寵物操作失敗：" + ex.Message, "操作失敗", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static Button PetActionButton(string text, Color back, Color fore)
    {
        var b = new CuteRoundButton
        {
            Text = text,
            Dock = DockStyle.Fill,
            Height = 34,
            BackColor = back,
            ForeColor = fore,
            Font = new Font("Microsoft JhengHei UI", 10.2f, FontStyle.Bold),
            CornerRadius = 17,
            UseVisualStyleBackColor = false,
            Margin = new Padding(3, 3, 3, 3)
        };
        b.FlatAppearance.BorderSize = 1;
        b.FlatAppearance.BorderColor = ControlPaint.Light(fore);
        return b;
    }

    private Control PetChip(string code, string name, string species, string rarity, bool active)
    {
        var back = active ? Color.FromArgb(255, 237, 213) : rarity switch
        {
            "Legendary" => Color.FromArgb(254, 249, 195),
            "Epic" => Color.FromArgb(243, 232, 255),
            "Rare" => Color.FromArgb(219, 234, 254),
            _ => Color.FromArgb(241, 245, 249)
        };
        var fore = rarity switch
        {
            "Legendary" => Color.FromArgb(133, 77, 14),
            "Epic" => Color.FromArgb(91, 33, 182),
            "Rare" => Color.FromArgb(30, 64, 175),
            _ => Color.FromArgb(51, 65, 85)
        };
        var border = active ? Color.FromArgb(249, 115, 22) : ControlPaint.Light(fore);
        var chip = new CutePanel
        {
            Width = 218,
            Height = 86,
            BackColor = back,
            BorderColor = border,
            BorderThickness = active ? 3 : 1,
            CornerRadius = 18,
            Padding = new Padding(10),
            Margin = new Padding(0, 0, 12, 12),
            Cursor = Cursors.Hand
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = back,
            Margin = new Padding(0)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 62));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var avatar = new PetAvatarArt
        {
            Dock = DockStyle.Fill,
            Species = species,
            Rarity = rarity,
            PetName = name,
            BackColor = back,
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 0, 8, 0)
        };

        var info = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = back,
            Margin = new Padding(0)
        };
        info.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        info.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        info.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        info.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Text = (active ? "✓ 目前選中" : "點擊切換"),
            Font = new Font("Microsoft JhengHei UI", 8.8f, FontStyle.Bold),
            ForeColor = active ? Color.FromArgb(194, 65, 12) : Color.FromArgb(100, 116, 139),
            TextAlign = ContentAlignment.MiddleLeft,
            Cursor = Cursors.Hand
        }, 0, 0);
        info.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Text = $"{RarityIcon(rarity)} {name}",
            Font = new Font("Microsoft JhengHei UI", 11.0f, FontStyle.Bold),
            ForeColor = fore,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Cursor = Cursors.Hand
        }, 0, 1);
        info.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Text = $"{SpeciesDisplay(species)}｜{RarityDisplay(rarity)}",
            Font = new Font("Microsoft JhengHei UI", 9.2f),
            ForeColor = fore,
            TextAlign = ContentAlignment.TopLeft,
            AutoEllipsis = true,
            Cursor = Cursors.Hand
        }, 0, 2);

        layout.Controls.Add(avatar, 0, 0);
        layout.Controls.Add(info, 1, 0);
        chip.Controls.Add(layout);

        void BindClick(Control c)
        {
            c.Click += (_, _) => SelectPet(code);
            foreach (Control child in c.Controls) BindClick(child);
        }
        BindClick(chip);
        return chip;
    }

    private static Control PetStatCard(string title, string icon)
    {
        var card = new CutePanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(248, 250, 252),
            BorderColor = Color.FromArgb(226, 232, 240),
            BorderThickness = 1,
            CornerRadius = 14,
            Padding = new Padding(10, 8, 10, 8),
            Margin = new Padding(0, 0, 8, 0)
        };
        var label = new Label
        {
            Dock = DockStyle.Fill,
            Text = $"{icon} {title}",
            Font = new Font("Microsoft JhengHei UI", 10.0f, FontStyle.Bold),
            ForeColor = Color.FromArgb(71, 85, 105),
            TextAlign = ContentAlignment.MiddleCenter
        };
        card.Controls.Add(label);
        return card;
    }

    private static string PetSpeech(string species, int mood)
    {
        if (mood >= 85) return species switch
        {
            "Rabbit" => "今天超有精神，想要蹦蹦跳跳！",
            "Penguin" => "狀態超好，準備搖搖晃晃去冒險！",
            "Fox" => "尾巴都翹起來了，心情超棒！",
            "Dragon" => "小龍今天火力滿滿，超開心！",
            "Whale" => "今天想開心地噴水花～",
            "Cat" => "呼嚕呼嚕，今天心情非常好。",
            _ => "今天心情超好！"
        };
        if (mood >= 60) return species switch
        {
            "Rabbit" => "有點期待你再陪我一下～",
            "Penguin" => "我還不錯，再陪我玩一下吧！",
            "Fox" => "心情不錯，但還想多互動一點。",
            "Dragon" => "再來一點照顧，我會更開心！",
            "Whale" => "還不錯喔，再陪陪我吧。",
            "Cat" => "還可以，再摸摸我就更好了。",
            _ => "我感覺不錯，再陪我一下吧。"
        };
        return species switch
        {
            "Rabbit" => "肚子扁扁的，好想吃點東西。",
            "Penguin" => "有點渴，也有點想玩。",
            "Fox" => "我需要你照顧一下啦。",
            "Dragon" => "能量有點低，快來幫幫我！",
            "Whale" => "今天有點沒精神，陪陪我嘛。",
            "Cat" => "喵…有點悶悶的。",
            _ => "我現在有點需要你的照顧。"
        };
    }

    private static string PetEmoji(string species)
    {
        return species switch
        {
            "Rabbit" => "🐰",
            "Penguin" => "🐧",
            "Fox" => "🦊",
            "Dragon" => "🐉",
            "Whale" => "🐋",
            "Cat" => "🐱",
            _ => "🐾"
        };
    }

    private static string SpeciesDisplay(string species)
    {
        return species switch
        {
            "Rabbit" => "兔子",
            "Penguin" => "企鵝",
            "Fox" => "狐狸",
            "Dragon" => "小龍",
            "Whale" => "鯨魚",
            "Cat" => "貓咪",
            _ => species
        };
    }

    private static string RarityDisplay(string rarity)
    {
        return rarity switch
        {
            "Legendary" => "傳說",
            "Epic" => "史詩",
            "Rare" => "稀有",
            _ => "一般"
        };
    }

    private static string RarityIcon(string rarity)
    {
        return rarity switch
        {
            "Legendary" => "🌟",
            "Epic" => "💜",
            "Rare" => "💙",
            _ => "🐾"
        };
    }

    private static CutePanel Card(Color backColor, Color borderColor, Padding padding, Padding margin)
    {
        return new CutePanel
        {
            Dock = DockStyle.Fill,
            BackColor = backColor,
            BorderColor = borderColor,
            BorderThickness = 1,
            CornerRadius = 18,
            Padding = padding,
            Margin = margin
        };
    }

    private static Control SummaryCard(string title, string value, string subtitle, Color back, Color fore)
    {
        var card = new CutePanel
        {
            BackColor = back,
            BorderColor = ControlPaint.Light(fore),
            BorderThickness = 1,
            CornerRadius = 18,
            Padding = new Padding(14, 8, 14, 8),
            Margin = new Padding(0, 0, 12, 0),
            MinimumSize = new Size(0, 82)
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = back,
            Margin = new Padding(0)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 25));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        layout.Controls.Add(new Label
        {
            Text = title,
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 9.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(71, 85, 105),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            UseCompatibleTextRendering = true
        }, 0, 0);

        layout.Controls.Add(new Label
        {
            Text = value,
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", FitSummaryFont(value), FontStyle.Bold),
            ForeColor = fore,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            UseCompatibleTextRendering = true
        }, 0, 1);

        layout.Controls.Add(new Label
        {
            Text = subtitle,
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 8.6f),
            ForeColor = Color.FromArgb(100, 116, 139),
            TextAlign = ContentAlignment.TopLeft,
            AutoEllipsis = true,
            UseCompatibleTextRendering = true
        }, 0, 2);

        card.Controls.Add(layout);
        return card;
    }

    private static Button ToolButton(string text, Color back, Color fore)
    {
        var b = new CuteRoundButton
        {
            Text = text,
            Dock = DockStyle.Fill,
            Height = 34,
            BackColor = back,
            ForeColor = fore,
            Font = new Font("Microsoft JhengHei UI", 9.6f, FontStyle.Bold),
            CornerRadius = 16,
            UseVisualStyleBackColor = false
        };
        b.FlatAppearance.BorderSize = fore == Color.White ? 0 : 1;
        b.FlatAppearance.BorderColor = Color.FromArgb(191, 219, 254);
        return b;
    }

    private void SetColumn(string name, int width, DataGridViewAutoSizeColumnMode mode)
    {
        if (!_grid.Columns.Contains(name)) return;
        _grid.Columns[name].MinimumWidth = Math.Min(width, 100);
        _grid.Columns[name].AutoSizeMode = mode;
        if (mode == DataGridViewAutoSizeColumnMode.None) _grid.Columns[name].Width = width;
    }

    private static Color ActionSoftColor(string action)
    {
        if (action.Contains("待辦") || action.Contains("完成")) return Color.FromArgb(236, 253, 245);
        if (action.Contains("記帳") || action.Contains("登入")) return Color.FromArgb(239, 246, 255);
        if (action.Contains("預算") || action.Contains("報表")) return Color.FromArgb(255, 247, 237);
        if (action.Contains("家庭")) return Color.FromArgb(253, 242, 248);
        if (action.Contains("寵物") || action.Contains("餵食") || action.Contains("補水") || action.Contains("陪玩")) return Color.FromArgb(255, 247, 237);
        return Color.White;
    }

    private static float FitSummaryFont(string value)
    {
        var len = (value ?? "").Length;
        return len >= 14 ? 11.5f : len >= 10 ? 13.2f : 15.6f;
    }

    private static string TextValue(DataRow row, string column)
    {
        return row.Table.Columns.Contains(column) ? Convert.ToString(row[column]) ?? "" : "";
    }

    private static int SafeInt(DataRow row, string column)
    {
        if (row.Table.Columns.Contains(column) && int.TryParse(Convert.ToString(row[column]), out var v)) return v;
        return 0;
    }

    private static int SafeInt(object? value)
    {
        return int.TryParse(Convert.ToString(value), out var v) ? v : 0;
    }
}

public sealed class FamilyMessageControl : UserControl
{
    private readonly AppSession _session;
    private readonly TextBox _titleBox = new()
    {
        Width = 260,
        Height = 34,
        PlaceholderText = "例如：約會提醒、今天辛苦了"
    };
    private readonly TextBox _contentBox = new()
    {
        Width = 560,
        Height = 76,
        Multiline = true,
        PlaceholderText = "寫一句提醒，像貼在冰箱或書桌上的小紙條。"
    };
    private readonly ComboBox _pinColorBox = new()
    {
        Width = 170,
        Height = 34,
        DropDownStyle = ComboBoxStyle.DropDownList
    };
    private readonly ComboBox _expireBox = new()
    {
        Width = 160,
        Height = 34,
        DropDownStyle = ComboBoxStyle.DropDownList
    };
    private readonly FlowLayoutPanel _board = new()
    {
        Dock = DockStyle.Fill,
        FlowDirection = FlowDirection.LeftToRight,
        WrapContents = true,
        AutoScroll = true,
        BackColor = Color.FromArgb(255, 250, 242),
        Padding = new Padding(8)
    };
    private readonly Label _status = new()
    {
        Dock = DockStyle.Fill,
        Font = new Font("Microsoft JhengHei UI", 10.2f, FontStyle.Bold),
        ForeColor = Color.FromArgb(120, 53, 15),
        TextAlign = ContentAlignment.MiddleLeft,
        AutoEllipsis = true
    };

    private bool IsCoupleBoard => _session.CurrentMode == "PartnerMode";

    public FamilyMessageControl(AppSession session)
    {
        _session = session;
        Font = new Font("Microsoft JhengHei UI", 10);
        BackColor = Color.FromArgb(255, 250, 242);
        ConfigurePinColorBox();
        ConfigureExpireBox();
        EnsureBoardReadReceiptTables();
        Controls.Add(BuildBody());
        LoadBoard();
        UiSmooth.Enable(this);
    }

    private Control BuildBody()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(18),
            BackColor = Color.FromArgb(255, 250, 242)
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 132));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 142));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        root.Controls.Add(BuildHeroCard(), 0, 0);
        root.Controls.Add(BuildComposerCard(), 0, 1);
        root.Controls.Add(BuildBoardCard(), 0, 2);
        return root;
    }

    private Control BuildHeroCard()
    {
        var card = Card(Color.White, IsCoupleBoard ? Color.FromArgb(251, 207, 232) : Color.FromArgb(253, 186, 116), new Padding(22, 14, 22, 14), new Padding(0, 0, 0, 12));
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.White
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));

        var left = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White };
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        left.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        left.Controls.Add(new Label
        {
            Text = IsCoupleBoard ? "💌 情侶佈告欄" : "📌 家庭佈告欄",
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 22, FontStyle.Bold),
            ForeColor = IsCoupleBoard ? Color.FromArgb(190, 24, 93) : Color.FromArgb(194, 65, 12),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        }, 0, 0);
        left.Controls.Add(new Label
        {
            Text = IsCoupleBoard
                ? "把約會提醒、紀念日小紙條、想對對方說的話貼在這裡。"
                : "把家庭提醒做成溫馨小紙條：鼓勵、關心、考試提醒、生活叮嚀都可以貼在這裡。",
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 10.5f),
            ForeColor = Color.FromArgb(100, 116, 139),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        }, 0, 1);

        var tip = Card(IsCoupleBoard ? Color.FromArgb(253, 242, 248) : Color.FromArgb(255, 247, 237), IsCoupleBoard ? Color.FromArgb(251, 207, 232) : Color.FromArgb(253, 186, 116), new Padding(16, 10, 16, 10), new Padding(10, 0, 0, 0));
        tip.Controls.Add(new Label
        {
            Text = "已讀方式：點便利貼上的「標示已讀」。不會一打開就自動已讀。",
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 10.0f, FontStyle.Bold),
            ForeColor = IsCoupleBoard ? Color.FromArgb(157, 23, 77) : Color.FromArgb(120, 53, 15),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        });

        layout.Controls.Add(left, 0, 0);
        layout.Controls.Add(tip, 1, 0);
        card.Controls.Add(layout);
        return card;
    }

    private Control BuildComposerCard()
    {
        var card = Card(Color.White, IsCoupleBoard ? Color.FromArgb(251, 207, 232) : Color.FromArgb(254, 215, 170), new Padding(18, 12, 18, 12), new Padding(0, 0, 0, 12));
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 2,
            BackColor = Color.White
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 300));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        layout.Controls.Add(new Label
        {
            Text = IsCoupleBoard ? "新增一張情侶便利貼" : "新增一張家庭便利貼",
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 12.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42),
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);
        layout.Controls.Add(_status, 1, 0);

        var send = BoardButton("貼上佈告欄", IsCoupleBoard ? Color.FromArgb(219, 39, 119) : Color.FromArgb(249, 115, 22), Color.White);
        var clear = BoardButton("清空", IsCoupleBoard ? Color.FromArgb(252, 231, 243) : Color.FromArgb(255, 237, 213), IsCoupleBoard ? Color.FromArgb(157, 23, 77) : Color.FromArgb(154, 52, 18));
        send.Click += (_, _) => SendMessage();
        clear.Click += (_, _) => { _titleBox.Clear(); _contentBox.Clear(); _pinColorBox.SelectedIndex = 0; _expireBox.SelectedIndex = 0; _titleBox.Focus(); };
        layout.Controls.Add(send, 2, 0);
        layout.Controls.Add(clear, 3, 0);

        var fields = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, BackColor = Color.White };
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 300));
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 190));
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 178));
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        fields.Controls.Add(FieldBox("標題", _titleBox), 0, 0);
        fields.Controls.Add(FieldBox("底色", _pinColorBox), 1, 0);
        fields.Controls.Add(FieldBox("失效時間", _expireBox), 2, 0);
        fields.Controls.Add(FieldBox("內容", _contentBox), 3, 0);
        layout.SetColumnSpan(fields, 4);
        layout.Controls.Add(fields, 0, 1);

        card.Controls.Add(layout);
        return card;
    }

    private Control BuildBoardCard()
    {
        var card = Card(Color.White, IsCoupleBoard ? Color.FromArgb(251, 207, 232) : Color.FromArgb(254, 215, 170), new Padding(18), new Padding(0));
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.White };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 126));
        header.Controls.Add(new Label
        {
            Text = IsCoupleBoard ? "💕 情侶便利貼" : "🧡 留言便利貼",
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 15.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42),
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);
        var refresh = BoardButton("重新整理", IsCoupleBoard ? Color.FromArgb(253, 242, 248) : Color.FromArgb(255, 247, 237), IsCoupleBoard ? Color.FromArgb(157, 23, 77) : Color.FromArgb(154, 52, 18));
        refresh.Click += (_, _) => LoadBoard();
        header.Controls.Add(refresh, 1, 0);

        layout.Controls.Add(header, 0, 0);
        _board.Resize += (_, _) => ResizeMessagePins();
        layout.Controls.Add(_board, 0, 1);
        card.Controls.Add(layout);
        return card;
    }

    private void SendMessage()
    {
        var title = _titleBox.Text.Trim();
        var content = _contentBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(title))
        {
            MessageBox.Show("請先填寫便利貼標題。", "欄位未完成", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _titleBox.Focus();
            return;
        }

        if (IsCoupleBoard)
        {
            SendCoupleMessage(title, content);
            return;
        }

        SendFamilyMessage(title, content);
    }

    private void SendFamilyMessage(string title, string content)
    {
        var targetStudentId = TargetStudentId();
        var parentId = ParentIdForTarget(targetStudentId);
        if (targetStudentId <= 0 || parentId <= 0)
        {
            MessageBox.Show("目前沒有完整的家庭綁定資料，請先確認家長與學生帳號已建立連結。", "無法送出", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(content)) content = "今天也辛苦了，記得休息一下，慢慢完成就很好。";
        var senderRole = _session.CurrentUser.Role == "Parent" ? "Parent" : "Student";
        var displayTitle = senderRole == "Student" && !title.StartsWith("學生：") ? "學生：" + title : title;
        ParentService.SendMessageFrom(parentId, targetStudentId, displayTitle, content, senderRole, SelectedPinColorKey(), SelectedExpireHours());

        try
        {
            RewardService.AddPoints(_session.CurrentUser.UserId, "家庭留言", 2, "家人之間的提醒也被好好記錄下來了。");
            AchievementService.CheckAchievements(_session.CurrentUser.UserId);
            AchievementService.CheckAchievements(targetStudentId);
            if (parentId != _session.CurrentUser.UserId) AchievementService.CheckAchievements(parentId);
        }
        catch
        {
            // 留言是主要功能，獎勵補點失敗時不要中斷。
        }

        ClearComposer();
        LoadBoard();
        _status.Text = senderRole == "Student" ? "已貼上個人便利貼。" : "已貼上新的家庭便利貼。";
    }

    private void SendCoupleMessage(string title, string content)
    {
        EnsureCoupleMessageTable();
        var coupleId = PartnerService.GetPartnerSpaceId(_session.CurrentUser.UserId);
        if (coupleId == null)
        {
            MessageBox.Show("目前尚未建立伴侶關係，請先到關係管理新增伴侶。", "無法送出", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(content)) content = "今天也辛苦了，想跟你說一聲：有你真好。";
        var createdAt = DateTime.Now;
        var expiresAt = SelectedExpireHours() <= 0 ? "9999-12-31 23:59:59" : createdAt.AddHours(SelectedExpireHours()).ToString("yyyy-MM-dd HH:mm:ss");
        DatabaseHelper.ExecuteNonQuery(
            "INSERT INTO CoupleMessages(CoupleFamilyId,SenderUserId,Title,Content,IsRead,CreatedAt,PinColor,ExpiresAt) VALUES(@c,@u,@t,@content,0,@n,@color,@expires)",
            DatabaseHelper.P("@c", coupleId, "@u", _session.CurrentUser.UserId, "@t", title, "@content", content, "@n", createdAt.ToString("yyyy-MM-dd HH:mm:ss"), "@color", SelectedPinColorKey(), "@expires", expiresAt));

        try
        {
            RewardService.AddPoints(_session.CurrentUser.UserId, "情侶便利貼", 2, "把想說的話好好貼在兩人的佈告欄上了。");
        }
        catch
        {
            // 不影響主要功能。
        }

        ClearComposer();
        LoadBoard();
        _status.Text = "已貼上新的情侶便利貼。";
    }

    private void ClearComposer()
    {
        _titleBox.Clear();
        _contentBox.Clear();
        _pinColorBox.SelectedIndex = 0;
        _expireBox.SelectedIndex = 0;
    }

    private void LoadBoard()
    {
        _board.Controls.Clear();
        if (IsCoupleBoard) LoadCoupleBoard();
        else LoadFamilyBoard();
    }

    private void LoadFamilyBoard()
    {
        EnsureBoardReadReceiptTables();
        var targetStudentId = TargetStudentId();
        var parentId = ParentIdForTarget(targetStudentId);
        if (targetStudentId <= 0 || parentId <= 0)
        {
            AddEmptyPin("目前沒有家庭綁定資料", "請先確認家長與學生帳號已建立連結，再使用家庭佈告欄。");
            _status.Text = "尚未建立完整家庭綁定。";
            return;
        }

        try { ParentService.EnsureMessageTableUpgrade(); } catch { }

        var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        var data = DatabaseHelper.ExecuteQuery(
            "SELECT pm.MessageId, pm.Title, pm.Content, pm.IsRead, pm.CreatedAt, IFNULL(pm.SenderRole,'Parent') AS SenderRole, IFNULL(pm.PinColor,'Auto') AS PinColor, IFNULL(pm.ExpiresAt,'') AS ExpiresAt, " +
            "IFNULL((SELECT COUNT(*) FROM ParentMessageReads r WHERE r.MessageId=pm.MessageId),0) AS ReadCount, " +
            "IFNULL((SELECT GROUP_CONCAT(Username,'、') FROM (SELECT u.Username AS Username FROM ParentMessageReads r JOIN Users u ON u.UserId=r.UserId WHERE r.MessageId=pm.MessageId ORDER BY u.Username)),'') AS ReadByNames, " +
            "IFNULL((SELECT COUNT(*) FROM ParentMessageReads r WHERE r.MessageId=pm.MessageId AND r.UserId=@me),0) AS CurrentUserRead " +
            "FROM ParentMessages pm " +
            "WHERE (pm.StudentUserId=@s OR pm.ParentUserId=@p) AND (pm.ExpiresAt IS NULL OR pm.ExpiresAt='' OR pm.ExpiresAt>@now) ORDER BY pm.MessageId DESC",
            DatabaseHelper.P("@s", targetStudentId, "@p", parentId, "@now", now, "@me", _session.CurrentUser.UserId));

        if (data.Rows.Count == 0)
        {
            AddEmptyPin("目前還沒有留言", "可以貼上第一張提醒：一句鼓勵、考試加油、或今晚記得休息。");
        }
        else
        {
            foreach (DataRow row in data.Rows)
            {
                _board.Controls.Add(MakeMessagePin(row));
            }
        }
        ResizeMessagePins();
        _status.Text = data.Rows.Count == 0 ? "佈告欄目前是空的。" : $"目前共有 {data.Rows.Count} 張家庭便利貼。";
    }

    private void LoadCoupleBoard()
    {
        EnsureBoardReadReceiptTables();
        var coupleId = PartnerService.GetPartnerSpaceId(_session.CurrentUser.UserId);
        if (coupleId == null)
        {
            AddEmptyPin("尚未建立伴侶關係", "請先到關係管理新增伴侶，再使用情侶佈告欄。");
            _status.Text = "尚未建立伴侶關係。";
            return;
        }

        var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        var data = DatabaseHelper.ExecuteQuery(
            "SELECT cm.MessageId, cm.Title, cm.Content, cm.IsRead, cm.CreatedAt, cm.SenderUserId, IFNULL(cm.PinColor,'Auto') AS PinColor, IFNULL(cm.ExpiresAt,'') AS ExpiresAt, " +
            "IFNULL((SELECT u.Username FROM Users u WHERE u.UserId=cm.SenderUserId),'對方') AS SenderName, " +
            "IFNULL((SELECT COUNT(*) FROM CoupleMessageReads r WHERE r.MessageId=cm.MessageId),0) AS ReadCount, " +
            "IFNULL((SELECT GROUP_CONCAT(Username,'、') FROM (SELECT u.Username AS Username FROM CoupleMessageReads r JOIN Users u ON u.UserId=r.UserId WHERE r.MessageId=cm.MessageId ORDER BY u.Username)),'') AS ReadByNames, " +
            "IFNULL((SELECT COUNT(*) FROM CoupleMessageReads r WHERE r.MessageId=cm.MessageId AND r.UserId=@me),0) AS CurrentUserRead " +
            "FROM CoupleMessages cm " +
            "WHERE cm.CoupleFamilyId=@c AND (cm.ExpiresAt IS NULL OR cm.ExpiresAt='' OR cm.ExpiresAt>@now) ORDER BY cm.MessageId DESC",
            DatabaseHelper.P("@c", coupleId, "@now", now, "@me", _session.CurrentUser.UserId));

        if (data.Rows.Count == 0)
        {
            AddEmptyPin("目前還沒有情侶便利貼", "可以貼上第一張提醒：週末約會、紀念日小驚喜，或一句想對對方說的話。");
        }
        else
        {
            foreach (DataRow row in data.Rows)
            {
                _board.Controls.Add(MakeMessagePin(row));
            }
        }
        ResizeMessagePins();
        _status.Text = data.Rows.Count == 0 ? "情侶佈告欄目前是空的。" : $"目前共有 {data.Rows.Count} 張情侶便利貼。";
    }

    private int TargetStudentId()
    {
        if (_session.CurrentMode == "ParentViewStudentMode" && _session.SelectedTargetUserId > 0) return _session.SelectedTargetUserId;
        if (_session.CurrentUser.Role == "Student") return _session.CurrentUser.UserId;
        var obj = DatabaseHelper.ExecuteScalar(
            "SELECT StudentUserId FROM ParentStudentLinks WHERE ParentUserId=@p AND Status='Approved' ORDER BY LinkId LIMIT 1",
            DatabaseHelper.P("@p", _session.CurrentUser.UserId));
        return obj == null || obj == DBNull.Value ? 0 : Convert.ToInt32(obj);
    }

    private int ParentIdForTarget(int studentId)
    {
        if (_session.CurrentUser.Role == "Parent") return _session.CurrentUser.UserId;
        if (studentId <= 0) return 0;
        var obj = DatabaseHelper.ExecuteScalar(
            "SELECT ParentUserId FROM ParentStudentLinks WHERE StudentUserId=@s AND Status='Approved' ORDER BY LinkId LIMIT 1",
            DatabaseHelper.P("@s", studentId));
        return obj == null || obj == DBNull.Value ? 0 : Convert.ToInt32(obj);
    }

    private void AddEmptyPin(string title, string content)
    {
        var table = new DataTable();
        table.Columns.Add("Title");
        table.Columns.Add("Content");
        table.Columns.Add("IsRead", typeof(int));
        table.Columns.Add("CreatedAt");
        table.Columns.Add("SenderRole");
        table.Columns.Add("PinColor");
        table.Columns.Add("ExpiresAt");
        table.Columns.Add("MessageId", typeof(int));
        table.Rows.Add(title, content, 1, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), "System", "Cream", "", 0);
        _board.Controls.Add(MakeMessagePin(table.Rows[0], isEmpty: true));
    }

    private Control MakeMessagePin(DataRow row, bool isEmpty = false)
    {
        var title = Convert.ToString(row["Title"]) ?? (IsCoupleBoard ? "情侶留言" : "家庭留言");
        var content = Convert.ToString(row["Content"]) ?? "";
        var createdAt = Convert.ToString(row["CreatedAt"]) ?? "";
        var messageId = row.Table.Columns.Contains("MessageId") && int.TryParse(Convert.ToString(row["MessageId"]), out var id) ? id : 0;
        var isMine = IsMessageMine(row);
        var legacyRead = row.Table.Columns.Contains("IsRead") && Convert.ToInt32(row["IsRead"]) == 1;
        var readCount = ReadInt(row, "ReadCount");
        var readByNames = ReadText(row, "ReadByNames");
        var hasCurrentUserRead = ReadInt(row, "CurrentUserRead") > 0 || (!isMine && legacyRead && readCount == 0);
        if (legacyRead && readCount == 0)
        {
            readCount = 1;
            readByNames = "舊版已讀紀錄";
        }
        var senderName = ReadText(row, "SenderName");
        var pinColor = row.Table.Columns.Contains("PinColor") ? Convert.ToString(row["PinColor"]) ?? "Auto" : "Auto";
        var expiresAt = row.Table.Columns.Contains("ExpiresAt") ? Convert.ToString(row["ExpiresAt"]) ?? "" : "";
        if (pinColor == "Auto") pinColor = isMine ? "Sky" : hasCurrentUserRead ? "Cream" : IsCoupleBoard ? "Pink" : "Yellow";
        var back = isEmpty ? Color.FromArgb(248, 250, 252) : PinBackColor(pinColor);
        var border = isEmpty ? Color.FromArgb(203, 213, 225) : PinBorderColor(pinColor);

        var pin = new CutePanel
        {
            Width = 360,
            Height = 238,
            BackColor = back,
            BorderColor = border,
            BorderThickness = hasCurrentUserRead || isMine || isEmpty ? 1 : 2,
            CornerRadius = 20,
            Padding = new Padding(16, 12, 16, 12),
            Margin = new Padding(8)
        };

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, BackColor = back };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));

        layout.Controls.Add(new Label
        {
            Text = (isMine ? "📝 " : hasCurrentUserRead ? "📌 " : IsCoupleBoard ? "💌 " : "⭐ ") + title,
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 12.0f, FontStyle.Bold),
            ForeColor = IsCoupleBoard ? Color.FromArgb(157, 23, 77) : Color.FromArgb(124, 45, 18),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        }, 0, 0);
        layout.Controls.Add(new Label
        {
            Text = string.IsNullOrWhiteSpace(content) ? (IsCoupleBoard ? "想跟你說，有你真好。" : "今天也辛苦了，家人一直都在。") : content,
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 10.5f),
            ForeColor = Color.FromArgb(51, 65, 85),
            TextAlign = ContentAlignment.TopLeft,
            AutoEllipsis = true,
            Padding = new Padding(0, 4, 0, 0)
        }, 0, 1);
        layout.Controls.Add(new Label
        {
            Text = StatusText(isMine, hasCurrentUserRead, readCount, readByNames),
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 9.2f, FontStyle.Bold),
            ForeColor = isMine ? Color.FromArgb(30, 64, 175) : hasCurrentUserRead ? Color.FromArgb(100, 116, 139) : IsCoupleBoard ? Color.FromArgb(190, 24, 93) : Color.FromArgb(194, 65, 12),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        }, 0, 2);

        if (!isEmpty && !isMine && !hasCurrentUserRead)
        {
            var readButton = BoardButton("我已讀", IsCoupleBoard ? Color.FromArgb(219, 39, 119) : Color.FromArgb(249, 115, 22), Color.White);
            readButton.Dock = DockStyle.Left;
            readButton.Width = 92;
            readButton.Height = 30;
            readButton.Click += (_, _) => MarkMessageRead(messageId);
            layout.Controls.Add(readButton, 0, 3);
        }
        else
        {
            layout.Controls.Add(new Label
            {
                Dock = DockStyle.Fill,
                Text = isEmpty ? "" : ReadDetailText(isMine, hasCurrentUserRead, readCount, readByNames, senderName),
                Font = new Font("Microsoft JhengHei UI", 8.8f),
                ForeColor = Color.FromArgb(100, 116, 139),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            }, 0, 3);
        }

        layout.Controls.Add(new Label
        {
            Text = FormatTime(createdAt) + FormatExpireSuffix(expiresAt),
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 8.8f),
            ForeColor = Color.FromArgb(100, 116, 139),
            TextAlign = ContentAlignment.MiddleRight,
            AutoEllipsis = true
        }, 0, 4);

        pin.Controls.Add(layout);
        return pin;
    }

    private bool IsMessageMine(DataRow row)
    {
        if (IsCoupleBoard)
        {
            if (!row.Table.Columns.Contains("SenderUserId")) return false;
            return int.TryParse(Convert.ToString(row["SenderUserId"]), out var senderUserId) && senderUserId == _session.CurrentUser.UserId;
        }

        var senderRole = row.Table.Columns.Contains("SenderRole") ? Convert.ToString(row["SenderRole"]) ?? "Parent" : "Parent";
        return string.Equals(senderRole, _session.CurrentUser.Role, StringComparison.OrdinalIgnoreCase);
    }

    private string StatusText(bool isMine, bool hasCurrentUserRead, int readCount, string readByNames)
    {
        var receipt = ReadReceiptText(readCount, readByNames);
        if (isMine) return readCount == 0 ? "自己貼的｜尚未有人已讀" : $"自己貼的｜{receipt}";
        return hasCurrentUserRead ? $"你已讀｜{receipt}" : $"未讀｜{receipt}";
    }

    private static string ReadReceiptText(int readCount, string readByNames)
    {
        if (readCount <= 0) return "尚未有人已讀";
        if (string.IsNullOrWhiteSpace(readByNames)) return $"已讀 {readCount} 人";
        return $"已讀 {readCount} 人：{readByNames}";
    }

    private static string ReadDetailText(bool isMine, bool hasCurrentUserRead, int readCount, string readByNames, string senderName)
    {
        if (readCount <= 0)
        {
            return isMine ? "等待對方按下「我已讀」。" : "你還沒標示已讀。";
        }

        var list = string.IsNullOrWhiteSpace(readByNames) ? "已有人讀過" : readByNames;
        if (isMine) return "已讀名單：" + list;
        return hasCurrentUserRead ? "已記錄你的已讀｜" + list : "已讀名單：" + list;
    }

    private void MarkMessageRead(int messageId)
    {
        if (messageId <= 0) return;

        EnsureBoardReadReceiptTables();
        var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        if (IsCoupleBoard)
        {
            DatabaseHelper.ExecuteNonQuery(
                "INSERT OR IGNORE INTO CoupleMessageReads(MessageId,UserId,ReadAt) " +
                "SELECT @id,@u,@now WHERE EXISTS(SELECT 1 FROM CoupleMessages WHERE MessageId=@id AND SenderUserId<>@u)",
                DatabaseHelper.P("@id", messageId, "@u", _session.CurrentUser.UserId, "@now", now));
            DatabaseHelper.ExecuteNonQuery(
                "UPDATE CoupleMessages SET IsRead=1 WHERE MessageId=@id AND EXISTS(SELECT 1 FROM CoupleMessageReads WHERE MessageId=@id)",
                DatabaseHelper.P("@id", messageId));
        }
        else
        {
            DatabaseHelper.ExecuteNonQuery(
                "INSERT OR IGNORE INTO ParentMessageReads(MessageId,UserId,ReadAt) VALUES(@id,@u,@now)",
                DatabaseHelper.P("@id", messageId, "@u", _session.CurrentUser.UserId, "@now", now));
            DatabaseHelper.ExecuteNonQuery(
                "UPDATE ParentMessages SET IsRead=1 WHERE MessageId=@id AND EXISTS(SELECT 1 FROM ParentMessageReads WHERE MessageId=@id)",
                DatabaseHelper.P("@id", messageId));
        }

        LoadBoard();
    }

    private void ResizeMessagePins()
    {
        if (_board.Controls.Count == 0) return;
        var columns = _board.ClientSize.Width >= 980 ? 3 : _board.ClientSize.Width >= 620 ? 2 : 1;
        var width = Math.Max(280, (_board.ClientSize.Width - 32 - columns * 18) / columns);
        foreach (Control c in _board.Controls)
        {
            c.Width = width;
            c.Height = 238;
        }
    }

    private void ConfigurePinColorBox()
    {
        _pinColorBox.Items.Clear();
        foreach (var item in new[]
        {
            "奶油黃", "蜜桃橘", "天空藍", "薄荷綠", "櫻花粉", "薰衣草紫"
        })
        {
            _pinColorBox.Items.Add(item);
        }
        _pinColorBox.SelectedIndex = IsCoupleBoard ? 4 : 0;
    }

    private string SelectedPinColorKey()
    {
        return _pinColorBox.Text switch
        {
            "蜜桃橘" => "Peach",
            "天空藍" => "Sky",
            "薄荷綠" => "Mint",
            "櫻花粉" => "Pink",
            "薰衣草紫" => "Lavender",
            _ => "Cream"
        };
    }

    private void ConfigureExpireBox()
    {
        _expireBox.Items.Clear();
        foreach (var item in new[]
        {
            "1 天（預設）", "3 天", "7 天", "14 天", "30 天", "不自動失效"
        })
        {
            _expireBox.Items.Add(item);
        }
        _expireBox.SelectedIndex = 0;
    }

    private int SelectedExpireHours()
    {
        return _expireBox.Text switch
        {
            "3 天" => 72,
            "7 天" => 168,
            "14 天" => 336,
            "30 天" => 720,
            "不自動失效" => 0,
            _ => 24
        };
    }

    private static string FormatExpireSuffix(string expiresAt)
    {
        if (string.IsNullOrWhiteSpace(expiresAt)) return "";
        if (DateTime.TryParse(expiresAt, out var dt))
        {
            if (dt.Year >= 9999) return "｜不自動失效";
            return $"｜有效到 {dt:MM/dd HH:mm}";
        }
        return "";
    }

    private static Color PinBackColor(string key)
    {
        return key switch
        {
            "Peach" => Color.FromArgb(255, 237, 213),
            "Sky" => Color.FromArgb(239, 246, 255),
            "Mint" => Color.FromArgb(236, 253, 245),
            "Pink" => Color.FromArgb(253, 242, 248),
            "Lavender" => Color.FromArgb(245, 243, 255),
            "Yellow" => Color.FromArgb(254, 249, 195),
            _ => Color.FromArgb(255, 251, 235)
        };
    }

    private static Color PinBorderColor(string key)
    {
        return key switch
        {
            "Peach" => Color.FromArgb(251, 146, 60),
            "Sky" => Color.FromArgb(147, 197, 253),
            "Mint" => Color.FromArgb(110, 231, 183),
            "Pink" => Color.FromArgb(244, 114, 182),
            "Lavender" => Color.FromArgb(196, 181, 253),
            "Yellow" => Color.FromArgb(250, 204, 21),
            _ => Color.FromArgb(253, 186, 116)
        };
    }

    private static string FormatTime(string value)
    {
        return DateTime.TryParse(value, out var dt) ? dt.ToString("MM/dd HH:mm") : value;
    }

    private static Button BoardButton(string text, Color back, Color fore)
    {
        return new Button
        {
            Text = text,
            Dock = DockStyle.Fill,
            FlatStyle = FlatStyle.Flat,
            BackColor = back,
            ForeColor = fore,
            Font = new Font("Microsoft JhengHei UI", 10, FontStyle.Bold),
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false,
            Margin = new Padding(6, 2, 0, 2)
        };
    }

    private static Control FieldBox(string caption, Control input)
    {
        var box = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = new Padding(0, 0, 10, 0) };
        box.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        box.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        box.Controls.Add(new Label
        {
            Text = caption,
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 9.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(51, 65, 85),
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);
        input.Dock = DockStyle.Fill;
        box.Controls.Add(input, 0, 1);
        return box;
    }

    private static CutePanel Card(Color backColor, Color borderColor, Padding padding, Padding margin)
    {
        return new CutePanel
        {
            Dock = DockStyle.Fill,
            BackColor = backColor,
            BorderColor = borderColor,
            BorderThickness = 1,
            CornerRadius = 18,
            Padding = padding,
            Margin = margin
        };
    }

    private static void EnsureCoupleMessageTable()
    {
        DatabaseHelper.ExecuteNonQuery(
            "CREATE TABLE IF NOT EXISTS CoupleMessages (" +
            "MessageId INTEGER PRIMARY KEY AUTOINCREMENT, " +
            "CoupleFamilyId INTEGER NOT NULL, " +
            "SenderUserId INTEGER NOT NULL, " +
            "Title TEXT NOT NULL, " +
            "Content TEXT NOT NULL, " +
            "IsRead INTEGER DEFAULT 0, " +
            "CreatedAt TEXT NOT NULL, " +
            "PinColor TEXT DEFAULT 'Pink', " +
            "ExpiresAt TEXT NULL)");
        EnsureBoardReadReceiptTables();
    }

    private static void EnsureBoardReadReceiptTables()
    {
        DatabaseHelper.ExecuteNonQuery(
            "CREATE TABLE IF NOT EXISTS CoupleMessageReads (" +
            "ReadId INTEGER PRIMARY KEY AUTOINCREMENT, " +
            "MessageId INTEGER NOT NULL, " +
            "UserId INTEGER NOT NULL, " +
            "ReadAt TEXT NOT NULL, " +
            "UNIQUE(MessageId,UserId))");
        DatabaseHelper.ExecuteNonQuery("CREATE INDEX IF NOT EXISTS IX_CoupleMessageReads_MessageId ON CoupleMessageReads(MessageId)");
        DatabaseHelper.ExecuteNonQuery("CREATE INDEX IF NOT EXISTS IX_CoupleMessageReads_UserId ON CoupleMessageReads(UserId)");

        DatabaseHelper.ExecuteNonQuery(
            "CREATE TABLE IF NOT EXISTS ParentMessageReads (" +
            "ReadId INTEGER PRIMARY KEY AUTOINCREMENT, " +
            "MessageId INTEGER NOT NULL, " +
            "UserId INTEGER NOT NULL, " +
            "ReadAt TEXT NOT NULL, " +
            "UNIQUE(MessageId,UserId))");
        DatabaseHelper.ExecuteNonQuery("CREATE INDEX IF NOT EXISTS IX_ParentMessageReads_MessageId ON ParentMessageReads(MessageId)");
        DatabaseHelper.ExecuteNonQuery("CREATE INDEX IF NOT EXISTS IX_ParentMessageReads_UserId ON ParentMessageReads(UserId)");
    }

    private static string ReadText(DataRow row, string column)
    {
        return row.Table.Columns.Contains(column) ? Convert.ToString(row[column]) ?? "" : "";
    }

    private static int ReadInt(DataRow row, string column)
    {
        if (!row.Table.Columns.Contains(column)) return 0;
        return int.TryParse(Convert.ToString(row[column]), out var value) ? value : 0;
    }
}

public sealed class SettingsControl : UserControl
{
    public SettingsControl(AppSession session)
    {
        var info = new Label
        {
            Dock = DockStyle.Fill,
            Font = new Font("Microsoft JhengHei UI", 12),
            Padding = new Padding(20),
            Text =
                $"目前使用者：{session.CurrentUser.Username}\n" +
                $"角色：{session.CurrentUser.Role}\n" +
                $"模式：{session.CurrentMode}\n" +
                $"資料範圍：{session.DataScope}\n" +
                $"資料庫位置：{DatabaseHelper.DatabasePath}\n\n" +
                "操作建議：\n" +
                "1. 先看 Dashboard。\n" +
                "2. 再進行記帳、待辦與行事曆。\n" +
                "3. 甘特圖和成就用來展示期末專題亮點。"
        };
        Controls.Add(Page.Shell("新手提示：這頁是系統資訊與操作提示。", info));
    }
}

public sealed class SimpleChart : Control
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Title { get; set; } = "";

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DataTable Data { get; set; } = new();

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.Clear(Color.White);
        e.Graphics.DrawString(Title, new Font("Microsoft JhengHei UI", 12, FontStyle.Bold), Brushes.Black, 10, 10);
        if (Data.Rows.Count == 0)
        {
            e.Graphics.DrawString("目前沒有支出資料", Font, Brushes.Gray, 20, 55);
            return;
        }

        var total = Data.AsEnumerable().Sum(r => Convert.ToInt32(r["Total"]));
        var colors = new[] { Brushes.SteelBlue, Brushes.SeaGreen, Brushes.Orange, Brushes.IndianRed, Brushes.MediumPurple, Brushes.Gray };
        var y = 54;
        for (var i = 0; i < Data.Rows.Count; i++)
        {
            var row = Data.Rows[i];
            var value = Convert.ToInt32(row["Total"]);
            var width = total == 0 ? 0 : value * (Width - 210) / total;
            e.Graphics.FillRectangle(colors[i % colors.Length], 18, y, Math.Max(6, width), 22);
            e.Graphics.DrawString($"{row[0]}  NT$ {value:N0}", Font, Brushes.Black, 28 + width, y + 2);
            y += 34;
        }
    }
}

public sealed class GanttCanvas : Control
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime Start { get; set; } = DateTime.Today;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime End { get; set; } = DateTime.Today.AddDays(14);

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DataTable Items { get; set; } = new();

    public event Action<int, string, string, DateTime, Point>? TaskStatusMenuRequested;

    private readonly List<GanttTaskHit> _taskHits = new();

    private const int HeaderHeight = 146;
    private const int RowHeight = 58;
    private const int BottomPadding = 54;
    private const int TimelineLeftOffset = 500;

    public GanttCanvas()
    {
        Dock = DockStyle.Top;
        BackColor = Color.FromArgb(255, 250, 242);
        DoubleBuffered = true;
        ResizeRedraw = true;
        Font = new Font("Microsoft JhengHei UI", 10);
        MinimumSize = new Size(1560, 460);
        Cursor = Cursors.Default;
    }

    public int GetPreferredCanvasHeight()
    {
        var count = Math.Max(7, Items.Rows.Count);
        return HeaderHeight + count * RowHeight + BottomPadding;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        _taskHits.Clear();
        var g = e.Graphics;
        g.Clear(Color.FromArgb(255, 250, 242));
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        var card = new Rectangle(8, 8, Math.Max(100, Width - 16), Math.Max(100, Height - 16));
        using var cardBrush = new SolidBrush(Color.White);
        using var borderPen = new Pen(Color.FromArgb(254, 215, 170), 1);
        FillRounded(g, card, 20, cardBrush);
        DrawRounded(g, card, 20, borderPen);

        if (End < Start)
        {
            DrawEmpty(g, card, "結束日期不可早於起始日期。");
            return;
        }

        var tasks = ReadTasks().ToList();
        if (tasks.Count == 0)
        {
            DrawEmpty(g, card, "目前沒有待辦資料。請先到「待辦事項」新增任務。");
            return;
        }

        DrawHeader(g, card, tasks);

        var days = Math.Max(1, (End.Date - Start.Date).Days + 1);
        // 左側標題區含「已完成 / 進行中 / 逾期」統計卡，
        // 時間軸要從統計卡右側之後開始，避免「逾期」卡片蓋到第一個日期。
        var left = TimelineLeftOffset;
        var right = 34;
        var top = HeaderHeight;
        var chartW = Math.Max(640, card.Right - right - left);
        var chartX = card.Left + left;
        var gridBottom = card.Bottom - 42;

        DrawTimeline(g, chartX, top, chartW, gridBottom, days);

        for (var i = 0; i < tasks.Count; i++)
        {
            var y = top + i * RowHeight;
            if (y + RowHeight > gridBottom + RowHeight) break;
            DrawTaskRow(g, tasks[i], i, card.Left + 18, chartX, y, chartW, days);
        }

        DrawLegend(g, card);
    }

    private void DrawHeader(Graphics g, Rectangle card, List<GanttTask> tasks)
    {
        using var titleFont = new Font("Microsoft JhengHei UI", 18.0f, FontStyle.Bold);
        using var subFont = new Font("Microsoft JhengHei UI", 9.8f);

        TextRenderer.DrawText(g, "任務甘特圖", titleFont, new Rectangle(card.Left + 22, card.Top + 16, 280, 38),
            Color.FromArgb(67, 56, 202), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

        var days = Math.Max(1, (End.Date - Start.Date).Days + 1);
        TextRenderer.DrawText(g, $"{Start:yyyy/MM/dd} ～ {End:yyyy/MM/dd}｜共 {tasks.Count} 個任務｜{days} 天",
            subFont, new Rectangle(card.Left + 22, card.Top + 54, 520, 26),
            Color.FromArgb(100, 116, 139), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

        var done = tasks.Count(t => IsDone(t.Status));
        var overdue = tasks.Count(t => !IsDone(t.Status) && t.Due.Date < DateTime.Today);
        var doing = tasks.Count - done - overdue;

        var chipY = card.Top + 88;
        var chipX = card.Left + 22;
        DrawChip(g, new Rectangle(chipX, chipY, 130, 44), "已完成", $"{done} 項", Color.FromArgb(220, 252, 231), Color.FromArgb(21, 128, 61));
        DrawChip(g, new Rectangle(chipX + 146, chipY, 130, 44), "進行中", $"{doing} 項", Color.FromArgb(219, 234, 254), Color.FromArgb(30, 64, 175));
        DrawChip(g, new Rectangle(chipX + 292, chipY, 130, 44), "逾期", $"{overdue} 項", Color.FromArgb(254, 226, 226), Color.FromArgb(185, 28, 28));
    }

    private static void DrawChip(Graphics g, Rectangle rect, string title, string value, Color back, Color fore)
    {
        using var b = new SolidBrush(back);
        using var p = new Pen(ControlPaint.Light(back), 1);
        FillRounded(g, rect, 16, b);
        DrawRounded(g, rect, 16, p);

        using var titleBrush = new SolidBrush(Color.FromArgb(71, 85, 105));
        using var valueBrush = new SolidBrush(fore);
        using var titleFont = new Font("Microsoft JhengHei UI", 8.8f, FontStyle.Bold);
        using var valueFont = new Font("Microsoft JhengHei UI", 11.5f, FontStyle.Bold);
        using var sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoClip };

        g.DrawString(title, titleFont, titleBrush, new RectangleF(rect.X + 12, rect.Y + 5, rect.Width - 24, 16), sf);
        g.DrawString(value, valueFont, valueBrush, new RectangleF(rect.X + 12, rect.Y + 20, rect.Width - 24, 21), sf);
    }

    private void DrawTimeline(Graphics g, int chartX, int top, int chartW, int gridBottom, int days)
    {
        using var headerBrush = new SolidBrush(Color.FromArgb(255, 247, 237));
        using var gridPen = new Pen(Color.FromArgb(241, 245, 249), 1);
        using var majorPen = new Pen(Color.FromArgb(226, 232, 240), 1);
        using var todayPen = new Pen(Color.FromArgb(239, 68, 68), 2);
        using var font = new Font("Microsoft JhengHei UI", 8.4f, FontStyle.Bold);

        g.FillRectangle(headerBrush, chartX, top - 34, chartW, 28);
        g.DrawLine(majorPen, chartX, top - 6, chartX + chartW, top - 6);

        var pxPerDay = chartW / Math.Max(1, days);
        var step = pxPerDay < 58 ? 3 : pxPerDay < 80 ? 2 : 1;
        if (days > 21) step = Math.Max(step, (int)Math.Ceiling(days / 12.0));

        for (var d = 0; d < days; d++)
        {
            var x = chartX + d * chartW / days;
            if (d % step == 0)
            {
                TextRenderer.DrawText(g, Start.AddDays(d).ToString("MM/dd"), font,
                    new Rectangle(x - 30, top - 32, 76, 24), Color.FromArgb(100, 116, 139),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoClipping);
                g.DrawLine(gridPen, x, top - 6, x, gridBottom);
            }
        }

        if (DateTime.Today >= Start.Date && DateTime.Today <= End.Date)
        {
            var todayX = chartX + (DateTime.Today.Date - Start.Date).Days * chartW / days;
            g.DrawLine(todayPen, todayX, top - 42, todayX, gridBottom);
            TextRenderer.DrawText(g, "今天", font, new Rectangle(todayX + 5, top - 56, 58, 20),
                Color.FromArgb(220, 38, 38), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    private void DrawTaskRow(Graphics g, GanttTask task, int index, int leftX, int chartX, int y, int chartW, int days)
    {
        var rowRect = new Rectangle(leftX, y, Math.Max(200, Width - leftX - 42), RowHeight - 8);
        var rowColor = index % 2 == 0 ? Color.FromArgb(255, 251, 235) : Color.White;
        using var rowBrush = new SolidBrush(rowColor);
        using var rowPen = new Pen(Color.FromArgb(241, 245, 249), 1);
        FillRounded(g, rowRect, 12, rowBrush);
        DrawRounded(g, rowRect, 12, rowPen);

        var statusText = StatusText(task.Status, task.Due);
        var statusColor = StatusColor(task.Status, task.Due);
        using var dotBrush = new SolidBrush(statusColor);

        g.FillEllipse(dotBrush, leftX + 14, y + 17, 10, 10);

        TextRenderer.DrawText(g, task.Title, new Font("Microsoft JhengHei UI", 9.8f, FontStyle.Bold),
            new Rectangle(leftX + 32, y + 4, 250, 24), Color.FromArgb(15, 23, 42),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

        TextRenderer.DrawText(g, $"{task.Start:MM/dd}–{task.Due:MM/dd}　{PriorityText(task.Priority)}",
            new Font("Microsoft JhengHei UI", 8.6f),
            new Rectangle(leftX + 32, y + 28, 250, 20), Color.FromArgb(100, 116, 139),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

        var chipRect = new Rectangle(leftX + 292, y + 14, 92, 28);
        using var chipBack = new SolidBrush(StatusSoftColor(task.Status, task.Due));
        using var chipBorder = new Pen(ControlPaint.Dark(StatusSoftColor(task.Status, task.Due)), 1);
        FillRounded(g, chipRect, 14, chipBack);
        DrawRounded(g, chipRect, 14, chipBorder);
        TextRenderer.DrawText(g, statusText + " ▼", new Font("Microsoft JhengHei UI", 8.6f, FontStyle.Bold),
            chipRect, StatusTextColor(task.Status, task.Due), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

        if (task.Id > 0)
        {
            _taskHits.Add(new GanttTaskHit(task.Id, task.Title, task.Status, task.Due, rowRect));
        }

        var startOffset = Math.Max(0, (task.Start.Date - Start.Date).Days);
        var endOffset = Math.Min(days, Math.Max(startOffset + 1, (task.Due.Date - Start.Date).Days + 1));
        if (task.Due.Date < Start.Date || task.Start.Date > End.Date)
        {
            return;
        }

        var x1 = chartX + startOffset * chartW / days;
        var x2 = chartX + endOffset * chartW / days;
        var barW = Math.Max(26, x2 - x1);
        var barRect = new Rectangle(x1, y + 18, barW, 22);

        using var trackBrush = new SolidBrush(Color.FromArgb(241, 245, 249));
        FillRounded(g, new Rectangle(chartX, y + 20, chartW, 18), 9, trackBrush);

        using var barBrush = new SolidBrush(statusColor);
        using var barBorder = new Pen(ControlPaint.Dark(statusColor), 1);
        FillRounded(g, barRect, 10, barBrush);
        DrawRounded(g, barRect, 10, barBorder);

        if (barRect.Width >= 86)
        {
            TextRenderer.DrawText(g, statusText, new Font("Microsoft JhengHei UI", 8.4f, FontStyle.Bold),
                new Rectangle(barRect.X + 8, barRect.Y + 1, barRect.Width - 12, barRect.Height - 2),
                Color.White, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    private void DrawLegend(Graphics g, Rectangle card)
    {
        var y = card.Bottom - 34;
        DrawLegendItem(g, card.Left + 22, y, Color.FromArgb(59, 130, 246), "進行中 / 未完成");
        DrawLegendItem(g, card.Left + 168, y, Color.FromArgb(34, 197, 94), "已完成");
        DrawLegendItem(g, card.Left + 264, y, Color.FromArgb(239, 68, 68), "逾期");
    }

    private static void DrawLegendItem(Graphics g, int x, int y, Color color, string text)
    {
        using var b = new SolidBrush(color);
        g.FillEllipse(b, x, y + 4, 12, 12);
        TextRenderer.DrawText(g, text, new Font("Microsoft JhengHei UI", 9.0f),
            new Rectangle(x + 18, y, 140, 22), Color.FromArgb(71, 85, 105),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }

    private void DrawEmpty(Graphics g, Rectangle card, string message)
    {
        TextRenderer.DrawText(g, "任務甘特圖", new Font("Microsoft JhengHei UI", 18, FontStyle.Bold),
            new Rectangle(card.Left + 22, card.Top + 22, 220, 34), Color.FromArgb(67, 56, 202),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

        using var emptyBrush = new SolidBrush(Color.FromArgb(255, 247, 237));
        var box = new Rectangle(card.Left + 32, card.Top + 82, card.Width - 64, 92);
        FillRounded(g, box, 18, emptyBrush);
        TextRenderer.DrawText(g, message, new Font("Microsoft JhengHei UI", 12, FontStyle.Bold),
            box, Color.FromArgb(100, 116, 139), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Cursor = HitTestTask(e.Location) == null ? Cursors.Default : Cursors.Hand;
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        Cursor = Cursors.Default;
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left && e.Button != MouseButtons.Right) return;

        var hit = HitTestTask(e.Location);
        if (hit == null) return;
        TaskStatusMenuRequested?.Invoke(hit.Id, hit.Title, hit.Status, hit.Due, PointToScreen(e.Location));
    }

    private GanttTaskHit? HitTestTask(Point location)
    {
        for (var i = _taskHits.Count - 1; i >= 0; i--)
        {
            if (_taskHits[i].Bounds.Contains(location)) return _taskHits[i];
        }
        return null;
    }

    private IEnumerable<GanttTask> ReadTasks()
    {
        foreach (DataRow row in Items.Rows)
        {
            _ = int.TryParse(Cell(row, "編號", 0), out var id);
            var title = Cell(row, "標題", 1);
            var priority = Cell(row, "優先", 4);
            var status = Cell(row, "狀態", 5);
            DateTime.TryParse(Cell(row, "開始日", 2), out var st);
            DateTime.TryParse(Cell(row, "到期日", 3), out var due);
            if (st == default) st = Start;
            if (due == default) due = st;
            if (due < st) due = st;
            yield return new GanttTask(id, title, st.Date, due.Date, priority, status);
        }
    }

    private static string Cell(DataRow row, string column, int fallbackIndex)
    {
        if (row.Table.Columns.Contains(column)) return Convert.ToString(row[column]) ?? "";
        return row.ItemArray.Length > fallbackIndex ? Convert.ToString(row[fallbackIndex]) ?? "" : "";
    }

    private static bool IsDone(string status) => status.Contains("完成") && !status.Contains("未完成");

    private static string StatusText(string status, DateTime due)
    {
        if (IsDone(status)) return "已完成";
        if (due.Date < DateTime.Today) return "逾期";
        return string.IsNullOrWhiteSpace(status) ? "進行中" : status;
    }

    private static Color StatusColor(string status, DateTime due)
    {
        if (IsDone(status)) return Color.FromArgb(34, 197, 94);
        if (due.Date < DateTime.Today) return Color.FromArgb(239, 68, 68);
        return Color.FromArgb(59, 130, 246);
    }

    private static Color StatusSoftColor(string status, DateTime due)
    {
        if (IsDone(status)) return Color.FromArgb(220, 252, 231);
        if (due.Date < DateTime.Today) return Color.FromArgb(254, 226, 226);
        return Color.FromArgb(219, 234, 254);
    }

    private static Color StatusTextColor(string status, DateTime due)
    {
        if (IsDone(status)) return Color.FromArgb(21, 128, 61);
        if (due.Date < DateTime.Today) return Color.FromArgb(185, 28, 28);
        return Color.FromArgb(30, 64, 175);
    }

    private static string PriorityText(string priority)
    {
        return priority switch
        {
            "High" => "高優先",
            "Medium" => "中優先",
            "Low" => "低優先",
            _ => priority
        };
    }

    private static void FillRounded(Graphics g, Rectangle rect, int radius, Brush brush)
    {
        using var path = RoundedPath(rect, radius);
        g.FillPath(brush, path);
    }

    private static void DrawRounded(Graphics g, Rectangle rect, int radius, Pen pen)
    {
        using var path = RoundedPath(rect, radius);
        g.DrawPath(pen, path);
    }

    private static System.Drawing.Drawing2D.GraphicsPath RoundedPath(Rectangle rect, int radius)
    {
        var path = new System.Drawing.Drawing2D.GraphicsPath();
        var r = Math.Max(2, Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2));
        var d = r * 2;
        var arc = new Rectangle(rect.Left, rect.Top, d, d);
        path.AddArc(arc, 180, 90);
        arc.X = rect.Right - d;
        path.AddArc(arc, 270, 90);
        arc.Y = rect.Bottom - d;
        path.AddArc(arc, 0, 90);
        arc.X = rect.Left;
        path.AddArc(arc, 90, 90);
        path.CloseFigure();
        return path;
    }

    private sealed record GanttTask(int Id, string Title, DateTime Start, DateTime Due, string Priority, string Status);

    private sealed record GanttTaskHit(int Id, string Title, string Status, DateTime Due, Rectangle Bounds);
}
