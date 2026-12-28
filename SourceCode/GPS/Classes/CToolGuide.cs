//Please, if you use this, share the improvements

using System;

namespace AgOpenGPS
{
    /// <summary>
    /// Puts the middle of the implement on the guidance line instead of the vehicle.
    ///
    /// A trailed implement cuts the corner. This class calculates the path the vehicle has to drive so the implement
    /// stays on the line, and the steer angle for that path. The angle a corner needs is given in advance, guidance only
    /// has to correct what is left. So a corner is followed just as well with a slow or a quick steer response.
    ///
    /// All sideways distances are + to the right, as seen in the driving direction, metres.
    /// No reference to the main form, so it can be tested on its own.
    /// </summary>
    public class CToolGuide
    {
        //settings. Hold off is the fine tuning: 100 is what the dimensions say
        public double holdOff = 100;
        //metres, + starts the swing out and the steering earlier
        public double lead = 0;
        public double maxShift = 0.5;
        //how far the implement is to the right of its calculated place, metres. On side slopes
        public double slip = 0;

        //results
        public double shift = 0;
        public double vehicleDistance = 0;
        public double toolDistance = 0;
        public bool isActive = false;
        public bool isLimited = false;
        //what it would take without the limit
        public double neededShift = 0;
        //0 on straight parts, 1 in sharp corners. For the steer response in corners
        public double cornerAmount = 0;
        //degrees, the angle for the vehicle path, and the part of it that belongs to the shape of the path
        public double steerAngle = 0;
        public double pathAngle = 0;
        //the vehicle beside its own path, and its heading error in degrees
        public double pathDistance = 0;
        public double pathHeading = 0;
        //how much the vehicle really turns for a wheel angle, 1 is as calculated
        public double turnRatio = 1;
        //the line is sharper than the vehicle can drive with the implement on it
        public bool isTooSharp = false;
        //the vehicle is not able to follow its path, metres driven like that
        public double lostMetres = 0;
        //distances are known, also when the implement is not guided
        public bool isMeasured = false;

        //the part of the line around the vehicle, in driving direction
        public const int MaxPoints = 500;
        internal double[] east = new double[MaxPoints];
        internal double[] north = new double[MaxPoints];
        internal double[] along = new double[MaxPoints];
        internal int count = 0;
        private double hereAlong = 0;
        private bool isHereKnown = false;

        //places every half metre, from behind the implement to in front of the vehicle
        private const double gridStep = 0.5;
        private const int MaxPlaces = 200;
        private double[] placeEast = new double[MaxPlaces];
        private double[] placeNorth = new double[MaxPlaces];
        private double[] nextEast = new double[MaxPlaces];
        private double[] nextNorth = new double[MaxPlaces];
        private double[] placeAlong = new double[MaxPlaces];
        private double[] placeShift = new double[MaxPlaces];
        private int places = 0;

        //the shift of the vehicle path from the line, from 5 m behind the vehicle to 15 m in front of it
        private const int PathCount = 41;
        private const int PathHere = 10;
        private double[] pathShift = new double[PathCount];
        private double[] pathEast = new double[PathCount];
        private double[] pathNorth = new double[PathCount];
        private double[] smoothShift = new double[PathCount];

        private const double correctionGain = 0.4;
        private const double maxCorrection = 0.25;
        //sideways metres for one driven metre, only to come to the path and to leave it
        private const double maxSlope = 0.10;
        //the same for swinging out, and the most the wheels go to the other side for it, degrees
        private const double maxSwing = 0.35;
        private const double maxSwingAngle = 12.0;
        //seconds the hydraulics and the vehicle need before a new angle works
        public double steerTime = 0.4;
        //1 / radius, metres
        private const double gentleCorner = 1.0 / 150.0;
        private const double sharpCorner = 1.0 / 60.0;
        private const double verySharp = 1.0 / 14.0;

        private double filteredTool = 0;
        private double engaged = 0;
        private double sharpScale = 1;
        private bool wasOnPath = false;
        private double lastAway = 0;
        private double lastDistance = 0;
        private double[] lastShift = new double[PathCount];
        private bool isLastShiftKnown = false;

