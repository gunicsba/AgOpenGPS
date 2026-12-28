using System;
using System.Windows.Forms;
using AgOpenGPS.Controls;
using AgOpenGPS.Core.Translations;

namespace AgOpenGPS
{
    public partial class FormEasyDrive : Form
    {
        private readonly FormGPS mf;
        private CheckBox chkTrailing;

        public FormEasyDrive(FormGPS callingForm)
        {
            mf = callingForm;
            InitializeComponent();

            chkTrailing = new CheckBox
            {
                Name = "chkTrailing",
                Text = "Vontatott munkaeszköz",
                AutoSize = false,
                Font = new System.Drawing.Font("Tahoma", 15F, System.Drawing.FontStyle.Bold),
                Location = new System.Drawing.Point(20, 330),
                Size = new System.Drawing.Size(360, 38),
                Checked = mf.tool.isToolTrailing
            };
            Controls.Add(chkTrailing);
            btnStart.Location = new System.Drawing.Point(20, 385);
            btnCancel.Location = new System.Drawing.Point(210, 385);
            ClientSize = new System.Drawing.Size(400, 485);

            lblInfo.Text = gStr.gsEasyDriveInfo;
            lblWidth.Text = gStr.gsWorkWidth;
            lblPivot.Text = gStr.gsHitchLength;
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

            double displayWidth = mf.tool.width;
            double displayHitch = Math.Abs(mf.tool.hitchLength);
            if (mf.isMetric)
            {
                displayWidth = Math.Max(0.5, Math.Min(100.0, displayWidth));
                displayHitch = Math.Max(0.0, Math.Min(20.0, displayHitch));
            }
            else
            {
                displayWidth = Math.Max(1.0, Math.Min(330.0, displayWidth / 0.3048));
                displayHitch = Math.Max(0.0, Math.Min(66.0, displayHitch / 0.3048));
            }
            nudWidth.Value = Math.Min(nudWidth.Maximum, Math.Max(nudWidth.Minimum, (decimal)displayWidth));
            nudPivotDistance.Value = Math.Min(nudPivotDistance.Maximum, Math.Max(nudPivotDistance.Minimum, (decimal)displayHitch));
            chkTrailing.Checked = mf.tool.isToolTrailing;

            nudWidth.Controls[0].Enabled = false;
            nudPivotDistance.Controls[0].Enabled = false;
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
            double width;
            double pivotDistance;

            if (mf.isMetric)
            {
                width = (double)nudWidth.Value;
                pivotDistance = (double)nudPivotDistance.Value;
            }
            else
            {
                // Convert feet to meters for internal use
                width = (double)nudWidth.Value * 0.3048;
                pivotDistance = (double)nudPivotDistance.Value * 0.3048;
            }

            // Apply edits to the in-memory active implement. Preserve its section
            // count, hitch layout, offset, overlap and section-control timings.
            double oldWidth = mf.tool.width;
            if (oldWidth > 0.001 && width > 0.001)
            {
                double scale = width / oldWidth;
                int sectionCount = Math.Max(0, Math.Min(mf.tool.numOfSections, mf.section.Length));
                for (int i = 0; i < sectionCount; i++)
                {
                    mf.section[i].positionLeft *= scale;
                    mf.section[i].positionRight *= scale;
                }
            }

            //the width here is the one of both implements together
            if (chkTrailing.Checked) mf.tool.isFrontToo = false;
            if (mf.tool.isFrontToo && oldWidth > 0.001 && width > 0.001)
            {
                mf.tool.frontWidth *= width / oldWidth;
                mf.tool.frontOffset *= width / oldWidth;
            }
            mf.tool.width = width;
            mf.tool.halfWidth = width / 2.0;
            mf.SectionCalcWidths();

            // Keep the profile's hitch direction/sign.
            double hitchSign = Math.Abs(mf.tool.hitchLength) > 0.001
                ? Math.Sign(mf.tool.hitchLength)
                : -1.0;
            mf.tool.hitchLength = hitchSign * pivotDistance;

            // Toggle only the trailing flag; retain all trailing geometry dimensions.
            mf.tool.isToolTrailing = chkTrailing.Checked;

            // Define local plane at current GPS position
            mf.pn.DefineLocalPlane(mf.AppModel.CurrentLatLon, false);

            // Set up a temporary field (no directory on disk)
            mf.currentFieldDirectory = "Easy Drive";
            mf.JobNew();

            mf.isEasyDriveMode = true;
            mf.isEasyDriveABCreated = false;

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
