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
            if (hotspot.hidden && zoom < hotspot.revealZoom)
                return false;
            return true;
        }

        public static bool IsRecordUnlocked(DeviceRecord record, ICollection<string> collected)
        {
            if (record == null) return false;
            if (!record.locked) return true;
            return Contains(collected, record.unlockEvidenceId);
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
