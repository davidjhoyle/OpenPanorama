using System;
using System.Collections.Generic;
using System.Diagnostics.Contracts;

//using System.Drawing;
//using System.Drawing;
//using System.Drawing;
using System.Linq;
using System.Reflection.Metadata;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

using PanaGraph;

namespace OpenPanoramaLib
{
    public class CrackOS
    {
        public int[] CrackedHeights;
        public int[][] CrackedXs;
        public int[][] CrackedYs;
        public int CrackedCountourLength = 0;
    }


    public class PaintOS
    {
        //int[] CrackedHeights;
        //int[][] CrackedXs;
        //int[][] CrackedYs;
        //int CrackedCountourLength = 0;

        public void CrackOSContours(XDocument xdoc, CrackOS cracker)
        {
            XNamespace xsiNameSpace = "http://www.w3.org/2001/XMLSchema-instance";
            XNamespace osNameSpace = "http://namespaces.ordnancesurvey.co.uk/elevation/contours/v1.0";
            XNamespace gmlNameSpace = "http://www.opengis.net/gml/3.2";
            char[] splitter = { ' ' };

            var allContourLines = xdoc.Descendants(osNameSpace + "ContourLine");
            var allSeaContourLines = xdoc.Descendants(osNameSpace + "LandWaterBoundary");

            XElement[] contours = allContourLines.ToArray();
            XElement[] seacontours = allSeaContourLines.ToArray();

            cracker.CrackedCountourLength = contours.Length;

            cracker.CrackedHeights = new int[contours.Length + seacontours.Length];
            cracker.CrackedXs = new int[contours.Length + seacontours.Length][];
            cracker.CrackedYs = new int[contours.Length + seacontours.Length][];

            ContourHint chint = new ContourHint();
            chint.valid = false;

            // Crack the entire OS block in one go...
            for (int i = 0; i < contours.Length; i++)
            {
                var posList = contours[i].Element(osNameSpace + "geometry").Value.ToString();
                cracker.CrackedHeights[i] = (int)Convert.ToDouble(contours[i].Element(osNameSpace + "propertyValue").Value.ToString());
                string[] ptStrs = posList.Split(splitter);
                cracker.CrackedXs[i] = new int[ptStrs.Length / 2];
                cracker.CrackedYs[i] = new int[ptStrs.Length / 2];

                for (int j = 0; j < cracker.CrackedXs[i].Length; j++)
                {
                    cracker.CrackedXs[i][j] = (int)Convert.ToDouble(ptStrs[j * 2]);
                    cracker.CrackedYs[i][j] = (int)Convert.ToDouble(ptStrs[j * 2 + 1]);
                }
            }

            // Add in the sea contours to the heights...
            for (int i = 0; i < seacontours.Length; i++)
            {
                var posList = seacontours[i].Element(osNameSpace + "geometry").Value.ToString();
                cracker.CrackedHeights[i + contours.Length] = 0;
                string[] ptStrs = posList.Split(splitter);
                cracker.CrackedXs[i + contours.Length] = new int[ptStrs.Length / 2];
                cracker.CrackedYs[i + contours.Length] = new int[ptStrs.Length / 2];

                for (int j = 0; j < cracker.CrackedXs[i + contours.Length].Length; j++)
                {
                    cracker.CrackedXs[i + contours.Length][j] = (int)Convert.ToDouble(ptStrs[j * 2]);
                    cracker.CrackedYs[i + contours.Length][j] = (int)Convert.ToDouble(ptStrs[j * 2 + 1]);
                }
            }
        }


