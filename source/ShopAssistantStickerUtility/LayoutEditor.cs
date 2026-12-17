using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ShopAssistantStickerUtility;

internal sealed class LayoutEditor : StickerPreview
{
	private const int GripRadius = 5;

	private const float EdgeAllowance = 12.5f;

	private Point dragStart;

	private RectangleF startBox;

	private float startFontRatio;

	private int dragCorner = -1;

	private bool dragging;

	private bool dragChanged;

	private readonly Bitmap measuringSurface = new Bitmap(1, 1);

	private List<StickerItem> cachedItems;

	internal StickerField? SelectedField { get; private set; }

	protected override float PreviewAllowance => 12.5f;

	internal List<StickerItem> Items
	{
		get
		{
			if (cachedItems != null)
			{
				return cachedItems;
			}
			if (settings == null)
			{
				return new List<StickerItem>();
			}
			List<StickerItem> list = StickerLayout.Items(paper.ReadingArea(Profile), settings, logo, Due, Review);
			FieldPlacement[] placements = StickerLayout.Placements(settings, Review);
			using (Graphics graphics = Graphics.FromImage(measuringSurface))
			{
				graphics.PageUnit = GraphicsUnit.Pixel;
				foreach (StickerItem item in list)
				{
					if (item.Field != StickerField.Logo && item.Field != StickerField.QrCode && (placements == null || !placements.Any((FieldPlacement p) => p != null && p.Field == item.Field)))
					{
						RectangleF bounds = item.Bounds;
						float num = Math.Min(bounds.Width, Sticker.TextWidth(graphics, item) * 1.06f + 2f);
						item.Bounds = new RectangleF(bounds.X + (bounds.Width - num) / 2f, bounds.Y, num, bounds.Height);
					}
				}
			}
			cachedItems = list;
			return cachedItems;
		}
	}

	internal event EventHandler SelectionChanged;

	internal event EventHandler LayoutEdited;

	internal override void SetSticker(AppSettings value, StickerPaper geometry, bool paperReady)
	{
		cachedItems = null;
		base.SetSticker(value, geometry, paperReady);
	}

	internal void SelectField(StickerField? field)
	{
		if (SelectedField != field)
		{
			SelectedField = field;
			if (this.SelectionChanged != null)
			{
				this.SelectionChanged(this, EventArgs.Empty);
			}
			Invalidate();
		}
	}

	private RectangleF ToScreen(RectangleF box)
	{
		RectangleF labelBounds = base.LabelBounds;
		float num = labelBounds.Width / paper.Size.Width;
		return new RectangleF(labelBounds.X + box.X * num, labelBounds.Y + box.Y * num, box.Width * num, box.Height * num);
	}

	private static PointF Corner(RectangleF box, int index)
	{
		return new PointF((index % 2 == 0) ? box.Left : box.Right, (index < 2) ? box.Top : box.Bottom);
	}

	private static RectangleF Grip(RectangleF box, int index)
	{
		PointF pointF = Corner(box, index);
		return new RectangleF(pointF.X - 5f, pointF.Y - 5f, 10f, 10f);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		if (settings == null || base.LabelBounds.IsEmpty)
		{
			return;
		}
		RectangleF rect = ToScreen(paper.ReadingArea(Profile));
		using (Region region = new Region(base.LabelBounds))
		{
			using SolidBrush brush = new SolidBrush(Color.FromArgb(34, 90, 95, 91));
			region.Exclude(rect);
			e.Graphics.FillRegion(brush, region);
		}
		StickerItem stickerItem = Items.FirstOrDefault((StickerItem i) => i.Field == SelectedField);
		if (stickerItem == null || base.LabelBounds.IsEmpty)
		{
			return;
		}
		RectangleF box = ToScreen(stickerItem.Bounds);
		using Pen pen = new Pen(Theme.Accent, 1.5f);
		e.Graphics.DrawRectangle(pen, box.X, box.Y, box.Width, box.Height);
		for (int j = 0; j < 4; j++)
		{
			RectangleF rect2 = Grip(box, j);
			e.Graphics.FillRectangle(Brushes.White, rect2);
			e.Graphics.DrawRectangle(pen, rect2.X, rect2.Y, rect2.Width, rect2.Height);
		}
	}

