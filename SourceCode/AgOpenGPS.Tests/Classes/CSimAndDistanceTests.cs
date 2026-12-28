using NUnit.Framework;
using System;

namespace AgOpenGPS.Tests.Classes
{
    public class CSimAndDistanceTests
    {
        [TestCase(2.0, 10)]
        [TestCase(2.6, 20)]
        [TestCase(3.3, -35)]
        public void Simulator_DrivesTheCircleOfTheWheelbase(double wheelbase, double angle)
        {
            double radius = wheelbase / Math.Tan(Math.Abs(angle) * Math.PI / 180);
            double turned = 0, step = 0.05;
            int steps = (int)Math.Round(2 * Math.PI * radius / step);
            for (int i = 0; i < steps; i++) turned += CSim.HeadingChange(step, angle, wheelbase);
            Assert.That(turned, Is.EqualTo(Math.Sign(angle) * 2 * Math.PI).Within(0.02));
        }

        [Test]
        public void Simulator_WithoutWheelbase_UsesTwoMetres()
        {
            Assert.That(CSim.HeadingChange(1, 20, 0), Is.EqualTo(CSim.HeadingChange(1, 20, 2)));
        }

        [TestCase(0, 0)]
        [TestCase(0.0124, 12)]
        [TestCase(-0.0125, -13)]
        [TestCase(30.9996, 31000)]
        [TestCase(-28.5, -28500)]
        [TestCase(40, 31000)]
        [TestCase(-40, -31000)]
        [TestCase(100000, 31000)]
        public void Distance_StaysOnItsOwnSide(double metres, int expected)
        {
            Assert.That(CGuidance.ToMillimeters(metres), Is.EqualTo((short)expected));
        }

        [Test]
        public void Distance_NearTheLine_IsAsBefore()
        {
            for (double metres = -31; metres <= 31; metres += 0.00037)
            {
                Assert.That(CGuidance.ToMillimeters(metres),
                    Is.EqualTo((short)Math.Round(metres * 1000.0, MidpointRounding.AwayFromZero)));
            }
        }
    }
}
