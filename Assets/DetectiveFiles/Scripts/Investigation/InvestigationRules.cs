using System;
using System.Collections.Generic;
using DetectiveFiles.Data;

namespace DetectiveFiles.Investigation
{
    public static class InvestigationRules
    {
        public static bool IsHotspotVisible(HotspotData hotspot, ICollection<string> collected, float zoom)
        {
            if (hotspot == null) return false;
            if (!string.IsNullOrWhiteSpace(hotspot.requiredEvidenceId) && !Contains(collected, hotspot.requiredEvidenceId))
                return false;
            if (hotspot.hidden && zoom < RevealZoom(hotspot))
                return false;
            return true;
        }

        public static float RevealZoom(HotspotData hotspot)
        {
            if (hotspot == null) return 1.45f;
            return hotspot.minZoom > 0f ? hotspot.minZoom : hotspot.revealZoom;
        }

        public static string ForensicNote(EvidenceData evidence)
        {
            if (evidence == null || string.IsNullOrWhiteSpace(evidence.forensicNote))
                return string.Empty;
            return evidence.forensicNote;
        }

        public static bool IsRecordUnlocked(DeviceRecord record, ICollection<string> collected)
        {
            return IsRecordUnlocked(record, collected, null);
        }

        public static bool IsRecordUnlocked(DeviceRecord record, ICollection<string> collected, ICollection<string> unlockedRecords)
        {
            if (record == null) return false;
            if (!string.IsNullOrWhiteSpace(record.pin))
                return Contains(unlockedRecords, record.id);
            if (!record.locked) return true;
            return Contains(collected, record.unlockEvidenceId);
        }

        public static bool PinMatches(DeviceRecord record, string entered)
        {
            if (record == null || string.IsNullOrWhiteSpace(record.pin) || string.IsNullOrWhiteSpace(entered))
                return false;
            return record.pin == entered.Trim();
        }

        public static int CountId(ICollection<string> items, string id)
        {
            if (items == null || string.IsNullOrWhiteSpace(id)) return 0;
            var count = 0;
            foreach (var item in items)
            {
                if (item == id) count++;
            }
            return count;
        }

        public static bool Contains(ICollection<string> items, string id)
        {
            if (items == null || string.IsNullOrWhiteSpace(id)) return false;
            foreach (var item in items)
            {
                if (item == id) return true;
            }
            return false;
        }

        public static string[] TimestampNotes(ICollection<string> collected)
        {
            var notes = new List<string>();
            if (Contains(collected, "ev_call") && Contains(collected, "ev_place"))
                notes.Add("The 21:18 call says Marcus was still in the billiard room. Location history leaves that room at 21:22.");
            if (Contains(collected, "ev_cctv") && Contains(collected, "ev_photo"))
                notes.Add("The terrace photo is stamped 21:31, inside the east-camera gap from 21:20 to 21:36.");
            if (Contains(collected, "ev_cctv") && Contains(collected, "ev_cctv_note"))
                notes.Add("The operator note says the east camera never dropped. The recording index shows a gap.");
            if (Contains(collected, "ev_cctv") && Contains(collected, "ev_latch"))
                notes.Add("Wet soil on the study sill belongs to the same rain as the camera gap.");
            if (Contains(collected, "ev_footprint") && Contains(collected, "ev_photo"))
                notes.Add("The 21:31 terrace photo matches the fresh print left in the wet soil.");
            if (Contains(collected, "ev_umbrella") && Contains(collected, "ev_place"))
                notes.Add("The damp umbrella and the 21:22 location history both place someone outside after the house was closed.");
            if (Contains(collected, "ev_badge") && Contains(collected, "ev_cctv"))
                notes.Add("Priya Shah's badge stayed in the archive from 20:41 to 22:05, covering the east-camera gap.");
            if (Contains(collected, "ev_front_hall") && Contains(collected, "ev_msg_elena"))
                notes.Add("Elena locked the study at 21:10 and left through the front hall at 21:12.");
            if (Contains(collected, "ev_earring") && Contains(collected, "ev_front_hall"))
                notes.Add("Elena's earring fell at dinner. The front-hall camera has her leaving at 21:12, too early for the theft.");
            if (Contains(collected, "ev_blotter") && Contains(collected, "ev_pay"))
                notes.Add("The blotter code 7304 opens the sealed debt letter that names the Blue Diamond as security.");
            return notes.ToArray();
        }

        public static bool ReverseSideVisible(float angle)
        {
            var wrapped = angle % 360f;
            if (wrapped < 0f) wrapped += 360f;
            return wrapped >= 80f && wrapped <= 280f;
        }

        public static int DustCoverage(bool[] cells)
        {
            if (cells == null || cells.Length == 0) return 0;
            var painted = 0;
            foreach (var cell in cells)
            {
                if (cell) painted++;
            }
            return (int)System.Math.Round(painted * 100f / cells.Length);
        }

        public static string[] AddUnique(string[] items, string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return items ?? Array.Empty<string>();
            if (Contains(items, id)) return items ?? Array.Empty<string>();
            var source = items ?? Array.Empty<string>();
            var next = new string[source.Length + 1];
            Array.Copy(source, next, source.Length);
            next[source.Length] = id;
            return next;
        }
    }
}
