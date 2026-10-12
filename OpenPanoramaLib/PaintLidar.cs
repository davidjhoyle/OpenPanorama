using PanaGraph;
using Proj4Net.Core;
using System;
using System.Collections.Generic;
//using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.Net.WebRequestMethods;


namespace OpenPanoramaLib
{
    public class PaintLidar
    {
        public void NewPaintLIDAR(PaintImage pi, double lat, double lon, double hght, countryEnum eCountry)
        {
            if (!pi.rjParams.drwLIDAR)
            {
                return;
            }

            int LIDAR_CellSize = 1;
            if (eCountry == countryEnum.no)
            {
                LIDAR_CellSize = 10;
            }

            Console.WriteLine("PaintLIDAR " + lat + ", " + lon);

            ProjCoordinate ll = new ProjCoordinate(lon, lat);
            ProjCoordinate ne = new ProjCoordinate();
            pi.rjParams.FromLLtrans.Transform(ll, ne);

            Graphics profGraph = Graphics.FromImage(pi.myBitmap);


            int MinDist = pi.rjParams.minDistance;


            for (int quad = 0; quad < 4; quad++)
            {
                int dx = 1;
                int dy = -1;
                if ((quad & 1) != 0)
                {
                    dx = -dx;
                }
                if (quad >= 2)
                {
                    dy = -dy;
                }


                LidarCache myTmpCache = new LidarCache();

                // Drawing Vertically First...
                myTmpCache.SetCacheHint(pi, lat, lon, false, eCountry);


                // We pre cache the LIDAR here on one thread...
                for (int x = 0; x < pi.rjParams.lidarrange+1; x += 1000)
                {
                    for (int y = 0; y < pi.rjParams.lidarrange+1; y += 1000)
                    {
                        //int x = 0;
                        if (x > MinDist || y > MinDist)
                        {
                            if (!NewNewoldDrawLIDAR(pi, profGraph, ne.X, ne.Y, lat, lon, hght, (int)(ne.X + x * dx), (int)(ne.Y + y * dy), eCountry, pi.rjParams, myTmpCache))
                            {
                                pi.rjParams.lidarrange = Math.Min(pi.rjParams.lidarrange, (int)Math.Sqrt(x * x + y * y) - 1);
                                Console.WriteLine("Dropped LIDAR Range to " + pi.rjParams.lidarrange);
                            }
                        }
                    }
                }

                // Draw from 50m outwards...
                //for (int x = 0; x < pi.rjParams.lidarrange; x += LIDAR_CellSize)
                //{

                int XLoopSize = 20;

                Parallel.For(0, (int)Math.Ceiling(pi.rjParams.lidarrange / LIDAR_CellSize/ XLoopSize), xLoop =>
                {
                    LidarCache myCache = new LidarCache();
                    // Drawing Vertically First...
                    myCache.SetCacheHint(pi, lat, lon, false, eCountry);

                    for (int x = xLoop * XLoopSize * LIDAR_CellSize; x < xLoop * LIDAR_CellSize * XLoopSize + XLoopSize * LIDAR_CellSize; x += LIDAR_CellSize)
                    {
                        if (x % 1000 == 0)
                        {
                            Console.WriteLine("LIDAR Quadrant " + (quad + 1) + " Distance " + x / 1000 + "km");
                            pi.UpdateWorkInProgress();
                        }


                        // Round up.
                        //int incY = (int)Math.Ceiling(pi.rjParams.lidarrange / pi.rjParams.jobThreads / LIDAR_CellSize) * LIDAR_CellSize;

                        //Parallel.For(0, pi.rjParams.jobThreads, i =>
                        //{
                        //    for (int y = i * incY; y < (i + 1) * incY; y += LIDAR_CellSize)
                        //    {
                        //        if (x > MinDist || y > MinDist)
                        //        {
                        //            if (!NewNewoldDrawLIDAR(pi, profGraph, ne.X, ne.Y, lat, lon, hght, (int)(ne.X + x * dx), (int)(ne.Y + y * dy), eCountry, pi.rjParams))
                        //            {
                        //                pi.rjParams.lidarrange = Math.Min(pi.rjParams.lidarrange, (int)Math.Sqrt(x * x + y * y) - 1);
                        //                Console.WriteLine("Dropped LIDAR Range to " + pi.rjParams.lidarrange);
                        //            }
                        //        }
                        //    }
                        //});


                        for (int y = 0; y < pi.rjParams.lidarrange; y += LIDAR_CellSize)
                        {
                            if (x > MinDist || y > MinDist)
                            {
                                if (!NewNewoldDrawLIDAR(pi, profGraph, ne.X, ne.Y, lat, lon, hght, (int)(ne.X + x * dx), (int)(ne.Y + y * dy), eCountry, pi.rjParams, myCache))
                                {
                                    pi.rjParams.lidarrange = Math.Min(pi.rjParams.lidarrange, (int)Math.Sqrt(x * x + y * y) - 1);
                                    Console.WriteLine("Dropped LIDAR Range to " + pi.rjParams.lidarrange);
                                }
                            }
                        }
                    }
                });
            }

            profGraph.me.Flush();
        }


