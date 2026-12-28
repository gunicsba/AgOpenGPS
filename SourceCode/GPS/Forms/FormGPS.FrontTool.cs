//Please, if you use this, share the improvements

using OpenTK.Graphics.OpenGL;
using System;
using System.Collections.Generic;

namespace AgOpenGPS
{
    /// <summary>
    /// A mounted implement in front together with one behind, like a combination of mowers. Guidance uses the one behind.
    /// The front one has its own place, its own section control and its own color on the map
    /// </summary>
    public partial class FormGPS
    {
        //works like one section
        public CSection frontSection = new CSection();
        public CPatches frontStrip;

        private byte[] frontPixels = new byte[1];

        //metres the front implement went, and where that was at the end of its last strips
        private double frontTravelled = 0;
        private readonly Dictionary<List<vec3>, double> frontPaintedAt = new Dictionary<List<vec3>, double>();

        /// <summary>
        /// Everything that is painted. To look at, the strips of the sections are made and used by number in triStrip
        /// </summary>
        public List<CPatches> PaintStrips
        {
            get
            {
                if (frontStrip == null || frontStrip.patchList.Count == 0) return triStrip;
                return new List<CPatches>(triStrip) { frontStrip };
            }
        }

        private void ClearFrontStrip()
        {
            if (frontStrip == null) return;
            frontStrip.isDrawing = false;
            frontStrip.numTriangles = 0;
            frontStrip.patchList.Clear();
            frontStrip.triangleList = new List<vec3>();
            frontPaintedAt.Clear();
            frontSection.isMappingOn = false;
            frontSection.isSectionOn = false;
            frontSection.mappingOnTimer = 0;
            frontSection.mappingOffTimer = 0;
            frontSection.sectionOffTimer = 0;
        }

        //the ends of the front implement in the field
        private void UpdateFrontPoints()
        {
            if (!tool.isFrontToo) return;
            double sine = Math.Sin(fixHeading);
            double cosine = Math.Cos(fixHeading);
            double easting = pivotAxlePos.easting + (sine * tool.frontLength);
            double northing = pivotAxlePos.northing + (cosine * tool.frontLength);
            frontSection.positionLeft = tool.FrontLeft;
            frontSection.positionRight = tool.FrontRight;
            vec2 before = frontSection.leftPoint;
            frontSection.leftPoint = new vec2(easting + (cosine * tool.FrontLeft), northing - (sine * tool.FrontLeft));
            frontSection.rightPoint = new vec2(easting + (cosine * tool.FrontRight), northing - (sine * tool.FrontRight));

            frontTravelled += glm.Distance(before, frontSection.leftPoint);
            if (!frontStrip.isDrawing) return;
            frontPaintedAt[frontStrip.triangleList] = frontTravelled;
            if (frontPaintedAt.Count <= 20) return;

            foreach (List<vec3> strip in new List<List<vec3>>(frontPaintedAt.Keys))
            {
                if (frontTravelled - frontPaintedAt[strip] > 50) frontPaintedAt.Remove(strip);
            }
        }

        //the button of the section that is not there behind the front implement, else what the other buttons say
        private btnStates GetFrontState()
        {
            bool isOn = false, isAuto = false;
            for (int j = 0; j < tool.numOfSections; j++)
            {
                if (section[j].isBehindFront) return section[j].sectionBtnState;
                if (section[j].sectionBtnState == btnStates.On) isOn = true;
                else if (section[j].sectionBtnState == btnStates.Auto) isAuto = true;
            }
            return isOn ? btnStates.On : (isAuto ? btnStates.Auto : btnStates.Off);
        }

        /// <summary>
        /// Section control of the front implement, the same rules as for the sections. Call while the back buffer has the picture
        /// </summary>
        private void UpdateFrontTool()
        {
            if (!tool.isFrontToo)
            {
                if (frontStrip.isDrawing) frontStrip.TurnMappingOff();
                frontSection.isMappingOn = false;
                frontSection.isSectionOn = false;
                return;
            }

            CSection front = frontSection;
            front.sectionBtnState = GetFrontState();

            bool isWanted = false;
            if (front.sectionBtnState == btnStates.On) isWanted = true;
            else if (front.sectionBtnState == btnStates.Auto && avgSpeed >= vehicle.slowSpeedCutoff && !isReverse)
            {
                isWanted = IsFrontNeeded(out bool isOutside);
                if (isOutside)
                {
                    front.sectionOffTimer = 0;
                    front.mappingOffTimer = 0;
                    front.isMappingOn = false;
                }
            }
            front.sectionOnRequest = isWanted;
            front.sectionOffRequest = !isWanted;

            FrontTimers(front);

            //a relay for the section that is not there works for the front implement
            for (int j = 0; j < tool.numOfSections; j++)
            {
                if (section[j].isBehindFront) section[j].isSectionOn = front.isSectionOn;
            }

            if (front.isMappingOn == frontStrip.isDrawing) return;
            if (front.isMappingOn) frontStrip.TurnMappingOn(0);
            else frontStrip.TurnMappingOff();
        }

