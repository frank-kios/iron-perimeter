using System;

namespace IronPerimeter.Core
{
    /// <summary>
    /// Fit-to-map camera distance for a fixed-pitch perspective camera looking at the map centre.
    /// World units are grid cells; the map lies on y = 0 and extends along x (width) and z (height).
    /// The camera sits behind (negative z) and above the target.
    /// </summary>
    public static class CameraFit
    {
        /// <param name="aspect">Viewport width / height of the area the map must fit in.</param>
        /// <param name="margin">Extra world cells added around the map on every side.</param>
        /// <param name="maxHeight">Tallest object height; corners are also tested at this height.</param>
        public static float ComputeDistance(
            float mapWidth,
            float mapHeight,
            float pitchDegrees,
            float verticalFovDegrees,
            float aspect,
            float margin = 0.25f,
            float maxHeight = 1f)
        {
            var low = 0.5;
            var high = 500.0;
            for (var i = 0; i < 48; i++)
            {
                var mid = (low + high) * 0.5;
                if (Fits(mid, mapWidth, mapHeight, pitchDegrees, verticalFovDegrees, aspect, margin, maxHeight))
                {
                    high = mid;
                }
                else
                {
                    low = mid;
                }
            }

            return (float)high;
        }

        /// <summary>Largest |ndc| (x or y) over the map corners for a given distance; <= 1 means everything is visible.</summary>
        public static float MaxNdc(
            float distance,
            float mapWidth,
            float mapHeight,
            float pitchDegrees,
            float verticalFovDegrees,
            float aspect,
            float margin = 0.25f,
            float maxHeight = 1f)
        {
            var pitch = pitchDegrees * Math.PI / 180.0;
            var tanV = Math.Tan(verticalFovDegrees * Math.PI / 360.0);
            var tanH = tanV * aspect;
            var sin = Math.Sin(pitch);
            var cos = Math.Cos(pitch);
            var camY = distance * sin;
            var camZ = -distance * cos;
            var worst = 0.0;
            var halfW = mapWidth * 0.5 + margin;
            var halfH = mapHeight * 0.5 + margin;
            for (var sx = -1; sx <= 1; sx += 2)
            {
                for (var sz = -1; sz <= 1; sz += 2)
                {
                    for (var h = 0; h < 2; h++)
                    {
                        var x = sx * halfW;
                        var y = h * (double)maxHeight;
                        var z = sz * halfH;
                        var relY = y - camY;
                        var relZ = z - camZ;
                        var depth = relY * -sin + relZ * cos;
                        if (depth <= 1e-6)
                        {
                            return 1000f;
                        }

                        var up = relY * cos + relZ * sin;
                        worst = Math.Max(worst, Math.Abs(x / (depth * tanH)));
                        worst = Math.Max(worst, Math.Abs(up / (depth * tanV)));
                    }
                }
            }

            return (float)worst;
        }

        private static bool Fits(double distance, float w, float h, float pitch, float fov, float aspect, float margin, float maxHeight) =>
            MaxNdc((float)distance, w, h, pitch, fov, aspect, margin, maxHeight) <= 1f;
    }
}
