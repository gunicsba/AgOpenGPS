using AgOpenGPS.Properties;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace AgOpenGPS
{
    /// <summary>
    /// The adaptive steering tab of the steer settings, built in code. See CSteerAssist for what the values do.
    /// </summary>
    public partial class FormSteer
    {
        private class AssistRow
        {
            public HScrollBar Bar;
            public Label Value;
            public double Scale;
            public string Unit;
            public Func<double> Get;
            public Action<double> Set;
        }

        private readonly List<AssistRow> assistRows = new List<AssistRow>();
        private CheckBox cboxAssistOn;
        private Label lblAssistStatus;
        private Button btnAutoTune, btnAutoTuneBack;

        //the settings before the last suggestion was applied
        private double[] beforeTune = null;
        private int lastTunePositions = -1;
        private bool isAssistLoading = false;

        private static string AssistText(string hungarian, string english)
        {
            return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "hu" ? hungarian : english;
        }

        //pages in the small window: a second row under the tabs that were already there
        private const int TabRowHeight = 32;
        private const int TabHeight = 40;
        private readonly List<TabPage> ownTabs = new List<TabPage>();
        private ImageList tabIcons;

        /// <summary>
        /// Room for a second row of tabs, with the same pictures a bit smaller
        /// </summary>
        private void MakeRoomForTabs()
        {
            tabIcons = new ImageList();
            tabIcons.ColorDepth = ColorDepth.Depth32Bit;
            tabIcons.ImageSize = new Size(54, 36);
            foreach (Image image in imageList1.Images)
            {
                Bitmap icon = new Bitmap(54, 36);
                using (Graphics g = Graphics.FromImage(icon))
                {
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    g.DrawImage(image, 0, 0, 54, 36);
                }
                tabIcons.Images.Add(icon);
            }
            tabControl1.ImageList = tabIcons;

            MaximumSize = new Size(MaximumSize.Width, MaximumSize.Height + TabRowHeight);
            MinimumSize = new Size(MinimumSize.Width, MinimumSize.Height + TabRowHeight);
            tabControl1.Height += TabRowHeight;
            panel1.Top += TabRowHeight;
            panel2.Top += TabRowHeight;
        }

        /// <summary>
        /// The own pages always come last. Needed again when the tabs change between Pure Pursuit and Stanley
        /// </summary>
        private void ArrangeTabs()
        {
            foreach (TabPage page in ownTabs) tabControl1.TabPages.Remove(page);
            foreach (TabPage page in ownTabs) tabControl1.TabPages.Add(page);
            tabControl1.ItemSize = new Size(tabControl1.ItemSize.Width, TabHeight);
        }

        //icon for a tab, the other tabs have pictures too
        private int AddTabIcon(string text, Brush color)
        {
            Bitmap icon = new Bitmap(54, 36);
            using (Graphics g = Graphics.FromImage(icon))
            using (Font iconFont = new Font("Tahoma", text.Length > 1 ? 17F : 21F, FontStyle.Bold, GraphicsUnit.Pixel))
            using (StringFormat format = new StringFormat())
            {
                format.Alignment = StringAlignment.Center;
                format.LineAlignment = StringAlignment.Center;
                format.FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.NoClip;
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.FillEllipse(color, 9, 0, 35, 35);
                g.DrawString(text, iconFont, Brushes.White, new RectangleF(9, 0, 36, 36), format);
            }
            tabIcons.Images.Add(icon);
            return tabIcons.Images.Count - 1;
        }

        //buttons on top, a few sliders, and the rest is for what is shown below
        private static void SetRows(TableLayoutPanel table, int sliders)
        {
            table.RowCount = sliders + 2;
            table.RowStyles.Clear();
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
            for (int i = 0; i < sliders; i++) table.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        }

        private void BuildAssistTab()
        {
            MakeRoomForTabs();

            TabPage tabAssist = new TabPage();
            tabAssist.Name = "tabAssist";
            tabAssist.BackColor = Color.LightGray;
            tabAssist.ImageIndex = AddTabIcon("A+", Brushes.DarkGreen);
            tabAssist.Font = new Font("Tahoma", 10F, FontStyle.Regular, GraphicsUnit.Point);

            TableLayoutPanel table = new TableLayoutPanel();
            table.Dock = DockStyle.Fill;
            table.ColumnCount = 3;
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16F));

            cboxAssistOn = new CheckBox();
            cboxAssistOn.Appearance = Appearance.Button;
            cboxAssistOn.Dock = DockStyle.Fill;
            cboxAssistOn.TextAlign = ContentAlignment.MiddleCenter;
            cboxAssistOn.CheckedChanged += cboxAssistOn_CheckedChanged;
            table.Controls.Add(cboxAssistOn, 0, 0);

            btnAutoTune = new Button();
            btnAutoTune.Dock = DockStyle.Fill;
            btnAutoTune.BackColor = Color.WhiteSmoke;
            btnAutoTune.Click += btnAutoTune_Click;
            table.Controls.Add(btnAutoTune, 1, 0);

            btnAutoTuneBack = new Button();
            btnAutoTuneBack.Dock = DockStyle.Fill;
            btnAutoTuneBack.BackColor = Color.WhiteSmoke;
            btnAutoTuneBack.Font = new Font("Tahoma", 9F, FontStyle.Regular, GraphicsUnit.Point);
            btnAutoTuneBack.Click += btnAutoTuneBack_Click;
            table.Controls.Add(btnAutoTuneBack, 2, 0);

            VehicleSettings V() => Properties.VehicleSettings.Default;

            AddAssistRow(table, AssistText("Korrekció ereje", "Correction level"), 0, 150, 1, "%",
                () => V().setAssist_level, v => V().setAssist_level = v);
            AddAssistRow(table, AssistText("Nyugodt visszatérés", "Calm return"), 10, 50, 0.1, "",
                () => V().setAssist_calmHold, v => V().setAssist_calmHold = v);
            AddAssistRow(table, AssistText("Tartós eltérés", "Lasting offset"), 0, 200, 1, "%",
                () => V().setAssist_pullGain, v => V().setAssist_pullGain = v);

            lblAssistStatus = new Label();
            lblAssistStatus.Dock = DockStyle.Fill;
            lblAssistStatus.TextAlign = ContentAlignment.TopLeft;
            lblAssistStatus.Padding = new Padding(0, 8, 0, 0);
            table.Controls.Add(lblAssistStatus, 0, 4);
            table.SetColumnSpan(lblAssistStatus, 3);
            SetRows(table, 3);

            tabAssist.Controls.Add(table);
            ownTabs.Add(tabAssist);

            BuildToolTab();
            BuildTurnTab();
        }

        private void AddAssistRow(TableLayoutPanel table, string text, int min, int max, double scale, string unit,
            Func<double> get, Action<double> set, int rowIndex = 0)
        {
            if (rowIndex == 0) rowIndex = assistRows.Count + 1;

            Label name = new Label();
            name.Text = text;
            name.Dock = DockStyle.Fill;
            name.TextAlign = ContentAlignment.MiddleLeft;

            AssistRow row = new AssistRow();
            row.Scale = scale;
            row.Unit = unit;
            row.Get = get;
            row.Set = set;

            row.Bar = new HScrollBar();
            row.Bar.Minimum = min;
            row.Bar.Maximum = max;
            row.Bar.SmallChange = 1;
            row.Bar.LargeChange = 1;
            row.Bar.Dock = DockStyle.Fill;
            row.Bar.Margin = new Padding(2, 4, 2, 4);

            row.Value = new Label();
            row.Value.Dock = DockStyle.Fill;
            row.Value.TextAlign = ContentAlignment.MiddleCenter;

            row.Bar.ValueChanged += (sender, e) =>
            {
                if (!isAssistLoading) row.Set(row.Bar.Value * row.Scale);
                ShowAssistValue(row);
            };

            assistRows.Add(row);
            table.Controls.Add(name, 0, rowIndex);
            table.Controls.Add(row.Bar, 1, rowIndex);
            table.Controls.Add(row.Value, 2, rowIndex);
        }

        private static void ShowAssistValue(AssistRow row)
        {
            string format = row.Scale >= 1 ? "N0" : (row.Scale >= 0.1 ? "N1" : "N2");
            row.Value.Text = (row.Bar.Value * row.Scale).ToString(format) + row.Unit;
            //all to the left is the normal guidance. The turn has its own meaning of 0
            if (row.Bar.Value == row.Bar.Minimum && row.Unit != " m") row.Value.Text = AssistText("ALAP", "NORMAL");
        }

        private void LoadAssistTab()
        {
            isAssistLoading = true;

            foreach (AssistRow row in assistRows)
            {
                int value = (int)Math.Round(row.Get() / row.Scale);
                row.Bar.Value = Math.Max(row.Bar.Minimum, Math.Min(row.Bar.Maximum, value));
                ShowAssistValue(row);
            }

            cboxAssistOn.Checked = Properties.VehicleSettings.Default.setAssist_isOn;
            ShowAssistOn();
            LoadToolGuideOn();
            ShowHalfTurnOn();

            isAssistLoading = false;
        }

        private void cboxAssistOn_CheckedChanged(object sender, EventArgs e)
        {
            if (!isAssistLoading) Properties.VehicleSettings.Default.setAssist_isOn = cboxAssistOn.Checked;
            ShowAssistOn();
        }

        private void ShowAssistOn()
        {
            cboxAssistOn.Text = cboxAssistOn.Checked
                ? AssistText("Adaptív: BE", "Adaptive: ON")
                : AssistText("Adaptív: KI", "Adaptive: OFF");
            cboxAssistOn.BackColor = cboxAssistOn.Checked ? Color.LightGreen : Color.WhiteSmoke;
        }

        #region Auto tune

        private void btnAutoTune_Click(object sender, EventArgs e)
        {
            CSteerAutoTune tune = mf.steerAutoTune;

            if (tune.state == CSteerAutoTune.StateMeasuring) tune.Cancel();
            else if (tune.state == CSteerAutoTune.StateReady)
            {
                beforeTune = (double[])tune.now.Clone();
                SetTuneValues(tune.next);
                tune.Applied();
            }
            else
            {
                if (!Properties.VehicleSettings.Default.setAssist_isOn)
                {
                    mf.TimedMessageBox(3000, AssistText("Automata hangolás", "Auto tune"),
                        AssistText("Előbb kapcsold be az adaptív kormányzást", "Turn adaptive steering on first"));
                    return;
                }

                tune.Start(GetTuneValues(), !mf.isStanleyUsed);
            }

            UpdateAssistStatus();
        }

        private void btnAutoTuneBack_Click(object sender, EventArgs e)
        {
            CSteerAutoTune tune = mf.steerAutoTune;

            //ready: do not use the suggestion. Otherwise: undo the last one
            if (tune.state == CSteerAutoTune.StateReady) tune.Cancel();
            else if (tune.state == CSteerAutoTune.StateIdle && beforeTune != null)
            {
                SetTuneValues(beforeTune);
                beforeTune = null;
            }

            UpdateAssistStatus();
        }

        private double[] GetTuneValues()
        {
            VehicleSettings vs = Properties.VehicleSettings.Default;
            double[] values = new double[CSteerAutoTune.ValueCount];
            values[CSteerAutoTune.Strength] = vs.setAssist_steerStrength;
            values[CSteerAutoTune.Inertia] = vs.setAssist_inertiaGain;
            values[CSteerAutoTune.Growth] = vs.setAssist_growthGain;
            values[CSteerAutoTune.Hold] = hsbarHoldLookAhead.Value * 0.1;
            values[CSteerAutoTune.SpeedFactor] = hsbarLookAheadMult.Value * 0.1;
            values[CSteerAutoTune.Acquire] = hsbarAcquireFactor.Value * 0.01;
            values[CSteerAutoTune.GainP] = hsbarProportionalGain.Value;
            values[CSteerAutoTune.MinPwm] = hsbarMinPWM.Value;
            values[CSteerAutoTune.MaxPwm] = hsbarHighSteerPWM.Value;
            values[CSteerAutoTune.SlopeShift] = 0;
            return values;
        }

        private static void SetTuneBar(HScrollBar bar, double value)
        {
            //the bars send to the module and update their own label when the value really changes
            bar.Value = Math.Max(bar.Minimum, Math.Min(bar.Maximum, (int)Math.Round(value)));
        }

        private void SetTuneValues(double[] values)
        {
            VehicleSettings vs = Properties.VehicleSettings.Default;
            vs.setAssist_steerStrength = values[CSteerAutoTune.Strength];
            vs.setAssist_inertiaGain = values[CSteerAutoTune.Inertia];
            vs.setAssist_growthGain = values[CSteerAutoTune.Growth];
            LoadAssistTab();

            //the normal steer settings, the same bars as when set by hand
            SetTuneBar(hsbarHoldLookAhead, values[CSteerAutoTune.Hold] * 10);
            SetTuneBar(hsbarLookAheadMult, values[CSteerAutoTune.SpeedFactor] * 10);
            SetTuneBar(hsbarAcquireFactor, values[CSteerAutoTune.Acquire] * 100);
            SetTuneBar(hsbarProportionalGain, values[CSteerAutoTune.GainP]);
            SetTuneBar(hsbarMinPWM, values[CSteerAutoTune.MinPwm]);
            SetTuneBar(hsbarHighSteerPWM, values[CSteerAutoTune.MaxPwm]);

            Properties.ToolSettings.Default.setVehicle_goalPointLookAheadHold = mf.vehicle.goalPointLookAheadHold;
            Properties.ToolSettings.Default.setVehicle_goalPointLookAheadMult = mf.vehicle.goalPointLookAheadMult;
            Properties.ToolSettings.Default.setVehicle_goalPointAcquireFactor = mf.vehicle.goalPointAcquireFactor;
            vs.setAS_Kp = unchecked((byte)hsbarProportionalGain.Value);
            vs.setAS_minSteerPWM = unchecked((byte)hsbarMinPWM.Value);
            vs.setAS_highSteerPWM = unchecked((byte)hsbarHighSteerPWM.Value);
            vs.setAS_lowSteerPWM = unchecked((byte)(hsbarHighSteerPWM.Value / 3));

            if (!mf.isEasyDriveMode)
            {
                Properties.VehicleSettings.Default.Save();
                Properties.ToolSettings.Default.Save();
            }
        }

        private static string WaitText(int reason)
        {
            switch (reason)
            {
                case CSteerAutoTune.WaitSteerOff:
                    return AssistText("Áll: kapcsold be a robotkormányt", "Waiting: turn auto steer on");
                case CSteerAutoTune.WaitReverse:
                    return AssistText("Áll: tolatás", "Waiting: reversing");
                case CSteerAutoTune.WaitNoLine:
                    return AssistText("Áll: nincs vezetővonal", "Waiting: no guidance line");
                case CSteerAutoTune.WaitTurn:
                    return AssistText("Áll: forduló", "Waiting: turning");
                case CSteerAutoTune.WaitCorner:
                    return AssistText("Áll: kanyar", "Waiting: corner");
                case CSteerAutoTune.WaitSlow:
                    return AssistText("Áll: 2 km/h alatti sebesség", "Waiting: slower than 2 km/h");
                case CSteerAutoTune.WaitFar:
                    return AssistText("Áll: 80 cm-nél messzebb a vonaltól", "Waiting: more than 80 cm from the line");
                case CSteerAutoTune.WaitOtherMode:
                    return AssistText("Áll: más vezetési mód aktív", "Waiting: other steer mode");
                default:
                    return AssistText("Mér...", "Measuring...");
            }
        }

        private string TuneChange(string name, int index, string format)
        {
            double from = mf.steerAutoTune.now[index];
            double to = mf.steerAutoTune.next[index];
            return Math.Abs(from - to) < 0.005 ? "" : name + " " + from.ToString(format) + "\u2192" + to.ToString(format) + "  ";
        }

        private string TuneResultText()
        {
            CSteerAutoTune tune = mf.steerAutoTune;
            string text;

            switch (tune.result)
            {
                case CSteerAutoTune.ResultGood:
                    text = AssistText("Jó, nem kell állítani.", "Good, no change needed.");
                    break;
                case CSteerAutoTune.ResultStronger:
                    text = AssistText("Erősebb kormányzás kell.", "Needs stronger steering.");
                    break;
                case CSteerAutoTune.ResultSwinging:
                    text = AssistText("Leng, vissza kell venni.", "Swinging, take it back.");
                    break;
                case CSteerAutoTune.ResultGainSlow:
                    text = AssistText("A kerék lassan követi a kért szöget.", "The wheels follow the asked angle slowly.");
                    break;
                case CSteerAutoTune.ResultGainStuck:
                    text = AssistText("A kerék kis eltérésnél nem mozdul.", "The wheels do not move for small errors.");
                    break;
                case CSteerAutoTune.ResultGainHunting:
                    text = AssistText("A kerék remeg a kért szög körül.", "The wheels hunt around the asked angle.");
                    break;
                case CSteerAutoTune.ResultLookAhead:
                    text = AssistText("Előretekintést próbál.", "Tries the look ahead.");
                    break;
                case CSteerAutoTune.ResultAcquire:
                    text = AssistText("Ráálláskor túllendül.", "Overshoots when coming to the line.");
                    break;
                case CSteerAutoTune.ResultSlowHydraulics:
                    text = AssistText("Lassú a hidraulika, ennél a sebességnél ennyi lehetséges.", "Slow hydraulics, this is the limit at this speed.");
                    break;
                case CSteerAutoTune.ResultWorseThanBefore:
                    text = AssistText("Rosszabb lett, vissza a jobbra.", "It got worse, go back.");
                    break;
                case CSteerAutoTune.ResultTooRough:
                    text = AssistText("Lekerült a vonalról, menj lassabban.", "Pushed off the line, drive slower.");
                    break;
                default:
                    text = AssistText("Ez a legjobb, amit talált.", "This is the best found.");
                    break;
            }

            text += AssistText("  Hiba ", "  Error ") + tune.errorCm.ToString("N1") + " cm";
            if (tune.isDelayKnown) text += AssistText("  Késés ", "  Delay ") + tune.steerDelay.ToString("N1") + " s";
            text += Environment.NewLine;

            text += TuneChange(AssistText("Erő", "Strength"), CSteerAutoTune.Strength, "N0");
            text += TuneChange(AssistText("Tehetetlenség", "Inertia"), CSteerAutoTune.Inertia, "N0");
            text += TuneChange(AssistText("Növekvő hiba", "Growing error"), CSteerAutoTune.Growth, "N0");
            text += TuneChange(AssistText("Tartás", "Hold"), CSteerAutoTune.Hold, "N1");
            text += TuneChange(AssistText("Sebességtényező", "Speed factor"), CSteerAutoTune.SpeedFactor, "N1");
            text += TuneChange(AssistText("Ráállási tényező", "Acquire factor"), CSteerAutoTune.Acquire, "N2");
            text += TuneChange(AssistText("P-erősítés", "P gain"), CSteerAutoTune.GainP, "N0");
            text += TuneChange(AssistText("Min. PWM", "Min PWM"), CSteerAutoTune.MinPwm, "N0");
            text += TuneChange(AssistText("Max. PWM", "Max PWM"), CSteerAutoTune.MaxPwm, "N0");
            return text;
        }

        #endregion

        private void UpdateAssistStatus()
        {
            UpdateToolGuideStatus();

            CSteerAutoTune tune = mf.steerAutoTune;
            bool isReady = tune.state == CSteerAutoTune.StateReady;
            bool isMeasuring = tune.state == CSteerAutoTune.StateMeasuring;

            btnAutoTune.Text = isReady ? AssistText("Alkalmaz", "Apply")
                : (isMeasuring ? AssistText("Mérés leállítása", "Stop measuring") : AssistText("Automata hangolás", "Auto tune"));
            btnAutoTune.BackColor = isReady ? Color.LightGreen : (isMeasuring ? Color.Khaki : Color.WhiteSmoke);
            btnAutoTuneBack.Text = isReady ? AssistText("Elvet", "Discard") : AssistText("Vissza", "Undo");
            btnAutoTuneBack.Enabled = isReady || (!isMeasuring && beforeTune != null);

            if (isReady)
            {
                lblAssistStatus.Text = TuneResultText();
                return;
            }

            if (isMeasuring)
            {
                lblAssistStatus.Text = AssistText("Mérés a vonalon: ", "Measuring on the line: ") + tune.seconds.ToString("N0")
                    + " / " + CSteerAutoTune.NeededSeconds.ToString("N0") + " s" + Environment.NewLine
                    + (tune.positions == lastTunePositions
                        ? AssistText("Áll: nincs GPS pozíció", "Waiting: no gps position") : WaitText(tune.waitingFor));
                lastTunePositions = tune.positions;
                return;
            }

            CSteerAssist assist = mf.steerAssist;

            lblAssistStatus.Text = AssistText("Korrekció most: ", "Correction now: ") + assist.totalCorrection.ToString("N1") + "\u00B0"
                + Environment.NewLine
                + AssistText("IMU irányhiba: ", "IMU heading error: ") + mf.courseCheck.error.ToString("N1") + "\u00B0"
                + Environment.NewLine
                + (assist.flat < 1 ? AssistText("Domboldal: csak a hirtelen eltérést csillapítja", "Side slope: only damps sudden errors")
                    : AssistText("Sík terület: teljes korrekció", "Flat ground: full correction"))
                + (assist.authority < 0.9 ? Environment.NewLine + AssistText("Lengést érzett, visszavett", "Felt a swing, took it back") : "");
        }

        private static void ResetAssistSettings()
        {
            VehicleSettings vs = Properties.VehicleSettings.Default;
            vs.setAssist_isOn = false;
            vs.setAssist_level = 100;
            vs.setAssist_learnGain = 100;
            vs.setAssist_growthGain = 50;
            vs.setAssist_inertiaGain = 60;
            vs.setAssist_driftGain = 0;
            vs.setAssist_steerStrength = 120;
            vs.setAssist_pullGain = 100;
            vs.setAssist_calmHold = 3.0;
            Properties.ToolSettings.Default.setAssist_slopeShift = 0;
            ResetToolGuideSettings();
            ResetHalfTurnSettings();
            vs.setAssist_maxCorrection = 6;
        }
    }
}