        private double sumTurn = 1, sumWheel = 1;
        private double lastHeading = 0, filteredWheel = 0, filteredTurn = 0;
        private bool isHeadingKnown = false;

        //results of the last Find and PointAt
        internal double foundAlong = 0, foundDistance = 0;
        internal double pointEast = 0, pointNorth = 0;
        internal double tangentEast = 0, tangentNorth = 1;

        public void ClearLine()
        {
            count = 0;
            isHereKnown = false;
        }

        /// <summary>
        /// The last added point is the one near the vehicle. In a hairpin the other side of the line can be nearer
        /// </summary>
        public void MarkHere()
        {
            if (count < 1) return;
            hereAlong = along[count - 1];
            isHereKnown = true;
        }

        /// <summary>
        /// Add the points of the line in driving direction
        /// </summary>
        public void AddPoint(double easting, double northing)
        {
            if (count >= MaxPoints) return;
            if (count > 0)
            {
                double de = easting - east[count - 1];
                double dn = northing - north[count - 1];
                double length = Math.Sqrt((de * de) + (dn * dn));
                if (length < 0.01) return;
                along[count] = along[count - 1] + length;
            }
            else along[0] = 0;

            east[count] = easting;
            north[count] = northing;
            count++;
        }

        /// <summary>
        /// The vehicle is already where the implement needs it, no gentle begin
        /// </summary>
        public void Engage()
        {
            engaged = 1;
        }

        //how much of the implement guidance is used, 0 to 1. Little while vehicle or implement are at a big angle to the line
        private double easy = 0;
        private const double engageMetres = 3.0, easeMetres = 1.5;
        //degrees where it begins to let go, and how much more until nothing is left
        private const double easeFrom = 45.0, easeRange = 30.0;
        //from one bend into the opposite one: change the side slowly, over the whole length, or the wheels are pulled hard
        private const int snakeSmooth = 30;
        private const double snakeMost = 1.0;

        /// <summary>
        /// At a big angle the calculated way of the implement is not real, so first everything has to come near the direction of the line
        /// </summary>
        private double Ease(double heading, double toolEast, double toolNorth, double vehicleEast, double vehicleNorth, double hitch, double trail)
        {
            TangentAt(vehicleAlong);
            double most = Math.Abs(Beside(heading));
            if (trail > 0.5)
            {
                double hitchEast = vehicleEast - (Math.Sin(heading) * hitch);
                double hitchNorth = vehicleNorth - (Math.Cos(heading) * hitch);
                TangentAt(toolAlong);
                most = Math.Max(most, Math.Abs(Beside(Math.Atan2(hitchEast - toolEast, hitchNorth - toolNorth))));
            }
            most = most * 180.0 / Math.PI;
            return Math.Max(0, Math.Min(1, 1.0 - ((most - easeFrom) / easeRange)));
        }

        private double Beside(double heading)
        {
            double toEast = Math.Sin(heading);
            double toNorth = Math.Cos(heading);
            return Math.Atan2((toEast * tangentNorth) - (toNorth * tangentEast), (toEast * tangentEast) + (toNorth * tangentNorth));
        }

        /// <summary>
        /// No implement guidance now. Goes back to the line gently
        /// </summary>
        public void Release(double speed, double dt)
        {
            easy = 0;
            isActive = false;
            isLimited = false;
            isTooSharp = false;
            lostMetres = 0;
            wasOnPath = false;
            neededShift = 0;
            filteredTool = 0;
            engaged = 0;
            sharpScale = 1;
            isLastShiftKnown = false;
            isHeadingKnown = false;
            shift += Limit(-shift, maxSlope * speed * dt);
            cornerAmount -= cornerAmount * speed * dt / (0.7 + (speed * dt));
        }

        /// <summary>
        /// Switched off: nothing of it is left, the normal guidance works as if it was never there
        /// </summary>
        public void Off(double speed, double dt)
        {
            Release(speed, dt);
            shift = 0;
            cornerAmount = 0;
        }

