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
        private NudlessNumericUpDown nudFrontLength, nudFrontWidth, nudFrontOffset, nudRearWidth, nudRearLeft, nudRearGap, nudRearRight;
        private Label lblRearWidth, lblRearLeft, lblRearGap, lblRearRight, lblFrontTotal;
        private Button btnFrontSide, btnRearOne, btnRearTwo;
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

            btnRearOne = FrontButton(238, 8, 180);
            btnRearOne.Text = string.Format(gStr.gsFrontToolSections, 2);
            btnRearOne.Click += (sender, e) => { ToolSettings.Default.setTool_isRearTwo = false; FrontToolChanged(); };
            btnRearTwo = FrontButton(438, 8, 180);
            btnRearTwo.Text = string.Format(gStr.gsFrontToolSections, 3);
            btnRearTwo.Click += (sender, e) => { ToolSettings.Default.setTool_isRearTwo = true; FrontToolChanged(); };

            FrontLabel(gStr.gsFrontToolWidth, 180, 68);
            nudFrontWidth = FrontWidth(180, 94, 20, value => ToolSettings.Default.setTool_frontWidth = value);

            FrontLabel(gStr.gsFrontToolOffset, 390, 68);
            nudFrontOffset = FrontWidth(390, 94, 0, value =>
                ToolSettings.Default.setTool_frontOffset = ToolSettings.Default.setTool_frontOffset < 0 ? -value : value);
            btnFrontSide = FrontButton(568, 94, 120);
            btnFrontSide.Click += (sender, e) =>
            {
                ToolSettings.Default.setTool_frontOffset *= -1;
                FrontToolChanged();
            };

            panelFrontPicture = new Panel();
            panelFrontPicture.Location = new Point(20, 154);
            panelFrontPicture.Size = new Size(815, 128);
            panelFrontPicture.Paint += DrawFrontPicture;
            panelFrontTool.Controls.Add(panelFrontPicture);

            lblRearLeft = FrontLabel(gStr.gsFrontToolRearLeft, 90, 290);
            nudRearLeft = FrontWidth(90, 316, 20, value => ToolSettings.Default.setTool_rearLeftWidth = value);
            lblRearGap = FrontLabel(gStr.gsFrontToolGap, 327, 290);
            nudRearGap = FrontWidth(327, 316, 0, value => ToolSettings.Default.setTool_rearGap = value);
            lblRearRight = FrontLabel(gStr.gsFrontToolRearRight, 564, 290);
            nudRearRight = FrontWidth(564, 316, 20, value => ToolSettings.Default.setTool_rearRightWidth = value);
            lblRearWidth = FrontLabel(gStr.gsFrontToolRear, 327, 290);
            nudRearWidth = FrontWidth(327, 316, 20, value => ToolSettings.Default.setTool_rearWidth = value);

            lblFrontTotal = FrontLabel("", 90, 380);
            lblFrontTotal.Size = new Size(674, 32);
            lblFrontTotal.Font = new Font("Tahoma", 14F, FontStyle.Bold, GraphicsUnit.Point);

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
            ShowWidth(nudRearLeft, settings.setTool_rearLeftWidth);
            ShowWidth(nudRearGap, settings.setTool_rearGap);
            ShowWidth(nudRearRight, settings.setTool_rearRightWidth);

            bool isMiddle = Math.Abs(settings.setTool_frontOffset) < 0.005;
            btnFrontSide.Enabled = !isMiddle;
            btnFrontSide.Text = isMiddle ? gStr.gsFrontToolMiddle
                : (settings.setTool_frontOffset < 0 ? gStr.gsLeft : gStr.gsRight);

            bool isTwo = settings.setTool_isRearTwo;
            btnRearOne.BackColor = isTwo ? Color.WhiteSmoke : Color.LightGreen;
            btnRearTwo.BackColor = isTwo ? Color.LightGreen : Color.WhiteSmoke;
            lblRearWidth.Visible = nudRearWidth.Visible = !isTwo;
            lblRearLeft.Visible = nudRearLeft.Visible = isTwo;
            lblRearGap.Visible = nudRearGap.Visible = isTwo;
            lblRearRight.Visible = nudRearRight.Visible = isTwo;

            lblFrontTotal.Text = gStr.gsTotal + ": " + (mf.tool.width * mf.m2FtOrM).ToString("N2") + mf.unitsFtM;
            panelFrontPicture.Invalidate();
        }

        private void ShowWidth(NudlessNumericUpDown number, double metres)
        {
            decimal value = (decimal)Math.Round(metres * mf.m2InchOrCm);
            number.Value = Math.Max(number.Minimum, Math.Min(number.Maximum, value));
        }

        //seen from above, driving up. The numbers are those of the buttons and the relays
        private void DrawFrontPicture(object sender, PaintEventArgs e)
        {
            CTool tool = mf.tool;
            if (!tool.isFrontToo) return;

            float width = panelFrontPicture.Width, height = panelFrontPicture.Height;
            double left = tool.offset - (tool.width * 0.5);
            float perMetre = (float)((width - 8) / Math.Max(3, tool.width));
            float start = (width - (float)(tool.width * perMetre)) * 0.5F;

            using (Font font = new Font("Tahoma", 16F, FontStyle.Bold, GraphicsUnit.Point))
            using (Brush front = new SolidBrush(tool.FrontColor))
            using (Brush rear = new SolidBrush(mf.sectionColorDay))
            using (StringFormat middle = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                for (int j = 0; j < tool.numOfSections; j++)
                {
                    CSection section = mf.section[j];
                    bool isFront = section.isFrontTool;
                    double from = isFront ? tool.FrontLeft : section.positionLeft;
                    double to = isFront ? tool.FrontRight : section.positionRight;
                    RectangleF box = new RectangleF(start + (float)((from - left) * perMetre), isFront ? 4 : height * 0.55F,
                        (float)((to - from) * perMetre), height * 0.38F);
                    e.Graphics.FillRectangle(isFront ? front : rear, box);
                    e.Graphics.DrawRectangle(Pens.Black, box.X, box.Y, box.Width, box.Height);
                    e.Graphics.DrawString((j + 1).ToString(), font, Brushes.White, box, middle);
                }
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