        public void PaintSpotHeightsAndContours(PaintImage pi, double lat, double lon, double hght, countryEnum eCountry)
        {
            if (!pi.rjParams.drwSpots && !pi.rjParams.drwContours)
            {
                return;
            }

            Console.WriteLine("PaintSpotHeightsAndContours " + lat + ", " + lon + " drawContours " + pi.rjParams.drwContours + " drawSpots " + pi.rjParams.drwSpots);


            // First get the starting position in NE units...
            LatLon_OsGridRef ll = new LatLon_OsGridRef(lat, lon, 0);
            OsGridRef ne = ll.toGrid(pi.rjParams.eCountry);
            if (ne == null)
            {
                return;
            }

            Graphics profGraph = Graphics.FromImage(pi.myBitmap);

            int GridSiz = 10000;
            int max_rad_squares = (int)((pi.rjParams.maxDistance + GridSiz - 1) / GridSiz);


            //            for (int m = max_rad_squares; m >= 0; m--)

            //Parallel.For(-max_rad_squares, 1, Negm =>
            {
                //int m = -Negm;
                //if ( m == 0)
                //{
                //    Console.WriteLine("m == 0");
                //}
                //                for (int x = -m; x <= m; x++)
                //Parallel.For(-m, m + 1, x =>

                Parallel.For(-max_rad_squares, max_rad_squares + 1, x =>
                {
                    //for (int y = -m; y <= m; y++)
                    Parallel.For(-max_rad_squares, max_rad_squares + 1, y =>
                    {
                        //if (x == -m || x == m || y == -m || y == m)
                        {
                            LatLon_OsGridRef ll2 = new LatLon_OsGridRef(lat, lon, 0);
                            OsGridRef ne2 = ll.toGrid(pi.rjParams.eCountry);

                            ne2.east = ne.east + x * GridSiz;
                            ne2.north = ne.north + y * GridSiz;

                            //Console.WriteLine("Inner Loop x " + x + " y " + y);

                            XDocument xdoc = GetGridXDoc(ne2);
                            CrackOS cracker = new CrackOS();
                            if (xdoc != null)
                            {
                                if (pi.rjParams.drwContours)
                                {
                                    DrawContours(pi, profGraph, xdoc, cracker, lat, lon, hght, eCountry);
                                    //pi.UpdateWorkInProgress();
                                }

                                if (pi.rjParams.drwContours)
                                {
                                    DrawSpotHeights(pi, profGraph, xdoc, cracker, lat, lon, hght, eCountry);
                                    //pi.UpdateWorkInProgress();
                                }

                                if (pi.rjParams.drwSpots)
                                {
                                    DrawSpotHeightLabels(pi, profGraph, xdoc, lat, lon, hght, eCountry);
                                }
                            }
                            else
                            {
                                //Console.WriteLine("Null OS Map Grid");
                            }
                        }
                    });
                });
            }

            profGraph.me.Flush();
        }


