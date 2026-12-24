using DetectiveFiles.Investigation;
using NUnit.Framework;
using UnityEngine;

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
    }
}
