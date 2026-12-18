using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace ShopAssistantStickerUtility;

internal sealed class SettingsView : UserControl
{
	private sealed class SettingsPanel : Panel
	{
		internal void RouteWheel(object sender, MouseEventArgs e)
		{
			if (e is HandledMouseEventArgs handledMouseEventArgs)
			{
				handledMouseEventArgs.Handled = true;
			}
			if (!(sender is ComboBox { DroppedDown: not false }))
			{
				Point point = PointToClient(((Control)sender).PointToScreen(e.Location));
				OnMouseWheel(new MouseEventArgs(e.Button, e.Clicks, point.X, point.Y, e.Delta));
			}
		}
	}

	private sealed class PaperChoice
	{
		internal readonly string Name;

		internal readonly int Width;

		internal readonly int Height;

		internal PaperChoice(string name, int width, int height)
		{
			Name = name;
			Width = width;
			Height = height;
		}

		internal bool Matches(PaperChoice choice)
		{
			if (Name == choice.Name)
			{
				if (!(Name == "(Custom size)"))
				{
					if (Width == choice.Width)
					{
						return Height == choice.Height;
					}
					return false;
				}
				return true;
			}
			return false;
		}

		public override string ToString()
		{
			if (string.IsNullOrEmpty(Name))
			{
				return "Use printer's default size";
			}
			if (Name == "(Custom size)")
			{
				return "Custom size";
			}
			return Name + "   •   " + SizeText(Width, Height);
		}
	}

	private readonly Action<AppSettings> save;

	private readonly TextBox shopName = Input(90);

	private readonly TextBox address = Multiline(160, 56);

	private readonly TextBox phone = Input(40);

	private readonly TextBox notes = Multiline(160, 58);

	private readonly CheckBox showNotes = new CheckBox
	{
		Text = "Include notes on the sticker",
		AutoSize = true
	};

	private readonly TextBox[] labels = new TextBox[3];

	private readonly TextBox[] intervals = new TextBox[3];

	private readonly ComboBox defaultPackage = List(308);

	private readonly ComboBox rounding = List(308);

	private readonly ComboBox printer = List(308);

	private readonly ComboBox paper = List(308);

	private readonly ComboBox orientation = List(308);

	private readonly CheckBox narrowLeft = new CheckBox
	{
		Text = "Use narrower left margin in landscape",
		AutoSize = true
	};

	private readonly NumericUpDown width = Dimension("Custom stock width in inches");

	private readonly NumericUpDown height = Dimension("Custom stock height in inches");

	private readonly FlowLayoutPanel customSize = new FlowLayoutPanel
	{
		AutoSize = true,
		WrapContents = false
	};

	private readonly Label message = Theme.Label("", 9);

	private readonly PictureBox logoPreview = new PictureBox
	{
		Size = new Size(64, 38),
		SizeMode = PictureBoxSizeMode.Zoom
	};

	private readonly Button clearLogo = Theme.Button("Remove");

	private byte[] logo;

	private bool loadingPrinters;

	private readonly LayoutEditor editor = new LayoutEditor
	{
		Dock = DockStyle.Fill
	};

	private readonly ComboBox field = List(170);

	private readonly Label previewInfo = Theme.Label("", 9);

	private readonly CheckBox lockLogo = new CheckBox
	{
		Text = "Lock logo aspect ratio",
		AutoSize = true
	};

	private readonly Button resetLayout = Theme.Button("Reset layout");

	private readonly AppSettings draft;

	private readonly ComboBox presets = List(202);

	private readonly CheckBox inherit = new CheckBox
	{
		AutoSize = true
	};

	private readonly StickerPreview quickPreview = new StickerPreview
	{
		Dock = DockStyle.Fill
	};

	private readonly SettingsPanel scroll = new SettingsPanel
	{
		Dock = DockStyle.Fill,
		AutoScroll = true,
		Margin = Padding.Empty
	};

	private readonly Label help = Theme.Label("Drag a field to move it. Drag a corner to resize it.", 9);

	private Control shopCard;

	private Control printerCard;

	private TableLayoutPanel saveBar;

	private readonly FlowLayoutPanel sectionBar = new FlowLayoutPanel
	{
		AutoSize = true,
		WrapContents = false
	};

	private string section = "Printer";

	private Control reviewCard;

	private LabelPreset reviewPreset;

	private readonly TextBox reviewUrl = Input(1000);

	private readonly TextBox reviewHeading = Input(60);

	private readonly TextBox reviewText = Multiline(120, 44);

	private readonly CheckBox reviewShowShop = new CheckBox
	{
		Text = "Show shop name and logo",
		AutoSize = true
	};

	private bool IsReview => active != null && active == reviewPreset;

	private Control packageCard;

	private Control tools;

	private LabelPreset active;

	private bool switching;

	private StickerPaper geometry = StickerPaper.Placeholder();

	private bool ready;

	private int? odometer;

	private string geometryInfo;

