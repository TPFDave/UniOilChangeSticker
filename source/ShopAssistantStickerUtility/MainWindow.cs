using System;
using System.Drawing;
using System.IO;
using System.Net;
using System.Text;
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
		Width = 300,
		MaxLength = 20,
		AccessibleName = "Current mileage"
	};

	private readonly RadioButton[] packages = new RadioButton[3];

	private readonly Button print = Theme.Button("Print sticker", primary: true);

	private readonly TextBox ro = new TextBox
	{
		Width = 158,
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

	// Two columns of cards; their sizes come from the controls, so nothing scrolls.
	private readonly FlowLayoutPanel inputs = new FlowLayoutPanel
	{
		AutoSize = true,
		WrapContents = false,
		Margin = new Padding(0, 0, 16, 0)
	};

	private readonly Label partsHint = Theme.Label("", 9);

	private readonly Button printReview = Theme.Button("Print review sticker");

	private readonly NumericUpDown reviewCopies = new NumericUpDown
	{
		Minimum = 1m,
		Maximum = 100m,
		Value = 1m,
		Width = 62,
		AccessibleName = "Number of review stickers"
	};

	private readonly Label reviewHint = Theme.Label("", 9);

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

	private readonly TableLayoutPanel header = new TableLayoutPanel
	{
		ColumnCount = 2,
		Dock = DockStyle.Top,
		Height = 72,
		Padding = new Padding(26, 0, 26, 0),
		BackColor = Theme.Forest
	};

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
		base.ClientSize = new Size(1180, 640);
		base.AutoScaleDimensions = new SizeF(96f, 96f);
		base.AutoScaleMode = AutoScaleMode.Dpi;
		Font = new Font("Segoe UI", 10f);
		ForeColor = Theme.Ink;
		BackColor = Theme.Background;
		TableLayoutPanel tableLayoutPanel = header;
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
		printPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		printPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
		printPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
		FlowLayoutPanel flowLayoutPanel = Card("Oil change sticker");
		flowLayoutPanel.Margin = new Padding(0, 0, 14, 0);
		Label label = Theme.Label("Current mileage", 10, bold: true);
		label.Margin = new Padding(0, 0, 0, 4);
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
				Width = 300,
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
		print.Width = 300;
		print.Height = 40;
		print.Margin = new Padding(0, 8, 0, 8);
		print.Click += async delegate
		{
			await SubmitOil();
		};
		flowLayoutPanel.Controls.Add(print);
		FlowLayoutPanel side = Theme.Column();
		BuildQuickPrint(side);
		inputs.Controls.Add(flowLayoutPanel);
		inputs.Controls.Add(side);
		printPanel.Controls.Add(inputs, 0, 0);
		TableLayoutPanel tableLayoutPanel = new TableLayoutPanel();
		tableLayoutPanel.ColumnCount = 1;
		tableLayoutPanel.RowCount = 4;
		tableLayoutPanel.Dock = DockStyle.Fill;
		tableLayoutPanel.Padding = new Padding(17);
		Theme.Card(tableLayoutPanel);
		tableLayoutPanel.Margin = Padding.Empty;
		TableLayoutPanel tableLayoutPanel2 = tableLayoutPanel;
		tableLayoutPanel2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
		tableLayoutPanel2.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		tableLayoutPanel2.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
		tableLayoutPanel2.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		tableLayoutPanel2.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		// Long messages wrap inside the card instead of widening it.
		tableLayoutPanel2.Resize += delegate
		{
			int inner = Math.Max(50, tableLayoutPanel2.ClientSize.Width - tableLayoutPanel2.Padding.Horizontal);
			status.MaximumSize = new Size(inner, 0);
			destination.MaximumSize = new Size(inner, 0);
		};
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
		FlowLayoutPanel keyCard = Card("Key tag");
		editor.Controls.Add(keyCard);
		Label label = Theme.Label("RO number", 10, bold: true);
		label.Margin = new Padding(0, 0, 0, 4);
		keyCard.Controls.Add(label);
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
		printKey.Width = 134;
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
		flowLayoutPanel2.Margin = new Padding(0, 0, 0, 8);
		keyCard.Controls.Add(flowLayoutPanel2);
		FlowLayoutPanel partsCard = Card("Parts stickers");
		partsCard.Margin = new Padding(0, 12, 0, 0);
		editor.Controls.Add(partsCard);
		Control label2 = partsCard.Controls[0];
		partsHint.ForeColor = Theme.Muted;
		partsHint.Margin = new Padding(0, 0, 0, 7);
		partsCard.Controls.Add(partsHint);
		LabelPreset[] array = settings.Generic.Buttons(settings);
		for (int i = 0; i < array.Length; i++)
		{
			int index = i;
			Button button = Theme.Button(array[index].ButtonText);
			button.Width = 96;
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
		parts.Margin = new Padding(0, 0, 0, 8);
		partsCard.Controls.Add(parts);
		// The store list opens over the cards below instead of pushing them down.
		stores.Visible = false;
		stores.WrapContents = true;
		Theme.Card(stores);
		stores.Padding = new Padding(1);
		content.Controls.Add(stores);
		BuildReview(editor);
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

	private static FlowLayoutPanel Card(string title)
	{
		FlowLayoutPanel card = Theme.Column(330);
		card.Padding = new Padding(15, 12, 15, 6);
		Theme.Card(card);
		Label label = Theme.Label(title, 13, bold: true);
		label.Margin = new Padding(0, 0, 0, 8);
		card.Controls.Add(label);
		return card;
	}

	private void BuildReview(FlowLayoutPanel side)
	{
		FlowLayoutPanel editor = Card("Review sticker");
		editor.Margin = new Padding(0, 12, 0, 0);
		side.Controls.Add(editor);
		Control label = editor.Controls[0];
		reviewHint.ForeColor = Theme.Muted;
		reviewHint.Margin = new Padding(0, 0, 0, 7);
		editor.Controls.Add(reviewHint);
		FlowLayoutPanel row = new FlowLayoutPanel
		{
			AutoSize = true,
			WrapContents = false,
			Margin = Padding.Empty
		};
		printReview.Width = 170;
		printReview.Margin = new Padding(0, 0, 8, 0);
		Label times = Theme.Label("Copies", 9, bold: true);
		times.Margin = new Padding(0, 9, 6, 0);
		reviewCopies.Font = new Font(Theme.FontName, 12f);
		reviewCopies.Margin = new Padding(0, 2, 0, 0);
		row.Margin = new Padding(0, 0, 0, 8);
		row.Controls.AddRange(new Control[3] { printReview, times, reviewCopies });
		editor.Controls.Add(row);
		EventHandler show = delegate
		{
			ShowReview();
		};
		printReview.MouseEnter += show;
		printReview.Enter += show;
		reviewCopies.Enter += show;
		label.MouseEnter += delegate
		{
			LeaveParts();
		};
		printReview.Click += async delegate
		{
			ShowReview();
			if (string.IsNullOrWhiteSpace(settings.ReviewUrl))
			{
				SetStatus("Add your Google review link in Settings, under Sticker defaults > Review sticker.", error: true);
				return;
			}
			LabelJob job = ReviewJob();
			job.Copies = (int)reviewCopies.Value;
			await Submit(job, null);
		};
	}

	private LabelJob ReviewJob()
	{
		return new LabelJob(settings, null, review: true);
	}

	private void ShowReview()
	{
		if (!printing)
		{
			CloseStores();
			base.AcceptButton = printReview;
			Display(ReviewJob());
		}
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
		Control anchor = parts.Controls[index];
		stores.MaximumSize = new Size(0, Math.Max(anchor.Height, content.ClientSize.Height - 8));
		stores.ResumeLayout(performLayout: true);
		Size size = stores.GetPreferredSize(Size.Empty);
		Point below = content.PointToClient(parts.PointToScreen(new Point(0, parts.Height + 2)));
		if (below.Y + size.Height > content.ClientSize.Height)
		{
			below.Y = Math.Max(0, content.ClientSize.Height - size.Height - 4);
		}
		stores.Location = below;
		stores.Size = size;
		stores.Visible = settings.Stores.Length > 0;
		stores.BringToFront();
	}

	private void CloseStores()
	{
		if (openMenu >= 0)
		{
			parts.Controls[openMenu].BackColor = Color.White;
			openMenu = -1;
			stores.Visible = false;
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
			Size needs = settingsView.Needs(Scale96);
			FitWindow(new Size(needs.Width, needs.Height + header.Height));
			settingsView.BringToFront();
			settingsView.SetOdometer(Mileage.TryRead(odometer.Text, out var miles) ? new int?(miles) : null);
			SetTab(isPrint: false);
			base.AcceptButton = null;
			settingsView.SelectFirst();
		}
	}

	protected override void OnLoad(EventArgs e)
	{
		base.OnLoad(e);
		FitWindow(PrintNeeds());
	}

	private float Scale96
	{
		get
		{
			using Graphics graphics = CreateGraphics();
			return graphics.DpiX / 96f;
		}
	}

	// Room the print page needs: both columns of cards beside a usable preview.
	private Size PrintNeeds()
	{
		float scale = Scale96;
		Size cards = inputs.GetPreferredSize(Size.Empty);
		int width = printPanel.Padding.Horizontal + cards.Width + inputs.Margin.Horizontal + (int)(320f * scale);
		int height = header.Height + printPanel.Padding.Vertical + cards.Height;
		return new Size(width, height);
	}

	// Grows the window (up to the screen) so the page fits without scrolling,
	// and keeps it from being made smaller than that.
	private void FitWindow(Size client)
	{
		Size frame = Size - ClientSize;
		Rectangle screen = Screen.FromControl(this).WorkingArea;
		Size needed = new Size(Math.Min(client.Width + frame.Width, screen.Width), Math.Min(client.Height + frame.Height, screen.Height));
		Size minimum = new Size(Math.Max(MinimumSize.Width, needed.Width), Math.Max(MinimumSize.Height, needed.Height));
		MinimumSize = minimum;
		if (WindowState == FormWindowState.Normal && (Width < minimum.Width || Height < minimum.Height))
		{
			Rectangle bounds = new Rectangle(Location, new Size(Math.Max(Width, minimum.Width), Math.Max(Height, minimum.Height)));
			bounds.X = Math.Max(screen.Left, Math.Min(bounds.X, screen.Right - bounds.Width));
			bounds.Y = Math.Max(screen.Top, Math.Min(bounds.Y, screen.Bottom - bounds.Height));
			Bounds = bounds;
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
		reviewHint.Text = string.IsNullOrWhiteSpace(settings.ReviewUrl) ? "Add your Google review link in Settings first." : "A QR code that opens your Google review page.";
		displayed = null;
		UpdateDue();
	}

	private void Display(LabelJob job)
	{
		PrintProfile profile = job.Profile;
		bool flag = displayed != null && displayed.Profile == profile;
		displayed = job;
		previewTitle.Text = ((job.Oil != null && !job.IsReview) ? "Sticker preview" : job.Title);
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
		stores.Enabled = false;
		Button button = settingsTab;
		bool flag2 = (printTab.Enabled = false);
		bool enabled = (button.Enabled = flag2);
		panel.Enabled = enabled;
		SetStatus("Sending " + ((job.Copies > 1) ? (job.Copies + " " + job.Title + "s") : job.Title) + " to the printer...");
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
			stores.Enabled = true;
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

	// Handles a tpfsticker:// link from ShopAssistant. The window may already be open.
	internal void OpenLink(string text, bool bringToFront)
	{
		if (bringToFront)
		{
			if (base.WindowState == FormWindowState.Minimized)
			{
				base.WindowState = FormWindowState.Normal;
			}
			Show();
			Activate();
		}
		StickerLink link = StickerLink.Parse(text);
		if (link == null || link.Action == "open")
		{
			return;
		}
		if (printing)
		{
			SetStatus("Still printing. Click the link in ShopAssistant again in a moment.", error: true);
			return;
		}
		switch (link.Action)
		{
		case "oil":
			LinkOil(link);
			break;
		case "keytag":
			LinkKeyTag(link);
			break;
		case "review":
			ShowPrint();
			printReview.Focus();
			ShowReview();
			break;
		case "shop":
			LinkShop(link);
			break;
		default:
			ShowPrint();
			SetStatus("This link needs a newer Sticker Utility. Download it again from ShopAssistant's Tools page.", error: true);
			break;
		}
	}

	private void LinkOil(StickerLink link)
	{
		ShowPrint();
		string vehicle = link.Text("vehicle", 80);
		string number = link.Text("ro", 20);
		if (number != null)
		{
			ro.Text = number;
		}
		string miles = link.Text("miles", 20);
		odometer.Text = (miles != null && Mileage.TryRead(miles, out _)) ? miles : "";
		if (int.TryParse(link["package"], out int package) && package >= 1 && package <= packages.Length)
		{
			packages[package - 1].Checked = true;
		}
		odometer.Focus();
		odometer.SelectAll();
		UpdateDue();
		string who = (vehicle ?? "this vehicle") + ((number != null) ? (", RO " + number) : "");
		SetStatus(odometer.Text.Length > 0 ? ("Oil change sticker for " + who + ". Check the package and press Enter to print.") : ("Oil change sticker for " + who + ". Enter the mileage and press Enter to print."));
	}

	private void LinkKeyTag(StickerLink link)
	{
		ShowPrint();
		string number = link.Text("ro", 20);
		if (number == null)
		{
			ro.Focus();
			SetStatus("Enter the repair order number first.", error: true);
			return;
		}
		ro.Text = number;
		ro.Focus();
		ro.SelectAll();
		ShowKey();
		string vehicle = link.Text("vehicle", 80);
		SetStatus("Key tag for RO " + number + ((vehicle != null) ? (", " + vehicle) : "") + ". Press Enter to print.");
	}

	private async void LinkShop(StickerLink link)
	{
		string name = link.Text("name", 90);
		string address = link.Text("address", 160);
		string phone = link.Text("phone", 40);
		string logoUrl = link.Text("logo", 1000);
		string reviewError = null;
		string review = (link.Text("review", 1000) == null) ? null : SettingsView.CleanReviewUrl(link["review"], out reviewError);
		if (reviewError != null)
		{
			review = null;
		}
		if (logoUrl != null && !logoUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase) && !logoUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
		{
			logoUrl = null;
		}
		StringBuilder summary = new StringBuilder("Update the sticker printer with these shop details from ShopAssistant?\n\n");
		Action<string, string> line = delegate(string label, string value)
		{
			if (value != null)
			{
				summary.Append(label).Append(": ").Append(value.Replace("\n", ", ")).Append("\n");
			}
		};
		line("Shop name", name);
		line("Address", address);
		line("Phone", phone);
		line("Logo", (logoUrl == null) ? null : "downloaded from ShopAssistant's logo link");
		line("Google review link", review);
		if (name == null && address == null && phone == null && logoUrl == null && review == null)
		{
			ShowPrint();
			SetStatus("The link from ShopAssistant had no shop details. Add them under Shop settings in ShopAssistant.", error: true);
			return;
		}
		if (settingsView != null)
		{
			summary.Append("\nChanges in Settings that you haven't saved will be discarded.");
		}
		if (MessageBox.Show(this, summary.ToString(), Program.Title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
		{
			return;
		}
		AppSettings next = settings.Draft();
		if (name != null)
		{
			next.ShopName = name;
		}
		if (address != null)
		{
			next.Address = address;
		}
		if (phone != null)
		{
			next.Phone = phone;
		}
		if (review != null)
		{
			next.ReviewUrl = review;
		}
		string logoError = null;
		if (logoUrl != null)
		{
			SetStatus("Downloading the logo...");
			printing = true;
			try
			{
				next.Logo = await Task.Run(() => DownloadLogo(logoUrl));
			}
			catch (Exception ex)
			{
				logoError = "The logo could not be downloaded, so the old one was kept. " + ex.Message;
			}
			finally
			{
				printing = false;
			}
		}
		try
		{
			if (settingsView != null)
			{
				settingsView.Dispose();
				settingsView = null;
			}
			store.Save(next);
			settings = next;
			RefreshPrint();
			ShowPrint();
			SetStatus(logoError ?? "Shop details from ShopAssistant saved.", logoError != null);
		}
		catch (Exception ex2)
		{
			SetStatus("Could not save settings. " + ex2.Message, error: true);
		}
	}

	private static byte[] DownloadLogo(string url)
	{
		string file = Path.Combine(Path.GetTempPath(), "ShopAssistantLogo-" + Guid.NewGuid().ToString("N") + ".img");
		try
		{
			HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
			request.Timeout = 15000;
			request.ReadWriteTimeout = 15000;
			request.UserAgent = "ShopAssistantStickerUtility";
			using (WebResponse response = request.GetResponse())
			using (Stream input = response.GetResponseStream())
			using (FileStream output = File.Create(file))
			{
				byte[] buffer = new byte[65536];
				long total = 0L;
				int read;
				while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
				{
					total += read;
					if (total > 10485760)
					{
						throw new InvalidDataException("The logo image is larger than 10 MB.");
					}
					output.Write(buffer, 0, read);
				}
			}
			return Sticker.ConvertLogo(file);
		}
		finally
		{
			try
			{
				File.Delete(file);
			}
			catch (Exception)
			{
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
