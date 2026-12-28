//Please, if you use this, share the improvements

using System;

namespace AgOpenGPS
{
    /// <summary>
    /// Measures how the wheels and the vehicle follow during normal work and suggests one careful step.
    /// It only watches, it never moves the wheels. One group of settings is changed at a time, in this order:
    /// 1. hydraulics (P gain, min and max PWM), because everything else depends on wheels that follow
    /// 2. adaptive correction (strength, inertia)
    /// 3. pure pursuit look ahead (hold or speed factor), only when 2 has nothing more to give
    /// The integral is never touched, on hills it often has to stay 0.
    /// It remembers the best run at about the same speed, and suggests to go back when a change made it worse.
    /// No reference to the main form, so it can be tested on its own.
    /// </summary>
    public class CSteerAutoTune
    {
        public const int StateIdle = 0;
        public const int StateMeasuring = 1;
        public const int StateReady = 2;

        public const int ResultGood = 0;
        public const int ResultStronger = 1;
        public const int ResultSwinging = 2;
        public const int ResultSlowHydraulics = 3;
        public const int ResultWorseThanBefore = 4;
        public const int ResultBest = 5;
        public const int ResultTooRough = 6;
        public const int ResultGainSlow = 7;
        public const int ResultGainStuck = 8;
        public const int ResultGainHunting = 9;
        public const int ResultLookAhead = 10;
        public const int ResultAcquire = 11;

        //places in the lists of values
        public const int Strength = 0;
        public const int Inertia = 1;
        public const int Growth = 2;
        public const int Hold = 3;
        public const int SpeedFactor = 4;
        public const int Acquire = 5;
        public const int GainP = 6;
        public const int MinPwm = 7;
        public const int MaxPwm = 8;
        public const int SlopeShift = 9;
        public const int ValueCount = 10;

        //why nothing is measured now
        public const int WaitNothing = 0;
        public const int WaitSteerOff = 1;
        public const int WaitReverse = 2;
        public const int WaitOtherMode = 3;
        public const int WaitNoLine = 4;
        public const int WaitTurn = 5;
        public const int WaitSlow = 6;
        public const int WaitFar = 7;
        public const int WaitCorner = 8;

        public const double NeededSeconds = 90;

        private const int MaxSamples = 4000;
        private const int MinSamples = 200;

        //the steps that can be tried
        private const int StepNone = 0;
        private const int StepStronger = 1;
        private const int StepCalmer = 2;
        private const int StepShorter = 3;
        private const int StepLonger = 4;
        private const int StepMoreP = 5;
        private const int StepLessP = 6;
        private const int StepMoreMin = 7;
        private const int StepMoreMax = 8;
        private const int StepSofter = 9;
        private const int StepCount = 10;

        //state and results
        public int state = 0;
        public int result = 0;
        public double seconds = 0;
        public int timesLost = 0;
        public double errorCm = 0, averageSpeed = 0, steerDelay = 0, swingShare = 0;
        public double huntShare = 0, stuckShare = 0, fullShare = 0, overshootCm = 0;
        public bool isDelayKnown = false;
        public int waitingFor = 0;

        //goes up with every position, stands still when there is no gps
        public int positions = 0;

        //the settings during the measurement, and the suggested ones
        public double[] now = new double[ValueCount];
        public double[] next = new double[ValueCount];

        //the best run so far, and which way did not help from there
        private double[] best = new double[ValueCount];
        private bool[] isTried = new bool[StepCount];
        private double bestErrorCm = 0, bestSpeed = 0, lastDelay = 0, lastHunt = 0, lastStuck = 0;
        private bool isBestKnown = false, isPurePursuit = true;
        private int lastStep = 0;

        private double[] command = new double[MaxSamples];
        private double[] actual = new double[MaxSamples];
        private double[] pwm = new double[MaxSamples];
        private double[] beside = new double[MaxSamples];
        private double[] rolls = new double[MaxSamples];
        private int[] part = new int[MaxSamples];
        private int count = 0, partNumber = 0;
        private double sumSpeed = 0, sumSwing = 0;
        private bool isOnLine = false;
        private double comingFrom = 0;

