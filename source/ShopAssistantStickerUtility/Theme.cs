using System.Drawing;
using System.Windows.Forms;

namespace ShopAssistantStickerUtility;

internal static class Theme
{
	internal static readonly Color Background = Color.FromArgb(241, 244, 242);

	internal static readonly Color Ink = Color.FromArgb(19, 34, 29);

	internal static readonly Color Muted = Color.FromArgb(67, 84, 76);

	internal static readonly Color Accent = Color.FromArgb(23, 83, 64);

	internal static readonly Color Error = Color.FromArgb(142, 43, 35);

	internal static readonly Color Border = Color.FromArgb(218, 226, 221);

	internal static Label Label(string text, int size, bool bold = false)
	{
		Label label = new Label();
		label.AutoSize = true;
		label.Text = text;
		label.ForeColor = Ink;
		label.Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular);
		label.Margin = Padding.Empty;
		label.UseMnemonic = false;
		return label;
	}

	internal static Button Button(string text, bool primary = false)
	{
		Button button = new Button();
		button.Text = text;
		button.Height = 36;
		button.FlatStyle = FlatStyle.Flat;
		button.BackColor = (primary ? Accent : Color.White);
		button.ForeColor = (primary ? Color.White : Ink);
		button.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
		button.Cursor = Cursors.Hand;
		button.UseVisualStyleBackColor = false;
		Button button2 = button;
		button2.FlatAppearance.BorderColor = (primary ? Accent : Border);
		return button2;
	}

	internal static FlowLayoutPanel Column(int width = 0)
	{
		FlowLayoutPanel flowLayoutPanel = new FlowLayoutPanel();
		flowLayoutPanel.AutoSize = true;
		flowLayoutPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
		flowLayoutPanel.FlowDirection = FlowDirection.TopDown;
		flowLayoutPanel.WrapContents = false;
		flowLayoutPanel.Margin = Padding.Empty;
		flowLayoutPanel.MinimumSize = new Size(width, 0);
		return flowLayoutPanel;
	}
}
