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
        private Label lblFrontWidth, lblFrontOffset, lblFrontSections;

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

            tabTFront = new TabPage();
            tabTFront.Name = "tabTFront";
            tabTFront.BackColor = tabToolOffset.BackColor;
            tabTFront.Enter += (sender, e) => ShowFrontPage();
            tabTFront.Leave += (sender, e) => ToolSettings.Default.Save();
            tab1.Controls.Add(tabTFront);

            FrontLabel(gStr.gsFrontToolToo, 230, 6, 400);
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
            lblFrontSections.Font = new Font("Tahoma", 12F, FontStyle.Bold, GraphicsUnit.Point);
            lblFrontSections.Location = new Point(10, 8);
            lblFrontSections.Size = new Size(840, 88);
            tabTSections.Controls.Add(lblFrontSections);
            lblFrontSections.Scale(scale);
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
            foreach (Control control in new Control[] { lblFrontWidth, nudFrontWidth, lblFrontOffset, btnFrontZero, nudFrontOffset, rbtnFrontLeft, rbtnFrontRight })
                control.Visible = chkFrontToo.Checked;

            ShowWidth(nudFrontWidth, settings.setTool_frontWidth);
            ShowWidth(nudFrontOffset, Math.Abs(settings.setTool_frontOffset));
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
            if (wasFrontToo == (settings.setTool_isFrontToo && settings.setTool_isToolRearFixed)) return;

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

            nudDrawbarLength.Left = 184;
            picboxToolHitch.BackgroundImage = Resources.ToolHitchPageFrontRear;
            ShowWidth(nudFrontLength, ToolSettings.Default.setTool_frontLength);
        }

        //page with the sections: only two or three of them, and which one is in front
        private void ShowFrontSections()
        {
            bool isFrontToo = mf.tool.isFrontToo;
            int wanted = isFrontToo ? 2 : 16;
            if (cboxNumSections.Items.Count != wanted)
            {
                cboxNumSections.SelectedIndexChanged -= cboxNumSections_SelectedIndexChanged;
                cboxNumSections.Items.Clear();
                for (int i = 0; i < wanted; i++) cboxNumSections.Items.Add((isFrontToo ? i + 2 : i + 1).ToString());
                cboxNumSections.SelectedIndexChanged += cboxNumSections_SelectedIndexChanged;
            }

            cboxIsUnique.Visible = labelChoose.Visible = !isFrontToo;
            lblFrontSections.Visible = isFrontToo;
            lblFrontSections.Text = numberOfSections == 2 ? gStr.gsFrontToolTwo : gStr.gsFrontToolThree;
        }
    }
}