        /// <summary>
        /// A corner of the line that can not be driven, near the implement or in front of the vehicle
        /// </summary>
        public bool IsSharp(double minRadius, double behind, double ahead)
        {
            for (double i = -behind; i < ahead; i += 1.0)
            {
                if (Math.Abs(LineBend(vehicleAlong + i, vehicleAlong + i + 3.0)) * minRadius > 1.0) return true;
            }
            return false;
        }

        /// <summary>
        /// Compare the wheel angle with the turn the vehicle makes, in corners.
        /// Tires slip and sizes are never exact, the angle for the next corner is corrected with it
        /// </summary>
        public void LearnTurn(double wheelAngle, double heading, double wheelbase, double speed, double dt)
        {
            if (speed < 1.0 || dt < 0.01 || dt > 0.5 || wheelbase < 0.5)
            {
                isHeadingKnown = false;
                return;
            }

            if (!isHeadingKnown)
            {
                isHeadingKnown = true;
                lastHeading = heading;
                filteredWheel = 0;
                filteredTurn = 0;
                return;
            }

            double turn = heading - lastHeading;
            lastHeading = heading;
            if (turn > Math.PI) turn -= 2.0 * Math.PI;
            else if (turn < -Math.PI) turn += 2.0 * Math.PI;

            double turnAngle = Math.Atan(wheelbase * turn / dt / speed) * 180.0 / Math.PI;
            if (Math.Abs(turnAngle) > 45) return;

            double blend = dt / (1.0 + dt);
            filteredWheel += (wheelAngle - filteredWheel) * blend;
            filteredTurn += (turnAngle - filteredTurn) * blend;
            if (Math.Abs(filteredWheel) < 3 || Math.Abs(filteredTurn) < 1) return;

            //about the last ten seconds in corners. The start value weighs as much as one second at five degrees
            double keep = 1.0 - (dt / 10.0);
            sumTurn = (sumTurn * keep) + (filteredTurn * filteredWheel * dt * 0.04);
            sumWheel = (sumWheel * keep) + (filteredWheel * filteredWheel * dt * 0.04);
            turnRatio = sumTurn / sumWheel;
            if (turnRatio < 0.6) turnRatio = 0.6;
            else if (turnRatio > 1.6) turnRatio = 1.6;
        }

        /// <summary>
        /// Where the vehicle and the implement are beside the line. Used on its own when the implement is only shown
        /// </summary>
        public bool Measure(double vehicleEast, double vehicleNorth, double toolEast, double toolNorth, double length)
        {
            isMeasured = false;
            if (count < 2) return false;

            double from = isHereKnown ? hereAlong - 8.0 : -1e9;
            double to = isHereKnown ? hereAlong + 8.0 : 1e9;
            Find(vehicleEast, vehicleNorth, from, to);
            vehicleAlong = foundAlong;
            vehicleDistance = foundDistance;

            Find(toolEast, toolNorth, vehicleAlong - Math.Abs(length) - 6.0, vehicleAlong + Math.Max(0, -length) + 2.0);
            toolDistance = foundDistance;
            toolAlong = foundAlong;
            isMeasured = true;
            return true;
        }

        internal double vehicleAlong = 0;
        public double toolAlong = 0;
        //the line is a way to the real line, made for the implement. Wide swings are wanted there
        public bool isApproach = false;

