// Benchmark copy of CToolApproach from PR #7 (7e7fcb14) with counters and ChooseSmart added. Not part of the program
//Please, if you use this, share the improvements

using System;

namespace AgOpenGPS
{
    /// <summary>
    /// Coming to a line with a trailed implement. When the vehicle turns onto the line the implement cuts the corner and
    /// needs a long way to get there. So the vehicle has to go a bit past the line in the same arc, and come back.
    ///
    /// Once, at the moment steering begins, many ways to turn in are driven in thought: from the place, direction and
    /// wheel angle the vehicle has now, with the implement behind it as it is now. The best one is taken and followed.
    /// It never begins later or a second time, so it can not become a swing from side to side.
    ///
    /// No reference to the main form, so it can be tested on its own.
    /// </summary>
    public class CToolApproach
    {
        //settings, how far the vehicle may go past the line, and the steepest way to the line in degrees
        public double maxPast = 1.2;
        public double maxAngle = 45;
        //how fast the wheels turn, degrees in a second
        public double wheelSpeed = 12;
        //in a curve the vehicle stays outside after it, so the implement is on the line
        public bool isToolOnLine = false;

        //results
        public bool isActive = false;
        //how far the vehicle will go past the line, metres
        public double past = 0;
        public double radius = 0;
        private double toolPast = 0;
        private double needPast = 0;

        //the way of the vehicle, a place every half metre
        private const int MaxPoints = 400;
        private const double step = 0.25;
        private double[] east = new double[MaxPoints];
        private double[] north = new double[MaxPoints];
        private int count = 0;
        private int here = 0;

        //the part of the real line after it
        private double[] tailEast = new double[MaxPoints];
        private double[] tailNorth = new double[MaxPoints];
        private int tail = 0;

        private bool isArmed = true;
        private double drivenPast = 0;
        private double comesFrom = 1;
        private double lastDistance = 0;

        private const double behindMetres = 8;
        private const double mostSteps = 360;
        //1 / metres, in the next 27 metres
        private const double maxBendChange = 0.02;
        private const double mostWait = 12;
        private double waited = 0;

        //working point behind the axle of the implement, metres
        public double behindAxle = 0;

        //how it is now. Distances are + before the line, angles + when it comes nearer
        private double startY = 0, startAngle = 0, startToolS = 0, startToolY = 0, startBend = 0;
        private double hitchLength = 0, trailLength = 0, mostBend = 0, bendRate = 0, calm = 2, comeBack = 5;

        //one way: steepest angle, radius, how far past the line, angle to come back
        private double wayAngle = 0, wayRadius = 0, wayPast = 0, wayBack = 0, wayCome = 5;

        //a place on the way
        private double atS = 0, atY = 0, atAngle = 0, atBend = 0, toolS = 0, toolY = 0;
        private int phase = 0;
        //the same without the bend of the line. The line is an arc, + bends to the side it goes to
        private double freeS = 0, freeY = 0, freeAngle = 0, freeToolS = 0, freeToolY = 0;
        private double lineBend = 0, restY = 0;
        private double besideS = 0, besideY = 0, besideAngle = 0;

        /// <summary>
        /// Steering is off, a turn is driven, or another line was chosen: be ready for the next time
        /// </summary>
        public void Arm()
        {
            isArmed = true;
            isActive = false;
            waited = 0;
        }

        /// <summary>
        /// Normal guidance goes on. It does not begin again
        /// </summary>
        public void Stop()
        {
            isArmed = false;
            isActive = false;
        }

