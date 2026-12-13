using System.Collections.Generic;
using NUnit.Framework;

namespace HyperDream.Tests
{
    public class DetectionTrackerTests
    {
        static List<(float x, float y, float w, float h, float score)> Dets(params (float, float, float, float)[] boxes)
        {
            var l = new List<(float, float, float, float, float)>();
            foreach (var b in boxes) l.Add((b.Item1, b.Item2, b.Item3, b.Item4, 0.9f));
            return l;
        }

        [Test]
        public void NewBoxes_GetSequentialIds()
        {
            var t = new DetectionTracker();
            var r = t.Update(Dets((0.1f, 0.1f, 0.2f, 0.4f), (0.6f, 0.1f, 0.2f, 0.4f)));
            Assert.AreEqual(1, r[0].Id);
            Assert.AreEqual(2, r[1].Id);
        }

        [Test]
        public void MovedBox_KeepsId_NewBoxGetsNext()
        {
            var t = new DetectionTracker();
            t.Update(Dets((0.1f, 0.1f, 0.2f, 0.4f)));
            var r = t.Update(Dets((0.12f, 0.1f, 0.2f, 0.4f), (0.7f, 0.5f, 0.1f, 0.3f)));
            Assert.AreEqual(1, r[0].Id);
            Assert.AreEqual(2, r[1].Id);
        }

        [Test]
        public void BoxMissedForOneUpdate_KeepsItsId()
        {
            var t = new DetectionTracker();
            t.Update(Dets((0.1f, 0.1f, 0.2f, 0.4f)));
            t.Update(Dets());
            var r = t.Update(Dets((0.1f, 0.1f, 0.2f, 0.4f)));
            Assert.AreEqual(1, r[0].Id);
        }

        [Test]
        public void BoxGoneForLong_GetsNewId()
        {
            var t = new DetectionTracker(0.3f, 2);
            t.Update(Dets((0.1f, 0.1f, 0.2f, 0.4f)));
            t.Update(Dets());
            t.Update(Dets());
            t.Update(Dets());
            var r = t.Update(Dets((0.1f, 0.1f, 0.2f, 0.4f)));
            Assert.AreEqual(2, r[0].Id);
        }

        [Test]
        public void Overlap_IsZeroForSeparateBoxes()
        {
            Assert.AreEqual(0f, DetectionTracker.Overlap(0, 0, 0.1f, 0.1f, 0.5f, 0.5f, 0.1f, 0.1f));
            Assert.AreEqual(1f, DetectionTracker.Overlap(0, 0, 0.1f, 0.1f, 0, 0, 0.1f, 0.1f), 1e-5f);
        }

        [Test]
        public void Refinement_PrefersMatchingClassOverBetterOverlappingOtherClass()
        {
            var candidates = Dets((0f, 0f, 1f, 1f), (0.1f, 0f, 0.8f, 1f));
            var match = DetectionTracker.FindRefinement((0f, 0f, 1f, 1f), 72, (0f, 0f, 1f, 1f),
                candidates, new[] { 69, 72 }, false, out _);
            Assert.AreEqual(1, match);
        }

        [Test]
        public void Refinement_RejectsWeakOverlapEvenForMatchingClass()
        {
            var match = DetectionTracker.FindRefinement((0f, 0f, 1f, 1f), 72, (0f, 0f, 1f, 1f),
                Dets((0f, 0f, 0.2f, 1f)), new[] { 72 }, false, out _);
            Assert.AreEqual(-1, match);
        }

        [TestCase(0.25f, 0.5f, 0.25f, 0.25f)]
        [TestCase(0.375f, 0.25f, 0.125f, 0.5f)]
        public void Refinement_RejectsHalfOfTheTrackedObject(float x, float y, float w, float h)
        {
            var match = DetectionTracker.FindRefinement((0.25f, 0.25f, 0.25f, 0.5f), 72, (0f, 0f, 1f, 1f),
                Dets((x, y, w, h)), new[] { 72 }, false, out _);
            Assert.AreEqual(-1, match);
        }

        [Test]
        public void Refinement_AllowsALargerCropMatchForACoarseBox()
        {
            var match = DetectionTracker.FindRefinement((0.25f, 0.5f, 0.25f, 0.25f), 72, (0f, 0f, 1f, 1f),
                Dets((0.25f, 0.25f, 0.25f, 0.5f)), new[] { 72 }, false, out _);
            Assert.AreEqual(0, match);
        }

        [Test]
        public void Refinement_RejectsWrongClassEvenAtFullOverlap()
        {
            var match = DetectionTracker.FindRefinement((0f, 0f, 1f, 1f), 72, (0f, 0f, 1f, 1f),
                Dets((0f, 0f, 1f, 1f)), new[] { 69 }, false, out _);
            Assert.AreEqual(-1, match);
        }

        [Test]
        public void Refinement_MapsCropAndAllowsClassAgnosticCandidates()
        {
            var match = DetectionTracker.FindRefinement((0.3f, 0.3f, 0.2f, 0.2f), 1000, (0.2f, 0.2f, 0.5f, 0.5f),
                Dets((0f, 0f, 0.2f, 0.2f), (0.2f, 0.2f, 0.4f, 0.4f)), new[] { 0, 0 }, true, out var overlap);
            Assert.AreEqual(1, match);
            Assert.That(overlap, Is.EqualTo(1f).Within(0.00001f));
        }
    }
}
