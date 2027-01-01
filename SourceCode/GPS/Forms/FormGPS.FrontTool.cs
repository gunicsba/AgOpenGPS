//Please, if you use this, share the improvements

using OpenTK.Graphics.OpenGL;
using System;
using System.Collections.Generic;

namespace AgOpenGPS
{
    /// <summary>
    /// An implement in front together with one behind, like a combination of mowers. Guidance uses the one behind.
    /// The front one is a section in the list with its button, relay and delays, only its place and its color are its own
    /// </summary>
    public partial class FormGPS
    {
        private byte[] frontPixels = new byte[1];

        //rows of the back buffer picture below the implement of the guidance
        private int frontRowsBehind = 0;

        //metres the front implement went, and where that was at the end of its last strips
        private double frontTravelled = 0;
        private readonly Dictionary<List<vec3>, double> frontPaintedAt = new Dictionary<List<vec3>, double>();

        //the ends of the front implement in the field
        private void UpdateFrontPoints()
        {
            if (!tool.isFrontToo) return;
            double sine = Math.Sin(fixHeading);
            double cosine = Math.Cos(fixHeading);
            double easting = pivotAxlePos.easting + (sine * tool.frontLength);
            double northing = pivotAxlePos.northing + (cosine * tool.frontLength);
            vec2 before = tool.frontLeftPoint;
            tool.frontLeftPoint = new vec2(easting + (cosine * tool.FrontLeft), northing - (sine * tool.FrontLeft));
            tool.frontRightPoint = new vec2(easting + (cosine * tool.FrontRight), northing - (sine * tool.FrontRight));

            frontTravelled += glm.Distance(before, tool.frontLeftPoint);
            foreach (CPatches strip in triStrip)
            {
                if (strip.isDrawing && strip.isFront) frontPaintedAt[strip.triangleList] = frontTravelled;
            }
            if (frontPaintedAt.Count <= 20) return;

            foreach (List<vec3> strip in new List<List<vec3>>(frontPaintedAt.Keys))
            {
                if (frontTravelled - frontPaintedAt[strip] > 50) frontPaintedAt.Remove(strip);
            }
        }

        /// <summary>
        /// Is there something to do in front of it, inside the field. Call while the back buffer has the picture
        /// </summary>
        private bool IsFrontNeeded(CSection front)
        {
            if (bnd.bndList.Count > 0)
            {
                bool isLeftIn = bnd.IsPointInsideFenceArea(tool.frontLeftPoint);
                bool isRightIn = bnd.IsPointInsideFenceArea(tool.frontRightPoint);
                front.isInBoundary = tool.isSectionOffWhenOut ? isLeftIn && isRightIn : isLeftIn || isRightIn;
                if (!front.isInBoundary)
                {
                    front.sectionOffTimer = 0;
                    return false;
                }
            }

            //the picture begins at the implement that is farther back, 10 pixels are a metre
            double ahead = ((tool.frontLength - tool.GetHitchLengthFromVehiclePivot()) * 10) + frontRowsBehind;
            double speed = Math.Abs(avgSpeed) / 3.6 * 10;
            double lookOn = Math.Min(200, speed * tool.lookAheadOnSetting);
            double lookOff = Math.Min(160, speed * tool.lookAheadOffSetting);

            int bottom = Math.Max(0, Math.Min(297, (int)(ahead + lookOff)));
            int top = Math.Max(bottom, Math.Min(298, (int)(ahead + lookOn)));
            int high = top - bottom + 1;
            int left = Math.Max(0, Math.Min(498, 250 + (int)Math.Round(tool.FrontLeft * 10)));
            int right = Math.Max(left + 1, Math.Min(500, 250 + (int)Math.Round(tool.FrontRight * 10)));
            int wide = right - left;

            if (frontPixels.Length < wide * high) frontPixels = new byte[wide * high];
            GL.ReadPixels(left, bottom, wide, high, PixelFormat.Green, PixelType.UnsignedByte, frontPixels);

            int empty = 0;
            bool isHeadlandLine = false;
            for (int i = 0; i < wide * high; i++)
            {
                if (frontPixels[i] == 0) empty++;
                else if (frontPixels[i] == 250) isHeadlandLine = true;
            }
            if (empty * 100 / (wide * high) <= 100 - tool.minCoverage) return false;

            if (bnd.isHeadlandOn && bnd.isSectionControlledByHeadland && !isHeadlandLine
                && bnd.bndList.Count > 0 && bnd.bndList[0].hdLine.Count > 0)
            {
                double sine = Math.Sin(fixHeading) * lookOn * 0.1;
                double cosine = Math.Cos(fixHeading) * lookOn * 0.1;
                if (!bnd.IsPointInsideHeadArea(new vec2(tool.frontLeftPoint.easting + sine, tool.frontLeftPoint.northing + cosine))
                    && !bnd.IsPointInsideHeadArea(new vec2(tool.frontRightPoint.easting + sine, tool.frontRightPoint.northing + cosine)))
                    return false;
            }
            return true;
        }

