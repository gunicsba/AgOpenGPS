using AgLibrary.Logging;
using AgOpenGPS.Properties;
using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AgOpenGPS
{
    //the detailed log of the steering, see CSteerLog. The columns are explained in docs/steering-log.md
    public partial class FormGPS
    {
        public bool isSteerLogOn = false;

        private CSteerLog steerLog;
        private string steerLogName = "";
        private bool isSteerLogOfField = false;

        //zipping and deleting in the background, one after the other
        private Task steerLogArchiving = Task.CompletedTask;

        //taken in UpdateFixPosition
        private vec2 steerLogFix = new vec2(0, 0);
        private long steerLogGuidanceFrom = 0, steerLogGuidanceTo = 0, steerLogSent = 0;

        //how long the log itself took in the last cycle
        private double steerLogTime = 0;

        //the last turn that was calculated
        private bool isSteerLogTurnManual = false, isSteerLogTurnLeft = false;

        private void MakeSteerLog()
        {
            steerLog = new CSteerLog(
                "cycle_ms", "guidance_ms", "until_sent_ms", "log_ms", "gps_interval_ms",
                "fix_e", "fix_n", "altitude", "fix_quality", "satellites", "hdop", "age_s",
                "speed_kmh", "avg_speed_kmh", "gps_heading", "imu_heading", "imu_offset", "roll", "pitch", "yaw_rate", "roll_shift_m",
                "heading", "reverse",
                "pivot_e", "pivot_n", "steer_e", "steer_n", "tank_e", "tank_n", "tank_heading", "tool_e", "tool_n", "tool_heading",
                "steer_on", "steer_switch", "work_switch", "free_drive", "uturn", "contour", "stanley",
                "track", "track_mode", "path", "same_way",
                "distance_mm", "heading_error", "look_ahead_m", "goal_e", "goal_n", "radius_m", "integral_m",
                "angle_wanted", "angle_sent", "status_sent", "dead_zone", "angle_actual", "pwm", "sensor",
                "sections", "section_mode");

            steerLog.WatchAll("Vehicle", typeof(VehicleSettings), () => VehicleSettings.Default);
            steerLog.WatchAll("Tool", typeof(ToolSettings), () => ToolSettings.Default);
            steerLog.WatchAll("Program", typeof(Settings), () => Settings.Default);
            steerLog.Watch("Profile", "vehicle", () => RegistrySettings.vehicleProfileName);
            steerLog.Watch("Profile", "tool", () => RegistrySettings.toolProfileName);

            //used at once when a slider is moved, the settings only follow when they are saved
            steerLog.Watch("Live", "goalPointLookAheadHold", () => vehicle.goalPointLookAheadHold);
            steerLog.Watch("Live", "goalPointLookAheadMult", () => vehicle.goalPointLookAheadMult);
            steerLog.Watch("Live", "goalPointAcquireFactor", () => vehicle.goalPointAcquireFactor);
            steerLog.Watch("Live", "uturnCompensation", () => vehicle.uturnCompensation);
            steerLog.Watch("Live", "purePursuitIntegralGain", () => vehicle.purePursuitIntegralGain);
            steerLog.Watch("Live", "stanleyDistanceErrorGain", () => vehicle.stanleyDistanceErrorGain);
            steerLog.Watch("Live", "stanleyHeadingErrorGain", () => vehicle.stanleyHeadingErrorGain);
            steerLog.Watch("Live", "stanleyIntegralGainAB", () => vehicle.stanleyIntegralGainAB);
            steerLog.Watch("Live", "maxSteerAngle", () => vehicle.maxSteerAngle);
            steerLog.Watch("Live", "deadZoneHeading", () => vehicle.deadZoneHeading);
            steerLog.Watch("Live", "deadZoneDelay", () => vehicle.deadZoneDelay);
            steerLog.Watch("Live", "sideHillCompFactor", () => gyd.sideHillCompFactor);
            steerLog.Watch("Live", "wheelbase", () => vehicle.VehicleConfig.Wheelbase);
            steerLog.Watch("Live", "rollZero", () => ahrs.rollZero);
            steerLog.Watch("Live", "module_gainProportional", () => p_252.pgn[p_252.gainProportional]);
            steerLog.Watch("Live", "module_highPWM", () => p_252.pgn[p_252.highPWM]);
            steerLog.Watch("Live", "module_lowPWM", () => p_252.pgn[p_252.lowPWM]);
            steerLog.Watch("Live", "module_minPWM", () => p_252.pgn[p_252.minPWM]);
            steerLog.Watch("Live", "module_countsPerDegree", () => p_252.pgn[p_252.countsPerDegree]);
            steerLog.Watch("Live", "module_wasOffset",
                () => (int)unchecked((short)((p_252.pgn[p_252.wasOffsetHi] << 8) + p_252.pgn[p_252.wasOffsetLo])));
            steerLog.Watch("Live", "module_ackerman", () => p_252.pgn[p_252.ackerman]);

            //then the real state of the sections comes from the implement, otherwise it is calculated with the delays
            steerLog.Watch("Live", "isobusSections", () => isobus.IsHeartbeatFresh && isobus.HasActiveClients);
        }

        /// <summary>
        /// At the end of every GPS cycle, all is calculated, sent and drawn
        /// </summary>
        /// <param name="cycleTime">milliseconds, as measured</param>
        private void LogSteerCycle(double cycleTime)
        {
            if (!isSteerLogOn)
            {
                if (steerLog != null && steerLog.IsOn) StopSteerLog();
                return;
            }

            long from = Stopwatch.GetTimestamp();

            if (string.IsNullOrEmpty(RegistrySettings.logsDirectory))
            {
                isSteerLogOn = false;
                return;
            }

            if (steerLog == null) MakeSteerLog();

            //a field is opened, it gets a log of its own. JobClose ends it
            if (steerLog.IsOn && isSteerLogOfField != isJobStarted) StopSteerLog();

            if (!steerLog.IsOn)
            {
                //the last one is being zipped
                if (isShuttingDown) return;

                isSteerLogOfField = isJobStarted;
                steerLogName = CSteerLogArchive.NewName(RegistrySettings.logsDirectory,
                    isJobStarted ? currentFieldDirectory : "", DateTime.Now);
                steerLog.Start(RegistrySettings.logsDirectory, steerLogName, Application.ProductVersion);
                Log.EventWriter("Steer log started: " + steerLog.CyclesFile);

                //calculated before the log began, and still to be driven
                if (yt.youTurnPhase == 10 || yt.isYouTurnTriggered) steerLog.AddTurn(isSteerLogTurnManual, isSteerLogTurnLeft, yt.ytList);
            }

            if (steerLog.Problem != "")
            {
                isSteerLogOn = false;
                Log.EventWriter("Steer log: " + steerLog.Problem);
                StopSteerLog();
                return;
            }

            const double noImuHeading = 99999, noRoll = 88888;
            double toMs = 1000.0 / Stopwatch.Frequency;

            steerLog.Add(cycleTime, 2);
            steerLog.Add((steerLogGuidanceTo - steerLogGuidanceFrom) * toMs, 3);
            steerLog.Add(steerLogSent * toMs, 2);
            steerLog.Add(steerLogTime, 3);
            steerLog.Add(timeSliceOfLastFix * 1000.0, 1);

            steerLog.Add(steerLogFix.easting, 3);
            steerLog.Add(steerLogFix.northing, 3);
            steerLog.Add(pn.altitude, 2);
            steerLog.Add(pn.fixQuality);
            steerLog.Add(pn.satellitesTracked);
            steerLog.Add(pn.hdop, 2);
            steerLog.Add(pn.age, 1);

            steerLog.Add(pn.speed, 2);
            steerLog.Add(avgSpeed, 2);
            steerLog.Add(glm.toDegrees(gpsHeading), 3);
            if (ahrs.imuHeading == noImuHeading) steerLog.AddNothing();
            else steerLog.Add(ahrs.imuHeading, 2);
            steerLog.Add(glm.toDegrees(imuGPS_Offset), 3);
            if (ahrs.imuRoll == noRoll) steerLog.AddNothing();
            else steerLog.Add(ahrs.imuRoll, 2);
            steerLog.Add(ahrs.imuPitch, 2);
            steerLog.Add(ahrs.imuYawRate, 2);
            steerLog.Add(rollCorrectionDistance, 3);

            steerLog.Add(glm.toDegrees(fixHeading), 3);
            steerLog.Add(isReverse);

            steerLog.Add(pivotAxlePos.easting, 3);
            steerLog.Add(pivotAxlePos.northing, 3);
            steerLog.Add(steerAxlePos.easting, 3);
            steerLog.Add(steerAxlePos.northing, 3);
            steerLog.Add(tankPos.easting, 3);
            steerLog.Add(tankPos.northing, 3);
            steerLog.Add(glm.toDegrees(tankPos.heading), 3);
            steerLog.Add(toolPos.easting, 3);
            steerLog.Add(toolPos.northing, 3);
            steerLog.Add(glm.toDegrees(toolPos.heading), 3);

            steerLog.Add(isBtnAutoSteerOn);
            steerLog.Add(mc.steerSwitchHigh);
            steerLog.Add(mc.workSwitchHigh);
            steerLog.Add(vehicle.isInFreeDriveMode);
            steerLog.Add(yt.isYouTurnTriggered);
            steerLog.Add(ct.isContourBtnOn);
            steerLog.Add(isStanleyUsed);

            LogSteerLine();

            steerLog.Add(guidanceLineSteerAngle * 0.01, 2);
            steerLog.Add(unchecked((short)((p_254.pgn[p_254.steerAngleHi] << 8) + p_254.pgn[p_254.steerAngleLo])) * 0.01, 2);
            steerLog.Add((int)p_254.pgn[p_254.status]);
            steerLog.Add(vehicle.isInDeadZone);
            steerLog.Add(mc.actualSteerAngleDegrees, 2);
            steerLog.Add(mc.pwmDisplay);
            steerLog.Add(mc.sensorData);

            steerLog.Add(SteerLogSections());
            steerLog.Add(manualBtnState == btnStates.On ? 2 : autoBtnState == btnStates.Auto ? 1 : 0);

            steerLog.EndCycle();
            steerLogTime = (Stopwatch.GetTimestamp() - from) * toMs;
        }

        /// <summary>
        /// The way of a turn is ready. Once for every calculation, also when steering is off
        /// </summary>
        /// <param name="isManual">started with the button on the screen</param>
        public void LogSteerTurn(bool isManual)
        {
            isSteerLogTurnManual = isManual;
            isSteerLogTurnLeft = yt.isTurnLeft;
            if (isSteerLogOn && steerLog != null) steerLog.AddTurn(isManual, yt.isTurnLeft, yt.ytList);
        }

        //a digit for every section from left to right: 1 is asked for, 2 is really on, 3 is both.
        //the letter keeps a spreadsheet from making a number of it
        private string SteerLogSections()
        {
            char[] text = new char[tool.numOfSections + 1];
            text[0] = 's';
            for (int j = 0; j < tool.numOfSections; j++)
                text[j + 1] = (char)('0' + (section[j].isSectionOn ? 1 : 0) + (section[j].isMappingOn ? 2 : 0));
            return new string(text);
        }

        /// <summary>
        /// The line that is followed and what guidance made of it
        /// </summary>
        private void LogSteerLine()
        {
            bool isTrack = !ct.isContourBtnOn && trk.gArr != null && trk.idx >= 0 && trk.idx < trk.gArr.Count;
            bool isAB = isTrack && trk.gArr[trk.idx].mode == TrackMode.AB;

            if (isTrack)
            {
                steerLog.Add(trk.idx);
                steerLog.Add((int)trk.gArr[trk.idx].mode);
                steerLog.Add(isAB ? ABLine.howManyPathsAway : curve.howManyPathsAway);
                steerLog.Add(isAB ? ABLine.isHeadingSameWay : curve.isHeadingSameWay);
            }
            else
            {
                for (int i = 0; i < 4; i++) steerLog.AddNothing();
            }

            //32000 is no line. In free drive the distance is an old one
            if ((!isTrack && !ct.isContourBtnOn) || vehicle.isInFreeDriveMode || lightbarDistance >= 32000)
            {
                for (int i = 0; i < 7; i++) steerLog.AddNothing();
                return;
            }

            steerLog.Add(lightbarDistance, 0);
            steerLog.Add(vehicle.modeActualHeadingError, 2);

            if (isStanleyUsed)
            {
                for (int i = 0; i < 4; i++) steerLog.AddNothing();
                steerLog.Add(ct.isContourBtnOn ? ct.inty : gyd.inty, 3);
                return;
            }

            vec2 goal = ct.isContourBtnOn ? ct.goalPointCT : (isAB ? ABLine.goalPointAB : curve.goalPointCu);
            steerLog.Add(vehicle.goalDistance, 2);
            steerLog.Add(goal.easting, 3);
            steerLog.Add(goal.northing, 3);
            steerLog.Add(ct.isContourBtnOn ? ct.ppRadiusCT : (isAB ? ABLine.ppRadiusAB : curve.ppRadiusCu), 1);
            steerLog.Add(ct.isContourBtnOn ? ct.inty : (isAB ? ABLine.inty : curve.inty), 3);
        }

        /// <summary>
        /// Close the files and zip them in the background. Also when the field or the program is closed
        /// </summary>
        private void StopSteerLog()
        {
            if (steerLog == null || !steerLog.IsOn) return;

            string directory = RegistrySettings.logsDirectory, name = steerLogName;
            Thread writer = steerLog.Finish();
            Log.EventWriter("Steer log stopped" + (steerLog.Lost > 0 ? ", lines lost: " + steerLog.Lost : ""));

            steerLogArchiving = ArchiveAfter(steerLogArchiving, () =>
            {
                writer.Join();
                return CSteerLogArchive.Zip(directory, name);
            });
        }

        /// <summary>
        /// At the start of the program: zip what a crash left behind, and keep the folder below its largest size
        /// </summary>
        private void CleanSteerLogs()
        {
            string directory = RegistrySettings.logsDirectory;
            if (string.IsNullOrEmpty(directory)) return;

            steerLogArchiving = ArchiveAfter(steerLogArchiving, () => CSteerLogArchive.ZipLeftovers(directory));
            steerLogArchiving = ArchiveAfter(steerLogArchiving, () => CSteerLogArchive.Limit(directory, CSteerLogArchive.MostBytes));
        }

        //begins and ends on the thread of the form, the event log can only be used there
        private static async Task ArchiveAfter(Task before, Func<string> work)
        {
            await before;
            string result = await Task.Run(() =>
            {
                //the steering goes first
                Thread.CurrentThread.Priority = ThreadPriority.BelowNormal;
                try { return work(); }
                finally { Thread.CurrentThread.Priority = ThreadPriority.Normal; }
            });
            if (result != "") Log.EventWriter(result);
        }

        /// <summary>
        /// Before the program ends, Windows may be shut down right after it.
        /// What is not ready in two minutes is done at the next start
        /// </summary>
        private async Task FinishSteerLog()
        {
            StopSteerLog();
            await Task.WhenAny(steerLogArchiving, Task.Delay(120000));
        }
    }
}