        /// <param name="values">the settings in use now, see the places above</param>
        /// <param name="isPurePursuitUsed">the look ahead settings do nothing in Stanley mode</param>
        public void Start(double[] values, bool isPurePursuitUsed)
        {
            for (int i = 0; i < ValueCount; i++) now[i] = values[i];
            isPurePursuit = isPurePursuitUsed;
            count = 0;
            partNumber = 0;
            seconds = 0;
            sumSpeed = 0;
            sumSwing = 0;
            timesLost = 0;
            overshootCm = 0;
            comingFrom = 0;
            isOnLine = false;
            waitingFor = WaitNothing;
            state = StateMeasuring;
        }

        public void Cancel()
        {
            //a suggestion that is not used says nothing about that way
            lastStep = StepNone;
            state = StateIdle;
        }

        /// <summary>
        /// The suggestion is in use now
        /// </summary>
        public void Applied()
        {
            state = StateIdle;
        }

        /// <summary>
        /// Not on the line now, a turn for example. What was measured is kept.
        /// </summary>
        public void Pause(int reason)
        {
            positions++;
            waitingFor = reason;
            if (state == StateMeasuring) partNumber++;
            isOnLine = false;
            comingFrom = 0;
        }

        /// <param name="commandAngle">angle sent to the module, degrees</param>
        /// <param name="actualAngle">angle of the wheels, degrees</param>
        /// <param name="pwmNow">what the module gives to the valve, 0 to 255</param>
        /// <param name="distance">distance to the line, metres</param>
        /// <param name="roll">degrees, 0 when there is no sensor</param>
        /// <param name="speed">metres per second</param>
        /// <param name="authority">1 when the steering does not swing</param>
        /// <param name="dt">seconds</param>
        public void Add(double commandAngle, double actualAngle, double pwmNow, double distance, double roll, double speed,
            double authority, double dt)
        {
            positions++;
            waitingFor = speed < 0.55 ? WaitSlow : (Math.Abs(distance) > 0.8 ? WaitFar : WaitNothing);
            if (state != StateMeasuring) return;

            WatchAcquire(distance);

            //coming to the line is not following the line
            if (speed < 0.55 || dt < 0.01 || dt > 0.5 || Math.Abs(distance) > 0.8)
            {
                //steered away from the line, that is not a setting to work with
                if (isOnLine && Math.Abs(distance) > 0.8) timesLost++;
                partNumber++;
                isOnLine = false;
                if (timesLost >= 3) Finish();
                return;
            }

            isOnLine = true;
            command[count] = commandAngle;
            actual[count] = actualAngle;
            pwm[count] = Math.Abs(pwmNow);
            beside[count] = distance;
            rolls[count] = roll;
            part[count] = partNumber;
            count++;

            seconds += dt;
            sumSpeed += speed;
            if (authority < 0.8) sumSwing += 1;

            if (count >= MaxSamples || (seconds >= NeededSeconds && count >= MinSamples)) Finish();
        }

        /// <summary>
        /// How far it goes over the line after coming from more than half a metre
        /// </summary>
        private void WatchAcquire(double distance)
        {
            if (Math.Abs(distance) > 0.5) comingFrom = distance;
            else if (comingFrom * distance < 0) overshootCm = Math.Max(overshootCm, Math.Abs(distance) * 100);
            else if (comingFrom != 0 && overshootCm > 0 && Math.Abs(distance) < 0.02) comingFrom = 0;
        }

        private void Finish()
        {
            int n = Math.Max(count, 1);
            MeasureError();
            averageSpeed = sumSpeed / n;
            swingShare = sumSwing / n;

            isDelayKnown = false;
            steerDelay = 0;
            huntShare = 0;
            stuckShare = 0;
            fullShare = 0;
            if (count >= MinSamples)
            {
                MeasureDelay(seconds / count);
                MeasureWheels(seconds / count);
            }

            Suggest();

            //the slope shift only says where the right place is, it can go together with any other step
            if (isSlopeFound && timesLost < 3) next[SlopeShift] = slopeFound;
            state = StateReady;
        }

