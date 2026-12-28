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
        private CheckBox cboxHalfTurn;
        private PictureBox pboxHalfTurn;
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
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44F));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18F));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
            for (int i = 0; i < 4; i++) table.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            cboxHalfTurn = new CheckBox
            {
                Appearance = Appearance.Button,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            };
            cboxHalfTurn.CheckedChanged += cboxHalfTurn_CheckedChanged;
            table.Controls.Add(cboxHalfTurn, 0, 0);
            table.SetColumnSpan(cboxHalfTurn, 3);

            Properties.ToolSettings ts = Properties.ToolSettings.Default;
            AddTurnSlider(table, 1, gStr.gsDTurnExitArc, 30, () => ts.setHalfTurn_exitRadius, v => ts.setHalfTurn_exitRadius = v);
            AddTurnSlider(table, 2, gStr.gsDTurnLargeArc, 30, () => ts.setHalfTurn_turnRadius, v => ts.setHalfTurn_turnRadius = v);
            AddTurnSlider(table, 3, gStr.gsDTurnEntryArc, 30, () => ts.setHalfTurn_entryRadius, v => ts.setHalfTurn_entryRadius = v);
            AddTurnSlider(table, 4, gStr.gsDTurnPastNextLine, 20, () => ts.setHalfTurn_bulge, v => ts.setHalfTurn_bulge = v);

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

        //metres, in steps of 10 cm
        private void AddTurnSlider(TableLayoutPanel table, int row, string text, int max, Func<double> get, Action<double> set)
        {
            Label name = new Label { Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
            Label shown = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter };
            HScrollBar bar = new HScrollBar
            {
                Maximum = max * 10,
                LargeChange = 1,
                Dock = DockStyle.Fill,
                Margin = new Padding(2, 4, 2, 4)
            };

            void Show() => shown.Text = (bar.Value * 0.1).ToString("N1") + " m";
            bar.ValueChanged += (sender, e) =>
            {
                Show();
                if (isTurnLoading) return;
                set(bar.Value * 0.1);
                HalfTurnChanged();
            };
            loadTurnSliders += () =>
            {
                bar.Value = Math.Max(bar.Minimum, Math.Min(bar.Maximum, (int)Math.Round(get() * 10)));
                Show();
            };

            table.Controls.Add(name, 0, row);
            table.Controls.Add(bar, 1, row);
            table.Controls.Add(shown, 2, row);
        }

        private void LoadTurnTab()
        {
            isTurnLoading = true;
            loadTurnSliders();
            isTurnLoading = false;
            ShowHalfTurnOn();
        }

        //a turn that waits is made again with the new values, never the one that is being driven
        private void HalfTurnChanged()
        {
            if (!mf.yt.isYouTurnTriggered) mf.yt.ResetCreatedYouTurn();
            pboxHalfTurn.Invalidate();
        }

        private void cboxHalfTurn_CheckedChanged(object sender, EventArgs e)
        {
            if (isTurnLoading) return;

            //not in the middle of a turn
            if (!mf.yt.isYouTurnTriggered)
            {
                mf.yt.uTurnStyle = cboxHalfTurn.Checked ? CYouTurn.HalfOmegaStyle : 0;
                Properties.ToolSettings.Default.set_uTurnStyle = mf.yt.uTurnStyle;
                mf.yt.ResetSpiralSkips();
                mf.yt.ResetCreatedYouTurn();
            }
            ShowHalfTurnOn();
        }

        private void ShowHalfTurnOn()
        {
            bool isOn = mf.yt.IsHalfOmegaTurn;
            isTurnLoading = true;
            cboxHalfTurn.Checked = isOn;
            isTurnLoading = false;

            cboxHalfTurn.Text = gStr.gsDTurn + ": " + (isOn ? gStr.gsOn : gStr.gsOff);
            cboxHalfTurn.BackColor = isOn ? Color.LightGreen : Color.WhiteSmoke;
            pboxHalfTurn.Invalidate();
        }

        /// <summary>
        /// The turn as it will be driven, for the width between the lines that is used now
        /// </summary>
        private void pboxHalfTurn_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            double width = (mf.tool.width - mf.tool.overlap) * mf.yt.rowSkipsWidth;
            CHalfOmega shape = halfTurnShape;
            if (!CYouTurn.ShapeHalfOmega(shape, width, mf.yt.youTurnRadius, 3, 0.3) || pboxHalfTurn.Height < 40) return;

            double low = shape.y[0];
            for (int i = 0; i < shape.count; i++) low = Math.Min(low, shape.y[i]);

            //the drawing on the left, the numbers on the right
            double space = pboxHalfTurn.Width * 0.52;
            double size = Math.Min((space - 20) / (width + shape.outside), (pboxHalfTurn.Height - 20) / (shape.front - low));
            PointF Place(double x, double y) => new PointF((float)(10 + (x * size)), (float)(10 + ((shape.front - y) * size)));

            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen line = new Pen(Color.Silver, 1))
            using (Pen edge = new Pen(Color.DarkOrange, 2) { DashStyle = DashStyle.Dash })
            using (Pen way = new Pen(Color.SeaGreen, 3))
            {
                g.DrawLine(line, Place(0, shape.front), Place(0, low));
                g.DrawLine(line, Place(width, shape.front), Place(width, low));
                g.DrawLine(edge, Place(0, shape.front), Place(width + shape.outside, shape.front));

                PointF[] points = new PointF[shape.count];
                for (int i = 0; i < shape.count; i++) points[i] = Place(shape.x[i], shape.y[i]);
                g.DrawLines(way, points);
            }

            double smallest = Math.Min(shape.exitRadius, Math.Min(shape.turnRadius, shape.entryRadius));
            double wheel = glm.toDegrees(Math.Atan(mf.vehicle.VehicleConfig.Wheelbase / smallest));
            bool isTooSmall = wheel > mf.vehicle.maxSteerAngle * 0.9;

            string text = gStr.gsDTurnBetweenLines + ": " + width.ToString("N1") + " m" + Environment.NewLine
                + gStr.gsDTurnOutside + ": " + shape.outside.ToString("N1") + " m" + Environment.NewLine
                + gStr.gsDTurnDepth + ": " + (shape.front + shape.back).ToString("N1") + " m" + Environment.NewLine
                + gStr.gsDTurnWayBack + ": " + shape.angle.ToString("N0") + "\u00B0" + Environment.NewLine
                + gStr.gsDTurnWheelAngle + ": " + wheel.ToString("N0") + "\u00B0"
                + (isTooSmall ? Environment.NewLine + gStr.gsDTurnRadiusTooSmall : "");

            using (Font font = new Font("Tahoma", 9F, FontStyle.Regular, GraphicsUnit.Point))
                g.DrawString(text, font, isTooSmall ? Brushes.Firebrick : Brushes.Black,
                    new RectangleF((float)space + 10, 8, (float)(pboxHalfTurn.Width - space - 12), pboxHalfTurn.Height - 10));
        }
    }
}
