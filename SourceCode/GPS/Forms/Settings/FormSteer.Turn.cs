using AgOpenGPS.Properties;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AgOpenGPS
{
    /// <summary>
    /// The half omega turn tab of the steer settings, with a drawing of the turn. See CHalfOmega for the shape.
    /// Everything here is saved with the implement.
    /// </summary>
    public partial class FormSteer
    {
        private CheckBox cboxHalfTurn;
        private PictureBox pboxHalfTurn;
        private readonly CHalfOmega halfTurnShape = new CHalfOmega();

        private void BuildTurnTab()
        {
            TabPage tabTurn = new TabPage();
            tabTurn.Name = "tabHalfTurn";
            tabTurn.BackColor = Color.LightGray;
            tabTurn.ImageIndex = AddTabIcon("D", Brushes.DarkSlateBlue);
            tabTurn.Font = new Font("Tahoma", 10F, FontStyle.Regular, GraphicsUnit.Point);

            TableLayoutPanel table = new TableLayoutPanel();
            table.Dock = DockStyle.Fill;
            table.ColumnCount = 3;
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44F));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18F));

            cboxHalfTurn = new CheckBox();
            cboxHalfTurn.Appearance = Appearance.Button;
            cboxHalfTurn.Dock = DockStyle.Fill;
            cboxHalfTurn.TextAlign = ContentAlignment.MiddleCenter;
            cboxHalfTurn.CheckedChanged += cboxHalfTurn_CheckedChanged;
            table.Controls.Add(cboxHalfTurn, 0, 0);
            table.SetColumnSpan(cboxHalfTurn, 3);

            ToolSettings T() => Properties.ToolSettings.Default;

            AddAssistRow(table, AssistText("Kimen\u0151 \u00EDv (0 = alap)", "Exit arc radius (0 = normal)"), 0, 300, 0.1, " m",
                () => T().setHalfTurn_exitRadius, v => { T().setHalfTurn_exitRadius = v; HalfTurnChanged(); }, 1);
            AddAssistRow(table, AssistText("Nagy \u00EDv (0 = alap)", "Turn arc radius (0 = normal)"), 0, 300, 0.1, " m",
                () => T().setHalfTurn_turnRadius, v => { T().setHalfTurn_turnRadius = v; HalfTurnChanged(); }, 2);
            AddAssistRow(table, AssistText("R\u00E1\u00E1ll\u00F3 \u00EDv (0 = alap)", "Entry arc radius (0 = normal)"), 0, 300, 0.1, " m",
                () => T().setHalfTurn_entryRadius, v => { T().setHalfTurn_entryRadius = v; HalfTurnChanged(); }, 3);
            AddAssistRow(table, AssistText("T\u00FAlny\u00FAl\u00E1s a soron", "Past the next line, at least"), 0, 200, 0.1, " m",
                () => T().setHalfTurn_bulge, v => { T().setHalfTurn_bulge = v; HalfTurnChanged(); }, 4);

            pboxHalfTurn = new PictureBox();
            pboxHalfTurn.Dock = DockStyle.Fill;
            pboxHalfTurn.BackColor = Color.White;
            pboxHalfTurn.Paint += pboxHalfTurn_Paint;
            pboxHalfTurn.SizeChanged += (sender, e) => pboxHalfTurn.Invalidate();
            table.Controls.Add(pboxHalfTurn, 0, 5);
            table.SetColumnSpan(pboxHalfTurn, 3);
            SetRows(table, 4);

            tabTurn.Controls.Add(table);
            ownTabs.Add(tabTurn);
        }

        //a turn that waits is made again with the new values, never the one that is being driven
        private void HalfTurnChanged()
        {
            if (!mf.yt.isYouTurnTriggered) mf.yt.ResetCreatedYouTurn();
            pboxHalfTurn.Invalidate();
        }

        private void cboxHalfTurn_CheckedChanged(object sender, EventArgs e)
        {
            if (!isAssistLoading)
            {
                if (mf.yt.isYouTurnTriggered)
                {
                    //not in the middle of a turn
                    ShowHalfTurnOn();
                    return;
                }
                mf.yt.uTurnStyle = cboxHalfTurn.Checked ? CYouTurn.HalfOmegaStyle : 0;
                Properties.ToolSettings.Default.set_uTurnStyle = mf.yt.uTurnStyle;
                mf.yt.ResetSpiralSkips();
                mf.yt.ResetCreatedYouTurn();
            }
            ShowHalfTurnOn();
        }

        private void ShowHalfTurnOn()
        {
            bool wasLoading = isAssistLoading;
            isAssistLoading = true;
            if (cboxHalfTurn.Checked != mf.yt.IsHalfOmegaTurn) cboxHalfTurn.Checked = mf.yt.IsHalfOmegaTurn;
            isAssistLoading = wasLoading;

            cboxHalfTurn.Text = mf.yt.IsHalfOmegaTurn
                ? AssistText("F\u00E9l omega fordul\u00F3: BE", "Half omega turn: ON")
                : AssistText("F\u00E9l omega fordul\u00F3: KI", "Half omega turn: OFF");
            cboxHalfTurn.BackColor = mf.yt.IsHalfOmegaTurn ? Color.LightGreen : Color.WhiteSmoke;
            pboxHalfTurn.Invalidate();
        }

        /// <summary>
        /// The turn as it will be driven, for the width between the lines that is used now
        /// </summary>
        private void pboxHalfTurn_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            double width = (mf.tool.width - mf.tool.overlap) * mf.yt.rowSkipsWidth;
            halfTurnShape.straight = 3;
            if (!CYouTurn.ShapeHalfOmega(halfTurnShape, width, mf.yt.youTurnRadius, 0.3) || pboxHalfTurn.Height < 40) return;

            CHalfOmega shape = halfTurnShape;
            double low = shape.y[0];
            for (int i = 0; i < shape.count; i++) low = Math.Min(low, shape.y[i]);

            //the drawing on the left, the numbers on the right
            double space = pboxHalfTurn.Width * 0.52;
            double size = Math.Min((space - 20) / (width + shape.outside), (pboxHalfTurn.Height - 20) / (shape.front - low));
            PointF Place(double x, double y) => new PointF((float)(10 + (x * size)), (float)(10 + ((shape.front - y) * size)));

            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen line = new Pen(Color.Silver, 1))
            using (Pen edge = new Pen(Color.DarkOrange, 2))
            using (Pen way = new Pen(Color.SeaGreen, 3))
            {
                g.DrawLine(line, Place(0, shape.front), Place(0, low));
                g.DrawLine(line, Place(width, shape.front), Place(width, low));
                edge.DashStyle = DashStyle.Dash;
                g.DrawLine(edge, Place(0, shape.front), Place(width + shape.outside, shape.front));

                PointF[] points = new PointF[shape.count];
                for (int i = 0; i < shape.count; i++) points[i] = Place(shape.x[i], shape.y[i]);
                g.DrawLines(way, points);
            }

            double smallest = Math.Min(shape.exitRadius, Math.Min(shape.turnRadius, shape.entryRadius));
            double wheel = glm.toDegrees(Math.Atan(mf.vehicle.VehicleConfig.Wheelbase / smallest));
            bool isTooSmall = wheel > mf.vehicle.maxSteerAngle * 0.9;

            string text = AssistText("Sorok t\u00E1vols\u00E1ga: ", "Between the lines: ") + width.ToString("N1") + " m" + Environment.NewLine
                + AssistText("T\u00FAlny\u00FAl\u00E1s: ", "Past the line: ") + shape.outside.ToString("N1") + " m" + Environment.NewLine
                + AssistText("M\u00E9lys\u00E9g: ", "Depth: ") + (shape.front + shape.back).ToString("N1") + " m" + Environment.NewLine
                + AssistText("Visszat\u00E9r\u00E9s: ", "Way back: ") + shape.angle.ToString("N0") + "\u00B0" + Environment.NewLine
                + AssistText("Ker\u00E9ksz\u00F6g: ", "Wheel angle: ") + wheel.ToString("N0") + "\u00B0"
                + (isTooSmall ? Environment.NewLine + AssistText("T\u00FAl kicsi sug\u00E1r!", "Radius too small!") : "");

            using (Font font = new Font("Tahoma", 9F, FontStyle.Regular, GraphicsUnit.Point))
                g.DrawString(text, font, isTooSmall ? Brushes.Firebrick : Brushes.Black,
                    new RectangleF((float)space + 10, 8, (float)(pboxHalfTurn.Width - space - 12), pboxHalfTurn.Height - 10));
        }

        private static void ResetHalfTurnSettings()
        {
            ToolSettings ts = Properties.ToolSettings.Default;
            ts.setHalfTurn_exitRadius = 0;
            ts.setHalfTurn_turnRadius = 0;
            ts.setHalfTurn_entryRadius = 0;
            ts.setHalfTurn_bulge = 4;
            ts.setHalfTurn_maxAngle = 80;
            ts.setHalfTurn_soft = 2;
            ts.setHalfTurn_maxEarlier = 20;
        }
    }
}
