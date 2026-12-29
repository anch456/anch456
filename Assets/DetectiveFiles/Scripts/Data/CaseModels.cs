using System;
using System.Collections.Generic;

namespace DetectiveFiles.Data
{
    public enum DialogueExpression
    {
        Neutral = 0,
        Calm = 1,
        Guarded = 2,
        Nervous = 3,
        Defensive = 4,
        Cornered = 5
    }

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
        public string briefing;
        public string difficultyLabel;
        public string estimatedDuration;
        public bool offline = true;
        public string[] objectives = Array.Empty<string>();
    }

    [Serializable]
    public class CaseData
    {
        public string id;
        public string title;
        public string briefing;
        public CaseMode mode;
        public DifficultyLevel recommendedDifficulty;
        public string difficultyLabel;
        public string estimatedDuration;
        public bool offline = true;
        public string[] objectives = Array.Empty<string>();
        public SceneData[] scenes = Array.Empty<SceneData>();
        public HotspotData[] hotspots = Array.Empty<HotspotData>();
        public DeviceData[] devices = Array.Empty<DeviceData>();
        public DeviceRecord[] records = Array.Empty<DeviceRecord>();
        public EvidenceData[] evidence = Array.Empty<EvidenceData>();
        public SuspectData[] suspects = Array.Empty<SuspectData>();
        public DialogueNode[] dialogue = Array.Empty<DialogueNode>();
        public ContradictionData[] contradictions = Array.Empty<ContradictionData>();
        public TimelineEvent[] timeline = Array.Empty<TimelineEvent>();
        public TimelineEvent[] timelineEvents = Array.Empty<TimelineEvent>();
        public MotiveOption[] motiveOptions = Array.Empty<MotiveOption>();
        public DeductionRule deduction;
        public DeductionRule[] deductionRules = Array.Empty<DeductionRule>();
        public CaseSolution solution;
        public BoardNodeData[] boardNodes = Array.Empty<BoardNodeData>();
        public BoardConnectionRule[] boardConnections = Array.Empty<BoardConnectionRule>();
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
        public string iconResourcePath;

        public string ResolvedIconPath()
        {
            if (!string.IsNullOrWhiteSpace(iconResourcePath))
                return iconResourcePath.Trim();
            return string.IsNullOrWhiteSpace(id) ? null : "Evidence/" + id;
        }
    }

    [Serializable]
    public class SuspectData
    {
        public string id;
        public string displayName;
        public string fullName;
        public string role;
        public int age;
        public string history;
        public string summary;
        public string alibi;
        public string motive;
        public string motiveHint;
        public string[] relationshipIds = Array.Empty<string>();
        public string[] relationships = Array.Empty<string>();
        public string portraitKey;
        public string portraitResourcePath;
        public string startingNodeId;
        public List<DialogueNode> dialogueNodes = new List<DialogueNode>();
    }

    [Serializable]
    public class DialogueNode
    {
        public string id;
        public string suspectId;
        public string statementId;
        public string speakerName;
        public string text;
        public string statementText;
        public string expression;
        public DialogueExpression expressionKind;
        public bool isConfrontable;
        public string contradictionId;
        public string[] requiredEvidenceIds = Array.Empty<string>();
        public string[] nextNodeIds = Array.Empty<string>();
        public List<DialogueChoice> choices = new List<DialogueChoice>();
    }

    [Serializable]
    public class DialogueChoice
    {
        public string id;
        public string label;
        public string nextNodeId;
        public string requiredEvidenceId;
        public string marksStatementFlag;
    }

    [Serializable]
    public class ContradictionData
    {
        public string id;
        public string statementId;
        public string suspectId;
        public string targetNodeId;
        public string conflictingEvidenceId;
        public string requiredEvidenceId;
        public string conflictingStatementId;
        public string title;
        public string explanation;
        public string rewardNextNodeId;
        public int pointsValue;
    }

    public enum DeductionRuleType
    {
        Suspect = 0,
        Motive = 1,
        Evidence = 2,
        Contradiction = 3,
        Timeline = 4,
        BoardLink = 5
    }

    [Serializable]
    public class TimelineEvent
    {
        public string id;
        public string title;
        public string description;
        public string timeLabel;
        public int chronologicalOrder;
        public int verifiedOrder;
        public string claimedTime;
        public string verifiedTime;
        public string requiredEvidenceId;
        public string requiredContradictionId;
        public string requiredBoardConnectionId;
        public string[] requiredEvidenceIds = Array.Empty<string>();

        public int ResolvedOrder()
        {
            return chronologicalOrder > 0 ? chronologicalOrder : verifiedOrder;
        }

        public string ResolvedTimeLabel()
        {
            if (!string.IsNullOrWhiteSpace(timeLabel)) return timeLabel;
            if (!string.IsNullOrWhiteSpace(verifiedTime)) return verifiedTime;
            return claimedTime;
        }
    }

    [Serializable]
    public class MotiveOption
    {
        public string id;
        public string label;
        public string description;
    }

    [Serializable]
    public class DeductionRule
    {
        public string id;
        public DeductionRuleType ruleType;
        public string targetId;
        public string description;
        public int pointsValue;
        public string requiredSuspectId;
        public string requiredMotiveId;
        public string[] requiredEvidenceIds = Array.Empty<string>();
        public string[] requiredContradictionIds = Array.Empty<string>();
        public string[] requiredTimelineEventIds = Array.Empty<string>();
        public int minimumScoreForFullClear = 100;
    }

    public enum BoardNodeType
    {
        Suspect = 0,
        Evidence = 1,
        Document = 2,
        Motive = 3,
        TimelineClue = 4
    }

    public enum BoardConnectionType
    {
        Relationship = 0,
        Motive = 1,
        EvidenceLink = 2,
        AlibiBreak = 3,
        TimelineLink = 4
    }

    [Serializable]
    public class BoardNodeData
    {
        public string id;
        public BoardNodeType nodeType;
        public string referenceId;
        public string title;
        public string subtitle;
        public float defaultX;
        public float defaultY;
        public string requiredEvidenceId;
        public string requiredContradictionId;
    }

    [Serializable]
    public class BoardConnectionRule
    {
        public string id;
        public string nodeAId;
        public string nodeBId;
        public BoardConnectionType connectionType;
        public string label;
        public string explanation;
        public int pointsValue;
    }

    [Serializable]
    public class CaseSolution
    {
        public string suspectId;
        public string culpritSuspectId;
        public string motiveId;
        public string correctMotiveId;
        public string motiveSummary;
        public string summaryExplanation;
        public string[] supportingEvidenceIds = Array.Empty<string>();
        public string[] requiredSupportingEvidenceIds = Array.Empty<string>();
        public string[] contradictionIds = Array.Empty<string>();
        public string[] requiredContradictionIds = Array.Empty<string>();
        public string[] timelineEventIdsInOrder = Array.Empty<string>();
        public string[] orderedTimelineEventIds = Array.Empty<string>();

        public string ResolvedCulpritId()
        {
            return First(culpritSuspectId, suspectId);
        }

        public string ResolvedMotiveId()
        {
            return First(correctMotiveId, motiveId);
        }

        public string ResolvedSummary()
        {
            return First(summaryExplanation, motiveSummary);
        }

        public string[] ResolvedSupportingEvidenceIds()
        {
            return NonEmpty(requiredSupportingEvidenceIds, supportingEvidenceIds);
        }

        public string[] ResolvedContradictionIds()
        {
            return NonEmpty(requiredContradictionIds, contradictionIds);
        }

        public string[] ResolvedTimelineOrder()
        {
            return NonEmpty(orderedTimelineEventIds, timelineEventIdsInOrder);
        }

        static string First(string preferred, string fallback)
        {
            return string.IsNullOrWhiteSpace(preferred) ? fallback : preferred;
        }

        static string[] NonEmpty(string[] preferred, string[] fallback)
        {
            if (preferred != null && preferred.Length > 0) return preferred;
            return fallback ?? Array.Empty<string>();
        }
    }
}