	internal SettingsView(AppSettings settings, Action<AppSettings> save)
	{
		this.save = save;
		draft = settings.Draft();
		TableLayoutPanel tableLayoutPanel = new TableLayoutPanel
		{
			ColumnCount = 2,
			RowCount = 2,
			Dock = DockStyle.Fill
		};
		// Sizes come from the controls (which Windows scales with the display),
		// and only one section shows at a time, so nothing needs scrolling.
		tableLayoutPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		tableLayoutPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
		tableLayoutPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
		tableLayoutPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
		FlowLayoutPanel flowLayoutPanel = Theme.Column();
		flowLayoutPanel.Padding = new Padding(17, 17, 8, 12);
		flowLayoutPanel.Controls.Add(BuildPresets());
		sectionBar.Margin = new Padding(0, 0, 0, 10);
		flowLayoutPanel.Controls.Add(sectionBar);
		flowLayoutPanel.Controls.Add(reviewCard = BuildReview());
		flowLayoutPanel.Controls.Add(printerCard = BuildPrinter());
		flowLayoutPanel.Controls.Add(shopCard = BuildShop());
		flowLayoutPanel.Controls.Add(packageCard = BuildPackages(settings));
		foreach (Control card in new Control[4] { reviewCard, printerCard, shopCard, packageCard })
		{
			card.Margin = Padding.Empty;
		}
		scroll.AutoScroll = false;
		scroll.AutoSize = true;
		scroll.AutoSizeMode = AutoSizeMode.GrowAndShrink;
		scroll.Dock = DockStyle.None;
		scroll.Controls.Add(flowLayoutPanel);
		tableLayoutPanel.Controls.Add(scroll, 0, 0);
		tableLayoutPanel.Controls.Add(BuildEditor(), 1, 0);
		Control[] array = new Control[9] { presets, printer, paper, orientation, defaultPackage, rounding, field, width, height };
		foreach (Control control in array)
		{
			control.MouseWheel += scroll.RouteWheel;
		}
		TableLayoutPanel tableLayoutPanel2 = saveBar = new TableLayoutPanel
		{
			ColumnCount = 2,
			Dock = DockStyle.Fill,
			AutoSize = true,
			BackColor = Color.White,
			Padding = new Padding(17, 10, 26, 10),
			Margin = Padding.Empty
		};
		tableLayoutPanel2.Paint += delegate(object sender, PaintEventArgs e)
		{
			using Pen pen = new Pen(Theme.Border);
			e.Graphics.DrawLine(pen, 0, 0, ((Control)sender).Width, 0);
		};
		tableLayoutPanel2.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
		tableLayoutPanel2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
		Button button = Theme.Button("Save settings", primary: true);
		button.AutoSize = true;
		button.MinimumSize = new Size(130, 36);
		button.Padding = new Padding(10, 0, 10, 0);
		button.Anchor = AnchorStyles.Left;
		button.Margin = new Padding(0, 0, 16, 0);
		button.Click += delegate
		{
			Save();
		};
		tableLayoutPanel2.Controls.Add(button, 0, 0);
		message.Anchor = AnchorStyles.Left;
		message.ForeColor = Theme.Error;
		tableLayoutPanel2.Controls.Add(message, 1, 0);
		tableLayoutPanel.Controls.Add(tableLayoutPanel2, 0, 1);
		tableLayoutPanel.SetColumnSpan(tableLayoutPanel2, 2);
		base.Controls.Add(tableLayoutPanel);
		reviewUrl.Text = settings.ReviewUrl ?? "";
		reviewHeading.Text = settings.ReviewHeading ?? "";
		reviewText.Text = settings.ReviewText ?? "";
		reviewShowShop.Checked = settings.ReviewShowShop;
		draft.ReviewPlacements = settings.ReviewPlacements;
		shopName.Text = settings.ShopName ?? "";
		address.Text = settings.Address ?? "";
		phone.Text = settings.Phone ?? "";
		notes.Text = settings.Notes ?? "";
		showNotes.Checked = settings.ShowNotes;
		notes.Enabled = showNotes.Checked;
		showNotes.CheckedChanged += delegate
		{
			notes.Enabled = showNotes.Checked;
		};
		logo = settings.Logo;
		UpdateLogo();
		printer.SelectedIndexChanged += delegate
		{
			if (!loadingPrinters)
			{
				PopulatePapers(null);
			}
		};
		paper.SelectedIndexChanged += delegate
		{
			UpdateCustomSize();
		};
		draft.Placements = settings.Placements;
		lockLogo.Checked = settings.LockLogoAspect;
		ready = true;
		reviewShowShop.CheckedChanged += delegate
		{
			RefreshContent();
		};
		foreach (TextBox item in new TextBox[7] { shopName, address, phone, notes, reviewUrl, reviewHeading, reviewText }.Concat(intervals))
		{
			item.TextChanged += delegate
			{
				RefreshContent();
			};
		}
		showNotes.CheckedChanged += delegate
		{
			RefreshContent();
		};
		lockLogo.CheckedChanged += delegate
		{
			RefreshContent();
		};
		defaultPackage.SelectedIndexChanged += delegate
		{
			RefreshContent();
		};
		rounding.SelectedIndexChanged += delegate
		{
			RefreshContent();
		};
		orientation.SelectedIndexChanged += delegate
		{
			RefreshGeometry();
		};
		narrowLeft.CheckedChanged += delegate
		{
			RefreshGeometry();
		};
		width.ValueChanged += delegate
		{
			RefreshGeometry();
		};
		height.ValueChanged += delegate
		{
			RefreshGeometry();
		};
		PopulatePresets(0);
	}

