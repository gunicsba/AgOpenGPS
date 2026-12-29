using NUnit.Framework;
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace AgOpenGPS.Tests.Classes
{
    public class CSteerLogArchiveTests
    {
        private string directory;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "SteerLogArchive_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(directory, true);
        }

        private string Make(string name, string text = "a,b")
        {
            string path = Path.Combine(directory, name);
            File.WriteAllText(path, text);
            return path;
        }

        private string[] Names()
        {
            return Directory.GetFiles(directory).Select(Path.GetFileName).OrderBy(name => name, StringComparer.Ordinal).ToArray();
        }

        private string[] Inside(string zip)
        {
            using (ZipArchive archive = ZipFile.OpenRead(Path.Combine(directory, zip)))
                return archive.Entries.Select(entry => entry.FullName).ToArray();
        }

        [Test]
        public void Name_HasTheFieldAndIsNeverUsedTwice()
        {
            DateTime now = new DateTime(2026, 12, 28, 18, 5, 1);
            Assert.That(CSteerLogArchive.NewName(directory, "Nagy tábla", now), Is.EqualTo("Steer_Nagy tábla_2026-12-28_18-05-01"));
            Assert.That(CSteerLogArchive.NewName(directory, "", now), Is.EqualTo("Steer_2026-12-28_18-05-01"));

            Make("Steer_2026-12-28_18-05-01.zip");
            Make("Steer_2026-12-28_18-05-01_2_cycles.csv");
            Assert.That(CSteerLogArchive.NewName(directory, "", now), Is.EqualTo("Steer_2026-12-28_18-05-01_3"));
        }

        [Test]
        public void Zip_HasAllFilesAndTheCsvAreGone()
        {
            CSteerLog log = new CSteerLog("a");
            log.Start(directory, "Steer_A_1", "1");
            log.Add(5);
            log.EndCycle();
            log.Stop();
            string cycles = File.ReadAllText(log.CyclesFile);

            Assert.That(CSteerLogArchive.Zip(directory, "Steer_A_1"), Does.StartWith("Steer log zipped"));
            Assert.That(Names(), Is.EqualTo(new[] { "Steer_A_1.zip" }));
            Assert.That(Inside("Steer_A_1.zip"), Is.EqualTo(new[] { "Steer_A_1_cycles.csv", "Steer_A_1_settings.csv", "Steer_A_1_turns.csv" }));
            using (ZipArchive archive = ZipFile.OpenRead(Path.Combine(directory, "Steer_A_1.zip")))
            using (StreamReader reader = new StreamReader(archive.Entries[0].Open()))
                Assert.That(reader.ReadToEnd(), Is.EqualTo(cycles));
        }

        [Test]
        public void Zip_KeepsTheCsvWhenItFails()
        {
            Make("Steer_A_cycles.csv");
            string settings = Make("Steer_A_settings.csv");
            using (new FileStream(settings, FileMode.Open, FileAccess.Write, FileShare.Read))
                Assert.That(CSteerLogArchive.Zip(directory, "Steer_A"), Does.StartWith("Steer log not zipped"));
            Assert.That(Names(), Is.EqualTo(new[] { "Steer_A_cycles.csv", "Steer_A_settings.csv" }));
        }

        [Test]
        public void Leftovers_AreZippedAndOtherFilesAreNotTouched()
        {
            Make("Steer_A_cycles.csv");
            Make("Steer_A_settings.csv");
            Make("Steer_A_turns.csv");
            //the power went off while this one was made
            Make("Steer_A.zip.part", "half");
            Make("Steer_B_cycles.csv");
            Make("other_cycles.csv");
            Make("Steer_mine.csv");
            Make("AgOpenGPS_Events_Log.txt");

            CSteerLogArchive.ZipLeftovers(directory);
            Assert.That(Names(), Is.EqualTo(new[] { "AgOpenGPS_Events_Log.txt", "Steer_A.zip", "Steer_B.zip", "Steer_mine.csv", "other_cycles.csv" }));
            Assert.That(Inside("Steer_A.zip"), Has.Length.EqualTo(3));
        }

        [Test]
        public void Leftovers_DoNotReplaceACompleteZip()
        {
            Make("Steer_A_cycles.csv");
            Make("Steer_A_settings.csv");
            CSteerLogArchive.Zip(directory, "Steer_A");
            //the power went off while the csv files were deleted
            Make("Steer_A_settings.csv");

            CSteerLogArchive.ZipLeftovers(directory);
            Assert.That(Names(), Is.EqualTo(new[] { "Steer_A.zip" }));
            Assert.That(Inside("Steer_A.zip"), Has.Length.EqualTo(2));
        }

        [Test]
        public void Limit_DeletesOnlyTheOldestZipsOfTheLog()
        {
            string[] files = { "Steer_new.zip", "Steer_old.zip", "Steer_middle.zip", "other.zip", "Steer_old.csv", "events.txt" };
            int[] age = { 1, 30, 20, 40, 40, 40 };
            for (int i = 0; i < files.Length; i++)
                File.SetLastWriteTimeUtc(Make(files[i], new string('x', 100)), DateTime.UtcNow.AddDays(-age[i]));

            Assert.That(CSteerLogArchive.Limit(directory, 600), Is.Empty);
            Assert.That(Names(), Has.Length.EqualTo(6));

            CSteerLogArchive.Limit(directory, 450);
            Assert.That(Names(), Is.EqualTo(new[] { "Steer_new.zip", "Steer_old.csv", "events.txt", "other.zip" }));

            //nothing more to delete, still too large
            CSteerLogArchive.Limit(directory, 10);
            Assert.That(Names(), Is.EqualTo(new[] { "Steer_old.csv", "events.txt", "other.zip" }));
        }
    }
}