        /// <summary>
        /// The distance to the line, without the part that belongs to the side slope.
        /// Running beside the line on a slope is wanted there, it must not lead to stronger steering
        /// </summary>
        private void MeasureError()
        {
            slopeFound = now[SlopeShift];
            isSlopeFound = false;
            errorCm = 0;
            if (count == 0) return;

            double sr = 0, sd = 0, srr = 0, sdd = 0, srd = 0;
            for (int i = 0; i < count; i++)
            {
                sr += rolls[i];
                sd += beside[i];
                srr += rolls[i] * rolls[i];
                sdd += beside[i] * beside[i];
                srd += rolls[i] * beside[i];
            }

            double n = count;
            double rollSpread = (srr / n) - (sr / n * sr / n);
            double distanceSpread = (sdd / n) - (sd / n * sd / n);
            double together = (srd / n) - (sr / n * sd / n);

            //enough different slopes, and the distance really goes with the slope
            if (count >= MinSamples && rollSpread > 1.0 && distanceSpread > 0
                && Math.Abs(together) > 0.6 * Math.Sqrt(rollSpread * distanceSpread))
            {
                double shift = together / rollSpread * 100;
                if (Math.Abs(shift) <= 5)
                {
                    slopeFound = Math.Round(shift * 10) / 10;
                    isSlopeFound = true;
                }
            }

            double sum = 0;
            for (int i = 0; i < count; i++)
            {
                double rest = beside[i] - (slopeFound * 0.01 * rolls[i]);
                sum += rest * rest;
            }

            errorCm = Math.Sqrt(sum / n) * 100;
        }

        private double slopeFound = 0;
        private bool isSlopeFound = false;

        /// <summary>
        /// The delay where the wheels fit the asked angle best
        /// </summary>
        private void MeasureDelay(double dt)
        {
            double bestFit = 0.5;
            int maxDelay = (int)(1.5 / dt);
            for (int d = 0; d <= maxDelay; d++)
            {
                if (!Compare(d)) continue;
                if (fitQuality > bestFit)
                {
                    bestFit = fitQuality;
                    steerDelay = d * dt;
                    isDelayKnown = true;
                }
            }
        }

        private double fitQuality = 0;

        //how well the wheels follow the asked angle d samples later, 1 is perfect
        private bool Compare(int d)
        {
            double n = 0, sx = 0, sy = 0, sxx = 0, syy = 0, sxy = 0;
            for (int i = d; i < count; i++)
            {
                if (part[i] != part[i - d]) continue;
                double x = command[i - d];
                double y = actual[i];
                n += 1;
                sx += x;
                sy += y;
                sxx += x * x;
                syy += y * y;
                sxy += x * y;
            }

            if (n < 100) return false;
            double vx = (sxx / n) - (sx / n * sx / n);
            double vy = (syy / n) - (sy / n * sy / n);
            double cov = (sxy / n) - (sx / n * sy / n);

            //the wheels hardly moved, nothing to learn from
            if (vx < 0.1 || vy < 0.0001 || cov <= 0) return false;

            fitQuality = cov / Math.Sqrt(vx * vy);
            return true;
        }

        /// <summary>
        /// Do the wheels stand still while they should move, hunt around the asked angle, or run out of oil flow
        /// </summary>
        private void MeasureWheels(double dt)
        {
            int half = Math.Max(1, (int)Math.Round(0.5 / dt));
            double checkedCount = 0, stuck = 0, big = 0, full = 0, hunting = 0;
            int lastWay = 0, lastTurn = 0;
            double extreme = 0;

            for (int i = half; i < count; i++)
            {
                if (part[i] != part[i - half])
                {
                    lastWay = 0;
                    extreme = actual[i];
                    lastTurn = i;
                    continue;
                }

                checkedCount += 1;
                double miss = command[i] - actual[i];
                double asked = Math.Abs(command[i] - command[i - half]);

                if (Math.Abs(miss) > 0.4 && asked < 0.5 && Math.Abs(actual[i] - actual[i - half]) < 0.1) stuck += 1;

                if (Math.Abs(miss) > 3)
                {
                    big += 1;
                    if (pwm[i] >= now[MaxPwm] * 0.95) full += 1;
                }

                //wheels going back and forth by themselves, while the asked angle is quiet.
                //wheels that only follow an asked angle that goes back and forth are fine
                if ((actual[i] - extreme) * lastWay > 0) extreme = actual[i];
                else if (Math.Abs(actual[i] - extreme) > 0.4)
                {
                    int steps = i - lastTurn;
                    if (lastWay != 0 && steps * dt < 0.9 && asked < 0.3) hunting += steps;
                    lastWay = actual[i] > extreme ? 1 : -1;
                    extreme = actual[i];
                    lastTurn = i;
                }
            }

            if (checkedCount < MinSamples / 2) return;
            stuckShare = stuck / checkedCount;
            huntShare = hunting / checkedCount;
            if (big >= 10) fullShare = full / big;
        }

