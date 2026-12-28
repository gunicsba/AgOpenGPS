//Please, if you use this, share the improvements

using System;

namespace AgOpenGPS
{
    /// <summary>
    /// A corner of the line that is sharper than the vehicle can drive. Normal guidance begins to turn when it is in the corner,
    /// so the vehicle goes far over it and the implement follows. Here the turn begins earlier: all the time it is calculated
    /// where the vehicle would come out when it turns now, and it turns as soon as that is only a bit past the next part of the line.
    /// Then the wheels go to their limit, like a driver does, and come back when the vehicle is nearly in the new direction.
    /// A small piece in the corner is left out. The line is never changed, only the way of the vehicle.
    ///
    /// No reference to the main form, so it can be tested on its own.
    /// </summary>
    public class CCornerTurn
    {
        //settings, metres
        public double radius = 5.0;
        public double maxPast = 3.0;

        //results
        public bool isActive = false;
        //how far it goes past the next part of the line
        public double past = 0;
        //degrees, + is right
        public double steerAngle = 0;
        //a corner in front that will be driven here, metres along the line where it begins. Below 0 when there is none
        public double cornerFrom = -1;
        //where it is on the line again
        public double exitEast = 0, exitNorth = 0;

        //the next part of the line, a place every metre
        private const int LegPoints = 40;
        private double[] east = new double[LegPoints];
        private double[] north = new double[LegPoints];
        private int here = 0;
        //behind this the places are not on the line any more
        private int lastReal = 0;
        private double side = 1;
        private double cornerSide = 1;
        //the wheels are at the limit, false on the way back to the line
        public bool isTurning = false;
        private double driven = 0;

        //result of Look
        private double over = 0, left = 0;

        //the parts of the line before and after the corner
        private double seenEast = 0, seenNorth = 0;
        private bool isSeen = false;
        private double turnedEast = 0, turnedNorth = 0;
        private double[] keptEast = new double[LegPoints];
        private double[] keptNorth = new double[LegPoints];
        private double wayEast = 0, wayNorth = 0, legEast = 0, legNorth = 0, legAlong = 0, cornerAlong = 0, beginAlong = 0, latestAlong = 0;

        private const double step = 0.5;
        //radians
        private const double leastTurn = 1.05;
        //a corner that was seen stays a corner when it looks a bit less sharp from nearer by
        private const double keepTurn = 0.75;
        private const double straighten = 0.5;
        //the turn begins at most this many times the radius before the corner, less when it may go further past
        private const double mostBefore = 1.7;
        private const double leastBefore = 0.5;
        //metres after the corner where it still begins
        private const double mostAfter = 3.0;

        public void Stop()
        {
            isActive = false;
        }

        /// <summary>
        /// Call after Measure, with the real line. Active from the moment the vehicle has to turn, until it is on the line again
        /// </summary>
        /// <param name="minRadius">sharper than this is a corner, metres</param>
        /// <param name="delayMetres">driven before the wheels begin to turn</param>
        /// <param name="bendRate">how fast the wheels turn: change of 1 / radius in every metre</param>
        /// <param name="lookAhead">metres to come back to the line</param>
        public void Update(CToolGuide line, double vehicleEast, double vehicleNorth, double heading, double minRadius,
            double delayMetres, double bendRate, double lookAhead, double wheelbase, double maxSteerAngle, double driving)
        {
            if (!isActive)
            {
                cornerFrom = -1;
                if (Math.Abs(line.vehicleDistance) > 2.5 || !FindCorner(line, minRadius))
                {
                    isSeen = false;
                    return;
                }
                if (cornerAlong - line.vehicleAlong < -mostAfter) return;
                cornerFrom = beginAlong;
                if (!IsTime(line, vehicleEast, vehicleNorth, heading, delayMetres, bendRate, lookAhead))
                {
                    //already in it and nearly turned: the line does not go straight on any more
                    if (line.vehicleAlong > latestAlong) cornerFrom = -1;
                    return;
                }
                Begin();
            }
            else if (!isTurning && driven > radius * 1.5)
            {
                //on the way back to the line the next corner can already be there
                for (int i = 0; i < LegPoints; i++)
                {
                    keptEast[i] = east[i];
                    keptNorth[i] = north[i];
                }
                int keptHere = here, keptReal = lastReal;
                double keptSide = side, keptPast = past;
                if (FindCorner(line, minRadius) && IsOtherCorner() && cornerAlong - line.vehicleAlong > -mostAfter
                    && IsTime(line, vehicleEast, vehicleNorth, heading, delayMetres, bendRate, lookAhead)) Begin();
                else
                {
                    for (int i = 0; i < LegPoints; i++)
                    {
                        east[i] = keptEast[i];
                        north[i] = keptNorth[i];
                    }
                    here = keptHere;
                    lastReal = keptReal;
                    side = keptSide;
                    past = keptPast;
                }
            }

            driven += driving;
            Look(vehicleEast, vehicleNorth, heading);
            if (left < straighten) isTurning = false;

            steerAngle = isTurning ? maxSteerAngle * side
                : Math.Max(-maxSteerAngle, Math.Min(maxSteerAngle, Math.Atan(wheelbase * Wanted(lookAhead)) * 180.0 / Math.PI * side));

            //nearly on it: implement guidance does the rest, and the next corner can be seen
            if (!isTurning && Math.Abs(over) < 0.8 && Math.Abs(left) < 0.3) isActive = false;
            //something is wrong, the normal guidance goes on
            if (driven > (radius * 5.0) + 25.0 || (isTurning && driven > (radius * 4.0) + 5.0)) isActive = false;
        }

