//Please, if you use this, share the improvements

using System;

namespace AgOpenGPS
{
    /// <summary>
    /// Adaptive steering layer. Sits between the guidance algorithm (Pure Pursuit, Stanley or contour)
    /// and the steer angle sent to the module, and adds a limited correction to the calculated angle.
    ///
    /// Guidance calculates the angle an ideal vehicle would need. This class looks at what the vehicle
    /// really does: does it turn as much as the wheel angle says, and is the distance to the line getting smaller.
    ///
    /// Sign convention: angle + is right, distance + is right of the line, heading error + is pointing right,
    /// all as seen from the driver. No reference to the main form, so it can be tested on its own.
    /// </summary>
    public class CSteerAssist
    {
        //settings, 0 is off
        public double growthGain = 50;
        public double pullGain = 100;
        public double learnGain = 100;
        public double maxCorrection = 6;
        public double inertiaGain = 60;
        public double driftGain = 0;

        //multiplies the calculated angle, 100 is neutral
        public double steerStrength = 100;

        //the part of the calculated angle that only follows the shape of the path, it is not made stronger
        public double shapeAngle = 0;

        //results in degrees, for display
        public double learnedAngle = 0, growthAngle = 0, pullAngle = 0;
        public double inertiaAngle = 0, driftAngle = 0, strengthAngle = 0;
        public double totalCorrection = 0;
        public double errorRate = 0;

        //distance the vehicle may run beside the line on a side slope, centimetres for one degree of roll.
        //0: not known, then nothing is learned on slopes and the vehicle drifts there as it always did
        public double slopeShift = 0;

        //the place beside the line that is right for the slope now, metres
        public double slopeOffset = 0;

        //1 on flat ground, 0 on a slope
        public double flat = 1;
        public bool isActive = false;

        //1 is full correction, gets smaller when the steering starts to swing from side to side
        public double authority = 1;

        private const double growthDegPerMetreSec = 7.0;
        private const double referenceSpeed = 2.2;
        private const double minSpeed = 0.4;
        private const double maxDistance = 1.5;
        private const double maxLearnedAngle = 6.0;
        private const double maxLastingAngle = 8.0;
        private const double pullSeconds = 5.0;
        private const double smallError = 0.02;
        private const double slopeSeconds = 5.0;
        private const double slopePart = 0.7;
        private const double correctionSlewRate = 30.0;

        private double filteredDistance = 0, lastDistance = 0;
        private double sideSlip = 0, sidewaysSpeed = 0;
        private double lastWheelbase = 2.5;
        private double filteredRoll = 0, usualAngle = 0;
        private double lastVehicleHeading = 0;
        private double filteredActual = 0, filteredTurn = 0;
        private double slowSum = 0;
        private double lastOutput = 0, lastActual = 0;
        private double fastActual = 0, fastTurn = 0;
        private double swingTime = 0, swingPeak = 0, lastSwingPeak = 0;
        private int swingSide = 0;
        private bool isDistanceSeeded = false, isVehicleHeadingSeeded = false;

        /// <summary>
        /// Forget everything that belongs to the current line. The learned angle belongs to the vehicle and is kept.
        /// </summary>
        public void ResetLine()
        {
            growthAngle = 0;
            driftAngle = 0;
            strengthAngle = 0;
            totalCorrection = 0;
            errorRate = 0;
            sideSlip = 0;
            slowSum = 0;
            isDistanceSeeded = false;
            isActive = false;
        }

        /// <summary>
        /// Forget the learned angle too, needed when the wheel angle sensor zero is changed.
        /// </summary>
        public void ResetAll()
        {
            ResetLine();
            learnedAngle = 0;
            pullAngle = 0;
            usualAngle = 0;
            inertiaAngle = 0;
            authority = 1;
            isVehicleHeadingSeeded = false;
        }