        public void DrawContours(PaintImage pi, Graphics profGraph, XDocument xdoc, CrackOS cracker, double lat, double lon, double hght, countryEnum eCountry)
        {
            CrackOSContours(xdoc, cracker);

            //XNamespace xsiNameSpace = "http://www.w3.org/2001/XMLSchema-instance";
            XNamespace osNameSpace = "http://namespaces.ordnancesurvey.co.uk/elevation/contours/v1.0";
            //XNamespace gmlNameSpace = "http://www.opengis.net/gml/3.2";
            char[] splitter = { ' ' };

            //var allContourLines = xdoc.Descendants(osNameSpace + "ContourLine");
            var allSeaContourLines = xdoc.Descendants(osNameSpace + "LandWaterBoundary");

            //SeaHorizon sh = SeaHorizon.GetHorizonForHeight((int)hght);
            HorizonVector hv = new HorizonVector();

            double oldAzimuth = 0;
            int oldAzimuthInt = 0;
            double oldElevation = 0;
            int oldElevationInt = 0;
            double oldDistance = 0;
            double oldGradient = 0;
            double oldHeight = 0;

            LatLon_OsGridRef oldll = null;

            foreach (XElement contour in allSeaContourLines)
            {
                var posList = contour.Element(osNameSpace + "geometry").Value.ToString();
                var h = contour.Element(osNameSpace + "propertyValue").Value.ToString();
                double z = (int)Convert.ToDouble(h);

                string[] ptStrs = posList.Split(splitter);

                for (int i = 0; i < ptStrs.Length; i += 2)
                {
                    double x = Convert.ToDouble(ptStrs[i]);
                    double y = Convert.ToDouble(ptStrs[i + 1]);

                    OsGridRef osgr = new OsGridRef(x, y);
                    var ll = osgr.toLatLon(eCountry);

                    double Azimuth = LatLonConversions.bearing(lat, lon, ll.lat, ll.lon) * 180 / Math.PI;
                    double distance = LatLonConversions.distHaversine(lat, lon, ll.lat, ll.lon);

                    double dip = PaintImage.CalculateDip(distance);
                    double Elevation = Math.Atan((z - hght - dip) / distance) * 180 / Math.PI;

                    int AngleInt = (int)(Azimuth * pi.rjParams.pixels);
                    int ElevationInt = (int)(Elevation * pi.rjParams.pixels + pi.rjParams.pixels * pi.rjParams.negativeRange);

                    if (distance >= pi.rjParams.minDistance && oldDistance >= pi.rjParams.minDistance && i > 0)
                    {
                        hv.setHVContext(HorizonVector.HorizonSource.OSSeaContour, Azimuth, Elevation, ll.lat, ll.lon, distance, z, oldAzimuth, oldElevation, oldll.lat, oldll.lon, oldDistance, oldHeight);
                        //WrappedDrawLine(99999, null, true, profGraph, AngleInt, ElevationInt, distance, oldAzimuthInt, oldElevationInt, oldDistance, z, hv );
                        pi.WrappedDrawLineDouble(pi.myBitmap, 99999, null, true, profGraph, Azimuth, Elevation, distance, oldAzimuth, oldElevation, oldDistance, z, hv);
                    }

                    oldAzimuth = Azimuth;
                    oldAzimuthInt = AngleInt;
                    oldElevation = Elevation;
                    oldElevationInt = ElevationInt;
                    oldDistance = distance;
                    oldll = ll;
                    oldHeight = z;
                }
            }


            double Gradient = 0;


            ContourHint chint = new ContourHint();
            chint.valid = false;


            for (int hi = 0; hi < cracker.CrackedHeights.Length; hi++)
            {
                //string infostuff = "";

                double z = cracker.CrackedHeights[hi];

                // If this is sea then we have already drawn it so skip - don't draw it again...
                if (hi >= cracker.CrackedCountourLength)
                {
                    continue;
                }

                chint.valid = false;

                for (int i = 0; i < cracker.CrackedXs[hi].Length; i += 1)
                {
                    int nearest_X = 0;
                    int nearest_y = 0;
                    int nearest_z = 0;


                    double x = cracker.CrackedXs[hi][i];
                    double y = cracker.CrackedYs[hi][i];

                    OsGridRef osgr = new OsGridRef(x, y);
                    var ll = osgr.toLatLon(eCountry);

                    double Azimuth = LatLonConversions.bearing(lat, lon, ll.lat, ll.lon) * 180 / Math.PI;
                    double distance = LatLonConversions.distHaversine(lat, lon, ll.lat, ll.lon);

                    double dip = PaintImage.CalculateDip(distance);
                    double Elevation = Math.Atan((z - hght - dip) / distance) * 180 / Math.PI;

                    bool drawMe = true;

                    int AzimuthInt = (int)(Azimuth * pi.rjParams.pixels);
                    int ElevationInt = (int)(Elevation * pi.rjParams.pixels + pi.rjParams.pixels * pi.rjParams.negativeRange);


                    // If LIDAR Enabled then don't draw within the LIDAR range.
                    if ((pi.rjParams.drwLIDAR && distance < pi.rjParams.lidarrange - 100) && !pi.rjParams.drwAllContours)
                    {
                        drawMe = false;
                    }

                    // Minor optimisation - don't bother with contours below the horizon... and don't draw closer than rjParams.minDistance (70) metres...
                    if (ElevationInt > 0 && distance >= pi.rjParams.minDistance && drawMe)
                    {
                        double min_dist = 0;
                        bool nearest = GetNearestLowerPoint(cracker.CrackedHeights, cracker.CrackedXs, cracker.CrackedYs, cracker.CrackedHeights[hi], cracker.CrackedXs[hi][i], cracker.CrackedYs[hi][i], ref nearest_X, ref nearest_y, ref nearest_z, ref min_dist, chint);
                        if (nearest)
                        {
                            OsGridRef osgr2 = new OsGridRef(nearest_X, nearest_y);
                            var ll2 = osgr2.toLatLon(eCountry);

                            double Angle2 = LatLonConversions.bearing(lat, lon, ll2.lat, ll2.lon) * 180 / Math.PI;
                            double distance2 = LatLonConversions.distHaversine(lat, lon, ll2.lat, ll2.lon);

                            double dip2 = PaintImage.CalculateDip(distance2);
                            double Elevation2 = Math.Atan((nearest_z - hght - dip2) / distance2) * 180 / Math.PI;

                            int Angle2Int = (int)(Angle2 * pi.rjParams.pixels);
                            int Elevation2Int = (int)(Elevation2 * pi.rjParams.pixels + pi.rjParams.pixels * pi.rjParams.negativeRange);

                            Gradient = min_dist / (cracker.CrackedHeights[hi] - nearest_z);
                            if (distance >= pi.rjParams.minDistance && distance2 >= pi.rjParams.minDistance && !pi.rjParams.proximalInterpolation)
                            {
                                hv.setHVContext(HorizonVector.HorizonSource.OSContourDiagonal, Azimuth, Elevation, ll.lat, ll.lon, distance, z, Angle2, Elevation2, ll2.lat, ll2.lon, distance2, nearest_z);
                                //WrappedDrawLine(Gradient, null, false, profGraph, AzimuthInt, ElevationInt, distance, Angle2Int, Elevation2Int, distance2, z, hv);
                                pi.WrappedDrawLineDouble(pi.myBitmap, Gradient, null, false, profGraph, Azimuth, Elevation, distance, Angle2, Elevation2, distance2, z, hv);
                            }
                        }
                        else
                        {
                            //infostuff += " GetNearestLowerPoint false " + heights[hi] + " x " + xs[hi][i] +  " y " + ys[hi][i];
                        }
                    }


                    // Don't draw closer than rjParams.minDistance (70) metres...
                    if (distance >= pi.rjParams.minDistance && drawMe && i > 0)
                    {
                        if (i > 0 && (ElevationInt > 0 || oldElevationInt > 0))
                        {
                            double avGrad = 0;
                            bool ngrdSet = false;
                            if (Gradient > 0)
                            {
                                avGrad = Gradient;
                                ngrdSet = true;
                            }
                            if (oldGradient > 0)
                            {
                                avGrad += oldGradient;
                                if (ngrdSet)
                                {
                                    avGrad = avGrad / 2;
                                }
                            }

                            hv.setHVContext(HorizonVector.HorizonSource.OSLandContour, Azimuth, Elevation, ll.lat, ll.lon, distance, z, oldAzimuth, oldElevation, oldll.lat, oldll.lon, oldDistance, oldHeight);
                            //WrappedDrawLine(avGrad, null, false, profGraph, AzimuthInt, ElevationInt, distance, oldAzimuthInt, oldElevationInt, oldDistance, z, hv);
                            pi.WrappedDrawLineDouble(pi.myBitmap, avGrad, null, false, profGraph, Azimuth, Elevation, distance, oldAzimuth, oldElevation, oldDistance, z, hv);
                        }
                    }

                    oldAzimuth = Azimuth;
                    oldAzimuthInt = AzimuthInt;
                    oldElevation = Elevation;
                    oldElevationInt = ElevationInt;
                    oldDistance = distance;
                    oldGradient = Gradient;
                    oldHeight = z;
                    oldll = ll;
                }
            }
        }