	internal void SetOdometer(int? mileage)
	{
		odometer = mileage;
		RefreshContent();
	}

	internal void SelectFirst()
	{
		presets.Focus();
	}

	internal void RefreshPrinters()
	{
		PopulatePrinters(printer.SelectedItem as string, paper.SelectedItem as PaperChoice);
	}

	internal static string SizeText(float width, float height)
	{
		return string.Format(CultureInfo.InvariantCulture, "{0:0.##} × {1:0.##} in", width / 100f, height / 100f);
	}

	private Control BuildPresets()
	{
		FlowLayoutPanel flowLayoutPanel = Card("Sticker defaults");
		flowLayoutPanel.Margin = new Padding(0, 0, 0, 10);
		FlowLayoutPanel flowLayoutPanel2 = new FlowLayoutPanel();
		flowLayoutPanel2.AutoSize = true;
		flowLayoutPanel2.WrapContents = false;
		flowLayoutPanel2.Margin = Padding.Empty;
		FlowLayoutPanel flowLayoutPanel3 = flowLayoutPanel2;
		presets.AccessibleName = "Sticker defaults";
		presets.Margin = new Padding(0, 5, 8, 0);
		presets.SelectedIndexChanged += delegate
		{
			if (!switching && presets.SelectedIndex >= 0)
			{
				active = presets.SelectedItem as LabelPreset;
				LoadProfile();
			}
		};
		inherit.CheckedChanged += delegate
		{
			if (!switching && active != null)
			{
				active.Write(inherit.Checked ? null : active.Fallback().Copy());
				LoadProfile();
			}
		};
		Button button = Theme.Button("Stores...");
		button.Width = 98;
		button.Margin = Padding.Empty;
		button.Click += delegate
		{
			using StoreEditor storeEditor = new StoreEditor(draft.Stores);
			if (storeEditor.ShowDialog(this) == DialogResult.OK)
			{
				draft.Stores = storeEditor.Result;
				PopulatePresets((presets.SelectedIndex < 6) ? presets.SelectedIndex : 3);
			}
		};
		flowLayoutPanel3.Controls.AddRange(new Control[2] { presets, button });
		flowLayoutPanel.Controls.Add(flowLayoutPanel3);
		return flowLayoutPanel;
	}

	private void PopulatePresets(int index)
	{
		switching = true;
		presets.Items.Clear();
		presets.Items.Add("Oil change");
		presets.Items.Add(new LabelPreset("Key tag", () => draft.KeyTag, delegate(PrintProfile value)
		{
			draft.KeyTag = value;
		}, () => draft));
		reviewPreset = new LabelPreset("Review sticker", () => draft.Review, delegate(PrintProfile value)
		{
			draft.Review = value;
		}, () => draft);
		presets.Items.Add(reviewPreset);
		presets.Items.AddRange(draft.Generic.Buttons(draft));
		PartsStore[] stores = draft.Stores;
		foreach (PartsStore partsStore in stores)
		{
			presets.Items.AddRange(partsStore.Buttons(draft));
		}
		switching = false;
		presets.SelectedIndex = index;
	}

	private void LoadProfile()
	{
		switching = true;
		bool flag = active == null;
		PrintProfile printProfile = (flag ? draft : active.Profile);
		inherit.Visible = !flag;
		inherit.Text = ((presets.SelectedIndex < 6) ? "Use oil change printer and label" : ("Use generic " + active.ButtonText + " printer and label"));
		inherit.Checked = !flag && active.Read() == null;
		Control[] array = new Control[6] { printer, paper, orientation, narrowLeft, width, height };
		foreach (Control control in array)
		{
			control.Enabled = !inherit.Checked;
		}
		bool designed = flag || IsReview;
		ShowSection(section);
		help.Visible = designed;
		tools.Visible = designed;
		editor.Visible = designed;
		quickPreview.Visible = !designed;
		if (editor.Review != IsReview)
		{
			editor.Review = IsReview;
			editor.SelectField(null);
			field.Items.Clear();
		}
		orientation.SelectedIndex = (int)printProfile.Orientation;
		narrowLeft.Checked = printProfile.PreferNarrowLeftMargin;
		width.Value = ((printProfile.PaperName == "(Custom size)") ? ClampToDimension(width, printProfile.PaperWidth) : 2m);
		height.Value = ((printProfile.PaperName == "(Custom size)") ? ClampToDimension(height, printProfile.PaperHeight) : 2m);
		PopulatePrinters(printProfile.PrinterName, new PaperChoice(printProfile.PaperName, printProfile.PaperWidth, printProfile.PaperHeight));
		switching = false;
		RefreshGeometry();
	}

	private void CaptureProfile()
	{
		if (active == null)
		{
			ReadPaper(draft);
		}
		else if (!inherit.Checked)
		{
			PrintProfile printProfile = new PrintProfile();
			ReadPaper(printProfile);
			active.Write(printProfile);
		}
	}

