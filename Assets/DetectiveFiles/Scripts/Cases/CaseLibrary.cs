using System;
using DetectiveFiles.Data;
using UnityEngine;

namespace DetectiveFiles.Cases
{
    public sealed class CaseLibrary
    {
        readonly System.Collections.Generic.Dictionary<string, string> _jsonByCaseId =
            new System.Collections.Generic.Dictionary<string, string>();

        public CaseData ActiveCase { get; private set; }
        public string LoadError { get; private set; }

        public void Store(string caseId, string json)
        {
            if (string.IsNullOrWhiteSpace(caseId) || string.IsNullOrWhiteSpace(json)) return;
            _jsonByCaseId[caseId] = json;
        }

        public bool Activate(string caseId)
        {
            if (string.IsNullOrWhiteSpace(caseId) || !_jsonByCaseId.TryGetValue(caseId, out var json))
            {
                LoadError = "The case file is not installed.";
                ActiveCase = null;
                return false;
            }
            return TryLoadJson(json);
        }

        public bool TryLoadJson(string json)
        {
            ActiveCase = null;
            LoadError = null;
            if (string.IsNullOrWhiteSpace(json))
            {
                LoadError = "The case file could not be read.";
                return false;
            }

            var data = JsonUtility.FromJson<CaseData>(json);
            var validation = CaseValidator.Validate(data);
            if (!validation.IsValid)
            {
                LoadError = string.Join(" ", validation.Errors);
                return false;
            }

            ActiveCase = data;
            return true;
        }

        public EvidenceData FindEvidence(string evidenceId)
        {
            if (ActiveCase?.evidence == null || string.IsNullOrWhiteSpace(evidenceId)) return null;
            foreach (var item in ActiveCase.evidence)
            {
                if (item != null && item.id == evidenceId) return item;
            }
            return null;
        }

        public HotspotData FindHotspot(string hotspotId)
        {
            if (ActiveCase?.hotspots == null) return null;
            foreach (var item in ActiveCase.hotspots)
            {
                if (item != null && item.id == hotspotId) return item;
            }
            return null;
        }

        public DeviceData FindDevice(string deviceId)
        {
            if (ActiveCase?.devices == null || string.IsNullOrWhiteSpace(deviceId)) return null;
            foreach (var item in ActiveCase.devices)
            {
                if (item != null && item.id == deviceId) return item;
            }
            return null;
        }

        public DeviceRecord FindRecord(string recordId)
        {
            if (ActiveCase?.records == null) return null;
            foreach (var item in ActiveCase.records)
            {
                if (item != null && item.id == recordId) return item;
            }
            return null;
        }
    }
}
