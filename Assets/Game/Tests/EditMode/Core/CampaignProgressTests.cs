using IronPerimeter.Core;
using NUnit.Framework;

namespace IronPerimeter.Tests
{
    public class CampaignProgressTests
    {
        [Test]
        public void OnlyTheFirstStageStartsUnlocked()
        {
            var progress = new CampaignProgress(6);

            Assert.IsTrue(progress.IsUnlocked(0));
            for (var i = 1; i < 6; i++)
            {
                Assert.IsFalse(progress.IsUnlocked(i), "stage " + i);
            }

            Assert.AreEqual(0, progress.TotalStars);
            Assert.AreEqual(0, progress.NextStageToPlay);
        }

        [Test]
        public void ClearingAStageUnlocksTheNextOne()
        {
            var progress = new CampaignProgress(6);

            var unlocked = progress.RecordResult(0, true, 2);

            Assert.IsTrue(unlocked);
            Assert.IsTrue(progress.IsUnlocked(1));
            Assert.IsFalse(progress.IsUnlocked(2));
            Assert.AreEqual(2, progress.BestStars(0));
            Assert.AreEqual(1, progress.NextStageToPlay);
        }

        [Test]
        public void LosingChangesNothing()
        {
            var progress = new CampaignProgress(6);

            Assert.IsFalse(progress.RecordResult(0, false, 0));

            Assert.IsFalse(progress.IsCleared(0));
            Assert.IsFalse(progress.IsUnlocked(1));
        }

        [Test]
        public void BestStarsOnlyGoUp()
        {
            var progress = new CampaignProgress(6);
            progress.RecordResult(0, true, 2);

            Assert.IsFalse(progress.RecordResult(0, true, 1), "replaying does not unlock again");
            Assert.AreEqual(2, progress.BestStars(0));
            progress.RecordResult(0, true, 3);
            Assert.AreEqual(3, progress.BestStars(0));
            Assert.AreEqual(3, progress.TotalStars);
        }

        [Test]
        public void LockedStagesCannotRecordResults()
        {
            var progress = new CampaignProgress(6);

            Assert.IsFalse(progress.RecordResult(3, true, 3));

            Assert.AreEqual(0, progress.BestStars(3));
            Assert.IsFalse(progress.IsUnlocked(4));
        }

        [Test]
        public void StarsAreClampedToOneToThree()
        {
            var progress = new CampaignProgress(3);

            progress.RecordResult(0, true, 99);
            progress.RecordResult(1, true, 0);

            Assert.AreEqual(3, progress.BestStars(0));
            Assert.AreEqual(1, progress.BestStars(1));
        }

        [Test]
        public void ClearingTheLastStageUnlocksNothingAndContinueStaysOnIt()
        {
            var progress = new CampaignProgress(2);
            progress.RecordResult(0, true, 3);

            Assert.IsFalse(progress.RecordResult(1, true, 3));

            Assert.IsFalse(progress.HasNextStage(1));
            Assert.AreEqual(1, progress.NextStageToPlay);
            Assert.IsFalse(progress.IsUnlocked(2));
        }

        [Test]
        public void SerializationRoundTrips()
        {
            var progress = new CampaignProgress(6);
            progress.RecordResult(0, true, 3);
            progress.RecordResult(1, true, 1);
            progress.RecordResult(2, true, 2);

            var loaded = CampaignProgress.Deserialize(progress.Serialize(), 6);

            for (var i = 0; i < 6; i++)
            {
                Assert.AreEqual(progress.BestStars(i), loaded.BestStars(i), "stage " + i);
            }

            Assert.IsTrue(loaded.IsUnlocked(3));
            Assert.AreEqual("v1:3,1,2,0,0,0", progress.Serialize());
        }

        [Test]
        public void CorruptOrMissingSavesStartFresh()
        {
            foreach (var bad in new[] { null, string.Empty, "garbage", "v2:1,2", "v1:x,y", "v1:" })
            {
                var loaded = CampaignProgress.Deserialize(bad, 4);
                Assert.AreEqual(0, loaded.TotalStars, "input: " + bad);
                Assert.IsTrue(loaded.IsUnlocked(0));
                Assert.IsFalse(loaded.IsUnlocked(1));
            }
        }

        [Test]
        public void SavesAdaptWhenStagesAreAddedOrRemoved()
        {
            var grown = CampaignProgress.Deserialize("v1:3,2", 5);
            Assert.AreEqual(5, grown.StageCount);
            Assert.AreEqual(2, grown.BestStars(1));
            Assert.IsTrue(grown.IsUnlocked(2));

            var shrunk = CampaignProgress.Deserialize("v1:3,2,1,1,1", 2);
            Assert.AreEqual(2, shrunk.StageCount);
            Assert.AreEqual(5, shrunk.TotalStars);
        }

        [Test]
        public void StarsOnStagesBehindALockAreDropped()
        {
            var loaded = CampaignProgress.Deserialize("v1:0,3,3", 3);

            Assert.AreEqual(0, loaded.TotalStars);
            Assert.IsFalse(loaded.IsUnlocked(1));
        }
    }
}
