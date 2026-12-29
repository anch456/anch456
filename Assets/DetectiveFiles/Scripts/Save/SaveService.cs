using System;
using System.IO;
using UnityEngine;

namespace DetectiveFiles.Save
{
    public interface ISaveStore
    {
        bool Exists(string key);
        string Read(string key);
        void Write(string key, string contents);
        void Delete(string key);
    }

    public sealed class FileSaveStore : ISaveStore
    {
        readonly string _root;

        public FileSaveStore(string root)
        {
            _root = root;
            Directory.CreateDirectory(_root);
        }

        public bool Exists(string key) => File.Exists(PathFor(key));

        public string Read(string key) => File.ReadAllText(PathFor(key));

        public void Write(string key, string contents)
        {
            var path = PathFor(key);
            var temp = path + ".tmp";
            File.WriteAllText(temp, contents);
            if (File.Exists(path))
                File.Delete(path);
            File.Move(temp, path);
        }

        public void Delete(string key)
        {
            var path = PathFor(key);
            if (File.Exists(path))
                File.Delete(path);
        }

        string PathFor(string key) => Path.Combine(_root, key);
    }

    public sealed class MemorySaveStore : ISaveStore
    {
        readonly System.Collections.Generic.Dictionary<string, string> _data =
            new System.Collections.Generic.Dictionary<string, string>();

        public bool Exists(string key) => _data.ContainsKey(key);
        public string Read(string key) => _data[key];
        public void Write(string key, string contents) => _data[key] = contents;
        public void Delete(string key) => _data.Remove(key);
    }

    public sealed class SaveService
    {
        public const int CurrentSchemaVersion = 1;
        public const string ProgressKey = "slot0.json";
        public const string SettingsKey = "settings.json";

        readonly ISaveStore _store;

        public SaveService(ISaveStore store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
        }

        public bool HasProgress => TryLoadProgress().found && !TryLoadProgress().corrupt;

        public SaveReadResult TryLoadProgress()
        {
            var result = new SaveReadResult();
            if (!_store.Exists(ProgressKey))
            {
                result.message = "No saved investigation.";
                return result;
            }

            try
            {
                var json = _store.Read(ProgressKey);
                var progress = JsonUtility.FromJson<PlayerProgress>(json);
                if (progress == null || progress.schemaVersion <= 0 || progress.schemaVersion > CurrentSchemaVersion)
                {
                    result.found = true;
                    result.corrupt = true;
                    result.message = "The saved investigation could not be read.";
                    return result;
                }

                Normalize(progress);
                result.found = true;
                result.progress = progress;
                result.message = "Saved investigation loaded.";
                return result;
            }
            catch (Exception)
            {
                result.found = true;
                result.corrupt = true;
                result.message = "The saved investigation could not be read.";
                return result;
            }
        }

        public void SaveProgress(PlayerProgress progress)
        {
            if (progress == null) throw new ArgumentNullException(nameof(progress));
            Normalize(progress);
            progress.schemaVersion = CurrentSchemaVersion;
            progress.updatedUtc = DateTime.UtcNow.ToString("o");
            _store.Write(ProgressKey, JsonUtility.ToJson(progress, true));
        }

        public void ClearProgress() => _store.Delete(ProgressKey);

        public static PlayerProgress ResetCaseProgress(PlayerProgress current)
        {
            var next = new PlayerProgress();
            if (current == null)
                return next;

            next.caseId = current.caseId;
            next.difficulty = current.difficulty;
            next.screen = AppScreen.Briefing;
            next.currentSceneId = "study";
            next.bestScore = current.bestScore;
            next.bestRating = current.bestRating;
            Normalize(next);
            return next;
        }

        public static void Normalize(PlayerProgress progress)
        {
            if (progress == null) return;
            progress.collectedEvidenceIds = progress.collectedEvidenceIds ?? Array.Empty<string>();
            progress.examinedHotspotIds = progress.examinedHotspotIds ?? Array.Empty<string>();
            progress.discoveredContradictionIds = progress.discoveredContradictionIds ?? Array.Empty<string>();
            progress.unlockedDialogueIds = progress.unlockedDialogueIds ?? Array.Empty<string>();
            progress.unlockedRecordIds = progress.unlockedRecordIds ?? Array.Empty<string>();
            progress.interrogatedSuspectIds = progress.interrogatedSuspectIds ?? Array.Empty<string>();
            progress.visitedDialogueNodeIds = progress.visitedDialogueNodeIds ?? Array.Empty<string>();
            progress.verifiedBoardConnectionIds = progress.verifiedBoardConnectionIds ?? Array.Empty<string>();
            progress.boardNodePositions = progress.boardNodePositions ?? Array.Empty<BoardNodePosition>();
            progress.playerTimelineOrder = progress.playerTimelineOrder ?? Array.Empty<string>();
            progress.selectedSupportingEvidenceIds = progress.selectedSupportingEvidenceIds ?? Array.Empty<string>();
            if (progress.wrongConfrontationCount < 0)
                progress.wrongConfrontationCount = 0;
            if (progress.wrongBoardLinkCount < 0)
                progress.wrongBoardLinkCount = 0;
            if (progress.wrongTimelineAttemptCount < 0)
                progress.wrongTimelineAttemptCount = 0;
            if (progress.wrongDeductionAttemptCount < 0)
                progress.wrongDeductionAttemptCount = 0;
            if (progress.bestScore < 0)
                progress.bestScore = 0;
            if (progress.hintsUsedCount < 0)
                progress.hintsUsedCount = 0;
        }

        public GameSettings LoadSettings()
        {
            if (!_store.Exists(SettingsKey))
                return new GameSettings();

            try
            {
                var settings = JsonUtility.FromJson<GameSettings>(_store.Read(SettingsKey));
                return NormalizeSettings(settings ?? new GameSettings());
            }
            catch (Exception)
            {
                return new GameSettings();
            }
        }

        public void SaveSettings(GameSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            NormalizeSettings(settings);
            _store.Write(SettingsKey, JsonUtility.ToJson(settings, true));
        }

        public static GameSettings NormalizeSettings(GameSettings settings)
        {
            if (settings == null)
                return new GameSettings();

            if (settings.schemaVersion < GameSettings.CurrentSchemaVersion)
            {
                settings.ambientVolume = settings.musicVolume;
                settings.schemaVersion = GameSettings.CurrentSchemaVersion;
            }

            settings.ambientVolume = Mathf.Clamp01(settings.ambientVolume);
            settings.sfxVolume = Mathf.Clamp01(settings.sfxVolume);
            settings.musicVolume = settings.ambientVolume;
            settings.textScale = Mathf.Clamp(settings.textScale, 0.85f, 1.35f);
            return settings;
        }
    }
}
