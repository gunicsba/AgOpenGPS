using AgOpenGPS.Properties;
using NUnit.Framework;
using System;
using System.IO;

namespace AgOpenGPS.Tests.Classes
{
    public class CFrontToolTests
    {
        private static CSection[] Sections()
        {
            CSection[] sections = new CSection[8];
            for (int j = 0; j < sections.Length; j++) sections[j] = new CSection { isFrontTool = true };
            return sections;
        }

        private static int FrontNumber(CSection[] sections)
        {
            Assert.That(sections, Has.Exactly(1).Matches<CSection>(s => s.isFrontTool));
            return Array.FindIndex(sections, s => s.isFrontTool);
        }

        [Test]
        public void Three_FrontIsBetweenTheTwoBehind()
        {
            CSection[] sections = Sections();
            CTool.PlaceThree(sections, 3, 2.8, 3.2, 0.1);
            Assert.That(FrontNumber(sections), Is.EqualTo(1));
            Assert.That(sections[0].positionLeft, Is.EqualTo(-4.4).Within(1e-9));
            Assert.That(sections[0].positionRight, Is.EqualTo(-1.4).Within(1e-9));
            Assert.That(sections[2].positionLeft, Is.EqualTo(1.4).Within(1e-9));
            Assert.That(sections[2].positionRight, Is.EqualTo(4.6).Within(1e-9));

            CTool.EndsOfBoth(sections, 3, -1.5, 1.5, out double left, out double right);
            Assert.That(right - left, Is.EqualTo(9).Within(1e-9));
        }

        [TestCase(0, 2.9, 0, -1.5, 4.4)]
        [TestCase(0, -2.9, 1, -4.4, 1.5)]
        [TestCase(0, 0, 0, -1.5, 1.5)]
        [TestCase(0.6, 0, 1, -1.5, 2.1)]
        public void Two_AreNumberedFromLeftToRight(double frontOffset, double rearOffset, int front, double bothLeft, double bothRight)
        {
            CSection[] sections = Sections();
            CTool.PlaceTwo(sections, 3, rearOffset, frontOffset);
            Assert.That(FrontNumber(sections), Is.EqualTo(front));
            CSection rear = sections[1 - front];
            Assert.That(rear.positionLeft, Is.EqualTo(rearOffset - 1.5).Within(1e-9));
            Assert.That(rear.positionRight, Is.EqualTo(rearOffset + 1.5).Within(1e-9));
            Assert.That(sections[front].positionRight - sections[front].positionLeft, Is.EqualTo(0));

            CTool.EndsOfBoth(sections, 2, frontOffset - 1.5, frontOffset + 1.5, out double left, out double right);
            Assert.That(left, Is.EqualTo(bothLeft).Within(1e-9));
            Assert.That(right, Is.EqualTo(bothRight).Within(1e-9));
        }

        [Test]
        public void ProfileWithoutFrontTool_DoesNotKeepTheOneBefore()
        {
            string saved = RegistrySettings.toolsDirectory;
            string savedName = RegistrySettings.toolProfileName;
            string directory = Path.Combine(Path.GetTempPath(), "AgOpenGPS_FrontTool_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            RegistrySettings.toolsDirectory = directory;
            try
            {
                ToolSettings settings = new ToolSettings { setTool_isFrontToo = true, setTool_frontWidth = 3.4, setTool_isRearTwo = false, setTool_rearGap = 2.5 };
                settings.Save("Mower");
                settings.Load("Mower");
                Assert.That(settings.setTool_isFrontToo, Is.True);
                Assert.That(settings.setTool_frontWidth, Is.EqualTo(3.4));

                File.WriteAllText(Path.Combine(directory, "Old.xml"), "<?xml version=\"1.0\" encoding=\"utf-8\"?><configuration><userSettings><AgOpenGPS.Properties.ToolSettings>"
                    + "<setting name=\"setVehicle_toolWidth\" serializeAs=\"String\"><value>6</value></setting></AgOpenGPS.Properties.ToolSettings></userSettings></configuration>");
                settings.Load("Old");
                Assert.That(settings.setVehicle_toolWidth, Is.EqualTo(6));
                Assert.That(settings.setTool_isFrontToo, Is.False);
                Assert.That(settings.setTool_frontWidth, Is.EqualTo(3));
                Assert.That(settings.setTool_isRearTwo, Is.True);
                Assert.That(settings.setTool_rearGap, Is.EqualTo(2.8));
            }
            finally
            {
                RegistrySettings.toolsDirectory = saved;
                RegistrySettings.toolProfileName = savedName;
                Directory.Delete(directory, true);
            }
        }
    }
}