        public bool NewNewoldDrawLIDAR(PaintImage pi, Graphics profGraph, double orgxll, double orgyll, double lat, double lon, double hght, int xll, int yll, countryEnum eCountry, RunJobParams rjParams, LidarCache myCache)
        {
            HorizonVector hv = new HorizonVector();

            // We do some approximations to avoid a full expensive Lat Lon calculation later...
            double approxDist = Math.Sqrt((orgxll - xll) * (orgxll - xll) + (orgyll - yll) * (orgyll - yll));
            if (approxDist >= rjParams.lidarrange || approxDist < rjParams.minDistance)
            {
                return true;
            }

            //float latitude1 = 0;
            //float longitude1 = 0;
            //float latitude2 = 0;
            //float longitude2 = 0;

            double z = LidarBlockReader.GetHeight(rjParams.proximalInterpolation, xll, yll, true, eCountry, rjParams);//, ref latitude1, ref longitude1);
            int LIDAR_CellSize = (int)LidarBlockReader.GetLidarRes();
            double deltadist = LIDAR_CellSize;
            double deltadistdiag = Math.Sqrt(LIDAR_CellSize * LIDAR_CellSize * 2);
            double steepest = 99999;

            if (z == LidarBlock.NODATA_const) // || z == LidarBlock.NODATA2_const)
            {
                return false;
            }


            // Otherwise just draw the other two lines...
            int max_y_loops = 4;

            double[] zs = new double[max_y_loops];


            // Get the max gradient for the point.
            for (int i = 0; i < max_y_loops; i++)
            {
                int yIndx = yll;
                int xIndx = xll;

                double dist = 0;

                switch (i)
                {
                    case 0:
                        yIndx += LIDAR_CellSize;
                        dist = deltadist;
                        break;
                    case 1:
                        dist = deltadist;
                        xIndx += LIDAR_CellSize;
                        break;
                    case 2:
                        dist = deltadistdiag;
                        yIndx += LIDAR_CellSize;
                        xIndx += LIDAR_CellSize;
                        break;
                    case 3:
                        dist = deltadistdiag;
                        yIndx -= LIDAR_CellSize;
                        xIndx += LIDAR_CellSize;
                        break;
                }

                zs[i] = LidarBlockReader.GetHeight(rjParams.proximalInterpolation, xIndx, yIndx, true, eCountry, rjParams); //, ref latitude2, ref longitude2);
                if (zs[i] == LidarBlock.NODATA_const) //|| zs[i] == LidarBlock.NODATA2_const)
                {
                    return false;
                }

                double steepness = 99999;
                double dz = z - zs[i];
                if (dz < 0) dz = -dz;

                if (dz > 0)
                {
                    steepness = dist / dz;
                }
                if (steepness < steepest)
                {
                    steepest = steepness;
                }
            }


            double angle = -1;
            double elevation = -1;
            double distance = -1;
            ProjCoordinate ll = null;

            myCache.NewGetCachedLIDARValues(pi, lat, lon, hght, xll, yll, z, ref angle, ref elevation, ref distance, ref ll, LIDAR_CellSize);

            bool sea = z <= 0;

            // If we are far away, we only need to draw the two lines...
            if (approxDist > 5000)
            {
                max_y_loops = 2;
            }

            // If we are far away, we only need to draw the one line...
            if (approxDist > 10000)
            {
                max_y_loops = 1;
            }


            // Get the max gradient for the point.
            for (int i = 0; i < max_y_loops; i++)
            {
                int yIndx = yll;
                int xIndx = xll;

                double angle2 = -1;
                double elevation2 = -1;
                double distance2 = -1;

                switch (i)
                {
                    case 0:
                        yIndx += LIDAR_CellSize;
                        break;
                    case 1:
                        xIndx += LIDAR_CellSize;
                        break;
                    case 2:
                        yIndx += LIDAR_CellSize;
                        xIndx += LIDAR_CellSize;
                        break;
                    case 3:
                        yIndx -= LIDAR_CellSize;
                        xIndx += LIDAR_CellSize;
                        break;
                }

                ProjCoordinate ll2 = null;
                myCache.NewGetCachedLIDARValues(pi, lat, lon, hght, xIndx, yIndx, zs[i], ref angle2, ref elevation2, ref distance2, ref ll2, LIDAR_CellSize);

                hv.setHVContext(HorizonVector.HorizonSource.LIDAR, angle, elevation, ll.Y, ll.X, distance, z, angle2, elevation2, ll2.Y, ll2.X, distance2, zs[i]);
                int angleInt = (int)(angle * rjParams.pixels);
                int elevationInt = (int)(elevation * rjParams.pixels + rjParams.pixels * rjParams.negativeRange);
                int angle2Int = (int)(angle2 * rjParams.pixels);
                int elevation2Int = (int)(elevation2 * rjParams.pixels + rjParams.pixels * rjParams.negativeRange);

                //WrappedDrawLine(steepest, null, sea, profGraph, angleInt, elevationInt, distance, angle2Int, elevation2Int, distance2, z, hv);
                pi.WrappedDrawLineDouble(pi.myBitmap, steepest, null, sea, profGraph, angle, elevation, distance, angle2, elevation2, distance2, z, hv);
            }

            return true;
        }
    }
}
