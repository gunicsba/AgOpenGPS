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
        public void Zones_BecomeOneBehindAsWideAsBefore()
        {
            ToolSettings settings = new ToolSettings { setTool_isSectionsNotZones = false, setVehicle_numSections = 6, setVehicle_toolWidth = 6 };
            CTool.MakeFrontSections(settings);
            Assert.That(settings.setVehicle_numSections, Is.EqualTo(2));
            Assert.That(settings.setSection_position2 - settings.setSection_position1, Is.EqualTo(0));
            Assert.That(settings.setSection_position3 - settings.setSection_position2, Is.EqualTo(6));
        }

        [TestCase(-2, 4.5, 0)]
        [TestCase(4, -2, 60)]
        [TestCase(40, -2, 150)]
        public void Picture_BeginsAtTheOneFartherBack(double hitch, double front, int rows)
        {
            Assert.That(CTool.RowsBehind(hitch, front), Is.EqualTo(rows));
        }

        //without a choice: the first of two, the middle one of more
        [TestCase(2, 0, 0)]
        [TestCase(3, 0, 1)]
        [TestCase(7, 0, 3)]
        [TestCase(16, 0, 7)]
        [TestCase(7, 1, 0)]
        [TestCase(7, 7, 6)]
        //less sections than before
        [TestCase(5, 7, 2)]
        public void FrontSection_IsTheChosenOne(int count, int chosen, int expected)
        {
            Assert.That(CTool.FrontSection(count, chosen), Is.EqualTo(expected));
        }

        [TestCase(2, 0, "2")]
        [TestCase(3, 1, "1, 3")]
        [TestCase(7, 3, "1-3, 5-7")]
        [TestCase(4, 0, "2-4")]
        [TestCase(4, 3, "1-3")]
        public void OtherSections_AreTheRest(int count, int front, string expected)
        {
            Assert.That(CTool.OtherSections(count, front), Is.EqualTo(expected));
        }

        [TestCase(true, false, true)]
        [TestCase(false, true, true)]
        [TestCase(false, false, false)]
        public void Both_OnlyWithAMountedOne(bool isRear, bool isFront, bool expected)
        {
            ToolSettings settings = new ToolSettings { setTool_isFrontToo = true, setTool_isToolRearFixed = isRear, setTool_isToolFront = isFront };
            Assert.That(CTool.HasBoth(settings), Is.EqualTo(expected));
        }

        [Test]
        public void SevenSectionsInFront_WithTheMiddleOneBehind()
        {
            CTool.JoinFront(Sections(-8.75, -6.25, -3.75, -1.25, 1.25, 3.75, 6.25, 8.75), 7, 3, -1.25, 1.25,
                out double left, out double right, out double share);
            Assert.That(new[] { left, right, share }, Is.EqualTo(new[] { -8.75, 8.75, 1 }).Within(1e-9));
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
