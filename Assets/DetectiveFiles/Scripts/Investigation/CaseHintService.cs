using System;
using System.Collections.Generic;
using DetectiveFiles.Data;
using DetectiveFiles.Save;

namespace DetectiveFiles.Investigation
{
    public sealed class CaseHint
    {
        public string Title = "Lead";
        public string Body = "Walk the rooms again. Something still sits in the dark.";
        public AppScreen Screen = AppScreen.InvestigationHub;
    }

    public sealed class InvestigationSnapshot
    {
        public int CluesFound;
        public int CluesTotal;
        public int ContradictionsFound;
        public int ContradictionsTotal;
        public int BoardLinksFound;
        public int BoardLinksTotal;
        public int TimelineUnlocked;
        public int TimelineTotal;
        public bool TimelineVerified;
        public bool DeductionReady;
    }

    public static class CaseHintService
    {
        public static InvestigationSnapshot Snapshot(CaseData caseData, PlayerProgress progress)
        {
            SaveService.Normalize(progress);
            var snapshot = new InvestigationSnapshot();
            snapshot.CluesFound = Count(progress?.collectedEvidenceIds);
            snapshot.CluesTotal = CountEvidence(caseData);
            snapshot.ContradictionsFound = Count(progress?.discoveredContradictionIds);
            snapshot.ContradictionsTotal = Count(caseData?.contradictions);
            snapshot.BoardLinksFound = Count(progress?.verifiedBoardConnectionIds);
            snapshot.BoardLinksTotal = Count(caseData?.boardConnections);
            var timeline = TimelineDeductionService.GetUnlockedTimelineEvents(caseData, progress);
            snapshot.TimelineUnlocked = timeline.Events.Count;
            snapshot.TimelineTotal = timeline.TotalCount;
            snapshot.TimelineVerified = progress != null && progress.isTimelineVerified;
            snapshot.DeductionReady = snapshot.TimelineVerified;
            return snapshot;
        }

        public static CaseHint NextHint(CaseData caseData, PlayerProgress progress)
        {
            SaveService.Normalize(progress);
            if (caseData == null)
            {
                return new CaseHint
                {
                    Body = "Open a case file before the desk can point you."
                };
            }

            var room = UncollectedRoomHint(caseData, progress);
            if (room != null) return room;

            var forensic = ForensicHint(caseData, progress);
            if (forensic != null) return forensic;

            var pin = LockedPinHint(caseData, progress);
            if (pin != null) return pin;

            var digital = UnextractedRecordHint(caseData, progress);
            if (digital != null) return digital;

            var suspect = UnquestionedSuspectHint(caseData, progress);
            if (suspect != null) return suspect;

            var contradiction = ReadyContradictionHint(caseData, progress);
            if (contradiction != null) return contradiction;

            var board = ReadyBoardHint(caseData, progress);
            if (board != null) return board;

            var timeline = TimelineHint(caseData, progress);
            if (timeline != null) return timeline;

            if (progress == null || !progress.isCaseSolved)
            {
                return new CaseHint
                {
                    Title = "Lead",
                    Body = "The hours line up. Write the final deduction when you are ready to name the guest and the reason.",
                    Screen = AppScreen.Deduction
                };
            }

            return new CaseHint
            {
                Body = "The desk already holds a verdict. Replay the file if you want a clean pass.",
                Screen = AppScreen.Deduction
            };
        }

        public static string LockedChoiceGuidance(CaseData caseData, string evidenceId)
        {
            var evidence = FindEvidence(caseData, evidenceId);
            if (evidence == null)
                return "Search the rooms and devices for the missing clue.";

            if (evidence.kind == EvidenceKind.Digital)
                return "Review the phone and security timestamps before pressing this claim.";
            if (!string.IsNullOrWhiteSpace(evidence.forensicNote))
                return "Inspect the object under Magnifier / UV Light, then come back to this claim.";
            return "Search the rooms for \"" + evidence.title + "\" before pressing this claim.";
        }

