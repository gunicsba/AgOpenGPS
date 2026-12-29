//Please, if you use this, share the improvements

using System;
using System.Collections.Generic;

namespace AgOpenGPS
{
    /// <summary>
    /// Half omega turn, the shape of a D. Leaves the line straight, turns in one direction past the next line and comes
    /// back to it with a counter turn. The side of the line it leaves stays free.
    ///
    ///  exit arc - straight along the headland - turn arc - slanted straight - entry arc
    ///
    /// With a negative bulge it is driven the other way round: the wide part is on the side of the line it leaves, and it
    /// comes straight onto the next line.
    ///
    /// Straights are only there when they are needed. Made for a turn to the right that starts at 0,0 and goes up (y).
    /// No reference to the main form, so it can be tested on its own.
    /// </summary>
    public class CHalfOmega
    {
        //metres, between the two lines
        public double width = 6;
        public double exitRadius = 8;
        public double turnRadius = 8;
        public double entryRadius = 8;
        //how far it goes at least past the next line, negative is past the line it leaves
        public double bulge = 4;
        //the steepest it comes back to the line, degrees
        public double maxAngle = 80;
        //metres to go from one bend to the next. With 4 the wheels have to turn 54 degrees in 2.6 s at 8 km/h, less is
        //too fast for a steering motor
        public double soft = 4;
        //direction of the headland, clockwise from the start direction. 90 degrees is square to the lines, less when the
        //next line is longer
        public double headland = Math.PI * 0.5;
        //straight part before and after the turn
        public double straight = 0;

        //results
        public const int MaxPoints = 2000;
        public double[] x = new double[MaxPoints];
        public double[] y = new double[MaxPoints];
        //clockwise from the start direction, radians
        public double[] heading = new double[MaxPoints];
        public int count = 0;
        //past the next line (or the line it leaves), in front of the start, and from the start back to where it is on the line again
        public double outside = 0;
        public double front = 0;
        public double back = 0;
        public double angle = 0;

        private double[] nextX = new double[MaxPoints];
        private double[] nextY = new double[MaxPoints];

        //where the last part ended, and what is left until the next point
        private double atX = 0, atY = 0, atHeading = 0, rest = 0, spacing = 0.5;

        public bool Make(double pointSpacing)
        {
            count = 0;
            bool isReversed = bulge < 0;
            double firstRadius = isReversed ? entryRadius : exitRadius;
            double lastRadius = isReversed ? exitRadius : entryRadius;
            if (width < 0.5 || exitRadius < 1 || turnRadius < 1 || entryRadius < 1) return false;

            //past the line, with the arcs right after each other when the lines are close
            double along = isReversed ? Math.PI - headland : headland;
            double cosAlong = Math.Cos(along);
            double bends = (firstRadius * (1 - cosAlong)) + (turnRadius * (1 + cosAlong));
            double past = Math.Max(Math.Abs(bulge), bends - width);
            double top = (width + past - bends) / Math.Sin(along);

            double most = Math.Max(20, Math.Min(90, maxAngle)) * Math.PI / 180.0;
            double arcs = (turnRadius + lastRadius) * (1 - Math.Cos(most));
            double turn = most;
            double slant = 0;
            if (past < arcs) turn = Math.Acos(1 - (past / (turnRadius + lastRadius)));
            else slant = (past - arcs) / Math.Sin(most);
            angle = turn * 180.0 / Math.PI;

            double lead = Math.Max(0, straight) + Math.Max(0, soft);
            double length = (2 * lead) + (firstRadius * along) + top + (turnRadius * (Math.PI - along + turn))
                + slant + (lastRadius * turn);
            spacing = Math.Max(pointSpacing, length / (MaxPoints - 10));

            atX = 0;
            atY = -lead;
            atHeading = 0;
            rest = 0;
            Go(lead, 0);
            Go(firstRadius * along, 1 / firstRadius);
            Go(top, 0);
            Go(turnRadius * (Math.PI - along + turn), 1 / turnRadius);
            Go(slant, 0);
            Go(lastRadius * turn, -1 / lastRadius);
            back = -atY;
            Go(lead, 0);
            if (rest > spacing * 0.3) Put(atX, atY);

            Soften();
            if (isReversed) Reverse();
            Measure();
            return count > 10;
        }

        /// <summary>
        /// Angle between the lines and the headland in degrees, 90 is square
        /// </summary>
        public static double SharpAngle(double headland)
        {
            return 90 - Math.Abs(90 - (headland * 180.0 / Math.PI));
        }

        /// <summary>
        /// The bulge for this headland.
        /// isAutoSide: past the next line when that one is longer, past the line it leaves when it is shorter. Nearly square
        /// there is no better side and the sign of the setting is used.
        /// isAutoSize: nothing at plainAbove, more when the headland is more slanted, all of it at 20 degrees.
        /// </summary>
        public static double FindBulge(double setting, bool isAutoSide, bool isAutoSize, double plainAbove, double headland)
        {
            const double fullBelow = 20;
            double angle = SharpAngle(headland);
            double result = setting;
            if (isAutoSide && angle < 85) result = headland < Math.PI * 0.5 ? Math.Abs(setting) : -Math.Abs(setting);
            if (isAutoSize)
                result *= Math.Max(0, Math.Min(1, (plainAbove - angle) / Math.Max(1, plainAbove - fullBelow)));
            return result;
        }

