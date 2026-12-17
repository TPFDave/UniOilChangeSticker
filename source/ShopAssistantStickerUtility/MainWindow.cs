using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ShopAssistantStickerUtility;

internal sealed class MainWindow : Form
{
	private readonly SettingsStore store;

	private AppSettings settings;

	private readonly Panel content = new Panel
	{
		Dock = DockStyle.Fill
	};

	private readonly TableLayoutPanel printPanel = new TableLayoutPanel
	{
		Dock = DockStyle.Fill,
		ColumnCount = 2,
		RowCount = 1
	};

	private readonly TextBox odometer = new TextBox
	{
		Width = 315,
		MaxLength = 20,
		AccessibleName = "Current mileage"
	};

	private readonly RadioButton[] packages = new RadioButton[3];

	private readonly Button print = Theme.Button("Print sticker", primary: true);

	private readonly TextBox ro = new TextBox
	{
		Width = 168,
		MaxLength = 20,
		AccessibleName = "RO number"
	};

	private readonly Button printKey = Theme.Button("Print key tag", primary: true);

	private readonly FlowLayoutPanel parts = new FlowLayoutPanel
	{
		AutoSize = true,
		WrapContents = false,
		Margin = Padding.Empty
	};

	private readonly FlowLayoutPanel stores = Theme.Column();

	private readonly Panel inputs = new Panel
	{
		Dock = DockStyle.Fill,
		AutoScroll = true,
		Margin = Padding.Empty
	};

	private readonly Label partsHint = Theme.Label("", 9);

	private readonly Label previewTitle = Theme.Label("Sticker preview", 12, bold: true);

	private readonly Func<LabelJob, string> send;

	private int openMenu = -1;

	private LabelJob displayed;

	private readonly Button printTab = Theme.Tab("Print");

	private readonly Button settingsTab = Theme.Tab("Settings");

	private readonly Label status = Theme.Label("", 9);

	private readonly Label destination = Theme.Label("", 9);

	private readonly StickerPreview preview = new StickerPreview
	{
		Dock = DockStyle.Fill
	};

	private SettingsView settingsView;

	private bool printing;

	internal MainWindow(SettingsStore store, Func<LabelJob, string> send = null)
	{
		MainWindow mainWindow = this;
		this.send = send ?? ((Func<LabelJob, string>)((LabelJob job) => StickerPrinter.Print(job)));
		this.store = store;
		string loadError = null;
		try
		{
			settings = store.Load();
		}
		catch (Exception ex)
		{
			settings = new AppSettings();
			loadError = "Saved settings could not be loaded. " + ex.Message;
		}
		Text = "Shop Assistant Sticker Utility";
		try
		{
			base.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
		}
		catch (Exception)
		{
		}
		base.StartPosition = FormStartPosition.CenterScreen;
		base.ClientSize = new Size(906, Math.Max(520, Math.Min(700, Screen.PrimaryScreen.WorkingArea.Height - 48)));
		MinimumSize = new Size(808, 554);
		base.AutoScaleDimensions = new SizeF(96f, 96f);
		base.AutoScaleMode = AutoScaleMode.Dpi;
		Font = new Font("Segoe UI", 10f);
		ForeColor = Theme.Ink;
		BackColor = Theme.Background;
		TableLayoutPanel tableLayoutPanel = new TableLayoutPanel
		{
			ColumnCount = 2,
			Dock = DockStyle.Top,
			Height = 72,
			Padding = new Padding(26, 0, 26, 0),
			BackColor = Theme.Forest
		};
		tableLayoutPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
		tableLayoutPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		Theme.Brand brand = new Theme.Brand("Sticker Utility");
		brand.Anchor = AnchorStyles.Left;
		tableLayoutPanel.Controls.Add(brand, 0, 0);
		FlowLayoutPanel flowLayoutPanel = new FlowLayoutPanel
		{
			FlowDirection = FlowDirection.LeftToRight,
			WrapContents = false,
			AutoSize = true,
			Anchor = AnchorStyles.Right,
			Margin = Padding.Empty
		};
		printTab.Width = 86;
		settingsTab.Width = 100;
		flowLayoutPanel.Controls.AddRange(new Control[2] { printTab, settingsTab });
		tableLayoutPanel.Controls.Add(flowLayoutPanel, 1, 0);
		printTab.Click += delegate
		{
			ShowPrint();
		};
		settingsTab.Click += delegate
		{
			ShowSettings();
		};
		BuildPrintPanel();
		content.Controls.Add(printPanel);
		base.Controls.Add(content);
		base.Controls.Add(tableLayoutPanel);
		RefreshPrint();
		ShowPrint();
		if (loadError != null)
		{
			SetStatus(loadError, error: true);
		}
		else if (string.IsNullOrWhiteSpace(settings.PrinterName))
		{
			SetStatus("Choose a label printer and roll size in Settings to get started.");
		}
		base.Shown += delegate
		{
			if (loadError == null && !store.HasSettings)
			{
				mainWindow.ShowSettings();
			}
			else
			{
				mainWindow.odometer.Focus();
			}
		};
	}

