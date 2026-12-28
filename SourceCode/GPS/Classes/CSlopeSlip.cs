//Please, if you use this, share the improvements

using System;

namespace AgOpenGPS
{
    /// <summary>
    /// On a side slope the vehicle goes straight but points uphill, so everything behind it is lower than it seems.
    /// The heading of the program is made equal to the way it goes, the angle between both is hidden in the offset
    /// between IMU and GPS. That offset also has an unknown and slowly drifting part. But the angle changes with the roll,
    /// and turns around on the way back, the unknown part does not. This is how both are told apart.
    ///
    /// No reference to the main form, so it can be tested on its own.
    /// </summary>
    public class CSlopeSlip
    {
        //degrees the vehicle slides for one degree of roll, + roll and + slip are to the right
        public double perDegree = 0;
        //how sure this is, degrees for one degree
        public double doubt = 1;
        //1 when it can be used
        public double sure = 0;

        //degrees the vehicle slides at this moment, + is to the right
        public double now = 0;
        //clearly more than usual here, and not only for a moment
        public bool isSliding = false;
        private double slideTime = 0;
        private const double slideBegin = 1.8, slideEnd = 0.7, slideSeconds = 3.0, smallSlide = 2.5;

        private double unknown = 0;
        private double varUnknown = 0, varBoth = 0, varSlip = 0;
        private double lastOffset = 0;
        private double straightMetres = 0, sinceLast = 0;
        private double sumOffset = 0, sumRoll = 0;
        private int sums = 0;
        private bool isKnown = false;

        //one measurement for so many metres, positions near each other have the same error
        private const double pieceMetres = 5.0;
        private const double noise = 0.8;
        //the drift of the IMU, degrees in a square root second
        private const double drift = 0.03;

        public void Reset()
        {
            isKnown = false;
            perDegree = 0;
            doubt = 1;
            sure = 0;
            now = 0;
            isSliding = false;
            slideTime = 0;
        }

        /// <param name="offset">GPS direction minus IMU direction, degrees</param>
        /// <param name="roll">degrees</param>
        /// <param name="turnRate">degrees in a second</param>
        /// <param name="speed">metres per second</param>
        public void Update(double offset, double roll, double turnRate, double speed, double dt)
        {
            if (dt <= 0 || dt > 0.5) return;

            if (!isKnown)
            {
                isKnown = true;
                unknown = offset;
                varUnknown = 25;
                varBoth = 0;
                varSlip = 0.25;
                lastOffset = offset;
                Begin();
                return;
            }

            varUnknown += drift * drift * dt;
            Watch(offset, roll, speed, dt);

            double step = Near(offset - lastOffset);
            lastOffset = offset;
            //the IMU has started again
            if (Math.Abs(step) > 5)
            {
                unknown = offset - (perDegree * roll);
                varUnknown = 25;
                varBoth = 0;
                Begin();
                return;
            }

            //the offset needs some metres after a corner until it is right again
            if (speed < 0.8 || Math.Abs(turnRate) > 3)
            {
                Begin();
                return;
            }
            straightMetres += speed * dt;
            if (straightMetres < 25) return;

            sinceLast += speed * dt;
            sumOffset += Near(offset - unknown);
            sumRoll += roll;
            sums++;
            if (sinceLast < pieceMetres) return;

            double seen = sumOffset / sums;
            double tilt = sumRoll / sums;
            sinceLast = 0;
            sumOffset = 0;
            sumRoll = 0;
            sums = 0;

            //what this piece says about both, each by how unsure it is
            double error = seen - (perDegree * tilt);
            double a = varUnknown + (varBoth * tilt);
            double b = varBoth + (varSlip * tilt);
            double all = a + (b * tilt) + (noise * noise);
            double gainUnknown = a / all;
            double gainSlip = b / all;
            unknown += gainUnknown * error;
            perDegree += gainSlip * error;
            varUnknown -= gainUnknown * a;
            varBoth -= gainUnknown * b;
            varSlip -= gainSlip * b;
            //soil and implement change during the day
            varSlip += 0.00002;

            //the vehicle never slides uphill, and more than this is a mistake
            double used = Math.Max(0, Math.Min(1.0, perDegree));
            doubt = Math.Sqrt(Math.Max(0, varSlip));
            sure = used <= 0 ? 0 : Math.Max(0, Math.Min(1, (0.16 - doubt) / 0.06));
        }

        /// <summary>
        /// How far something is to the right of where it seems, metres. Rigid behind the rear axle
        /// </summary>
        /// <param name="behind">metres, - in front of the axle</param>
        public double Shift(double roll, double behind)
        {
            double slip = Math.Max(0, Math.Min(1.0, perDegree)) * roll * sure;
            slip = Math.Max(-12, Math.Min(12, slip));
            return behind * Math.Sin(slip * Math.PI / 180.0);
        }

        /// <summary>
        /// Compare the moment with what is usual on this slope
        /// </summary>
        private void Watch(double offset, double roll, double speed, double dt)
        {
            double usual = Math.Max(0, Math.Min(1.0, perDegree)) * roll;

            //after a corner the offset is not right yet, and before it is learned there is nothing to compare with
            bool isMeasured = straightMetres >= 25 && speed >= 0.8 && doubt < 0.12;
            double wanted = isMeasured ? Near(offset - unknown) : (doubt < 0.12 ? usual : 0);
            now += (Math.Max(-12, Math.Min(12, wanted)) - now) * dt / (1.5 + dt);

            if (!isMeasured || Math.Abs(roll) < 2)
            {
                isSliding = false;
                slideTime = 0;
                return;
            }

            //only downhill
            double side = roll < 0 ? -1 : 1;
            double more = (now - usual) * side;
            bool isMore = isSliding ? more > slideEnd : (more > slideBegin && now * side > smallSlide);
            if (isMore == isSliding) slideTime = 0;
            else slideTime += dt;
            if (slideTime > slideSeconds)
            {
                isSliding = isMore;
                slideTime = 0;
            }
        }

        /// <summary>
        /// The same as Shift for this moment, for the screen
        /// </summary>
        public double ShiftNow(double behind)
        {
            return behind * Math.Sin(now * Math.PI / 180.0);
        }

        private void Begin()
        {
            straightMetres = 0;
            sinceLast = 0;
            sumOffset = 0;
            sumRoll = 0;
            sums = 0;
        }

        private static double Near(double angle)
        {
            while (angle > 180) angle -= 360;
            while (angle < -180) angle += 360;
            return angle;
        }
    }
}