        private void Begin()
        {
            isActive = true;
            isTurning = true;
            driven = 0;
            here = 0;
            turnedEast = seenEast;
            turnedNorth = seenNorth;
        }

        private bool IsOtherCorner()
        {
            double de = seenEast - turnedEast, dn = seenNorth - turnedNorth;
            return (de * de) + (dn * dn) > 25.0;
        }

        /// <summary>
        /// Turn now, or can it wait. Takes the part of the line after the corner
        /// </summary>
        private bool IsTime(CToolGuide line, double vehicleEast, double vehicleNorth, double heading,
            double delayMetres, double bendRate, double lookAhead)
        {
            double before = Math.Max(leastBefore, mostBefore - (0.3 * maxPast));
            if (cornerAlong - line.vehicleAlong > (radius * before) + delayMetres + (0.5 / radius / bendRate)) return false;

            //nearly turning back: a few degrees away from the corner must not make it turn to the other side
            double turn = OnSide(Angle(Math.Atan2(legEast, legNorth) - heading), cornerSide);
            if (turn * cornerSide < leastTurn * 0.6) return false;
            side = cornerSide;
            TakeLeg(line);

            Drive(vehicleEast, vehicleNorth, heading, delayMetres, bendRate, lookAhead);
            //a corner that is not so sharp never goes that far past, it would begin much too late
            //and it begins at the latest where the line begins to bend
            return past >= Math.Min(maxPast, radius * (1.0 - Math.Cos(turn)) * 0.7) || line.vehicleAlong + delayMetres >= latestAlong;
        }

        //bend to come back to the line, + is the way of the corner
        private double Wanted(double lookAhead)
        {
            return 2.0 / lookAhead * (Math.Max(-0.8, Math.Min(0.8, over / lookAhead)) + Math.Sin(Math.Max(-1.5, Math.Min(1.5, left))));
        }

        /// <summary>
        /// Only until the corner after this one, from there on straight. That one is a turn of its own
        /// </summary>
        private void TakeLeg(CToolGuide line)
        {
            bool isStraight = false;
            lastReal = 0;
            for (int i = 0; i < LegPoints; i++)
            {
                if (!isStraight && i > 2 && Math.Abs(line.LineBend(legAlong + i - 1.0, legAlong + i + 2.0)) * radius > 1.0) isStraight = true;
                if (isStraight)
                {
                    east[i] = (east[i - 1] * 2.0) - east[i - 2];
                    north[i] = (north[i - 1] * 2.0) - north[i - 2];
                    continue;
                }
                lastReal = i;
                line.PointAt(legAlong + i);
                east[i] = line.pointEast;
                north[i] = line.pointNorth;
            }
        }

        /// <summary>
        /// Where it is beside the next part of the line, and how much is still to turn
        /// </summary>
        private void Look(double vehicleEast, double vehicleNorth, double heading)
        {
            double de = 0, dn = 1;
            while (true)
            {
                de = east[here + 1] - east[here];
                dn = north[here + 1] - north[here];
                double size = Math.Max(0.01, Math.Sqrt((de * de) + (dn * dn)));
                de /= size;
                dn /= size;
                double along = ((vehicleEast - east[here]) * de) + ((vehicleNorth - north[here]) * dn);
                if (along <= size || here >= LegPoints - 2) break;
                here++;
            }
            over = -(((vehicleEast - east[here]) * dn) - ((vehicleNorth - north[here]) * de)) * side;
            left = OnSide(Angle(Math.Atan2(de, dn) - heading), side) * side;
            int exit = here < lastReal ? here : lastReal;
            exitEast = east[exit];
            exitNorth = north[exit];
        }

