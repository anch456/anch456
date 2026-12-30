using DetectiveFiles.Audio;
using DetectiveFiles.Save;
using NUnit.Framework;
using UnityEngine;

namespace DetectiveFiles.Tests
{
    public class Phase9Tests
    {
        static readonly string[] AmbientIds = { "ambient_study", "ambient_corridor", "ambient_terrace" };

        static readonly string[] SfxIds =
        {
            "sfx_ui_tap", "sfx_card_flip", "sfx_pin_glint", "sfx_evidence_logged", "sfx_uv_toggle",
            "sfx_device_beep", "sfx_vault_unlock", "sfx_vault_error", "sfx_contradiction",
            "sfx_link_valid", "sfx_link_invalid", "sfx_timeline_verified", "sfx_case_verdict"
        };

        [Test]
        public void NewSettings_UseQuietAmbientDefaults()
        {
            var settings = new GameSettings();
            Assert.AreEqual(GameSettings.CurrentSchemaVersion, settings.schemaVersion);
            Assert.AreEqual(0.35f, settings.ambientVolume);
            Assert.AreEqual(0.7f, settings.sfxVolume);
            Assert.IsFalse(settings.isMuted);
            Assert.IsFalse(settings.reducedMotion);
        }

        [Test]
        public void OldSettingsJson_MigratesMusicVolumeToAmbient()
        {
            var store = new MemorySaveStore();
            store.Write(SaveService.SettingsKey,
                "{\"schemaVersion\":1,\"musicVolume\":0.4,\"sfxVolume\":0.8,\"textScale\":1.0,\"reducedMotion\":true,\"difficulty\":1}");
            var settings = new SaveService(store).LoadSettings();
            Assert.AreEqual(0.4f, settings.ambientVolume);
            Assert.AreEqual(0.4f, settings.musicVolume);
            Assert.AreEqual(0.8f, settings.sfxVolume);
            Assert.IsTrue(settings.reducedMotion);
            Assert.IsFalse(settings.isMuted);
            Assert.AreEqual(GameSettings.CurrentSchemaVersion, settings.schemaVersion);
        }

        [Test]
        public void Mute_KeepsSliderValues()
        {
            var save = new SaveService(new MemorySaveStore());
            save.SaveSettings(new GameSettings
            {
                ambientVolume = 0.5f,
                sfxVolume = 0.6f,
                isMuted = true,
                reducedMotion = true
            });
            var settings = save.LoadSettings();
            Assert.AreEqual(0.5f, settings.ambientVolume);
            Assert.AreEqual(0.6f, settings.sfxVolume);
            Assert.IsTrue(settings.isMuted);
            Assert.IsTrue(settings.reducedMotion);
        }

        [Test]
        public void NoirAudioClips_ExistForEveryCue()
        {
            foreach (var id in AmbientIds)
            {
                var clip = AudioService.LoadClip(id);
                Assert.IsNotNull(clip, "Missing ambient " + id);
            }

            foreach (var id in SfxIds)
            {
                var clip = AudioService.LoadClip(id);
                Assert.IsNotNull(clip, "Missing sfx " + id);
            }
        }

        [Test]
        public void AudioService_PlaySfxIsSafeWithoutALiveListener()
        {
            Assert.DoesNotThrow(() => AudioService.PlayTap());
            Assert.DoesNotThrow(() => AudioService.PlayAmbientFor(AppScreen.Location, "terrace"));
            Assert.AreEqual(AudioService.AmbientTerrace, AudioService.BedFor(AppScreen.Inspect, "terrace"));
            Assert.AreEqual(AudioService.AmbientCorridor, AudioService.BedFor(AppScreen.Device, "corridor"));
            Assert.AreEqual(AudioService.AmbientStudy, AudioService.BedFor(AppScreen.MainMenu, "terrace"));
        }
    }
}