	private void BuildPrintPanel()
	{
		printPanel.Padding = new Padding(26, 24, 26, 24);
		printPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 365f));
		printPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
		printPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
		FlowLayoutPanel flowLayoutPanel = Theme.Column();
		flowLayoutPanel.Margin = new Padding(0, 0, 16, 0);
		flowLayoutPanel.Controls.Add(Theme.Label("Print a sticker", 22, bold: true));
		Label label = Theme.Label("Current mileage", 10, bold: true);
		label.Margin = new Padding(0, 10, 0, 4);
		odometer.Font = new Font("Segoe UI", 17f);
		odometer.Margin = Padding.Empty;
		odometer.TextChanged += delegate
		{
			SetStatus("");
			UpdateDue();
		};
		odometer.Enter += delegate
		{
			UpdateDue();
		};
		odometer.Click += delegate
		{
			UpdateDue();
		};
		flowLayoutPanel.Controls.Add(label);
		flowLayoutPanel.Controls.Add(odometer);
		Label label2 = Theme.Label("Oil change package", 10, bold: true);
		label2.Margin = new Padding(0, 10, 0, 3);
		flowLayoutPanel.Controls.Add(label2);
		for (int i = 0; i < packages.Length; i++)
		{
			RadioButton choice = new RadioButton
			{
				Width = 329,
				Height = 26,
				AutoEllipsis = true,
				UseMnemonic = false,
				Margin = Padding.Empty
			};
			choice.CheckedChanged += delegate
			{
				if (choice.Checked)
				{
					UpdateDue();
				}
			};
			choice.Enter += delegate
			{
				UpdateDue();
			};
			packages[i] = choice;
			flowLayoutPanel.Controls.Add(choice);
		}
		print.Width = 315;
		print.Height = 40;
		print.Margin = new Padding(0, 8, 0, 0);
		print.Click += async delegate
		{
			await SubmitOil();
		};
		flowLayoutPanel.Controls.Add(print);
		BuildQuickPrint(flowLayoutPanel);
		inputs.Controls.Add(flowLayoutPanel);
		printPanel.Controls.Add(inputs, 0, 0);
		TableLayoutPanel tableLayoutPanel = new TableLayoutPanel();
		tableLayoutPanel.ColumnCount = 1;
		tableLayoutPanel.RowCount = 4;
		tableLayoutPanel.Dock = DockStyle.Fill;
		tableLayoutPanel.Padding = new Padding(17);
		Theme.Card(tableLayoutPanel);
		tableLayoutPanel.Margin = Padding.Empty;
		TableLayoutPanel tableLayoutPanel2 = tableLayoutPanel;
		tableLayoutPanel2.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		tableLayoutPanel2.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
		tableLayoutPanel2.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		tableLayoutPanel2.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		tableLayoutPanel2.Controls.Add(previewTitle, 0, 0);
		tableLayoutPanel2.Controls.Add(preview, 0, 1);
		destination.ForeColor = Theme.Muted;
		destination.Dock = DockStyle.Fill;
		tableLayoutPanel2.Controls.Add(destination, 0, 2);
		status.Dock = DockStyle.Fill;
		status.Margin = new Padding(0, 5, 0, 0);
		tableLayoutPanel2.Controls.Add(status, 0, 3);
		printPanel.Controls.Add(tableLayoutPanel2, 1, 0);
	}

	private void BuildQuickPrint(FlowLayoutPanel editor)
	{
		Label label = Theme.Label("RO number", 10, bold: true);
		label.Margin = new Padding(0, 17, 0, 4);
		editor.Controls.Add(label);
		FlowLayoutPanel flowLayoutPanel = new FlowLayoutPanel();
		flowLayoutPanel.AutoSize = true;
		flowLayoutPanel.WrapContents = false;
		flowLayoutPanel.Margin = Padding.Empty;
		FlowLayoutPanel flowLayoutPanel2 = flowLayoutPanel;
		ro.Font = new Font("Segoe UI", 17f);
		ro.Margin = new Padding(0, 0, 8, 0);
		ro.Enter += delegate
		{
			ShowKey();
		};
		ro.Click += delegate
		{
			ShowKey();
		};
		ro.TextChanged += delegate
		{
			SetStatus("");
			ShowKey();
		};
		printKey.Width = 139;
		printKey.Height = 38;
		printKey.Margin = Padding.Empty;
		printKey.Click += async delegate
		{
			ShowKey();
			if (ro.Text.Trim().Length == 0)
			{
				SetStatus("Enter the repair order number first.", error: true);
				ro.Focus();
			}
			else
			{
				await Submit(KeyJob(), ro);
			}
		};
		flowLayoutPanel2.Controls.AddRange(new Control[2] { ro, printKey });
		editor.Controls.Add(flowLayoutPanel2);
		Label label2 = Theme.Label("Parts stickers", 10, bold: true);
		label2.Margin = new Padding(0, 17, 0, 3);
		editor.Controls.Add(label2);
		partsHint.ForeColor = Theme.Muted;
		partsHint.Margin = new Padding(0, 0, 0, 7);
		editor.Controls.Add(partsHint);
		LabelPreset[] array = settings.Generic.Buttons(settings);
		for (int i = 0; i < array.Length; i++)
		{
			int index = i;
			Button button = Theme.Button(array[index].ButtonText);
			button.Width = 101;
			button.Margin = new Padding(0, 0, (index != 2) ? 6 : 0, 0);
			button.MouseEnter += delegate
			{
				OpenStores(index);
			};
			button.KeyDown += delegate(object sender, KeyEventArgs args)
			{
				if (args.KeyCode == Keys.Down && settings.Stores.Length != 0)
				{
					args.SuppressKeyPress = true;
					OpenStores(index);
					stores.Controls[0].Focus();
				}
			};
			button.Click += async delegate
			{
				await Submit(PartJob(settings.Generic, index), null);
			};
			parts.Controls.Add(button);
		}
		editor.Controls.Add(parts);
		editor.Controls.Add(stores);
		inputs.MouseMove += delegate
		{
			LeaveParts();
		};
		label2.MouseEnter += delegate
		{
			LeaveParts();
		};
		partsHint.MouseEnter += delegate
		{
			LeaveParts();
		};
		preview.MouseEnter += delegate
		{
			LeaveParts();
		};
		ro.MouseEnter += delegate
		{
			LeaveParts();
		};
		odometer.MouseEnter += delegate
		{
			LeaveParts();
		};
	}

	private void LeaveParts()
	{
		if (!printing && openMenu >= 0)
		{
			CloseStores();
			if (ro.Focused)
			{
				ShowKey();
			}
			else if (odometer.Focused)
			{
				UpdateDue();
			}
		}
	}

	private LabelJob PartJob(PartsStore store, int index)
	{
		LabelPreset labelPreset = store.Buttons(settings)[index];
		return new LabelJob(labelPreset.Profile, labelPreset.Name);
	}

	private void OpenStores(int index)
	{
		if (printing)
		{
			return;
		}
		Display(PartJob(settings.Generic, index));
		if (openMenu == index)
		{
			return;
		}
		CloseStores();
		openMenu = index;
		parts.Controls[index].BackColor = Theme.Hover;
		stores.SuspendLayout();
		PartsStore[] array = settings.Stores;
		foreach (PartsStore partsStore in array)
		{
			LabelJob job = PartJob(partsStore, index);
			Button button = Theme.Button(job.Text);
			button.Width = parts.Width;
			button.Height = parts.Controls[index].Height;
			button.UseMnemonic = false;
			button.AutoEllipsis = true;
			button.Margin = Padding.Empty;
			button.MouseEnter += delegate
			{
				if (!printing)
				{
					Display(job);
				}
			};
			button.Enter += delegate
			{
				if (!printing)
				{
					Display(job);
				}
			};
			button.Click += async delegate
			{
				await Submit(job, null);
			};
			stores.Controls.Add(button);
		}
		stores.ResumeLayout(performLayout: true);
	}

	private void CloseStores()
	{
		if (openMenu >= 0)
		{
			parts.Controls[openMenu].BackColor = Color.White;
			openMenu = -1;
			while (stores.Controls.Count > 0)
			{
				stores.Controls[0].Dispose();
			}
		}
	}

	private LabelJob KeyJob()
	{
		return new LabelJob(settings.KeyTag ?? settings, (ro.Text.Trim().Length > 0) ? ro.Text.Trim() : "----", keyTag: true);
	}

	private void ShowKey()
	{
		if (!printing)
		{
			CloseStores();
			base.AcceptButton = printKey;
			Display(KeyJob());
		}
	}

	private void ShowPrint()
	{
		if (settingsView != null)
		{
			settingsView.Hide();
		}
		printPanel.Show();
		printPanel.BringToFront();
		SetTab(isPrint: true);
		UpdateDue();
		odometer.Focus();
	}

	private void ShowSettings()
	{
		if (!printing)
		{
			CloseStores();
			if (settingsView == null)
			{
				settingsView = new SettingsView(settings, SaveSettings)
				{
					Dock = DockStyle.Fill
				};
				content.Controls.Add(settingsView);
			}
			else
			{
				settingsView.RefreshPrinters();
			}
			printPanel.Hide();
			settingsView.Show();
			settingsView.BringToFront();
			settingsView.SetOdometer(Mileage.TryRead(odometer.Text, out var miles) ? new int?(miles) : null);
			SetTab(isPrint: false);
			base.AcceptButton = null;
			settingsView.SelectFirst();
		}
	}

	private void SetTab(bool isPrint)
	{
		Theme.SelectTab(printTab, isPrint);
		Theme.SelectTab(settingsTab, !isPrint);
	}

	private void SaveSettings(AppSettings next)
	{
		store.Save(next);
		settings = next;
		settingsView.Dispose();
		settingsView = null;
		RefreshPrint();
		ShowPrint();
		if (string.IsNullOrEmpty(settings.PrinterName))
		{
			SetStatus("Settings saved. Choose a printer before printing.");
		}
		else if (preview.PaperReady)
		{
			SetStatus("Settings saved.");
		}
	}

	private void RefreshPrint()
	{
		for (int i = 0; i < packages.Length; i++)
		{
			ServicePackage servicePackage = settings.Packages[i];
			packages[i].Text = servicePackage.Label + "  •  " + servicePackage.Miles.ToString("N0", Mileage.Format) + " mi";
		}
		packages[settings.DefaultPackage].Checked = true;
		partsHint.Text = ((settings.Stores.Length == 0) ? "Click to print. Add stores in Settings." : "Click for generic or hover to choose a store.");
		displayed = null;
		UpdateDue();
	}

	private void Display(LabelJob job)
	{
		PrintProfile profile = job.Profile;
		bool flag = displayed != null && displayed.Profile == profile;
		displayed = job;
		previewTitle.Text = ((job.Oil != null) ? "Sticker preview" : job.Title);
		if (flag)
		{
			preview.SetJob(job, preview.Geometry, preview.PaperReady);
			return;
		}
		string printerName = profile.PrinterName;
		StickerPaper stickerPaper = StickerPaper.ForStock(profile);
		bool flag2 = false;
		try
		{
			if (!string.IsNullOrEmpty(printerName))
			{
				printerName = StickerPrinter.ResolvePrinter(printerName).PrinterName;
			}
			stickerPaper = StickerPrinter.Preview(profile);
			flag2 = !string.IsNullOrEmpty(printerName);
		}
		catch (Exception ex)
		{
			SetStatus(ex.Message, error: true);
		}
		if (string.IsNullOrEmpty(printerName))
		{
			destination.Text = "No printer selected";
		}
		else if (flag2)
		{
			destination.Text = printerName + "   •   " + SettingsView.SizeText(stickerPaper.Size.Width, stickerPaper.Size.Height);
		}
		else
		{
			destination.Text = printerName + "   •   Check printer settings";
		}
		preview.SetJob(job, stickerPaper, flag2);
	}

	private void UpdateDue()
	{
		if (!printing)
		{
			CloseStores();
			base.AcceptButton = print;
			int num = Array.FindIndex(packages, (RadioButton option) => option.Checked);
			int miles;
			long? due = ((num >= 0 && Mileage.TryRead(odometer.Text, out miles)) ? new long?(Mileage.Next(miles, settings.Packages[num].Miles, settings.Rounding)) : null);
			Display(new LabelJob(settings, due));
		}
	}

	private async Task SubmitOil()
	{
		UpdateDue();
		if (!displayed.Due.HasValue)
		{
			SetStatus("Enter the vehicle's current mileage as a whole number.", error: true);
			odometer.Focus();
			odometer.SelectAll();
		}
		else
		{
			await Submit(displayed, odometer);
		}
	}

	private async Task Submit(LabelJob job, TextBox input)
	{
		if (printing)
		{
			return;
		}
		Display(job);
		if (string.IsNullOrWhiteSpace(job.Profile.PrinterName))
		{
			SetStatus("Choose a printer and roll size in Settings for " + job.Title + ".", error: true);
			return;
		}
		printing = true;
		Panel panel = inputs;
		Button button = settingsTab;
		bool flag2 = (printTab.Enabled = false);
		bool enabled = (button.Enabled = flag2);
		panel.Enabled = enabled;
		SetStatus("Sending " + job.Title + " to the printer...");
		try
		{
			int num = default(int);
			_ = num;
			_ = 0;
			try
			{
				SetStatus(string.Concat(str2: await Task.Run(() => send(job)), str0: job.Title, str1: " sent to ", str3: "."));
			}
			catch (Exception ex)
			{
				SetStatus("Could not send the sticker. " + ex.Message, error: true);
			}
		}
		finally
		{
			Panel panel2 = inputs;
			Button button2 = settingsTab;
			bool flag5 = (printTab.Enabled = true);
			bool enabled2 = (button2.Enabled = flag5);
			panel2.Enabled = enabled2;
			printing = false;
			if (input != null)
			{
				input.Focus();
				input.SelectAll();
			}
		}
	}

	private void SetStatus(string message, bool error = false)
	{
		status.ForeColor = (error ? Theme.Error : Theme.Muted);
		status.Text = message;
	}

	protected override void OnFormClosing(FormClosingEventArgs e)
	{
		if (printing && e.CloseReason == CloseReason.UserClosing)
		{
			e.Cancel = true;
		}
		base.OnFormClosing(e);
	}
}
