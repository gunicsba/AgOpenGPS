//Please, if you use this, share the improvements

using System;

namespace AgOpenGPS
{
    /// <summary>
    /// Half omega turn, the shape of a D. Leaves the line straight, turns in one direction past the next line and comes
    /// back to it with a counter turn. The side of the line it leaves stays free.
    ///
    ///  exit arc - straight along the headland - turn arc - slanted straight - entry arc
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
        //how far it goes at least past the next line
        public double bulge = 4;
        //the steepest it comes back to the line, degrees
        public double maxAngle = 80;
        //metres to go from one bend to the next
        public double soft = 2;
        //straight part before and after the turn
        public double straight = 0;

        //results
        public const int MaxPoints = 2000;
        public double[] x = new double[MaxPoints];
        public double[] y = new double[MaxPoints];
        //clockwise from the start direction, radians
        public double[] heading = new double[MaxPoints];
        public int count = 0;
        //past the next line, in front of the start, and from the start back to where it is on the line again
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
            if (width < 0.5 || exitRadius < 1 || turnRadius < 1 || entryRadius < 1) return false;

            //past the line, with the arcs right after each other when the lines are close
            double past = Math.Max(Math.Max(0, bulge), exitRadius + turnRadius - width);
            double top = width + past - exitRadius - turnRadius;

            double most = Math.Max(20, Math.Min(90, maxAngle)) * Math.PI / 180.0;
            double arcs = (turnRadius + entryRadius) * (1 - Math.Cos(most));
            double turn = most;
            double slant = 0;
            if (past < arcs) turn = Math.Acos(1 - (past / (turnRadius + entryRadius)));
            else slant = (past - arcs) / Math.Sin(most);
            angle = turn * 180.0 / Math.PI;

            double lead = Math.Max(0, straight) + Math.Max(0, soft);
            double length = (2 * lead) + (exitRadius * Math.PI * 0.5) + top + (turnRadius * ((Math.PI * 0.5) + turn))
                + slant + (entryRadius * turn);
            spacing = Math.Max(pointSpacing, length / (MaxPoints - 10));

            atX = 0;
            atY = -lead;
            atHeading = 0;
            rest = 0;
            Go(lead, 0);
            Go(exitRadius * Math.PI * 0.5, 1 / exitRadius);
            Go(top, 0);
            Go(turnRadius * ((Math.PI * 0.5) + turn), 1 / turnRadius);
            Go(slant, 0);
            Go(entryRadius * turn, -1 / entryRadius);
            back = -atY;
            Go(lead, 0);
            if (rest > spacing * 0.3) Put(atX, atY);

            Soften();
            Measure();
            return count > 10;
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

        private void Measure()
        {
            outside = 0;
            front = 0;
            for (int i = 0; i < count; i++)
            {
                outside = Math.Max(outside, x[i] - width);
                front = Math.Max(front, y[i]);
                int a = Math.Max(0, i - 1);
                int b = Math.Min(count - 1, i + 1);
                heading[i] = Math.Atan2(x[b] - x[a], y[b] - y[a]);
            }
        }
    }
}
