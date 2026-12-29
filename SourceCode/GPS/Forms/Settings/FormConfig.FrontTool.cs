//Please, if you use this, share the improvements

using AgOpenGPS.Controls;
using AgOpenGPS.Core.Models;
using AgOpenGPS.Core.Translations;
using AgOpenGPS.Properties;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace AgOpenGPS
{
    /// <summary>
    /// The settings of a front implement that works together with the one mounted behind
    /// </summary>
    public partial class FormConfig
    {
        private RadioButton rbtnFrontRear;
        private Panel panelFrontTool;
        private NudlessNumericUpDown nudFrontLength, nudFrontWidth, nudFrontOffset, nudRearWidth, nudRearOffset, nudRearLeft, nudRearGap, nudRearRight;
        private Label lblRearWidth, lblRearOffset, lblRearLeft, lblRearGap, lblRearRight, lblFrontTotal;
        private Button btnFrontSide, btnRearSide, btnRearOne, btnRearTwo;
        private Panel panelFrontPicture;

        private void BuildFrontTool()
        {
            //the window can be larger than designed, with the screen scaling of Windows
            SizeF scale = new SizeF(picboxToolHitch.Width / 838F, picboxToolHitch.Height / 407F);

            //three rows of buttons in place of two
            labelBoxAttachmentStyle.Top = (int)(8 * scale.Height);
            labelBoxAttachmentStyle.Height = (int)(566 * scale.Height);
            rbtnFixedRear.Top = rbtnTBT.Top = (int)(34 * scale.Height);
            rbtnFront.Top = rbtnTrailing.Top = (int)(210 * scale.Height);

            rbtnFrontRear = new RadioButton();
            rbtnFrontRear.Appearance = Appearance.Button;
            rbtnFrontRear.BackColor = Color.Transparent;
            rbtnFrontRear.FlatAppearance.BorderSize = 0;
            rbtnFrontRear.FlatAppearance.CheckedBackColor = Color.LightGreen;
            rbtnFrontRear.FlatStyle = FlatStyle.Flat;
            rbtnFrontRear.Image = Resources.ToolChkFrontRear;
            rbtnFrontRear.Location = new Point(205, 386);
            rbtnFrontRear.Name = "rbtnFrontRear";
            rbtnFrontRear.Size = new Size(309, 152);
            rbtnFrontRear.UseVisualStyleBackColor = false;
            labelBoxAttachmentStyle.Controls.Add(rbtnFrontRear);

            nudFrontLength = FrontNumber(475, 407, 27.75F, 124, 52);
            nudFrontLength.Click += (sender, e) =>
            {
                if (!nudFrontLength.ShowKeypad(this)) return;
                ToolSettings.Default.setTool_frontLength = (double)nudFrontLength.Value * mf.inchOrCm2m;
                mf.tool.LoadFrontTool();
            };
            tabTHitch.Controls.Add(nudFrontLength);
            nudFrontLength.BringToFront();

            //in place of the numbers on the page with the sections
            panelFrontTool = new Panel();
            panelFrontTool.Location = new Point(0, 0);
            panelFrontTool.Size = new Size(855, 426);
            panelFrontTool.BackColor = tabTSections.BackColor;
            panelFrontTool.Visible = false;
            tabTSections.Controls.Add(panelFrontTool);

            btnRearOne = FrontButton(238, 4, 180);
            btnRearOne.Text = string.Format(gStr.gsFrontToolSections, 2);
            btnRearOne.Click += (sender, e) => { ToolSettings.Default.setTool_isRearTwo = false; FrontToolChanged(); };
            btnRearTwo = FrontButton(438, 4, 180);
            btnRearTwo.Text = string.Format(gStr.gsFrontToolSections, 3);
            btnRearTwo.Click += (sender, e) => { ToolSettings.Default.setTool_isRearTwo = true; FrontToolChanged(); };

            FrontLabel("A: " + gStr.gsFrontToolWidth, 180, 56);
            nudFrontWidth = FrontWidth(180, 82, 20, value => ToolSettings.Default.setTool_frontWidth = value);

            FrontLabel("B: " + gStr.gsFrontToolOffset, 390, 56);
            nudFrontOffset = FrontWidth(390, 82, 0, value =>
                ToolSettings.Default.setTool_frontOffset = ToolSettings.Default.setTool_frontOffset < 0 ? -value : value);
            btnFrontSide = FrontButton(568, 82, 120);
            btnFrontSide.Click += (sender, e) =>
            {
                ToolSettings.Default.setTool_frontOffset *= -1;
                FrontToolChanged();
            };

            panelFrontPicture = new Panel();
            panelFrontPicture.Location = new Point(20, 137);
            panelFrontPicture.Size = new Size(815, 150);
            panelFrontPicture.Paint += DrawFrontPicture;
            panelFrontTool.Controls.Add(panelFrontPicture);

            lblRearLeft = FrontLabel("C: " + gStr.gsFrontToolRearLeft, 90, 290);
            nudRearLeft = FrontWidth(90, 316, 20, value => ToolSettings.Default.setTool_rearLeftWidth = value);
            lblRearGap = FrontLabel("D: " + gStr.gsFrontToolGap, 327, 290);
            nudRearGap = FrontWidth(327, 316, 0, value => ToolSettings.Default.setTool_rearGap = value);
            lblRearRight = FrontLabel("E: " + gStr.gsFrontToolRearRight, 564, 290);
            nudRearRight = FrontWidth(564, 316, 20, value => ToolSettings.Default.setTool_rearRightWidth = value);
            lblRearWidth = FrontLabel("C: " + gStr.gsFrontToolRear, 180, 290);
            nudRearWidth = FrontWidth(180, 316, 20, value => ToolSettings.Default.setTool_rearWidth = value);

            //the same as on the page with the offset
            lblRearOffset = FrontLabel("D: " + gStr.gsFrontToolRearOffset, 390, 290);
            nudRearOffset = FrontWidth(390, 316, 0, value =>
                ToolSettings.Default.setVehicle_toolOffset = ToolSettings.Default.setVehicle_toolOffset < 0 ? -value : value);
            btnRearSide = FrontButton(568, 316, 120);
            btnRearSide.Click += (sender, e) =>
            {
                ToolSettings.Default.setVehicle_toolOffset *= -1;
                FrontToolChanged();
            };

            lblFrontTotal = FrontLabel("", 90, 370);
            lblFrontTotal.Size = new Size(674, 28);
            lblFrontTotal.Font = new Font("Tahoma", 14F, FontStyle.Bold, GraphicsUnit.Point);

            Label legend = FrontLabel("", 23, 399);
            legend.Text = gStr.gsFrontToolLegend;
            legend.Size = new Size(845, 26);
            legend.Font = new Font("Tahoma", 9.5F, FontStyle.Regular, GraphicsUnit.Point);

            rbtnFrontRear.Scale(scale);
            nudFrontLength.Scale(scale);
            panelFrontTool.Scale(scale);
        }

        private NudlessNumericUpDown FrontNumber(int left, int top, float size, int width, int height)
        {
            NudlessNumericUpDown number = new NudlessNumericUpDown();
            number.BackColor = Color.AliceBlue;
            number.Font = new Font("Tahoma", size, FontStyle.Bold, GraphicsUnit.Point);
            number.InterceptArrowKeys = false;
            number.ReadOnly = true;
            number.Maximum = 3000;
            number.Location = new Point(left, top);
            number.Size = new Size(width, height);
            number.TextAlign = HorizontalAlignment.Center;
            number.Controls[0].Enabled = false;
            return number;
        }

        private Label FrontLabel(string text, int left, int top)
        {
            Label label = new Label();
            label.Text = text == "" ? "" : text + " (" + (mf.isMetric ? "cm" : "inch") + ")";
            label.Location = new Point(left - 18, top);
            label.Size = new Size(236, 24);
            label.Font = new Font("Tahoma", 11F, FontStyle.Bold, GraphicsUnit.Point);
            label.TextAlign = ContentAlignment.MiddleCenter;
            panelFrontTool.Controls.Add(label);
            return label;
        }

        private NudlessNumericUpDown FrontWidth(int left, int top, int minimumCm, Action<double> save)
        {
            NudlessNumericUpDown number = FrontNumber(left + 35, top, 24F, 130, 50);
            number.Minimum = mf.isMetric ? minimumCm : (int)Math.Ceiling(minimumCm / 2.54);
            number.Click += (sender, e) =>
            {
                if (!number.ShowKeypad(this)) return;
                save((double)number.Value * mf.inchOrCm2m);
                FrontToolChanged();
            };
            panelFrontTool.Controls.Add(number);
            return number;
        }

        private Button FrontButton(int left, int top, int width)
        {
            Button button = new Button();
            button.Location = new Point(left, top);
            button.Size = new Size(width, 50);
            button.Font = new Font("Tahoma", 14F, FontStyle.Bold, GraphicsUnit.Point);
            button.FlatStyle = FlatStyle.Flat;
            panelFrontTool.Controls.Add(button);
            return button;
        }

        private static bool IsFrontRear =>
            ToolSettings.Default.setTool_isFrontToo && ToolSettings.Default.setTool_isToolRearFixed;

        //the sections are other ones now, so none of them stays on
        private void FrontToolSwitched()
        {
            if (mf.isJobStarted)
            {
                if (mf.autoBtnState == btnStates.Auto) mf.btnSectionMasterAuto.PerformClick();
                if (mf.manualBtnState == btnStates.On) mf.btnSectionMasterManual.PerformClick();
            }
            mf.AllSectionsAndButtonsToState(btnStates.Off);

            FrontToolChanged();
            mf.SendRelaySettingsToMachineModule();
        }

        //what is set counts at once
        private void FrontToolChanged()
        {
            mf.tool.LoadFrontTool();
            mf.LoadSections();
            ToolSettings.Default.setVehicle_toolWidth = mf.tool.width;

            if (mf.tool.isSectionsNotZones) mf.LineUpIndividualSectionBtns();
            else
            {
                mf.HideSections();
                mf.LineUpAllZoneButtons();
            }
            ShowFrontSections();
        }

        //page with the attachment and its distances
        private void ShowFrontTool()
        {
            bool isShown = IsFrontRear && mf.vehicle.VehicleConfig.Type != VehicleType.Harvester;
            nudFrontLength.Visible = isShown;
            if (!isShown) return;

            nudDrawbarLength.Left = 184;
            picboxToolHitch.BackgroundImage = Resources.ToolHitchPageFrontRear;
            nudFrontLength.Value = (decimal)Math.Round(ToolSettings.Default.setTool_frontLength * mf.m2InchOrCm);
        }

        //page with the sections
        private void ShowFrontSections()
        {
            bool isShown = mf.tool.isFrontToo;
            panelFrontTool.Visible = isShown;
            cboxIsUnique.Visible = !isShown;
            labelChoose.Visible = !isShown;
            if (!isShown) return;

            //all of what it is in place of, and nothing of the row under it
            panelFrontTool.Height = labelBoundary.Top - 2;
            panelFrontTool.BringToFront();
            ToolSettings settings = ToolSettings.Default;
            ShowWidth(nudFrontWidth, settings.setTool_frontWidth);
            ShowWidth(nudFrontOffset, Math.Abs(settings.setTool_frontOffset));
            ShowWidth(nudRearWidth, settings.setTool_rearWidth);
            ShowWidth(nudRearOffset, Math.Abs(settings.setVehicle_toolOffset));
            ShowWidth(nudRearLeft, settings.setTool_rearLeftWidth);
            ShowWidth(nudRearGap, settings.setTool_rearGap);
            ShowWidth(nudRearRight, settings.setTool_rearRightWidth);

            ShowSide(btnFrontSide, settings.setTool_frontOffset);
            ShowSide(btnRearSide, settings.setVehicle_toolOffset);

            bool isTwo = settings.setTool_isRearTwo;
            btnRearOne.BackColor = isTwo ? Color.WhiteSmoke : Color.LightGreen;
            btnRearTwo.BackColor = isTwo ? Color.LightGreen : Color.WhiteSmoke;
            lblRearWidth.Visible = nudRearWidth.Visible = !isTwo;
            lblRearOffset.Visible = nudRearOffset.Visible = btnRearSide.Visible = !isTwo;
            lblRearLeft.Visible = nudRearLeft.Visible = isTwo;
            lblRearGap.Visible = nudRearGap.Visible = isTwo;
            lblRearRight.Visible = nudRearRight.Visible = isTwo;

            lblFrontTotal.Text = gStr.gsTotal + ": " + (mf.tool.width * mf.m2FtOrM).ToString("N2") + mf.unitsFtM;
            panelFrontPicture.Invalidate();
        }

        private static void ShowSide(Button button, double offset)
        {
            bool isMiddle = Math.Abs(offset) < 0.005;
            button.Enabled = !isMiddle;
            button.Text = isMiddle ? gStr.gsFrontToolMiddle : (offset < 0 ? gStr.gsLeft : gStr.gsRight);
        }

        private void ShowWidth(NudlessNumericUpDown number, double metres)
        {
            decimal value = (decimal)Math.Round(metres * mf.m2InchOrCm);
            number.Value = Math.Max(number.Minimum, Math.Min(number.Maximum, value));
        }

        //seen from above, driving up, the tractor is always in the middle. The numbers are those of the buttons and the relays,
        //the letters those of the fields
        private void DrawFrontPicture(object sender, PaintEventArgs e)
        {
            CTool tool = mf.tool;
            if (!tool.isFrontToo) return;

            Graphics g = e.Graphics;
            float middle = panelFrontPicture.Width * 0.5F;
            float unit = panelFrontPicture.Height * 0.01F;
            double reach = Math.Max(Math.Abs(tool.offset - (tool.width * 0.5)), Math.Abs(tool.offset + (tool.width * 0.5)));
            float perMetre = (float)((middle - 4) / Math.Max(1.5, reach));

            using (Pen dash = new Pen(Color.Gray) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash })
            {
                g.DrawLine(dash, middle, 0, middle, 100 * unit);
            }

            //only a sign of a tractor, not to scale
            foreach (float side in new[] { -1F, 1F })
            {
                g.FillRectangle(Brushes.Black, middle + (side * 9 * unit) - (2.5F * unit), 39 * unit, 5 * unit, 9 * unit);
                g.FillRectangle(Brushes.Black, middle + (side * 11 * unit) - (3 * unit), 50 * unit, 6 * unit, 14 * unit);
            }
            g.FillRectangle(Brushes.Black, middle - (10 * unit), 56 * unit, 20 * unit, 2.5F * unit);
            g.FillRectangle(Brushes.Black, middle - (8 * unit), 42 * unit, 16 * unit, 2.5F * unit);
            g.FillRectangle(Brushes.DimGray, middle - (4 * unit), 37 * unit, 8 * unit, 16 * unit);
            g.FillRectangle(Brushes.Gray, middle - (6.5F * unit), 50 * unit, 13 * unit, 13 * unit);

            using (Font font = new Font("Tahoma", 12F, FontStyle.Bold, GraphicsUnit.Point))
            using (Brush front = new SolidBrush(tool.FrontColor))
            using (Brush rear = new SolidBrush(mf.sectionColorDay))
            using (StringFormat center = new StringFormat(StringFormatFlags.NoWrap) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                for (int j = 0; j < tool.numOfSections; j++)
                {
                    CSection section = mf.section[j];
                    bool isFront = section.isFrontTool;
                    float from = middle + (float)((isFront ? tool.FrontLeft : section.positionLeft) * perMetre);
                    float to = middle + (float)((isFront ? tool.FrontRight : section.positionRight) * perMetre);
                    RectangleF box = new RectangleF(from, (isFront ? 14 : 66) * unit, to - from, 20 * unit);
                    g.FillRectangle(isFront ? front : rear, box);
                    g.DrawRectangle(Pens.Black, box.X, box.Y, box.Width, box.Height);

                    string name = isFront ? gStr.gsFrontToolNameFront
                        : !tool.isRearTwo ? gStr.gsFrontToolNameRear
                        : j == 0 ? gStr.gsFrontToolNameRearLeft : gStr.gsFrontToolNameRearRight;
                    string text = (j + 1) + " - " + name;
                    if (g.MeasureString(text, font).Width > box.Width) text = (j + 1).ToString();
                    g.DrawString(text, font, Brushes.White, box, center);

                    string letter = isFront ? "A" : tool.isRearTwo && j == 2 ? "E" : "C";
                    DrawSize(g, letter, from, to, (isFront ? 7 : 93) * unit);
                    if (isFront) DrawSize(g, "B", middle, (from + to) * 0.5F, 41 * unit);
                    else if (!tool.isRearTwo) DrawSize(g, "D", middle, (from + to) * 0.5F, 59 * unit);
                }

                if (tool.isRearTwo)
                {
                    DrawSize(g, "D", middle + (float)(mf.section[0].positionRight * perMetre), middle + (float)(mf.section[2].positionLeft * perMetre), 93 * unit);
                }
            }
        }

        //a line with arrows and its letter, none when there is nothing between the ends
        private void DrawSize(Graphics g, string letter, float from, float to, float y)
        {
            if (Math.Abs(to - from) < 2) return;

            using (Pen pen = new Pen(Color.Black, 2))
            using (System.Drawing.Drawing2D.AdjustableArrowCap arrow = new System.Drawing.Drawing2D.AdjustableArrowCap(3, 3))
            using (Font font = new Font("Tahoma", 11F, FontStyle.Bold, GraphicsUnit.Point))
            using (Brush back = new SolidBrush(panelFrontTool.BackColor))
            using (StringFormat center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                pen.CustomStartCap = arrow;
                pen.CustomEndCap = arrow;
                g.DrawLine(pen, from, y, to, y);
                SizeF size = g.MeasureString(letter, font);
                RectangleF box = new RectangleF(((from + to) * 0.5F) - (size.Width * 0.5F), y - (size.Height * 0.4F), size.Width, size.Height * 0.8F);
                g.FillRectangle(back, box);
                g.DrawString(letter, font, Brushes.Black, box.X + (box.Width * 0.5F), y, center);
            }
        }

        private void LeaveFrontSections()
        {
            mf.tool.isSectionOffWhenOut = ToolSettings.Default.setTool_isSectionOffWhenOut;
            mf.tram.IsTramOuterOrInner();
            mf.SendRelaySettingsToMachineModule();
            ToolSettings.Default.Save();
        }
    }
}