        public XDocument GetGridXDoc(OsGridRef ne)
        {
            //string GridRef = OGBRect.NE2NGR(ne.east, ne.north);
            OsGridRef gr = new OsGridRef(ne.east, ne.north);
            string GridRef = gr.toString();

            ZipMapDataHandler zippy = new ZipMapDataHandler();

            return zippy.GetOSVectorData(GridRef, false);
        }




        static long totalCalls = 0;
        static long hintHandledCalls = 0;
        static double hintRatio = 0;


        bool GetNearestLowerPoint(int[] heights, int[][] xs, int[][] ys, int h, int search_x, int search_y, ref int nearest_X, ref int nearest_y, ref int nearest_z, ref double dist, ContourHint hint)
        {
            nearest_z = h - 10; // 10M contours - look for the nearest point 10m below the current point...

            totalCalls++;

            // Max distance we draw to a contour is 100m - for hints.
            int mindist = 100 * 100;
            bool foundMin = false;

            if (hint != null && hint.valid)
            {
                int searchRange = 30;

                if (hint.hi >= 0 && hint.hi < heights.Length)
                {
                    int tmpdist = (int)(hint.distance * hint.distance * 1.3);
                    if (tmpdist < mindist)
                    {
                        mindist = tmpdist;
                    }
                    hint.indx -= searchRange;
                    if (hint.indx < 0) hint.indx = 0;

                    for (int p = hint.indx; p < hint.indx + 2 * searchRange && p < xs[hint.hi].Length; p++)
                    {
                        int dx = xs[hint.hi][p] - search_x;
                        int dy = ys[hint.hi][p] - search_y;

                        int distsq = dx * dx + dy * dy;
                        if (distsq < mindist)
                        {
                            mindist = distsq;
                            foundMin = true;
                            nearest_X = xs[hint.hi][p];
                            nearest_y = ys[hint.hi][p];
                            hint.indx = p;
                            hint.distance = Math.Sqrt(mindist);
                        }
                    }
                }
            }

            if (!foundMin)
            {
                // Max distance we draw to a contour is 200m
                mindist = 200 * 200;
                // Go looking for the nearest contour point on the next lower contour...
                for (int i = 0; i < heights.Length; i++)
                {
                    // Found some contours at the correct height - linear search for nearest...
                    if (nearest_z == heights[i])
                    {
                        for (int p = 0; p < xs[i].Length; p++)
                        {
                            int dx = xs[i][p] - search_x;
                            int dy = ys[i][p] - search_y;

                            int distsq = dx * dx + dy * dy;
                            if (distsq < mindist)
                            {
                                mindist = distsq;
                                foundMin = true;
                                nearest_X = xs[i][p];
                                nearest_y = ys[i][p];

                                if (hint != null)
                                {
                                    hint.valid = true;
                                    hint.hi = i;
                                    hint.indx = p;
                                    hint.distance = Math.Sqrt(mindist);
                                }
                            }
                        }
                    }
                }
            }
            else
            {
                hintHandledCalls++;
            }

            hintRatio = (double)hintHandledCalls / totalCalls;

            dist = Math.Sqrt(mindist);
            return foundMin;
        }





