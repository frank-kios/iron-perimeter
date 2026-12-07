using IronPerimeter.Core;
using NUnit.Framework;

namespace IronPerimeter.Tests
{
    public class GridCoordTests
    {
        [Test]
        public void EqualityAndHashAreValueBased()
        {
            var a = new GridCoord(3, 4);
            var b = new GridCoord(3, 4);
            Assert.AreEqual(a, b);
            Assert.IsTrue(a == b);
            Assert.AreEqual(a.GetHashCode(), b.GetHashCode());
            Assert.IsTrue(a != new GridCoord(4, 3));
        }

        [Test]
        public void AdditionAddsComponents()
        {
            Assert.AreEqual(new GridCoord(4, 6), new GridCoord(3, 4) + new GridCoord(1, 2));
        }
    }
}
