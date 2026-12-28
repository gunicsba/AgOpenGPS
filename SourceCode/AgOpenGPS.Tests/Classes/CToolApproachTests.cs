using System;
using NUnit.Framework;

namespace AgOpenGPS.Tests.Classes
{
    public class CToolApproachTests
    {
        private const double Length = 6;

        private static CToolGuide Line()
        {
            CToolGuide line = new CToolGuide();
            line.AddPoint(0, -300);
            line.AddPoint(0, 300);
            return line;
        }

        //implement behind the vehicle in a straight line, both at this angle
        private static bool Start(CToolApproach approach, double east, double degrees)
        {
            CToolGuide line = Line();
            double heading = degrees * Math.PI / 180.0;
            double toolEast = east - (Math.Sin(heading) * Length);
            double toolNorth = -Math.Cos(heading) * Length;
            line.Measure(east, 0, toolEast, toolNorth, Length);
            approach.Update(line, east, 0, heading, toolEast, toolNorth, 1, 0, 2.6, 35, 4, 2, 0.1);
            return approach.isActive;
        }

        [Test]
        public void ComesFromTheSide_MakesAWay()
        {
            CToolApproach approach = new CToolApproach();
            Assert.That(Start(approach, -10, 45), Is.True);
            Assert.That(approach.past, Is.GreaterThan(0.3).And.LessThan(1.5));
        }

        [Test]
        public void CornerInFront_WaitsUntilItIsBehind()
        {
            CToolApproach approach = new CToolApproach();
            CToolGuide line = new CToolGuide();
            line.AddPoint(-60, 0);
            line.AddPoint(0, 0);
            line.AddPoint(0, 200);
            line.Measure(-10, -2, -16, -2, Length);
            approach.Update(line, -10, -2, Math.PI / 2, -16, -2, 1, 0, 2.6, 35, 4, 2, 0.1);
            Assert.That(approach.isActive, Is.False);

            line.Measure(2, 5, 2, -1, Length);
            approach.Update(line, 2, 5, 0, 2, -1, 1, 0, 2.6, 35, 4, 2, 0.1);
            Assert.That(approach.isActive, Is.True);
        }

        [Test]
        public void OnTheLine_DoesNothing()
        {
            Assert.That(Start(new CToolApproach(), 0, 0), Is.False);
        }

        [Test]
        public void NearTheLine_EndsAndDoesNotBeginAgain()
        {
            CToolApproach approach = new CToolApproach();
            Assert.That(Start(approach, -3, 45), Is.True);

            CToolGuide line = Line();
            line.Measure(0.05, 20, -0.05, 14, Length);
            approach.Update(line, 0.05, 20, 0, -0.05, 14, 1, 0, 2.6, 35, 4, 2, 0.1);
            line = Line();
            line.Measure(0.05, 20.2, -0.05, 14.2, Length);
            approach.Update(line, 0.05, 20.2, 0, -0.05, 14.2, 1, 0, 2.6, 35, 4, 2, 0.1);
            Assert.That(approach.isActive, Is.False);

            line = Line();
            line.Measure(1, 30, 0.8, 24, Length);
            approach.Update(line, 1, 30, 0.2, 0.8, 24, 1, 0, 2.6, 35, 4, 2, 0.1);
            Assert.That(approach.isActive, Is.False);
        }
    }
}