        /// <param name="vehicleEast">rear axle of the vehicle</param>
        /// <param name="heading">of the vehicle, radians</param>
        /// <param name="toolEast">middle of the implement</param>
        /// <param name="hitch">rear axle to hitch point, + is behind the axle, - in front of it</param>
        /// <param name="tank">length of the first trailer when there are two, 0 when not</param>
        /// <param name="trail">hitch point to implement axle, 0 for a mounted implement</param>
        /// <param name="toolBehindAxle">implement axle to the working point, + is behind</param>
        /// <param name="wantedToolDistance">where the implement should be, 0 is on the line</param>
        /// <param name="correction">0 to 1, how much of the seen implement error is corrected</param>
        /// <param name="lookAhead">look ahead distance of the guidance, metres</param>
        public void Update(double vehicleEast, double vehicleNorth, double heading, double toolEast, double toolNorth,
            double hitch, double tank, double trail, double toolBehindAxle, double wantedToolDistance,
            double correction, double lookAhead, double wheelbase, double maxSteerAngle, double speed, double dt)
        {
            if (!Measure(vehicleEast, vehicleNorth, toolEast, toolNorth, hitch + tank + trail))
            {
                Release(speed, dt);
                return;
            }

            //far from the line there is nothing to follow. In a sharp corner it is not let go that soon
            if (Math.Abs(vehicleDistance) > maxShift + (wasOnPath ? 2.5 : 1.0))
            {
                //another line was chosen when the distance jumps
                bool isLeft = wasOnPath && Math.Abs(vehicleDistance - lastDistance) < 0.7;
                Release(speed, dt);
                if (isLeft) lostMetres = 100;
                return;
            }

            lastDistance = vehicleDistance;
            isActive = true;
            engaged += speed * dt / engageMetres;
            if (engaged > 1) engaged = 1;
            easy += (Ease(heading, toolEast, toolNorth, vehicleEast, vehicleNorth, hitch, tank + trail) - easy) * speed * dt / (easeMetres + (speed * dt));
            double strength = isApproach ? 1 : engaged * easy;

            MakeVehiclePath(hitch, tank, trail, toolBehindAxle);

            //what is left is seen in the calculated position of the implement
            double toolError = Limit(toolDistance + slip - wantedToolDistance, 0.5);
            filteredTool += (toolError - filteredTool) * dt / (0.3 + dt);
            double feedback = Limit(-filteredTool * correctionGain * correction, maxCorrection);

            //sharp to one side and then to the other, not too wide there
            bool isWinding = !isApproach && IsSnake();
            double most = isWinding ? Math.Min(maxShift, snakeMost) : maxShift;

            neededShift = 0;
            for (int i = 0; i < PathCount; i++)
            {
                double wanted = pathShift[i] + feedback - slip;
                if (i >= PathHere && i <= PathHere + 10 && Math.Abs(wanted) > Math.Abs(neededShift)) neededShift = wanted;
                pathShift[i] = Limit(wanted, most) * strength * sharpScale;
            }
            isLimited = Math.Abs(neededShift) > most;

            //not steeper than a vehicle can swing out, from both sides so the top of the corner stays
            double step = (isApproach ? 0.8 : maxSwing) * gridStep;
            for (int i = 1; i < PathCount; i++) pathShift[i] = pathShift[i - 1] + Limit(pathShift[i] - pathShift[i - 1], step);
            for (int i = PathCount - 2; i >= 0; i--) pathShift[i] = pathShift[i + 1] + Limit(pathShift[i] - pathShift[i + 1], step);

            for (int turn = 0; turn < (isWinding ? snakeSmooth : 2); turn++) SmoothShift();
            KeepSteady(speed * dt);
            PlacePath();

            //when the wheels can not turn that far, go back towards the line, step by step
            double maxBend = Math.Tan(maxSteerAngle * 0.9 * Math.PI / 180.0) / wheelbase * turnRatio;
            isTooSharp = SharpestBend(6, 26) > maxBend;
            sharpScale += Limit((isTooSharp ? 0.2 : 1.0) - sharpScale, speed * dt * (isTooSharp ? 0.25 : 0.1));

            shift = pathShift[PathHere];

            //direction of the vehicle path here
            double de = pathEast[PathHere + 2] - pathEast[PathHere - 2];
            double dn = pathNorth[PathHere + 2] - pathNorth[PathHere - 2];
            double size = Math.Sqrt((de * de) + (dn * dn));
            de /= size;
            dn /= size;
            pathDistance = ((vehicleEast - pathEast[PathHere]) * dn) - ((vehicleNorth - pathNorth[PathHere]) * de);
            double off = Math.Atan2((Math.Sin(heading) * dn) - (Math.Cos(heading) * de), (Math.Sin(heading) * de) + (Math.Cos(heading) * dn));
            pathHeading = off * 180.0 / Math.PI;

            //the wheel angle that belongs to the bend a moment later, the wheels need time to get there
            double bend = PathBend((speed * steerTime) + lead);
            pathAngle = Math.Atan(wheelbase * bend) * 180.0 / Math.PI / turnRatio;

            //swinging out before a corner is steering to the other side. Needed, but only gently
            double lineBend = LineBend(vehicleAlong + 1.0, vehicleAlong + 9.0);
            if (!isApproach && lineBend * pathAngle < 0 && Math.Abs(lineBend) > gentleCorner) pathAngle = Limit(pathAngle, maxSwingAngle);

            //and the same correction pure pursuit gives beside a straight line
            double ahead = Math.Max(2.0, lookAhead);
            double fix = -((Limit(pathDistance, 0.6) / ahead) + Math.Sin(Limit(off, 1.2))) * 2.0 * wheelbase / ahead;
            steerAngle = pathAngle + (Math.Atan(fix) * 180.0 / Math.PI);

            steerAngle = Limit(steerAngle, maxSteerAngle);

            //from just behind the vehicle to a few metres in front, so the normal response is back right after the corner
            double corner = (SharpestBend(8, 20) - gentleCorner) / (sharpCorner - gentleCorner);
            if (corner > 1) corner = 1;
            else if (corner < 0) corner = 0;
            double metres = corner > cornerAmount ? 1.5 : 0.7;
            cornerAmount += (corner - cornerAmount) * speed * dt / (metres + (speed * dt));

            //only when it was on its path before and is not coming back, driving to the line is not being lost
            double away = Math.Abs(pathDistance);
            if (engaged >= 1 && away < 0.3) wasOnPath = true;
            if (!wasOnPath || (away < 1.2 && Math.Abs(off) < 1.2)) lostMetres = 0;
            else if (away >= lastAway || Math.Abs(off) > 1.2) lostMetres += speed * dt;
            lastAway = away;
        }