        /// <summary>
        /// Call on every position before the others. Roll in degrees, 0 when there is no sensor.
        /// </summary>
        public void SetRoll(double roll, double dt)
        {
            if (dt > 0.5) dt = 0.5;
            filteredRoll += (roll - filteredRoll) * dt / (1.0 + dt);
            slopeOffset = Limit(slopeShift * 0.01 * filteredRoll, 0.3);

            flat = Limit(1.0 - ((Math.Abs(filteredRoll) - 1.5) / 1.5), 1.0);
            if (flat < 0) flat = 0;
        }

        /// <summary>
        /// Calm roll in degrees, + is the right side down
        /// </summary>
        public double Roll()
        {
            return filteredRoll;
        }

        /// <summary>
        /// Compare the turn the wheel angle should give with the turn the vehicle makes.
        /// Call on every position, also when driving by hand, not when reversing.
        /// </summary>
        public void Learn(double actualAngle, double vehicleHeading, double speed, double wheelbase, double dt)
        {
            lastActual = actualAngle;
            if (wheelbase > 0.5) lastWheelbase = wheelbase;

            if (learnGain <= 0)
            {
                learnedAngle = 0;
                usualAngle = 0;
            }

            if (dt < 0.01 || dt > 0.5 || speed < 1.0 || wheelbase < 0.5)
            {
                inertiaAngle = 0;
                isVehicleHeadingSeeded = false;
                return;
            }

            if (!isVehicleHeadingSeeded)
            {
                lastVehicleHeading = vehicleHeading;
                filteredActual = actualAngle;
                filteredTurn = actualAngle - learnedAngle;
                fastActual = filteredActual;
                fastTurn = filteredTurn;
                isVehicleHeadingSeeded = true;
                return;
            }

            double turn = vehicleHeading - lastVehicleHeading;
            lastVehicleHeading = vehicleHeading;
            if (turn > Math.PI) turn -= 2.0 * Math.PI;
            else if (turn < -Math.PI) turn += 2.0 * Math.PI;

            //wheel angle an ideal vehicle would have for this turn
            double turnAngle = Math.Atan(wheelbase * turn / dt / speed) * 180.0 / Math.PI;

            //a heading jump is not a turn
            if (Math.Abs(turnAngle) > 45) return;

            //the vehicle turns less, or later, than the wheels ask for. This is visible in the heading
            //long before the distance to the line has grown. The part already learned is not counted twice
            double fastBlend = dt / (0.4 + dt);
            fastActual += (actualAngle - fastActual) * fastBlend;
            fastTurn += (turnAngle - fastTurn) * fastBlend;
            if (inertiaGain <= 0 || actualAngle == 0) inertiaAngle = 0;
            else inertiaAngle = Limit((fastActual - fastTurn - usualAngle) * inertiaGain * 0.01 * Math.Min(1.0, referenceSpeed / speed), 5);

            double blend = dt / (1.5 + dt);
            filteredActual += (actualAngle - filteredActual) * blend;
            filteredTurn += (turnAngle - filteredTurn) * blend;

            //only close to straight, in tight turns the difference is tire slip and not an offset.
            //a sensor stuck on exactly 0 is not a measurement
            if (learnGain <= 0 || Math.Abs(filteredActual) > 6 || actualAngle == 0) return;

            double difference = Limit(filteredActual - filteredTurn, maxLearnedAngle);
            double learnBlend = dt / (16.0 * 100.0 / learnGain + dt);
            usualAngle += (difference - usualAngle) * learnBlend;

            //used for steering only when learned on flat ground, a slope must not move the zero
            learnedAngle += (difference - learnedAngle) * learnBlend * (slopeShift == 0 ? flat : 1.0);
        }

        /// <summary>
        /// Only the learned angles, for u-turns and far away from the line.
        /// </summary>
        public double CorrectLearnedOnly(double guidanceAngle, double maxSteerAngle)
        {
            ResetLine();
            totalCorrection = Limit(learnedAngle + pullAngle, maxLastingAngle) * OnSlope();
            return Limit(guidanceAngle + totalCorrection, maxSteerAngle);
        }