	private StickerItem Hit(Point point, out int corner)
	{
		corner = -1;
		if (base.LabelBounds.IsEmpty)
		{
			return null;
		}
		List<StickerItem> items = Items;
		StickerItem stickerItem = items.FirstOrDefault((StickerItem i) => i.Field == SelectedField);
		if (stickerItem != null)
		{
			RectangleF box = ToScreen(stickerItem.Bounds);
			for (int j = 0; j < 4; j++)
			{
				if (Grip(box, j).Contains(point))
				{
					corner = j;
					return stickerItem;
				}
			}
			if (box.Contains(point))
			{
				return stickerItem;
			}
		}
		return items.LastOrDefault((StickerItem i) => ToScreen(i.Bounds).Contains(point));
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if (e.Button == MouseButtons.Left)
		{
			StickerItem stickerItem = Hit(e.Location, out dragCorner);
			SelectField(stickerItem?.Field);
			if (stickerItem != null)
			{
				dragStart = e.Location;
				startBox = stickerItem.Bounds;
				startFontRatio = stickerItem.FontSize / stickerItem.Bounds.Height;
				dragging = true;
				base.Capture = true;
			}
		}
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		if (!dragging)
		{
			int corner;
			StickerItem stickerItem = Hit(e.Location, out corner);
			Cursor = ((stickerItem == null) ? Cursors.Default : ((corner < 0) ? Cursors.SizeAll : ((corner == 0 || corner == 3) ? Cursors.SizeNWSE : Cursors.SizeNESW)));
		}
		else
		{
			if (!SelectedField.HasValue || base.LabelBounds.IsEmpty)
			{
				return;
			}
			float num = base.LabelBounds.Width / paper.Size.Width;
			float num2 = (float)(e.X - dragStart.X) / num;
			float num3 = (float)(e.Y - dragStart.Y) / num;
			if (num2 != 0f || num3 != 0f || dragChanged)
			{
				dragChanged = true;
				RectangleF rectangleF = paper.ReadingArea(Profile);
				RectangleF a = RectangleF.Inflate(new RectangleF(PointF.Empty, paper.Size), 12.5f, 12.5f);
				RectangleF rectangleF2 = startBox;
				if (dragCorner < 0)
				{
					rectangleF2.X = MoveAxis(rectangleF2.X, num2, a.Left, a.Right - rectangleF2.Width);
					rectangleF2.Y = MoveAxis(rectangleF2.Y, num3, a.Top, a.Bottom - rectangleF2.Height);
				}
				else
				{
					RectangleF initial = startBox;
					RectangleF area = RectangleF.Union(a, startBox);
					int corner2 = dragCorner;
					float minimum = 12f / num;
					StickerField? selectedField = SelectedField;
					rectangleF2 = ResizeBox(initial, area, corner2, num2, num3, minimum, (selectedField == StickerField.Logo && settings.LockLogoAspect) || selectedField == StickerField.QrCode);
				}
				FieldPlacement placement = new FieldPlacement
				{
					Field = SelectedField.Value,
					X = (rectangleF2.X - rectangleF.X) / rectangleF.Width,
					Y = (rectangleF2.Y - rectangleF.Y) / rectangleF.Height,
					Width = rectangleF2.Width / rectangleF.Width,
					Height = rectangleF2.Height / rectangleF.Height,
					FontToHeight = startFontRatio
				};
				IEnumerable<FieldPlacement> first = (StickerLayout.Placements(settings, Review) ?? new FieldPlacement[0]).Where((FieldPlacement p) => p != null && p.Field != placement.Field);
				FieldPlacement[] next = first.Concat(new FieldPlacement[1] { placement }).ToArray();
				if (Review)
				{
					settings.ReviewPlacements = next;
				}
				else
				{
					settings.Placements = next;
				}
				cachedItems = null;
				if (this.LayoutEdited != null)
				{
					this.LayoutEdited(this, EventArgs.Empty);
				}
				Invalidate();
			}
		}
	}

	internal static RectangleF ResizeBox(RectangleF initial, RectangleF area, int corner, float dx, float dy, float minimum, bool lockRatio)
	{
		PointF pointF = Corner(initial, 3 - corner);
		bool flag = corner % 2 == 0;
		bool flag2 = corner < 2;
		float num = (flag ? (pointF.X - area.Left) : (area.Right - pointF.X));
		float num2 = (flag2 ? (pointF.Y - area.Top) : (area.Bottom - pointF.Y));
		float num3 = initial.Width + (flag ? (0f - dx) : dx);
		float num4 = initial.Height + (flag2 ? (0f - dy) : dy);
		if (lockRatio)
		{
			float value = (num3 * initial.Width + num4 * initial.Height) / (initial.Width * initial.Width + initial.Height * initial.Height);
			float min = Math.Min(1f, Math.Max(minimum / initial.Width, minimum / initial.Height));
			value = Clamp(value, min, Math.Min(num / initial.Width, num2 / initial.Height));
			num3 = initial.Width * value;
			num4 = initial.Height * value;
		}
		else
		{
			num3 = Clamp(num3, Math.Min(minimum, initial.Width), num);
			num4 = Clamp(num4, Math.Min(minimum, initial.Height), num2);
		}
		return new RectangleF(flag ? (pointF.X - num3) : pointF.X, flag2 ? (pointF.Y - num4) : pointF.Y, num3, num4);
	}

	private static float Clamp(float value, float min, float max)
	{
		return Math.Min(max, Math.Max(min, value));
	}

	private static float MoveAxis(float start, float delta, float near, float far)
	{
		return Clamp(start + delta, Math.Min(start, Math.Min(near, far)), Math.Max(start, Math.Max(near, far)));
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		base.OnMouseUp(e);
		if (e.Button == MouseButtons.Left)
		{
			base.Capture = false;
		}
	}

	protected override void OnMouseCaptureChanged(EventArgs e)
	{
		base.OnMouseCaptureChanged(e);
		if (!base.Capture)
		{
			dragging = false;
			dragChanged = false;
		}
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			measuringSurface.Dispose();
		}
		base.Dispose(disposing);
	}
}