        public void CreateNewCSV(List<SunMoonRunJob> theJobs, countryEnum eCountry, string csvFile)
        {
            StreamWriter tw = File.CreateText(csvFile);
            tw.WriteLine("\"URL,C,54\",\"NAME,C,80\",\"TYPEID,N,9,0\",\"TYPE,C,60\",\"MAP_REF,C,9\",\"LONGITUDE,N,9,6\",\"LATITUDE,N,9,6\",\"COUNTY,C,35\",\"ACCURACY,N,9,0\",\"CONDITION,N,9,0\",\"AMBIENCE,N,9,0\",\"ACCESS,N,9,0\",\"IMAGE,C,9\",\"COLOUR,C,9\"");

            StreamWriter gpxtw = File.CreateText(csvFile.Replace(".csv", ".gpx"));
            gpxtw.WriteLine("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"no\" ?>");
            gpxtw.WriteLine("<gpx>");

            gpxtw.WriteLine("<metadata>");
            gpxtw.WriteLine("</metadata>");


            
            foreach (SunMoonRunJob job in theJobs)
            {
                if (job.name.Contains("ill-crag"))
                {
                    string ssss = "";
                }
                double lat = job.lat;
                double lon = job.lon;
                double hght = -9999;
                if (RunJobParams.accuracyAsHeight && job.accuracy > 0)
                {
                    hght = job.accuracy;
                }
                else
                {
                    hght = ZipMapDataHandler.GetHeightAtLatLon( false, false, lat, lon, eCountry, job.rjParams, true);
                }

                string symbol = "star";

                gpxtw.WriteLine("<!--Centre Waypoint " + lat + " " + lon + "-->");
                gpxtw.WriteLine("<wpt lat=\"" + lat + "\" lon=\"" + lon + "\">");
                gpxtw.WriteLine("<name>" + job.name + " lat/lon " + lat + "," + lon + "</name>");
                gpxtw.WriteLine("<symbol>" + symbol + "</symbol>");
                gpxtw.WriteLine("</wpt>");


                LatLon_OsGridRef ll = new LatLon_OsGridRef(lat, lon, 0);
                OsGridRef ne = ll.toGrid(eCountry);
                string GridRef = ne.toString().Replace(" ", "");
                XDocument xdoc = GetGridXDoc(ne);

                if (xdoc != null)
                {
                    double max_height_delta = 5;
                    double max_distance_delta = 150;
                    double nearest_latitude = -9999;
                    double nearest_longitude = -9999;
                    double nearest_height = -9999;

                    bool found = FindNearSpotHeight(xdoc, lat, lon, hght, eCountry, max_height_delta, max_distance_delta, ref nearest_latitude, ref nearest_longitude, ref nearest_height);
                    if (found)
                    {
                        job.lat = nearest_latitude;
                        job.lon = nearest_longitude;
                        job.accuracy = (int)nearest_height;

                        LatLon_OsGridRef newll = new LatLon_OsGridRef(nearest_latitude, nearest_longitude, 0);
                        OsGridRef newne = newll.toGrid(eCountry);
                        string newGridRef = newne.toString().Replace(" ", "");
                        job.mapref = newGridRef;

                        symbol = "cross";

                        gpxtw.WriteLine("<!--Centre Waypoint " + nearest_latitude + " " + nearest_longitude + "-->");
                        gpxtw.WriteLine("<wpt lat=\"" + nearest_latitude + "\" lon=\"" + nearest_longitude + "\">");
                        gpxtw.WriteLine("<name>" + job.name + " lat/lon " + nearest_latitude + "," + nearest_longitude + "</name>");
                        gpxtw.WriteLine("<symbol>" + symbol + "</symbol>");
                        gpxtw.WriteLine("</wpt>");
                    }

                }
                tw.WriteLine("\"" + job.url + "\",\"" + job.name + "\"," + job.typeid + ",\"" + job.typestr + "\",\"" + job.mapref + "\"," +
                    job.lon.ToString("0.000000") + "," +
                    job.lat.ToString("0.000000") + ",\"" +
                    job.county + "\"," +
                    job.accuracy + "," +
                    job.condition + "," +
                    job.ambience + "," +
                    job.access + ",\"" +
                    job.image + "\",\"" +
                    job.colour + "\"");
            }


            gpxtw.WriteLine("</gpx>");

            tw.Close();
            gpxtw.Close();
        }


