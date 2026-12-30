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

        //radius of the turn, smallest of the vehicle, offsets of the exit and entry arc, what is driven
        [TestCase(8, 5, 0, 0, 8, 8)]
        [TestCase(8, 5, 0, 4, 8, 12)]
        [TestCase(8, 5, 2, -2, 10, 6)]
        [TestCase(9, 5, 2, -2, 11, 7)]
        [TestCase(8, 5, -3.5, -6, 5, 5)]
        public void ExitAndEntryArcAreSetSeparately(double radius, double smallest, double exit, double entry, double exitDriven, double entryDriven)
        {
            AgOpenGPS.Properties.ToolSettings settings = AgOpenGPS.Properties.ToolSettings.Default;
            double exitBefore = settings.setHalfTurn_exitOffset;
            double entryBefore = settings.setHalfTurn_entryOffset;
            try
            {
                settings.setHalfTurn_exitOffset = exit;
                settings.setHalfTurn_entryOffset = entry;
                CHalfOmega turn = new CHalfOmega();
                Assert.That(CYouTurn.ShapeHalfOmega(turn, 6, radius, smallest, 0, 0.5), Is.True);
                Assert.That(turn.exitRadius, Is.EqualTo(exitDriven));
                Assert.That(turn.turnRadius, Is.EqualTo(radius));
                Assert.That(turn.entryRadius, Is.EqualTo(entryDriven));
                Assert.That(turn.maxAngle, Is.EqualTo(80));
            }
            finally
            {
                settings.setHalfTurn_exitOffset = exitBefore;
                settings.setHalfTurn_entryOffset = entryBefore;
            }
        }

        //the lowest place of the slider is the smallest radius, and every step above it changes something
        [TestCase(6.5, 5.7, -0.8)]
        [TestCase(6.5, 5.72, -0.8)]
        [TestCase(8, 8, 0)]
        [TestCase(8, 0, -7)]
        public void LowestOffsetIsTheSmallestRadius(double radius, double smallest, double expected)
        {
            double lowest = CYouTurn.LowestHalfOmegaOffset(radius, smallest);
            Assert.That(lowest, Is.EqualTo(expected).Within(1e-9));
            Assert.That(CYouTurn.HalfOmegaArc(radius, smallest, lowest), Is.EqualTo(Math.Max(1, smallest)).Within(1e-9));
            Assert.That(CYouTurn.HalfOmegaArc(radius, smallest, lowest + 0.1), Is.GreaterThan(Math.Max(1, smallest)));
        }

        [TestCase(6, 4, 90)]
        [TestCase(18, 4, 90)]
        [TestCase(18, -4, 90)]
        [TestCase(18, 3, 60)]
        [TestCase(18, -3, 120)]
        public void FindsThePartsForTheDrawing(double width, double bulge, double headland)
        {
            CHalfOmega turn = new CHalfOmega { width = width, bulge = bulge, headland = headland * Math.PI / 180 };
            Assert.That(turn.Make(0.5), Is.True);
            turn.FindArcs(out int exit, out int entry, out int widest);
            Assert.That(exit, Is.GreaterThan(0));
            Assert.That(entry, Is.LessThan(turn.count - 1));
            Assert.That(entry, Is.GreaterThan(exit));
            if (bulge > 0) Assert.That(widest, Is.InRange(exit + 1, entry - 1));
            if (bulge > 0) Assert.That(turn.x[widest] - width, Is.EqualTo(turn.outside).Within(1e-9));
            else Assert.That(-turn.x[widest], Is.EqualTo(turn.outside).Within(1e-9));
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
