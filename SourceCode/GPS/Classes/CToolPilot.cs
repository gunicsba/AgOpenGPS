//Please, if you use this, share the improvements

using System;

namespace AgOpenGPS
{
    /// <summary>
    /// Implement guidance that looks ahead. With every position the next 25 metres are driven in thought, from the place where
    /// vehicle, drawbar and implement really are now, with wheels that need time to turn. The movement of the steering wheel is
    /// improved until the implement stays as near to the line as possible, without pulling the wheels hard.
    ///
    /// Coming to the line, curves, bends to both sides and corners are all the same for it, so nothing has to be handed over.
    /// No reference to the main form, so it can be tested on its own.
    /// </summary>
    public class CToolPilot
    {
        //settings
        //1 is all for the implement, 0 all for the vehicle
        public double toolWeight = 1.0;
        //the vehicle may be this far beside the line without a penalty that hurts, metres
        public double maxShift = 1.0;
        public double calmness = 1.5;
        //a corner from here on is driven by something else, so the line goes straight on. Metres along the line, below 0 is none
        public double straightFrom = -1;
        //working point behind the axle of the implement, metres
        public double behindAxle = 0;
        //with two trailers: length of the first one and where its axle is, 0 when there is only one
        public double tankLength = 0, tankEast = 0, tankNorth = 0;
        //how far the implement is to the right of its calculated place, on side slopes
        public double slip = 0;

        //bends sharper than this are a corner: never swing out to the other side in front of it. Metres, 0 is off
        public double sharpRadius = 0;

        //results, degrees, + is right
        public double steerAngle = 0;
        public bool isActive = false;
        public double cost = 0;

        private const int Steps = 50;
        private const double step = 0.5;
        private const int Knots = 9;
        private const int Rows = 112;
        private const int Cells = Rows * Knots;
        private const int Squares = Knots * Knots;
        private const int LinePoints = 120;
        private const int LineHere = 50;

        //the wheel angle that is asked for, at these places in front of the vehicle
        private double[] place = new double[Knots];
        private double[] wheel = new double[Knots];
        private double[] tried = new double[Knots];
        private double[] older = new double[Knots];
        private bool isStarted = false;

        private double[] lineEast = new double[LinePoints];
        private double[] lineNorth = new double[LinePoints];
        private double[] rowNow = new double[Rows];
        private double[] rowTry = new double[Rows];
        private double[] slopes = new double[Cells];
        private double[] matrix = new double[Squares];
        private double[] vector = new double[Knots];

        //how it is now
        private double startEast = 0, startNorth = 0, startHeading = 0, startWheel = 0;
        private double toolStartEast = 0, toolStartNorth = 0;
        private double hitchLength = 0, trailLength = 0, base_ = 2.6, mostWheel = 30, wheelStep = 1, waitMetres = 0, lastCommand = 0;
        private double ratio = 1;
        private double cameFrom = 0;
        private const double softness = 1.0, outsideWeight = 1.0, otherSide = 2.0, closedWeight = 4.0;
        private double besideLine = 0;
        //the side where it may not go before the corner, + is right, 0 is no corner, and the place in the line where the corner is
        private double closedSide = 0;
        private int closedUntil = 0;

        public void Stop()
        {
            isActive = false;
            isStarted = false;
        }

        private void SetPlaces()
        {
            place[0] = 0;
            place[1] = 1.2;
            place[2] = 2.6;
            place[3] = 4.4;
            place[4] = 6.6;
            place[5] = 9.4;
            place[6] = 13.0;
            place[7] = 18.0;
            place[8] = 25.0;
        }