        /// <summary>
        /// Direction of the turn line between the line it leaves and the next one, for headland. Follows the turn line from
        /// the segment where the line crosses it until it is at the next line, square to the lines when it never gets there
        /// </summary>
        public static double FindHeadland(List<vec3> turnLine, int segment, vec3 crossing, double head, bool turnLeft, double width)
        {
            const double square = Math.PI * 0.5;
            //only to keep the numbers sane, the lines nearly never meet the turn line here
            const double most = Math.PI * 87 / 180;
            int count = turnLine.Count;
            if (count < 3 || segment < 0 || segment >= count || width < 0.5) return square;

            double sin = Math.Sin(head);
            double cos = Math.Cos(head);
            double side = turnLeft ? -1 : 1;
            double shortest = double.MaxValue;
            double found = square;

            for (int step = -1; step <= 1; step += 2)
            {
                double lastAcross = 0, lastForward = 0, length = 0;
                int index = step > 0 ? segment + 1 : segment;
                for (int i = 0; i < count && length < shortest; i++, index += step)
                {
                    vec3 point = turnLine[((index % count) + count) % count];
                    double east = point.easting - crossing.easting;
                    double north = point.northing - crossing.northing;
                    double across = ((east * cos) - (north * sin)) * side;
                    double forward = (east * sin) + (north * cos);
                    double part = Math.Sqrt(((across - lastAcross) * (across - lastAcross))
                        + ((forward - lastForward) * (forward - lastForward)));
                    if (across >= width)
                    {
                        double share = (width - lastAcross) / (across - lastAcross);
                        length += part * share;
                        if (length < shortest)
                        {
                            shortest = length;
                            found = Math.Atan2(width, lastForward + ((forward - lastForward) * share));
                        }
                        break;
                    }
                    length += part;
                    lastAcross = across;
                    lastForward = forward;
                }
            }
            return Math.Max(square - most, Math.Min(square + most, found));
        }

        //bend is 1 / radius, + is right
        private void Go(double length, double bend)
        {
            if (length <= 0) return;
            double from = rest > 0 ? spacing - rest : 0;
            double done = from;
            for (; done < length; done += spacing) Put(PlaceX(done, bend), PlaceY(done, bend));
            rest = length - (done - spacing);

            double endX = PlaceX(length, bend);
            double endY = PlaceY(length, bend);
            atX = endX;
            atY = endY;
            atHeading += length * bend;
        }

        private double PlaceX(double length, double bend)
        {
            if (bend == 0) return atX + (Math.Sin(atHeading) * length);
            return atX + ((Math.Cos(atHeading) - Math.Cos(atHeading + (length * bend))) / bend);
        }

        private double PlaceY(double length, double bend)
        {
            if (bend == 0) return atY + (Math.Cos(atHeading) * length);
            return atY + ((Math.Sin(atHeading + (length * bend)) - Math.Sin(atHeading)) / bend);
        }

        private void Put(double px, double py)
        {
            if (count >= MaxPoints) return;
            x[count] = px;
            y[count] = py;
            count++;
        }

        /// <summary>
        /// The wheels need time to turn, an average of the places around it makes the bend come and go slowly
        /// </summary>
        private void Soften()
        {
            int half = (int)((soft * 0.5 / spacing) + 0.5);
            if (half < 1) return;

            for (int turn = 0; turn < 2; turn++)
            {
                for (int i = 0; i < count; i++)
                {
                    int reach = Math.Min(half, Math.Min(i, count - 1 - i));
                    double sumX = 0;
                    double sumY = 0;
                    for (int k = i - reach; k <= i + reach; k++)
                    {
                        sumX += x[k];
                        sumY += y[k];
                    }
                    nextX[i] = sumX / ((2 * reach) + 1);
                    nextY[i] = sumY / ((2 * reach) + 1);
                }
                for (int i = 0; i < count; i++)
                {
                    x[i] = nextX[i];
                    y[i] = nextY[i];
                }
            }
        }

        /// <summary>
        /// The same way driven from the end to the start, mirrored so it is a turn to the right again
        /// </summary>
        private void Reverse()
        {
            Array.Reverse(x, 0, count);
            Array.Reverse(y, 0, count);
            for (int i = 0; i < count; i++)
            {
                x[i] = width - x[i];
                y[i] += back;
            }
            back = -back;
        }

        /// <summary>
        /// Points in the middle of the arc out of the line, in the middle of the arc onto the next line, and where the turn is widest
        /// </summary>
        public void FindArcs(out int exit, out int entry, out int widest)
        {
            double wayBack = angle * Math.PI / 180.0;
            double exitTurn = bulge < 0 ? wayBack : headland;
            double entryTurn = bulge < 0 ? Math.PI - headland : wayBack;

            //it begins with heading 0 and ends with half a circle
            exit = 0;
            while (exit < count - 1 && Math.Abs(heading[exit]) < exitTurn * 0.5) exit++;
            entry = Math.Max(0, count - 1);
            while (entry > exit && Math.PI - Math.Abs(heading[entry]) < entryTurn * 0.5) entry--;

            widest = 0;
            for (int i = 1; i < count; i++)
                if (bulge < 0 ? x[i] < x[widest] : x[i] > x[widest]) widest = i;
        }

        private void Measure()
        {
            outside = 0;
            front = 0;
            for (int i = 0; i < count; i++)
            {
                outside = Math.Max(outside, Math.Max(x[i] - width, -x[i]));
                front = Math.Max(front, y[i]);
                int a = Math.Max(0, i - 1);
                int b = Math.Min(count - 1, i + 1);
                heading[i] = Math.Atan2(x[b] - x[a], y[b] - y[a]);
            }
        }
    }
}
