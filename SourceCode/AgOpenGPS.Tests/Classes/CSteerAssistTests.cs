using AgOpenGPS;
using NUnit.Framework;
using System;

namespace AgOpenGPS.Tests.Classes
{
    public class CSteerAssistTests
    {
        private const double Dt = 0.1;
        private const double Speed = 2.2;

        [Test]
        public void OnTheLine_DoesNotChangeTheAngle()
        {
            CSteerAssist assist = new CSteerAssist();
            double angle = 0;
            for (int i = 0; i < 100; i++) angle = assist.Correct(1.0, 0, 0, true, 1.0, Speed, 30, Dt);
            Assert.That(angle, Is.EqualTo(1.0).Within(1e-9));
        }

        [Test]
        public void RunningBesideTheLine_OnFlatGround_AddsAngleUntilItHelps()
        {
            CSteerAssist assist = new CSteerAssist();
            double angle = 0;
            for (int i = 0; i < 300; i++)
            {
                assist.SetRoll(0, Dt);
                angle = assist.Correct(0, 0.05, 0, true, 1.0, Speed, 30, Dt);
            }
            Assert.That(angle, Is.LessThan(-1.0));
        }

        [Test]
        public void RunningBesideTheLine_OnASlope_IsLeftAlone()
        {
            CSteerAssist assist = new CSteerAssist();
            for (int i = 0; i < 100; i++) assist.SetRoll(8, Dt);
            for (int i = 0; i < 300; i++)
            {
                assist.SetRoll(8, Dt);
                assist.Correct(0, 0.05, 0, true, 1.0, Speed, 30, Dt);
            }
            Assert.That(assist.pullAngle, Is.EqualTo(0).Within(1e-9));
        }

        [Test]
        public void OnASlope_WhatLastsIsNotCorrected()
        {
            //a constant uphill angle beside the line is how it has to be there
            CSteerAssist assist = new CSteerAssist { steerStrength = 150 };
            double angle = 0;
            for (int i = 0; i < 600; i++)
            {
                assist.SetRoll(7, Dt);
                angle = assist.Correct(2.0, 0.1, 0, true, 1.0, Speed, 30, Dt);
            }
            Assert.That(angle, Is.EqualTo(2.0).Within(0.05));
        }

        [Test]
        public void SlopeShift_GivesTheRightPlaceBesideTheLine()
        {
            CSteerAssist assist = new CSteerAssist { slopeShift = 1.5 };
            for (int i = 0; i < 200; i++) assist.SetRoll(6, Dt);
            Assert.That(assist.slopeOffset, Is.EqualTo(0.09).Within(0.001));
        }

        [Test]
        public void GrowingErrorOnTheLeft_SteersToTheRight()
        {
            CSteerAssist assist = new CSteerAssist();
            double angle = 0;
            for (int i = 0; i < 10; i++) angle = assist.Correct(0, -0.05 - (0.02 * i), -5, true, 1.0, Speed, 30, Dt);
            Assert.That(angle, Is.GreaterThan(0.3));
        }

        [Test]
        public void SensorOffset_IsLearned()
        {
            CSteerAssist assist = new CSteerAssist();
            //driving straight while the sensor says 1.5
            for (int i = 0; i < 1200; i++) assist.Learn(1.5, 1.0, Speed, 2.6, Dt);
            Assert.That(assist.learnedAngle, Is.EqualTo(1.5).Within(0.05));
        }

        [Test]
        public void VehicleTurnsLessThanTheWheelsAsk_IsSeenWithinASecond()
        {
            CSteerAssist assist = new CSteerAssist();
            assist.Learn(3.0, 1.0, Speed, 2.6, Dt);
            //wheels at 3 degrees right, the vehicle keeps going straight
            for (int i = 0; i < 10; i++) assist.Learn(3.0, 1.0, Speed, 2.6, Dt);
            Assert.That(assist.inertiaAngle, Is.GreaterThan(1.0));
        }

        [Test]
        public void SteerStrength_MultipliesTheCalculatedAngle()
        {
            CSteerAssist assist = new CSteerAssist { steerStrength = 150 };
            double angle = 0;
            for (int i = 0; i < 10; i++) angle = assist.Correct(2.0, 0, 0, true, 1.0, Speed, 30, Dt);
            Assert.That(angle, Is.EqualTo(3.0).Within(1e-9));
        }

        [Test]
        public void MaxSteerAngle_IsNeverExceeded()
        {
            CSteerAssist assist = new CSteerAssist();
            double angle = 0;
            for (int i = 0; i < 1000; i++) angle = assist.Correct(-29, 0.3, 10, true, 1.0, Speed, 30, Dt);
            Assert.That(Math.Abs(angle), Is.LessThanOrEqualTo(30));
        }
    }
}