        /// <summary>
        /// Call after Measure of the line
        /// </summary>
        /// <param name="hitch">rear axle to the hitch point, + is behind</param>
        /// <param name="trail">hitch point to the axle of the implement, 0 for a mounted implement</param>
        /// <param name="wheelNow">measured, degrees</param>
        /// <param name="turnRatio">how much the vehicle turns compared to what the asked angle should give</param>
        /// <param name="wheelSpeed">degrees in a second</param>
        /// <param name="delay">seconds before the wheels begin to move</param>
        public void Update(CToolGuide line, double vehicleEast, double vehicleNorth, double heading, double toolEast, double toolNorth,
            double hitch, double trail, double wheelNow, double turnRatio, double wheelbase, double maxSteerAngle,
            double wheelSpeed, double delay, double speed, double dt)
        {
            SetPlaces();
            for (int i = 0; i < LinePoints; i++)
            {
                double along = line.vehicleAlong + ((i - LineHere) * 0.6);
                if (straightFrom >= 0 && along > straightFrom)
                {
                    line.PointAt(straightFrom - 2.0);
                    double beforeEast = line.pointEast, beforeNorth = line.pointNorth;
                    line.PointAt(straightFrom);
                    double part = (along - straightFrom) / 2.0;
                    lineEast[i] = line.pointEast + ((line.pointEast - beforeEast) * part);
                    lineNorth[i] = line.pointNorth + ((line.pointNorth - beforeNorth) * part);
                    continue;
                }
                line.PointAt(along);
                lineEast[i] = line.pointEast;
                lineNorth[i] = line.pointNorth;
            }

            FindClosedSide(line);

            startEast = vehicleEast;
            startNorth = vehicleNorth;
            startHeading = heading;
            hitchLength = hitch;
            trailLength = trail;
            toolStartEast = toolEast;
            toolStartNorth = toolNorth;
            if (trail > 0.5)
            {
                //the axle is what follows the hitch point
                double toHitchEast = (tankLength > 0.5 ? tankEast : vehicleEast - (Math.Sin(heading) * hitch)) - toolEast;
                double toHitchNorth = (tankLength > 0.5 ? tankNorth : vehicleNorth - (Math.Cos(heading) * hitch)) - toolNorth;
                double far = Math.Max(0.5, Math.Sqrt((toHitchEast * toHitchEast) + (toHitchNorth * toHitchNorth)));
                toolStartEast += toHitchEast / far * behindAxle;
                toolStartNorth += toHitchNorth / far * behindAxle;
            }
            base_ = wheelbase;
            mostWheel = maxSteerAngle;
            ratio = turnRatio;
            startWheel = Limit(wheelNow, maxSteerAngle);
            wheelStep = wheelSpeed / Math.Max(0.5, speed) * step;
            waitMetres = delay * speed;

            if (!isStarted)
            {
                for (int k = 0; k < Knots; k++) wheel[k] = startWheel * Math.Max(0, 1.0 - (place[k] / 6.0));
                lastCommand = startWheel;
                isStarted = true;
            }
            else
            {
                //go on with the plan from the position before
                for (int k = 0; k < Knots; k++) older[k] = wheel[k];
                for (int k = 0; k < Knots; k++) wheel[k] = At(older, place[k] + (speed * dt));
            }

            //only while it comes to the line
            double toolNow = line.toolDistance + slip;
            if (Math.Abs(toolNow) > 0.4) cameFrom = toolNow;
            else if (Math.Abs(toolNow) < 0.05 || toolNow * cameFrom < 0) cameFrom = 0;

            cost = Drive(wheel, rowNow);
            Polish(isActive ? 3 : 12);

            isActive = true;
            lastCommand = Limit(At(wheel, speed * dt * 0.5), maxSteerAngle);
            steerAngle = lastCommand;
        }

        /// <summary>
        /// A longer vehicle would like to swing out before a corner. In the field that is the wrong way, over the crop beside it
        /// </summary>
        private void FindClosedSide(CToolGuide line)
        {
            closedSide = 0;
            if (sharpRadius <= 0) return;
            for (double i = 0; i < 26.0; i += 1.0)
            {
                double from = line.vehicleAlong + i;
                double bend = line.LineBend(from, from + 3.0);
                if (Math.Abs(bend) * sharpRadius <= 1.0) continue;
                //a small kink is not a corner
                if (Math.Abs(line.LineBend(from, from + 8.0)) * 8.0 < 0.6) continue;
                closedSide = bend < 0 ? 1 : -1;
                closedUntil = LineHere + (int)((i + 3.0) / 0.6);
                return;
            }
        }