        private void Suggest()
        {
            for (int i = 0; i < ValueCount; i++) next[i] = now[i];

            //what the vehicle travels before the wheels have done what was asked
            bool isSlow = isDelayKnown && (steerDelay > 0.8 || steerDelay * averageSpeed > 2.7);
            double maxStrength = isSlow ? 120 : (averageSpeed > 3.6 ? 150 : 170);
            double maxInertia = isSlow ? 60 : 100;

            if (timesLost >= 3)
            {
                //the last step did this, go back
                if (lastStep != StepNone && isBestKnown)
                {
                    isTried[lastStep] = true;
                    lastStep = StepNone;
                    for (int i = 0; i < ValueCount; i++) next[i] = best[i];
                    next[SlopeShift] = now[SlopeShift];
                    result = ResultWorseThanBefore;
                    return;
                }

                lastStep = StepNone;

                //pushed off the line without swinging, calmer settings would make it worse
                if (swingShare < 0.5)
                {
                    result = ResultTooRough;
                    return;
                }

                //unstable, go to the calm side at once and look further ahead. Do not climb up again at this speed
                result = ResultSwinging;
                next[Strength] = Math.Min(now[Strength], 100);
                next[Inertia] = Math.Min(now[Inertia], 30);
                next[Growth] = 0;
                if (isPurePursuit) next[Hold] = Math.Max(now[Hold], Math.Min(5, now[Hold] + 0.5));
                ForgetTried();
                isTried[StepStronger] = true;
                isTried[StepShorter] = true;
                isBestKnown = false;
                bestSpeed = averageSpeed;
                return;
            }

            if (Math.Abs(averageSpeed - bestSpeed) > 0.7)
            {
                RememberBest();
                ForgetTried();
            }
            else if (!isBestKnown) RememberBest();
            else if (errorCm > (bestErrorCm * 1.1) + 0.3)
            {
                isTried[lastStep] = true;
                lastStep = StepNone;
                bool isSame = true;
                for (int i = 0; i < ValueCount; i++)
                {
                    next[i] = best[i];
                    if (i != SlopeShift && Math.Abs(best[i] - now[i]) > 0.005) isSame = false;
                }

                next[SlopeShift] = now[SlopeShift];

                //same settings and still worse, then it is the field and not the settings
                if (isSame) RememberBest();
                result = isSame ? ResultBest : ResultWorseThanBefore;
                return;
            }
            else
            {
                //a change of the hydraulics that does not help the wheels is only more unrest
                if (lastStep == StepMoreP && steerDelay > lastDelay - 0.05) isTried[StepMoreP] = true;
                if (lastStep == StepMoreMax && steerDelay > lastDelay - 0.05) isTried[StepMoreMax] = true;
                if (lastStep == StepLessP && huntShare > lastHunt * 0.8) isTried[StepLessP] = true;
                if (lastStep == StepMoreMin && stuckShare > lastStuck * 0.9) isTried[StepMoreMin] = true;

                //it did not get worse, but calmer was needed, so do not go up again
                if (lastStep == StepCalmer) isTried[StepStronger] = true;
                if (errorCm < bestErrorCm) RememberBest();
            }

            lastStep = StepNone;
            lastDelay = steerDelay;
            lastHunt = huntShare;
            lastStuck = stuckShare;
            bool isErrorBig = errorCm >= 2.5;

            //1. the wheels have to follow first
            if (huntShare > 0.15 && !isTried[StepLessP])
            {
                next[GainP] = Math.Max(5, Math.Round(now[GainP] * 0.85));
                Take(StepLessP, ResultGainHunting);
                return;
            }

            if (isErrorBig && stuckShare > 0.045 && huntShare < 0.05 && !isTried[StepMoreMin])
            {
                next[MinPwm] = Math.Max(now[MinPwm], Math.Min(80, now[MinPwm] + 3));
                if (next[MinPwm] < now[MaxPwm] * 0.5 && next[MinPwm] > now[MinPwm])
                {
                    Take(StepMoreMin, ResultGainStuck);
                    return;
                }

                next[MinPwm] = now[MinPwm];
            }

            if (isErrorBig && isDelayKnown && steerDelay > 0.55 && huntShare < 0.05)
            {
                if (fullShare > 0.3 && now[MaxPwm] < 250 && !isTried[StepMoreMax])
                {
                    next[MaxPwm] = Math.Min(250, Math.Round(now[MaxPwm] * 1.1));
                    Take(StepMoreMax, ResultGainSlow);
                    return;
                }

                if (now[GainP] < 150 && !isTried[StepMoreP])
                {
                    next[GainP] = Math.Min(150, Math.Round(now[GainP] * 1.15));
                    Take(StepMoreP, ResultGainSlow);
                    return;
                }
            }

            if (!isErrorBig && swingShare <= 0.3)
            {
                if (isPurePursuit && overshootCm > 15 && now[Acquire] < 1.2 && !isTried[StepSofter])
                {
                    next[Acquire] = Math.Round((now[Acquire] + 0.05) * 100) / 100;
                    Take(StepSofter, ResultAcquire);
                    return;
                }

                result = ResultGood;
                return;
            }

            //2. adaptive correction
            if (swingShare > 0.3)
            {
                if (!isTried[StepCalmer])
                {
                    next[Strength] = Math.Min(now[Strength], Math.Max(100, now[Strength] - 10));
                    next[Inertia] = Math.Min(now[Inertia], Math.Max(30, now[Inertia] - 15));
                    next[Growth] = Math.Max(0, now[Growth] - 25);
                    if (IsChanged())
                    {
                        Take(StepCalmer, ResultSwinging);
                        return;
                    }
                }

                //3. look further ahead
                if (isPurePursuit && !isTried[StepLonger])
                {
                    LookAhead(1);
                    if (IsChanged())
                    {
                        Take(StepLonger, ResultLookAhead);
                        return;
                    }
                }
            }
            else
            {
                if (!isTried[StepStronger])
                {
                    next[Strength] = Math.Max(now[Strength], Math.Min(maxStrength, now[Strength] + 10));
                    next[Inertia] = Math.Max(now[Inertia], Math.Min(maxInertia, now[Inertia] + 10));
                    if (IsChanged())
                    {
                        Take(StepStronger, ResultStronger);
                        return;
                    }
                }

                //3. look closer, only with quick wheels
                if (isPurePursuit && isDelayKnown && steerDelay < 0.45 && !isTried[StepShorter])
                {
                    LookAhead(-1);
                    if (IsChanged())
                    {
                        Take(StepShorter, ResultLookAhead);
                        return;
                    }
                }
            }

            result = isSlow ? ResultSlowHydraulics : ResultBest;
        }

