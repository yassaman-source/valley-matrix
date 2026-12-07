using System.Collections.Generic;
using NUnit.Framework;
using Valley.AI;

namespace Valley.Tests
{
    public class ModelSelectorTests
    {
        private static ActiveModelSelector Make(out List<ModelTier> changes)
        {
            var sel = new ActiveModelSelector(ModelConfig.DefaultFamilyModel(), ModelConfig.LightModel());
            var seen = new List<ModelTier>();
            sel.Changed += t => seen.Add(t);
            changes = seen;
            return sel;
        }

        [Test]
        public void ConfigsPointAtTheTwoModelFiles()
        {
            Assert.AreEqual("Qwen2.5-1.5B-Instruct-Q4_K_M.gguf", ModelConfig.DefaultFamilyModel().ModelFileName);
            Assert.AreEqual("qwen2.5-0.5b-instruct-q5_k_m.gguf", ModelConfig.LightModel().ModelFileName);
            Assert.AreNotEqual(ModelConfig.DefaultFamilyModel().ModelFileName, ModelConfig.LightModel().ModelFileName);
            Assert.Greater(ModelConfig.LightModel().AssumedTokensPerSecond, ModelConfig.DefaultFamilyModel().AssumedTokensPerSecond);
        }

        [Test]
        public void StartsOnTheQualityModel()
        {
            List<ModelTier> changes;
            ActiveModelSelector sel = Make(out changes);
            Assert.AreEqual(ModelTier.Quality, sel.Active);
            Assert.AreEqual(sel.Quality.ModelFileName, sel.ActiveConfig.ModelFileName);
            Assert.IsTrue(sel.AllowsBackground);
            sel.Update(0, 10);
            Assert.AreEqual(0, changes.Count);
            Assert.IsNull(sel.Notice);
        }

        [Test]
        public void HeatSwitchesToTheLightModelAtOnceWithOneNotice()
        {
            List<ModelTier> changes;
            ActiveModelSelector sel = Make(out changes);
            sel.Update(1, 0.016);                                 // "fair" already counts as hot
            Assert.AreEqual(ModelTier.Light, sel.Active);
            Assert.AreEqual(sel.Light.ModelFileName, sel.ActiveConfig.ModelFileName);
            Assert.IsFalse(sel.AllowsBackground);
            CollectionAssert.AreEqual(new[] { ModelTier.Light }, changes);
            Assert.AreEqual(ActiveModelSelector.LightNotice, sel.Notice);
            Assert.AreEqual(ActiveModelSelector.NoticeSeconds, sel.NoticeSecondsLeft, 1e-9);

            sel.Update(2, 1);                                     // still hot: no second switch, no second event
            Assert.AreEqual(1, changes.Count);
            sel.Update(2, 5);
            Assert.IsNull(sel.Notice, "the notice hides itself");
            Assert.AreEqual(0.0, sel.NoticeSecondsLeft, 1e-9);
        }

        [Test]
        public void ComesBackOnlyAfterSeventyFiveSecondsOfCoolReadings()
        {
            List<ModelTier> changes;
            ActiveModelSelector sel = Make(out changes);
            sel.Update(2, 1);
            sel.Update(0, 74);
            Assert.AreEqual(ModelTier.Light, sel.Active);
            sel.Update(0, 1);
            Assert.AreEqual(ModelTier.Quality, sel.Active);
            CollectionAssert.AreEqual(new[] { ModelTier.Light, ModelTier.Quality }, changes);
            Assert.AreEqual(ActiveModelSelector.QualityNotice, sel.Notice);
            Assert.IsTrue(sel.AllowsBackground);
        }

        [Test]
        public void AHotReadingRestartsTheCoolWait()
        {
            List<ModelTier> changes;
            ActiveModelSelector sel = Make(out changes);
            sel.Update(1, 1);
            sel.Update(0, 60);
            sel.Update(1, 1);                                     // warm again: the 60 s do not count
            sel.Update(0, 60);
            Assert.AreEqual(ModelTier.Light, sel.Active);
            sel.Update(0, 15);
            Assert.AreEqual(ModelTier.Quality, sel.Active);
            Assert.AreEqual(2, changes.Count, "no flapping in between");
        }

        [Test]
        public void WithoutALightModelNothingSwitches()
        {
            var sel = new ActiveModelSelector(ModelConfig.DefaultFamilyModel(), null);
            Assert.IsFalse(sel.HasLight);
            sel.Update(3, 100);
            Assert.AreEqual(ModelTier.Quality, sel.Active);
            Assert.IsTrue(sel.AllowsBackground);
        }

        [Test]
        public void NegativeTimeIsIgnoredAndQualityModelIsRequired()
        {
            List<ModelTier> changes;
            ActiveModelSelector sel = Make(out changes);
            sel.Update(1, 0.0);
            sel.Update(0, -500);
            Assert.AreEqual(ModelTier.Light, sel.Active);
            Assert.Throws<System.ArgumentNullException>(() => new ActiveModelSelector(null, ModelConfig.LightModel()));
        }
    }
}
