using NUnit.Framework;
using System;
using System.IO;
using System.Linq;

namespace AgOpenGPS.Tests.Classes
{
    public class CSteerLogTests
    {
        private class Inside
        {
            public bool isShown { get; set; } = true;
        }

        private class Settings
        {
            public double gain = 1.5;
            public string name = "a,b";
            public string AgShareApiKey = "secret";
            public Inside inside = new Inside();
        }

        private string directory;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "SteerLog_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(directory, true);
        }

        [Test]
        public void EveryCycle_HasAValueForEveryColumn()
        {
            CSteerLog log = new CSteerLog("a", "b", "c", "d");
            log.Start(directory, "test", "1");
            for (int i = 0; i < 100; i++)
            {
                log.Add(i + 0.12345, 2);
                log.Add(i);
                log.Add(true);
                log.AddNothing();
                log.EndCycle();
            }
            log.Stop();

            string[] lines = File.ReadAllLines(log.CyclesFile);
            Assert.That(log.Problem, Is.Empty);
            Assert.That(log.Lost, Is.EqualTo(0));
            Assert.That(lines, Has.Length.EqualTo(101));
            Assert.That(lines[0], Is.EqualTo("time_utc,t_s,a,b,c,d"));
            Assert.That(lines.Select(line => line.Split(',').Length), Is.All.EqualTo(6));
            Assert.That(lines[8], Does.EndWith(",7.12,7,1,"));
        }

        [Test]
        public void Settings_AreWrittenAtTheStartAndWhenTheyChange()
        {
            Settings settings = new Settings();
            CSteerLog log = new CSteerLog("a");
            log.WatchAll("Test", typeof(Settings), () => settings);
            log.Start(directory, "test", "1");
            log.CheckSettings();
            settings.gain = 2;
            log.CheckSettings();
            //a loaded profile is a new object
            settings = new Settings { gain = 2 };
            settings.inside.isShown = false;
            log.Stop();

            string[] lines = File.ReadAllLines(log.SettingsFile);
            Assert.That(lines.Count(line => line.Contains(",start,Test,")), Is.EqualTo(3));
            Assert.That(lines, Has.Some.EndsWith(",start,Test,gain,,1.5"));
            Assert.That(lines, Has.Some.EndsWith(",start,Test,name,,\"a,b\""));

            string[] changes = lines.Where(line => line.Contains(",change,")).ToArray();
            Assert.That(changes, Has.Length.EqualTo(2));
            Assert.That(changes[0], Does.EndWith(",change,Test,gain,1.5,2"));
            Assert.That(changes[1], Does.EndWith(",change,Test,inside.isShown,True,False"));
        }

        [Test]
        public void Secrets_AreNeverWritten()
        {
            CSteerLog log = new CSteerLog("a");
            log.WatchAll("Test", typeof(Settings), () => new Settings());
            log.Start(directory, "test", "1");
            log.Stop();
            Assert.That(File.ReadAllText(log.SettingsFile), Does.Not.Contain("secret"));
        }

        [Test]
        public void Turn_HasALineForEveryPoint()
        {
            CSteerLog log = new CSteerLog("a");
            log.AddTurn(false, true, new[] { new vec3(9, 9, 0) });
            log.Start(directory, "test", "1");
            log.AddTurn(false, true, new[] { new vec3(1.23456, -2, 0), new vec3(3, 4, System.Math.PI / 2) });
            log.AddTurn(true, false, new[] { new vec3(5, 6, 0) });
            log.AddTurn(false, true, new vec3[0]);
            log.Stop();

            string[] lines = File.ReadAllLines(log.TurnsFile);
            Assert.That(lines, Has.Length.EqualTo(4));
            Assert.That(lines[0], Is.EqualTo("time_utc,t_s,turn,source,left,point,e,n,heading"));
            Assert.That(lines[1], Does.EndWith(",1,auto,1,1,1.235,-2,0"));
            Assert.That(lines[2], Does.EndWith(",1,auto,1,2,3,4,90"));
            Assert.That(lines[3], Does.EndWith(",2,manual,0,1,5,6,0"));
            Assert.That(lines[2].Split(',').Take(2), Is.EqualTo(lines[1].Split(',').Take(2)));
        }

        [Test]
        public void NoDirectory_IsAProblemAndNotAnException()
        {
            CSteerLog log = new CSteerLog("a");
            log.Start(Path.Combine(directory, "missing"), "test", "1");
            log.Add(1);
            log.EndCycle();
            log.Stop();
            Assert.That(log.Problem, Is.Not.Empty);
        }
    }
}
