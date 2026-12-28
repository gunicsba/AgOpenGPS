using AgOpenGPS;
using NUnit.Framework;
using System;

namespace AgOpenGPS.Tests.Classes
{
    public class CSteerAutoTuneTests
    {
        private static double[] Settings()
        {
            //strength, inertia, growth, hold, speed factor, acquire, P, min pwm, max pwm, slope shift
            return new double[] { 120, 60, 50, 3, 1.5, 0.9, 50, 25, 180, 0 };
        }

        private static void Drive(CSteerAutoTune tune, double distance, double authority, int delay)
        {
            for (int i = 0; i < 1000; i++)
            {
                double command = 3 * Math.Sin(i * 0.05);
                double actual = 3 * Math.Sin((i - delay) * 0.05);
                tune.Add(command, actual, 60, distance, 0, 3.3, authority, 0.1);
            }
        }

        [Test]
        public void SmallError_ChangesNothing()
        {
            CSteerAutoTune tune = new CSteerAutoTune();
            tune.Start(Settings(), true);
            Drive(tune, 0.01, 1, 3);
            Assert.That(tune.state, Is.EqualTo(CSteerAutoTune.StateReady));
            Assert.That(tune.result, Is.EqualTo(CSteerAutoTune.ResultGood));
            Assert.That(tune.next, Is.EqualTo(tune.now));
            Assert.That(tune.steerDelay, Is.EqualTo(0.3).Within(0.11));
        }

        [Test]
        public void BigError_SuggestsMore_AndGoesBackWhenItGetsWorse()
        {
            CSteerAutoTune tune = new CSteerAutoTune();
            tune.Start(Settings(), true);
            Drive(tune, 0.08, 1, 3);
            Assert.That(tune.next[CSteerAutoTune.Strength], Is.EqualTo(130));
            tune.Applied();

            tune.Start((double[])tune.next.Clone(), true);
            Drive(tune, 0.15, 1, 3);
            Assert.That(tune.result, Is.EqualTo(CSteerAutoTune.ResultWorseThanBefore));
            Assert.That(tune.next, Is.EqualTo(Settings()));
        }

        [Test]
        public void Swinging_SuggestsLess()
        {
            CSteerAutoTune tune = new CSteerAutoTune();
            tune.Start(Settings(), true);
            Drive(tune, 0.08, 0.5, 3);
            Assert.That(tune.next[CSteerAutoTune.Strength], Is.LessThan(120));
            Assert.That(tune.next[CSteerAutoTune.Inertia], Is.LessThan(60));
        }

        [Test]
        public void SlowWheels_ChangesOnlyTheGain()
        {
            CSteerAutoTune tune = new CSteerAutoTune();
            tune.Start(Settings(), true);
            Drive(tune, 0.08, 1, 8);
            Assert.That(tune.result, Is.EqualTo(CSteerAutoTune.ResultGainSlow));
            Assert.That(tune.next[CSteerAutoTune.GainP], Is.GreaterThan(50));
            Assert.That(tune.next[CSteerAutoTune.Strength], Is.EqualTo(120));
            Assert.That(tune.next[CSteerAutoTune.Hold], Is.EqualTo(3));
        }
    }
}