        private void Polish(int turns)
        {
            double careful = 0.02;
            for (int turn = 0; turn < turns; turn++)
            {
                double better = Improve(careful);
                if (better < 0) careful *= 8.0;
                else careful = Math.Max(0.002, careful * 0.3);
                if (careful > 100) break;
            }
        }

        /// <summary>
        /// One step to a better movement. Returns how much better, below 0 when it was not
        /// </summary>
        private double Improve(double careful)
        {
            const double small = 0.4;
            for (int k = 0; k < Knots; k++)
            {
                for (int i = 0; i < Knots; i++) tried[i] = wheel[i];
                double change = wheel[k] > 0 ? -small : small;
                tried[k] += change;
                Drive(tried, rowTry);
                for (int r = 0; r < Rows; r++) slopes[(r * Knots) + k] = (rowTry[r] - rowNow[r]) / change;
            }

            for (int a = 0; a < Knots; a++)
            {
                double sum = 0;
                for (int r = 0; r < Rows; r++) sum -= slopes[(r * Knots) + a] * rowNow[r];
                vector[a] = sum;
                for (int b = 0; b < Knots; b++)
                {
                    double all = 0;
                    for (int r = 0; r < Rows; r++) all += slopes[(r * Knots) + a] * slopes[(r * Knots) + b];
                    matrix[(a * Knots) + b] = all;
                }
            }
            for (int a = 0; a < Knots; a++) matrix[(a * Knots) + a] = (matrix[(a * Knots) + a] * (1.0 + careful)) + (careful * 0.01) + 1e-9;
            Solve();

            for (int k = 0; k < Knots; k++) tried[k] = Limit(wheel[k] + Limit(vector[k], 12.0), mostWheel);
            double after = Drive(tried, rowTry);
            double better = cost - after;
            if (better <= 0) return -1;

            cost = after;
            for (int k = 0; k < Knots; k++) wheel[k] = tried[k];
            for (int r = 0; r < Rows; r++) rowNow[r] = rowTry[r];
            return better;
        }

        private void Solve()
        {
            for (int p = 0; p < Knots; p++)
            {
                double pivot = matrix[(p * Knots) + p];
                for (int r = p + 1; r < Knots; r++)
                {
                    double f = matrix[(r * Knots) + p] / pivot;
                    for (int c = p; c < Knots; c++) matrix[(r * Knots) + c] -= f * matrix[(p * Knots) + c];
                    vector[r] -= f * vector[p];
                }
            }
            for (int p = Knots - 1; p >= 0; p--)
            {
                double sum = vector[p];
                for (int c = p + 1; c < Knots; c++) sum -= matrix[(p * Knots) + c] * vector[c];
                vector[p] = sum / matrix[(p * Knots) + p];
            }
        }

        private double At(double[] values, double metres)
        {
            if (metres <= 0) return values[0];
            for (int k = 1; k < Knots; k++)
            {
                if (metres > place[k]) continue;
                double part = (metres - place[k - 1]) / (place[k] - place[k - 1]);
                return values[k - 1] + ((values[k] - values[k - 1]) * part);
            }
            return values[Knots - 1];
        }