        //at speed the speed factor makes the look ahead, when slow it is hold
        private void LookAhead(int way)
        {
            if (averageSpeed > 2.8)
                next[SpeedFactor] = StepWithin(now[SpeedFactor], way * (averageSpeed > 3.5 ? 0.1 : 0.2), 1.0, 3.0);
            else
                next[Hold] = StepWithin(now[Hold], way * 0.3, 2.0, 5.0);
        }

        //a value set by hand outside the range is left alone
        private static double StepWithin(double value, double step, double min, double max)
        {
            double wanted = Math.Round((value + step) * 10) / 10;
            if (step > 0) return Math.Max(value, Math.Min(max, wanted));
            return Math.Min(value, Math.Max(min, wanted));
        }

        private bool IsChanged()
        {
            for (int i = 0; i < ValueCount; i++)
                if (Math.Abs(next[i] - now[i]) > 0.005) return true;
            return false;
        }

        private void Take(int step, int why)
        {
            lastStep = step;
            result = why;
        }

        private void ForgetTried()
        {
            for (int i = 0; i < StepCount; i++) isTried[i] = false;
        }

        private void RememberBest()
        {
            isBestKnown = true;
            bestErrorCm = errorCm;
            bestSpeed = averageSpeed;
            for (int i = 0; i < ValueCount; i++) best[i] = now[i];
        }
    }
}
