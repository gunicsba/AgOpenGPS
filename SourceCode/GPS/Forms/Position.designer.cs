//Please, if you use this, share the improvements

using AgLibrary.Logging;
using AgOpenGPS.Core.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AgOpenGPS
{
    public partial class FormGPS
    {
        //very first fix to setup grid etc
        public bool isFirstFixPositionSet = false, isGPSPositionInitialized = false, isFirstHeadingSet = false,
            isReverse = false, isSteerInReverse = true, isSuperSlow = false;

        // Sticky lock: once SIM is disabled in this session (either by live fix arriving or by user),
        // it can never be re-enabled until the app is restarted. Sim uit = Sim uit.
        public bool isSimDisabledLocked = false;
        public double startGPSHeading = 0;

        //string to record fixes for elevation maps
        public StringBuilder sbGrid = new StringBuilder();

        // autosteer variables for sending serial
        public short guidanceLineDistanceOff, guidanceLineSteerAngle;

        //steer angle as calculated by guidance, before the adaptive correction
        public short guidanceLineSteerAngleRaw;
        private bool isSteerAngleCorrected = false;
        public double avGuidanceSteerAngle;

        // tree planting mode
        public bool isTreePlantModeOn;
        public bool isTreePlantAngleOutputOn;

        public short errorAngVel;
        public double setAngVel, actAngVel;
        public bool isConstantContourOn;

        //guidance line look ahead
        public double guidanceLookAheadTime = 2;
        public vec2 guidanceLookPos = new vec2(0, 0);
        public double dualReverseDetectionDistance;

        //for heading or Atan2 as camera
        public string headingFromSource, headingFromSourceBak;

        public vec3 pivotAxlePos = new vec3(0, 0, 0);
        public vec3 steerAxlePos = new vec3(0, 0, 0);
        public vec3 toolPivotPos = new vec3(0, 0, 0);
        public vec3 toolPos = new vec3(0, 0, 0);
        public vec3 tankPos = new vec3(0, 0, 0);
        public vec2 hitchPos = new vec2(0, 0);

        //history
        public vec2 prevFix = new vec2(0, 0);
        public vec2 prevJumpFix = new vec2(0, 0);
        public vec2 prevDistFix = new vec2(0, 0);
        public vec2 lastReverseFix = new vec2(0, 0);

        //headings
        public double camHeading = 0.0, smoothCamHeading = 0, gpsHeading = 10.0, prevGPSHeading = 0.0;

        //storage for the cos and sin of heading
        public double cosSectionHeading = 1.0, sinSectionHeading = 0.0;

        //how far travelled since last section was added, section points
        double sectionTriggerDistance = 0, contourTriggerDistance = 0, sectionTriggerStepDistance = 0, gridTriggerDistance = 0;

        public vec2 prevSectionPos = new vec2(0, 0);
        public vec2 prevContourPos = new vec2(0, 0);
        public vec2 prevGridPos = new vec2(0, 0);
        public int patchCounter = 0;

        private double smoothedVtgHeading;
        private bool isVtgHeadingSmoothed;

        /// <summary>
        /// The heading filter setting is how much of the previous heading we keep: 0 uses the new heading as it is,
        /// 0.3 is 30% previous and 70% new. Done the shortest way around the circle so 359 and 1 average to 0.
        /// </summary>
        private double SmoothVtgHeading(double newHeading)
        {
            double keepOld = Properties.VehicleSettings.Default.setGPS_headingFilter;

            if (keepOld > 0 && isVtgHeadingSmoothed)
            {
                double delta = newHeading - smoothedVtgHeading;
                if (delta > Math.PI) delta -= glm.twoPI;
                else if (delta < -Math.PI) delta += glm.twoPI;

                newHeading = smoothedVtgHeading + (delta * (1.0 - keepOld));
                if (newHeading >= glm.twoPI) newHeading -= glm.twoPI;
                else if (newHeading < 0) newHeading += glm.twoPI;
            }

            smoothedVtgHeading = newHeading;
            isVtgHeadingSmoothed = true;
            return newHeading;
        }

        public vec2 prevBoundaryPos = new vec2(0, 0);

        //Everything is so wonky at the start
        int startCounter = 0;

        //individual points for the flags in a list
        public List<CFlag> flagPts = new List<CFlag>();

        //tally counters for display
        //public double totalSquareMetersWorked = 0, totalUserSquareMeters = 0, userSquareMetersAlarm = 0;

        public double avgSpeed, previousSpeed;//for average speed
        public int crossTrackError;

        //youturn
        public double distancePivotToTurnLine = -2222;
        public double distanceToolToTurnLine = -2222;

        //the value to fill in you turn progress bar
        public int youTurnProgressBar = 0;

        //IMU 
        public double rollCorrectionDistance = 0;
        public double imuGPS_Offset, imuCorrected;

        //step position - slow speed spinner killer
        private int currentStepFix = 0;
        private const int totalFixSteps = 10;
        public vecFix2Fix[] stepFixPts = new vecFix2Fix[totalFixSteps];
        public double distanceCurrentStepFix = 0, distanceCurrentStepFixDisplay = 0, minHeadingStepDist = 1, startSpeed = 0.5;
        public double fixToFixHeadingDistance = 0, gpsMinimumStepDistance = 0.05;
        private bool hasBeenFirstHeadingSet = false;

        public bool isChangingDirection, isReverseWithIMU;

        private double nowHz = 0, filteredDelta = 0, delta = 0;

        public bool isRTK_AlarmOn, isRTK_KillAutosteer;
        private DateTime RTKBackSinceUtc = DateTime.MinValue;
        private const int RTK_RECOVER_DEBOUNCE_MS = 1000;

        public double headlandDistanceDelta = 0, boundaryDistanceDelta = 0;

        public vec2 lastGPS = new vec2(0, 0);

        public double uncorrectedEastingGraph = 0;
        public double correctionDistanceGraph = 0;

        double frameTimeRough = 3;
        public double timeSliceOfLastFix = 0;

        public bool isMaxAngularVelocity = false;

        public int minSteerSpeedTimer = 0;

        //public vec2 jumpFix = new vec2(0, 0);
        //public double jumpDistance = 0, jumpDistanceMax;
        //public double jumpDistanceAlarm = 20;
        //public int jumpCounter = 0;

        public double camSmoothFactor = ((double)(Properties.Settings.Default.setDisplay_camSmooth) * 0.004) + 0.2;

        /// <summary>
        /// Find out how far beside the line the vehicle has to drive for the implement.
        /// </summary>
        private void UpdateToolGuide()
        {
            Properties.ToolSettings settings = Properties.ToolSettings.Default;
            double dt = timeSliceOfLastFix;
            double speed = Math.Abs(avgSpeed) / 3.6;

            //the place beside the line on a side slope is left to the normal guidance
            steerAssist.slopeShift = 0;
            steerAssist.SetRoll(ahrs.imuRoll == 88888 ? 0 : ahrs.imuRoll, dt);
            UpdateToolSlip(speed, dt);

            bool isTrack = !ct.isContourBtnOn && trk.gArr != null && trk.idx >= 0 && trk.idx < trk.gArr.Count;

            //straight AB lines have their own switch, curves and boundaries do not depend on it
            //contour has no implement guidance at all
            bool isOn = isTrack && (trk.gArr[trk.idx].mode == TrackMode.AB
                ? settings.setToolGuide_isOnAB : settings.setToolGuide_isOn);

            //the lowest value of the sliders is normal guidance, from there on it gets stronger little by little
            toolWeight = isOn ? Math.Min(1.0, settings.setToolGuide_holdOff * 0.01) * Math.Min(1.0, settings.setToolGuide_maxShift / 0.2) : 0;
            if (toolWeight < 0.005) isOn = false;

            //only while it comes to the line, for every line. A mounted implement goes there together with the vehicle
            //on curves only together with the implement guidance
            bool isApproachOn = settings.setApproach_isOn && settings.setApproach_past > 0.005 && tool.isToolTrailing && isTrack
                && (isOn || trk.gArr[trk.idx].mode == TrackMode.AB);
            isImplementSteering = isOn || isApproachOn;
            if (!isOn)
            {
                //switched off or another line in the middle of a corner: never go on with the wheels at the limit
                toolPilot.Stop();
                cornerTurn.Stop();
                cornerReturn = 0;
            }
            if (!isImplementSteering) toolGuide.Off(speed, Math.Min(dt, 0.5));
            curveAmount = isTrack && trk.gArr[trk.idx].mode != TrackMode.AB ? GetCurveAmount() : 0;
            toolGuide.isApproach = false;

            if ((!isOn && !isApproachOn && !settings.setToolGuide_isShown) || !isTrack || isReverse || yt.isYouTurnTriggered || dt > 0.5
                || recPath.isDrivingRecordedPath || recPath.isFollowingDubinsToPath
                || (isTreePlantModeOn && isTreePlantAngleOutputOn))
            {
                toolGuide.isMeasured = false;
                toolGuide.Release(speed, Math.Min(dt, 0.5));
                toolApproach.Arm();
                cornerTurn.Stop();
                cornerReturn = 0;
                toolPilot.Stop();
                return;
            }

            //trailing lengths are stored negative, behind the hitch point
            double hitch = -tool.GetHitchLengthFromVehiclePivot();
            double trail = tool.isToolTrailing ? Math.Abs(tool.trailingHitchLength) : 0;
            double tank = tool.isToolTrailing && tool.isToolTBT ? Math.Abs(tool.tankTrailingHitchLength) : 0;
            double behindAxle = tool.isToolTrailing ? tool.trailingToolToPivotLength : 0;

            toolGuide.holdOff = settings.setToolGuide_holdOff;
            toolGuide.lead = settings.setToolGuide_lead;
            toolGuide.maxShift = settings.setToolGuide_maxShift;

            toolGuide.ClearLine();
            if (trk.gArr[trk.idx].mode == TrackMode.AB)
            {
                vec3 from = ABLine.isHeadingSameWay ? ABLine.currentLinePtA : ABLine.currentLinePtB;
                vec3 to = ABLine.isHeadingSameWay ? ABLine.currentLinePtB : ABLine.currentLinePtA;
                toolGuide.AddPoint(from.easting, from.northing);
                toolGuide.AddPoint(to.easting, to.northing);
            }
            else AddCurveToToolGuide(Math.Abs(hitch) + trail + tank + Math.Max(0, behindAxle) + 15.0);

            if (isOn)
            {
                //all of the implement guidance, also the way to the line
                toolApproach.Arm();
                UpdateToolPilot(settings, hitch, tank, trail, behindAxle, speed, dt);
                return;
            }

            //once after steering is switched on, after a turn or for another line
            //the way is made for the place of the implement, so that has to be known first
            if (!isApproachOn || !isBtnAutoSteerOn || vehicle.isInFreeDriveMode || (toolKnown < 0.6 && !toolApproach.isActive)) toolApproach.Arm();
            else if (toolGuide.Measure(pivotAxlePos.easting, pivotAxlePos.northing, toolPos.easting, toolPos.northing,
                hitch + trail + tank + behindAxle))
            {
                bool wasApproach = toolApproach.isActive;
                double wheelbase = vehicle.VehicleConfig.Wheelbase;
                double ahead = isStanleyUsed ? 4.0 : vehicle.CalmDistance;
                toolApproach.maxPast = settings.setApproach_past;
                toolApproach.maxAngle = settings.setApproach_maxAngle;
                toolApproach.isToolOnLine = isOn;
                toolApproach.behindAxle = behindAxle;
                toolApproach.Update(toolGuide, pivotAxlePos.easting, pivotAxlePos.northing, fixHeading,
                    toolPos.easting, toolPos.northing, hitch, mc.actualSteerAngleDegrees, wheelbase, vehicle.maxSteerAngle,
                    ahead, speed, dt);

                //begin or end, the path of the vehicle is a new one
                if (wasApproach != toolApproach.isActive)
                {
                    toolGuide.Release(speed, dt);
                    if (wasApproach) toolGuide.Engage();
                }

                if (toolApproach.isActive)
                {
                    //the real distances are for the screen
                    double vehicleDistance = toolGuide.vehicleDistance;
                    double toolDistance = toolGuide.toolDistance;

                    //the way is already made for the vehicle, so there is no implement to think of
                    toolApproach.Replace(toolGuide);
                    toolGuide.isApproach = true;
                    toolGuide.slip = 0;
                    toolGuide.holdOff = 100;
                    toolGuide.lead = 0;
                    toolGuide.maxShift = 0.5;
                    toolGuide.steerTime = timerSim.Enabled ? 0.1 : 0.4;
                    toolGuide.Update(pivotAxlePos.easting, pivotAxlePos.northing, fixHeading,
                        pivotAxlePos.easting, pivotAxlePos.northing, 0, 0, 0, 0, 0, 0, ahead,
                        wheelbase, vehicle.maxSteerAngle, speed, dt);

                    toolGuide.vehicleDistance = vehicleDistance;
                    toolGuide.toolDistance = toolDistance;
                    toolGuide.isMeasured = true;

                    if (!toolGuide.isActive || Math.Abs(toolGuide.pathDistance) > 1.0)
                    {
                        toolApproach.Stop();
                        toolGuide.Release(speed, dt);
                    }
                    toolGuide.NotLost();
                    return;
                }
            }

            //only the distance on the screen
            toolGuide.Measure(pivotAxlePos.easting, pivotAxlePos.northing, toolPos.easting, toolPos.northing, hitch + trail + tank + behindAxle);
            toolGuide.Release(speed, dt);
        }

        /// <summary>
        /// The implement on the line: the next metres are calculated with every position, see CToolPilot
        /// </summary>
        private void UpdateToolPilot(Properties.ToolSettings settings, double hitch, double tank, double trail, double behindAxle, double speed, double dt)
        {
            double length = hitch + tank + trail + behindAxle;
            toolGuide.Release(speed, dt);
            toolGuide.shift = 0;
            toolGuide.cornerAmount = 0;

            bool isCorner = UpdateCornerTurn(settings, length, speed, dt);
            if (isCorner || !toolGuide.Measure(pivotAxlePos.easting, pivotAxlePos.northing, toolPos.easting, toolPos.northing, length)
                || !isBtnAutoSteerOn || vehicle.isInFreeDriveMode || speed < 0.3)
            {
                toolPilot.Stop();
                return;
            }

            //far from the line, or nearly across it, the normal guidance comes nearer first
            toolGuide.TangentAt(toolGuide.vehicleAlong);
            double off = fixHeading - Math.Atan2(toolGuide.tangentEast, toolGuide.tangentNorth);
            off = Math.Abs(Math.Atan2(Math.Sin(off), Math.Cos(off)));
            double far = Math.Abs(toolGuide.vehicleDistance);
            if (far > (toolPilot.isActive ? 12.0 : 8.0) || off > (toolPilot.isActive ? 2.0 : 1.6))
            {
                toolPilot.Stop();
                return;
            }

            //with the slider for corners on normal, the normal guidance goes through a corner that can not be driven
            double wheelbase = vehicle.VehicleConfig.Wheelbase;
            double mostSteer = Math.Max(10, Math.Min(60, vehicle.maxSteerAngle));
            if (settings.setToolGuide_cornerOver < 0.005
                && toolGuide.IsSharp(wheelbase / Math.Tan(glm.toRadians(mostSteer * 0.8)), Math.Max(0, length) + 3.0, 8.0))
            {
                toolPilot.Stop();
                return;
            }

            toolGuide.LearnTurn(mc.actualSteerAngleDegrees, fixHeading, wheelbase, isChangingDirection ? 0 : speed, dt);

            toolPilot.maxShift = Math.Max(0.1, settings.setToolGuide_maxShift);
            toolPilot.calmness = 1.5;
            //after a corner the vehicle pulls the implement back as sharply as possible, until it is on the line
            if (cornerReturn > 0)
            {
                cornerReturn -= speed * dt;
                if (Math.Abs(toolGuide.toolDistance + toolSlip) < 0.1 && far < 0.3) cornerReturn = 0;
                toolPilot.maxShift = Math.Max(1.5, toolPilot.maxShift);
                toolPilot.calmness = 1.0;
            }
            //after reversing nobody knows where the implement is, so first the vehicle goes to the line
            toolPilot.toolWeight = Math.Max(0.1, Math.Min(1.0, toolKnown * 1.2));
            toolPilot.behindAxle = behindAxle;
            toolPilot.tankLength = tank;
            toolPilot.tankEast = tankPos.easting;
            toolPilot.tankNorth = tankPos.northing;
            toolPilot.slip = toolSlip;
            toolPilot.straightFrom = cornerTurn.cornerFrom;
            //never away from the corner before it, also when the corner is not sharp enough for a turn of its own
            toolPilot.sharpRadius = 1.25 * wheelbase / Math.Tan(glm.toRadians(mostSteer * 0.8));
            toolPilot.Update(toolGuide, pivotAxlePos.easting, pivotAxlePos.northing, fixHeading, toolPos.easting, toolPos.northing,
                hitch, trail, mc.actualSteerAngleDegrees, Math.Max(0.7, Math.Min(1.2, toolGuide.turnRatio)), wheelbase, vehicle.maxSteerAngle,
                timerSim.Enabled ? 45.0 : 20.0, timerSim.Enabled ? 0.0 : 0.15, speed, dt);
        }

        //metres to go with a sharp return to the line after a corner
        private double cornerReturn = 0;

        /// <summary>
        /// A corner sharper than the vehicle can drive: turn before it is there. True while it drives its own way through the corner
        /// </summary>
        private bool UpdateCornerTurn(Properties.ToolSettings settings, double length, double speed, double dt)
        {
            if (trk.gArr[trk.idx].mode == TrackMode.AB || settings.setToolGuide_cornerOver < 0.005 || !isBtnAutoSteerOn
                || vehicle.isInFreeDriveMode || toolApproach.isActive || speed < 0.3
                || (cornerTurn.isActive && cornerTurnPath != curve.howManyPathsAway)
                || !toolGuide.Measure(pivotAxlePos.easting, pivotAxlePos.northing, toolPos.easting, toolPos.northing, length))
            {
                cornerTurn.Stop();
                cornerTurn.cornerFrom = -1;
                cornerReturn = 0;
                return false;
            }

            bool wasCorner = cornerTurn.isActive;
            double wheelbase = vehicle.VehicleConfig.Wheelbase;
            double mostSteer = Math.Max(10, Math.Min(60, vehicle.maxSteerAngle));
            //what the vehicle really does with the wheels at the limit, tires slip
            cornerTurn.radius = wheelbase / Math.Tan(glm.toRadians(mostSteer * 0.9)) / Math.Max(0.7, Math.Min(1.1, toolGuide.turnRatio));
            cornerTurn.maxPast = settings.setToolGuide_cornerOver;
            cornerTurn.Update(toolGuide, pivotAxlePos.easting, pivotAxlePos.northing, fixHeading,
                wheelbase / Math.Tan(glm.toRadians(mostSteer * 0.8)),
                speed * (timerSim.Enabled ? 0.1 : 0.4),
                glm.toRadians(timerSim.Enabled ? 48.0 : 24.0) / wheelbase / speed,
                //not the distance of the normal guidance, that gets long and lazy far from the line
                timerSim.Enabled ? Math.Max(3.6, speed * 1.5) : Math.Max(4.0, speed * 2.0), wheelbase, vehicle.maxSteerAngle, speed * dt);

            if (cornerTurn.isActive)
            {
                cornerTurnPath = curve.howManyPathsAway;
                cornerReturn = 0;
                //on the way back to the line, so that the next corner is seen in time
                if (!cornerTurn.isTurning) ContinueCurveAt(cornerTurn.exitEast, cornerTurn.exitNorth);
                toolGuide.Release(speed, dt);
                toolGuide.shift = 0;
                return true;
            }

            if (wasCorner)
            {
                cornerReturn = 40.0;
                //the nearest point of the line was still looked for before the corner
                ContinueCurveAt(cornerTurn.exitEast, cornerTurn.exitNorth);
                toolGuide.Release(speed, dt);
                toolGuide.ClearLine();
                AddCurveToToolGuide(Math.Abs(length) + 15.0);
            }
            return false;
        }

        /// <summary>
        /// Guidance looks for the nearest point only near the last one, so tell it where the vehicle comes back to the line
        /// </summary>
        private void ContinueCurveAt(double easting, double northing)
        {
            int points = curve.curList.Count;
            if (points < 5) return;
            bool isClosed = trk.gArr[trk.idx].mode > TrackMode.Curve;
            int middle = Math.Max(0, Math.Min(points - 1, curve.currentLocationIndex));
            int around = Math.Min(40, points / 2);
            double nearest = double.MaxValue;
            //not everywhere, another part of the line can be as near
            for (int i = middle - around; i <= middle + around; i++)
            {
                int index = i;
                if (index < 0 || index >= points)
                {
                    if (!isClosed) continue;
                    index = (index + points) % points;
                }
                double size = glm.DistanceSquared(northing, easting, curve.curList[index].northing, curve.curList[index].easting);
                if (size >= nearest) continue;
                nearest = size;
                curve.currentLocationIndex = index;
            }
        }

        /// <summary>
        /// On a side slope the vehicle points uphill while it goes straight, what is behind it is lower than calculated.
        /// All of a mounted implement, only the hitch point of a trailed one. How that slides itself is not known
        /// </summary>
        private void UpdateToolSlip(double speed, double dt)
        {
            if (ahrs.imuHeading == 99999 || ahrs.imuRoll == 88888)
            {
                slopeSlip.Reset();
                toolSlip = 0;
                shownSlip = 0;
                return;
            }

            double turn = glm.toDegrees(fixHeading - lastSlipHeading);
            lastSlipHeading = fixHeading;
            if (turn > 180) turn -= 360;
            else if (turn < -180) turn += 360;
            double turnRate = dt > 0.01 ? turn / dt : 0;

            slopeSlip.Update(glm.toDegrees(imuGPS_Offset), steerAssist.Roll(), turnRate,
                isReverse || isChangingDirection ? 0 : speed, dt);

            double behind = -tool.GetHitchLengthFromVehiclePivot();
            double wanted = slopeSlip.Shift(steerAssist.Roll(), behind);
            toolSlip += Math.Max(-0.02, Math.Min(0.02, (wanted - toolSlip) * Math.Min(1, dt / 2.0)));

            //the screen follows the moment only when it really slides, else it would never be calm
            double shown = slopeSlip.isSliding ? slopeSlip.ShiftNow(behind) : toolSlip;
            shownSlip += (shown - shownSlip) * Math.Min(1, dt);
        }

        private double calmSteerAngle = 0;
        private bool isCalmSteering = false;

        /// <summary>
        /// Implement guidance, the way to the line and normal guidance take over from each other, and each one can want
        /// a very different angle. The wheels go there evenly, never with a jerk. Only when the implement is guided
        /// </summary>
        private void CalmSteering(double dt)
        {
            if (!isImplementSteering || !isBtnAutoSteerOn || isReverse || yt.isYouTurnTriggered || vehicle.isInFreeDriveMode
                || guidanceLineDistanceOff == 32000 || recPath.isDrivingRecordedPath || recPath.isFollowingDubinsToPath
                || (isTreePlantModeOn && isTreePlantAngleOutputOn))
            {
                isCalmSteering = false;
                return;
            }

            double wanted = guidanceLineSteerAngle * 0.01;
            if (!isCalmSteering)
            {
                //begin where the wheels are
                calmSteerAngle = Math.Max(-vehicle.maxSteerAngle, Math.Min(vehicle.maxSteerAngle, mc.actualSteerAngleDegrees));
                isCalmSteering = true;
            }

            dt = Math.Max(0.01, Math.Min(0.5, dt));
            double most = (cornerTurn.isActive || toolPilot.isActive ? 45.0 : (toolApproach.isActive ? 18.0 : 25.0)) * dt;
            double change = (wanted - calmSteerAngle) * Math.Min(1.0, dt / 0.1);
            calmSteerAngle += Math.Max(-most, Math.Min(most, change));
            guidanceLineSteerAngle = (short)(calmSteerAngle * 100);
            isSteerAngleCorrected = true;
        }

        //0 is normal guidance, 1 all of the implement guidance
        public double toolWeight = 0;
        private bool isImplementSteering = false;

        //how sure the calculated place of a trailed implement is, 0 after reversing, 1 after some lengths of the drawbar forward
        public double toolKnown = 0;

        //0 is a straight part of the line, 1 a curve
        public double curveAmount = 0;

        /// <summary>
        /// How much the direction of the line changes from just behind the vehicle to 12 metres in front of it
        /// </summary>
        private double GetCurveAmount()
        {
            List<vec3> line = curve.curList;
            int points = line.Count;
            if (points < 20) return 0;

            bool isClosed = trk.gArr[trk.idx].mode > TrackMode.Curve;
            int way = curve.isHeadingSameWay ? 1 : -1;
            int start = curve.currentLocationIndex - (3 * way);
            double last = 0, total = 0, least = 0, most = 0;
            bool isFirst = true;
            for (int i = 0; i < 5; i++)
            {
                int a = start + (i * 3 * way);
                int b = a + (3 * way);
                if (isClosed)
                {
                    a = ((a % points) + points) % points;
                    b = ((b % points) + points) % points;
                }
                if (a < 0 || b < 0 || a >= points || b >= points) continue;

                double heading = Math.Atan2(line[b].easting - line[a].easting, line[b].northing - line[a].northing);
                if (!isFirst)
                {
                    double turn = heading - last;
                    if (turn > Math.PI) turn -= glm.twoPI;
                    else if (turn < -Math.PI) turn += glm.twoPI;
                    total += turn;
                    least = Math.Min(least, total);
                    most = Math.Max(most, total);
                }
                last = heading;
                isFirst = false;
            }
            return Math.Max(0, Math.Min(1, (glm.toDegrees(most - least) - 4.0) / 8.0));
        }

        /// <summary>
        /// The curve around the vehicle in driving direction. Boundary tracks are closed, they go on at the start
        /// </summary>
        private void AddCurveToToolGuide(double behind)
        {
            List<vec3> line = curve.curList;
            int points = line.Count;
            if (points < 5) return;

            bool isClosed = trk.gArr[trk.idx].mode > TrackMode.Curve;
            int way = curve.isHeadingSameWay ? 1 : -1;
            int middle = Math.Max(0, Math.Min(points - 1, curve.currentLocationIndex));

            //back to where the implement is, and a bit more
            int first = middle;
            int steps = 0;
            double length = 0;
            while (length < behind && steps < points / 2 && steps < CToolGuide.MaxPoints / 2)
            {
                int previous = first - way;
                if (previous < 0 || previous >= points)
                {
                    if (!isClosed) break;
                    previous = (previous + points) % points;
                }
                length += glm.Distance(line[first], line[previous]);
                first = previous;
                steps++;
            }

            //and forward
            length = 0;
            int index = first;
            toolGuide.AddPoint(line[index].easting, line[index].northing);
            if (index == middle) toolGuide.MarkHere();
            for (int i = 0; i < CToolGuide.MaxPoints - 2 && i < points - 1; i++)
            {
                int following = index + way;
                if (following < 0 || following >= points)
                {
                    if (!isClosed) break;
                    following = (following + points) % points;
                }
                if (i >= steps) length += glm.Distance(line[index], line[following]);
                index = following;
                toolGuide.AddPoint(line[index].easting, line[index].northing);
                if (index == middle) toolGuide.MarkHere();
                if (length > 45.0) break;
            }
        }

        /// <summary>
        /// The same position as seen from a line that is moved for the implement
        /// </summary>
        private vec3 ShiftForTool(vec3 position)
        {
            position.easting -= Math.Cos(fixHeading) * toolGuide.shift;
            position.northing += Math.Sin(fixHeading) * toolGuide.shift;
            return position;
        }

        /// <summary>
        /// Adaptive correction of the calculated steer angle, does nothing when it is switched off
        /// </summary>
        private void ApplySteerAssist()
        {
            Properties.VehicleSettings settings = Properties.VehicleSettings.Default;

            if (!settings.setAssist_isOn)
            {
                steerAssist.ResetAll();
                if (steerAutoTune.state == CSteerAutoTune.StateMeasuring) steerAutoTune.Cancel();
                if (guidanceLineDistanceOff != 32000 && !yt.isYouTurnTriggered) ShowCorrectedDistance();
                return;
            }

            //what lasts is one slider, for the distance and for the zero of the wheel angle sensor
            steerAssist.learnGain = settings.setAssist_learnGain * Math.Min(1.0, settings.setAssist_pullGain * 0.01);
            //one factor for strength, inertia and growing error
            double level = settings.setAssist_level * 0.01;
            steerAssist.growthGain = settings.setAssist_growthGain * level;
            steerAssist.inertiaGain = settings.setAssist_inertiaGain * level;
            steerAssist.steerStrength = 100 + ((settings.setAssist_steerStrength - 100) * level);
            //the side hill setting already takes care of slopes with the roll angle, never do it twice
            steerAssist.driftGain = 0;

            //the integral of guidance does the same job, never both
            double integral = isStanleyUsed ? vehicle.stanleyIntegralGainAB : vehicle.purePursuitIntegralGain;
            steerAssist.pullGain = integral == 0 ? settings.setAssist_pullGain : 0;

            steerAssist.maxCorrection = settings.setAssist_maxCorrection;

            double speed = Math.Abs(avgSpeed) / 3.6;

            double roll = ahrs.imuRoll == 88888 ? 0 : ahrs.imuRoll;

            //speed 0 makes it wait
            steerAssist.Learn(mc.actualSteerAngleDegrees, fixHeading, isReverse || isChangingDirection ? 0 : speed,
                vehicle.VehicleConfig.Wheelbase, timeSliceOfLastFix);

            if (!isBtnAutoSteerOn || isReverse || vehicle.isInFreeDriveMode
                || recPath.isDrivingRecordedPath || recPath.isFollowingDubinsToPath
                || (isTreePlantModeOn && isTreePlantAngleOutputOn)
                || guidanceLineDistanceOff == 32000
                || (ct.isContourBtnOn && ct.ctList.Count < 9))
            {
                steerAssist.ResetLine();
                courseCheck.Reset();
                steerAutoTune.Pause(!isBtnAutoSteerOn ? CSteerAutoTune.WaitSteerOff
                    : (isReverse ? CSteerAutoTune.WaitReverse
                    : (guidanceLineDistanceOff == 32000 ? CSteerAutoTune.WaitNoLine : CSteerAutoTune.WaitOtherMode)));
                if (guidanceLineDistanceOff != 32000 && !yt.isYouTurnTriggered) ShowCorrectedDistance();
                return;
            }

            //the heading is a bit wrong after a corner, the positions of the rear axle show how much
            courseCheck.Update(pivotAxlePos.easting, pivotAxlePos.northing, fixHeading, speed, timeSliceOfLastFix);

            double angle = guidanceLineSteerAngle * 0.01;

            //the implement guidance already sees what comes, corrections on top would work against it
            if (yt.isYouTurnTriggered || cornerTurn.isActive || toolPilot.isActive)
            {
                angle = steerAssist.CorrectLearnedOnly(angle, vehicle.maxSteerAngle);
                steerAutoTune.Pause(yt.isYouTurnTriggered ? CSteerAutoTune.WaitTurn : CSteerAutoTune.WaitOtherMode);
            }
            else
            {
                //how strong guidance reacts to a heading error
                double headingGain = isStanleyUsed ? vehicle.stanleyHeadingErrorGain
                    : 2.0 * vehicle.VehicleConfig.Wheelbase / Math.Max(2.0, vehicle.goalDistance);

                //contour does not supply a heading error
                double distance = vehicle.modeActualXTE;
                double headingError = vehicle.modeActualHeadingError;
                //in a curve a stronger angle would only cut it
                steerAssist.shapeAngle = angle * curveAmount;

                //with an implement the vehicle has its own path beside the line
                if (toolGuide.isActive)
                {
                    distance = toolGuide.pathDistance;
                    headingError = toolGuide.pathHeading;
                    steerAssist.shapeAngle = toolGuide.pathAngle;
                }

                //on a slope the vehicle really goes a bit sideways. The heading fusion takes care of that, leave it alone
                if (!ct.isContourBtnOn)
                {
                    double course = courseCheck.error * steerAssist.flat * Math.Min(1.0, settings.setAssist_level * 0.01);
                    angle = Math.Max(-vehicle.maxSteerAngle, Math.Min(vehicle.maxSteerAngle, angle - (headingGain * course)));
                    headingError += course;
                }

                angle = steerAssist.Correct(angle, distance, headingError, !ct.isContourBtnOn,
                    headingGain, speed, vehicle.maxSteerAngle, timeSliceOfLastFix);

                //another look ahead is used in corners, that would mix up the measurement
                if (toolGuide.cornerAmount > 0.2) steerAutoTune.Pause(CSteerAutoTune.WaitCorner);
                else steerAutoTune.Add(angle, mc.actualSteerAngleDegrees, mc.pwmDisplay, distance, roll, speed,
                    steerAssist.authority, timeSliceOfLastFix);

                ShowCorrectedDistance();
            }

            guidanceLineSteerAngle = (short)(angle * 100);
            isSteerAngleCorrected = true;
        }

        /// <summary>
        /// Show 0 when the vehicle is where it should be on this side slope.
        /// With implement guidance it is the real distance of the vehicle from the line, the implement has its own display
        /// </summary>
        private void ShowCorrectedDistance()
        {
            if (toolGuide.isActive)
            {
                //uphill because of the side slip is where it has to be, so that is not an error
                double distance = Math.Max(-30, Math.Min(30, toolGuide.vehicleDistance + toolGuide.slip));
                guidanceLineDistanceOff = (short)(distance * 1000);
                return;
            }

            guidanceLineDistanceOff = (short)(guidanceLineDistanceOff - (steerAssist.slopeOffset * 1000));
        }

        public void UpdateFixPosition()
        {
            //Measure the frequency of the GPS updates
            timeSliceOfLastFix = (double)(swFrame.ElapsedTicks) / (double)System.Diagnostics.Stopwatch.Frequency;

            swFrame.Reset();
            swFrame.Start();

            //get Hz from timeslice
            nowHz = 1 / timeSliceOfLastFix;
            if (nowHz > 70) nowHz = 70;
            if (nowHz < 3) nowHz = 3;

            //simple comp filter
            gpsHz = 0.98 * gpsHz + 0.02 * nowHz;

            //Initialization counter
            startCounter++;

            if (!isGPSPositionInitialized)
            {
                InitializeFirstFewGPSPositions();
                return;
            }
            // Detect re-initialization of heading
            if (!isFirstHeadingSet && hasBeenFirstHeadingSet)
            {
                for (int i = 0; i < totalFixSteps; i++)
                {
                    stepFixPts[i].isSet = 0;
                    stepFixPts[i].easting = 0;
                    stepFixPts[i].northing = 0;
                    stepFixPts[i].distance = 0;
                }

                prevFix = pn.fix;
                prevDistFix = pn.fix;
                gpsHeading = 0;
                fixHeading = 0;
                imuGPS_Offset = 0;
                hasBeenFirstHeadingSet = false;
            }

            pn.speed = pn.vtgSpeed;
            pn.AverageTheSpeed();

            if (Properties.VehicleSettings.Default.setGPS_headingFromWhichSource == "Dual" && ahrs.autoSwitchDualFixOn)
            {
                if (Math.Abs(pn.speed) > ahrs.autoSwitchDualFixSpeed)
                {
                    headingFromSource = "Fix";
                    ahrs.isDualAsIMU = true;
                }
                else
                {
                    headingFromSource = "Dual";
                    ahrs.isDualAsIMU = false;
                    ahrs.imuHeading = 99999;
                }
            }

            #region Heading
            switch (headingFromSource)
            {
                //calculate current heading only when moving, otherwise use last
                case "Fix":
                    {
                        #region Start

                        if (Properties.VehicleSettings.Default.setGPS_headingFromWhichSource == "Dual" && ahrs.autoSwitchDualFixOn)
                        {
                            lblSpeed.ForeColor = System.Drawing.Color.Red;
                        }

                        distanceCurrentStepFixDisplay = glm.Distance(prevDistFix, pn.fix);
                        distanceCurrentStepFixDisplay *= 100;
                        prevDistFix = pn.fix;

                        if (Math.Abs(avgSpeed) < 1.5 && !isFirstHeadingSet)
                            goto byPass;

                        if (!isFirstHeadingSet) //set in steer settings, Stanley
                        {
                            prevFix.easting = stepFixPts[0].easting; prevFix.northing = stepFixPts[0].northing;

                            if (stepFixPts[2].isSet == 0)
                            {
                                //this is the first position no roll or offset correction
                                if (stepFixPts[0].isSet == 0)
                                {
                                    stepFixPts[0].easting = pn.fix.easting;
                                    stepFixPts[0].northing = pn.fix.northing;
                                    stepFixPts[0].isSet = 1;
                                    return;
                                }

                                //and the second
                                if (stepFixPts[1].isSet == 0)
                                {
                                    for (int i = totalFixSteps - 1; i > 0; i--) stepFixPts[i] = stepFixPts[i - 1];
                                    stepFixPts[0].easting = pn.fix.easting;
                                    stepFixPts[0].northing = pn.fix.northing;
                                    stepFixPts[0].isSet = 1;
                                    return;
                                }

                                //the critcal moment for checking initial direction/heading.
                                for (int i = totalFixSteps - 1; i > 0; i--) stepFixPts[i] = stepFixPts[i - 1];
                                stepFixPts[0].easting = pn.fix.easting;
                                stepFixPts[0].northing = pn.fix.northing;
                                stepFixPts[0].isSet = 1;

                                gpsHeading = Math.Atan2(pn.fix.easting - stepFixPts[2].easting,
                                    pn.fix.northing - stepFixPts[2].northing);

                                if (gpsHeading < 0) gpsHeading += glm.twoPI;
                                else if (gpsHeading >= glm.twoPI) gpsHeading -= glm.twoPI;

                                fixHeading = gpsHeading;

                                //set the imu to gps heading offset
                                if (ahrs.imuHeading != 99999)
                                {
                                    double imuHeading = (glm.toRadians(ahrs.imuHeading));
                                    imuGPS_Offset = 0;

                                    //Difference between the IMU heading and the GPS heading
                                    double gyroDelta = (imuHeading + imuGPS_Offset) - gpsHeading;

                                    if (gyroDelta < 0) gyroDelta += glm.twoPI;
                                    else if (gyroDelta > glm.twoPI) gyroDelta -= glm.twoPI;

                                    //calculate delta based on circular data problem 0 to 360 to 0, clamp to +- 2 Pi
                                    if (gyroDelta >= -glm.PIBy2 && gyroDelta <= glm.PIBy2) gyroDelta *= -1.0;
                                    else
                                    {
                                        if (gyroDelta > glm.PIBy2) { gyroDelta = glm.twoPI - gyroDelta; }
                                        else { gyroDelta = (glm.twoPI + gyroDelta) * -1.0; }
                                    }
                                    if (gyroDelta > glm.twoPI) gyroDelta -= glm.twoPI;
                                    else if (gyroDelta < -glm.twoPI) gyroDelta += glm.twoPI;

                                    //moe the offset to line up imu with gps
                                    imuGPS_Offset = (gyroDelta);
                                    imuGPS_Offset = Math.Round(imuGPS_Offset, 6);

                                    if (imuGPS_Offset >= glm.twoPI) imuGPS_Offset -= glm.twoPI;
                                    else if (imuGPS_Offset <= 0) imuGPS_Offset += glm.twoPI;

                                    //determine the Corrected heading based on gyro and GPS
                                    imuCorrected = imuHeading + imuGPS_Offset;
                                    if (imuCorrected >= glm.twoPI) imuCorrected -= glm.twoPI;
                                    else if (imuCorrected < 0) imuCorrected += glm.twoPI;

                                    fixHeading = imuCorrected;
                                }

                                //set the camera 
                                camHeading = glm.toDegrees(gpsHeading);

                                //now we have a heading, fix the first 3
                                if (vehicle.VehicleConfig.AntennaOffset != 0)
                                {
                                    for (int i = 0; i < 3; i++)
                                    {
                                        stepFixPts[i].easting = (Math.Cos(-gpsHeading) * vehicle.VehicleConfig.AntennaOffset) + stepFixPts[i].easting;
                                        stepFixPts[i].northing = (Math.Sin(-gpsHeading) * vehicle.VehicleConfig.AntennaOffset) + stepFixPts[i].northing;
                                    }
                                }

                                if (ahrs.imuRoll != 88888)
                                {
                                    //change for roll to the right is positive times -1
                                    rollCorrectionDistance = Math.Tan(glm.toRadians((ahrs.imuRoll))) * -vehicle.VehicleConfig.AntennaHeight;

                                    // roll to left is positive  **** important!!
                                    // not any more - April 30, 2019 - roll to right is positive Now! Still Important
                                    for (int i = 0; i < 3; i++)
                                    {
                                        stepFixPts[i].easting = (Math.Cos(-gpsHeading) * rollCorrectionDistance) + stepFixPts[i].easting;
                                        stepFixPts[i].northing = (Math.Sin(-gpsHeading) * rollCorrectionDistance) + stepFixPts[i].northing;
                                    }
                                }

                                //get the distance from first to 2nd point, update fix with new offset/roll
                                stepFixPts[0].distance = glm.Distance(stepFixPts[1], stepFixPts[0]);
                                pn.fix.easting = stepFixPts[0].easting;
                                pn.fix.northing = stepFixPts[0].northing;

                                isFirstHeadingSet = true;
                                hasBeenFirstHeadingSet = true;
                                TimedMessageBox(2000, "Direction Reset", "Forward is Set");
                                Log.EventWriter("Forward Is Set");

                                lastGPS = pn.fix;

                                return;
                            }
                        }
                        #endregion

                        #region Offset Roll
                        if (vehicle.VehicleConfig.AntennaOffset != 0)
                        {
                            pn.fix.easting = (Math.Cos(-gpsHeading) * vehicle.VehicleConfig.AntennaOffset) + pn.fix.easting;
                            pn.fix.northing = (Math.Sin(-gpsHeading) * vehicle.VehicleConfig.AntennaOffset) + pn.fix.northing;
                        }

                        uncorrectedEastingGraph = pn.fix.easting;

                        //originalEasting = pn.fix.easting;
                        if (ahrs.imuRoll != 88888)
                        {
                            //change for roll to the right is positive times -1
                            rollCorrectionDistance = Math.Sin(glm.toRadians((ahrs.imuRoll))) * -vehicle.VehicleConfig.AntennaHeight;
                            correctionDistanceGraph = rollCorrectionDistance;

                            pn.fix.easting = (Math.Cos(-gpsHeading) * rollCorrectionDistance) + pn.fix.easting;
                            pn.fix.northing = (Math.Sin(-gpsHeading) * rollCorrectionDistance) + pn.fix.northing;
                        }

                        #endregion

                        #region Fix Heading

                        //how far since last fix
                        distanceCurrentStepFix = glm.Distance(stepFixPts[0], pn.fix);

                        if (distanceCurrentStepFix < gpsMinimumStepDistance)
                        {
                            goto byPass;
                        }
                        
                        if ((fd.distanceUser += distanceCurrentStepFix) > 9999) fd.distanceUser = 0;

                        double minFixHeadingDistSquared = minHeadingStepDist * minHeadingStepDist;
                        fixToFixHeadingDistance = 0;

                        for (int i = 0; i < totalFixSteps; i++)
                        {
                            fixToFixHeadingDistance = glm.DistanceSquared(stepFixPts[i], pn.fix);
                            currentStepFix = i;

                            if (fixToFixHeadingDistance > minFixHeadingDistSquared)
                            {
                                break;
                            }
                        }

                        if (fixToFixHeadingDistance < minFixHeadingDistSquared * 0.5)
                            goto byPass;

                        double newGPSHeading = Math.Atan2(pn.fix.easting - stepFixPts[currentStepFix].easting,
                                                pn.fix.northing - stepFixPts[currentStepFix].northing);
                        if (newGPSHeading < 0) newGPSHeading += glm.twoPI;

                        //imu on board
                        if (ahrs.imuHeading != 99999)
                        {
                            isChangingDirection = false;

                            if (ahrs.isReverseOn)
                            {
                                ////what is angle between the last valid heading before stopping and one just now
                                delta = Math.Abs(Math.PI - Math.Abs(Math.Abs(newGPSHeading - imuCorrected) - Math.PI));

                                //ie change in direction
                                if (delta > 1.57) //
                                {
                                    isReverse = true;
                                    newGPSHeading += Math.PI;
                                    if (newGPSHeading < 0) newGPSHeading += glm.twoPI;
                                    else if (newGPSHeading >= glm.twoPI) newGPSHeading -= glm.twoPI;
                                    isReverseWithIMU = true;
                                }
                                else
                                {
                                    isReverse = false;
                                    isReverseWithIMU = false;
                                }
                            }
                            else
                            {
                                isReverse = false;
                            }

                            if (isReverse)
                                newGPSHeading -= glm.toRadians(vehicle.VehicleConfig.AntennaPivot / 1
                                    * mc.actualSteerAngleDegrees * ahrs.reverseComp);
                            else
                                newGPSHeading -= glm.toRadians(vehicle.VehicleConfig.AntennaPivot / 1
                                    * mc.actualSteerAngleDegrees * ahrs.forwardComp);

                            if (newGPSHeading < 0) newGPSHeading += glm.twoPI;
                            else if (newGPSHeading >= glm.twoPI) newGPSHeading -= glm.twoPI;

                            gpsHeading = newGPSHeading;

                            #region IMU Fusion

                            // IMU Fusion with heading correction, add the correction
                            //current gyro angle in radians
                            double imuHeading = (glm.toRadians(ahrs.imuHeading));

                            //Difference between the IMU heading and the GPS heading
                            double gyroDelta = 0;

                            //if (!isReverseWithIMU)
                            gyroDelta = (imuHeading + imuGPS_Offset) - gpsHeading;

                            if (gyroDelta < 0) gyroDelta += glm.twoPI;
                            else if (gyroDelta >= glm.twoPI) gyroDelta -= glm.twoPI;

                            //calculate delta based on circular data problem 0 to 360 to 0, clamp to +- 2 Pi
                            if (gyroDelta >= -glm.PIBy2 && gyroDelta <= glm.PIBy2) gyroDelta *= -1.0;
                            else
                            {
                                if (gyroDelta > glm.PIBy2) { gyroDelta = glm.twoPI - gyroDelta; }
                                else { gyroDelta = (glm.twoPI + gyroDelta) * -1.0; }
                            }
                            if (gyroDelta > glm.twoPI) gyroDelta -= glm.twoPI;
                            else if (gyroDelta < -glm.twoPI) gyroDelta += glm.twoPI;

                            //moe the offset to line up imu with gps
                            if (!isReverseWithIMU)
                                imuGPS_Offset += (gyroDelta * (ahrs.fusionWeight));
                            else
                                imuGPS_Offset += (gyroDelta * (0.02));

                            if (imuGPS_Offset > glm.twoPI) imuGPS_Offset -= glm.twoPI;
                            else if (imuGPS_Offset < 0) imuGPS_Offset += glm.twoPI;

                            //determine the Corrected heading based on gyro and GPS
                            imuCorrected = imuHeading + imuGPS_Offset;
                            if (imuCorrected >= glm.twoPI) imuCorrected -= glm.twoPI;
                            else if (imuCorrected < 0) imuCorrected += glm.twoPI;

                            //use imu as heading when going slow
                            fixHeading = imuCorrected;

                            #endregion
                        }
                        else
                        {
                            if (ahrs.isReverseOn)
                            {
                                ////what is angle between the last valid heading before stopping and one just now
                                delta = Math.Abs(Math.PI - Math.Abs(Math.Abs(newGPSHeading - gpsHeading) - Math.PI));

                                filteredDelta = delta * 0.2 + filteredDelta * 0.8;

                                //filtered delta different then delta
                                if (Math.Abs(filteredDelta - delta) > 0.5)
                                {
                                    isChangingDirection = true;
                                }
                                else
                                {
                                    isChangingDirection = false;
                                }

                                //we can't be sure if changing direction so do nothing
                                if (isChangingDirection)
                                    goto byPass;

                                //ie change in direction
                                if (filteredDelta > 1.57) //
                                {
                                    isReverse = true;
                                    newGPSHeading += Math.PI;
                                    if (newGPSHeading < 0) newGPSHeading += glm.twoPI;
                                    else if (newGPSHeading >= glm.twoPI) newGPSHeading -= glm.twoPI;
                                }
                                else
                                    isReverse = false;

                                if (isReverse)
                                    newGPSHeading -= glm.toRadians(vehicle.VehicleConfig.AntennaPivot / 1 * mc.actualSteerAngleDegrees * ahrs.reverseComp);
                                else
                                    newGPSHeading -= glm.toRadians(vehicle.VehicleConfig.AntennaPivot / 1 * mc.actualSteerAngleDegrees * ahrs.forwardComp);

                                if (newGPSHeading < 0) newGPSHeading += glm.twoPI;
                                else if (newGPSHeading >= glm.twoPI) newGPSHeading -= glm.twoPI;
                            }
                            else
                            {
                                isReverse = false;
                                isChangingDirection = false;
                            }

                            //set the headings
                            fixHeading = gpsHeading = newGPSHeading;
                        }

                        //save current fix and set as valid
                        for (int i = totalFixSteps - 1; i > 0; i--) stepFixPts[i] = stepFixPts[i - 1];
                        stepFixPts[0].easting = pn.fix.easting;
                        stepFixPts[0].northing = pn.fix.northing;
                        stepFixPts[0].isSet = 1;

                        #endregion

                        #region Camera

                        double camDelta = fixHeading - smoothCamHeading;

                        if (camDelta < 0) camDelta += glm.twoPI;
                        else if (camDelta > glm.twoPI) camDelta -= glm.twoPI;

                        //calculate delta based on circular data problem 0 to 360 to 0, clamp to +- 2 Pi
                        if (camDelta >= -glm.PIBy2 && camDelta <= glm.PIBy2) camDelta *= -1.0;
                        else
                        {
                            if (camDelta > glm.PIBy2) { camDelta = glm.twoPI - camDelta; }
                            else { camDelta = (glm.twoPI + camDelta) * -1.0; }
                        }
                        if (camDelta > glm.twoPI) camDelta -= glm.twoPI;
                        else if (camDelta < -glm.twoPI) camDelta += glm.twoPI;

                        smoothCamHeading -= camDelta * camSmoothFactor;

                        if (smoothCamHeading > glm.twoPI) smoothCamHeading -= glm.twoPI;
                        else if (smoothCamHeading < -glm.twoPI) smoothCamHeading += glm.twoPI;

                        camHeading = glm.toDegrees(smoothCamHeading);

                    #endregion

                    //Calculate a million other things
                    byPass:
                        if (ahrs.imuHeading != 99999)
                        {
                            imuCorrected = (glm.toRadians(ahrs.imuHeading)) + imuGPS_Offset;
                            if (imuCorrected >= glm.twoPI) imuCorrected -= glm.twoPI;
                            else if (imuCorrected < 0) imuCorrected += glm.twoPI;

                            //use imu as heading when going slow
                            fixHeading = imuCorrected;
                        }

                        camDelta = fixHeading - smoothCamHeading;

                        if (camDelta < 0) camDelta += glm.twoPI;
                        else if (camDelta > glm.twoPI) camDelta -= glm.twoPI;

                        //calculate delta based on circular data problem 0 to 360 to 0, clamp to +- 2 Pi
                        if (camDelta >= -glm.PIBy2 && camDelta <= glm.PIBy2) camDelta *= -1.0;
                        else
                        {
                            if (camDelta > glm.PIBy2) { camDelta = glm.twoPI - camDelta; }
                            else { camDelta = (glm.twoPI + camDelta) * -1.0; }
                        }
                        if (camDelta > glm.twoPI) camDelta -= glm.twoPI;
                        else if (camDelta < -glm.twoPI) camDelta += glm.twoPI;

                        smoothCamHeading -= camDelta * camSmoothFactor;

                        if (smoothCamHeading > glm.twoPI) smoothCamHeading -= glm.twoPI;
                        else if (smoothCamHeading < -glm.twoPI) smoothCamHeading += glm.twoPI;

                        camHeading = glm.toDegrees(smoothCamHeading);

                        TheRest();
                        break;
                    }

                case "VTG":
                    {
                        isFirstHeadingSet = true;
                        if (avgSpeed > 1)
                        {
                            //use NMEA headings for camera and tractor graphic
                            fixHeading = SmoothVtgHeading(glm.toRadians(pn.headingTrue));
                            camHeading = glm.toDegrees(fixHeading);
                            gpsHeading = fixHeading;
                        }
                        else
                        {
                            //standing still, the next heading starts fresh
                            isVtgHeadingSmoothed = false;
                        }

                        //grab the most current fix to last fix distance
                        distanceCurrentStepFix = glm.Distance(pn.fix, prevFix);

                        #region Antenna Offset

                        if (vehicle.VehicleConfig.AntennaOffset != 0)
                        {
                            pn.fix.easting = (Math.Cos(-fixHeading) * vehicle.VehicleConfig.AntennaOffset) + pn.fix.easting;
                            pn.fix.northing = (Math.Sin(-fixHeading) * vehicle.VehicleConfig.AntennaOffset) + pn.fix.northing;
                        }
                        #endregion

                        uncorrectedEastingGraph = pn.fix.easting;

                        //an IMU with heading correction, add the correction
                        if (ahrs.imuHeading != 99999)
                        {
                            //current gyro angle in radians
                            double correctionHeading = (glm.toRadians(ahrs.imuHeading));

                            //Difference between the IMU heading and the GPS heading
                            double gyroDelta = (correctionHeading + imuGPS_Offset) - gpsHeading;
                            if (gyroDelta < 0) gyroDelta += glm.twoPI;

                            //calculate delta based on circular data problem 0 to 360 to 0, clamp to +- 2 Pi
                            if (gyroDelta >= -glm.PIBy2 && gyroDelta <= glm.PIBy2) gyroDelta *= -1.0;
                            else
                            {
                                if (gyroDelta > glm.PIBy2) { gyroDelta = glm.twoPI - gyroDelta; }
                                else { gyroDelta = (glm.twoPI + gyroDelta) * -1.0; }
                            }
                            if (gyroDelta > glm.twoPI) gyroDelta -= glm.twoPI;
                            if (gyroDelta < -glm.twoPI) gyroDelta += glm.twoPI;

                            //if the gyro and last corrected fix is < 10 degrees, super low pass for gps
                            if (Math.Abs(gyroDelta) < 0.18)
                            {
                                //a bit of delta and add to correction to current gyro
                                imuGPS_Offset += (gyroDelta * (0.1));
                                if (imuGPS_Offset > glm.twoPI) imuGPS_Offset -= glm.twoPI;
                                if (imuGPS_Offset < -glm.twoPI) imuGPS_Offset += glm.twoPI;
                            }
                            else
                            {
                                //a bit of delta and add to correction to current gyro
                                imuGPS_Offset += (gyroDelta * (0.2));
                                if (imuGPS_Offset > glm.twoPI) imuGPS_Offset -= glm.twoPI;
                                if (imuGPS_Offset < -glm.twoPI) imuGPS_Offset += glm.twoPI;
                            }

                            //determine the Corrected heading based on gyro and GPS
                            imuCorrected = correctionHeading + imuGPS_Offset;
                            if (imuCorrected > glm.twoPI) imuCorrected -= glm.twoPI;
                            if (imuCorrected < 0) imuCorrected += glm.twoPI;

                            fixHeading = imuCorrected;

                            camHeading = fixHeading;
                            if (camHeading > glm.twoPI) camHeading -= glm.twoPI;
                            camHeading = glm.toDegrees(camHeading);
                        }

                        #region Roll

                        if (ahrs.imuRoll != 88888)
                        {
                            //change for roll to the right is positive times -1
                            rollCorrectionDistance = Math.Sin(glm.toRadians((ahrs.imuRoll))) * -vehicle.VehicleConfig.AntennaHeight;
                            correctionDistanceGraph = rollCorrectionDistance;

                            // roll to right is positive  **** important!!
                            pn.fix.easting = (Math.Cos(-fixHeading) * rollCorrectionDistance) + pn.fix.easting;
                            pn.fix.northing = (Math.Sin(-fixHeading) * rollCorrectionDistance) + pn.fix.northing;
                        }

                        #endregion Roll

                        TheRest();

                        break;
                    }

                case "Dual":
                    {
                        if (Properties.VehicleSettings.Default.setGPS_headingFromWhichSource == "Dual" && ahrs.autoSwitchDualFixOn)
                        {
                            lblSpeed.ForeColor = System.Drawing.Color.Green;
                            isChangingDirection = false;
                        }

                        isFirstHeadingSet = true;

                        //use Dual Antenna heading for camera and tractor graphic
                        fixHeading = glm.toRadians(pn.headingTrueDual);
                        gpsHeading = fixHeading;

                        uncorrectedEastingGraph = pn.fix.easting;

                        if (vehicle.VehicleConfig.AntennaOffset != 0)
                        {
                            pn.fix.easting = (Math.Cos(-fixHeading) * vehicle.VehicleConfig.AntennaOffset) + pn.fix.easting;
                            pn.fix.northing = (Math.Sin(-fixHeading) * vehicle.VehicleConfig.AntennaOffset) + pn.fix.northing;
                        }

                        if (ahrs.imuRoll != 88888 && vehicle.VehicleConfig.AntennaHeight != 0)
                        {

                            //change for roll to the right is positive times -1
                            rollCorrectionDistance = Math.Sin(glm.toRadians((ahrs.imuRoll))) * -vehicle.VehicleConfig.AntennaHeight;
                            correctionDistanceGraph = rollCorrectionDistance;

                            pn.fix.easting = (Math.Cos(-gpsHeading) * rollCorrectionDistance) + pn.fix.easting;
                            pn.fix.northing = (Math.Sin(-gpsHeading) * rollCorrectionDistance) + pn.fix.northing;
                        }

                        //grab the most current fix and save the distance from the last fix
                        distanceCurrentStepFix = glm.Distance(pn.fix, prevDistFix);
                        prevDistFix  = pn.fix;

                        //userDistance can be reset
                        distanceCurrentStepFixDisplay = distanceCurrentStepFix * 100;

                        distanceCurrentStepFix = glm.Distance(prevFix, pn.fix);

                        if (distanceCurrentStepFix > 0.1)
                        {
                            if ((fd.distanceUser += distanceCurrentStepFix) > 9999) fd.distanceUser = 0;
                            prevFix = pn.fix;
                        }

                        if (glm.Distance(lastReverseFix, pn.fix) > dualReverseDetectionDistance)
                        {
                            //most recent heading
                            double newHeading = Math.Atan2(pn.fix.easting - lastReverseFix.easting,
                                                        pn.fix.northing - lastReverseFix.northing);

                            if (newHeading < 0) newHeading += glm.twoPI;

                            //what is angle between the last reverse heading and current dual heading
                            double delta = Math.Abs(Math.PI - Math.Abs(Math.Abs(newHeading - fixHeading) - Math.PI));

                            //are we going backwards
                            isReverse = (delta > 2);

                            //save for next meter check
                            lastReverseFix = pn.fix;
                        }

                        double camDelta = fixHeading - smoothCamHeading;

                        if (camDelta < 0) camDelta += glm.twoPI;
                        else if (camDelta > glm.twoPI) camDelta -= glm.twoPI;

                        //calculate delta based on circular data problem 0 to 360 to 0, clamp to +- 2 Pi
                        if (camDelta >= -glm.PIBy2 && camDelta <= glm.PIBy2) camDelta *= -1.0;
                        else
                        {
                            if (camDelta > glm.PIBy2) { camDelta = glm.twoPI - camDelta; }
                            else { camDelta = (glm.twoPI + camDelta) * -1.0; }
                        }
                        if (camDelta > glm.twoPI) camDelta -= glm.twoPI;
                        else if (camDelta < -glm.twoPI) camDelta += glm.twoPI;

                        smoothCamHeading -= camDelta * camSmoothFactor;

                        if (smoothCamHeading > glm.twoPI) smoothCamHeading -= glm.twoPI;
                        else if (smoothCamHeading < -glm.twoPI) smoothCamHeading += glm.twoPI;

                        camHeading = glm.toDegrees(smoothCamHeading);

                        // FOR AUTOSWITCH DUALFIX2FIX START
                        // save current fix and set as valid to make switch dual to fix2fix fluid
                        for (int i = totalFixSteps - 1; i > 0; i--) stepFixPts[i] = stepFixPts[i - 1];
                        stepFixPts[0].easting = pn.fix.easting;
                        stepFixPts[0].northing = pn.fix.northing;
                        stepFixPts[0].isSet = 1;
                        // FOR AUTOSWITCH DUALFIX2FIX END

                        TheRest();

                        break;
                    }

                default:
                    break;
            }

            if (fixHeading >= glm.twoPI) fixHeading -= glm.twoPI;

            #endregion

            #region Corrected Position
            Wgs84 latLon = AppModel.LocalPlane.ConvertGeoCoordToWgs84(pn.fix.ToGeoCoord());
            byte[] correctedPosition = new byte[30];
            correctedPosition[0] = 0x80;
            correctedPosition[1] = 0x81;
            correctedPosition[2] = 0x7F;
            correctedPosition[3] = 0x64;
            correctedPosition[4] = 24;
            Buffer.BlockCopy(BitConverter.GetBytes(latLon.Longitude), 0, correctedPosition, 5, 8);
            Buffer.BlockCopy(BitConverter.GetBytes(latLon.Latitude), 0, correctedPosition, 13, 8);
            Buffer.BlockCopy(BitConverter.GetBytes(glm.toDegrees(gpsHeading)), 0, correctedPosition, 21, 8);
            SendPgnToLoop(correctedPosition);
            #endregion

            #region AutoSteer

            //preset the values
            guidanceLineDistanceOff = 32000;

            //when guidance finds no line it leaves the angle as it is, so never leave a corrected angle to be corrected again
            if (isSteerAngleCorrected)
            {
                guidanceLineSteerAngle = guidanceLineSteerAngleRaw;
                isSteerAngleCorrected = false;
            }

            if (ct.isContourBtnOn)
            {
                UpdateToolGuide();
                ct.DistanceFromContourLine(pivotAxlePos, steerAxlePos);
            }
            else
            {
                //auto track routine
                if (trk.isAutoTrack && !isBtnAutoSteerOn)
                {
                    int lastIndex = trk.idx;
                    trk.idx = trk.UpdateAutoTrack(pivotAxlePos, isReverse, avgSpeed);
                    if (lastIndex != trk.idx)
                    {
                        curve.isCurveValid = false;
                        ABLine.isABValid = false;
                    }
                }
                else trk.isAutoTrackHoldingPass = false;

                //like normal
                if (trk.gArr != null && trk.gArr.Count > 0 && trk.idx >= 0 && trk.idx < trk.gArr.Count)
                {
                    if (trk.gArr[trk.idx].mode == TrackMode.AB)
                    {
                        ABLine.BuildCurrentABLineList(pivotAxlePos);
                        UpdateToolGuide();
                        ABLine.GetCurrentABLine(ShiftForTool(pivotAxlePos), ShiftForTool(steerAxlePos));
                    }
                    else
                    {
                        curve.BuildCurveCurrentList(pivotAxlePos);
                        UpdateToolGuide();
                        curve.GetCurrentCurveLine(ShiftForTool(pivotAxlePos), ShiftForTool(steerAxlePos));
                    }
                }
                //no line any more: stops all of the implement guidance
                else UpdateToolGuide();
            }

            // autosteer at full speed of updates

            //if the whole path driving driving process is green
            if (recPath.isDrivingRecordedPath) recPath.UpdatePosition();

            // Outside the free drive check, listeners need the track context and field size in both modes
            isobus.SendGuidanceTrackContext();
            // The stored area can be out of date once the last boundary is gone
            if (isJobStarted) isobus.SetFieldArea(bnd.bndList.Count > 0 ? (int)fd.areaBoundaryOuterLessInner : 0);

            // Tree planting mode: override steer angle with tramline distance (only when angle output is ON)
            if (isTreePlantModeOn && isTreePlantAngleOutputOn && ABLine.treePlantLines.Count > 0)
            {
                ABLine.CalculateTreePlantDistance();
                double treePlantAngle = -ABLine.treePlantDistance * 20.0;
                if (treePlantAngle > vehicle.maxSteerAngle) treePlantAngle = vehicle.maxSteerAngle;
                if (treePlantAngle < -vehicle.maxSteerAngle) treePlantAngle = -vehicle.maxSteerAngle;
                guidanceLineSteerAngle = (short)(treePlantAngle * 100);
            }
            else if (isTreePlantModeOn && ABLine.treePlantLines.Count > 0)
            {
                // Still calculate distance for display even when angle output is off
                ABLine.CalculateTreePlantDistance();
            }

            //the implement is guided: use the angle for the path of the vehicle, not for the line
            if ((toolGuide.isActive || toolPilot.isActive) && guidanceLineDistanceOff != 32000 && !yt.isYouTurnTriggered)
            {
                double toolAngle = toolPilot.isActive ? toolPilot.steerAngle : toolGuide.steerAngle;
                if (ahrs.imuRoll != 88888) toolAngle += ahrs.imuRoll * -gyd.sideHillCompFactor;
                toolAngle = Math.Max(-vehicle.maxSteerAngle, Math.Min(vehicle.maxSteerAngle, toolAngle));
                if (!toolGuide.isApproach) toolAngle = (toolAngle * toolWeight) + (guidanceLineSteerAngle * 0.01 * (1.0 - toolWeight));
                guidanceLineSteerAngle = (short)(toolAngle * 100);
            }

            //in a sharp corner the wheels go to the limit, whatever the line says
            if (cornerTurn.isActive && isBtnAutoSteerOn && !yt.isYouTurnTriggered)
            {
                if (guidanceLineDistanceOff == 32000) guidanceLineDistanceOff = 0;
                guidanceLineSteerAngle = (short)(cornerTurn.steerAngle * 100);
            }

            guidanceLineSteerAngleRaw = guidanceLineSteerAngle;
            ApplySteerAssist();
            CalmSteering(timeSliceOfLastFix);

            // If Drive button off - normal autosteer 
            if (!vehicle.isInFreeDriveMode)
            {
                //fill up0 the appropriate arrays with new values
                p_254.pgn[p_254.speedHi] = unchecked((byte)((int)(Math.Abs(avgSpeed) * 10.0) >> 8));
                p_254.pgn[p_254.speedLo] = unchecked((byte)((int)(Math.Abs(avgSpeed) * 10.0)));
                //mc.machineControlData[mc.cnSpeed] = mc.autoSteerData[mc.sdSpeed];

                //save distance for display
                lightbarDistance = guidanceLineDistanceOff;
                isobus.SetGuidanceLineDeviation(guidanceLineDistanceOff * 100);
                int currentSpeed = (int)(avgSpeed * 1000 / 3.6);  // convert from km/h to mm/s
                if (isReverse)
                {
                    currentSpeed = -currentSpeed;
                }
                isobus.SetActualSpeed(currentSpeed);
                isobus.SetTotalDistance((int)(fd.distanceUser * 1000)); // convert from meter to mm

                if (!isBtnAutoSteerOn) //32020 means auto steer is off
                {
                    guidanceLineDistanceOff = 32020;
                    p_254.pgn[p_254.status] = 0;
                }

                else p_254.pgn[p_254.status] = 1;

                if (recPath.isDrivingRecordedPath || recPath.isFollowingDubinsToPath) p_254.pgn[p_254.status] = 1;

                //mc.autoSteerData[7] = unchecked((byte)(guidanceLineDistanceOff >> 8));
                //mc.autoSteerData[8] = unchecked((byte)(guidanceLineDistanceOff));

                //convert to cm from mm and divide by 2 - lightbar
                int distanceX2;
                if (guidanceLineDistanceOff == 32020 || guidanceLineDistanceOff == 32000)
                    distanceX2 = 255;

                else
                {
                    distanceX2 = (int)(guidanceLineDistanceOff * 0.05);

                    if (distanceX2 < -127) distanceX2 = -127;
                    else if (distanceX2 > 127) distanceX2 = 127;
                    distanceX2 += 127;
                }

                p_254.pgn[p_254.lineDistance] = unchecked((byte)distanceX2);

                if (!timerSim.Enabled)
                {
                    if (isBtnAutoSteerOn && avgSpeed > vehicle.maxSteerSpeed)
                    {
                        btnAutoSteer.PerformClick();
                    }

                    // Only check min speed if it's set above 0.1 (0.0 or <0.1 = disabled)
                    if (vehicle.minSteerSpeed >= 0.1)
                    {
                        if (isBtnAutoSteerOn && avgSpeed < vehicle.minSteerSpeed)
                        {
                            minSteerSpeedTimer++;
                            if (minSteerSpeedTimer > 80)
                            {
                                btnAutoSteer.PerformClick();
                                if (isMetric)
                                    TimedMessageBox(3000, "AutoSteer Disabled", "Below Minimum Safe Steering Speed: " + vehicle.minSteerSpeed.ToString("N0") + " Kmh");
                                else
                                    TimedMessageBox(3000, "AutoSteer Disabled", "Below Minimum Safe Steering Speed: " + Speed.KmhToMph(vehicle.minSteerSpeed).ToString("N1") + " MPH");

                                Log.EventWriter("Steer Off, Below Min Steering Speed");
                            }
                        }
                        else
                        {
                            minSteerSpeedTimer = 0;
                        }
                    }
                }

                //double tanSteerAngle = Math.Tan(glm.toRadians(((double)(guidanceLineSteerAngle)) * 0.01));
                //double tanActSteerAngle = Math.Tan(glm.toRadians(mc.actualSteerAngleDegrees));

                //setAngVel = 0.277777 * avgSpeed * tanSteerAngle / vehicle.wheelbase;
                //actAngVel = glm.toDegrees(0.277777 * avgSpeed * tanActSteerAngle / vehicle.wheelbase);

                //isMaxAngularVelocity = false;
                ////greater then settings rads/sec limit steer angle
                //if (Math.Abs(setAngVel) > vehicle.maxAngularVelocity)
                //{
                //    setAngVel = vehicle.maxAngularVelocity;
                //    tanSteerAngle = 3.6 * setAngVel * vehicle.wheelbase / avgSpeed;
                //    if (guidanceLineSteerAngle < 0)
                //        guidanceLineSteerAngle = (short)(glm.toDegrees(Math.Atan(tanSteerAngle)) * -100);
                //    else
                //        guidanceLineSteerAngle = (short)(glm.toDegrees(Math.Atan(tanSteerAngle)) * 100);
                //    isMaxAngularVelocity = true;
                //}

                //setAngVel = glm.toDegrees(setAngVel);

                if (!Properties.Settings.Default.setAutoSwitchDualFixOn && isChangingDirection && ahrs.imuHeading == 99999)
                {
                    p_254.pgn[p_254.status] = 0;
                }
                //for now if backing up, turn off autosteer
                if (!isSteerInReverse)
                {
                    if (isReverse) p_254.pgn[p_254.status] = 0;
                }                

                // delay on dead zone.
                if (!(isTreePlantModeOn && isTreePlantAngleOutputOn) && p_254.pgn[p_254.status] == 1 && !isReverse
                    && Math.Abs(guidanceLineSteerAngle - mc.actualSteerAngleDegrees*100) < vehicle.deadZoneHeading)
                {
                    if (vehicle.deadZoneDelayCounter > vehicle.deadZoneDelay)
                    {
                        vehicle.isInDeadZone = true;
                    }
                }
                else
                {
                    vehicle.deadZoneDelayCounter = 0;
                    vehicle.isInDeadZone = false;
                }

                 if (!vehicle.isInDeadZone)
                {
                    p_254.pgn[p_254.steerAngleHi] = unchecked((byte)(guidanceLineSteerAngle >> 8));
                    p_254.pgn[p_254.steerAngleLo] = unchecked((byte)(guidanceLineSteerAngle));

                    // Smart WAS sample collection - guidance steer angle in degrees
                    if (!(isTreePlantModeOn && isTreePlantAngleOutputOn)) smartWAS.AddSample(guidanceLineSteerAngle * 0.01);
                }
            }

            else //Drive button is on
            {
                //fill up the auto steer array with free drive values
                p_254.pgn[p_254.speedHi] = unchecked((byte)((int)(80) >> 8));
                p_254.pgn[p_254.speedLo] = unchecked((byte)((int)(80)));

                //turn on status to operate
                p_254.pgn[p_254.status] = 1;

                //send the steer angle
                guidanceLineSteerAngle = (Int16)(vehicle.driveFreeSteerAngle * 100);

                p_254.pgn[p_254.steerAngleHi] = unchecked((byte)(guidanceLineSteerAngle >> 8));
                p_254.pgn[p_254.steerAngleLo] = unchecked((byte)(guidanceLineSteerAngle));

            }

            //out serial to autosteer module  //indivdual classes load the distance and heading deltas 
            SendPgnToLoop(p_254.pgn);

            //for average cross track error
            if (guidanceLineDistanceOff < 29000)
            {
                crossTrackError = (int)((double)crossTrackError * 0.90 + Math.Abs((double)guidanceLineDistanceOff) * 0.1);
            }
            else
            {
                crossTrackError = 0;
            }

            #endregion

            #region Youturn

            //if an outer boundary is set, then apply critical stop logic
            if (bnd.bndList != null && bnd.bndList.Count > 0)
            {
                //check if inside all fence
                if (!yt.isYouTurnBtnOn)
                {
                    mc.isOutOfBounds = !bnd.IsPointInsideFenceArea(pivotAxlePos);
                }
                else //Youturn is on
                {
                    //use the turn line made for the direction of the next turn, not while a turn is being driven
                    if (!yt.isYouTurnTriggered && bnd.isTurnLineForLeftTurn != yt.isTurnLeft)
                        bnd.SelectTurnLines(yt.isTurnLeft);

                    bool isInTurnBounds = bnd.IsPointInsideTurnArea(pivotAxlePos) != -1;
                    //Are we inside outer and outside inner all turn boundaries, no turn creation problems
                    //if we are too much off track > 1.3m, kill the diagnostic creation, start again
                    //if (!yt.isYouTurnTriggered) 
                    if (isInTurnBounds)
                    {
                        mc.isOutOfBounds = false;
                        //now check to make sure we are not in an inner turn boundary - drive thru is ok
                        if (yt.youTurnPhase != 10)
                        {
                            if (crossTrackError > 1000)
                            {
                                yt.ResetCreatedYouTurn();
                            }
                            else
                            {
                                if (trk.gArr[trk.idx].mode == TrackMode.AB)
                                {
                                    yt.BuildABLineDubinsYouTurn();
                                }
                                else yt.BuildCurveDubinsYouTurn();
                            }

                            if (yt.uTurnStyle != 1 && yt.youTurnPhase == 10)
                            {
                                yt.SmoothYouTurn(6);
                            }

                            if (yt.isTurnCreationTooClose && !yt.turnTooCloseTrigger)
                            {
                                yt.turnTooCloseTrigger = true;
                                if (sounds.isTurnSoundOn)
                                {
                                    sounds.sndUTurnTooClose.Play();
                                    Log.EventWriter("U Turn Creation Failure");
                                }
                            }
                        }
                        else if (yt.ytList.Count > 5)//wait to trigger the actual turn since its made and waiting
                        {
                            //distance from current pivot to first point of youturn pattern
                            distancePivotToTurnLine = glm.Distance(yt.ytList[2], pivotAxlePos);

                            if ((distancePivotToTurnLine <= 20.0) && (distancePivotToTurnLine >= 18.0) && !yt.isYouTurnTriggered)

                                if (!sounds.isBoundAlarming)
                                {
                                    if (sounds.isTurnSoundOn) sounds.sndBoundaryAlarm.Play();
                                    sounds.isBoundAlarming = true;
                                }

                            //if we are close enough to pattern, trigger.
                            if ((distancePivotToTurnLine <= 1.0) && (distancePivotToTurnLine >= 0) && !yt.isYouTurnTriggered)
                            {
                                yt.YouTurnTrigger();
                                sounds.isBoundAlarming = false;
                            }

                            //if (isBtnAutoSteerOn && guidanceLineDistanceOff > 300 && !yt.isYouTurnTriggered)
                            //{
                            //    yt.ResetCreatedYouTurn();
                            //}
                        }
                    }
                    else
                    {
                        if (!yt.isYouTurnTriggered)
                        {
                            yt.ResetCreatedYouTurn();
                            mc.isOutOfBounds = !bnd.IsPointInsideFenceArea(pivotAxlePos);
                        }

                    }

                    //}
                    //// here is stop logic for out of bounds - in an inner or out the outer turn border.
                    //else
                    //{
                    //    //mc.isOutOfBounds = true;
                    //    if (isBtnAutoSteerOn)
                    //    {
                    //        if (yt.isYouTurnBtnOn)
                    //        {
                    //            yt.ResetCreatedYouTurn();
                    //            //sim.stepDistance = 0 / 17.86;
                    //        }
                    //    }
                    //    else
                    //    {
                    //        yt.isTurnCreationTooClose = false;
                    //    }

                    //}
                }
            }
            else
            {
                mc.isOutOfBounds = false;
            }

            #endregion

            if (isJobStarted)
            {
                oglBack.Refresh();

                p_239.pgn[p_239.geoStop] = mc.isOutOfBounds ? (byte)1 : (byte)0;

                SendPgnToLoop(p_239.pgn);

                SendPgnToLoop(p_229.pgn);
            }

            //update main window
            oglMain.MakeCurrent();
            oglMain.Refresh();

            //stop the timer and calc how long it took to do calcs and draw
            frameTimeRough = (double)(swFrame.ElapsedTicks * 1000) / (double)System.Diagnostics.Stopwatch.Frequency;

            if (frameTimeRough > 80) frameTimeRough = 80;
            frameTime = frameTime * 0.90 + frameTimeRough * 0.1;
        }

        private void TheRest()
        {
            //positions and headings 
            CalculatePositionHeading();

            //calculate lookahead at full speed, no sentence misses
            CalculateSectionLookAhead(toolPos.northing, toolPos.easting, cosSectionHeading, sinSectionHeading);
            UpdateFrontPoints();

            //To prevent drawing high numbers of triangles, determine and test before drawing vertex
            sectionTriggerDistance = glm.Distance(pn.fix, prevSectionPos);
            contourTriggerDistance = glm.Distance(pn.fix, prevContourPos);
            gridTriggerDistance = glm.DistanceSquared(pn.fix, prevGridPos);

            if ( isLogElevation && gridTriggerDistance > 2.9 && patchCounter !=0 && isJobStarted)
            {
                //grab fix and elevation
                sbGrid.Append(
                    AppModel.CurrentLatLon.Latitude.ToString("N7", CultureInfo.InvariantCulture) + ","
                    + AppModel.CurrentLatLon.Longitude.ToString("N7", CultureInfo.InvariantCulture) + ","
                    + Math.Round((pn.altitude - vehicle.VehicleConfig.AntennaHeight),3).ToString(CultureInfo.InvariantCulture) + ","
                    + pn.fixQuality.ToString(CultureInfo.InvariantCulture) + ","
                    + pn.fix.easting.ToString("N2", CultureInfo.InvariantCulture) + ","
                    + pn.fix.northing.ToString("N2", CultureInfo.InvariantCulture) + ","
                    + pivotAxlePos.heading.ToString("N3", CultureInfo.InvariantCulture) + ","
                    + Math.Round(ahrs.imuRoll,3).ToString(CultureInfo.InvariantCulture) + 
                    "\r\n");

                prevGridPos.easting = pivotAxlePos.easting;
                prevGridPos.northing = pivotAxlePos.northing;
            }

            //contour points
            if (isJobStarted &&(contourTriggerDistance > tool.contourWidth 
                || contourTriggerDistance > sectionTriggerStepDistance))
            {
                AddContourPoints();
            }

            //section on off and points
            if (sectionTriggerDistance > sectionTriggerStepDistance && isJobStarted)
            {
                AddSectionOrPathPoints();
            }

            //test if travelled far enough for new boundary point
            if (bnd.isOkToAddPoints)
            {
                double boundaryDistance = glm.Distance(pn.fix, prevBoundaryPos);
                if (boundaryDistance > 1) AddBoundaryPoint();
            }
        }

        //all the hitch, pivot, section, trailing hitch, headings and fixes
        private void CalculatePositionHeading()
        {
            #region pivot hitch trail

            //translate from pivot position to steer axle and pivot axle position
            //translate world to the pivot axle
            pivotAxlePos.easting = pn.fix.easting - (Math.Sin(fixHeading) * vehicle.VehicleConfig.AntennaPivot);
            pivotAxlePos.northing = pn.fix.northing - (Math.Cos(fixHeading) * vehicle.VehicleConfig.AntennaPivot);
            pivotAxlePos.heading = fixHeading;

            steerAxlePos.easting = pivotAxlePos.easting + (Math.Sin(fixHeading) * vehicle.VehicleConfig.Wheelbase);
            steerAxlePos.northing = pivotAxlePos.northing + (Math.Cos(fixHeading) * vehicle.VehicleConfig.Wheelbase);
            steerAxlePos.heading = fixHeading;

            //guidance look ahead distance based on time or tool width at least             
            double guidanceLookDist = (Math.Max(tool.width * 0.5, avgSpeed * 0.277777 * guidanceLookAheadTime));
            guidanceLookPos.easting = pivotAxlePos.easting + (Math.Sin(fixHeading) * guidanceLookDist);
            guidanceLookPos.northing = pivotAxlePos.northing + (Math.Cos(fixHeading) * guidanceLookDist);
            
            //determine where the rigid vehicle hitch ends
            double hitchLengthFromPivot = tool.GetHitchLengthFromVehiclePivot();
            double hitchHeading = tool.GetHitchHeadingFromVehiclePivot(hitchLengthFromPivot);
            double hitchDistanceFromAntenna = hitchLengthFromPivot - vehicle.VehicleConfig.AntennaPivot;
            hitchPos.easting = pn.fix.easting + (Math.Sin(hitchHeading) * hitchDistanceFromAntenna);
            hitchPos.northing = pn.fix.northing + (Math.Cos(hitchHeading) * hitchDistanceFromAntenna);

            //tool attached via a trailing hitch
            if (tool.isToolTrailing)
            {
                double over;
                if (tool.isToolTBT)
                {
                    //Torriem rules!!!!! Oh yes, this is all his. Thank-you
                    if (distanceCurrentStepFix != 0)
                    {
                        tankPos.heading = Math.Atan2(hitchPos.easting - tankPos.easting, hitchPos.northing - tankPos.northing);
                        if (tankPos.heading < 0) tankPos.heading += glm.twoPI;
                    }

                    ////the tool is seriously jacknifed or just starting out so just spring it back.
                    over = Math.Abs(Math.PI - Math.Abs(Math.Abs(tankPos.heading - hitchHeading) - Math.PI));

                    if (over < 2.0 && startCounter > 50)
                    {
                        tankPos.easting = hitchPos.easting + (Math.Sin(tankPos.heading) * (tool.tankTrailingHitchLength));
                        tankPos.northing = hitchPos.northing + (Math.Cos(tankPos.heading) * (tool.tankTrailingHitchLength));
                    }

                    //criteria for a forced reset to put tool directly behind vehicle
                    if (over > 2.0 | startCounter < 51)
                    {
                        tankPos.heading = hitchHeading;
                        tankPos.easting = hitchPos.easting + (Math.Sin(tankPos.heading) * (tool.tankTrailingHitchLength));
                        tankPos.northing = hitchPos.northing + (Math.Cos(tankPos.heading) * (tool.tankTrailingHitchLength));
                    }
                }
                else
                {
                    tankPos.heading = hitchHeading;
                    tankPos.easting = hitchPos.easting;
                    tankPos.northing = hitchPos.northing;
                }

                //Torriem rules!!!!! Oh yes, this is all his. Thank-you
                if (distanceCurrentStepFix != 0)
                {
                    toolPivotPos.heading = Math.Atan2(tankPos.easting - toolPivotPos.easting, tankPos.northing - toolPivotPos.northing);
                    if (toolPivotPos.heading < 0) toolPivotPos.heading += glm.twoPI;
                }

                ////the tool is seriously jacknifed or just starting out so just spring it back.
                over = Math.Abs(Math.PI - Math.Abs(Math.Abs(toolPivotPos.heading - tankPos.heading) - Math.PI));

                if (over < 1.9 && startCounter > 50)
                {
                    toolPivotPos.easting = tankPos.easting + (Math.Sin(toolPivotPos.heading) * (tool.trailingHitchLength));
                    toolPivotPos.northing = tankPos.northing + (Math.Cos(toolPivotPos.heading) * (tool.trailingHitchLength));
                }

                //criteria for a forced reset to put tool directly behind vehicle
                if (over > 1.9 | startCounter < 51)
                {
                    toolPivotPos.heading = tankPos.heading;
                    toolPivotPos.easting = tankPos.easting + (Math.Sin(toolPivotPos.heading) * (tool.trailingHitchLength));
                    toolPivotPos.northing = tankPos.northing + (Math.Cos(toolPivotPos.heading) * (tool.trailingHitchLength));
                }

                toolPos.heading = toolPivotPos.heading;
                toolPos.easting = tankPos.easting + 
                    (Math.Sin(toolPivotPos.heading) * (tool.trailingHitchLength - tool.trailingToolToPivotLength));
                toolPos.northing = tankPos.northing + 
                    (Math.Cos(toolPivotPos.heading) * (tool.trailingHitchLength - tool.trailingToolToPivotLength));

                //backwards the calculated angle of the drawbar gets more and more wrong, forward it comes right by itself
                double drawbar = Math.Max(1.0, Math.Abs(tool.trailingHitchLength) + (tool.isToolTBT ? Math.Abs(tool.tankTrailingHitchLength) : 0));
                double part = Math.Min(1.0, Math.Abs(avgSpeed) / 3.6 * Math.Min(0.5, timeSliceOfLastFix) / drawbar);
                if (isReverse) toolKnown = Math.Max(0, toolKnown - part);
                else toolKnown += (1.0 - toolKnown) * part;
            }

            //rigidly connected to vehicle
            else
            {
                toolPivotPos.heading = hitchHeading;
                toolPivotPos.easting = hitchPos.easting;
                toolPivotPos.northing = hitchPos.northing;

                toolPos.heading = hitchHeading;
                toolPos.easting = hitchPos.easting;
                toolPos.northing = hitchPos.northing;
                toolKnown = 1;
            }

            #endregion

            //used to increase triangle countExit when going around corners, less on straight
            //pick the slow moving side edge of tool
            double distance = tool.width*0.75;
            if (distance > 5) distance = 5;
            double twist = 1.0;
            //whichever is less
            if (tool.farLeftSpeed < tool.farRightSpeed)
            {
                twist = tool.farLeftSpeed * (tool.width / 50) / tool.farRightSpeed * (50/ tool.width);
            }
            else
            {
                twist = tool.farRightSpeed * (tool.width / 50) / tool.farLeftSpeed * (50 / tool.width);
            }

            twist *= twist;
            if (twist < 0.1) twist = 0.1;
            sectionTriggerStepDistance = distance * twist;

            if (sectionTriggerStepDistance < 0.7) sectionTriggerStepDistance = 0.7;

            //finally fixed distance for making a curve line
            if (curve.isRecordingCurve) sectionTriggerStepDistance *= 0.5;

            //precalc the sin and cos of heading * -1
            sinSectionHeading = Math.Sin(-toolPivotPos.heading);
            cosSectionHeading = Math.Cos(-toolPivotPos.heading);
        }

        //calculate the extreme tool left, right velocities, each section lookahead, and whether or not its going backwards
        public void CalculateSectionLookAhead(double northing, double easting, double cosHeading, double sinHeading)
        {
            //calculate left side of section 1
            vec2 left = new vec2();
            vec2 right = left;
            double leftSpeed = 0, rightSpeed = 0;

            //speed max for section kmh*0.277 to m/s * 10 cm per pixel * 1.7 max speed
            double meterPerSecPerPixel = Math.Abs(avgSpeed) * 4.5;

            //now loop all the section rights and the one extreme left
            for (int j = 0; j < tool.numOfSections; j++)
            {
                if (j == 0)
                {
                    //only one first left point, the rest are all rights moved over to left
                    section[j].leftPoint = new vec2(cosHeading * (section[j].positionLeft) + easting, sinHeading * (section[j].positionLeft) + northing);

                    left = section[j].leftPoint - section[j].lastLeftPoint;

                    //save a copy for next time
                    section[j].lastLeftPoint = section[j].leftPoint;

                    //get the speed for left side only once
                    leftSpeed = left.GetLength() * gpsHz * 10;
                    if (leftSpeed > meterPerSecPerPixel) leftSpeed = meterPerSecPerPixel;
                }
                else
                {
                    //right point from last section becomes this left one
                    section[j].leftPoint = section[j - 1].rightPoint;
                    left = section[j].leftPoint - section[j].lastLeftPoint;

                    //save a copy for next time
                    section[j].lastLeftPoint = section[j].leftPoint;
                    
                    //Save the slower of the 2
                    if (leftSpeed > rightSpeed) leftSpeed = rightSpeed;                    
                }

                section[j].rightPoint = new vec2(cosHeading * (section[j].positionRight) + easting,
                                    sinHeading * (section[j].positionRight) + northing);

                //now we have left and right for this section
                right = section[j].rightPoint - section[j].lastRightPoint;

                //save a copy for next time
                section[j].lastRightPoint = section[j].rightPoint;

                //grab vector length and convert to meters/sec/10 pixels per meter                
                rightSpeed = right.GetLength() * gpsHz * 10;
                if (rightSpeed > meterPerSecPerPixel) rightSpeed = meterPerSecPerPixel;

                //Is section outer going forward or backward
                double head = left.HeadingXZ();

                if (head < 0) head += glm.twoPI;

                if (Math.PI - Math.Abs(Math.Abs(head - toolPivotPos.heading) - Math.PI) > glm.PIBy2)
                {
                    if (leftSpeed > 0) leftSpeed *= -1;
                }

                head = right.HeadingXZ();
                if (head < 0) head += glm.twoPI;
                if (Math.PI - Math.Abs(Math.Abs(head - toolPivotPos.heading) - Math.PI) > glm.PIBy2)
                {
                    if (rightSpeed > 0) rightSpeed *= -1;
                }

                double sped = 0;
                //save the far left and right speed in m/sec averaged over 20%
                if (j==0)
                {
                    sped = (leftSpeed * 0.1);
                    if (sped < 0.1) sped = 0.1;
                    tool.farLeftSpeed = tool.farLeftSpeed * 0.7 + sped * 0.3;
                }
                if (j == tool.numOfSections - 1)
                {
                    sped = (rightSpeed * 0.1);
                    if (sped < 0.1) sped = 0.1;
                    tool.farRightSpeed = tool.farRightSpeed * 0.7 + sped * 0.3;
                }

                //choose fastest speed
                if (leftSpeed > rightSpeed)
                {
                    sped = leftSpeed;
                    leftSpeed = rightSpeed;
                }
                else sped = rightSpeed;
                section[j].speedPixels = section[j].speedPixels * 0.7 + sped * 0.3;
            }
        }

        //perimeter and boundary point generation
        public void AddBoundaryPoint()
        {
            //save the north & east as previous
            prevBoundaryPos.easting = pn.fix.easting;
            prevBoundaryPos.northing = pn.fix.northing;

            //build the boundary line

            if (bnd.isOkToAddPoints && (!bnd.isRecBoundaryWhenSectionOn || 
                (bnd.isRecBoundaryWhenSectionOn && (manualBtnState == btnStates.On || autoBtnState == btnStates.Auto))))
            {
                if (bnd.isDrawAtPivot)
                {
                    if (bnd.isDrawRightSide)
                    {
                        //Right side
                        vec3 point = new vec3(
                            pivotAxlePos.easting + (Math.Sin(pivotAxlePos.heading - glm.PIBy2) * -bnd.createBndOffset),
                            pivotAxlePos.northing + (Math.Cos(pivotAxlePos.heading - glm.PIBy2) * -bnd.createBndOffset),
                            pivotAxlePos.heading);
                        bnd.bndBeingMadePts.Add(point);
                    }

                    //draw on left side
                    else
                    {
                        //Right side
                        vec3 point = new vec3(
                            pivotAxlePos.easting + (Math.Sin(pivotAxlePos.heading - glm.PIBy2) * bnd.createBndOffset),
                            pivotAxlePos.northing + (Math.Cos(pivotAxlePos.heading - glm.PIBy2) * bnd.createBndOffset),
                            pivotAxlePos.heading);
                        bnd.bndBeingMadePts.Add(point);
                    }
                }
                else
                {
                    //draw at tool
                    if (bnd.isDrawRightSide)
                    {
                        //Right side
                        vec3 point = new vec3(section[tool.numOfSections-1].rightPoint.easting, section[tool.numOfSections - 1].rightPoint.northing, 0);
                        bnd.bndBeingMadePts.Add(point);
                    }

                    //draw on left side
                    else
                    {
                        //Right side
                        vec3 point = new vec3(section[0].leftPoint.easting, section[0].leftPoint.northing, 0);
                        bnd.bndBeingMadePts.Add(point);
                    }
                }
            }
        }

        private void AddContourPoints()
        {
            //if (isConstantContourOn)
            {
                //record contour all the time
                //Contour Base Track.... At least One section on, turn on if not
                if (patchCounter != 0)
                {
                    //keep the line going, everything is on for recording path
                    if (ct.isContourOn) ct.AddPoint(pivotAxlePos);
                    else
                    {
                        ct.StartContourLine();
                        ct.AddPoint(pivotAxlePos);
                    }
                }

                //All sections OFF so if on, turn off
                else
                {
                    if (ct.isContourOn)
                    { ct.StopContourLine(); }
                }

                //Build contour line if close enough to a patch
                if (ct.isContourBtnOn) ct.BuildContourGuidanceLine(pivotAxlePos);
            }

            //save the north & east as previous
            prevContourPos.northing = pivotAxlePos.northing;
            prevContourPos.easting = pivotAxlePos.easting;
        }

        //add the points for section, contour line points, Area Calc feature
        private void AddSectionOrPathPoints()
        {
            if (recPath.isRecordOn)
            {
                //keep minimum speed of 1.0
                double speed = avgSpeed;
                if (avgSpeed < 1.0) speed = 1.0;
                bool autoBtn = (autoBtnState == btnStates.Auto);

                recPath.recList.Add(new CRecPathPt(pivotAxlePos.easting, pivotAxlePos.northing, pivotAxlePos.heading, speed, autoBtn));
            }

            if (curve.isRecordingCurve)
            {
                curve.desList.Add(new vec3(pivotAxlePos.easting, pivotAxlePos.northing, pivotAxlePos.heading));
            }

            //save the north & east as previous
            prevSectionPos.northing = pn.fix.northing;
            prevSectionPos.easting = pn.fix.easting;

            // if non zero, at least one section is on.
            patchCounter = 0;

            //send the current and previous GPS fore/aft corrected fix to each section
            for (int j = 0; j < triStrip.Count; j++)
            {
                if (triStrip[j] != null && triStrip[j].isDrawing)
                {
                    if (isPatchesChangingColor)
                    {
                        triStrip[j].numTriangles = 64;
                        isPatchesChangingColor = false;
                    }

                    triStrip[j].AddMappingPoint(j);
                    patchCounter++;
                }
            }

            if (frontStrip.isDrawing)
            {
                frontStrip.AddMappingPoint(0);
                patchCounter++;
            }
        }

        //the start of first few frames to initialize entire program
        private void InitializeFirstFewGPSPositions()
        {
            if (!isFirstFixPositionSet)
            {
                if (!isJobStarted)
                {
                    pn.DefineLocalPlane(AppModel.CurrentLatLon, false);
                }
                GeoCoord fixCoord = AppModel.LocalPlane.ConvertWgs84ToGeoCoord(AppModel.CurrentLatLon);
                pn.fix.northing = fixCoord.Northing;
                pn.fix.easting = fixCoord.Easting;
                //Draw a grid once we know where in the world we are.
                isFirstFixPositionSet = true;

                //most recent fixes
                prevFix = pn.fix;

                //run once and return
                isFirstFixPositionSet = true;
            }
            else
            {
                prevFix.easting = pn.fix.easting; prevFix.northing = pn.fix.northing;

                //keep here till valid data
                if (startCounter > (20))
                {
                    isGPSPositionInitialized = true;
                    lastReverseFix = pn.fix;
                }

                //in radians
                fixHeading = 0;
                toolPivotPos.heading = fixHeading;

                //send out initial zero settings
                if (isGPSPositionInitialized)
                {
                    //set display accordingly
                    isDayTime = (DateTime.Now.Ticks < sunset.Ticks && DateTime.Now.Ticks > sunrise.Ticks);

                    SetZoom();
                }
            }
        }
    }//end class
}//end namespace