        /// <summary>
        /// Drive this movement in thought. The rows are what is not good about it, the sum of their squares is the cost
        /// </summary>
        private double Drive(double[] values, double[] rows)
        {
            double e = startEast, n = startNorth, h = startHeading, w = startWheel;
            double te = toolStartEast, tn = toolStartNorth;
            int vehiclePlace = LineHere;
            int toolPlace = Math.Max(0, LineHere - (int)((tankLength + trailLength + hitchLength + behindAxle) / 0.6) - 1);
            double fe = tankEast, fn = tankNorth;
            double sum = 0;

            for (int i = 0; i < Steps; i++)
            {
                double metres = i * step;
                double asked = metres < waitMetres ? lastCommand : Limit(At(values, metres - waitMetres), mostWheel);
                w += Limit(asked - w, wheelStep);
                double turn = Math.Tan(w * ratio * Math.PI / 180.0) / base_ * step;
                double middle = h + (turn * 0.5);
                e += Math.Sin(middle) * step;
                n += Math.Cos(middle) * step;
                h += turn;
                double hitchE = e - (Math.Sin(h) * hitchLength);
                double hitchN = n - (Math.Cos(h) * hitchLength);
                if (tankLength > 0.5)
                {
                    //the second one is pulled by the axle of the first
                    double pullE = hitchE - fe;
                    double pullN = hitchN - fn;
                    double far = Math.Max(0.1, Math.Sqrt((pullE * pullE) + (pullN * pullN)));
                    fe = hitchE - (pullE / far * tankLength);
                    fn = hitchN - (pullN / far * tankLength);
                    hitchE = fe;
                    hitchN = fn;
                }
                double workEast = hitchE;
                double workNorth = hitchN;
                if (trailLength > 0.5)
                {
                    double de = hitchE - te;
                    double dn = hitchN - tn;
                    double size = Math.Max(0.1, Math.Sqrt((de * de) + (dn * dn)));
                    te = hitchE - (de / size * trailLength);
                    tn = hitchN - (dn / size * trailLength);
                    workEast = te - (de / size * behindAxle);
                    workNorth = tn - (dn / size * behindAxle);
                }

                vehiclePlace = Beside(e, n, vehiclePlace);
                double vehicle = besideLine;
                toolPlace = Beside(workEast, workNorth, toolPlace);
                double tool = besideLine + slip;

                double outside = Math.Abs(vehicle) - maxShift;
                double v = Soft(vehicle) * (0.12 + (0.9 * (1.0 - toolWeight)));
                if (outside > 0) v += (vehicle < 0 ? -1 : 1) * outside * outsideWeight;
                if (closedSide != 0 && vehiclePlace <= closedUntil && vehicle * closedSide > 0.15)
                    v += closedSide * ((vehicle * closedSide) - 0.15) * closedWeight;
                double t = Soft(tool) * toolWeight;
                //over the line to the other side is worse than coming to it a bit later
                if (tool * cameFrom < 0) t *= otherSide;
                rows[i] = v;
                rows[Steps + i] = t;
                sum += (v * v) + (t * t);
            }

            //calm wheels
            int row = Steps * 2;
            for (int k = 1; k < Knots; k++)
            {
                double change = (values[k] - values[k - 1]) / Math.Sqrt(place[k] - place[k - 1]) * 0.035 * calmness;
                rows[row] = change;
                sum += change * change;
                row++;
            }
            double first = (values[0] - lastCommand) * 0.05 * calmness;
            rows[row] = first;
            sum += first * first;
            row++;
            while (row < Rows)
            {
                rows[row] = 0;
                row++;
            }
            return sum;
        }

        //far away counts, but not with the square of it
        private static double Soft(double metres)
        {
            return metres / Math.Sqrt(1.0 + (Math.Abs(metres) * softness));
        }

        /// <summary>
        /// Distance to the line, + is right, looking on from the place before. It never jumps to another part of the line
        /// </summary>
        private int Beside(double e, double n, int from)
        {
            int at = from;
            double de = 0, dn = 1, along = 0, size = 1;
            for (int i = 0; i < 12; i++)
            {
                de = lineEast[at + 1] - lineEast[at];
                dn = lineNorth[at + 1] - lineNorth[at];
                size = Math.Max(0.01, Math.Sqrt((de * de) + (dn * dn)));
                along = (((e - lineEast[at]) * de) + ((n - lineNorth[at]) * dn)) / size;
                if (along <= size || at >= LinePoints - 2) break;
                at++;
            }
            double beside = (((e - lineEast[at]) * dn) - ((n - lineNorth[at]) * de)) / size;
            //outside of a corner the point is the nearest
            if (along < 0 && at > 0)
            {
                double far = Math.Sqrt(((e - lineEast[at]) * (e - lineEast[at])) + ((n - lineNorth[at]) * (n - lineNorth[at])));
                beside = beside < 0 ? -far : far;
            }
            besideLine = beside;
            return at;
        }

        private static double Limit(double value, double limit)
        {
            if (value > limit) return limit;
            if (value < -limit) return -limit;
            return value;
        }
    }
}
