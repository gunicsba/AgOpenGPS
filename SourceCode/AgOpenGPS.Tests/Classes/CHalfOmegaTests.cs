using System;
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
