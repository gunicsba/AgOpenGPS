using AgOpenGPS.Properties;
using NUnit.Framework;
using System;
using System.IO;

namespace AgOpenGPS.Tests.Classes
{
    public class CFrontToolTests
    {
        private static CSection[] Sections(params double[] edges)
        {
            CSection[] sections = new CSection[8];
            for (int j = 0; j < sections.Length; j++) sections[j] = new CSection();
            for (int j = 0; j < edges.Length - 1; j++)
            {
                sections[j].positionLeft = edges[j];
                sections[j].positionRight = edges[j + 1];
            }
            return sections;
        }

        [Test]
        public void MowerCombination_MiddleIsEmpty()
        {
            CSection[] sections = Sections(-4.5, -1.4, 1.4, 4.5);
            CTool.PlaceBoth(sections, 3, -1.5, 1.5, true, out double left, out double right);
            Assert.That(sections[0].isBehindFront, Is.False);
            Assert.That(sections[1].isBehindFront, Is.True);
            Assert.That(sections[2].isBehindFront, Is.False);
            Assert.That(sections[5].isBehindFront, Is.False);
            Assert.That(left, Is.EqualTo(-4.5));
            Assert.That(right, Is.EqualTo(4.5));
        }

        [Test]
        public void MiddleThatWorks_KeepsAllSections()
        {
            CSection[] sections = Sections(-4.5, -1.4, 1.4, 4.5);
            CTool.PlaceBoth(sections, 3, -1.5, 1.5, false, out _, out _);
            Assert.That(sections, Has.All.Matches<CSection>(s => !s.isBehindFront));
        }

        [Test]
        public void RearOnOneSide_WidthIsOfBothTogether()
        {
            CSection[] sections = Sections(1.4, 4.4);
            CTool.PlaceBoth(sections, 1, -1.5, 1.5, true, out double left, out double right);
            Assert.That(sections[0].isBehindFront, Is.False);
            Assert.That(right - left, Is.EqualTo(5.9).Within(1e-9));
            Assert.That((left + right) * 0.5, Is.EqualTo(1.45).Within(1e-9));
        }

        [Test]
        public void NarrowRear_StillWorks()
        {
            CSection[] sections = Sections(-1, 0, 1);
            CTool.PlaceBoth(sections, 2, -1.5, 1.5, true, out double left, out double right);
            Assert.That(sections, Has.All.Matches<CSection>(s => !s.isBehindFront));
            Assert.That(right - left, Is.EqualTo(3));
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
                ToolSettings settings = new ToolSettings { setTool_isFrontToo = true, setTool_frontWidth = 3.4, setTool_isFrontMiddleOff = false };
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
                Assert.That(settings.setTool_isFrontMiddleOff, Is.True);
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