        /// <summary>
        /// Look if a way to the line is needed, and make it. Call after Measure of the line
        /// </summary>
        /// <param name="line">has the real line and the measured distances</param>
        /// <param name="heading">of the vehicle, radians</param>
        /// <param name="hitch">rear axle to the hitch point, + is behind</param>
        /// <param name="wheelAngle">as it is now, degrees, + is right</param>
        /// <param name="lookAhead">of the normal guidance, metres</param>
        public void Update(CToolGuide line, double vehicleEast, double vehicleNorth, double heading,
            double toolEast, double toolNorth, double hitch, double wheelAngle, double wheelbase, double maxSteerAngle,
            double lookAhead, double speed, double dt)
        {
            //another line was chosen when the distance jumps
            if (Math.Abs(line.vehicleDistance - lastDistance) > 1.5) Arm();
            lastDistance = line.vehicleDistance;

            if (isActive)
            {
                Follow(vehicleEast, vehicleNorth);
                if (here >= count - 2) drivenPast += speed * dt;

                line.TangentAt(line.vehicleAlong);
                double left = Angle(heading - Math.Atan2(line.tangentEast, line.tangentNorth));
                if (drivenPast > 0.5 || (Math.Abs(line.toolDistance) < 0.12 && Math.Abs(line.vehicleDistance - (restY * comesFrom)) < 0.12
                    && Math.Abs(left) < 0.05)) Stop();
                return;
            }
            if (!isArmed || speed < 0.3) return;

            line.TangentAt(line.vehicleAlong);
            double lineHeading = Math.Atan2(line.tangentEast, line.tangentNorth);
            double off = Angle(heading - lineHeading);
            double distance = line.vehicleDistance;

            //the normal guidance brings it nearer first
            if (Math.Abs(distance) > 25 || Math.Abs(off) > 1.75) return;

            //the way is made for a straight line or one even curve. Out of a corner it would aim beside the line,
            //so wait a few metres until the corner is behind the vehicle
            double leastBend = double.MaxValue;
            double mostLineBend = -double.MaxValue;
            for (int i = 0; i < 9; i++)
            {
                double from = line.vehicleAlong + (i * 3.0);
                double bend = line.LineBend(from, from + 3.0);
                leastBend = Math.Min(leastBend, bend);
                mostLineBend = Math.Max(mostLineBend, bend);
            }
            if (mostLineBend - leastBend > maxBendChange)
            {
                waited += speed * dt;
                if (waited > mostWait) isArmed = false;
                return;
            }

            //from here on it is decided, now or not at all
            isArmed = false;
            line.TangentAt(line.vehicleAlong);
            if (Math.Abs(distance) < 0.4 && Math.Abs(off) < 0.12) return;

            //+ is before the line. Near the line the direction tells from which side it comes
            double side = distance < 0 ? -1 : 1;
            if (Math.Abs(distance) < 1.0 && off * side > 0.12) side = -side;

            double hitchEast = vehicleEast - (Math.Sin(heading) * hitch);
            double hitchNorth = vehicleNorth - (Math.Cos(heading) * hitch);
            double de = toolEast - hitchEast;
            double dn = toolNorth - hitchNorth;
            double far = Math.Max(0.1, Math.Sqrt((de * de) + (dn * dn)));
            trailLength = far - behindAxle;
            if (trailLength < 1.5 || trailLength > 20) return;
            //the axle is what follows the hitch point, not the working point
            toolEast -= de / far * behindAxle;
            toolNorth -= dn / far * behindAxle;

            hitchLength = hitch;
            startY = distance * side;
            comesFrom = side;
            startAngle = -off * side;
            startToolS = ((toolEast - vehicleEast) * line.tangentEast) + ((toolNorth - vehicleNorth) * line.tangentNorth);
            startToolY = startY + ((((toolEast - vehicleEast) * line.tangentNorth) - ((toolNorth - vehicleNorth) * line.tangentEast)) * side);
            mostBend = Math.Tan(maxSteerAngle * 0.8 * Math.PI / 180.0) / wheelbase;
            startBend = Limit(-Math.Tan(wheelAngle * Math.PI / 180.0) / wheelbase * side, mostBend);
            bendRate = wheelSpeed * Math.PI / 180.0 / wheelbase / Math.Max(0.8, speed);
            //quick steering is worse at speed
            calm = 4.0 * Math.Max(1.0, speed);
            lineBend = -side * line.LineBend(line.vehicleAlong + 1.0, line.vehicleAlong + 19.0);
            if (Math.Abs(lineBend) < 0.002) lineBend = 0;
            restY = isToolOnLine ? lineBend * ((trailLength * trailLength) - (hitch * hitch)) * 0.5 : 0;
            comeBack = Math.Max(4.0, Math.Max(lookAhead, speed * 1.8));

            //always over the line, so the implement is pulled to it from the other side
            needPast = Math.Min(Math.Max(0, maxPast), 0.3);

            if (!Choose(speed)) return;
            Record(line, line.vehicleAlong, side);
            //too steep and too near for this speed, the normal guidance does what is possible
            if (past > maxPast + 0.6 || toolPast > 0.3) return;

            here = (int)(behindMetres / (step * 2));
            drivenPast = 0;
            isActive = true;
        }

