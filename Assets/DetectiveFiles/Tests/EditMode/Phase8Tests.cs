using System.IO;
using DetectiveFiles.Data;
using DetectiveFiles.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace DetectiveFiles.Tests
{
    public class Phase8Tests
    {
        static readonly string[] PortraitKeys = { "elena", "marcus", "priya", "jonah" };

        [Test]
        public void SuspectPortraits_StaySquareAndCroppedFromTheTop()
        {
            foreach (var key in PortraitKeys)
            {
                var portrait = Resources.Load<Texture2D>("Portraits/" + key);
                Assert.IsNotNull(portrait, "Missing portrait " + key);
                Assert.AreEqual(512, portrait.width);
                Assert.AreEqual(512, portrait.height);
            }

            var frame = new VisualElement();
            PortraitArt.Apply(frame, Resources.Load<Texture2D>("Portraits/elena"));
            Assert.AreEqual(BackgroundSizeType.Cover, frame.style.backgroundSize.value.sizeType);
            Assert.AreEqual(BackgroundPositionKeyword.Center, frame.style.backgroundPositionX.value.keyword);
            Assert.AreEqual(BackgroundPositionKeyword.Top, frame.style.backgroundPositionY.value.keyword);
        }

        [Test]
        public void EvidenceIconPath_UsesExplicitPathOrFallsBackToId()
        {
            var fallback = new EvidenceData { id = "ev_safe" };
            Assert.AreEqual("Evidence/ev_safe", fallback.ResolvedIconPath());

            var custom = new EvidenceData { id = "ev_safe", iconResourcePath = "Evidence/custom_safe" };
            Assert.AreEqual("Evidence/custom_safe", custom.ResolvedIconPath());
        }

        [Test]
        public void BlueDiamondEvidence_HasNoirIcons()
        {
            var path = Path.Combine(Application.dataPath, "StreamingAssets", "Cases", "blue_diamond", "case.json");
            var data = JsonUtility.FromJson<CaseData>(File.ReadAllText(path));
            Assert.IsNotNull(data);
            Assert.Greater(data.evidence.Length, 0);

            foreach (var evidence in data.evidence)
            {
                if (evidence == null || string.IsNullOrWhiteSpace(evidence.id)) continue;
                var texture = Resources.Load<Texture2D>(evidence.ResolvedIconPath());
                Assert.IsNotNull(texture, "Missing evidence art for " + evidence.id);
                Assert.GreaterOrEqual(texture.width, 256);
                Assert.GreaterOrEqual(texture.height, 256);
            }
        }

        [Test]
        public void UiTransitionHelper_ReducedMotionAppliesEnterStateImmediately()
        {
            var root = new VisualElement();
            UiTransitionHelper.Bind(root, true);
            Assert.IsTrue(root.ClassListContains("reduce-motion"));

            var panel = new VisualElement();
            UiTransitionHelper.PlayEnter(panel);
            Assert.IsTrue(panel.ClassListContains("ui-enter"));
            Assert.IsTrue(panel.ClassListContains("ui-enter-done"));

            var stamp = new VisualElement();
            UiTransitionHelper.PlayStamp(stamp);
            Assert.IsTrue(stamp.ClassListContains("stamp-pop"));
            Assert.IsTrue(stamp.ClassListContains("stamp-pop-done"));

            UiTransitionHelper.Bind(root, false);
            Assert.IsFalse(root.ClassListContains("reduce-motion"));
        }
    }
}
