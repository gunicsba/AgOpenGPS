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

        [Test]
        public void Simulator_SmallRobot_UsesItsOwnWheelbase()
        {
            Assert.That(CSim.HeadingChange(1, 20, 0.5), Is.EqualTo(4 * CSim.HeadingChange(1, 20, 2)).Within(1e-12));
        }

        [TestCase(2.6, 20, 0.0, 0.05)]
        [TestCase(2.6, 20, 1.0, 0.05)]
        [TestCase(3.0, -30, 2.4, 0.05)]
        [TestCase(2.6, 20, -0.8, 0.05)]
        [TestCase(0.5, 15, 0.3, 0.02)]
        [TestCase(2.6, 20, 1.0, -0.05)]
        public void Simulator_RearAxleStaysOnTheCircle(double wheelbase, double angle, double antennaPivot, double step)
        {
            double radius = wheelbase / Math.Tan(angle * Math.PI / 180);
            double heading = 0.4;
            double easting = Math.Sin(heading) * antennaPivot, northing = Math.Cos(heading) * antennaPivot;

            //the axle begins at 0,0, the middle of the circle is on its right with a positive angle
            double middleEasting = Math.Cos(heading) * radius, middleNorthing = -Math.Sin(heading) * radius;
            double axleEasting = 0, axleNorthing = 0;

            for (int i = 0; i < 1000; i++)
            {
                double before = heading;
                heading += CSim.HeadingChange(step, angle, wheelbase);
                CSim.AntennaStep(before, heading, step, antennaPivot, out double bearing, out double length);
                easting += Math.Sin(bearing) * length;
                northing += Math.Cos(bearing) * length;

                double lastEasting = axleEasting, lastNorthing = axleNorthing;
                axleEasting = easting - (Math.Sin(heading) * antennaPivot);
                axleNorthing = northing - (Math.Cos(heading) * antennaPivot);

                double away = Math.Sqrt(Math.Pow(axleEasting - middleEasting, 2) + Math.Pow(axleNorthing - middleNorthing, 2));
                Assert.That(away, Is.EqualTo(Math.Abs(radius)).Within(Math.Abs(step)));

                //it rolls where it points, nothing sideways
                double sideways = ((axleEasting - lastEasting) * Math.Cos(heading)) - ((axleNorthing - lastNorthing) * Math.Sin(heading));
                Assert.That(sideways, Is.EqualTo(0).Within(1e-9));
            }
        }

        [Test]
        public void Simulator_Straight_AntennaGoesLikeTheAxle()
        {
            CSim.AntennaStep(1.2, 1.2, -0.2, 2.4, out double bearing, out double length);
            Assert.That(bearing, Is.EqualTo(1.2));
            Assert.That(length, Is.EqualTo(-0.2));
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
