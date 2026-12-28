using System;

namespace DetectiveFiles.Data
{
    public enum CaseMode
    {
        Campaign = 0,
        DailyChallenge = 1,
        WeeklyChallenge = 2,
        MissingPerson = 3,
        Theft = 4,
        Fraud = 5,
        FictionalMurder = 6,
        HistoricalFiction = 7
    }

    public enum DifficultyLevel
    {
        Story = 0,
        Detective = 1,
        Inspector = 2
    }

    public enum EvidenceKind
    {
        Physical = 0,
        Digital = 1,
        Document = 2,
        Testimony = 3,
        Forensic = 4
    }

    [Serializable]
    public class CaseCatalogFile
    {
        public CaseSummary[] cases = Array.Empty<CaseSummary>();
    }

    [Serializable]
    public class CaseSummary
    {
        public string id;
        public string title;
        public string folder;
        public CaseMode mode;
        public bool unlockedByDefault;
    }

    [Serializable]
    public class CaseData
    {
        public string id;
        public string title;
        public string briefing;
        public CaseMode mode;
        public DifficultyLevel recommendedDifficulty;
        public SceneData[] scenes = Array.Empty<SceneData>();
        public HotspotData[] hotspots = Array.Empty<HotspotData>();
        public DeviceData[] devices = Array.Empty<DeviceData>();
        public DeviceRecord[] records = Array.Empty<DeviceRecord>();
        public EvidenceData[] evidence = Array.Empty<EvidenceData>();
        public SuspectData[] suspects = Array.Empty<SuspectData>();
        public DialogueNode[] dialogue = Array.Empty<DialogueNode>();
        public ContradictionData[] contradictions = Array.Empty<ContradictionData>();
        public TimelineEvent[] timeline = Array.Empty<TimelineEvent>();
        public DeductionRule deduction;
        public CaseSolution solution;
    }

    [Serializable]
    public class SceneData
    {
        public string id;
        public string displayName;
        public string summary;
        public string[] hotspotEvidenceIds = Array.Empty<string>();
        public string[] hiddenEvidenceIds = Array.Empty<string>();
    }

    [Serializable]
    public class HotspotData
    {
        public string id;
        public string sceneId;
        public string evidenceId;
        public string label;
        public float x;
        public float y;
        public float width;
        public float height;
        public bool hidden;
        public float revealZoom = 1.45f;
        public float minZoom;
        public string requiredEvidenceId;
        public bool inspectable = true;
        public bool forensic;
    }

    [Serializable]
    public class DeviceData
    {
        public string id;
        public string displayName;
        public string kind;
    }

    [Serializable]
    public class DeviceRecord
    {
        public string id;
        public string deviceId;
        public string app;
        public string title;
        public string body;
        public string timestamp;
        public string evidenceId;
        public bool locked;
        public string unlockEvidenceId;
        public string pin;
        public string direction;
        public string duration;
        public string meta;
        public bool contradiction;
    }

    [Serializable]
    public class EvidenceData
    {
        public string id;
        public string title;
        public string description;
        public string reverseDescription;
        public string forensicNote;
        public EvidenceKind kind;
        public string sceneId;
        public bool redHerring;
        public string[] contradictsStatementIds = Array.Empty<string>();
    }

    [Serializable]
    public class SuspectData
    {
        public string id;
        public string displayName;
        public string role;
        public string history;
        public string alibi;
        public string motive;
        public string[] relationshipIds = Array.Empty<string>();
        public string portraitKey;
    }

    [Serializable]
    public class DialogueNode
    {
        public string id;
        public string suspectId;
        public string statementId;
        public string text;
        public string expression;
        public string[] requiredEvidenceIds = Array.Empty<string>();
        public string[] nextNodeIds = Array.Empty<string>();
    }

    [Serializable]
    public class ContradictionData
    {
        public string id;
        public string statementId;
        public string conflictingEvidenceId;
        public string conflictingStatementId;
        public string explanation;
    }

    [Serializable]
    public class TimelineEvent
    {
        public string id;
        public string title;
        public int verifiedOrder;
        public string claimedTime;
        public string verifiedTime;
        public string[] requiredEvidenceIds = Array.Empty<string>();
    }

    [Serializable]
    public class DeductionRule
    {
        public string requiredSuspectId;
        public string requiredMotiveId;
        public string[] requiredEvidenceIds = Array.Empty<string>();
        public string[] requiredContradictionIds = Array.Empty<string>();
        public string[] requiredTimelineEventIds = Array.Empty<string>();
        public int minimumScoreForFullClear = 100;
    }

    [Serializable]
    public class CaseSolution
    {
        public string suspectId;
        public string motiveId;
        public string motiveSummary;
        public string[] supportingEvidenceIds = Array.Empty<string>();
        public string[] contradictionIds = Array.Empty<string>();
        public string[] timelineEventIdsInOrder = Array.Empty<string>();
    }
}
