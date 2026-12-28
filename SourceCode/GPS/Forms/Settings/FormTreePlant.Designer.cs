namespace AgOpenGPS
{
    partial class FormTreePlant
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.groupBoxRefLine = new System.Windows.Forms.GroupBox();
            this.btnSelectCurveBk = new System.Windows.Forms.Button();
            this.lblCurveSelected = new System.Windows.Forms.Label();
            this.btnSelectCurve = new System.Windows.Forms.Button();
            this.groupBoxSettings = new System.Windows.Forms.GroupBox();
            this.lblGridSpacing = new System.Windows.Forms.Label();
            this.nudGridSpacing = new AgOpenGPS.NudlessNumericUpDown();
            this.lblNumLines = new System.Windows.Forms.Label();
            this.nudNumLines = new AgOpenGPS.NudlessNumericUpDown();
            this.btnBuild = new System.Windows.Forms.Button();
            this.btnToggle = new System.Windows.Forms.Button();
            this.btnAngleOutput = new System.Windows.Forms.Button();
            this.bntOK = new System.Windows.Forms.Button();
            this.groupBoxShift = new System.Windows.Forms.GroupBox();
            this.btnShiftFwd = new System.Windows.Forms.Button();
            this.btnShiftBack = new System.Windows.Forms.Button();
            this.lblShift = new System.Windows.Forms.Label();
            this.btnShiftSnap = new System.Windows.Forms.Button();
            this.btnShiftZero = new System.Windows.Forms.Button();
            this.groupBoxPulse = new System.Windows.Forms.GroupBox();
            this.btnSectionPulse = new System.Windows.Forms.Button();
            this.btnPulseUnit = new System.Windows.Forms.Button();
            this.lblPulseLength = new System.Windows.Forms.Label();
            this.nudPulseLength = new AgOpenGPS.NudlessNumericUpDown();
            this.groupBoxShift.SuspendLayout();
            this.groupBoxPulse.SuspendLayout();
            this.groupBoxRefLine.SuspendLayout();
            this.groupBoxSettings.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.nudGridSpacing)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudNumLines)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudPulseLength)).BeginInit();
            this.SuspendLayout();
            //
            // groupBoxRefLine
            //
            this.groupBoxRefLine.Controls.Add(this.btnSelectCurveBk);
            this.groupBoxRefLine.Controls.Add(this.lblCurveSelected);
            this.groupBoxRefLine.Controls.Add(this.btnSelectCurve);
            this.groupBoxRefLine.Font = new System.Drawing.Font("Tahoma", 11F, System.Drawing.FontStyle.Bold);
            this.groupBoxRefLine.Location = new System.Drawing.Point(12, 8);
            this.groupBoxRefLine.Name = "groupBoxRefLine";
            this.groupBoxRefLine.Size = new System.Drawing.Size(430, 80);
            this.groupBoxRefLine.TabIndex = 0;
            this.groupBoxRefLine.TabStop = false;
            this.groupBoxRefLine.Text = "Reference AB Line";
            //
            // btnSelectCurveBk
            //
            this.btnSelectCurveBk.Font = new System.Drawing.Font("Tahoma", 14F, System.Drawing.FontStyle.Bold);
            this.btnSelectCurveBk.Location = new System.Drawing.Point(15, 28);
            this.btnSelectCurveBk.Name = "btnSelectCurveBk";
            this.btnSelectCurveBk.Size = new System.Drawing.Size(70, 40);
            this.btnSelectCurveBk.TabIndex = 0;
            this.btnSelectCurveBk.Text = "\u25C4";
            this.btnSelectCurveBk.UseVisualStyleBackColor = true;
            this.btnSelectCurveBk.Click += new System.EventHandler(this.btnSelectCurveBk_Click);
            //
            // lblCurveSelected
            //
            this.lblCurveSelected.Font = new System.Drawing.Font("Tahoma", 12F, System.Drawing.FontStyle.Bold);
            this.lblCurveSelected.Location = new System.Drawing.Point(100, 28);
            this.lblCurveSelected.Name = "lblCurveSelected";
            this.lblCurveSelected.Size = new System.Drawing.Size(220, 40);
            this.lblCurveSelected.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.lblCurveSelected.Text = "*";
            //
            // btnSelectCurve
            //
            this.btnSelectCurve.Font = new System.Drawing.Font("Tahoma", 14F, System.Drawing.FontStyle.Bold);
            this.btnSelectCurve.Location = new System.Drawing.Point(335, 28);
            this.btnSelectCurve.Name = "btnSelectCurve";
            this.btnSelectCurve.Size = new System.Drawing.Size(70, 40);
            this.btnSelectCurve.TabIndex = 1;
            this.btnSelectCurve.Text = "\u25BA";
            this.btnSelectCurve.UseVisualStyleBackColor = true;
            this.btnSelectCurve.Click += new System.EventHandler(this.btnSelectCurve_Click);
            //
            // groupBoxSettings
            //
            this.groupBoxSettings.Controls.Add(this.lblGridSpacing);
            this.groupBoxSettings.Controls.Add(this.nudGridSpacing);
            this.groupBoxSettings.Controls.Add(this.lblNumLines);
            this.groupBoxSettings.Controls.Add(this.nudNumLines);
            this.groupBoxSettings.Controls.Add(this.btnBuild);
            this.groupBoxSettings.Font = new System.Drawing.Font("Tahoma", 11F, System.Drawing.FontStyle.Bold);
            this.groupBoxSettings.Location = new System.Drawing.Point(12, 94);
            this.groupBoxSettings.Name = "groupBoxSettings";
            this.groupBoxSettings.Size = new System.Drawing.Size(430, 155);
            this.groupBoxSettings.TabIndex = 1;
            this.groupBoxSettings.TabStop = false;
            this.groupBoxSettings.Text = "Settings";
            //
            // lblGridSpacing
            //
            this.lblGridSpacing.Font = new System.Drawing.Font("Tahoma", 12F);
            this.lblGridSpacing.Location = new System.Drawing.Point(10, 28);
            this.lblGridSpacing.Name = "lblGridSpacing";
            this.lblGridSpacing.Size = new System.Drawing.Size(200, 30);
            this.lblGridSpacing.Text = "Grid Spacing (m)";
            //
            // nudGridSpacing
            //
            this.nudGridSpacing.BackColor = System.Drawing.Color.White;
            this.nudGridSpacing.DecimalPlaces = 1;
            this.nudGridSpacing.Font = new System.Drawing.Font("Tahoma", 14.25F, System.Drawing.FontStyle.Bold);
            this.nudGridSpacing.Increment = new decimal(new int[] { 1, 0, 0, 65536 }); // 0.1
            this.nudGridSpacing.Location = new System.Drawing.Point(260, 28);
            this.nudGridSpacing.Maximum = new decimal(new int[] { 100, 0, 0, 0 });
            this.nudGridSpacing.Minimum = new decimal(new int[] { 1, 0, 0, 65536 }); // 0.1
            this.nudGridSpacing.Name = "nudGridSpacing";
            this.nudGridSpacing.ReadOnly = true;
            this.nudGridSpacing.Size = new System.Drawing.Size(150, 30);
            this.nudGridSpacing.TabIndex = 0;
            this.nudGridSpacing.Value = new decimal(new int[] { 48, 0, 0, 65536 }); // 4.8
            this.nudGridSpacing.Click += new System.EventHandler(this.nud_Click);
            //
            // lblNumLines
            //
            this.lblNumLines.Font = new System.Drawing.Font("Tahoma", 12F);
            this.lblNumLines.Location = new System.Drawing.Point(10, 68);
            this.lblNumLines.Name = "lblNumLines";
            this.lblNumLines.Size = new System.Drawing.Size(200, 30);
            this.lblNumLines.Text = "# Lines / Side";
            //
            // nudNumLines
            //
            this.nudNumLines.BackColor = System.Drawing.Color.White;
            this.nudNumLines.Font = new System.Drawing.Font("Tahoma", 14.25F, System.Drawing.FontStyle.Bold);
            this.nudNumLines.Location = new System.Drawing.Point(260, 68);
            this.nudNumLines.Maximum = new decimal(new int[] { 5000, 0, 0, 0 });
            this.nudNumLines.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.nudNumLines.Name = "nudNumLines";
            this.nudNumLines.ReadOnly = true;
            this.nudNumLines.Size = new System.Drawing.Size(150, 30);
            this.nudNumLines.TabIndex = 1;
            this.nudNumLines.Value = new decimal(new int[] { 100, 0, 0, 0 });
            this.nudNumLines.Click += new System.EventHandler(this.nud_Click);
            //
            // btnBuild
            //
            this.btnBuild.Font = new System.Drawing.Font("Tahoma", 12F, System.Drawing.FontStyle.Bold);
            this.btnBuild.Location = new System.Drawing.Point(120, 110);
            this.btnBuild.Name = "btnBuild";
            this.btnBuild.Size = new System.Drawing.Size(180, 36);
            this.btnBuild.TabIndex = 2;
            this.btnBuild.Text = "Build Lines";
            this.btnBuild.UseVisualStyleBackColor = true;
            this.btnBuild.Click += new System.EventHandler(this.btnBuild_Click);
            //
            // groupBoxShift
            //
            this.groupBoxShift.Controls.Add(this.btnShiftFwd);
            this.groupBoxShift.Controls.Add(this.btnShiftBack);
            this.groupBoxShift.Controls.Add(this.lblShift);
            this.groupBoxShift.Controls.Add(this.btnShiftSnap);
            this.groupBoxShift.Controls.Add(this.btnShiftZero);
            this.groupBoxShift.Font = new System.Drawing.Font("Tahoma", 11F, System.Drawing.FontStyle.Bold);
            this.groupBoxShift.Location = new System.Drawing.Point(12, 255);
            this.groupBoxShift.Name = "groupBoxShift";
            this.groupBoxShift.Size = new System.Drawing.Size(430, 110);
            this.groupBoxShift.TabIndex = 5;
            this.groupBoxShift.TabStop = false;
            this.groupBoxShift.Text = "Forward / Back Shift";
            //
            // btnShiftFwd
            //
            this.btnShiftFwd.BackColor = System.Drawing.Color.Transparent;
            this.btnShiftFwd.FlatAppearance.BorderColor = System.Drawing.Color.DimGray;
            this.btnShiftFwd.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnShiftFwd.Location = new System.Drawing.Point(10, 26);
            this.btnShiftFwd.Name = "btnShiftFwd";
            this.btnShiftFwd.Size = new System.Drawing.Size(76, 74);
            this.btnShiftFwd.TabIndex = 0;
            this.btnShiftFwd.UseVisualStyleBackColor = false;
            this.btnShiftFwd.Click += new System.EventHandler(this.btnShiftFwd_Click);
            //
            // btnShiftBack
            //
            this.btnShiftBack.BackColor = System.Drawing.Color.Transparent;
            this.btnShiftBack.FlatAppearance.BorderColor = System.Drawing.Color.DimGray;
            this.btnShiftBack.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnShiftBack.Location = new System.Drawing.Point(92, 26);
            this.btnShiftBack.Name = "btnShiftBack";
            this.btnShiftBack.Size = new System.Drawing.Size(76, 74);
            this.btnShiftBack.TabIndex = 1;
            this.btnShiftBack.UseVisualStyleBackColor = false;
            this.btnShiftBack.Click += new System.EventHandler(this.btnShiftBack_Click);
            //
            // lblShift
            //
            this.lblShift.Font = new System.Drawing.Font("Tahoma", 14F, System.Drawing.FontStyle.Bold);
            this.lblShift.Location = new System.Drawing.Point(172, 26);
            this.lblShift.Name = "lblShift";
            this.lblShift.Size = new System.Drawing.Size(84, 74);
            this.lblShift.Text = "0";
            this.lblShift.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // btnShiftSnap
            //
            this.btnShiftSnap.BackColor = System.Drawing.Color.Transparent;
            this.btnShiftSnap.FlatAppearance.BorderColor = System.Drawing.Color.DimGray;
            this.btnShiftSnap.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnShiftSnap.Location = new System.Drawing.Point(262, 26);
            this.btnShiftSnap.Name = "btnShiftSnap";
            this.btnShiftSnap.Size = new System.Drawing.Size(76, 74);
            this.btnShiftSnap.TabIndex = 2;
            this.btnShiftSnap.UseVisualStyleBackColor = false;
            this.btnShiftSnap.Click += new System.EventHandler(this.btnShiftSnap_Click);
            //
            // btnShiftZero
            //
            this.btnShiftZero.BackColor = System.Drawing.Color.Transparent;
            this.btnShiftZero.FlatAppearance.BorderColor = System.Drawing.Color.DimGray;
            this.btnShiftZero.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnShiftZero.Image = global::AgOpenGPS.Properties.Resources.SteerZero;
            this.btnShiftZero.Location = new System.Drawing.Point(344, 26);
            this.btnShiftZero.Name = "btnShiftZero";
            this.btnShiftZero.Size = new System.Drawing.Size(76, 74);
            this.btnShiftZero.TabIndex = 3;
            this.btnShiftZero.UseVisualStyleBackColor = false;
            this.btnShiftZero.Click += new System.EventHandler(this.btnShiftZero_Click);
            //
            // groupBoxPulse
            //
            this.groupBoxPulse.Controls.Add(this.btnSectionPulse);
            this.groupBoxPulse.Controls.Add(this.btnPulseUnit);
            this.groupBoxPulse.Controls.Add(this.lblPulseLength);
            this.groupBoxPulse.Controls.Add(this.nudPulseLength);
            this.groupBoxPulse.Font = new System.Drawing.Font("Tahoma", 11F, System.Drawing.FontStyle.Bold);
            this.groupBoxPulse.Location = new System.Drawing.Point(12, 371);
            this.groupBoxPulse.Name = "groupBoxPulse";
            this.groupBoxPulse.Size = new System.Drawing.Size(430, 120);
            this.groupBoxPulse.TabIndex = 6;
            this.groupBoxPulse.TabStop = false;
            this.groupBoxPulse.Text = "Section control at the lines";
            //
            // btnSectionPulse
            //
            this.btnSectionPulse.BackColor = System.Drawing.Color.LightGray;
            this.btnSectionPulse.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSectionPulse.Font = new System.Drawing.Font("Tahoma", 12F, System.Drawing.FontStyle.Bold);
            this.btnSectionPulse.Location = new System.Drawing.Point(10, 28);
            this.btnSectionPulse.Name = "btnSectionPulse";
            this.btnSectionPulse.Size = new System.Drawing.Size(120, 80);
            this.btnSectionPulse.TabIndex = 0;
            this.btnSectionPulse.Text = "OFF";
            this.btnSectionPulse.UseVisualStyleBackColor = false;
            this.btnSectionPulse.Click += new System.EventHandler(this.btnSectionPulse_Click);
            //
            // btnPulseUnit
            //
            this.btnPulseUnit.BackColor = System.Drawing.Color.WhiteSmoke;
            this.btnPulseUnit.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnPulseUnit.Font = new System.Drawing.Font("Tahoma", 11F, System.Drawing.FontStyle.Bold);
            this.btnPulseUnit.Location = new System.Drawing.Point(140, 28);
            this.btnPulseUnit.Name = "btnPulseUnit";
            this.btnPulseUnit.Size = new System.Drawing.Size(130, 80);
            this.btnPulseUnit.TabIndex = 1;
            this.btnPulseUnit.Text = "Time (s)";
            this.btnPulseUnit.UseVisualStyleBackColor = false;
            this.btnPulseUnit.Click += new System.EventHandler(this.btnPulseUnit_Click);
            //
            // lblPulseLength
            //
            this.lblPulseLength.Font = new System.Drawing.Font("Tahoma", 10F);
            this.lblPulseLength.Location = new System.Drawing.Point(280, 28);
            this.lblPulseLength.Name = "lblPulseLength";
            this.lblPulseLength.Size = new System.Drawing.Size(140, 34);
            this.lblPulseLength.Text = "On length";
            this.lblPulseLength.TextAlign = System.Drawing.ContentAlignment.BottomCenter;
            //
            // nudPulseLength
            //
            this.nudPulseLength.BackColor = System.Drawing.Color.White;
            this.nudPulseLength.DecimalPlaces = 2;
            this.nudPulseLength.Font = new System.Drawing.Font("Tahoma", 14.25F, System.Drawing.FontStyle.Bold);
            this.nudPulseLength.Increment = new decimal(new int[] { 5, 0, 0, 131072 }); // 0.05
            this.nudPulseLength.Location = new System.Drawing.Point(290, 70);
            this.nudPulseLength.Maximum = new decimal(new int[] { 30, 0, 0, 0 });
            this.nudPulseLength.Minimum = new decimal(new int[] { 5, 0, 0, 131072 }); // 0.05
            this.nudPulseLength.Name = "nudPulseLength";
            this.nudPulseLength.ReadOnly = true;
            this.nudPulseLength.Size = new System.Drawing.Size(120, 30);
            this.nudPulseLength.TabIndex = 2;
            this.nudPulseLength.Value = new decimal(new int[] { 5, 0, 0, 65536 }); // 0.5
            this.nudPulseLength.Click += new System.EventHandler(this.nud_Click);
            //
            // btnToggle
            //
            this.btnToggle.BackColor = System.Drawing.Color.WhiteSmoke;
            this.btnToggle.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnToggle.Font = new System.Drawing.Font("Tahoma", 11F, System.Drawing.FontStyle.Bold);
            this.btnToggle.ForeColor = System.Drawing.Color.Black;
            this.btnToggle.Image = global::AgOpenGPS.Properties.Resources.TracksInvisible;
            this.btnToggle.Location = new System.Drawing.Point(12, 501);
            this.btnToggle.Name = "btnToggle";
            this.btnToggle.Size = new System.Drawing.Size(100, 80);
            this.btnToggle.TabIndex = 2;
            this.btnToggle.UseVisualStyleBackColor = false;
            this.btnToggle.Click += new System.EventHandler(this.btnToggle_Click);
            //
            // btnAngleOutput
            //
            this.btnAngleOutput.BackColor = System.Drawing.Color.LightGray;
            this.btnAngleOutput.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnAngleOutput.Font = new System.Drawing.Font("Tahoma", 9F, System.Drawing.FontStyle.Bold);
            this.btnAngleOutput.Location = new System.Drawing.Point(120, 501);
            this.btnAngleOutput.Name = "btnAngleOutput";
            this.btnAngleOutput.Size = new System.Drawing.Size(160, 80);
            this.btnAngleOutput.TabIndex = 3;
            this.btnAngleOutput.Text = "Angle Output OFF";
            this.btnAngleOutput.UseVisualStyleBackColor = false;
            this.btnAngleOutput.Click += new System.EventHandler(this.btnAngleOutput_Click);
            //
            // bntOK
            //
            this.bntOK.BackColor = System.Drawing.Color.Transparent;
            this.bntOK.FlatAppearance.BorderSize = 0;
            this.bntOK.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.bntOK.Font = new System.Drawing.Font("Tahoma", 14.25F);
            this.bntOK.Image = global::AgOpenGPS.Properties.Resources.OK64;
            this.bntOK.Location = new System.Drawing.Point(340, 501);
            this.bntOK.Name = "bntOK";
            this.bntOK.Size = new System.Drawing.Size(100, 80);
            this.bntOK.TabIndex = 4;
            this.bntOK.TextAlign = System.Drawing.ContentAlignment.BottomCenter;
            this.bntOK.UseVisualStyleBackColor = false;
            this.bntOK.Click += new System.EventHandler(this.bntOK_Click);
            //
            // FormTreePlant
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.Gainsboro;
            this.ClientSize = new System.Drawing.Size(454, 593);
            this.ControlBox = false;
            this.Controls.Add(this.bntOK);
            this.Controls.Add(this.btnAngleOutput);
            this.Controls.Add(this.btnToggle);
            this.Controls.Add(this.groupBoxPulse);
            this.Controls.Add(this.groupBoxShift);
            this.Controls.Add(this.groupBoxSettings);
            this.Controls.Add(this.groupBoxRefLine);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.Name = "FormTreePlant";
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Tree Planting";
            this.Load += new System.EventHandler(this.FormTreePlant_Load);
            this.groupBoxRefLine.ResumeLayout(false);
            this.groupBoxSettings.ResumeLayout(false);
            this.groupBoxShift.ResumeLayout(false);
            this.groupBoxPulse.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.nudGridSpacing)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudNumLines)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudPulseLength)).EndInit();
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.GroupBox groupBoxRefLine;
        private System.Windows.Forms.Button btnSelectCurveBk;
        private System.Windows.Forms.Label lblCurveSelected;
        private System.Windows.Forms.Button btnSelectCurve;
        private System.Windows.Forms.GroupBox groupBoxSettings;
        private System.Windows.Forms.Label lblGridSpacing;
        private AgOpenGPS.NudlessNumericUpDown nudGridSpacing;
        private System.Windows.Forms.Label lblNumLines;
        private AgOpenGPS.NudlessNumericUpDown nudNumLines;
        private System.Windows.Forms.Button btnBuild;
        private System.Windows.Forms.Button btnToggle;
        private System.Windows.Forms.Button btnAngleOutput;
        private System.Windows.Forms.Button bntOK;
        private System.Windows.Forms.GroupBox groupBoxShift;
        private System.Windows.Forms.Button btnShiftFwd;
        private System.Windows.Forms.Button btnShiftBack;
        private System.Windows.Forms.Label lblShift;
        private System.Windows.Forms.Button btnShiftSnap;
        private System.Windows.Forms.Button btnShiftZero;
        private System.Windows.Forms.GroupBox groupBoxPulse;
        private System.Windows.Forms.Button btnSectionPulse;
        private System.Windows.Forms.Button btnPulseUnit;
        private System.Windows.Forms.Label lblPulseLength;
        private AgOpenGPS.NudlessNumericUpDown nudPulseLength;
    }
}