	private FlowLayoutPanel BuildShop()
	{
		FlowLayoutPanel flowLayoutPanel = Card("Shop details");
		flowLayoutPanel.Margin = new Padding(0, 0, 0, 14);
		AddField(flowLayoutPanel, "Shop name", shopName);
		AddField(flowLayoutPanel, "Shop address", address);
		AddField(flowLayoutPanel, "Phone number", phone);
		flowLayoutPanel.Controls.Add(showNotes);
		notes.AccessibleName = "Notes, such as shop hours";
		notes.Margin = new Padding(0, 3, 0, 13);
		flowLayoutPanel.Controls.Add(notes);
		Label label = Theme.Label("Logo", 10, bold: true);
		label.Margin = new Padding(0, 0, 0, 4);
		flowLayoutPanel.Controls.Add(label);
		FlowLayoutPanel flowLayoutPanel2 = new FlowLayoutPanel();
		flowLayoutPanel2.AutoSize = true;
		flowLayoutPanel2.WrapContents = false;
		flowLayoutPanel2.Margin = Padding.Empty;
		FlowLayoutPanel flowLayoutPanel3 = flowLayoutPanel2;
		Button button = Theme.Button("Choose image");
		button.Width = 116;
		button.Click += delegate
		{
			PickLogo();
		};
		clearLogo.Width = 78;
		clearLogo.Click += delegate
		{
			logo = null;
			UpdateLogo();
			message.Text = "";
		};
		flowLayoutPanel3.Controls.AddRange(new Control[3] { logoPreview, button, clearLogo });
		flowLayoutPanel.Controls.Add(flowLayoutPanel3);
		flowLayoutPanel.Controls.Add(lockLogo);
		return flowLayoutPanel;
	}

	// The sections that apply to the chosen sticker, as tabs; one card shows at a time.
	private string[] Sections()
	{
		if (active == null)
		{
			return new string[3] { "Printer", "Shop details", "Packages" };
		}
		if (IsReview)
		{
			return new string[2] { "Review sticker", "Printer" };
		}
		return new string[1] { "Printer" };
	}

	// Room the page needs with its tallest section showing, beside a usable preview.
	internal Size Needs(float scale)
	{
		string current = section;
		Size most = Size.Empty;
		Control[] cards = new Control[4] { reviewCard, printerCard, shopCard, packageCard };
		bool barShown = sectionBar.Visible;
		if (sectionBar.Controls.Count == 0)
		{
			sectionBar.Controls.Add(Theme.Button("Printer"));
		}
		sectionBar.Visible = true;
		foreach (Control card in cards)
		{
			foreach (Control other in cards)
			{
				other.Visible = other == card;
			}
			Size size = scroll.GetPreferredSize(Size.Empty);
			most = new Size(Math.Max(most.Width, size.Width), Math.Max(most.Height, size.Height));
		}
		sectionBar.Visible = barShown;
		ShowSection(current);
		int bar = saveBar.GetPreferredSize(Size.Empty).Height;
		return new Size(most.Width + (int)(340f * scale), most.Height + bar);
	}

	private void ShowSection(string name)
	{
		string[] names = Sections();
		if (Array.IndexOf(names, name) < 0)
		{
			name = names[0];
		}
		section = name;
		sectionBar.SuspendLayout();
		while (sectionBar.Controls.Count > 0)
		{
			sectionBar.Controls[0].Dispose();
		}
		if (names.Length > 1)
		{
			foreach (string item in names)
			{
				string target = item;
				Button tab = Theme.Button(item, item == name);
				tab.AutoSize = true;
				tab.Height = 32;
				tab.Padding = new Padding(6, 0, 6, 0);
				tab.Margin = new Padding(0, 0, 6, 0);
				tab.Click += delegate
				{
					ShowSection(target);
				};
				sectionBar.Controls.Add(tab);
			}
		}
		sectionBar.Visible = names.Length > 1;
		sectionBar.ResumeLayout(performLayout: true);
		reviewCard.Visible = name == "Review sticker";
		printerCard.Visible = name == "Printer";
		shopCard.Visible = name == "Shop details";
		packageCard.Visible = name == "Packages";
	}

	private FlowLayoutPanel BuildReview()
	{
		FlowLayoutPanel flowLayoutPanel = Card("Review sticker");
		flowLayoutPanel.Margin = new Padding(0, 0, 0, 14);
		Label label = Theme.Label("Customers scan the QR code to open your Google review page.", 9);
		label.ForeColor = Theme.Muted;
		label.MaximumSize = new Size(308, 0);
		label.Margin = new Padding(0, 0, 0, 10);
		flowLayoutPanel.Controls.Add(label);
		AddField(flowLayoutPanel, "Google review link", reviewUrl);
		reviewUrl.Margin = new Padding(0, 0, 0, 3);
		Label label2 = Theme.Label("To find it, search Google for your shop, choose Ask for reviews (or Get more reviews) in your Business Profile and copy the link.", 8);
		label2.ForeColor = Theme.Muted;
		label2.MaximumSize = new Size(308, 0);
		label2.Margin = new Padding(0, 0, 0, 10);
		flowLayoutPanel.Controls.Add(label2);
		AddField(flowLayoutPanel, "Heading", reviewHeading);
		AddField(flowLayoutPanel, "Text under the code", reviewText);
		reviewShowShop.Margin = new Padding(0, 0, 0, 6);
		flowLayoutPanel.Controls.Add(reviewShowShop);
		return flowLayoutPanel;
	}

