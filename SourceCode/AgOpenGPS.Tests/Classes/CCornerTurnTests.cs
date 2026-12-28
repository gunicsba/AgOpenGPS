using System;
using NUnit.Framework;

namespace AgOpenGPS.Tests.Classes
{
    public class CCornerTurnTests
    {
        //north, and at 0, 0 to the west
        private static CToolGuide Line(double north)
        {
            CToolGuide line = new CToolGuide();
            for (int i = -40; i <= 0; i++) line.AddPoint(0, i);
            for (int i = 1; i <= 40; i++) line.AddPoint(-i, 0);
            line.Measure(0, north, 0, north - 7, 7);
            return line;
        }

        private static double Begin(double past)
        {
            CCornerTurn turn = new CCornerTurn { maxPast = past };
            for (double north = -20; north < 3; north += 0.2)
            {
                turn.Update(Line(north), 0, north, 0, 5.9, 0.3, 0.12, 5, 2.6, 30, 0.2);
                if (!turn.isActive) continue;
                //to the left, at the limit
                Assert.That(turn.steerAngle, Is.EqualTo(-30));
                return north;
            }
            return 99;
        }

        [Test]
        public void TurnsBeforeTheCorner()
        {
            Assert.That(Begin(1), Is.LessThan(-4).And.GreaterThan(-12));
        }

        [Test]
        public void MoreRoom_TurnsLater()
        {
            Assert.That(Begin(2), Is.GreaterThan(Begin(0.5)));
        }
    }
}
