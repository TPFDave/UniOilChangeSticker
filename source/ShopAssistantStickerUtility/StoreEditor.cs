using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ShopAssistantStickerUtility;

internal sealed class StoreEditor : Form
{
	private readonly FlowLayoutPanel rows = Theme.Column();

	private readonly Label error = Theme.Label("", 9);

	internal PartsStore[] Result { get; private set; }

	internal StoreEditor(PartsStore[] stores)
	{
		Text = "Parts stores";
		base.StartPosition = FormStartPosition.CenterParent;
		base.FormBorderStyle = FormBorderStyle.FixedDialog;
		base.MinimizeBox = (base.MaximizeBox = false);
		base.ShowInTaskbar = false;
		base.AutoScaleMode = AutoScaleMode.None;
		Font = new Font("Segoe UI", 10f);
		BackColor = Theme.Background;
		base.ClientSize = new Size(396, 384);
		Label label = Theme.Label("Store labels", 15, bold: true);
		label.Location = new Point(16, 12);
		Label label2 = Theme.Label("Each name appears before Return, Core and Warranty.", 9);
		label2.Location = new Point(16, 46);
		Panel panel = new Panel
		{
			Location = new Point(16, 76),
			Size = new Size(364, 212),
			AutoScroll = true
		};
		panel.Controls.Add(rows);
		foreach (PartsStore partsStore in stores)
		{
			AddRow(partsStore.Copy());
		}
		error.ForeColor = Theme.Error;
		error.Location = new Point(16, 296);
		Button button = Theme.Button("+ Add store");
		button.SetBounds(16, 332, 110, 36);
		button.Click += delegate
		{
			AddRow(new PartsStore()).Focus();
		};
		Button button2 = Theme.Button("Cancel");
		button2.SetBounds(190, 332, 90, 36);
		button2.DialogResult = DialogResult.Cancel;
		Button button3 = Theme.Button("Done", primary: true);
		button3.SetBounds(288, 332, 92, 36);
		button3.Click += delegate
		{
			Finish();
		};
		base.Controls.AddRange(new Control[7] { label, label2, panel, error, button, button2, button3 });
		base.AcceptButton = button3;
		base.CancelButton = button2;
		Theme.ScaleToScreen(this);
		scaled = true;
	}

	private bool scaled;

	private TextBox AddRow(PartsStore store)
	{
		FlowLayoutPanel row = new FlowLayoutPanel
		{
			AutoSize = true,
			WrapContents = false,
			Tag = store,
			Margin = Padding.Empty
		};
		TextBox textBox = new TextBox();
		textBox.Width = 232;
		textBox.MaxLength = 24;
		textBox.Text = store.Name;
		textBox.AccessibleName = "Store label";
		textBox.Margin = new Padding(0, 6, 6, 0);
		TextBox textBox2 = textBox;
		Button button = Theme.Button("Remove");
		button.Width = 95;
		button.Click += delegate
		{
			row.Dispose();
		};
		row.Controls.AddRange(new Control[2] { textBox2, button });
		if (scaled)
		{
			Theme.ScaleToScreen(row);
		}
		rows.Controls.Add(row);
		return textBox2;
	}

	private void Finish()
	{
		List<PartsStore> list = new List<PartsStore>();
		foreach (Control control in rows.Controls)
		{
			PartsStore store = (PartsStore)control.Tag;
			store.Name = control.Controls[0].Text.Trim();
			if (store.Name.Length == 0 || list.Any((PartsStore s) => string.Equals(s.Name, store.Name, StringComparison.OrdinalIgnoreCase)))
			{
				error.Text = "Enter a different, non-empty label for each store.";
				control.Controls[0].Focus();
				return;
			}
			list.Add(store);
		}
		Result = list.ToArray();
		base.DialogResult = DialogResult.OK;
	}
}