	// Adds https:// when it is left off and checks the link fits in a QR code.
	internal static string CleanReviewUrl(string value, out string error)
	{
		error = null;
		string text = (value ?? "").Trim();
		if (text.Length == 0)
		{
			return "";
		}
		if (!text.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !text.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
		{
			text = "https://" + text;
		}
		if (!Uri.TryCreate(text, UriKind.Absolute, out Uri uri) || uri.Host.IndexOf('.') < 0 || text.IndexOf(' ') >= 0)
		{
			error = "Check the Google review link. It should look like https://g.page/r/.../review.";
			return text;
		}
		try
		{
			QrCode.Encode(text);
		}
		catch (InvalidOperationException ex)
		{
			error = ex.Message;
		}
		return text;
	}

	private Control BuildEditor()
	{
		TableLayoutPanel tableLayoutPanel = new TableLayoutPanel();
		tableLayoutPanel.Dock = DockStyle.Fill;
		tableLayoutPanel.ColumnCount = 1;
		tableLayoutPanel.RowCount = 5;
		tableLayoutPanel.Padding = new Padding(14);
		tableLayoutPanel.Margin = new Padding(4, 17, 17, 14);
		Theme.Card(tableLayoutPanel);
		TableLayoutPanel tableLayoutPanel2 = tableLayoutPanel;
		for (int i = 0; i < 5; i++)
		{
			tableLayoutPanel2.RowStyles.Add((i == 1) ? new RowStyle(SizeType.Percent, 100f) : new RowStyle(SizeType.AutoSize));
		}
		tableLayoutPanel2.Controls.Add(Theme.Label("Sticker preview", 14, bold: true), 0, 0);
		Panel panel = new Panel();
		panel.Dock = DockStyle.Fill;
		panel.Margin = Padding.Empty;
		Panel panel2 = panel;
		panel2.Controls.Add(editor);
		panel2.Controls.Add(quickPreview);
		tableLayoutPanel2.Controls.Add(panel2, 0, 1);
		previewInfo.ForeColor = Theme.Muted;
		previewInfo.Dock = DockStyle.Fill;
		tableLayoutPanel2.Controls.Add(previewInfo, 0, 2);
		help.Dock = DockStyle.Fill;
		help.Margin = new Padding(0, 7, 0, 6);
		tableLayoutPanel2.Controls.Add(help, 0, 3);
		tools = new FlowLayoutPanel
		{
			AutoSize = true,
			Dock = DockStyle.Fill,
			Margin = Padding.Empty
		};
		field.AccessibleName = "Selected sticker field";
		field.DisplayMember = "DisplayName";
		field.SelectedIndexChanged += delegate
		{
			StickerItem stickerItem = field.SelectedItem as StickerItem;
			editor.SelectField(stickerItem?.Field);
		};
		editor.SelectionChanged += delegate
		{
			field.SelectedItem = field.Items.Cast<StickerItem>().FirstOrDefault((StickerItem item) => item.Field == editor.SelectedField);
		};
		editor.LayoutEdited += delegate
		{
			resetLayout.Enabled = true;
		};
		resetLayout.Width = 108;
		resetLayout.Height = 29;
		resetLayout.Click += delegate
		{
			if (IsReview)
			{
				draft.ReviewPlacements = null;
			}
			else
			{
				draft.Placements = null;
			}
			editor.SelectField(null);
			RefreshContent();
		};
		tools.Controls.AddRange(new Control[2] { field, resetLayout });
		tableLayoutPanel2.Controls.Add(tools, 0, 4);
		return tableLayoutPanel2;
	}

	private void ReadPaper(PrintProfile value)
	{
		PaperChoice paperChoice = paper.SelectedItem as PaperChoice;
		bool flag = paperChoice != null && paperChoice.Name == "(Custom size)";
		value.PrinterName = ((printer.SelectedIndex <= 0) ? null : ((string)printer.SelectedItem));
		value.PaperName = paperChoice?.Name;
		value.PaperWidth = (flag ? ((int)(width.Value * 100m)) : (paperChoice?.Width ?? 0));
		value.PaperHeight = (flag ? ((int)(height.Value * 100m)) : (paperChoice?.Height ?? 0));
		value.Orientation = (LabelOrientation)orientation.SelectedIndex;
		value.PreferNarrowLeftMargin = narrowLeft.Checked;
	}

	private void RefreshGeometry()
	{
		if (!ready || switching || loadingPrinters || paper.SelectedIndex < 0)
		{
			return;
		}
		CaptureProfile();
		PrintProfile printProfile = ((active == null) ? draft : active.Profile);
		geometry = StickerPaper.ForStock(printProfile);
		geometryInfo = null;
		if (!string.IsNullOrEmpty(printProfile.PrinterName))
		{
			try
			{
				geometry = StickerPrinter.Preview(printProfile);
			}
			catch (Exception ex)
			{
				geometryInfo = ex.Message;
			}
		}
		RefreshContent();
	}

	private void RefreshContent()
	{
		if (!ready || switching)
		{
			return;
		}
		if (active != null && !IsReview)
		{
			bool flag = active.ButtonText == null;
			quickPreview.SetJob(new LabelJob(active.Profile, flag ? "12345" : active.Name, flag), geometry, geometryInfo == null);
			previewInfo.Text = geometryInfo ?? (SizeText(geometry.Size.Width, geometry.Size.Height) + (flag ? "   |   Sample RO 12345" : ("   |   " + active.Name)));
			return;
		}
		draft.ShopName = shopName.Text.Trim();
		draft.Address = address.Text.Trim();
		draft.Phone = phone.Text.Trim();
		draft.Notes = notes.Text.Trim();
		draft.ShowNotes = showNotes.Checked;
		draft.Logo = logo;
		draft.LockLogoAspect = lockLogo.Checked;
		draft.ReviewUrl = reviewUrl.Text.Trim();
		draft.ReviewHeading = reviewHeading.Text.Trim();
		draft.ReviewText = reviewText.Text.Trim();
		draft.ReviewShowShop = reviewShowShop.Checked;
		draft.Rounding = ((rounding.SelectedIndex == 2) ? 500 : ((rounding.SelectedIndex == 1) ? 100 : 0));
		int selectedIndex = defaultPackage.SelectedIndex;
		editor.Due = ((selectedIndex >= 0 && Mileage.TryRead(intervals[selectedIndex].Text, out var miles) && miles > 0) ? new long?(Mileage.Next(odometer ?? 100000, miles, draft.Rounding)) : null);
		editor.SetSticker(draft, geometry, geometryInfo == null);
		PrintProfile shown = IsReview ? active.Profile : draft;
		string sample = IsReview ? ((draft.ReviewUrl.Length == 0) ? "   |   Add your review link to finish the QR code" : "   |   QR code opens your review link") : (odometer.HasValue ? ("   |   Odometer " + odometer.Value.ToString("N0", Mileage.Format)) : "   |   Sample odometer 100,000 mi");
		previewInfo.Text = geometryInfo ?? (SizeText(geometry.Size.Width, geometry.Size.Height) + sample);
		if (geometry.TurnForReading(shown) && geometryInfo == null)
		{
			previewInfo.Text += string.Format(CultureInfo.CurrentCulture, "\nPrint rotated 180°   |   Left margin {0:0.0} mm", geometry.ReadingArea(shown).Left * 0.254f);
		}
		List<StickerItem> items = editor.Items;
		if (!items.Select((StickerItem i) => i.Field).SequenceEqual(from StickerItem i in field.Items
			select i.Field))
		{
			StickerField? selected = editor.SelectedField;
			field.Items.Clear();
			field.Items.AddRange(items.ToArray());
			field.SelectedItem = items.FirstOrDefault((StickerItem item) => item.Field == selected);
			if (field.SelectedIndex < 0)
			{
				editor.SelectField(null);
			}
		}
		FieldPlacement[] placements = StickerLayout.Placements(draft, IsReview);
		resetLayout.Enabled = placements != null && placements.Length > 0;
	}

	private FlowLayoutPanel BuildPrinter()
	{
		FlowLayoutPanel flowLayoutPanel = Card("Printer and label");
		flowLayoutPanel.Margin = new Padding(0, 0, 0, 14);
		inherit.Margin = new Padding(0, 0, 0, 10);
		flowLayoutPanel.Controls.Add(inherit);
		AddField(flowLayoutPanel, "Default printer", printer);
		AddField(flowLayoutPanel, "Default sticker size", paper);
		customSize.Margin = Padding.Empty;
		FlowLayoutPanel flowLayoutPanel2 = Theme.Column();
		AddField(flowLayoutPanel2, "Width (in)", width);
		FlowLayoutPanel flowLayoutPanel3 = Theme.Column();
		AddField(flowLayoutPanel3, "Height (in)", height);
		customSize.Controls.Add(flowLayoutPanel2);
		customSize.Controls.Add(flowLayoutPanel3);
		flowLayoutPanel.Controls.Add(customSize);
		orientation.Items.AddRange(new object[3] { "Use printer orientation", "Portrait", "Landscape" });
		AddField(flowLayoutPanel, "Orientation", orientation);
		narrowLeft.Margin = new Padding(0, 0, 0, 8);
		flowLayoutPanel.Controls.Add(narrowLeft);
		return flowLayoutPanel;
	}

	private FlowLayoutPanel BuildPackages(AppSettings settings)
	{
		FlowLayoutPanel flowLayoutPanel = Card("Oil change packages");
		FlowLayoutPanel flowLayoutPanel2 = new FlowLayoutPanel();
		flowLayoutPanel2.AutoSize = true;
		flowLayoutPanel2.WrapContents = false;
		flowLayoutPanel2.Margin = Padding.Empty;
		FlowLayoutPanel flowLayoutPanel3 = flowLayoutPanel2;
		Label label = Theme.Label("Package label", 9, bold: true);
		label.AutoSize = false;
		label.Width = 199;
		flowLayoutPanel3.Controls.Add(label);
		flowLayoutPanel3.Controls.Add(Theme.Label("Interval (mi)", 9, bold: true));
		flowLayoutPanel.Controls.Add(flowLayoutPanel3);
		for (int i = 0; i < labels.Length; i++)
		{
			FlowLayoutPanel flowLayoutPanel4 = new FlowLayoutPanel();
			flowLayoutPanel4.AutoSize = true;
			flowLayoutPanel4.WrapContents = false;
			flowLayoutPanel4.Margin = new Padding(0, 0, 0, 6);
			FlowLayoutPanel flowLayoutPanel5 = flowLayoutPanel4;
			labels[i] = Input(44, 190);
			labels[i].AccessibleName = "Package " + (i + 1) + " label";
			labels[i].Text = settings.Packages[i].Label;
			labels[i].Margin = new Padding(0, 0, 9, 0);
			intervals[i] = Input(14, 109);
			intervals[i].AccessibleName = "Package " + (i + 1) + " mileage interval";
			intervals[i].Text = settings.Packages[i].Miles.ToString("N0", Mileage.Format);
			intervals[i].Margin = Padding.Empty;
			flowLayoutPanel5.Controls.AddRange(new Control[2]
			{
				labels[i],
				intervals[i]
			});
			flowLayoutPanel.Controls.Add(flowLayoutPanel5);
			labels[i].TextChanged += delegate
			{
				UpdatePackageDefaults();
			};
		}
		UpdatePackageDefaults();
		defaultPackage.SelectedIndex = settings.DefaultPackage;
		AddField(flowLayoutPanel, "Package selected at startup", defaultPackage);
		rounding.Items.AddRange(new object[3] { "Off", "Nearest 100 miles", "Nearest 500 miles" });
		rounding.SelectedIndex = ((settings.Rounding == 500) ? 2 : ((settings.Rounding == 100) ? 1 : 0));
		AddField(flowLayoutPanel, "Round next oil change mileage", rounding);
		return flowLayoutPanel;
	}

	private void UpdatePackageDefaults()
	{
		int selectedIndex = Math.Max(0, defaultPackage.SelectedIndex);
		defaultPackage.Items.Clear();
		for (int i = 0; i < labels.Length; i++)
		{
			defaultPackage.Items.Add(i + 1 + ". " + ((labels[i] == null) ? "" : labels[i].Text.Trim()));
		}
		defaultPackage.SelectedIndex = selectedIndex;
	}

	private void PopulatePrinters(string selection, PaperChoice selectedPaper)
	{
		string text = null;
		loadingPrinters = true;
		printer.Items.Clear();
		printer.Items.Add("Choose a printer");
		printer.Items.Add("(Windows default)");
		try
		{
			foreach (string installedPrinter in PrinterSettings.InstalledPrinters)
			{
				printer.Items.Add(installedPrinter);
			}
		}
		catch (Exception ex)
		{
			text = "Windows could not list printers. " + ex.Message;
		}
		if (!string.IsNullOrEmpty(selection) && !printer.Items.Contains(selection))
		{
			printer.Items.Add(selection);
		}
		printer.SelectedItem = selection;
		if (printer.SelectedIndex < 0)
		{
			printer.SelectedIndex = 0;
		}
		loadingPrinters = false;
		PopulatePapers(selectedPaper);
		if (text != null && message.Text.Length == 0)
		{
			message.Text = text;
		}
	}

	private void PopulatePapers(PaperChoice selection)
	{
		message.Text = "";
		paper.Items.Clear();
		paper.Items.Add(new PaperChoice(null, 0, 0));
		bool flag = false;
		if (printer.SelectedIndex > 0)
		{
			try
			{
				PrinterSettings printerSettings = StickerPrinter.ResolvePrinter(printer.SelectedItem as string);
				foreach (PaperSize paperSize in printerSettings.PaperSizes)
				{
					if (paperSize.Width > 0 && paperSize.Height > 0)
					{
						paper.Items.Add(new PaperChoice(paperSize.PaperName, paperSize.Width, paperSize.Height));
					}
				}
				flag = true;
			}
			catch (Exception ex)
			{
				message.Text = ex.Message;
			}
		}
		paper.Items.Add(new PaperChoice("(Custom size)", 0, 0));
		PaperChoice paperChoice = ((selection == null) ? null : paper.Items.Cast<PaperChoice>().FirstOrDefault(selection.Matches));
		if (paperChoice == null && selection != null && !string.IsNullOrEmpty(selection.Name))
		{
			paper.Items.Add(selection);
			paperChoice = selection;
			if (flag)
			{
				message.Text = "The saved label size is unavailable. Choose another size.";
			}
		}
		if (paperChoice == null)
		{
			paper.SelectedIndex = 0;
		}
		else
		{
			paper.SelectedItem = paperChoice;
		}
	}

	private void UpdateCustomSize()
	{
		PaperChoice paperChoice = paper.SelectedItem as PaperChoice;
		customSize.Visible = paperChoice != null && paperChoice.Name == "(Custom size)";
		RefreshGeometry();
	}

	private void PickLogo()
	{
		OpenFileDialog openFileDialog = new OpenFileDialog();
		openFileDialog.Title = "Choose a shop logo";
		openFileDialog.Filter = "Images (*.png;*.jpg;*.jpeg;*.bmp;*.gif)|*.png;*.jpg;*.jpeg;*.bmp;*.gif";
		using OpenFileDialog openFileDialog2 = openFileDialog;
		if (openFileDialog2.ShowDialog(this) != DialogResult.OK)
		{
			return;
		}
		try
		{
			logo = Sticker.ConvertLogo(openFileDialog2.FileName);
			UpdateLogo();
			message.Text = "";
		}
		catch (Exception ex)
		{
			message.Text = "Could not open the logo. " + ex.Message;
		}
	}

	private void UpdateLogo()
	{
		Image image = logoPreview.Image;
		logoPreview.Image = Sticker.ReadLogo(logo);
		image?.Dispose();
		clearLogo.Enabled = logoPreview.Image != null;
		lockLogo.Enabled = clearLogo.Enabled;
		RefreshContent();
	}

	private void Save()
	{
		ServicePackage[] array = new ServicePackage[3];
		for (int i = 0; i < array.Length; i++)
		{
			string text = labels[i].Text.Trim();
			if (text.Length == 0)
			{
				message.Text = "Enter a label for package " + (i + 1) + ".";
				presets.SelectedIndex = 0;
				ShowSection("Packages");
				labels[i].Focus();
				return;
			}
			if (!Mileage.TryRead(intervals[i].Text, out var miles) || miles < 1)
			{
				message.Text = "Enter a positive whole number of miles for package " + (i + 1) + ".";
				presets.SelectedIndex = 0;
				ShowSection("Packages");
				intervals[i].Focus();
				return;
			}
			array[i] = new ServicePackage
			{
				Label = text,
				Miles = miles
			};
		}
		string reviewError;
		string cleanReview = CleanReviewUrl(reviewUrl.Text, out reviewError);
		if (reviewError != null)
		{
			message.Text = reviewError;
			presets.SelectedItem = reviewPreset;
			ShowSection("Review sticker");
			reviewUrl.Focus();
			return;
		}
		reviewUrl.Text = cleanReview;
		try
		{
			RefreshContent();
			CaptureProfile();
			draft.Packages = array;
			draft.DefaultPackage = defaultPackage.SelectedIndex;
			save(draft);
		}
		catch (Exception ex)
		{
			message.Text = "Could not save settings. " + ex.Message;
		}
	}

	private static FlowLayoutPanel Card(string title)
	{
		FlowLayoutPanel flowLayoutPanel = Theme.Column(340);
		flowLayoutPanel.Padding = new Padding(15, 12, 15, 7);
		Theme.Card(flowLayoutPanel);
		Label label = Theme.Label(title, 13, bold: true);
		label.Margin = new Padding(0, 0, 0, 9);
		flowLayoutPanel.Controls.Add(label);
		return flowLayoutPanel;
	}

	private static void AddField(FlowLayoutPanel parent, string name, Control input)
	{
		Label label = Theme.Label(name, 9, bold: true);
		label.Margin = new Padding(0, 0, 0, 3);
		input.AccessibleName = name;
		input.Margin = new Padding(0, 0, 0, 10);
		parent.Controls.Add(label);
		parent.Controls.Add(input);
	}

	private static TextBox Input(int length, int width = 308)
	{
		TextBox textBox = new TextBox();
		textBox.Width = width;
		textBox.MaxLength = length;
		return textBox;
	}

	private static TextBox Multiline(int length, int height)
	{
		TextBox textBox = new TextBox();
		textBox.Width = 308;
		textBox.Height = height;
		textBox.MaxLength = length;
		textBox.Multiline = true;
		textBox.ScrollBars = ScrollBars.Vertical;
		return textBox;
	}

	private static ComboBox List(int width)
	{
		ComboBox comboBox = new ComboBox();
		comboBox.Width = width;
		comboBox.DropDownWidth = 363;
		comboBox.DropDownStyle = ComboBoxStyle.DropDownList;
		comboBox.MaxDropDownItems = 12;
		return comboBox;
	}

	private static NumericUpDown Dimension(string name)
	{
		NumericUpDown numericUpDown = new NumericUpDown();
		numericUpDown.Width = 99;
		numericUpDown.Minimum = 0.25m;
		numericUpDown.Maximum = 12m;
		numericUpDown.Value = 2m;
		numericUpDown.Increment = 0.05m;
		numericUpDown.DecimalPlaces = 2;
		numericUpDown.AccessibleName = name;
		return numericUpDown;
	}

	private static decimal ClampToDimension(NumericUpDown input, int hundredths)
	{
		return Math.Max(input.Minimum, Math.Min(input.Maximum, (decimal)hundredths / 100m));
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing && logoPreview.Image != null)
		{
			logoPreview.Image.Dispose();
		}
		base.Dispose(disposing);
	}
}