        /// <summary>
        /// Drive all ways in thought
        /// </summary>
        public bool smart; public double chosen; public int drives, steps; public double chooseMs;
        private bool Choose(double speed)
        {
            drives=0; steps=0; var t=System.Diagnostics.Stopwatch.StartNew();
            bool ok = smart ? ChooseSmart(speed) : ChooseAll(speed);
            chooseMs=t.Elapsed.TotalMilliseconds; int d=drives, q=steps; chosen=Drive(double.MaxValue); drives=d; steps=q;
            return ok;
        }

        private bool ChooseSmart(double speed)
        {
            double small = Math.Max(1.15 / mostBend, speed * speed / 1.5);
            double most = Math.Max(10, Math.Min(80, maxAngle)) * Math.PI / 180.0;
            double best = double.MaxValue; int[] size = { 5, 5, 5, 3 }; int[] at = new int[4]; int[] top = new int[4]; double topAngle = 0;
            for (int a = 0; a < 5; a++)
            {
                double angle = a == 0 ? startAngle : most * a * 0.25;
                if (a > 0 && angle < startAngle + 0.05) continue;
                at[0] = 1; at[1] = 2; at[2] = 2; at[3] = 1;
                double local = Try(angle, at, small, double.MaxValue);
                bool better = true;
                for (int round = 0; round < 4 && better; round++)
                {
                    better = false;
                    for (int k = 0; k < 4; k++)
                    {
                        int keep = at[k];
                        for (int i = 0; i < size[k]; i++)
                        {
                            if (i == keep) continue;
                            int was = at[k]; at[k] = i;
                            double cost = Try(angle, at, small, local);
                            if (cost < local) { local = cost; better = true; } else at[k] = was;
                        }
                    }
                }
                if (local < best) { best = local; topAngle = angle; Array.Copy(at, top, 4); }
            }
            Set(topAngle, top, small); radius = wayRadius;
            return best < double.MaxValue;
        }
        private void Set(double angle, int[] v, double small)
        {
            wayAngle = angle; wayRadius = small * (1.0 + (v[0] * v[0] * 0.12) + (v[0] * 0.13));
            wayPast = Math.Max(0, maxPast) * v[1] / 4.0; wayBack = v[2] * 0.10; wayCome = comeBack * (1.0 + (v[3] * 0.7));
        }
        private double Try(double angle, int[] v, double small, double enough) { Set(angle, v, small); return Drive(enough); }
        private bool ChooseAll(double speed)
        {
            double small = Math.Max(1.15 / mostBend, speed * speed / 1.5);
            double most = Math.Max(10, Math.Min(80, maxAngle)) * Math.PI / 180.0;
            double best = double.MaxValue;
            double bestAngle = 0, bestRadius = 0, bestPast = 0, bestBack = 0, bestCome = 5;

            for (int a = 0; a < 5; a++)
            {
                //go on as it comes, or steeper
                double angle = a == 0 ? startAngle : most * a * 0.25;
                if (a > 0 && angle < startAngle + 0.05) continue;
                for (int r = 0; r < 5; r++)
                {
                    for (int p = 0; p < 5; p++)
                    {
                        for (int b = 0; b < 5; b++)
                        {
                            wayAngle = angle;
                            for (int c = 0; c < 3; c++)
                            {
                                wayRadius = small * (1.0 + (r * r * 0.12) + (r * 0.13));
                                wayPast = Math.Max(0, maxPast) * p / 4.0;
                                wayBack = b * 0.10;
                                wayCome = comeBack * (1.0 + (c * 0.7));
                                double cost = Drive(best);
                                if (cost >= best) continue;
                                best = cost;
                                bestAngle = wayAngle;
                                bestRadius = wayRadius;
                                bestPast = wayPast;
                                bestBack = wayBack;
                                bestCome = wayCome;
                            }
                        }
                    }
                }
            }
            wayAngle = bestAngle;
            wayRadius = bestRadius;
            wayPast = bestPast;
            wayBack = bestBack;
            wayCome = bestCome;
            radius = bestRadius;
            return best < double.MaxValue;
        }