        /// <summary>
        /// Add the correction to the calculated steer angle. Call once per position while steering forward along a line.
        /// </summary>
        /// <param name="guidanceAngle">calculated steer angle in degrees</param>
        /// <param name="distance">distance to the line in metres</param>
        /// <param name="headingError">heading error in degrees</param>
        /// <param name="hasHeadingError">false when guidance does not supply a heading error</param>
        /// <param name="guidanceHeadingGain">degrees of steer angle guidance gives for one degree of heading error</param>
        /// <param name="speed">metres per second</param>
        /// <param name="maxSteerAngle">degrees</param>
        /// <param name="dt">seconds since the last call</param>
        public double Correct(double guidanceAngle, double distance, double headingError, bool hasHeadingError,
            double guidanceHeadingGain, double speed, double maxSteerAngle, double dt)
        {
            if (speed < minSpeed || dt < 0.01 || dt > 0.5 || Math.Abs(distance) > maxDistance)
            {
                return CorrectLearnedOnly(guidanceAngle, maxSteerAngle);
            }

            isActive = true;

            //limited, in sharp angles there is enough steering already
            double extra = (guidanceAngle - shapeAngle) * (steerStrength - 100) * 0.01 * Math.Min(1.0, referenceSpeed / speed);
            strengthAngle = Limit(extra, 5);

            //a jump bigger than the vehicle can move is a new line, a nudge or a gps correction
            if (isDistanceSeeded && Math.Abs(distance - lastDistance) > 0.1 + speed * dt)
            {
                isDistanceSeeded = false;
                growthAngle = 0;
            }
            lastDistance = distance;

            //sideways speed from the heading is fast and smooth, but it does not see slip or a side slope
            double headingSpeed = hasHeadingError ? speed * Math.Sin(headingError * Math.PI / 180.0) : 0;

            if (!isDistanceSeeded)
            {
                filteredDistance = distance;
                errorRate = headingSpeed;
                sideSlip = 0;
                sidewaysSpeed = 0.1;
                isDistanceSeeded = true;
            }
            else
            {
                double previous = filteredDistance;
                filteredDistance += (distance - filteredDistance) * dt / (0.25 + dt);
                double measuredSpeed = (filteredDistance - previous) / dt;

                if (hasHeadingError)
                {
                    //the slow measured part fills in what the heading does not see
                    sideSlip += (measuredSpeed - headingSpeed - sideSlip) * dt / (2.0 + dt);
                    errorRate = headingSpeed + sideSlip;
                }
                else errorRate += (measuredSpeed - errorRate) * dt / (0.25 + dt);
            }

            //on a slope the right place is beside the line
            double error = filteredDistance - slopeOffset;
            double side = error < 0 ? -1.0 : 1.0;
            double size = Math.Abs(error);

            //speed away from the line, negative when getting closer
            double awaySpeed = side * errorRate;

            //the same wheel angle moves the vehicle sideways faster at higher speed
            double speedScale = referenceSpeed / speed;
            if (speedScale > 1.5) speedScale = 1.5;
            else if (speedScale < 0.4) speedScale = 0.4;

            //error is growing - react at once, fade out when it stops growing
            double growthTarget = 0;
            if (size > smallError && awaySpeed > 0.01)
                growthTarget = -side * (awaySpeed - 0.01) * growthDegPerMetreSec * speedScale * growthGain * 0.01;

            if (Math.Abs(growthTarget) > Math.Abs(growthAngle) || growthTarget * growthAngle < 0) growthAngle = growthTarget;
            else growthAngle += (growthTarget - growthAngle) * dt / (0.5 + dt);

            //the vehicle keeps running beside the line: a tool on one side, soft ground, a slope.
            //learned from the distance to the line only, the wheel angle sensor has no say in this.
            //the angle is kept when the error is gone, it does not steer back to the zero of the sensor
            //the sideways speed is averaged, because in a swing it also runs beside the line for a moment at each far end
            sidewaysSpeed += (Math.Abs(errorRate) - sidewaysSpeed) * dt / (2.0 + dt);
            if (pullGain <= 0) pullAngle = 0;
            else if (Math.Abs(lastOutput - lastActual) < 4.0)
            {
                //only while it runs beside the line. Coming to the line or crossing it is not a pull
                double parallel = 1.0 - (sidewaysSpeed / 0.06);
                if (parallel < 0) parallel = 0;

                //without a known slope shift, running beside the line on a slope is left alone
                if (slopeShift == 0) parallel *= flat;

                double pullError = Limit(error, 0.1);
                double degPerMetre = guidanceHeadingGain * guidanceHeadingGain / (2.0 * lastWheelbase) * 180.0 / Math.PI;
                double step = pullError * degPerMetre * parallel * pullGain * 0.01 * dt / pullSeconds;

                //too much was learned when it is on the other side now, take that back quicker
                if (pullAngle * error > 0) step *= 2.0;
                pullAngle -= step;
            }
            pullAngle = Limit(pullAngle, maxLastingAngle);

            //the vehicle slides sideways while it points along the line, on a side slope for example.
            //point it uphill right away instead of waiting for the distance to grow
            if (hasHeadingError && driftGain > 0)
                driftAngle = -Limit(Math.Atan(sideSlip / speed) * 180.0 / Math.PI, 8) * guidanceHeadingGain * driftGain * 0.01;
            else driftAngle = 0;

            //coming to the line from far or steep the steering is at its limits, more would only make it swing.
            //the quick corrections are for driving on the line
            double near = Math.Min(1.0 - ((size - 0.2) / 0.3), 1.0 - ((Math.Abs(headingError) - 5) / 7));
            if (near > 1) near = 1;
            else if (near < 0) near = 0;
            strengthAngle *= near;

            double quick = (inertiaAngle + growthAngle) * near;
            WatchSwing(guidanceAngle + (quick * authority), dt);

            //limit the sum, and how fast it can change
            //on a side slope the vehicle finds its own place beside the line and holds the wheels a bit uphill.
            //that is right there, so only what changes is corrected. What lasts goes to nothing, and the learned
            //zero of the wheel angle sensor has no say
            double sum = (quick + driftAngle + strengthAngle) * authority;
            slowSum += (sum - slowSum) * dt / (slopeSeconds + dt);
            double lasting = OnSlope();
            double wanted = (Limit(learnedAngle + pullAngle, maxLastingAngle) * lasting)
                + Limit((sum * lasting) + ((sum - slowSum) * slopePart * (1.0 - lasting)), maxCorrection);
            totalCorrection += Limit(wanted - totalCorrection, correctionSlewRate * dt);

            double output = Limit(guidanceAngle + totalCorrection, maxSteerAngle);

            lastOutput = output;

            return output;
        }