        /// <summary>
        /// How many points of a strip count for section control: not the last metres of the front implement,
        /// they are between the two implements now and that is where the one behind still has to work
        /// </summary>
        private int CountWithoutOwnPath(List<vec3> strip)
        {
            int count = strip.Count;
            if (!tool.isFrontToo || !frontPaintedAt.TryGetValue(strip, out double paintedAt)) return count;

            double skip = tool.frontLength - tool.GetHitchLengthFromVehiclePivot() + 3.0 - (frontTravelled - paintedAt);
            while (skip > 0 && count > 4)
            {
                skip -= glm.Distance(strip[count - 1], strip[count - 3]);
                count -= 2;
            }
            return count > 4 ? count : 0;
        }

        //from the last painted point to where it is now
        private void DrawFrontFollowUp()
        {
            if (!tool.isFrontToo) return;
            CPatches front = triStrip.Find(strip => strip.isDrawing && strip.isFront);
            if (front == null || front.triangleList.Count < 3) return;

            List<vec3> points = front.triangleList;
            int count = points.Count;
            GL.Color4(tool.FrontColor.R, tool.FrontColor.G, tool.FrontColor.B, isDay ? (byte)152 : (byte)76);
            GL.Begin(PrimitiveType.TriangleStrip);
            GL.Vertex3(tool.frontLeftPoint.easting, tool.frontLeftPoint.northing, 0);
            GL.Vertex3(tool.frontRightPoint.easting, tool.frontRightPoint.northing, 0);
            GL.Vertex3(points[count - 2].easting, points[count - 2].northing, 0);
            GL.Vertex3(points[count - 1].easting, points[count - 1].northing, 0);
            GL.End();
        }

        /// <summary>
        /// Number, places and width of the sections again, after the front implement was switched on, off or changed
        /// </summary>
        public void LoadSections()
        {
            tool.LoadSectionCount();
            if (tool.isSectionsNotZones)
            {
                SectionSetPosition();
                SectionCalcWidths();
            }
            else SectionCalcMulti();
        }

        /// <summary>
        /// Lines are planned with the width of both together. Call when the sections have their places
        /// </summary>
        private void ApplyFrontTool()
        {
            int front = tool.FrontNumber;
            for (int j = 0; j < MAXSECTIONS; j++)
            {
                if (section[j].isFrontTool == (j == front)) continue;
                section[j].isFrontTool = j == front;
                //other strips from the next cycle on, also when the same sections stay on
                lastNumber = ulong.MaxValue;
            }

            if (front < 0)
            {
                //was it there before, then the offset is not the one of the settings
                if (tool.isOffsetOfBoth) tool.offset = Properties.ToolSettings.Default.setVehicle_toolOffset;
                tool.isOffsetOfBoth = false;
                return;
            }

            //the machine module gets the width of what this number switches
            section[front].sectionWidth = tool.frontWidth;
            CTool.JoinFront(section, tool.numOfSections, front, tool.FrontLeft, tool.FrontRight,
                out double left, out double right, out tool.frontShare);
            tool.width = right - left;
            tool.offset = (left + right) * 0.5;
            tool.isOffsetOfBoth = true;
        }
    }
}