        public bool FindNearSpotHeight( XDocument xdoc, double lat, double lon, double hght, countryEnum eCountry, double max_height_delta, double max_distance_delta, ref double nearest_latitude, ref double nearest_longitude, ref double nearest_height)
        {
            XNamespace xsiNameSpace = "http://www.w3.org/2001/XMLSchema-instance";
            XNamespace osNameSpace = "http://namespaces.ordnancesurvey.co.uk/elevation/contours/v1.0";
            XNamespace gmlNameSpace = "http://www.opengis.net/gml/3.2";
            char[] splitter = { ' ' };

            var allSpotHeights = xdoc.Descendants(osNameSpace + "SpotHeight");

            // OGBLatLng ll;
            LatLon_OsGridRef ll;


            nearest_latitude = -999;
            nearest_longitude = -999;
            nearest_height = -9999;
            bool found_near = false;
            //double prev_height = -9999;

            foreach (XElement spot in allSpotHeights)
            {
                var loc = spot.Element(osNameSpace + "geometry").Value.ToString();
                string h = spot.Element(osNameSpace + "propertyValue").Value.ToString();

                string[] ptStrs = loc.Split(splitter);
                double x = Convert.ToDouble(ptStrs[0]);
                double y = Convert.ToDouble(ptStrs[1]);
                double z = Convert.ToDouble(h);

                OsGridRef osgr = new OsGridRef(x, y);
                ll = osgr.toLatLon(eCountry);

                //double Angle = LatLonConversions.bearing(lat, lon, ll.lat, ll.lon) * 180 / Math.PI;
                double distance_delta = LatLonConversions.distHaversine(lat, lon, ll.lat, ll.lon);
                double height_delta = Math.Abs(z - hght);



                // Have we found a nearby spot height?
                if (distance_delta < max_distance_delta && height_delta < max_height_delta && z >= nearest_height)
                {
                    nearest_latitude = ll.latitude;
                    nearest_longitude = ll.longitude;
                    nearest_height = z;

                    // max_distance_delta = distance_delta;
                    //prev_height = z;

                    found_near = true;
                }
                else
                {
                    if (distance_delta < max_distance_delta * 2 && height_delta < max_height_delta * 2)
                    {
                        string sshsh = "";
                    }
                }
            }

            return found_near;
        }





