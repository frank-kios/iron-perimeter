using System.Collections.Generic;
using IronPerimeter.Core;
using NUnit.Framework;

namespace IronPerimeter.Tests
{
    public class GestureRecognizerTests
    {
        private readonly List<Gesture> _out = new List<Gesture>();

        [SetUp]
        public void ClearOutput() => _out.Clear();

        private GestureRecognizer Make() => new GestureRecognizer(20f, 0.5f);

        [Test]
        public void QuickPressWithoutMovementIsATap()
        {
            var g = Make();
            g.Update(0f, 1, 100f, 200f, 0f, 0f, _out);
            g.Update(0.1f, 1, 103f, 202f, 0f, 0f, _out);
            Assert.AreEqual(0, _out.Count);
            g.Update(0.15f, 0, 0f, 0f, 0f, 0f, _out);
            Assert.AreEqual(1, _out.Count);
            Assert.AreEqual(GestureType.Tap, _out[0].Type);
            Assert.AreEqual(100f, _out[0].X);
            Assert.AreEqual(200f, _out[0].Y);
        }

        [Test]
        public void LongPressWithoutMovementIsNotATap()
        {
            var g = Make();
            g.Update(0f, 1, 10f, 10f, 0f, 0f, _out);
            g.Update(0.8f, 1, 10f, 10f, 0f, 0f, _out);
            g.Update(0.9f, 0, 0f, 0f, 0f, 0f, _out);
            Assert.AreEqual(0, _out.Count);
        }

        [Test]
        public void MovementBeyondSlopStartsDragAndReportsDeltas()
        {
            var g = Make();
            g.Update(0f, 1, 0f, 0f, 0f, 0f, _out);
            g.Update(0.05f, 1, 50f, 0f, 0f, 0f, _out);
            Assert.AreEqual(GestureType.DragStart, _out[0].Type);
            Assert.AreEqual(GestureType.Drag, _out[1].Type);
            Assert.AreEqual(50f, _out[1].DX);
            _out.Clear();
            g.Update(0.1f, 1, 60f, 5f, 0f, 0f, _out);
            Assert.AreEqual(1, _out.Count);
            Assert.AreEqual(10f, _out[0].DX);
            Assert.AreEqual(5f, _out[0].DY);
            _out.Clear();
            g.Update(0.2f, 0, 0f, 0f, 0f, 0f, _out);
            Assert.AreEqual(GestureType.DragEnd, _out[0].Type);
            Assert.AreEqual(60f, _out[0].X);
        }

        [Test]
        public void TwoFingersProducePinchScaleAndNoTap()
        {
            var g = Make();
            g.Update(0f, 2, 0f, 0f, 100f, 0f, _out);
            Assert.AreEqual(0, _out.Count);
            g.Update(0.05f, 2, -50f, 0f, 150f, 0f, _out);
            Assert.AreEqual(1, _out.Count);
            Assert.AreEqual(GestureType.Pinch, _out[0].Type);
            Assert.AreEqual(2f, _out[0].Scale, 1e-4f);
            g.Update(0.1f, 1, 150f, 0f, 0f, 0f, _out);
            g.Update(0.15f, 0, 0f, 0f, 0f, 0f, _out);
            Assert.AreEqual(1, _out.Count, "lifting fingers after a pinch must not produce taps or drags");
        }

        [Test]
        public void DragThenSecondFingerEndsDragAndPinches()
        {
            var g = Make();
            g.Update(0f, 1, 0f, 0f, 0f, 0f, _out);
            g.Update(0.05f, 1, 40f, 0f, 0f, 0f, _out);
            _out.Clear();
            g.Update(0.1f, 2, 40f, 0f, 140f, 0f, _out);
            Assert.AreEqual(GestureType.DragEnd, _out[0].Type);
            Assert.IsTrue(g.IsPinching);
        }

        [Test]
        public void ConsecutiveTapsAreIndependent()
        {
            var g = Make();
            for (var i = 0; i < 3; i++)
            {
                g.Update(i, 1, i * 10f, 0f, 0f, 0f, _out);
                g.Update(i + 0.05f, 0, 0f, 0f, 0f, 0f, _out);
            }

            Assert.AreEqual(3, _out.Count);
            Assert.AreEqual(20f, _out[2].X);
        }
    }
}
