using DetectiveFiles.Data;
using DetectiveFiles.Investigation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace DetectiveFiles.Tests
{
    public class Phase23Tests
    {
        [Test]
        public void TimestampNotes_StayHiddenUntilBothCluesAreCollected()
        {
            Assert.IsEmpty(InvestigationRules.TimestampNotes(new string[0]));
            Assert.IsEmpty(InvestigationRules.TimestampNotes(new[] { "ev_call" }));
            var notes = InvestigationRules.TimestampNotes(new[] { "ev_call", "ev_place" });
            Assert.That(notes, Has.Some.Contains("21:18"));
        }

        [Test]
        public void ReverseSide_AppearsAfterTheObjectTurns()
        {
            Assert.IsFalse(InvestigationRules.ReverseSideVisible(0f));
            Assert.IsTrue(InvestigationRules.ReverseSideVisible(90f));
            Assert.IsTrue(InvestigationRules.ReverseSideVisible(-180f));
        }

        [Test]
        public void LocationImages_AreInstalledInResources()
        {
            Assert.IsNotNull(Resources.Load<Texture2D>("Locations/study"), "Study image is missing from Resources.");
            Assert.IsNotNull(Resources.Load<Texture2D>("Locations/corridor"), "Corridor image is missing from Resources.");
            Assert.IsNotNull(Resources.Load<Texture2D>("Locations/terrace"), "Terrace image is missing from Resources.");
        }

        [Test]
        public void DustCoverage_CountsPaintedCells()
        {
            var cells = new bool[10];
            Assert.AreEqual(0, InvestigationRules.DustCoverage(cells));
            for (var i = 0; i < 9; i++) cells[i] = true;
            Assert.AreEqual(90, InvestigationRules.DustCoverage(cells));
        }

        [Test]
        public void ForensicNote_FallsBackWhenTheCaseFileOmitsIt()
        {
            Assert.AreEqual(string.Empty, InvestigationRules.ForensicNote(null));
            Assert.AreEqual(string.Empty, InvestigationRules.ForensicNote(new EvidenceData { id = "ev_plain" }));
            Assert.AreEqual("Soil under UV.", InvestigationRules.ForensicNote(new EvidenceData { forensicNote = "Soil under UV." }));
        }

        [Test]
        public void HiddenHotspot_UsesMinZoomWhenTheCaseFileSetsIt()
        {
            var hotspot = new HotspotData { hidden = true, revealZoom = 1.8f, minZoom = 1.4f };
            Assert.AreEqual(1.4f, InvestigationRules.RevealZoom(hotspot));
            Assert.IsFalse(InvestigationRules.IsHotspotVisible(hotspot, new string[0], 1.2f));
            Assert.IsTrue(InvestigationRules.IsHotspotVisible(hotspot, new string[0], 1.4f));
        }

        [Test]
        public void HotspotPin_UsesASmallReticleAndAMobileHitTarget()
        {
            var pin = DetectiveFiles.UI.InvestigationUi.CreateHotspotPin(
                new HotspotData { id = "hs_safe", x = 0.1f, y = 0.2f, width = 0.2f, height = 0.2f },
                false);
            var reticle = pin.Q(className: "hotspot-reticle");

            Assert.GreaterOrEqual(pin.style.width.value.value, 48f);
            Assert.GreaterOrEqual(pin.style.height.value.value, 48f);
            Assert.IsNotNull(reticle);
            Assert.IsTrue(reticle.ClassListContains("hotspot-reticle"));
            Assert.IsFalse(pin.ClassListContains("hotspot"));
            Assert.IsNull(pin.Q<Label>());
        }

        [Test]
        public void VaultPin_FailsWhenWrongAndSucceedsWhenItMatches()
        {
            var record = new DeviceRecord { id = "rec_vault", pin = "1847", locked = true };
            Assert.IsFalse(InvestigationRules.PinMatches(record, "0000"));
            Assert.IsFalse(InvestigationRules.PinMatches(record, "184"));
            Assert.IsTrue(InvestigationRules.PinMatches(record, "1847"));
            Assert.IsFalse(InvestigationRules.IsRecordUnlocked(record, new string[0], new string[0]));
            Assert.IsTrue(InvestigationRules.IsRecordUnlocked(record, new string[0], new[] { "rec_vault" }));
        }

        [Test]
        public void DigitalExtract_AddsEvidenceOnlyOnce()
        {
            var collected = InvestigationRules.AddUnique(new string[0], "ev_call");
            collected = InvestigationRules.AddUnique(collected, "ev_call");
            Assert.AreEqual(1, InvestigationRules.CountId(collected, "ev_call"));
        }

        [Test]
        public void BlueDiamondCase_HasPinLockAndContradictoryDeviceTimes()
        {
            var path = System.IO.Path.Combine(UnityEngine.Application.dataPath, "StreamingAssets", "Cases", "blue_diamond", "case.json");
            var data = UnityEngine.JsonUtility.FromJson<CaseData>(System.IO.File.ReadAllText(path));
            DeviceRecord vault = null;
            var conflicts = 0;
            foreach (var record in data.records)
            {
                if (record != null && record.pin == "1847") vault = record;
                if (record != null && record.contradiction) conflicts++;
            }

            Assert.IsNotNull(vault, "PIN-locked vault record is missing.");
            Assert.AreEqual(4, vault.pin.Length);
            Assert.That(data.evidence, Has.Some.Matches<EvidenceData>(item => item != null && item.id == "ev_ash" && item.description.Contains("1847")));
            Assert.GreaterOrEqual(conflicts, 3);
        }
    }
}
