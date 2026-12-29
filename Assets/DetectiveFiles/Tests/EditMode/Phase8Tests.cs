using System.IO;
using DetectiveFiles.Audio;
using DetectiveFiles.Data;
using DetectiveFiles.Save;
using DetectiveFiles.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace DetectiveFiles.Tests
{
    public class Phase8Tests
    {
        static readonly string[] PortraitKeys = { "elena", "marcus", "priya", "jonah" };
        static readonly string[] LocationKeys = { "study", "corridor", "terrace" };
        static readonly string[] AmbientIds = { "ambient_study", "ambient_corridor", "ambient_terrace" };
        static readonly string[] SfxIds =
        {
            "sfx_ui_tap", "sfx_card_flip", "sfx_pin_glint", "sfx_evidence_logged", "sfx_uv_toggle",
            "sfx_device_beep", "sfx_vault_unlock", "sfx_vault_error", "sfx_contradiction",
            "sfx_link_valid", "sfx_link_invalid", "sfx_timeline_verified", "sfx_case_verdict"
        };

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

        [Test]
        public void SafeAreaHelper_ConvertsPunchHoleAndGestureBarInsets()
        {
            var none = SafeAreaHelper.FromScreenPixels(new Rect(0f, 0f, 1280f, 720f), 1280f, 720f, 1920f, 1080f);
            Assert.AreEqual(SafeAreaHelper.MinLeft, none.Left);
            Assert.AreEqual(SafeAreaHelper.MinRight, none.Right);
            Assert.AreEqual(SafeAreaHelper.MinTop, none.Top);
            Assert.AreEqual(SafeAreaHelper.MinBottom, none.Bottom);

            var punch = SafeAreaHelper.FromScreenPixels(new Rect(80f, 48f, 2320f, 1008f), 2400f, 1080f, 1920f, 1080f);
            Assert.AreEqual(80f, punch.Left, 0.01f);
            Assert.AreEqual(SafeAreaHelper.MinRight, punch.Right);
            Assert.AreEqual(44f, punch.Top, 0.01f);
            Assert.AreEqual(60f, punch.Bottom, 0.01f);

            var tall = SafeAreaHelper.FromScreenPixels(new Rect(120f, 60f, 2100f, 960f), 2340f, 1080f, 1920f, 1080f);
            Assert.Greater(tall.Left, SafeAreaHelper.MinLeft);
            Assert.Greater(tall.Right, SafeAreaHelper.MinRight);
            Assert.Greater(tall.Top, SafeAreaHelper.MinTop);
            Assert.Greater(tall.Bottom, SafeAreaHelper.MinBottom);

            var overflow = SafeAreaHelper.FromScreenPixels(new Rect(-20f, -10f, 3000f, 2000f), 1280f, 720f, 1920f, 1080f);
            Assert.AreEqual(SafeAreaHelper.MinLeft, overflow.Left);
            Assert.AreEqual(SafeAreaHelper.MinBottom, overflow.Bottom);
        }

        [Test]
        public void AudioSettings_ClampMuteAndReducedMotionPersist()
        {
            Assert.AreEqual(0f, AudioService.MixGain(4f, true));
            Assert.AreEqual(1f, AudioService.MixGain(4f, false));
            Assert.AreEqual(0f, AudioService.MixGain(-2f, false));
            Assert.AreEqual(0.35f, AudioService.MixGain(0.35f, false));

            var save = new SaveService(new MemorySaveStore());
            save.SaveSettings(new GameSettings
            {
                ambientVolume = 4f,
                sfxVolume = -1f,
                isMuted = true,
                reducedMotion = true
            });
            var loaded = save.LoadSettings();
            Assert.AreEqual(1f, loaded.ambientVolume);
            Assert.AreEqual(0f, loaded.sfxVolume);
            Assert.IsTrue(loaded.isMuted);
            Assert.IsTrue(loaded.reducedMotion);
        }

        [Test]
        public void GeneratedResources_LoadOrSkipWithWarning()
        {
            var missing = 0;
            var found = 0;
            foreach (var key in LocationKeys)
                CountResource("Locations/" + key, ref found, ref missing);
            foreach (var key in PortraitKeys)
                CountResource("Portraits/" + key, ref found, ref missing);
            foreach (var id in AmbientIds)
                CountClip(id, ref found, ref missing);
            foreach (var id in SfxIds)
                CountClip(id, ref found, ref missing);

            var casePath = Path.Combine(Application.dataPath, "StreamingAssets", "Cases", "blue_diamond", "case.json");
            if (File.Exists(casePath))
            {
                var data = JsonUtility.FromJson<CaseData>(File.ReadAllText(casePath));
                if (data?.evidence != null)
                {
                    foreach (var evidence in data.evidence)
                    {
                        if (evidence == null || string.IsNullOrWhiteSpace(evidence.id)) continue;
                        CountResource(evidence.ResolvedIconPath(), ref found, ref missing);
                    }
                }
            }

            if (found == 0)
            {
                Debug.LogWarning("Generated Locations/Portraits/Evidence/Audio assets are not present. Run Detective Files generators, then Optimize Mobile Assets.");
                Assert.Ignore("Generated resources are not present yet.");
            }

            Assert.AreEqual(0, missing, "Some generated resources failed to load. Re-run the generators.");
        }

        static void CountResource(string path, ref int found, ref int missing)
        {
            var texture = Resources.Load<Texture2D>(path);
            if (texture == null)
            {
                missing++;
                Debug.LogWarning("Generated resource missing: " + path);
                return;
            }

            found++;
        }

        static void CountClip(string id, ref int found, ref int missing)
        {
            var clip = AudioService.LoadClip(id);
            if (clip == null)
            {
                missing++;
                Debug.LogWarning("Generated audio missing: Audio/" + id);
                return;
            }

            found++;
        }
    }
}
