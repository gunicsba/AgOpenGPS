//Please, if you use this, share the improvements

using System;

namespace AgOpenGPS
{
    /// <summary>
    /// The heading of an IMU is a bit wrong after a corner. Then the vehicle drives beside the line for a long time,
    /// because guidance thinks it still comes nearer: 2 degrees with 4 metres look ahead are 14 centimetres.
    /// The rear axle can only go where the vehicle points at, so its positions show the real direction.
    ///
    /// No reference to the main form, so it can be tested on its own.
    /// </summary>
    public class CCourseCheck
    {
        //degrees, real direction minus the used heading, + is right
        public double error = 0;

        private double along = 0, side = 0;
        private double lastEast = 0, lastNorth = 0, lastHeading = 0;
        private bool isKnown = false;

        //metres that are looked back
        private const double window = 2.5;
        private const double maxError = 6.0;

        public void Reset()
        {
            isKnown = false;
            along = 0;
            side = 0;
            error = 0;
        }

        /// <param name="east">rear axle</param>
        /// <param name="heading">the used heading, radians</param>
        /// <param name="speed">metres per second</param>
        public void Update(double east, double north, double heading, double speed, double dt)
        {
            if (speed < 0.4 || dt < 0.01 || dt > 0.5)
            {
                Reset();
                return;
            }
            if (!isKnown)
            {
                isKnown = true;
                lastEast = east;
                lastNorth = north;
                lastHeading = heading;
                return;
            }

            double de = east - lastEast;
            double dn = north - lastNorth;
            double turn = heading - lastHeading;
            while (turn > Math.PI) turn -= 2.0 * Math.PI;
            while (turn < -Math.PI) turn += 2.0 * Math.PI;
            double middle = lastHeading + (turn * 0.5);
            double driven = Math.Sqrt((de * de) + (dn * dn));

            lastEast = east;
            lastNorth = north;
            lastHeading = heading;

            //a jump of the position or of the heading is not driving
            if (driven > (speed * dt * 2.0) + 0.1 || Math.Abs(turn) > 0.3)
            {
                Reset();
                return;
            }

            //in a tight turn the times of both sensors do not match exactly, it counts less there
            double rate = Math.Abs(turn) / dt * 180.0 / Math.PI;
            double weight = 1.0 / (1.0 + (rate * rate / 25.0));

            double keep = Math.Exp(-driven / window * weight);
            along = (along * keep) + (((de * Math.Sin(middle)) + (dn * Math.Cos(middle))) * weight);
            side = (side * keep) + (((de * Math.Cos(middle)) - (dn * Math.Sin(middle))) * weight);

            //not before there is something to compare
            double sure = along / (window * 0.6);
            if (sure > 1) sure = 1;
            else if (sure < 0) sure = 0;
            double found = along > 0.2 ? Math.Atan2(side, along) * 180.0 / Math.PI * sure : 0;
            if (found > maxError) found = maxError;
            else if (found < -maxError) found = -maxError;
            error = found;
        }
    }
}
