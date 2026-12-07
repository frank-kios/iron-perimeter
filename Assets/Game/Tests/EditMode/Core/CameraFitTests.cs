using IronPerimeter.Core;
using NUnit.Framework;

namespace IronPerimeter.Tests
{
    public class CameraFitTests
    {
        private const float Pitch = 60f;
        private const float Fov = 40f;

        [TestCase(0.56f)]
        [TestCase(0.75f)]
        [TestCase(1.0f)]
        [TestCase(1.33f)]
        [TestCase(1.78f)]
        [TestCase(2.17f)]
        public void WholeMapFitsAndTheFitIsTight(float aspect)
        {
            var distance = CameraFit.ComputeDistance(10f, 12f, Pitch, Fov, aspect);

            var ndc = CameraFit.MaxNdc(distance, 10f, 12f, Pitch, Fov, aspect);
            Assert.LessOrEqual(ndc, 1.001f, "everything visible");
            Assert.GreaterOrEqual(ndc, 0.97f, "but not wastefully far away");
        }

        [Test]
        public void NarrowerViewportsNeedMoreDistanceThanSquareOnes()
        {
            var portrait = CameraFit.ComputeDistance(10f, 12f, Pitch, Fov, 0.5f);
            var square = CameraFit.ComputeDistance(10f, 12f, Pitch, Fov, 1.0f);

            Assert.Greater(portrait, square);
        }

        [Test]
        public void BiggerMapsNeedMoreDistance()
        {
            var small = CameraFit.ComputeDistance(8f, 8f, Pitch, Fov, 0.75f);
            var large = CameraFit.ComputeDistance(12f, 12f, Pitch, Fov, 0.75f);

            Assert.Greater(large, small);
        }

        [Test]
        public void MarginAddsDistance()
        {
            var tight = CameraFit.ComputeDistance(10f, 12f, Pitch, Fov, 0.75f, 0f);
            var loose = CameraFit.ComputeDistance(10f, 12f, Pitch, Fov, 0.75f, 1f);

            Assert.Greater(loose, tight);
        }
    }
}