        public static string PinGuidance(CaseData caseData, DeviceRecord record)
        {
            if (record == null || string.IsNullOrWhiteSpace(record.pin))
                return "Search the rooms for a 4-digit code.";

            foreach (var evidence in caseData?.evidence ?? Array.Empty<EvidenceData>())
            {
                if (evidence == null) continue;
                var text = (evidence.title ?? "") + " " + (evidence.description ?? "") + " " + (evidence.reverseDescription ?? "");
                if (text.IndexOf(record.pin, StringComparison.Ordinal) < 0) continue;
                if ((record.app ?? "").IndexOf("Vault", StringComparison.OrdinalIgnoreCase) >= 0)
                    return "Check the study fireplace for a 4-digit code.";
                return "Check the study blotter for a 4-digit code.";
            }

            return "Search the rooms for a 4-digit code.";
        }

        static CaseHint UncollectedRoomHint(CaseData caseData, PlayerProgress progress)
        {
            foreach (var scene in caseData.scenes ?? Array.Empty<SceneData>())
            {
                if (scene == null) continue;
                var visibleLeft = 0;
                var hiddenLeft = 0;
                foreach (var hotspot in caseData.hotspots ?? Array.Empty<HotspotData>())
                {
                    if (hotspot == null || hotspot.sceneId != scene.id || string.IsNullOrWhiteSpace(hotspot.evidenceId))
                        continue;
                    if (!string.IsNullOrWhiteSpace(hotspot.requiredEvidenceId)
                        && !InvestigationRules.Contains(progress?.collectedEvidenceIds, hotspot.requiredEvidenceId))
                        continue;
                    if (InvestigationRules.Contains(progress?.collectedEvidenceIds, hotspot.evidenceId))
                        continue;
                    if (hotspot.hidden) hiddenLeft++;
                    else visibleLeft++;
                }

                if (visibleLeft > 0)
                {
                    return new CaseHint
                    {
                        Body = "The " + (scene.displayName ?? "next room") + " still holds uncollected marks. Walk the floor before the digital trail.",
                        Screen = AppScreen.Location
                    };
                }

                if (hiddenLeft > 0)
                {
                    return new CaseHint
                    {
                        Body = "Some marks in the " + (scene.displayName ?? "room") + " stay hidden until the view is closer. Pinch in, then tap the glint.",
                        Screen = AppScreen.Location
                    };
                }
            }

            return null;
        }

        static CaseHint ForensicHint(CaseData caseData, PlayerProgress progress)
        {
            var hasPrint = InvestigationRules.Contains(progress?.collectedEvidenceIds, "ev_print");
            var hasLatch = InvestigationRules.Contains(progress?.collectedEvidenceIds, "ev_latch");
            if (hasLatch && !hasPrint)
            {
                return new CaseHint
                {
                    Body = "Dust the window latch. A print is waiting under the powder.",
                    Screen = AppScreen.Inspect
                };
            }

            return null;
        }

        static CaseHint LockedPinHint(CaseData caseData, PlayerProgress progress)
        {
            foreach (var record in caseData.records ?? Array.Empty<DeviceRecord>())
            {
                if (record == null || string.IsNullOrWhiteSpace(record.pin)) continue;
                if (InvestigationRules.IsRecordUnlocked(record, progress?.collectedEvidenceIds, progress?.unlockedRecordIds))
                    continue;
                return new CaseHint
                {
                    Body = PinGuidance(caseData, record),
                    Screen = AppScreen.Device
                };
            }

            return null;
        }

        static CaseHint UnextractedRecordHint(CaseData caseData, PlayerProgress progress)
        {
            foreach (var record in caseData.records ?? Array.Empty<DeviceRecord>())
            {
                if (record == null || string.IsNullOrWhiteSpace(record.evidenceId)) continue;
                if (!InvestigationRules.IsRecordUnlocked(record, progress?.collectedEvidenceIds, progress?.unlockedRecordIds))
                    continue;
                if (InvestigationRules.Contains(progress?.collectedEvidenceIds, record.evidenceId)) continue;
                return new CaseHint
                {
                    Body = "A record is open on the phone or security computer and has not been extracted yet.",
                    Screen = AppScreen.Device
                };
            }

            return null;
        }

        static CaseHint UnquestionedSuspectHint(CaseData caseData, PlayerProgress progress)
        {
            foreach (var suspect in caseData.suspects ?? Array.Empty<SuspectData>())
            {
                if (suspect == null || string.IsNullOrWhiteSpace(suspect.id)) continue;
                if (InvestigationRules.Contains(progress?.interrogatedSuspectIds, suspect.id)) continue;
                var name = string.IsNullOrWhiteSpace(suspect.displayName) ? "the next guest" : suspect.displayName;
                return new CaseHint
                {
                    Body = "Sit with " + name + ". Their first hour is still untested.",
                    Screen = AppScreen.Suspects
                };
            }

            return null;
        }