        /// <summary>
        /// The driver steers, or did just switch on
        /// </summary>
        public void NotLost()
        {
            wasOnPath = false;
            lostMetres = 0;
        }

        /// <summary>
        /// The path may change with every position, but never jump. What is different here and now fades out in front
        /// </summary>
        private void KeepSteady(double driven)
        {
            if (isLastShiftKnown)
            {
                double place = PathHere + (driven / gridStep);
                int i = Math.Min((int)place, PathCount - 2);
                double part = Math.Min(place - i, 1.0);
                double jump = lastShift[i] + ((lastShift[i + 1] - lastShift[i]) * part) - pathShift[PathHere];
                for (int k = 0; k < PathCount; k++)
                    pathShift[k] += jump * Math.Exp(-Math.Max(0, k - PathHere) * gridStep / 4.0);
            }

            for (int k = 0; k < PathCount; k++) lastShift[k] = pathShift[k];
            isLastShiftKnown = true;
        }

        private void SmoothShift()
        {
            for (int i = 0; i < PathCount; i++)
            {
                int a = Math.Max(0, i - 1);
                int b = Math.Min(PathCount - 1, i + 1);
                smoothShift[i] = (pathShift[a] + (2.0 * pathShift[i]) + pathShift[b]) * 0.25;
            }
            for (int i = 0; i < PathCount; i++) pathShift[i] = smoothShift[i];
        }

        private void PlacePath()
        {
            for (int i = 0; i < PathCount; i++)
            {
                TangentAt(vehicleAlong + ((i - PathHere) * gridStep));
                pathEast[i] = pointEast + (tangentNorth * pathShift[i]);
                pathNorth[i] = pointNorth - (tangentEast * pathShift[i]);
            }
        }

        private double SharpestBend(int first, int last)
        {
            double sharp = 0;
            for (int i = first; i <= last; i += 2) sharp = Math.Max(sharp, Math.Abs(BendAt(i)));
            return sharp;
        }