        /// <summary>
        /// Turn now, in thought: as sharp as possible, and then calmly to the next part of the line
        /// </summary>
        private void Drive(double vehicleEast, double vehicleNorth, double heading, double delayMetres, double bendRate, double lookAhead)
        {
            double e = vehicleEast, n = vehicleNorth, h = heading, bend = 0;
            double arc = 1.0 / radius;
            bool isFull = true;
            here = 0;
            past = 0;
            for (int i = 0; i < 80; i++)
            {
                Look(e, n, h);
                past = Math.Max(past, over);
                if (left < straighten) isFull = false;
                if (left < 0) break;

                double wanted = isFull ? arc : Math.Max(-arc, Math.Min(arc, Wanted(lookAhead)));
                if (i * step >= delayMetres) bend += Math.Max(-bendRate * step, Math.Min(bendRate * step, wanted - bend));

                h += bend * step * 0.5 * side;
                e += Math.Sin(h) * step;
                n += Math.Cos(h) * step;
                h += bend * step * 0.5 * side;
            }
            here = 0;
        }

        /// <summary>
        /// The first corner that is too sharp, with the directions before and after it
        /// </summary>
        private bool FindCorner(CToolGuide line, double minRadius)
        {
            double first = 0;
            bool isFound = false;
            if (isSeen) minRadius *= 1.15;
            for (double i = -4.0; i < 22.0; i += 1.0)
            {
                double from = line.vehicleAlong + i;
                if (Math.Abs(line.LineBend(from, from + 3.0)) * minRadius <= 1.0) continue;
                first = from;
                isFound = true;
                break;
            }
            if (!isFound) return false;

            double end = first + 3.0;
            //a rounded corner can be long, it ends where the line is not sharp for some metres
            for (double i = 1.0; i < 20.0 && first + i < end + 3.0; i += 1.0)
                if (Math.Abs(line.LineBend(first + i, first + i + 3.0)) * minRadius > 1.0) end = first + i + 3.0;

            //the direction needs some metres to be the right one
            double from1 = first - 1.0;
            double to1 = end + 2.5;
            line.PointAt(from1 - 1.5);
            double e = line.pointEast, n = line.pointNorth;
            line.PointAt(from1 + 0.5);
            double inEast = line.pointEast - e, inNorth = line.pointNorth - n;
            line.PointAt(to1 - 1.5);
            wayEast = line.pointEast;
            wayNorth = line.pointNorth;
            line.PointAt(to1 + 2.5);
            legEast = line.pointEast - wayEast;
            legNorth = line.pointNorth - wayNorth;
            double size = Math.Sqrt((legEast * legEast) + (legNorth * legNorth));
            if (size < 0.5) return false;
            legEast /= size;
            legNorth /= size;
            legAlong = to1;
            cornerAlong = (first + end) * 0.5;
            beginAlong = Math.Max(0, first - 1.0);
            latestAlong = first + 3.0 - (2.5 * Math.Max(0, Math.Min(1.0, (end - first - 6.0) / 4.0)));

            double turn = Angle(Math.Atan2(legEast, legNorth) - Math.Atan2(inEast, inNorth));
            double bent = line.LineBend(first, end);
            turn = OnSide(turn, bent < 0 ? -1 : 1);
            cornerSide = turn < 0 ? -1 : 1;
            line.PointAt(cornerAlong);
            double ce = line.pointEast - seenEast, cn = line.pointNorth - seenNorth;
            bool isSame = isSeen && (ce * ce) + (cn * cn) < 16.0;
            if (Math.Abs(turn) <= (isSame ? keepTurn : leastTurn)) return false;
            seenEast = line.pointEast;
            seenNorth = line.pointNorth;
            isSeen = true;
            return true;
        }

        /// <summary>
        /// Nearly a half turn can be measured to the wrong side, 170 degrees left looks like 190 degrees right
        /// </summary>
        private static double OnSide(double angle, double way)
        {
            if (angle * way < -2.4) angle += 2.0 * Math.PI * way;
            return angle;
        }

        private static double Angle(double angle)
        {
            while (angle > Math.PI) angle -= 2.0 * Math.PI;
            while (angle < -Math.PI) angle += 2.0 * Math.PI;
            return angle;
        }
    }
}