        static CaseHint ReadyContradictionHint(CaseData caseData, PlayerProgress progress)
        {
            foreach (var contradiction in caseData.contradictions ?? Array.Empty<ContradictionData>())
            {
                if (contradiction == null || string.IsNullOrWhiteSpace(contradiction.id)) continue;
                if (InvestigationRules.Contains(progress?.discoveredContradictionIds, contradiction.id)) continue;
                var evidenceId = string.IsNullOrWhiteSpace(contradiction.requiredEvidenceId)
                    ? contradiction.conflictingEvidenceId
                    : contradiction.requiredEvidenceId;
                if (!InvestigationRules.Contains(progress?.collectedEvidenceIds, evidenceId)) continue;
                var suspect = FindSuspect(caseData, contradiction.suspectId);
                var name = suspect == null ? "the speaker" : (suspect.displayName ?? "the speaker");
                return new CaseHint
                {
                    Body = name + " still holds a claim you can break. Present the matching record in the interview.",
                    Screen = AppScreen.Suspects
                };
            }

            return null;
        }

        static CaseHint ReadyBoardHint(CaseData caseData, PlayerProgress progress)
        {
            var visible = new HashSet<string>();
            foreach (var node in EvidenceBoardService.GetVisibleNodes(caseData, progress))
            {
                if (node != null && !string.IsNullOrWhiteSpace(node.id))
                    visible.Add(node.id);
            }

            foreach (var connection in caseData.boardConnections ?? Array.Empty<BoardConnectionRule>())
            {
                if (connection == null || string.IsNullOrWhiteSpace(connection.id)) continue;
                if (InvestigationRules.Contains(progress?.verifiedBoardConnectionIds, connection.id)) continue;
                if (!visible.Contains(connection.nodeAId) && !EvidenceIdOpen(connection.nodeAId, progress)) continue;
                if (!visible.Contains(connection.nodeBId) && !EvidenceIdOpen(connection.nodeBId, progress)) continue;
                return new CaseHint
                {
                    Body = "Two cards on the board belong together. Pin a string while the proof is still in hand.",
                    Screen = AppScreen.Board
                };
            }

            return null;
        }

        static CaseHint TimelineHint(CaseData caseData, PlayerProgress progress)
        {
            var unlocked = TimelineDeductionService.GetUnlockedTimelineEvents(caseData, progress);
            if (unlocked.TotalCount == 0) return null;
            if (unlocked.Events.Count < unlocked.TotalCount)
            {
                return new CaseHint
                {
                    Body = "Some hours are still locked. Expose the remaining contradictions and board strings first.",
                    Screen = AppScreen.Timeline
                };
            }

            if (progress == null || !progress.isTimelineVerified)
            {
                return new CaseHint
                {
                    Body = "The hours are on the table. Verify the sequence before you accuse.",
                    Screen = AppScreen.Timeline
                };
            }

            return null;
        }

        static bool EvidenceIdOpen(string id, PlayerProgress progress)
        {
            return InvestigationRules.Contains(progress?.collectedEvidenceIds, id);
        }

        static int CountEvidence(CaseData caseData)
        {
            var count = 0;
            foreach (var evidence in caseData?.evidence ?? Array.Empty<EvidenceData>())
            {
                if (evidence != null && !string.IsNullOrWhiteSpace(evidence.id))
                    count++;
            }

            return count;
        }

        static int Count(string[] items)
        {
            return items == null ? 0 : items.Length;
        }

        static int Count<T>(T[] items)
        {
            var count = 0;
            foreach (var item in items ?? Array.Empty<T>())
            {
                if (item != null) count++;
            }

            return count;
        }

        static EvidenceData FindEvidence(CaseData caseData, string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            foreach (var evidence in caseData?.evidence ?? Array.Empty<EvidenceData>())
            {
                if (evidence != null && evidence.id == id) return evidence;
            }

            return null;
        }

        static SuspectData FindSuspect(CaseData caseData, string id)
        {
            foreach (var suspect in caseData?.suspects ?? Array.Empty<SuspectData>())
            {
                if (suspect != null && suspect.id == id) return suspect;
            }

            return null;
        }

    }
}
