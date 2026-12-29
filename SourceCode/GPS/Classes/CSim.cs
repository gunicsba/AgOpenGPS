using AgOpenGPS.Core.Models;
using System;

namespace AgOpenGPS
{
    public class CSim
    {
        private readonly FormGPS mf;

        #region properties sim

        public Wgs84 CurrentLatLon { get; set; }

        public double headingTrue, stepDistance = 0.0, steerAngle, steerangleAve = 0.0;
        public double steerAngleScrollBar = 0;

        public bool isAccelForward, isAccelBack;

        #endregion properties sim

        public CSim(FormGPS _f)
        {
            mf = _f;
            CurrentLatLon = new Wgs84(
                Properties.Settings.Default.setGPS_SimLatitude,
                Properties.Settings.Default.setGPS_SimLongitude);
        }

        /// <summary>
        /// How much a vehicle with this wheelbase turns while it drives this far, radians
        /// </summary>
        public static double HeadingChange(double distance, double steerAngleDegrees, double wheelbase)
        {
            //not set, 0.5 is the smallest one of the settings
            if (wheelbase < 0.5) wheelbase = 2;
            return distance * Math.Tan(glm.toRadians(steerAngleDegrees)) / wheelbase;
        }

        /// <summary>
        /// Where the antenna goes when the rear axle rolls this far along the new heading. The antenna is ahead of the axle,
        /// so in a turn it also swings out
        /// </summary>
        public static void AntennaStep(double headingBefore, double heading, double distance, double antennaPivot,
            out double bearing, out double length)
        {
            //right above the axle, or going straight
            if (antennaPivot == 0 || headingBefore == heading)
            {
                bearing = heading;
                length = distance;
                return;
            }

            double easting = (Math.Sin(heading) * (distance + antennaPivot)) - (Math.Sin(headingBefore) * antennaPivot);
            double northing = (Math.Cos(heading) * (distance + antennaPivot)) - (Math.Cos(headingBefore) * antennaPivot);
            bearing = Math.Atan2(easting, northing);
            length = Math.Sqrt((easting * easting) + (northing * northing));
        }

        public void DoSimTick(double _st)
        {
            steerAngle = _st;

            double diff = Math.Abs(steerAngle - steerangleAve);

            if (diff > 11)
            {
                if (steerangleAve >= steerAngle)
                {
                    steerangleAve -= 6;
                }
                else steerangleAve += 6;
            }
            else if (diff > 5)
            {
                if (steerangleAve >= steerAngle)
                {
                    steerangleAve -= 2;
                }
                else steerangleAve += 2;
            }
            else if (diff > 1)
            {
                if (steerangleAve >= steerAngle)
                {
                    steerangleAve -= 0.5;
                }
                else steerangleAve += 0.5;
            }
            else
            {
                steerangleAve = steerAngle;
            }

            mf.mc.actualSteerAngleDegrees = steerangleAve;

            //like the vehicle that is set. It was always one of about 2 metres, so it turned more than guidance expected
            double headingBefore = headingTrue;
            headingTrue += HeadingChange(stepDistance, steerangleAve, mf.vehicle.VehicleConfig.Wheelbase);
            if (headingTrue > glm.twoPI) headingTrue -= glm.twoPI;
            if (headingTrue < 0) headingTrue += glm.twoPI;

            mf.pn.vtgSpeed = Math.Abs(Math.Round(4 * stepDistance * 10, 2));
            mf.pn.AverageTheSpeed();

            //Calculate the next Lat Long of the antenna, the rear axle is what rolls along the heading
            AntennaStep(headingBefore, headingTrue, stepDistance, mf.vehicle.VehicleConfig.AntennaPivot, out double bearing, out double length);
            CurrentLatLon = CurrentLatLon.CalculateNewPostionFromBearingDistance(bearing, length);

            GeoCoord fixCoord = mf.AppModel.LocalPlane.ConvertWgs84ToGeoCoord(CurrentLatLon);
            mf.pn.fix.northing = fixCoord.Northing;
            mf.pn.fix.easting = fixCoord.Easting;
            mf.pn.headingTrue = mf.pn.headingTrueDual = glm.toDegrees(headingTrue);
            mf.ahrs.imuHeading = mf.pn.headingTrue;
            if (mf.ahrs.imuHeading >= 360) mf.ahrs.imuHeading -= 360;

            mf.AppModel.CurrentLatLon = CurrentLatLon;

            mf.pn.hdop = 0.7;

            mf.pn.altitude = SimulateAltitude(mf.AppModel.CurrentLatLon);

            mf.pn.satellitesTracked = 12;

            mf.sentenceCounter = 0;

            mf.UpdateFixPosition();

            if (isAccelForward)
            {
                isAccelBack = false;
                stepDistance += 0.02;
                if (stepDistance > 0.12) isAccelForward = false;
            }
            if (isAccelBack)
            {
                isAccelForward = false;
                stepDistance -= 0.01;
                if (stepDistance < -0.06) isAccelBack = false;
            }
        }

        private double SimulateAltitude(Wgs84 latLon)
        {
            double temp = Math.Abs(latLon.Latitude * 100);
            temp -= ((int)(temp));
            temp *= 100;
            double altitude = temp + 200;

            temp = Math.Abs(latLon.Longitude * 100);
            temp -= ((int)(temp));
            temp *= 100;
            altitude += temp;
            return altitude;
        }

    }
}