        //1 on flat ground, 0 where only changes are corrected
        private double OnSlope()
        {
            return slopeShift == 0 ? flat : 1.0;
        }

        /// <summary>
        /// Fast swings to alternating sides mean the correction is too strong for this vehicle, speed or hydraulics.
        /// Take the correction back, and give it back slowly.
        /// </summary>
        private void WatchSwing(double angle, double dt)
        {
            const double minSwing = 1.5;
            const double maxHalfPeriod = 6.0;

            swingTime += dt;
            authority += (1.0 - authority) * dt / 60.0;

            double fromLearned = angle + learnedAngle;
            int side = fromLearned > minSwing ? 1 : (fromLearned < -minSwing ? -1 : 0);

            if (side != 0 && side != swingSide)
            {
                //the swing before was quick, and this one is not dying out
                if (swingSide != 0 && swingTime < maxHalfPeriod && lastSwingPeak > 0 && swingPeak > lastSwingPeak * 0.8)
                    authority *= 0.6;

                lastSwingPeak = swingTime < maxHalfPeriod ? swingPeak : 0;
                swingPeak = 0;
                swingTime = 0;
                swingSide = side;
            }

            swingPeak = Math.Max(swingPeak, Math.Abs(fromLearned));
        }

        private static double Limit(double value, double limit)
        {
            if (value > limit) return limit;
            if (value < -limit) return -limit;
            return value;
        }
    }
}
