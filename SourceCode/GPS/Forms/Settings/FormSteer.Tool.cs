using AgOpenGPS.Properties;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace AgOpenGPS
{
    /// <summary>
    /// The implement guidance tab of the steer settings. See CToolGuide for what the values do.
    /// Everything here is saved with the implement.
    /// </summary>
    public partial class FormSteer
    {
        private CheckBox cboxToolGuideOn, cboxToolShown, cboxToolGuideAB, cboxApproach;
        private Label lblToolGuideStatus;

        private void BuildToolTab()
        {
            TabPage tabTool = new TabPage();
            tabTool.Name = "tabToolGuide";
            tabTool.BackColor = Color.LightGray;
            tabTool.ImageIndex = AddTabIcon("E", Brushes.SaddleBrown);
            tabTool.Font = new Font("Tahoma", 10F, FontStyle.Regular, GraphicsUnit.Point);

            TableLayoutPanel table = new TableLayoutPanel();
            table.Dock = DockStyle.Fill;
            table.ColumnCount = 3;
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));

            cboxToolGuideOn = new CheckBox();
            cboxToolGuideOn.Appearance = Appearance.Button;
            cboxToolGuideOn.Dock = DockStyle.Fill;
            cboxToolGuideOn.TextAlign = ContentAlignment.MiddleCenter;
            cboxToolGuideOn.CheckedChanged += cboxToolGuideOn_CheckedChanged;

            //four buttons next to each other
            TableLayoutPanel buttons = new TableLayoutPanel();
            buttons.Dock = DockStyle.Fill;
            buttons.Margin = new Padding(0);
            buttons.ColumnCount = 4;
            for (int i = 0; i < 4; i++) buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            buttons.Font = new Font("Tahoma", 8.25F, FontStyle.Regular, GraphicsUnit.Point);
            buttons.RowCount = 1;
            buttons.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            table.Controls.Add(buttons, 0, 0);
            table.SetColumnSpan(buttons, 3);
            buttons.Controls.Add(cboxToolGuideOn, 0, 0);

            cboxToolGuideAB = new CheckBox();
            cboxToolGuideAB.Appearance = Appearance.Button;
            cboxToolGuideAB.Dock = DockStyle.Fill;
            cboxToolGuideAB.TextAlign = ContentAlignment.MiddleCenter;
            cboxToolGuideAB.CheckedChanged += cboxToolGuideAB_CheckedChanged;
            buttons.Controls.Add(cboxToolGuideAB, 1, 0);

            cboxToolShown = new CheckBox();
            cboxToolShown.Appearance = Appearance.Button;
            cboxToolShown.Dock = DockStyle.Fill;
            cboxToolShown.TextAlign = ContentAlignment.MiddleCenter;
            //on, only the warning for sliding on a slope, off
            cboxToolShown.ThreeState = true;
            cboxToolShown.CheckStateChanged += cboxToolShown_CheckStateChanged;
            buttons.Controls.Add(cboxToolShown, 2, 0);

            cboxApproach = new CheckBox();
            cboxApproach.Appearance = Appearance.Button;
            cboxApproach.Dock = DockStyle.Fill;
            cboxApproach.TextAlign = ContentAlignment.MiddleCenter;
            cboxApproach.CheckedChanged += cboxApproach_CheckedChanged;
            buttons.Controls.Add(cboxApproach, 3, 0);

            ToolSettings T() => Properties.ToolSettings.Default;

            AddAssistRow(table, AssistText("Eszk\u00F6z r\u00E1tart\u00E1s", "Implement hold off"), 0, 200, 1, "%",
                () => T().setToolGuide_holdOff, v => T().setToolGuide_holdOff = v, 1);
            AddAssistRow(table, AssistText("Kit\u00E9r\u00E9s kanyarban", "Most in curves"), 0, 300, 1, " cm",
                () => T().setToolGuide_maxShift * 100, v => T().setToolGuide_maxShift = v * 0.01, 2);
            AddAssistRow(table, AssistText("T\u00FAlmen\u00E9s r\u00E1\u00E1ll\u00E1skor", "Past the line, approach"), 0, 200, 1, " cm",
                () => T().setApproach_past * 100, v => T().setApproach_past = v * 0.01, 3);
            AddAssistRow(table, AssistText("\u00C9les sarkon t\u00FAlmen\u00E9s", "Past a sharp corner"), 0, 500, 1, " cm",
                () => T().setToolGuide_cornerOver * 100, v => T().setToolGuide_cornerOver = v * 0.01, 4);

            lblToolGuideStatus = new Label();
            lblToolGuideStatus.Dock = DockStyle.Fill;
            lblToolGuideStatus.TextAlign = ContentAlignment.TopLeft;
            lblToolGuideStatus.Padding = new Padding(0, 8, 0, 0);
            lblToolGuideStatus.Font = new Font("Tahoma", 12F, FontStyle.Regular, GraphicsUnit.Point);
            table.Controls.Add(lblToolGuideStatus, 0, 5);
            table.SetColumnSpan(lblToolGuideStatus, 3);
            SetRows(table, 4);

            tabTool.Controls.Add(table);
            ownTabs.Add(tabTool);
        }

        private void LoadToolGuideOn()
        {
            cboxToolGuideOn.Checked = Properties.ToolSettings.Default.setToolGuide_isOn;
            cboxToolShown.CheckState = Properties.ToolSettings.Default.setToolGuide_isShown ? CheckState.Checked
                : (Properties.ToolSettings.Default.setToolGuide_isSlideShown ? CheckState.Indeterminate : CheckState.Unchecked);
            cboxToolGuideAB.Checked = Properties.ToolSettings.Default.setToolGuide_isOnAB;
            cboxApproach.Checked = Properties.ToolSettings.Default.setApproach_isOn;
            ShowToolGuideOn();
        }

        private void cboxToolGuideOn_CheckedChanged(object sender, EventArgs e)
        {
            if (!isAssistLoading) Properties.ToolSettings.Default.setToolGuide_isOn = cboxToolGuideOn.Checked;
            ShowToolGuideOn();
        }

        private void cboxApproach_CheckedChanged(object sender, EventArgs e)
        {
            if (!isAssistLoading) Properties.ToolSettings.Default.setApproach_isOn = cboxApproach.Checked;
            ShowToolGuideOn();
        }

        private void cboxToolGuideAB_CheckedChanged(object sender, EventArgs e)
        {
            if (!isAssistLoading) Properties.ToolSettings.Default.setToolGuide_isOnAB = cboxToolGuideAB.Checked;
            ShowToolGuideOn();
        }

        private void cboxToolShown_CheckStateChanged(object sender, EventArgs e)
        {
            if (!isAssistLoading)
            {
                Properties.ToolSettings.Default.setToolGuide_isShown = cboxToolShown.CheckState == CheckState.Checked;
                Properties.ToolSettings.Default.setToolGuide_isSlideShown = cboxToolShown.CheckState != CheckState.Unchecked;
            }
            ShowToolGuideOn();
        }

        private void ShowToolGuideOn()
        {
            cboxToolGuideOn.Text = cboxToolGuideOn.Checked
                ? AssistText("G\u00F6rb\u00E9n: BE", "Curves: ON")
                : AssistText("G\u00F6rb\u00E9n: KI", "Curves: OFF");
            cboxToolGuideOn.BackColor = cboxToolGuideOn.Checked ? Color.LightGreen : Color.WhiteSmoke;

            cboxApproach.Text = cboxApproach.Checked
                ? AssistText("R\u00E1\u00E1ll\u00E1s: BE", "Approach: ON")
                : AssistText("R\u00E1\u00E1ll\u00E1s: KI", "Approach: OFF");
            cboxApproach.BackColor = cboxApproach.Checked ? Color.LightGreen : Color.WhiteSmoke;

            cboxToolGuideAB.Text = cboxToolGuideAB.Checked
                ? AssistText("Egyenesen: BE", "AB line: ON")
                : AssistText("Egyenesen: KI", "AB line: OFF");
            cboxToolGuideAB.BackColor = cboxToolGuideAB.Checked ? Color.LightGreen : Color.WhiteSmoke;

            cboxToolShown.Text = cboxToolShown.CheckState == CheckState.Checked
                ? AssistText("Kijelz\u0151: BE", "Display: ON")
                : (cboxToolShown.CheckState == CheckState.Indeterminate
                    ? AssistText("Kijelz\u0151: cs\u00FAsz\u00E1s", "Display: slip")
                    : AssistText("Kijelz\u0151: KI", "Display: OFF"));
            cboxToolShown.BackColor = cboxToolShown.CheckState == CheckState.Checked ? Color.LightSkyBlue
                : (cboxToolShown.CheckState == CheckState.Indeterminate ? Color.Orange : Color.WhiteSmoke);
        }

        private void UpdateToolGuideStatus()
        {
            CToolGuide guide = mf.toolGuide;

            if (mf.cornerTurn.isActive)
            {
                lblToolGuideStatus.Text = AssistText("\u00C9les sarok lev\u00E1g\u00E1sa, t\u00FAlmegy: ", "Sharp corner cut, goes past: ")
                    + (mf.cornerTurn.past * 100).ToString("N0") + " cm";
                return;
            }

            if (mf.toolApproach.isActive)
            {
                lblToolGuideStatus.Text = AssistText("R\u00E1\u00E1ll\u00E1s a vonalra, t\u00FAlmegy: ", "Approach, goes past the line: ")
                    + (mf.toolApproach.past * 100).ToString("N0") + " cm";
                return;
            }

            if (mf.toolPilot.isActive)
            {
                lblToolGuideStatus.Text = AssistText("Eszk\u00F6z a vonalt\u00F3l: ", "Implement from the line: ") + ((guide.toolDistance + mf.shownSlip) * 100).ToString("N0") + " cm"
                    + Environment.NewLine
                    + AssistText("Traktor a vonalt\u00F3l: ", "Vehicle from the line: ") + (guide.vehicleDistance * 100).ToString("N0") + " cm"
                    + SlipText();
                return;
            }

            if (!guide.isActive)
            {
                if (!cboxToolGuideAB.Checked && !mf.ct.isContourBtnOn
                    && mf.trk.gArr != null && mf.trk.idx >= 0 && mf.trk.idx < mf.trk.gArr.Count
                    && mf.trk.gArr[mf.trk.idx].mode == TrackMode.AB)
                {
                    lblToolGuideStatus.Text = AssistText("AB egyenesen kikapcsolva", "Off on AB lines");
                    return;
                }

                if (Properties.ToolSettings.Default.setToolGuide_holdOff < 1 || Properties.ToolSettings.Default.setToolGuide_maxShift < 0.005)
                {
                    lblToolGuideStatus.Text = AssistText("Cs\u00FAszka ALAP \u00E1ll\u00E1sban: az eredeti vezet\u00E9s megy", "Slider on NORMAL: normal guidance");
                    return;
                }

                lblToolGuideStatus.Text = cboxToolGuideOn.Checked
                    ? AssistText("V\u00E1r: vonal k\u00F6zel\u00E9be kell \u00E1llni", "Waiting: drive close to the line") : "";
                return;
            }

            lblToolGuideStatus.Text = AssistText("Eszk\u00F6z a vonalt\u00F3l: ", "Implement from the line: ") + ((guide.toolDistance + mf.shownSlip) * 100).ToString("N0") + " cm"
                + Environment.NewLine
                + AssistText("Traktor a vonalt\u00F3l: ", "Vehicle from the line: ") + (guide.vehicleDistance * 100).ToString("N0") + " cm"
                + Environment.NewLine
                + AssistText("K\u00E9rt kit\u00E9r\u00E9s: ", "Wanted shift: ") + (guide.shift * 100).ToString("N0") + " cm"
                + (guide.isLimited ? AssistText("  (kellene: ", "  (needs: ") + (Math.Abs(guide.neededShift) * 100).ToString("N0") + " cm)" : "")
                + (guide.isTooSharp ? Environment.NewLine + AssistText("T\u00FAl \u00E9les \u00EDv", "Too sharp") : "")
                + SlipText();
        }

        //only on a slope it is worth to know
        private string SlipText()
        {
            string known = mf.toolKnown < 0.8
                ? Environment.NewLine + AssistText("Eszk\u00F6z helye m\u00E9g bizonytalan (tolat\u00E1s): ", "Implement place not sure yet (reversed): ")
                    + (mf.toolKnown * 100).ToString("N0") + "%" : "";
            return known + SlopeText();
        }

        private string SlopeText()
        {
            double roll = mf.steerAssist.Roll();
            if (Math.Abs(roll) < 2) return "";
            if (mf.slopeSlip.sure < 0.5) return Environment.NewLine + AssistText("Lejt\u0151: keresztbe men\u00E9s nem m\u00E9rhet\u0151 (m\u00E9g)", "Side slope: no crosswise driving measured");
            return Environment.NewLine + AssistText("Keresztben: ", "Crosswise: ")
                + Math.Abs(mf.slopeSlip.isSliding ? mf.slopeSlip.now : mf.slopeSlip.perDegree * roll).ToString("N1") + "\u00B0"
                + AssistText(", eszk\u00F6z lejjebb ", ", implement lower by ") + Math.Abs(mf.shownSlip * 100).ToString("N0") + " cm"
                + (mf.slopeSlip.isSliding ? AssistText(" - nagy oldalcs\u00FAsz\u00E1s!", " - side slip!") : "");
        }

        private static void ResetToolGuideSettings()
        {
            ToolSettings ts = Properties.ToolSettings.Default;
            ts.setToolGuide_isOn = false;
            ts.setToolGuide_isShown = true;
            ts.setToolGuide_isSlideShown = true;
            ts.setToolGuide_isOnAB = false;
            ts.setApproach_isOn = false;
            ts.setApproach_maxAngle = 45;
            ts.setApproach_past = 0.6;
            ts.setToolGuide_holdOff = 100;
            ts.setToolGuide_lead = 0;
            ts.setToolGuide_maxShift = 1.0;
            ts.setToolGuide_cornerHold = 3;
            ts.setToolGuide_cornerOver = 3.0;
            ts.setToolGuide_cornerRadius = 7;
            ts.setToolGuide_cornerOutside = 5;
        }
    }
}