        //is there something to do in front of it, inside the field
        private bool IsFrontNeeded(out bool isOutside)
        {
            isOutside = false;
            if (bnd.bndList.Count > 0)
            {
                bool isLeftIn = bnd.IsPointInsideFenceArea(frontSection.leftPoint);
                bool isRightIn = bnd.IsPointInsideFenceArea(frontSection.rightPoint);
                if (tool.isSectionOffWhenOut ? !(isLeftIn && isRightIn) : !(isLeftIn || isRightIn))
                {
                    isOutside = true;
                    return false;
                }
            }

            //the picture begins at the implement behind, 10 pixels are a metre
            double ahead = (tool.frontLength - tool.GetHitchLengthFromVehiclePivot()) * 10;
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
                if (!bnd.IsPointInsideHeadArea(new vec2(frontSection.leftPoint.easting + sine, frontSection.leftPoint.northing + cosine))
                    && !bnd.IsPointInsideHeadArea(new vec2(frontSection.rightPoint.easting + sine, frontSection.rightPoint.northing + cosine)))
                    return false;
            }
            return true;
        }

        //the same delays as the sections have
        private void FrontTimers(CSection front)
        {
            if (front.sectionOnRequest)
            {
                front.isSectionOn = true;
                front.sectionOffTimer = (int)(gpsHz * tool.turnOffDelay);
                front.mappingOffTimer = 0;
                if (!front.isMappingOn)
                {
                    if (front.mappingOnTimer == 0) front.mappingOnTimer = Math.Max(1, (int)((tool.lookAheadOnSetting * gpsHz) - 1));
                    if (front.mappingOnTimer > 1) front.mappingOnTimer--;
                    else
                    {
                        front.isMappingOn = true;
                        front.mappingOnTimer = 0;
                    }
                }
                return;
            }

            front.mappingOnTimer = 0;
            if (front.sectionOffTimer > 0) front.sectionOffTimer--;
            if (front.sectionOffTimer == 0) front.isSectionOn = false;

            if (!front.isMappingOn) return;
            if (front.mappingOffTimer == 0)
            {
                if (tool.lookAheadOffSetting > 0) front.mappingOffTimer = (int)((tool.lookAheadOffSetting * gpsHz) + 4);
                else if (tool.turnOffDelay > 0) front.mappingOffTimer = (int)(tool.turnOffDelay * gpsHz);
            }
            if (front.mappingOffTimer > 1) front.mappingOffTimer--;
            else
            {
                front.isMappingOn = false;
                front.mappingOffTimer = 0;
            }
        }

        /// <summary>
        /// What the front implement did, for section control. Not the last metres: that is where the implement behind still has to work
        /// </summary>
        private void DrawFrontInBackBuffer()
        {
            if (frontStrip == null) return;

            for (int p = frontStrip.patchList.Count - 1; p >= 0; p--)
            {
                List<vec3> strip = frontStrip.patchList[p];
                double skip = OwnPathToSkip(strip);
                int count = strip.Count;
                while (skip > 0 && count > 4)
                {
                    skip -= glm.Distance(strip[count - 1], strip[count - 3]);
                    count -= 2;
                }
                if (count <= 4) continue;

                bool isNear = false;
                for (int i = 1; i < count && !isNear; i += 3)
                {
                    isNear = Math.Abs(strip[i].easting - toolPos.easting) < 50 && Math.Abs(strip[i].northing - toolPos.northing) < 50;
                }
                if (!isNear) continue;

                GL.Begin(PrimitiveType.TriangleStrip);
                for (int i = 1; i < count; i++) GL.Vertex3(strip[i].easting, strip[i].northing, 0);
                GL.End();
            }
        }

        //metres at the end of this strip that are between the two implements now, none when it was painted longer ago
        private double OwnPathToSkip(List<vec3> strip)
        {
            if (!tool.isFrontToo || !frontPaintedAt.TryGetValue(strip, out double paintedAt)) return 0;
            return tool.frontLength - tool.GetHitchLengthFromVehiclePivot() + 3.0 - (frontTravelled - paintedAt);
        }

        //from the last painted point to where it is now
        private void DrawFrontFollowUp()
        {
            if (frontStrip == null || !frontStrip.isDrawing || !tool.isFrontToo) return;
            List<vec3> strip = frontStrip.triangleList;
            int count = strip.Count;
            if (count < 3) return;

            GL.Color4(tool.frontColor.R, tool.frontColor.G, tool.frontColor.B, isDay ? (byte)152 : (byte)76);
            GL.Begin(PrimitiveType.TriangleStrip);
            GL.Vertex3(frontSection.leftPoint.easting, frontSection.leftPoint.northing, 0);
            GL.Vertex3(frontSection.rightPoint.easting, frontSection.rightPoint.northing, 0);
            GL.Vertex3(strip[count - 2].easting, strip[count - 2].northing, 0);
            GL.Vertex3(strip[count - 1].easting, strip[count - 1].northing, 0);
            GL.End();
        }

        /// <summary>
        /// Lines are planned with the width of both together. Call when the sections have their places
        /// </summary>
        private void ApplyFrontTool()
        {
            if (!tool.isFrontToo)
            {
                for (int j = 0; j < MAXSECTIONS; j++) section[j].isBehindFront = false;
                //was it there before, then the offset is not the one of the settings
                if (tool.isOffsetOfBoth) tool.offset = Properties.ToolSettings.Default.setVehicle_toolOffset;
                tool.isOffsetOfBoth = false;
                return;
            }

            CTool.PlaceBoth(section, tool.numOfSections, tool.FrontLeft, tool.FrontRight, tool.isMiddleOff, out double left, out double right);
            tool.width = right - left;
            tool.offset = (left + right) * 0.5;
            tool.isOffsetOfBoth = true;
        }
    }
}
