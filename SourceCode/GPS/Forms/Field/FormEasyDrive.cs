using System;
using System.Windows.Forms;
using AgOpenGPS.Controls;
using AgOpenGPS.Core.Translations;

namespace AgOpenGPS
{
    public partial class FormEasyDrive : Form
    {
        private readonly FormGPS mf;
        private decimal shownWidth, shownPivotDistance;

        public FormEasyDrive(FormGPS callingForm)
        {
            mf = callingForm;
            InitializeComponent();

            lblInfo.Text = gStr.gsEasyDriveInfo;
            lblWidth.Text = gStr.gsWorkWidth;
            lblPivot.Text = gStr.gsHitchLength;
            chkTrailing.Text = gStr.gsTrailingImplement;
            btnStart.Text = gStr.gsNext;
            this.Text = "Easy Drive";
        }

        private void FormEasyDrive_Load(object sender, EventArgs e)
        {
            if (mf.isMetric)
            {
                lblUnitWidth.Text = "m";
                lblUnitPivot.Text = "m";
                nudWidth.DecimalPlaces = 1;
                nudWidth.Minimum = 0.5m;
                nudWidth.Maximum = 100m;
                nudPivotDistance.DecimalPlaces = 2;
                nudPivotDistance.Minimum = 0m;
                nudPivotDistance.Maximum = 20m;
            }
            else
            {
                lblUnitWidth.Text = "ft";
                lblUnitPivot.Text = "ft";
                nudWidth.DecimalPlaces = 1;
                nudWidth.Minimum = 1m;
                nudWidth.Maximum = 330m;
                nudPivotDistance.DecimalPlaces = 1;
                nudPivotDistance.Minimum = 0m;
                nudPivotDistance.Maximum = 66m;
            }

            // Start with the loaded implement
            double unitsPerMeter = mf.isMetric ? 1 : 1 / 0.3048;
            SetValue(nudWidth, mf.tool.width * unitsPerMeter);
            SetValue(nudPivotDistance, Math.Abs(mf.tool.hitchLength) * unitsPerMeter);
            shownWidth = nudWidth.Value;
            shownPivotDistance = nudPivotDistance.Value;
            chkTrailing.Checked = mf.tool.isToolTrailing;

            nudWidth.Controls[0].Enabled = false;
            nudPivotDistance.Controls[0].Enabled = false;
        }

        private static void SetValue(NumericUpDown nud, double value)
        {
            nud.Value = Math.Max(nud.Minimum, Math.Min(nud.Maximum, (decimal)value));
        }

        private void nudWidth_Click(object sender, EventArgs e)
        {
            ((NudlessNumericUpDown)sender).ShowKeypad(this);
        }

        private void nudPivotDistance_Click(object sender, EventArgs e)
        {
            ((NudlessNumericUpDown)sender).ShowKeypad(this);
        }

        private void btnStart_Click(object sender, EventArgs e)
        {
            bool isWidthNew = nudWidth.Value != shownWidth;

            // Change the loaded implement in memory, and only what was changed here
            double metersPerUnit = mf.isMetric ? 1 : 0.3048;

            if (chkTrailing.Checked != mf.tool.isToolTrailing)
            {
                mf.tool.isToolTrailing = chkTrailing.Checked;
                mf.tool.isToolRearFixed = !chkTrailing.Checked;
                mf.tool.isToolFrontFixed = false;
                mf.tool.isToolTBT = false;
                if (mf.tool.isFrontToo)
                {
                    mf.tool.isFrontToo = false;
                    mf.LoadSections();
                    //the width that was shown is the one of both
                    isWidthNew = true;
                }
            }

            if (isWidthNew) mf.SectionScaleToWidth((double)nudWidth.Value * metersPerUnit);

            double pivotDistance = Math.Abs(mf.tool.hitchLength);
            if (nudPivotDistance.Value != shownPivotDistance) pivotDistance = (double)nudPivotDistance.Value * metersPerUnit;

            // Only a front implement is ahead of the pivot axle
            mf.tool.hitchLength = mf.tool.isToolFrontFixed ? pivotDistance : -pivotDistance;

            // Define local plane at current GPS position
            mf.pn.DefineLocalPlane(mf.AppModel.CurrentLatLon, false);

            // Set up a temporary field (no directory on disk)
            mf.currentFieldDirectory = "Easy Drive";
            mf.JobNew();

            mf.isEasyDriveMode = true;

            DialogResult = DialogResult.OK;
            Close();
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
