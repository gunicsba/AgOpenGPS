//Please, if you use this, share the improvements

using AgOpenGPS.Controls;
using AgOpenGPS.Core.Models;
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
        private NudlessNumericUpDown nudFrontLength, nudFrontWidth, nudFrontOffset;
        private Button btnFrontSide, btnFrontMiddle, btnFrontColor;
        private Label lblFrontTotal;

        private static string FrontText(string hungarian, string english)
        {
            return System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "hu" ? hungarian : english;
        }

        private void BuildFrontTool()
        {
            //three rows of buttons in place of two
            labelBoxAttachmentStyle.Top = 8;
            labelBoxAttachmentStyle.Height = 566;
            rbtnFixedRear.Top = rbtnTBT.Top = 34;
            rbtnFront.Top = rbtnTrailing.Top = 210;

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
                FrontToolChanged();
            };
            tabTHitch.Controls.Add(nudFrontLength);
            nudFrontLength.BringToFront();

            panelFrontTool = new Panel();
            panelFrontTool.Location = new Point(13, 464);
            panelFrontTool.Size = new Size(838, 118);
            tabTHitch.Controls.Add(panelFrontTool);
            panelFrontTool.BringToFront();

            string unit = " (" + (mf.isMetric ? "cm" : "inch") + ")";
            FrontLabel(FrontText("Els\u0151 sz\u00E9less\u00E9ge", "Front width") + unit, 0, 190);
            FrontLabel(FrontText("Els\u0151 eltol\u00E1sa", "Front offset") + unit, 200, 240);
            FrontLabel(FrontText("H\u00E1tul, az els\u0151 m\u00F6g\u00F6tt", "Behind the front one"), 450, 220);
            FrontLabel(FrontText("Els\u0151 sz\u00EDne", "Front color"), 680, 150);

            nudFrontWidth = FrontNumber(20, 26, 21F, 130, 42);
            nudFrontWidth.Minimum = mf.isMetric ? 20 : 8;
            nudFrontWidth.Click += (sender, e) =>
            {
                if (!nudFrontWidth.ShowKeypad(this)) return;
                ToolSettings.Default.setTool_frontWidth = (double)nudFrontWidth.Value * mf.inchOrCm2m;
                FrontToolChanged();
            };
            panelFrontTool.Controls.Add(nudFrontWidth);

            nudFrontOffset = FrontNumber(205, 26, 21F, 110, 42);
            nudFrontOffset.Click += (sender, e) =>
            {
                if (!nudFrontOffset.ShowKeypad(this)) return;
                double side = ToolSettings.Default.setTool_frontOffset < 0 ? -1 : 1;
                ToolSettings.Default.setTool_frontOffset = (double)nudFrontOffset.Value * mf.inchOrCm2m * side;
                FrontToolChanged();
            };
            panelFrontTool.Controls.Add(nudFrontOffset);

            btnFrontSide = FrontButton(322, 110);
            btnFrontSide.Click += (sender, e) =>
            {
                ToolSettings.Default.setTool_frontOffset *= -1;
                FrontToolChanged();
            };

            btnFrontMiddle = FrontButton(455, 205);
            btnFrontMiddle.Click += (sender, e) =>
            {
                ToolSettings.Default.setTool_isFrontMiddleOff = !ToolSettings.Default.setTool_isFrontMiddleOff;
                FrontToolChanged();
            };

            btnFrontColor = FrontButton(700, 110);
            btnFrontColor.Click += (sender, e) =>
            {
                using (ColorDialog dialog = new ColorDialog())
                {
                    dialog.FullOpen = true;
                    dialog.Color = ToolSettings.Default.setTool_frontColor;
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    ToolSettings.Default.setTool_frontColor = dialog.Color.CheckColorFor255();
                }
                FrontToolChanged();
            };

            lblFrontTotal = new Label();
            lblFrontTotal.Location = new Point(0, 74);
            lblFrontTotal.Size = new Size(838, 42);
            lblFrontTotal.Font = new Font("Tahoma", 11F, FontStyle.Regular, GraphicsUnit.Point);
            lblFrontTotal.TextAlign = ContentAlignment.MiddleCenter;
            panelFrontTool.Controls.Add(lblFrontTotal);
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

        private void FrontLabel(string text, int left, int width)
        {
            Label label = new Label();
            label.Text = text;
            label.Location = new Point(left, 0);
            label.Size = new Size(width, 24);
            label.Font = new Font("Tahoma", 11F, FontStyle.Bold, GraphicsUnit.Point);
            label.TextAlign = ContentAlignment.MiddleCenter;
            panelFrontTool.Controls.Add(label);
        }

        private Button FrontButton(int left, int width)
        {
            Button button = new Button();
            button.Location = new Point(left, 26);
            button.Size = new Size(width, 42);
            button.Font = new Font("Tahoma", 11F, FontStyle.Bold, GraphicsUnit.Point);
            button.FlatStyle = FlatStyle.Flat;
            panelFrontTool.Controls.Add(button);
            return button;
        }

        private static bool IsFrontRear =>
            ToolSettings.Default.setTool_isFrontToo && ToolSettings.Default.setTool_isToolRearFixed;

        //the new width counts at once, also for the page with the sections
        private void FrontToolChanged()
        {
            mf.tool.LoadFrontTool();
            ShowFrontTool();
        }

        private void RefreshFrontWidth()
        {
            if (mf.tool.isSectionsNotZones)
            {
                mf.SectionSetPosition();
                mf.SectionCalcWidths();
                ToolSettings.Default.setVehicle_toolWidth = mf.tool.width;
            }
            else mf.SectionCalcMulti();
        }

        private void ShowFrontTool()
        {
            bool isShown = IsFrontRear && mf.vehicle.VehicleConfig.Type != VehicleType.Harvester;
            nudFrontLength.Visible = isShown;
            panelFrontTool.Visible = isShown;
            label112.Visible = !isShown;
            labelTractorUnits.Visible = !isShown;
            if (!isShown) return;

            RefreshFrontWidth();
            ToolSettings settings = ToolSettings.Default;
            nudDrawbarLength.Left = 184;
            picboxToolHitch.BackgroundImage = Resources.ToolHitchPageFrontRear;
            nudFrontLength.Value = (decimal)Math.Round(settings.setTool_frontLength * mf.m2InchOrCm);
            nudFrontWidth.Value = (decimal)Math.Round(settings.setTool_frontWidth * mf.m2InchOrCm);
            nudFrontOffset.Value = (decimal)Math.Round(Math.Abs(settings.setTool_frontOffset) * mf.m2InchOrCm);

            bool isMiddle = Math.Abs(settings.setTool_frontOffset) < 0.005;
            btnFrontSide.Enabled = !isMiddle;
            btnFrontSide.Text = isMiddle ? FrontText("K\u00D6Z\u00C9P", "MIDDLE")
                : (settings.setTool_frontOffset < 0 ? FrontText("BALRA", "LEFT") : FrontText("JOBBRA", "RIGHT"));

            btnFrontMiddle.Text = settings.setTool_isFrontMiddleOff ? FrontText("\u00DCRES", "EMPTY") : FrontText("DOLGOZIK", "WORKS");
            btnFrontMiddle.BackColor = settings.setTool_isFrontMiddleOff ? Color.LightGreen : Color.WhiteSmoke;
            btnFrontColor.BackColor = settings.setTool_frontColor;

            lblFrontTotal.Text = FrontText("A kett\u0151 egy\u00FCtt: ", "Both together: ")
                + (mf.tool.width * mf.m2FtOrM).ToString("N2") + mf.unitsFtM
                + FrontText(". Ezzel tervezi a fog\u00E1sokat. A h\u00E1ts\u00F3 sz\u00E9less\u00E9ge a szakaszok, eltol\u00E1sa az eltol\u00E1s oldalon van.",
                    ". Used for the lines. The rear one has its width at the sections page and its offset at the offset page.");
        }
    }
}
