using Proj4Net.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenPanoramaLib
{
    public class LidarCache
    {

        //// We cache the LIDAR data to save time...
        double[][] LIDARangleMemCache = null;
        double[][] LIDARelevationMemCache = null;
        double[][] LIDARdistanceMemCache = null;
        LatLon_OsGridRef[][] LIDARllCache = null;
        ProjCoordinate[][] NewLIDARllCache = null;
        int[] LIDARMemCacheValues = null;
        int LIDARcacheOffset = 0;
        bool LIDARcacheDirection = false;
        static double totalLIDARCalls = 0;
        static double totalLIDARHits = 0;
        static double LIDARcacheHitRatio = 0;



        public void SetCacheHint(PaintImage pi, double lat, double lon, bool horz, countryEnum eCountry)
        {
            LIDARcacheDirection = horz;

            // Initialise the memory LIDAR cache.
            if (LIDARdistanceMemCache == null)
            {
                LIDARMemCacheValues = new int[2];
                LIDARangleMemCache = new double[2][];
                LIDARelevationMemCache = new double[2][];
                LIDARdistanceMemCache = new double[2][];
                LIDARllCache = new LatLon_OsGridRef[2][];
                NewLIDARllCache = new ProjCoordinate[2][];

                for (int i = 0; i < LIDARMemCacheValues.Length; i++)
                {
                    LIDARcacheOffset = (int)(pi.rjParams.lidarrange + 2);
                    LIDARMemCacheValues[i] = -9999;
                    int siz = LIDARcacheOffset * 2;
                    LIDARangleMemCache[i] = new double[siz];
                    LIDARelevationMemCache[i] = new double[siz];
                    LIDARdistanceMemCache[i] = new double[siz];
                    LIDARllCache[i] = new LatLon_OsGridRef[siz];
                    NewLIDARllCache[i] = new ProjCoordinate[siz];
                }
            }


            Coordinate centrell = new Coordinate(lon, lat);
            ProjCoordinate ne = new ProjCoordinate();
            pi.rjParams.FromLLtrans.Transform(centrell, ne);

            if (LIDARcacheDirection)
            {
                LIDARcacheOffset = (int)ne.Y - LIDARcacheOffset;
            }
            else
            {
                LIDARcacheOffset = (int)ne.Y - LIDARcacheOffset;
            }

            // Reset the cache line...
            for (int oddeven = 0; oddeven < 2; oddeven++)
            {
                LIDARMemCacheValues[oddeven] = -9999;
                for (int c = 0; c < LIDARangleMemCache[oddeven].Length; c++)
                {
                    LIDARllCache[oddeven][c] = null;
                    NewLIDARllCache[oddeven][c] = null;
                }
            }
        }



        public bool NewGetCachedLIDARValues(PaintImage pi, double lat, double lon, double hght, int xll, int yll, double z, ref double angle, ref double elevation, ref double distance, ref ProjCoordinate ll, int LIDAR_CellSize)
        {
            totalLIDARCalls++;
            int oddeven;
            int cacheIndex;
            int cacheLineValue;

            if (LIDARcacheDirection)
            {
                cacheLineValue = yll;
                oddeven = (yll / LIDAR_CellSize) % 2;
                cacheIndex = (xll - LIDARcacheOffset) / LIDAR_CellSize;
            }
            else
            {
                cacheLineValue = xll;
                oddeven = (xll / LIDAR_CellSize) % 2;
                cacheIndex = (yll - LIDARcacheOffset) / LIDAR_CellSize;
            }

            if (oddeven < 0)
            {
                oddeven = -oddeven;
            }

            try
            {
                // Have we a cache hit or not?
                if (LIDARMemCacheValues[oddeven] == cacheLineValue && cacheIndex >= 0 && cacheIndex < NewLIDARllCache[oddeven].Length)
                {
                    // Do we have a cache hit or not?
                    if (NewLIDARllCache[oddeven][cacheIndex] != null)
                    {
                        angle = LIDARangleMemCache[oddeven][cacheIndex];
                        elevation = LIDARelevationMemCache[oddeven][cacheIndex];
                        distance = LIDARdistanceMemCache[oddeven][cacheIndex];
                        ll = NewLIDARllCache[oddeven][cacheIndex];
                        totalLIDARHits++;
                        LIDARcacheHitRatio = totalLIDARHits / totalLIDARCalls * 100;
                        return true;
                    }
                }
                else
                {
                    // Reset the cache line...
                    LIDARMemCacheValues[oddeven] = cacheLineValue;
                    for (int c = 0; c < LIDARangleMemCache[oddeven].Length; c++)
                    {
                        NewLIDARllCache[oddeven][c] = null;
                    }
                }
            }
            catch (Exception ex)
            {
                string sgsgsg = "";
            }

            Coordinate src = new Coordinate(xll + 0.5, yll + 0.5);
            ll = new ProjCoordinate();
            pi.rjParams.ToLLTrans.Transform(src, ll);

            // Get the distance and bearing
            double Ddistance = LatLonConversions.distHaversine(lat, lon, ll.Y, ll.X);
            double Dangle = LatLonConversions.bearing(lat, lon, ll.Y, ll.X) * 180 / Math.PI; // * rjParams.pixels;

            double dip = PaintImage.CalculateDip(Ddistance);
            double Delevation = Math.Atan((z - hght - dip) / Ddistance) * 180 / Math.PI; // * rjParams.pixels + rjParams.pixels * rjParams.negativeRange;

            angle = Dangle;
            elevation = Delevation;
            distance = Ddistance;

            // Have in the cache for later
            if (cacheIndex >= 0 && cacheIndex < LIDARllCache[oddeven].Length)
            {
                LIDARangleMemCache[oddeven][cacheIndex] = angle;
                LIDARelevationMemCache[oddeven][cacheIndex] = elevation;
                LIDARdistanceMemCache[oddeven][cacheIndex] = distance;
                NewLIDARllCache[oddeven][cacheIndex] = ll;
            }

            LIDARcacheHitRatio = totalLIDARHits / totalLIDARCalls * 100;
            return true;
        }


        public bool NewOldGetCachedLIDARValues(PaintImage pi, double lat, double lon, double hght, int xll, int yll, double z, ref double angle, ref double elevation, ref double distance, ref ProjCoordinate ll, int LIDAR_CellSize)
        {
            totalLIDARCalls++;
            int oddeven;
            int cacheIndex;
            int cacheLineValue;

            if (LIDARcacheDirection)
            {
                cacheLineValue = yll;
                oddeven = (yll / LIDAR_CellSize) % 2;
                cacheIndex = (xll - LIDARcacheOffset) / LIDAR_CellSize;
            }
            else
            {
                cacheLineValue = xll;
                oddeven = (xll / LIDAR_CellSize) % 2;
                cacheIndex = (yll - LIDARcacheOffset) / LIDAR_CellSize;
            }

            if (oddeven < 0)
            {
                oddeven = -oddeven;
            }

            try
            {
                // Have we a cache hit or not?
                if (LIDARMemCacheValues[oddeven] == cacheLineValue && cacheIndex >= 0 && cacheIndex < NewLIDARllCache[oddeven].Length)
                {
                    // Do we have a cache hit or not?
                    if (NewLIDARllCache[oddeven][cacheIndex] != null)
                    {
                        angle = LIDARangleMemCache[oddeven][cacheIndex];
                        elevation = LIDARelevationMemCache[oddeven][cacheIndex];
                        distance = LIDARdistanceMemCache[oddeven][cacheIndex];
                        ll = NewLIDARllCache[oddeven][cacheIndex];
                        totalLIDARHits++;
                        LIDARcacheHitRatio = totalLIDARHits / totalLIDARCalls * 100;
                        return true;
                    }
                }
                else
                {
                    // Reset the cache line...
                    LIDARMemCacheValues[oddeven] = cacheLineValue;
                    for (int c = 0; c < LIDARangleMemCache[oddeven].Length; c++)
                    {
                        NewLIDARllCache[oddeven][c] = null;
                    }
                }
            }
            catch (Exception ex)
            {
                string sgsgsg = "";
            }

            Coordinate src = new Coordinate(xll + 0.5, yll + 0.5);
            ll = new ProjCoordinate();
            pi.rjParams.ToLLTrans.Transform(src, ll);

            // Get the distance and bearing
            double Ddistance = LatLonConversions.distHaversine(lat, lon, ll.Y, ll.X);
            double Dangle = LatLonConversions.bearing(lat, lon, ll.Y, ll.X) * 180 / Math.PI; // * rjParams.pixels;

            double dip = PaintImage.CalculateDip(Ddistance);
            double Delevation = Math.Atan((z - hght - dip) / Ddistance) * 180 / Math.PI; // * rjParams.pixels + rjParams.pixels * rjParams.negativeRange;

            angle = Dangle;
            elevation = Delevation;
            distance = Ddistance;

            // Have in the cache for later
            if (cacheIndex >= 0 && cacheIndex < LIDARllCache[oddeven].Length)
            {
                LIDARangleMemCache[oddeven][cacheIndex] = angle;
                LIDARelevationMemCache[oddeven][cacheIndex] = elevation;
                LIDARdistanceMemCache[oddeven][cacheIndex] = distance;
                NewLIDARllCache[oddeven][cacheIndex] = ll;
            }

            LIDARcacheHitRatio = totalLIDARHits / totalLIDARCalls * 100;
            return true;
        }
    }
}