        public void DrawSpotHeights(PaintImage pi, Graphics profGraph, XDocument xdoc, CrackOS cracker, double lat, double lon, double hght, countryEnum eCountry)
        {
            XNamespace xsiNameSpace = "http://www.w3.org/2001/XMLSchema-instance";
            XNamespace osNameSpace = "http://namespaces.ordnancesurvey.co.uk/elevation/contours/v1.0";
            XNamespace gmlNameSpace = "http://www.opengis.net/gml/3.2";
            char[] splitter = { ' ' };

            var allSpotHeights = xdoc.Descendants(osNameSpace + "SpotHeight");

            // OGBLatLng ll;
            LatLon_OsGridRef ll;

            Pen pn = new Pen(PaintImage.colourSpotHeight, 1);
            Pen markerpn = new Pen(PaintImage.colourSpotHeight, 1);
            SolidBrush txtbrsh = new SolidBrush(PaintImage.colourSpotHeight);


            PointF[] poly = new PointF[3];
            for (int i = 0; i < poly.Length; i++)
            {
                poly[i] = new PointF();
            }

            ContourHint chint = new ContourHint();
            chint.valid = false;

            HorizonVector hv = new HorizonVector();

            foreach (XElement spot in allSpotHeights)
            {
                var loc = spot.Element(osNameSpace + "geometry").Value.ToString();
                string h = spot.Element(osNameSpace + "propertyValue").Value.ToString();

                string[] ptStrs = loc.Split(splitter);
                double x = Convert.ToDouble(ptStrs[0]);
                double y = Convert.ToDouble(ptStrs[1]);
                double z = Convert.ToDouble(h);

                OsGridRef osgr = new OsGridRef(x, y);
                ll = osgr.toLatLon(eCountry);

                double Angle = LatLonConversions.bearing(lat, lon, ll.lat, ll.lon) * 180 / Math.PI;
                double distance = LatLonConversions.distHaversine(lat, lon, ll.lat, ll.lon);

                double dip = PaintImage.CalculateDip(distance);
                double Elevation = Math.Atan((z - hght - dip) / distance) * 180 / Math.PI;
                int AnglePixels = (int)(Angle * pi.rjParams.pixels);

                int ElevationInt = (int)(Elevation * pi.rjParams.pixels + pi.rjParams.pixels * pi.rjParams.negativeRange);

                // Can we see the spot or not?
                if (Elevation > 0 &&
                    AnglePixels > 0 && AnglePixels < pi.ZBuffer.Count() &&
                    Elevation < pi.ZBuffer[0].Count() &&
                    pi.ZBuffer[(int)Angle][(int)Elevation] > distance)
                {
                    int nearest_X = 0;
                    int nearest_y = 0;
                    int nearest_z = 0;

                    chint.valid = false;


                    // If LIDAR Enabled then don't draw within the LIDAR range.
                    if ((pi.rjParams.drwLIDAR && distance < pi.rjParams.lidarrange - 100) && !pi.rjParams.drwAllContours)
                    {
                    }
                    else
                    {
                        // Minor optimisation - don't bother with contours below the horizon... and don't draw closer than rjParams.minDistance (70) metres...
                        if (ElevationInt > 0 && distance >= pi.rjParams.minDistance)
                        {
                            double min_dist = 0;
                            int zint = (((int)z) / 10) * 10 + 10;
                            bool nearest = GetNearestLowerPoint(cracker.CrackedHeights, cracker.CrackedXs, cracker.CrackedYs, zint, (int)x, (int)y, ref nearest_X, ref nearest_y, ref nearest_z, ref min_dist, chint);
                            if (nearest)
                            {
                                OsGridRef osgr2 = new OsGridRef(nearest_X, nearest_y);
                                var ll2 = osgr2.toLatLon(eCountry);

                                double Angle2 = LatLonConversions.bearing(lat, lon, ll2.lat, ll2.lon) * 180 / Math.PI;
                                double distance2 = LatLonConversions.distHaversine(lat, lon, ll2.lat, ll2.lon);

                                double dip2 = PaintImage.CalculateDip(distance2);
                                double Elevation2 = Math.Atan((nearest_z - hght - dip2) / distance2) * 180 / Math.PI;

                                double Gradient = min_dist / (z - nearest_z);
                                if (distance >= pi.rjParams.minDistance && distance2 >= pi.rjParams.minDistance && !pi.rjParams.proximalInterpolation)
                                {
                                    hv.setHVContext(HorizonVector.HorizonSource.OSTrig, Angle, Elevation, ll.lat, ll.lon, distance, z, Angle2, Elevation2, ll2.lat, ll2.lon, distance2, nearest_z);
                                    pi.WrappedDrawLineDouble(pi.myBitmap, Gradient, null, false, profGraph, Angle, Elevation, distance, Angle2, Elevation2, distance2, z, hv);
                                }
                            }
                            else
                            {
                                //infostuff += " GetNearestLowerPoint false " + heights[hi] + " x " + xs[hi][i] +  " y " + ys[hi][i];
                            }
                        }
                    }
                }
            }
        }



