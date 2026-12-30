using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace VibeController.App.Services;

public sealed class TrayIconService : IDisposable
{
    private readonly Forms.NotifyIcon _icon;
    private readonly Forms.ToolStripMenuItem _statusItem;
    private readonly Forms.ToolStripMenuItem _toggleItem;

    public TrayIconService(Action open, Action toggle, Action exit)
    {
        var menu = new Forms.ContextMenuStrip();
        _statusItem = new Forms.ToolStripMenuItem("当前映射：全局") { Enabled = false };
        _toggleItem = new Forms.ToolStripMenuItem("暂停映射", null, (_, _) => toggle());
        menu.Items.Add(_statusItem);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("打开 VibeController", null, (_, _) => open());
        menu.Items.Add(_toggleItem);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("退出", null, (_, _) => exit());

        _icon = new Forms.NotifyIcon
        {
            Text = "VibeController · 全局",
            Icon = Drawing.SystemIcons.Application,
            ContextMenuStrip = menu,
            Visible = true,
        };
        _icon.DoubleClick += (_, _) => open();
    }

    public void UpdateStatus(bool mappingEnabled, string? activeApp)
    {
        var scope = string.IsNullOrWhiteSpace(activeApp) ? "全局" : $"{activeApp}.exe";
        _statusItem.Text = mappingEnabled ? $"当前映射：{scope}" : $"映射已暂停（{scope}）";
        _toggleItem.Text = mappingEnabled ? "暂停映射" : "启用映射";
        var tooltip = mappingEnabled ? $"VibeController · {scope}" : "VibeController · 已暂停";
        _icon.Text = tooltip.Length > 63 ? tooltip[..63] : tooltip;
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.ContextMenuStrip?.Dispose();
        _icon.Dispose();
    }
}