        private void Begin()
        {
            freeS = 0;
            freeY = startY;
            freeAngle = startAngle;
            atBend = startBend;
            freeToolS = startToolS;
            freeToolY = startToolY;
            FromLine();
            phase = wayAngle > startAngle + 0.05 ? 0 : 1;
        }

        //one step on the way, vehicle and implement
        private void Go()
        {
            double arc = 1.0 / wayRadius;
            //the wheels do not turn at once. This much more angle is made until they are straight again
            double rest = atBend * atBend / (2.0 * bendRate);
            double wanted = 0;

            if (phase == 0)
            {
                wanted = arc;
                if (atAngle + (atBend > 0 ? rest : 0) >= wayAngle) phase = 1;
            }
            if (phase == 1)
            {
                wanted = lineBend;
                double early = (atBend + arc) / bendRate * 0.5;
                double height = wayRadius * (1.0 - Math.Cos(Math.Max(0, atAngle)));
                if (atY <= height - wayPast + (Math.Sin(atAngle) * early)) phase = 2;
            }
            if (phase == 2)
            {
                wanted = -arc;
                if (atAngle - (atBend < 0 ? rest : 0) <= -wayBack) phase = 3;
            }
            if (phase == 3) wanted = lineBend + Limit(2.0 / wayCome * (((atY - restY) / wayCome) - Math.Sin(atAngle)), arc);

            atBend += Limit(wanted - atBend, bendRate * step);
            double middle = freeAngle + (atBend * step * 0.5);
            freeS += Math.Cos(middle) * step;
            freeY -= Math.Sin(middle) * step;
            freeAngle += atBend * step;

            //the implement goes in the direction of its hitch point
            double hitchS = freeS - (Math.Cos(freeAngle) * hitchLength);
            double hitchY = freeY + (Math.Sin(freeAngle) * hitchLength);
            double ds = hitchS - freeToolS;
            double dy = hitchY - freeToolY;
            double size = Math.Max(0.1, Math.Sqrt((ds * ds) + (dy * dy)));
            freeToolS = hitchS - (ds / size * trailLength);
            freeToolY = hitchY - (dy / size * trailLength);
            FromLine();
        }

        //vehicle and implement as seen from the line
        private void FromLine()
        {
            double workS = freeToolS, workY = freeToolY;
            if (behindAxle != 0)
            {
                double ds = freeS - (Math.Cos(freeAngle) * hitchLength) - freeToolS;
                double dy = freeY + (Math.Sin(freeAngle) * hitchLength) - freeToolY;
                double size = Math.Max(0.1, Math.Sqrt((ds * ds) + (dy * dy)));
                workS -= ds / size * behindAxle;
                workY -= dy / size * behindAxle;
            }
            Beside(workS, workY);
            toolS = besideS;
            toolY = besideY;
            Beside(freeS, freeY);
            atS = besideS;
            atY = besideY;
            atAngle = freeAngle - besideAngle;
        }

        private void Beside(double s, double y)
        {
            besideS = s;
            besideY = y;
            besideAngle = 0;
            if (lineBend == 0) return;

            double size = 1.0 / Math.Abs(lineBend);
            double sign = lineBend < 0 ? -1 : 1;
            double toCentre = (y * sign) + size;
            double angle = Math.Atan2(s, toCentre);
            besideS = angle * size;
            besideY = (Math.Sqrt((s * s) + (toCentre * toCentre)) - size) * sign;
            besideAngle = angle * sign;
        }

        private bool IsThere()
        {
            return phase == 3 && Math.Abs(atY - restY) < 0.03 && Math.Abs(atAngle) < 0.02 && Math.Abs(toolY) < 0.05;
        }