        static public void DrawSpotHeightLabel(string name, PaintImage pi, Pen pn, SolidBrush txtbrsh, Graphics profGraph, double lat, double lon, double hght, double lat2, double lon2, double hght2)
        {
            double Angle = LatLonConversions.bearing(lat, lon, lat2, lon2) * 180 / Math.PI;
            double distance = LatLonConversions.distHaversine(lat, lon, lat2, lon2);

            double dip = PaintImage.CalculateDip(distance);
            double Elevation = Math.Atan((hght2 - hght - dip) / distance) * 180 / Math.PI;
            int AnglePixels = (int)(Angle * pi.rjParams.pixels);

            int ElevationInt = (int)(Elevation * pi.rjParams.pixels + pi.rjParams.pixels * pi.rjParams.negativeRange);


            // Can we see the spot or not?
            if (ElevationInt > 0 &&
                AnglePixels > 0 && AnglePixels < pi.ZBuffer.Count() &&
                ElevationInt < pi.ZBuffer[0].Count())
            {
                int SpotSiz = 5;

                profGraph.DrawLine(pn, (float)(AnglePixels - SpotSiz), (float)(pi.lowest_elevation_height - ElevationInt), (float)(AnglePixels + SpotSiz), (float)(pi.lowest_elevation_height - ElevationInt));
                profGraph.DrawLine(pn, (float)AnglePixels, (float)((pi.lowest_elevation_height - ElevationInt) - SpotSiz), (float)AnglePixels, (float)((pi.lowest_elevation_height - ElevationInt) + SpotSiz));

                // Add txt for spot heights above 1 degrees.
                //if (pi.rjParams.drawLocations)
                //{
                string val = "";
                string nameval = "";
                if (name != null && name.Length > 0)
                { 
                    nameval += name + " " + (int)hght2;
                }
                nameval = nameval.Substring(0, Math.Min(20, nameval.Length));

                val += lat2.ToString("0.00000") + ", " + lon2.ToString("0.00000");

                StringFormat sf = new StringFormat();
                sf.LineAlignment = StringAlignment.Near;
                sf.Alignment = StringAlignment.Center;

                int txtwidth = (int)(pi.rjParams.pixels * 3.5); // This should fit in about 3.5 degree of width...


                int txtheight = (int) (48.0 * pi.rjParams.pixels / 120);
                int yy = (int)(pi.lowest_elevation_height - ElevationInt - txtheight*2 - 2 * SpotSiz);
                int xx = (int)(AnglePixels - txtwidth / 2);
                int start_yy = yy;

                // Make sure the label is visible.
                if (xx < 0) xx = 0;
                if (xx + txtwidth >= pi.ImageRawWidth) xx = pi.ImageRawWidth - txtwidth;

                for (int lx = 0; lx < txtwidth; lx++)
                {
                    if (pi.labelStack[xx + lx] - 2 * txtheight <= yy)
                    {
                        yy = pi.labelStack[xx + lx] - 2 * txtheight - 1;
                    }
                }

                if (yy > pi.rjParams.pixels * 2)
                {
                    for (int lx = 0; lx < txtwidth; lx++)
                    {
                        pi.labelStack[xx + lx] = yy;
                    }

                    profGraph.DrawLine(pn, (float)(AnglePixels), (float)(pi.lowest_elevation_height - ElevationInt), (float)(AnglePixels), (float)(yy + 2 * txtheight));

                    Rectangle rct = new Rectangle(xx, yy + txtheight, txtwidth, txtheight + 1);
                    profGraph.DrawString(val, new Font(FontFamily.GenericSansSerif, txtheight, FontStyle.Regular), txtbrsh, rct, sf);

                    rct = new Rectangle(xx, yy , txtwidth, txtheight + 1);
                    profGraph.DrawString(nameval, new Font(FontFamily.GenericSansSerif, txtheight, FontStyle.Regular), txtbrsh, rct, sf);
                }
                //}
            }
        }


        public void DrawSpotHeightLabels(PaintImage pi, Graphics profGraph, XDocument xdoc, double lat, double lon, double hght, countryEnum eCountry)
        {
            XNamespace xsiNameSpace = "http://www.w3.org/2001/XMLSchema-instance";
            XNamespace osNameSpace = "http://namespaces.ordnancesurvey.co.uk/elevation/contours/v1.0";
            XNamespace gmlNameSpace = "http://www.opengis.net/gml/3.2";
            char[] splitter = { ' ' };

            var allSpotHeights = xdoc.Descendants(osNameSpace + "SpotHeight");

            // OGBLatLng ll;
            LatLon_OsGridRef ll;

            Pen pn = new Pen(PaintImage.colourSpotHeight, 1);
            Pen markerpn = new Pen(PaintImage.colourSpotHeight, 1);
            SolidBrush txtbrsh = new SolidBrush(PaintImage.colourSpotHeight);


            PointF[] poly = new PointF[3];
            for (int i = 0; i < poly.Length; i++)
            {
                poly[i] = new PointF();
            }


            HorizonVector hv = new HorizonVector();

            foreach(XElement spot in allSpotHeights )
            {
                var loc = spot.Element(osNameSpace + "geometry").Value.ToString();
                string h = spot.Element(osNameSpace + "propertyValue").Value.ToString();

                string[] ptStrs = loc.Split(splitter);
                double x = Convert.ToDouble(ptStrs[0]);
                double y = Convert.ToDouble(ptStrs[1]);
                double z = Convert.ToDouble(h);

                OsGridRef osgr = new OsGridRef(x, y);
                ll = osgr.toLatLon(eCountry);


                DrawSpotHeightLabel("", pi, pn, txtbrsh, profGraph, lat, lon, hght, ll.lat, ll.lon, z);
            }
        }
    }
}
