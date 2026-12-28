using System;
using NUnit.Framework;

namespace AgOpenGPS.Tests.Classes
{
    public class CToolPilotTests
    {
        private const double Speed = 2.2, Dt = 0.1, Hitch = 1, Trail = 6, Wheelbase = 2.6;

        //vehicle and implement beside a straight line to the north. Returns the implement at the end and the most it was on the other side
        private static double Drive(double east, double heading, out double over, double behind = 0)
        {
            CToolPilot pilot = new CToolPilot { behindAxle = behind };
            CToolGuide line = new CToolGuide();
            line.AddPoint(0, -300);
            line.AddPoint(0, 600);
            double e = east, n = 0, h = heading;
            double te = e - (Math.Sin(h) * (Hitch + Trail)), tn = n - (Math.Cos(h) * (Hitch + Trail));
            double wheel = 0;
            over = 0;
            for (int i = 0; i < 300; i++)
            {
                //te, tn is the axle, the working point is behind it
                double toEast = e - (Math.Sin(h) * Hitch) - te, toNorth = n - (Math.Cos(h) * Hitch) - tn;
                double workEast = te - (toEast / Trail * behind), workNorth = tn - (toNorth / Trail * behind);
                over = Math.Max(over, -workEast * Math.Sign(east));
                line.Measure(e, n, workEast, workNorth, Hitch + Trail + behind);
                pilot.Update(line, e, n, h, workEast, workNorth, Hitch, Trail, wheel, 1, Wheelbase, 30, 45, 0, Speed, Dt);
                wheel += Math.Max(-4.5, Math.Min(4.5, pilot.steerAngle - wheel));
                h += Speed * Dt * Math.Tan(wheel * Math.PI / 180) / Wheelbase;
                e += Speed * Dt * Math.Sin(h);
                n += Speed * Dt * Math.Cos(h);
                double de = e - (Math.Sin(h) * Hitch) - te, dn = n - (Math.Cos(h) * Hitch) - tn;
                double size = Math.Sqrt((de * de) + (dn * dn));
                te += de * (1 - (Trail / size));
                tn += dn * (1 - (Trail / size));
            }
            return te;
        }

        [Test]
        public void WorkingPointBehindOrInFrontOfTheAxle()
        {
            foreach (double behind in new double[] { 2, -2 })
            {
                Assert.That(Drive(3, 0, out double over, behind), Is.EqualTo(0).Within(0.03));
                Assert.That(over, Is.LessThan(0.5));
            }
        }

        [Test]
        public void OnTheLine_StaysThere()
        {
            Assert.That(Drive(0.0001, 0, out double over), Is.EqualTo(0).Within(0.01));
        }

        [Test]
        public void BesideTheLine_ComesWithoutSwinging()
        {
            foreach (double east in new double[] { -5, 3 })
            {
                Assert.That(Drive(east, 0, out double over), Is.EqualTo(0).Within(0.03));
                Assert.That(over, Is.LessThan(0.3));
            }
        }
    }
}
