//Please, if you use this, share the improvements

using AgOpenGPS.Controls;
using AgOpenGPS.Core.Models;
using AgOpenGPS.Core.Translations;
using AgOpenGPS.Properties;
using System;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace AgOpenGPS
{
    /// <summary>
    /// The settings of a front implement that works together with the one mounted behind.
    /// Its section is on the normal page with the sections, there its width is what the ones behind leave out
    /// </summary>
    public partial class FormConfig
    {
        private TabPage tabTFront;
        private Button btnSubFront, btnFrontZero;
        private CheckBox chkFrontToo;
        private RadioButton rbtnFrontLeft, rbtnFrontRight;
        private NudlessNumericUpDown nudFrontLength, nudFrontWidth, nudFrontOffset;
        private Label lblFrontToo, lblFrontWidth, lblFrontOffset, lblFrontSections;
        private Label[] sectionNumbers;

        //the sections from before the front implement was switched, to have them again when it is switched back
        private object[] sectionsBefore;

        private void BuildFrontTool()
        {
            //the window can be larger than designed, with the screen scaling of Windows
            SizeF scale = new SizeF(picboxToolHitch.Width / 838F, picboxToolHitch.Height / 407F);

            //in the menu where a trailing implement has the distance to its wheels
            btnSubFront = new Button();
            btnSubFront.Name = "btnSubFront";
            btnSubFront.BackColor = btnSubPivot.BackColor;
            btnSubFront.Dock = DockStyle.Top;
            btnSubFront.FlatStyle = FlatStyle.Flat;
            btnSubFront.FlatAppearance.BorderSize = 0;
            btnSubFront.Image = Resources.ConS_ImplementFront;
            btnSubFront.ImageAlign = btnSubPivot.ImageAlign;
            btnSubFront.Padding = btnSubPivot.Padding;
            btnSubFront.Size = btnSubPivot.Size;
            btnSubFront.Click += (sender, e) =>
            {
                ClearToolSubBackgrounds();
                tab1.SelectedTab = tabTFront;
                btnSubFront.BackColor = SystemColors.GradientActiveCaption;
            };
            panelToolSubMenu.Controls.Add(btnSubFront);
            panelToolSubMenu.Controls.SetChildIndex(btnSubFront, panelToolSubMenu.Controls.GetChildIndex(btnSubPivot));
            rbtnFixedRear.CheckedChanged += (sender, e) => ShowPivotMenu();
            rbtnFront.CheckedChanged += (sender, e) => ShowPivotMenu();

            tabTFront = new TabPage();
            tabTFront.Name = "tabTFront";
            tabTFront.BackColor = tabToolOffset.BackColor;
            tabTFront.Enter += (sender, e) => ShowFrontPage();
            tabTFront.Leave += (sender, e) => ToolSettings.Default.Save();
            tab1.Controls.Add(tabTFront);

            lblFrontToo = FrontLabel(gStr.gsFrontToolToo, 130, 6, 600);
            chkFrontToo = new CheckBox();
            chkFrontToo.Appearance = Appearance.Button;
            chkFrontToo.FlatStyle = FlatStyle.Flat;
            chkFrontToo.FlatAppearance.CheckedBackColor = Color.LightGreen;
            chkFrontToo.Image = Resources.ToolChkFrontRear;
            chkFrontToo.Location = new Point(275, 36);
            chkFrontToo.Size = new Size(309, 152);
            chkFrontToo.Click += (sender, e) =>
            {
                ToolSettings.Default.setTool_isFrontToo = chkFrontToo.Checked;
                CheckFrontTool();
                ShowFrontPage();
            };
            tabTFront.Controls.Add(chkFrontToo);

            string unit = " (" + (mf.isMetric ? "cm" : "inch") + ")";
            lblFrontWidth = FrontLabel(gStr.gsFrontToolWidth + unit, 40, 210, 260);
            nudFrontWidth = FrontNumber(113, 240, tabTFront);
            nudFrontWidth.Minimum = mf.isMetric ? 20 : 8;
            nudFrontWidth.Click += (sender, e) =>
            {
                if (!nudFrontWidth.ShowKeypad(this)) return;
                ToolSettings.Default.setTool_frontWidth = (double)nudFrontWidth.Value * mf.inchOrCm2m;
                FrontToolChanged();
            };

            //the same as on the page with the offset
            lblFrontOffset = FrontLabel(gStr.gsFrontToolOffset + unit, 430, 210, 354);
            btnFrontZero = new Button();
            btnFrontZero.FlatStyle = FlatStyle.Flat;
            btnFrontZero.FlatAppearance.BorderSize = 0;
            btnFrontZero.Image = Resources.SteerZero;
            btnFrontZero.Location = new Point(456, 240);
            btnFrontZero.Size = new Size(114, 52);
            btnFrontZero.Click += (sender, e) => SetFrontOffset(0);
            tabTFront.Controls.Add(btnFrontZero);
            nudFrontOffset = FrontNumber(644, 240, tabTFront);
            nudFrontOffset.Click += (sender, e) =>
            {
                if (nudFrontOffset.ShowKeypad(this)) SetFrontOffset(rbtnFrontLeft.Checked ? -1 : 1);
            };
            rbtnFrontLeft = FrontSide(Resources.ToolOffsetFrontLeft, 430, -1);
            rbtnFrontRight = FrontSide(Resources.ToolOffsetFrontRight, 618, 1);
            tabTFront.Scale(scale);

            nudFrontLength = FrontNumber(475, 407, tabTHitch);
            nudFrontLength.Click += (sender, e) =>
            {
                if (!nudFrontLength.ShowKeypad(this)) return;
                ToolSettings.Default.setTool_frontLength = (double)nudFrontLength.Value * mf.inchOrCm2m;
                mf.tool.LoadFrontTool();
            };
            nudFrontLength.BringToFront();
            nudFrontLength.Scale(scale);

            lblFrontSections = new Label();
            lblFrontSections.Font = new Font("Tahoma", 12F, FontStyle.Regular, GraphicsUnit.Point);
            lblFrontSections.Location = new Point(10, 8);
            lblFrontSections.Size = new Size(840, 60);
            tabTSections.Controls.Add(lblFrontSections);
            lblFrontSections.Scale(scale);

            //a tap on the number of a section makes it the one at the other end
            sectionNumbers = new[] { label48, label34, label35, label46, label47, label32, label45, label41,
                label37, label38, label39, label40, label30, label19, label4, label1 };
            for (int i = 0; i < sectionNumbers.Length; i++)
            {
                int number = i + 1;
                sectionNumbers[i].Click += (sender, e) =>
                {
                    if (!mf.tool.isFrontToo || number > numberOfSections) return;
                    ToolSettings.Default.setTool_frontSection = number;
                    FrontToolChanged();
                    ShowFrontSections();
                };
            }
        }

        private Label FrontLabel(string text, int left, int top, int width)
        {
            Label label = new Label();
            label.Text = text;
            label.Location = new Point(left, top);
            label.Size = new Size(width, 26);
            label.Font = new Font("Tahoma", 14F, FontStyle.Regular, GraphicsUnit.Point);
            label.TextAlign = ContentAlignment.MiddleCenter;
            tabTFront.Controls.Add(label);
            return label;
        }

        private static NudlessNumericUpDown FrontNumber(int left, int top, Control page)
        {
            NudlessNumericUpDown number = new NudlessNumericUpDown();
            number.BackColor = Color.AliceBlue;
            number.Font = new Font("Tahoma", 27.75F, FontStyle.Bold, GraphicsUnit.Point);
            number.InterceptArrowKeys = false;
            number.ReadOnly = true;
            number.Maximum = 3000;
            number.Location = new Point(left, top);
            number.Size = new Size(114, 52);
            number.TextAlign = HorizontalAlignment.Center;
            number.Controls[0].Enabled = false;
            page.Controls.Add(number);
            return number;
        }

        private RadioButton FrontSide(Image image, int left, int sign)
        {
            RadioButton button = new RadioButton();
            button.Appearance = Appearance.Button;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.CheckedBackColor = Color.LightGreen;
            button.Image = image;
            button.Location = new Point(left, 310);
            button.Size = new Size(166, 218);
            button.Click += (sender, e) => SetFrontOffset(sign);
            tabTFront.Controls.Add(button);
            return button;
        }

        //left is -1, right is 1
        private void SetFrontOffset(int sign)
        {
            ToolSettings.Default.setTool_frontOffset = sign * (double)nudFrontOffset.Value * mf.inchOrCm2m;
            FrontToolChanged();
            ShowFrontPage();
        }

        private void ShowFrontPage()
        {
            ToolSettings settings = ToolSettings.Default;
            chkFrontToo.Checked = settings.setTool_isFrontToo;
            lblFrontToo.Text = settings.setTool_isToolFront ? gStr.gsFrontToolBehind : gStr.gsFrontToolToo;
            foreach (Control control in new Control[] { lblFrontWidth, nudFrontWidth, lblFrontOffset, btnFrontZero, nudFrontOffset, rbtnFrontLeft, rbtnFrontRight })
                control.Visible = chkFrontToo.Checked;

            ShowWidth(nudFrontWidth, settings.setTool_frontWidth);
            ShowWidth(nudFrontOffset, Math.Abs(settings.setTool_frontOffset));
            rbtnFrontLeft.Image = settings.setTool_isToolFront ? Resources.ToolOffsetNegativeLeft : Resources.ToolOffsetFrontLeft;
            rbtnFrontRight.Image = settings.setTool_isToolFront ? Resources.ToolOffsetPositiveRight : Resources.ToolOffsetFrontRight;
            rbtnFrontLeft.Checked = settings.setTool_frontOffset < 0;
            rbtnFrontRight.Checked = settings.setTool_frontOffset > 0;
        }

        private void ShowWidth(NudlessNumericUpDown number, double metres)
        {
            decimal value = (decimal)Math.Round(metres * mf.m2InchOrCm);
            number.Value = Math.Max(number.Minimum, Math.Min(number.Maximum, value));
        }

        /// <summary>
        /// After the switch of the front implement or the attachment behind was changed. Without a front implement nothing happens
        /// </summary>
        private void CheckFrontTool()
        {
            ToolSettings settings = ToolSettings.Default;
            bool wasFrontToo = mf.tool.isFrontToo;
            if (wasFrontToo == CTool.HasBoth(settings))
            {
                //from behind to the front or back, then it is at the other end
                mf.tool.LoadFrontTool();
                return;
            }

            object[] now = SectionSettings.Select(field => field.GetValue(settings)).ToArray();
            if (sectionsBefore != null)
            {
                for (int i = 0; i < now.Length; i++) SectionSettings[i].SetValue(settings, sectionsBefore[i]);
            }
            else if (!wasFrontToo) CTool.MakeFrontSections(settings);
            sectionsBefore = now;

            //the sections are other ones now, so none of them stays on
            if (mf.isJobStarted)
            {
                if (mf.autoBtnState == btnStates.Auto) mf.btnSectionMasterAuto.PerformClick();
                if (mf.manualBtnState == btnStates.On) mf.btnSectionMasterManual.PerformClick();
            }
            mf.AllSectionsAndButtonsToState(btnStates.Off);

            FrontToolChanged();
            mf.SendRelaySettingsToMachineModule();
        }

        private static readonly FieldInfo[] SectionSettings = typeof(ToolSettings).GetFields()
            .Where(field => field.Name.StartsWith("setSection_position") || field.Name == "setVehicle_numSections").ToArray();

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
        }

        //page with the attachment and its distances
        private void ShowFrontLength()
        {
            nudFrontLength.Visible = mf.tool.isFrontToo;
            if (!mf.tool.isFrontToo) return;

            //the same picture for both, the left number is behind the axle
            bool isBehind = ToolSettings.Default.setTool_isToolFront;
            int behind = 184 * picboxToolHitch.Width / 838, ahead = 475 * picboxToolHitch.Width / 838;
            nudDrawbarLength.Left = isBehind ? ahead : behind;
            nudFrontLength.Left = isBehind ? behind : ahead;
            picboxToolHitch.BackgroundImage = Resources.ToolHitchPageFrontRear;
            ShowWidth(nudFrontLength, ToolSettings.Default.setTool_frontLength);
        }

        //page with the sections: at least two of them, and which one is at the other end
        private void ShowFrontSections()
        {
            bool isFrontToo = mf.tool.isFrontToo;
            int wanted = isFrontToo ? 15 : 16;
            if (cboxNumSections.Items.Count != wanted)
            {
                cboxNumSections.SelectedIndexChanged -= cboxNumSections_SelectedIndexChanged;
                cboxNumSections.Items.Clear();
                for (int i = 0; i < wanted; i++) cboxNumSections.Items.Add((isFrontToo ? i + 2 : i + 1).ToString());
                cboxNumSections.SelectedIndexChanged += cboxNumSections_SelectedIndexChanged;
            }

            cboxIsUnique.Visible = labelChoose.Visible = !isFrontToo;
            lblFrontSections.Visible = isFrontToo;

            NumericUpDown[] widths = { nudSection01, nudSection02, nudSection03, nudSection04, nudSection05, nudSection06, nudSection07, nudSection08,
                nudSection09, nudSection10, nudSection11, nudSection12, nudSection13, nudSection14, nudSection15, nudSection16 };
            int front = isFrontToo ? CTool.FrontSection(numberOfSections, ToolSettings.Default.setTool_frontSection) : -1;
            //up to 8 sections the text is in the place of the upper row
            bool isUpperRow = !isFrontToo || numberOfSections > 8;
            if (isFrontToo)
            {
                lblFrontSections.Text = FrontSectionsText(front, isUpperRow);
                NumericUpDown below = isUpperRow ? nudSection09 : nudSection01;
                lblFrontSections.Height = below.Top - below.Height - lblFrontSections.Top - 2;
            }

            for (int i = 0; i < sectionNumbers.Length; i++)
            {
                Label label = sectionNumbers[i];
                label.Visible = i < 8 || isUpperRow;
                //the width there is only the gap, that is not a section
                label.Text = i == front ? "0" : (i + 1).ToString();
                label.BackColor = i == front ? Color.LightGreen : Color.Transparent;
                label.BorderStyle = isFrontToo && i < numberOfSections ? BorderStyle.FixedSingle : BorderStyle.None;
                if (!isFrontToo) continue;
                //large enough for a finger
                label.AutoSize = false;
                label.TextAlign = ContentAlignment.MiddleCenter;
                label.SetBounds(widths[i].Left, widths[i].Top - widths[i].Height, widths[i].Width, widths[i].Height);
            }
        }

        //what every number is. Short when there is only little place for it
        private string FrontSectionsText(int front, bool isShort)
        {
            if (isShort) return gStr.gsFrontToolGap + Environment.NewLine + gStr.gsFrontToolTap;

            bool isBehind = ToolSettings.Default.setTool_isToolFront;
            string others = numberOfSections == 3 && front == 1
                ? string.Format(isBehind ? gStr.gsFrontToolFrontSides : gStr.gsFrontToolRearSides, 1, 3)
                : string.Format(isBehind ? gStr.gsFrontToolFront : gStr.gsFrontToolRear, CTool.OtherSections(numberOfSections, front));
            string single = string.Format(isBehind ? gStr.gsFrontToolRear : gStr.gsFrontToolFront, front + 1);
            return string.Join(Environment.NewLine, others, gStr.gsFrontToolGap, single + ". " + gStr.gsFrontToolOwnPage, gStr.gsFrontToolTap);
        }
    }
}
