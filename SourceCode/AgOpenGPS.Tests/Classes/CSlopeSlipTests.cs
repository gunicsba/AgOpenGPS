using NUnit.Framework;

namespace AgOpenGPS.Tests.Classes
{
    public class CSlopeSlipTests
    {
        private static CSlopeSlip Drive(double slipPerDegree)
        {
            //there and back on a slope of 7 degrees, the IMU is 40 degrees off
            CSlopeSlip slip = new CSlopeSlip();
            for (int pass = 0; pass < 4; pass++)
            {
                double roll = pass % 2 == 0 ? 7 : -7;
                for (int i = 0; i < 50; i++) slip.Update(40, 0, 20, 2, 0.1);
                for (int i = 0; i < 1000; i++) slip.Update(40 + (slipPerDegree * roll), roll, 0, 2, 0.1);
            }
            return slip;
        }

        [Test]
        public void Crosswise_IsLearnedFromBothDirections()
        {
            CSlopeSlip slip = Drive(0.4);
            Assert.That(slip.perDegree, Is.EqualTo(0.4).Within(0.03));
            //2.5 m behind the axle, 2.8 degrees: 12 cm to the low side
            Assert.That(slip.Shift(7, 2.5), Is.EqualTo(0.122).Within(0.01));
            Assert.That(slip.Shift(-7, 2.5), Is.EqualTo(-0.122).Within(0.01));
        }

        [Test]
        public void SuddenSlide_IsShownAndEnds()
        {
            CSlopeSlip slip = Drive(0.4);
            for (int i = 0; i < 50; i++) slip.Update(40, 0, 20, 2, 0.1);
            for (int i = 0; i < 300; i++) slip.Update(42.8, 7, 0, 2, 0.1);
            Assert.That(slip.isSliding, Is.False);
            for (int i = 0; i < 150; i++) slip.Update(46.8, 7, 0, 2, 0.1);
            Assert.That(slip.isSliding, Is.True);
            Assert.That(slip.now, Is.EqualTo(6.8).Within(0.7));
            for (int i = 0; i < 150; i++) slip.Update(42.8, 7, 0, 2, 0.1);
            Assert.That(slip.isSliding, Is.False);
        }

        [Test]
        public void NoSlip_NoShift()
        {
            Assert.That(Drive(0).Shift(7, 2.5), Is.EqualTo(0).Within(0.01));
        }
    }
}