        private bool IsSnake()
        {
            double right = 0, left = 0;
            for (int i = -4; i < 10; i++)
            {
                double bend = LineBend(vehicleAlong + (i * 1.5), vehicleAlong + (i * 1.5) + 3.0);
                right = Math.Max(right, bend);
                left = Math.Min(left, bend);
            }
            return right > verySharp && left < -verySharp;
        }

        //1 / radius of the line between two places, + is right
        internal double LineBend(double from, double to)
        {
            TangentAt(from);
            double e0 = tangentEast, n0 = tangentNorth;
            TangentAt(to);
            return Math.Atan2((tangentEast * n0) - (tangentNorth * e0), (e0 * tangentEast) + (n0 * tangentNorth)) / (to - from);
        }

        /// <summary>
        /// Start with the implement on the line and go forward from axle to hitch to vehicle.
        /// A trailed axle always goes in the direction of its hitch point, so the hitch point is on the tangent in front of it
        /// </summary>
        private void MakeVehiclePath(double hitch, double tank, double trail, double toolBehindAxle)
        {
            double length = Math.Max(0, hitch) + tank + trail;
            double start = vehicleAlong - length - 8.0;
            places = (int)((length + 28.0 + Math.Max(0, -hitch)) / gridStep);
            if (places > MaxPlaces) places = MaxPlaces;

            for (int i = 0; i < places; i++)
            {
                PointAt(start + (i * gridStep));
                placeEast[i] = pointEast;
                placeNorth[i] = pointNorth;
            }

            //the working point behind the axle swings out, like something rigid on the vehicle
            if (Math.Abs(toolBehindAxle) > 0.1) GoRigid(toolBehindAxle);
            if (trail > 0.1) GoForward(trail);
            if (tank > 0.1) GoForward(tank);
            if (Math.Abs(hitch) > 0.1) GoRigid(hitch);

            for (int i = 0; i < places; i++)
            {
                //go along with the line, never to another part of it that comes near
                double last = i == 0 ? start + length : placeAlong[i - 1];
                Find(placeEast[i], placeNorth[i], i == 0 ? last - 6.0 : last - 0.5, i == 0 ? last + 6.0 : last + 3.0);
                placeAlong[i] = foundAlong;
                placeShift[i] = foundDistance;
            }

            int k = 0;
            for (int i = 0; i < PathCount; i++)
            {
                double at = vehicleAlong + ((i - PathHere) * gridStep);
                while (k < places - 2 && placeAlong[k + 1] < at) k++;
                double gap = placeAlong[k + 1] - placeAlong[k];
                double part = gap > 0.01 ? (at - placeAlong[k]) / gap : 0;
                if (part > 1) part = 1;
                else if (part < 0) part = 0;
                pathShift[i] = (placeShift[k] + ((placeShift[k + 1] - placeShift[k]) * part)) * holdOff * 0.01;
            }
        }

        private void GoForward(double length)
        {
            for (int i = 0; i < places; i++)
            {
                PlaceTangent(i);
                nextEast[i] = placeEast[i] + (tangentEast * length);
                nextNorth[i] = placeNorth[i] + (tangentNorth * length);
            }
            TakeNext();
        }

        //the front end goes along its own path, what is behind it swings out by bend * length^2 / 2
        private void GoRigid(double length)
        {
            for (int i = 0; i < places; i++)
            {
                int a = Math.Max(0, i - 3);
                int b = Math.Min(places - 1, i + 3);
                PlaceTangent(a);
                double e0 = tangentEast, n0 = tangentNorth;
                PlaceTangent(b);
                double span = (b - a) * gridStep;
                double bendEast = (tangentEast - e0) / span;
                double bendNorth = (tangentNorth - n0) / span;
                PlaceTangent(i);
                nextEast[i] = placeEast[i] + (tangentEast * length) + (bendEast * length * length);
                nextNorth[i] = placeNorth[i] + (tangentNorth * length) + (bendNorth * length * length);
            }
            TakeNext();
        }

