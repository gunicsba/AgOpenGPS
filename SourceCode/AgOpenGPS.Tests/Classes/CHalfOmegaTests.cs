using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace AgOpenGPS.Tests.Classes
{
    public class CHalfOmegaTests
    {
        [TestCase(3, 6)]
        [TestCase(6, 8)]
        [TestCase(24, 8)]
        [TestCase(40, 5)]
        public void LeavesStraightAndEndsOnTheNextLine(double width, double radius)
        {
            CHalfOmega turn = new CHalfOmega();
            turn.width = width;
            turn.exitRadius = turn.turnRadius = turn.entryRadius = radius;
            Assert.That(turn.Make(0.5), Is.True);

            int last = turn.count - 1;
            Assert.That(turn.x[last], Is.EqualTo(width).Within(0.01));
            Assert.That(Math.Abs(turn.heading[last]), Is.EqualTo(Math.PI).Within(0.02));
            Assert.That(turn.outside, Is.GreaterThan(3.5));

            //never on the other side of the line it leaves
            for (int i = 0; i < turn.count; i++) Assert.That(turn.x[i], Is.GreaterThan(-0.01));
        }

        [TestCase(6, 8, -4)]
        [TestCase(18, 5.5, -4)]
        [TestCase(18, 5.5, -15)]
        [TestCase(40, 5, -1)]
        public void NegativeBulgeIsOnTheOtherSide(double width, double radius, double bulge)
        {
            CHalfOmega turn = new CHalfOmega();
            turn.width = width;
            turn.exitRadius = turn.turnRadius = turn.entryRadius = radius;
            turn.bulge = bulge;
            Assert.That(turn.Make(0.5), Is.True);

            int last = turn.count - 1;
            Assert.That(turn.x[0], Is.EqualTo(0).Within(0.01));
            Assert.That(turn.y[0], Is.EqualTo(-turn.soft).Within(0.3));
            Assert.That(turn.heading[0], Is.EqualTo(0).Within(0.02));
            Assert.That(turn.x[last], Is.EqualTo(width).Within(0.01));
            Assert.That(Math.Abs(turn.heading[last]), Is.EqualTo(Math.PI).Within(0.02));
            //the slow change of the bend takes a little off
            Assert.That(turn.outside, Is.GreaterThan(-bulge - 0.5));

            //never past the next line
            for (int i = 0; i < turn.count; i++) Assert.That(turn.x[i], Is.LessThan(width + 0.01));
        }

        [TestCase(50, 4)]
        [TestCase(130, 4)]
        [TestCase(50, -4)]
        [TestCase(130, -4)]
        public void GoesAlongTheHeadland(double degrees, double bulge)
        {
            CHalfOmega turn = new CHalfOmega();
            turn.width = 36;
            turn.exitRadius = turn.turnRadius = turn.entryRadius = 6;
            turn.bulge = bulge;
            turn.headland = degrees * Math.PI / 180;
            Assert.That(turn.Make(0.5), Is.True);

            int last = turn.count - 1;
            Assert.That(turn.heading[0], Is.EqualTo(0).Within(0.02));
            Assert.That(turn.x[last], Is.EqualTo(36).Within(0.01));
            Assert.That(Math.Abs(turn.heading[last]), Is.EqualTo(Math.PI).Within(0.02));
            for (int i = 0; i < turn.count; i++)
            {
                if (turn.x[i] > 15 && turn.x[i] < 21)
                    Assert.That(turn.heading[i], Is.EqualTo(turn.headland).Within(0.02));
            }
        }

        [TestCase(0, false, 90)]
        [TestCase(20, false, 45)]
        [TestCase(-20, false, 135)]
        [TestCase(20, true, 135)]
        [TestCase(60, false, 18.435)]
        [TestCase(60, true, 161.565)]
        public void FindsTheHeadland(double rise, bool turnLeft, double degrees)
        {
            //a field with a slanted end, the line goes north through 0,0 and the end goes up by rise every 20 m to the east
            List<vec3> turnLine = new List<vec3>
            {
                new vec3(-60, -200, 0), new vec3(-60, -3 * rise, 0), new vec3(60, 3 * rise, 0), new vec3(60, -200, 0),
                new vec3(-60, -200, 0)
            };
            double found = CHalfOmega.FindHeadland(turnLine, 1, new vec3(0, 0, 0), 0, turnLeft, 20);
            Assert.That(found * 180 / Math.PI, Is.EqualTo(degrees).Within(0.01));
        }

        //setting, side, size, U turn above, headland, expected
        [TestCase(-3, false, false, 90, 30, -3)]
        [TestCase(-3, true, false, 90, 30, 3)]
        [TestCase(3, true, false, 90, 150, -3)]
        [TestCase(-3, true, false, 90, 88, -3)]
        [TestCase(4, false, true, 70, 70, 0)]
        [TestCase(4, false, true, 70, 45, 2)]
        [TestCase(4, true, true, 70, 135, -2)]
        [TestCase(4, true, true, 70, 10, 4)]
        [TestCase(4, false, true, 10, 5, 4)]
        public void BulgeByTheFieldEnd(double setting, bool side, bool size, double plainAbove, double headland, double expected)
        {
            double found = CHalfOmega.FindBulge(setting, side, size, plainAbove, headland * Math.PI / 180);
            Assert.That(found, Is.EqualTo(expected).Within(0.001));
        }

        [Test]
        public void WayBackIsNotSteeperThanAllowed()
        {
            CHalfOmega turn = new CHalfOmega();
            turn.maxAngle = 45;
            Assert.That(turn.Make(0.5), Is.True);
            Assert.That(turn.angle, Is.EqualTo(45).Within(0.001));
            Assert.That(turn.x[turn.count - 1], Is.EqualTo(turn.width).Within(0.01));
        }
    }
}
