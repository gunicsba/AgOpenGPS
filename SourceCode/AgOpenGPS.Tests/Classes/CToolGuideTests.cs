using AgOpenGPS;
using NUnit.Framework;
using System;

namespace AgOpenGPS.Tests.Classes
{
    public class CToolGuideTests
    {
        private const double Radius = 40;

        //a circle around (40, 0) or (-40, 0), the vehicle at (0, 0) driving north
        private static CToolGuide OnCircle(bool isRight)
        {
            CToolGuide guide = new CToolGuide { maxShift = 2 };
            double side = isRight ? 1 : -1;
            for (int i = -40; i <= 40; i++)
            {
                double angle = i / Radius;
                guide.AddPoint(side * (Radius - (Radius * Math.Cos(angle))), Radius * Math.Sin(angle));
            }
            return guide;
        }

        private static CToolGuide OnStraight()
        {
            CToolGuide guide = new CToolGuide();
            guide.AddPoint(0, -2000);
            guide.AddPoint(0, 2000);
            return guide;
        }

        private static void Drive(CToolGuide guide, double toolEast, double correction)
        {
            for (int i = 0; i < 300; i++)
                guide.Update(0, 0, 0, toolEast, -7, 1, 0, 6, 0, 0, correction, 4, 2.6, 35, 2.2, 0.1);
        }

        [Test]
        public void StraightLine_NeedsNothing()
        {
            CToolGuide guide = OnStraight();
            Drive(guide, 0, 1);
            Assert.That(guide.shift, Is.EqualTo(0).Within(1e-6));
            Assert.That(guide.steerAngle, Is.EqualTo(0).Within(1e-6));
            Assert.That(guide.cornerAmount, Is.EqualTo(0).Within(1e-6));
        }

        [Test]
        public void TrailedImplement_VehicleGoesToTheOutside()
        {
            foreach (bool isRight in new bool[] { true, false })
            {
                CToolGuide guide = OnCircle(isRight);
                Drive(guide, 0, 0);
                //hitch on radius^2 + trail^2, the vehicle axle on hitch^2 - 1
                double wanted = Math.Sqrt((Radius * Radius) + 36 - 1) - Radius;
                Assert.That(guide.shift, Is.EqualTo(isRight ? -wanted : wanted).Within(0.03));
                Assert.That(guide.cornerAmount, Is.GreaterThan(0.95));

                double angle = Math.Atan(2.6 / (Radius + wanted)) * 180 / Math.PI;
                Assert.That(guide.pathAngle, Is.EqualTo(isRight ? angle : -angle).Within(0.15));
            }
        }

        [Test]
        public void Shift_IsNeverMoreThanTheLimit()
        {
            CToolGuide guide = OnCircle(true);
            guide.maxShift = 0.2;
            Drive(guide, 0, 1);
            Assert.That(Math.Abs(guide.shift), Is.LessThanOrEqualTo(0.2 + 1e-9));
            Assert.That(guide.isLimited, Is.True);
        }

        [Test]
        public void ImplementRightOfTheLine_VehicleGoesLeft()
        {
            CToolGuide guide = OnStraight();
            Drive(guide, 0.2, 1);
            Assert.That(guide.toolDistance, Is.EqualTo(0.2).Within(1e-6));
            Assert.That(guide.shift, Is.LessThan(-0.05));
            Assert.That(guide.steerAngle, Is.LessThan(0));
        }

        [Test]
        public void Hairpin_StaysOnItsOwnSideOfTheLine()
        {
            //up, half a circle of 3 m, and down again 6 m beside it
            CToolGuide guide = new CToolGuide();
            for (int i = -30; i <= 0; i++)
            {
                guide.AddPoint(0, i);
                if (i == -10) guide.MarkHere();
            }
            for (int i = 1; i < 10; i++) guide.AddPoint(3 - (3 * Math.Cos(i * Math.PI / 10)), 3 * Math.Sin(i * Math.PI / 10));
            for (int i = 0; i >= -30; i--) guide.AddPoint(6, i);

            //4 m to the right, the way back is nearer
            Assert.That(guide.Measure(4, -10, 4, -17, 7), Is.True);
            Assert.That(guide.vehicleDistance, Is.EqualTo(4).Within(0.01));
            Assert.That(guide.toolDistance, Is.EqualTo(4).Within(0.01));
        }

        [Test]
        public void VehicleThatTurnsTooLittle_IsLearned()
        {
            CToolGuide guide = new CToolGuide();
            double heading = 0;
            for (int i = 0; i < 400; i++)
            {
                //wheels at 10 degrees, turns like 8
                heading += 2.2 * Math.Tan(8 * Math.PI / 180) / 2.6 * 0.1;
                guide.LearnTurn(10, heading, 2.6, 2.2, 0.1);
            }
            Assert.That(guide.turnRatio, Is.EqualTo(0.8).Within(0.02));
        }
    }
}
