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
            CSection[] sections = new CSection[edges.Length - 1];
            for (int j = 0; j < sections.Length; j++) sections[j] = new CSection { positionLeft = edges[j], positionRight = edges[j + 1] };
            return sections;
        }

        //three with a gap, the front one a little wider than the gap
        [TestCase(new[] { -4.4, -1.4, 1.4, 4.6 }, 1, 0, 9.0, 2.8 / 3)]
        //behind on the right side
        [TestCase(new[] { -1.4, 1.4, 4.4 }, 0, 0, 5.9, 2.9 / 3)]
        //behind on the left side, without a gap
        [TestCase(new[] { -4.4, -4.4, -1.4 }, 0, 0, 5.9, 2.9 / 3)]
        //completely behind the front one, and wider than it
        [TestCase(new[] { -1.5, -1.5, 1.5 }, 0, 0, 3.0, 0)]
        [TestCase(new[] { -3.0, -3.0, 3.0 }, 0, 0.5, 6.0, 0)]
        //three without a gap
        [TestCase(new[] { -3.0, 0.0, 0.0, 3.0 }, 1, 0, 6.0, 0)]
        public void Both_WidthAndWorkedArea(double[] edges, int front, double offset, double width, double share)
        {
            CTool.JoinFront(Sections(edges), edges.Length - 1, front, offset - 1.5, offset + 1.5, out double left, out double right, out double shareOfFront);
            Assert.That(right - left, Is.EqualTo(width).Within(1e-9));
            Assert.That(shareOfFront, Is.EqualTo(share).Within(1e-9));
        }

        [Test]
        public void OtherSections_BecomeOneBehindAsWideAsBefore()
        {
            ToolSettings settings = new ToolSettings { setVehicle_numSections = 6, setVehicle_toolWidth = 6 };
            CTool.MakeFrontSections(settings);
            Assert.That(settings.setVehicle_numSections, Is.EqualTo(2));
            Assert.That(settings.setSection_position2 - settings.setSection_position1, Is.EqualTo(0));
            Assert.That(settings.setSection_position3 - settings.setSection_position2, Is.EqualTo(6));
        }

        [Test]
        public void TwoOrThreeSections_StayAsTheyAre()
        {
            ToolSettings settings = new ToolSettings { setVehicle_numSections = 3, setSection_position1 = -4, setSection_position2 = -1, setVehicle_toolWidth = 6 };
            CTool.MakeFrontSections(settings);
            Assert.That(settings.setVehicle_numSections, Is.EqualTo(3));
            Assert.That(settings.setSection_position2, Is.EqualTo(-1));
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
                ToolSettings settings = new ToolSettings { setTool_isFrontToo = true, setTool_frontWidth = 3.4 };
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