        /// <summary>
        /// How good this way is: the area between implement and line, more when it goes over the line
        /// </summary>
        private double Drive(double enough)
        {
            drives++; Begin();
            double cost = 0;
            double farthest = 0;
            double before = atBend;
            for (int i = 0; i < mostSteps && cost < enough; i++)
            {
                steps++; Go();
                cost += (toolY > 0 ? toolY : -toolY * 6.0) * step;
                cost += 0.12 * step;
                if (atY < restY - maxPast) cost += (restY - atY - maxPast) * 15.0 * step;
                //a calm way when there is not much difference
                cost += Math.Abs(atBend - before) * calm;
                before = atBend;

                //the drawbar comes too near to the wheels
                double hitchY = freeY + (Math.Sin(freeAngle) * hitchLength);
                double hitchS = freeS - (Math.Cos(freeAngle) * hitchLength);
                double fold = ((hitchS - freeToolS) * Math.Cos(freeAngle)) - ((hitchY - freeToolY) * Math.Sin(freeAngle));
                if (fold < trailLength * 0.6) cost += 5.0 * step;

                farthest = Math.Max(farthest, restY - atY);
                if (IsThere()) return cost + (Math.Max(0, needPast - farthest) * 40.0);
            }
            return cost + 20.0 + (Math.Max(0, needPast - farthest) * 40.0);
        }

        private void Record(CToolGuide line, double start, double side)
        {
            count = 0;
            past = 0;
            toolPast = 0;
            //straight behind it, only to know the direction
            int behind = (int)(behindMetres / (step * 2));
            for (int i = behind; i > 0; i--)
            {
                double back = i * step * 2;
                Place(line, start - (Math.Cos(startAngle) * back), (startY + (Math.Sin(startAngle) * back)) * side);
            }
            Begin();
            Place(line, start, startY * side);
            for (int i = 1; i <= mostSteps && count < MaxPoints - 1; i++)
            {
                Go();
                past = Math.Max(past, restY - atY);
                toolPast = Math.Max(toolPast, -toolY);
                if (i % 2 == 0) Place(line, start + atS, atY * side);
                if (IsThere()) break;
            }
        }

        private void Place(CToolGuide line, double along, double beside)
        {
            line.TangentAt(along);
            east[count] = line.pointEast + (line.tangentNorth * beside);
            north[count] = line.pointNorth - (line.tangentEast * beside);
            count++;
        }

        //nearest place on the way, only forward
        private void Follow(double vehicleEast, double vehicleNorth)
        {
            double nearest = double.MaxValue;
            int from = here;
            for (int i = from; i < count && i < from + 12; i++)
            {
                double de = vehicleEast - east[i];
                double dn = vehicleNorth - north[i];
                double size = (de * de) + (dn * dn);
                if (size < nearest)
                {
                    nearest = size;
                    here = i;
                }
            }
        }

        /// <summary>
        /// Put the way of the vehicle in the place of the line. The real line follows after it
        /// </summary>
        public void Replace(CToolGuide line)
        {
            line.Find(east[count - 1], north[count - 1], -1e9, 1e9);
            double after = line.foundAlong + 0.5;
            tail = 0;
            line.PointAt(after);
            tailEast[tail] = line.pointEast;
            tailNorth[tail] = line.pointNorth;
            tail++;
            for (int i = 0; i < line.count && tail < MaxPoints - 1; i++)
            {
                if (line.along[i] < after + 0.5) continue;
                tailEast[tail] = line.east[i];
                tailNorth[tail] = line.north[i];
                tail++;
            }
            if (tail == 1)
            {
                line.PointAt(after + 40.0);
                tailEast[tail] = line.pointEast;
                tailNorth[tail] = line.pointNorth;
                tail++;
            }

            line.ClearLine();
            int first = Math.Max(0, here - 16);
            int last = Math.Min(count - 1, here + 60);
            for (int i = first; i <= last; i++)
            {
                line.AddPoint(east[i], north[i]);
                if (i == here) line.MarkHere();
            }
            if (last < count - 1) return;
            for (int i = 0; i < tail; i++) line.AddPoint(tailEast[i], tailNorth[i]);
        }

        private static double Limit(double value, double limit)
        {
            if (value > limit) return limit;
            if (value < -limit) return -limit;
            return value;
        }

        private static double Angle(double angle)
        {
            while (angle > Math.PI) angle -= 2.0 * Math.PI;
            while (angle < -Math.PI) angle += 2.0 * Math.PI;
            return angle;
        }
    }
}
