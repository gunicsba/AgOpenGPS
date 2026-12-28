using System;
using NUnit.Framework;

namespace AgOpenGPS.Tests.Classes
{
    public class CCourseCheckTests
    {
        [TestCase(0)]
        [TestCase(2)]
        [TestCase(-3)]
        public void WrongHeading_IsSeen(double degrees)
        {
            //drives north, the heading says something else
            CCourseCheck check = new CCourseCheck();
            double heading = -degrees * Math.PI / 180.0;
            for (int i = 0; i < 60; i++) check.Update(0, i * 0.2, heading, 2, 0.1);

            Assert.That(check.error, Is.EqualTo(degrees).Within(0.05));
        }
    }
}
