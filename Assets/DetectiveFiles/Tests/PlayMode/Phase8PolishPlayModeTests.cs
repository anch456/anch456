using System.Collections;
using DetectiveFiles.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace DetectiveFiles.Tests
{
    public class Phase8PolishPlayModeTests
    {
        [UnityTest]
        [Timeout(180000)]
        public IEnumerator SettingsPersist_AndInspectorsShowEvidenceArt()
        {
            yield return SceneManager.LoadSceneAsync("Boot", LoadSceneMode.Single);
            GameBootstrap bootstrap = null;
            yield return WaitReady(value => bootstrap = value);
            Assert.IsNotNull(bootstrap);

            var originalAmbient = bootstrap.SettingsForTest.ambientVolume;
            var originalSfx = bootstrap.SettingsForTest.sfxVolume;
            var originalMute = bootstrap.SettingsForTest.isMuted;
            var originalMotion = bootstrap.SettingsForTest.reducedMotion;

            Assert.IsTrue(bootstrap.OpenSettingsForTest(), "Settings did not open.");
            yield return null;

            var ambient = bootstrap.InterfaceRoot.Q<Slider>("ambient-volume");
            var sfx = bootstrap.InterfaceRoot.Q<Slider>("sfx-volume");
            var mute = bootstrap.InterfaceRoot.Q<Toggle>("mute-all");
            var motion = bootstrap.InterfaceRoot.Q<Toggle>("reduce-motion");
            Assert.IsNotNull(ambient, "Ambient slider is missing.");
            Assert.IsNotNull(sfx, "SFX slider is missing.");
            Assert.IsNotNull(mute, "Mute toggle is missing.");
            Assert.IsNotNull(motion, "Reduce Motion toggle is missing.");

            ambient.value = 0.22f;
            sfx.value = 0.41f;
            mute.value = true;
            motion.value = true;
            Assert.IsTrue(bootstrap.SaveSettingsForTest(), "Settings did not save.");
            yield return null;

            yield return SceneManager.LoadSceneAsync("Boot", LoadSceneMode.Single);
            yield return WaitReady(value => bootstrap = value);
            Assert.AreEqual(0.22f, bootstrap.SettingsForTest.ambientVolume, 0.02f);
            Assert.AreEqual(0.41f, bootstrap.SettingsForTest.sfxVolume, 0.02f);
            Assert.IsTrue(bootstrap.SettingsForTest.isMuted);
            Assert.IsTrue(bootstrap.SettingsForTest.reducedMotion);

            Assert.IsTrue(bootstrap.OpenSettingsForTest());
            yield return null;
            bootstrap.InterfaceRoot.Q<Slider>("ambient-volume").value = originalAmbient;
            bootstrap.InterfaceRoot.Q<Slider>("sfx-volume").value = originalSfx;
            bootstrap.InterfaceRoot.Q<Toggle>("mute-all").value = originalMute;
            bootstrap.InterfaceRoot.Q<Toggle>("reduce-motion").value = originalMotion;
            Assert.IsTrue(bootstrap.SaveSettingsForTest());
            yield return null;

            var loaded = false;
            for (var frame = 0; frame < 120; frame++)
            {
                loaded = bootstrap.OpenCaseForTest("blue_diamond");
                if (loaded) break;
                yield return null;
            }

            Assert.IsTrue(loaded, "Case file did not load.");
            Assert.IsTrue(bootstrap.OpenInvestigationDeskForTest(), "Desk did not open.");
            yield return null;

            Assert.IsTrue(bootstrap.OpenLocationForTest("study"), "Study did not open.");
            yield return null;
            Assert.IsTrue(bootstrap.LocationArtLoadedForTest, "Study art did not load.");
            Assert.IsTrue(bootstrap.OpenLocationForTest("corridor"), "Corridor did not open.");
            yield return null;
            Assert.IsTrue(bootstrap.LocationArtLoadedForTest, "Corridor art did not load.");
            Assert.IsTrue(bootstrap.OpenLocationForTest("terrace"), "Terrace did not open.");
            yield return null;
            Assert.IsTrue(bootstrap.LocationArtLoadedForTest, "Terrace art did not load.");

            Assert.IsTrue(bootstrap.OpenStudyForTest(), "Study did not reopen.");
            Assert.IsTrue(bootstrap.OpenHotspotForTest("hs_latch"), "Latch inspector did not open.");
            yield return null;

            var art = bootstrap.InterfaceRoot.Q("inspector-art");
            Assert.IsNotNull(art, "Object inspector art is missing.");
            Assert.IsNotNull(art.style.backgroundImage.value.texture, "Inspector art texture did not display.");
            Assert.IsTrue(bootstrap.ToggleForensicToolForTest(), "UV toggle failed.");
            yield return null;

            var glow = bootstrap.InterfaceRoot.Q("inspector-glow");
            Assert.IsNotNull(glow);
            Assert.IsTrue(glow.ClassListContains("inspector-glow-on"), "UV glow did not turn on.");
            Assert.AreEqual(PickingMode.Ignore, glow.pickingMode);
            var fade = bootstrap.InterfaceRoot.Q("fade");
            if (fade != null)
                Assert.AreEqual(PickingMode.Ignore, fade.pickingMode);
        }

        static IEnumerator WaitReady(System.Action<GameBootstrap> done)
        {
            GameBootstrap bootstrap = null;
            for (var frame = 0; frame < 90; frame++)
            {
                bootstrap = Object.FindAnyObjectByType<GameBootstrap>();
                if (bootstrap != null && bootstrap.IsInterfaceReady)
                    break;
                yield return null;
            }

            Assert.IsNotNull(bootstrap);
            done(bootstrap);
        }
    }
}
