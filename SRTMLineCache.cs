using OpenPanoramaLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenPanoramaLib
{
    public class SRTMLineCache
    {
        //// We cache the SRTM data to save time...
        double[][] SRTMangleMemCache = null;
        double[][] SRTMelevationMemCache = null;
        double[][] SRTMdistanceMemCache = null;
        int[] SRTMMemCacheValues = null;
        int SRTMcacheOffset = 0;
        bool SRTMcacheDirection = false;

        static double totalSRTMCalls = 0;
        static double totalSRTMHits = 0;
        static double SRTMcacheHitRatio = 0;

        public const int SRTMCacheMiss = -9999;


        public void SetSRTMCacheHint(bool horz)
        {
            SRTMcacheDirection = horz;

            // Initialise the memory SRTM cache.
            if (SRTMdistanceMemCache == null)
            {
                SRTMMemCacheValues = new int[2];
                SRTMangleMemCache = new double[2][];
                SRTMelevationMemCache = new double[2][];
                SRTMdistanceMemCache = new double[2][];

                for (int i = 0; i < SRTMMemCacheValues.Length; i++)
                {
                    SRTMcacheOffset = 0;
                    SRTMMemCacheValues[i] = SRTMCacheMiss;
                    int siz = ZipMapDataHandler.gridCount;
                    SRTMangleMemCache[i] = new double[siz];
                    SRTMelevationMemCache[i] = new double[siz];
                    SRTMdistanceMemCache[i] = new double[siz];
                }
            }

            SRTMcacheOffset = 0;

            // Reset the cache line...
            for (int oddeven = 0; oddeven < 2; oddeven++)
            {
                SRTMMemCacheValues[oddeven] = SRTMCacheMiss;
                for (int c = 0; c < SRTMangleMemCache[oddeven].Length; c++)
                {
                    SRTMangleMemCache[oddeven][c] = SRTMCacheMiss;
                }
            }
        }



        public bool GetCachedSRTMValues(PaintImage pi, bool proximalInterpolation, double lat, double lon, double hght, int latInt, int lonInt, int latloop, int lonloop, double z, ref double angle, ref double elevation, ref double distance, ref double latout, ref double lonout)
        {
            totalSRTMCalls++;
            int oddeven;
            int cacheIndex;
            int cacheLineValue;

            latout = (double)latInt + (double)(latloop) / ZipMapDataHandler.gridCount;
            lonout = (double)lonInt + (double)(lonloop) / ZipMapDataHandler.gridCount;

            if (proximalInterpolation)
            {
                latout -= PaintImage.halfSecond;
                lonout -= PaintImage.halfSecond;
            }

            if (SRTMcacheDirection)
            {
                cacheLineValue = latloop;
                oddeven = latloop % 2;
                cacheIndex = lonloop - SRTMcacheOffset;
            }
            else
            {
                cacheLineValue = lonloop;
                oddeven = lonloop % 2;
                cacheIndex = latloop - SRTMcacheOffset;
            }


            // Have we a cache hit or not?
            if (SRTMMemCacheValues[oddeven] == cacheLineValue && cacheIndex >= 0 && cacheIndex < SRTMangleMemCache[oddeven].Length)
            {
                // Do we have a cache hit or not?
                if (SRTMangleMemCache[oddeven][cacheIndex] != SRTMCacheMiss)
                {
                    angle = SRTMangleMemCache[oddeven][cacheIndex];
                    distance = SRTMdistanceMemCache[oddeven][cacheIndex];

                    if (proximalInterpolation)
                    {
                        double tmpdip = PaintImage.CalculateDip(distance);
                        elevation = Math.Atan((z - hght - tmpdip) / distance) * 180 / Math.PI;
                    }
                    else
                    {
                        elevation = SRTMelevationMemCache[oddeven][cacheIndex];
                    }

                    totalSRTMHits++;
                    SRTMcacheHitRatio = totalSRTMHits / totalSRTMCalls * 100;
                    return true;
                }
            }
            else
            {
                // Reset the cache line...
                SRTMMemCacheValues[oddeven] = cacheLineValue;
                for (int c = 0; c < SRTMangleMemCache[oddeven].Length; c++)
                {
                    SRTMangleMemCache[oddeven][c] = SRTMCacheMiss;
                }
            }


            // Get the distance and bearing
            double Ddistance = LatLonConversions.distHaversine(lat, lon, latout, lonout);
            double Dangle = LatLonConversions.bearing(lat, lon, latout, lonout) * 180 / Math.PI;

            double dip = PaintImage.CalculateDip(Ddistance);
            double Delevation = Math.Atan((z - hght - dip) / Ddistance) * 180 / Math.PI;

            angle = Dangle;
            elevation = Delevation;
            distance = Ddistance;

            // Have in the cache for later
            if (cacheIndex >= 0 && cacheIndex < SRTMangleMemCache[oddeven].Length)
            {
                SRTMangleMemCache[oddeven][cacheIndex] = angle;
                SRTMelevationMemCache[oddeven][cacheIndex] = elevation;
                SRTMdistanceMemCache[oddeven][cacheIndex] = distance;
            }

            SRTMcacheHitRatio = totalSRTMHits / totalSRTMCalls * 100;
            return true;
        }
    }
}