        private void TakeNext()
        {
            for (int i = 0; i < places; i++)
            {
                placeEast[i] = nextEast[i];
                placeNorth[i] = nextNorth[i];
            }
        }

        //over three metres, a drawn line is never perfectly smooth
        private void PlaceTangent(int i)
        {
            int half = Math.Min(3, Math.Min(i, places - 1 - i));
            int a = half > 0 ? i - half : Math.Max(0, i - 1);
            int b = half > 0 ? i + half : Math.Min(places - 1, i + 1);
            SetTangent(placeEast[b] - placeEast[a], placeNorth[b] - placeNorth[a]);
        }

        internal void TangentAt(double position)
        {
            PointAt(position - 1.5);
            double e0 = pointEast, n0 = pointNorth;
            PointAt(position + 1.5);
            SetTangent(pointEast - e0, pointNorth - n0);
            PointAt(position);
        }

        private void SetTangent(double de, double dn)
        {
            double size = Math.Sqrt((de * de) + (dn * dn));
            if (size < 0.001) return;
            tangentEast = de / size;
            tangentNorth = dn / size;
        }

        //1 / radius of the vehicle path, + is right
        private double PathBend(double inFront)
        {
            double place = PathHere + (inFront / gridStep);
            if (place < 4) place = 4;
            else if (place > PathCount - 6) place = PathCount - 6;
            int i = (int)place;
            double part = place - i;
            return (BendAt(i) * (1.0 - part)) + (BendAt(i + 1) * part);
        }

        private double BendAt(int i)
        {
            double e1 = pathEast[i] - pathEast[i - 4], n1 = pathNorth[i] - pathNorth[i - 4];
            double e2 = pathEast[i + 4] - pathEast[i], n2 = pathNorth[i + 4] - pathNorth[i];
            double e3 = pathEast[i + 4] - pathEast[i - 4], n3 = pathNorth[i + 4] - pathNorth[i - 4];
            double sizes = Math.Sqrt(((e1 * e1) + (n1 * n1)) * ((e2 * e2) + (n2 * n2)) * ((e3 * e3) + (n3 * n3)));
            if (sizes < 0.001) return 0;
            return 2.0 * ((e2 * n1) - (n2 * e1)) / sizes;
        }

        //the line goes straight on at both ends
        internal void PointAt(double position)
        {
            int i = 0;
            while (i < count - 2 && along[i + 1] < position) i++;
            double part = (position - along[i]) / (along[i + 1] - along[i]);
            pointEast = east[i] + ((east[i + 1] - east[i]) * part);
            pointNorth = north[i] + ((north[i + 1] - north[i]) * part);
        }

        //nearest place on the line between two distances along it
        internal void Find(double easting, double northing, double from, double to)
        {
            double nearest = double.MaxValue;
            for (int i = 0; i < count - 1; i++)
            {
                if (i < count - 2 && along[i + 1] < from) continue;
                if (nearest < double.MaxValue && along[i] > to) break;
                double length = along[i + 1] - along[i];
                double de = (east[i + 1] - east[i]) / length;
                double dn = (north[i + 1] - north[i]) / length;
                double pe = easting - east[i];
                double pn = northing - north[i];

                double u = (pe * de) + (pn * dn);
                if (i > 0 && u < 0) u = 0;
                if (i < count - 2 && u > length) u = length;
                if (along[i] + u > to) u = to - along[i];
                if (along[i] + u < from) u = from - along[i];

                double oe = pe - (de * u);
                double on = pn - (dn * u);
                double size = (oe * oe) + (on * on);
                if (size < nearest)
                {
                    nearest = size;
                    foundAlong = along[i] + u;
                    foundDistance = Math.Sqrt(size) * ((pe * dn) - (pn * de) < 0 ? -1.0 : 1.0);
                }
            }
        }

        private static double Limit(double value, double limit)
        {
            if (value > limit) return limit;
            if (value < -limit) return -limit;
            return value;
        }
    }
}
