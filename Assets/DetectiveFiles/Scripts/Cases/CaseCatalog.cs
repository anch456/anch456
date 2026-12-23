using System;
using System.IO;
using DetectiveFiles.Data;
using UnityEngine;

namespace DetectiveFiles.Cases
{
    public sealed class CaseCatalog
    {
        public CaseSummary[] Cases { get; private set; } = Array.Empty<CaseSummary>();
        public string LoadMessage { get; private set; } = "No case files are installed yet.";

        public void LoadFromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                Cases = Array.Empty<CaseSummary>();
                LoadMessage = "No case files are installed yet.";
                return;
            }

            var file = JsonUtility.FromJson<CaseCatalogFile>(json);
            Cases = file?.cases ?? Array.Empty<CaseSummary>();
            LoadMessage = Cases.Length == 0
                ? "No case files are installed yet."
                : Cases.Length + " case file(s) installed.";
        }

        public void LoadFromDirectory(string directory)
        {
            var path = Path.Combine(directory, "catalog.json");
            if (!File.Exists(path))
            {
                LoadFromJson(null);
                return;
            }

            LoadFromJson(File.ReadAllText(path));
        }

        public CaseSummary Find(string caseId)
        {
            if (string.IsNullOrWhiteSpace(caseId) || Cases == null) return null;
            foreach (var summary in Cases)
            {
                if (summary != null && summary.id == caseId)
                    return summary;
            }
            return null;
        }
    }
}
