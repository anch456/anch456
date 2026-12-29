using System;
using DetectiveFiles.Data;

namespace DetectiveFiles.Save
{
    public enum AppScreen
    {
        Title = 0,
        MainMenu = 1,
        CaseFiles = 2,
        Briefing = 3,
        InvestigationHub = 4,
        Settings = 5,
        Location = 6,
        Inspect = 7,
        Inventory = 8,
        Device = 9,
        Forensic = 10,
        Suspects = 11,
        Interrogation = 12,
        Board = 13,
        Timeline = 14,
        Deduction = 15
    }

    [Serializable]
    public class PlayerProgress
    {
        public int schemaVersion = SaveService.CurrentSchemaVersion;
        public string caseId;
        public AppScreen screen = AppScreen.MainMenu;
        public DifficultyLevel difficulty = DifficultyLevel.Detective;
        public string currentSceneId;
        public string currentHotspotId;
        public string currentDeviceId;
        public string currentDeviceApp;
        public string currentRecordId;
        public string currentSuspectId;
        public string currentDialogueNodeId;
        public string[] collectedEvidenceIds = Array.Empty<string>();
        public string[] examinedHotspotIds = Array.Empty<string>();
        public string[] discoveredContradictionIds = Array.Empty<string>();
        public string[] unlockedDialogueIds = Array.Empty<string>();
        public string[] unlockedRecordIds = Array.Empty<string>();
        public string[] interrogatedSuspectIds = Array.Empty<string>();
        public string[] visitedDialogueNodeIds = Array.Empty<string>();
        public int wrongConfrontationCount;
        public string[] verifiedBoardConnectionIds = Array.Empty<string>();
        public BoardNodePosition[] boardNodePositions = Array.Empty<BoardNodePosition>();
        public int wrongBoardLinkCount;
        public string[] playerTimelineOrder = Array.Empty<string>();
        public bool isTimelineVerified;
        public int wrongTimelineAttemptCount;
        public int wrongDeductionAttemptCount;
        public string selectedCulpritId;
        public string selectedMotiveId;
        public string[] selectedSupportingEvidenceIds = Array.Empty<string>();
        public bool isCaseSolved;
        public int bestScore;
        public string bestRating;
        public int hintsUsedCount;
        public string updatedUtc;
    }

    [Serializable]
    public class BoardNodePosition
    {
        public string nodeId;
        public float x;
        public float y;
    }

    [Serializable]
    public class GameSettings
    {
        public const int CurrentSchemaVersion = 2;

        public int schemaVersion = CurrentSchemaVersion;
        public float musicVolume = 0.35f;
        public float ambientVolume = 0.35f;
        public float sfxVolume = 0.7f;
        public float textScale = 1f;
        public bool reducedMotion;
        public bool isMuted;
        public DifficultyLevel difficulty = DifficultyLevel.Detective;
    }

    [Serializable]
    public class SaveReadResult
    {
        public bool found;
        public bool corrupt;
        public string message;
        public PlayerProgress progress;
    }
}
