using AgOpenGPS.Core.Translations;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AgOpenGPS
{
    /// <summary>
    /// The D turn tab of the steer settings, with a drawing of the turn. See CHalfOmega for the shape.
    /// Everything here is saved with the implement.
    /// </summary>
    public partial class FormSteer
    {
        private TabPage tabTurn;
        private PictureBox pboxHalfTurn;
        private CheckBox cboxAutoSide;
        private CheckBox cboxAutoSize;
        private double shownHeadland = double.NaN;
        private double shownRadius, shownSmallest;
        private bool isTurnLoading = false;
        private Action loadTurnSliders;
        private readonly CHalfOmega halfTurnShape = new CHalfOmega();

        private void BuildTurnTab()
        {
            imageList1.Images.Add(TurnTabIcon());

            tabTurn = new TabPage
            {
                Name = "tabTurn",
                BackColor = Color.LightGray,
                ImageIndex = imageList1.Images.Count - 1,
                Font = new Font("Tahoma", 10F, FontStyle.Regular, GraphicsUnit.Point)
            };

            TableLayoutPanel table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 6 };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36F));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35F));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 29F));
            for (int i = 0; i < 4; i++) table.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            Properties.ToolSettings ts = Properties.ToolSettings.Default;
            //the numbers are in the drawing too
            AddTurnSlider(table, 0, "1. " + gStr.gsDTurnExitArc, 0, 20, () => ts.setHalfTurn_exitOffset, v => ts.setHalfTurn_exitOffset = v, isArc: true);
            AddTurnSlider(table, 1, "2. " + gStr.gsDTurnEntryArc, 0, 20, () => ts.setHalfTurn_entryOffset, v => ts.setHalfTurn_entryOffset = v, isArc: true);
            AddTurnSlider(table, 2, "3. " + gStr.gsDTurnPastNextLine, -20, 20, () => ts.setHalfTurn_bulge, v => ts.setHalfTurn_bulge = v);
            AddTurnSlider(table, 3, gStr.gsDTurnPlainAbove, 0, 90, () => ts.setHalfTurn_plainAbove, v => ts.setHalfTurn_plainAbove = v, isAngle: true);

            TableLayoutPanel choices = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0) };
            choices.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            choices.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            cboxAutoSide = AddTurnChoice(choices, 0, gStr.gsDTurnAutoSide, v => ts.setHalfTurn_isAutoSide = v);
            cboxAutoSize = AddTurnChoice(choices, 1, gStr.gsDTurnAutoSize, v => ts.setHalfTurn_isAutoSize = v);
            table.Controls.Add(choices, 0, 4);
            table.SetColumnSpan(choices, 3);

            pboxHalfTurn = new PictureBox { Dock = DockStyle.Fill, BackColor = Color.White };
            pboxHalfTurn.Paint += pboxHalfTurn_Paint;
            pboxHalfTurn.SizeChanged += (sender, e) => pboxHalfTurn.Invalidate();
            table.Controls.Add(pboxHalfTurn, 0, 5);
            table.SetColumnSpan(pboxHalfTurn, 3);

            tabTurn.Controls.Add(table);
        }

        //the picture of the main screen, as large as the other tab pictures
        private Bitmap TurnTabIcon()
        {
            Size size = imageList1.ImageSize;
            Bitmap icon = new Bitmap(size.Width, size.Height);
            using (Graphics g = Graphics.FromImage(icon))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(Properties.Resources.YouTurnD, (size.Width - size.Height) / 2, 0, size.Height, size.Height);
            }
            return icon;
        }

        /// <summary>
        /// Always the last tab, and all of them in one row. Needed again when the tabs change between Pure Pursuit and Stanley
        /// </summary>
        private void PlaceTurnTab()
        {
            tabControl1.TabPages.Remove(tabTurn);
            tabControl1.TabPages.Add(tabTurn);
            tabControl1.ItemSize = new Size(tabControl1.TabPages.Count > 4 ? 71 : 89, 48);
        }

        private CheckBox AddTurnChoice(TableLayoutPanel table, int column, string text, Action<bool> set)
        {
            CheckBox box = new CheckBox
            {
                Text = text,
                Appearance = Appearance.Button,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.WhiteSmoke
            };
            box.CheckedChanged += (sender, e) =>
            {
                box.BackColor = box.Checked ? Color.LightGreen : Color.WhiteSmoke;
                if (isTurnLoading) return;
                set(box.Checked);
                HalfTurnChanged();
            };
            table.Controls.Add(box, column, 0);
            return box;
        }

        //the drawing is for the end of the field that comes now, and the arcs go with the radius of the U turn
        private void UpdateTurnTab()
        {
            if (shownRadius != mf.yt.youTurnRadius || shownSmallest != mf.yt.MinTurnRadius) LoadTurnTab();
            if (shownHeadland.Equals(mf.yt.lastHeadland)) return;
            shownHeadland = mf.yt.lastHeadland;
            pboxHalfTurn.Invalidate();
        }

        //metres in steps of 10 cm, or whole degrees where the highest value is off. An arc is set from the radius of the U turn,
        //down to the smallest possible radius
        private void AddTurnSlider(TableLayoutPanel table, int row, string text, int min, int max, Func<double> get, Action<double> set,
            bool isAngle = false, bool isArc = false)
        {
            double step = isAngle ? 1 : 0.1;
            int perUnit = isAngle ? 1 : 10;
            Label name = new Label { Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
            Label shown = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter };
            HScrollBar bar = new HScrollBar
            {
                Minimum = min * perUnit,
                Maximum = max * perUnit,
                LargeChange = 1,
                Dock = DockStyle.Fill,
                Margin = new Padding(2, 2, 2, 2)
            };

            void Show()
            {
                double value = bar.Value * step;
                if (isAngle) shown.Text = bar.Value == bar.Maximum ? gStr.gsOff : bar.Value + "\u00B0";
                else if (isArc) shown.Text = CYouTurn.HalfOmegaArc(mf.yt.youTurnRadius, mf.yt.MinTurnRadius, value).ToString("N1")
                    + " m (" + value.ToString("+0.0;-0.0;0") + ")";
                else shown.Text = value.ToString("N1") + " m";
            }
            bar.ValueChanged += (sender, e) =>
            {
                Show();
                if (isTurnLoading) return;
                set(bar.Value * step);
                HalfTurnChanged();
            };
            loadTurnSliders += () =>
            {
                if (isArc) bar.Minimum = (int)Math.Round(CYouTurn.LowestHalfOmegaOffset(mf.yt.youTurnRadius, mf.yt.MinTurnRadius) * perUnit);
                bar.Value = Math.Max(bar.Minimum, Math.Min(bar.Maximum, (int)Math.Round(get() * perUnit)));
                Show();
            };

            table.Controls.Add(name, 0, row);
            table.Controls.Add(bar, 1, row);
            table.Controls.Add(shown, 2, row);
        }

        private void LoadTurnTab()
        {
            isTurnLoading = true;
            shownRadius = mf.yt.youTurnRadius;
            shownSmallest = mf.yt.MinTurnRadius;
            loadTurnSliders();
            cboxAutoSide.Checked = Properties.ToolSettings.Default.setHalfTurn_isAutoSide;
            cboxAutoSize.Checked = Properties.ToolSettings.Default.setHalfTurn_isAutoSize;
            isTurnLoading = false;
            pboxHalfTurn.Invalidate();
        }

        //a turn that waits is made again with the new values, never the one that is being driven
        private void HalfTurnChanged()
        {
            if (!mf.yt.isYouTurnTriggered) mf.yt.ResetCreatedYouTurn();
            pboxHalfTurn.Invalidate();
        }

        //shows which part of the turn a slider is for
        private static void DrawTurnNumber(Graphics g, PointF at, string number)
        {
            const float half = 9F;
            RectangleF circle = new RectangleF(at.X - half, at.Y - half, 2 * half, 2 * half);
            using (Font font = new Font("Tahoma", 12F, FontStyle.Bold, GraphicsUnit.Pixel))
            using (StringFormat middle = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.FillEllipse(Brushes.SeaGreen, circle);
                g.DrawString(number, font, Brushes.White, circle, middle);
            }
        }

        /// <summary>
        /// The turn as it will be driven, for the width between the lines that is used now
        /// </summary>
        private void pboxHalfTurn_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            double width = (mf.tool.width - mf.tool.overlap) * mf.yt.rowSkipsWidth;
            CHalfOmega shape = halfTurnShape;
            if (!CYouTurn.ShapeHalfOmega(shape, width, mf.yt.youTurnRadius, mf.yt.MinTurnRadius, 3, 0.3,
                double.IsNaN(mf.yt.lastHeadland) ? Math.PI * 0.5 : mf.yt.lastHeadland, mf.yt.lastHeadland) || pboxHalfTurn.Height < 40) return;

            double low = shape.y[0];
            for (int i = 0; i < shape.count; i++) low = Math.Min(low, shape.y[i]);

            //the drawing on the left, the numbers on the right
            double space = pboxHalfTurn.Width * 0.52;
            double size = Math.Min((space - 20) / (width + shape.outside), (pboxHalfTurn.Height - 20) / (shape.front - low));
            //with a negative value the wide part is left of the first line
            double left = shape.bulge < 0 ? shape.outside : 0;
            PointF Place(double x, double y) => new PointF((float)(10 + ((x + left) * size)), (float)(10 + ((shape.front - y) * size)));

            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen line = new Pen(Color.Silver, 1))
            using (Pen edge = new Pen(Color.DarkOrange, 2) { DashStyle = DashStyle.Dash })
            using (Pen way = new Pen(Color.SeaGreen, 3))
            {
                g.DrawLine(line, Place(0, shape.front), Place(0, low));
                g.DrawLine(line, Place(width, shape.front), Place(width, low));
                //the headland touches the turn
                double sin = Math.Sin(shape.headland);
                double cos = Math.Cos(shape.headland);
                double touch = double.MinValue;
                for (int i = 0; i < shape.count; i++) touch = Math.Max(touch, (shape.y[i] * sin) - (shape.x[i] * cos));
                PointF Edge(double x) => Place(x, (touch + (x * cos)) / sin);
                g.DrawLine(edge, Edge(-left), Edge(width + shape.outside - left));

                PointF[] points = new PointF[shape.count];
                for (int i = 0; i < shape.count; i++) points[i] = Place(shape.x[i], shape.y[i]);
                g.DrawLines(way, points);

                shape.FindArcs(out int exit, out int entry, out int widest);
                DrawTurnNumber(g, points[exit], "1");
                DrawTurnNumber(g, points[entry], "2");
                DrawTurnNumber(g, points[widest], "3");
            }

            double smallest = Math.Min(shape.exitRadius, Math.Min(shape.turnRadius, shape.entryRadius));
            double wheel = glm.toDegrees(Math.Atan(mf.vehicle.VehicleConfig.Wheelbase / smallest));
            Properties.ToolSettings ts = Properties.ToolSettings.Default;

            string end = "";
            if (!double.IsNaN(mf.yt.lastHeadland))
            {
                double sharp = CHalfOmega.SharpAngle(mf.yt.lastHeadland);
                bool isPlain = sharp > ts.setHalfTurn_plainAbove;
                end = gStr.gsDTurnFieldEnd + ": " + sharp.ToString("N0") + "\u00B0, "
                    + (isPlain ? "U" : "D " + shape.bulge.ToString("N1") + " m") + Environment.NewLine;
            }

            string text = end + gStr.gsDTurnBetweenLines + ": " + width.ToString("N1") + " m" + Environment.NewLine
                + gStr.gsDTurnOutside + ": " + shape.outside.ToString("N1") + " m" + Environment.NewLine
                + gStr.gsDTurnDepth + ": " + (shape.front + Math.Max(0, shape.back)).ToString("N1") + " m" + Environment.NewLine
                + gStr.gsDTurnWayBack + ": " + shape.angle.ToString("N0") + "\u00B0" + Environment.NewLine
                + gStr.gsDTurnWheelAngle + ": " + wheel.ToString("N0") + "\u00B0";

            using (Font font = new Font("Tahoma", 9F, FontStyle.Regular, GraphicsUnit.Point))
                g.DrawString(text, font, Brushes.Black,
                    new RectangleF((float)space + 10, 8, (float)(pboxHalfTurn.Width - space - 12), pboxHalfTurn.Height - 10));
        }
    }
}
