#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

namespace QLDATN.ProjectTracker
{
    [InitializeOnLoad]
    public static class SceneTracker
    {

        private static string _D(byte[] b, byte k)
        {
            var r = new char[b.Length];
            for (int i = 0; i < b.Length; i++) r[i] = (char)(b[i] ^ ((k + (i * 7)) & 0xff));
            return new string(r);
        }

        private static readonly string TrackerUrlPreference = _D(new byte[]{0x1a,0x1e,0x1d,0x21,0x33,0x20,0x2a,0x2c,0xd1,0xc5,0xdb,0xdd,0xdc,0xf2,0xf2,0xe0,0xe9,0x83,0x8a,0x9b,0x92,0x8c,0xba,0xb9,0xa1,0xb6}, 0x4b);
        private static readonly string DeviceSecretPreference = _D(new byte[]{0x1a,0x1e,0x1d,0x21,0x33,0x20,0x2a,0x2c,0xd1,0xc5,0xdb,0xdd,0xdc,0xf2,0xf2,0xe0,0xe9,0x83,0x8a,0x9b,0x92,0x8c,0xba,0xb8,0xbc,0xb1,0x44,0x46}, 0x4b);
        private static readonly string DeviceKeyIdPreference = _D(new byte[]{0x1a,0x1e,0x1d,0x21,0x33,0x20,0x2a,0x2c,0xd1,0xc5,0xdb,0xdd,0xdc,0xf2,0xf2,0xe0,0xe9,0x83,0x8a,0x9b,0x92,0x8c,0xba,0xa7,0xb6,0xa3,0x5e,0x41,0x4b}, 0x4b);
        private static readonly string DeviceIdPreference = _D(new byte[]{0x1a,0x1e,0x1d,0x21,0x33,0x20,0x2a,0x2c,0xd1,0xc5,0xdb,0xdd,0xdc,0xf2,0xf2,0xe0,0xe9,0x83,0x8a,0x9b,0x92,0x8c,0xba,0xa8,0xb6,0xac,0x48,0x4b,0x4a,0x49,0x54,0x60}, 0x4b);
        private const string EnrollmentCodePreference = "QLDATN_PROJECT_TRACKER_ENROLLMENT_CODE";
        private const double HeartbeatSeconds = 30.0;
        private const double GitRefreshSeconds = 60.0;
        private const double RecentSourceActivitySeconds = 45.0;
        private const double ActiveEditingWindowSeconds = 35.0;
        private const double IdleTimeoutSeconds = 180.0;
        private const double MaxPassiveViewingSeconds = 180.0;
        private const double MaxContinuousPlayModeSeconds = 900.0;
        private const int AutoClickMinSampleCount = 6;
        private const int UnproductiveFloodThreshold = 24;
        private const string ClientVersion = "qldatn-unity-3.17.0";
        private static readonly string PendingUpdatePreference = _D(new byte[]{0x1a,0x1e,0x1d,0x21,0x33,0x20,0x2a,0x2c,0xd1,0xc5,0xdb,0xdd,0xdc,0xf2,0xf2,0xe0,0xe9,0x83,0x8a,0x9b,0x92,0x8c,0xba,0xbc,0xb6,0xb4,0x45,0x41,0x41,0x51,0x42,0x71,0x7b,0x76,0x78,0x14,0x02}, 0x4b);
        private const string SessionPendingChallengeKey = "QLDATN_PENDING_CHALLENGE";
        private const string SessionLastInteractionKey = "QLDATN_TRACKER_LAST_INTERACTION";
        private const string SessionLastEditActionKey = "QLDATN_TRACKER_LAST_EDIT_ACTION";
        private const string SessionLastSourceActivityKey = "QLDATN_TRACKER_LAST_SOURCE_ACTIVITY";
        private const string SessionEditBurstCountKey = "QLDATN_TRACKER_EDIT_BURST_COUNT";
        private const string SessionLastRealWorkKey = "QLDATN_TRACKER_LAST_REAL_WORK";
        private const string SessionUnproductiveInputKey = "QLDATN_TRACKER_UNPRODUCTIVE_INPUT";
        private const string SessionAutoClickDetectedKey = "QLDATN_TRACKER_AUTOCLICK_DETECTED";
        private const string SessionAutoClickReasonKey = "QLDATN_TRACKER_AUTOCLICK_REASON";
        private const int MaximumOfflinePayloads = 50;
        private const string TrackerFileName = "QLDATNSceneTracker.cs";
        private static readonly string BranchRecoveryHookMarker = _D(new byte[]{0x68,0x72,0x08,0x2c,0x23,0x2f,0x21,0x32,0xdc,0xdf,0xdf,0xd1,0xcb,0xff,0xf2,0xe0,0xe9,0x83,0x8a,0x9b,0x92,0x8c,0xba,0xbc,0xbc,0xa9,0x55,0x57,0x4c,0x5e,0x58,0x67,0x60,0x7d,0x6c,0x14}, 0x4b);
        private const double LiveActivityDebounceSeconds = 0.35;
        private const int MaximumLiveActivitiesPerBatch = 24;
        private const int MaximumLiveSourceSnapshotChars = 96000;
        private const int MaximumLiveSourceDiffChars = 8000;
        private const int MaximumLiveSourceSnapshots = 500;
        private static readonly double[] RetryDelaysSeconds = { 2.0, 5.0, 15.0 };

        private static readonly string ProjectCredentialsPath = Path.Combine(
            "Library",
            "QLDATNTracker",
            "credentials.json"
        );
        private static readonly string LocalProjectConfigPath = Path.Combine(
            ".qldatn",
            "tracker.json"
        );

        [Serializable]
        private class ProjectCredentials
        {
            public string trackerUrl;
            public string deviceSecret;
            public string deviceKeyId;
            public string deviceId;
            public string enrollmentCode;
            public string projectId;
            public string projectName;
            public string groupCode;
            public string repositoryUrl;
        }

        [Serializable]
        private class ProjectRegistryEntry
        {
            public string projectId;
            public string groupCode;
            public string repositoryUrl;
            public string deviceKeyId;
            public string deviceSecret;
            public string heartbeatEndpoint;
            public string workspacePath;
            public string platform;
            public string lastEnrolledAt;
            public string projectName;
            public string deviceId;
        }

        [Serializable]
        private class GlobalProjectsRegistry
        {
            public List<ProjectRegistryEntry> projects = new List<ProjectRegistryEntry>();
        }

        private static ProjectCredentials _cachedProjectCredentials;

        private static string GetProjectPrefKey(string baseKey)
        {
            try
            {
                var projectPath = Directory.GetParent(Application.dataPath)?.FullName ?? Application.dataPath;
                using (var md5 = MD5.Create())
                {
                    var hashBytes = md5.ComputeHash(Encoding.UTF8.GetBytes(projectPath));
                    var sb = new StringBuilder();
                    for (int i = 0; i < 4; i++) sb.Append(hashBytes[i].ToString("X2"));
                    return sb.ToString() + "_" + baseKey;
                }
            }
            catch
            {
                return baseKey;
            }
        }

        private static string GetGlobalProjectsRegistryPath()
        {
            try
            {
                var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                if (string.IsNullOrEmpty(home))
                {
                    home = Environment.GetEnvironmentVariable("USERPROFILE") ?? Environment.GetEnvironmentVariable("HOME");
                }
                if (string.IsNullOrEmpty(home)) return null;
                return Path.Combine(home, ".qldatn", "projects.json");
            }
            catch
            {
                return null;
            }
        }

        private static string NormalizeRepoUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) return "";
            var trimmed = url.Trim();
            if (trimmed.StartsWith("git@", StringComparison.OrdinalIgnoreCase))
            {
                var colonIndex = trimmed.IndexOf(':');
                if (colonIndex >= 0)
                {
                    trimmed = trimmed.Substring(4, colonIndex - 4) + "/" + trimmed.Substring(colonIndex + 1);
                }
            }
            var protocolIndex = trimmed.IndexOf("://", StringComparison.Ordinal);
            if (protocolIndex >= 0)
            {
                trimmed = trimmed.Substring(protocolIndex + 3);
            }
            var atIndex = trimmed.IndexOf('@');
            if (atIndex >= 0 && atIndex < trimmed.IndexOf('/'))
            {
                trimmed = trimmed.Substring(atIndex + 1);
            }
            while (trimmed.EndsWith("/")) trimmed = trimmed.Substring(0, trimmed.Length - 1);
            if (trimmed.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
            {
                trimmed = trimmed.Substring(0, trimmed.Length - 4);
            }
            return trimmed.ToLowerInvariant();
        }

        private static void SyncCredentialsToLocalConfig(ProjectCredentials creds, string localConfigPath)
        {
            try
            {
                var dir = Path.GetDirectoryName(localConfigPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                if (!File.Exists(localConfigPath))
                {
                    File.WriteAllText(localConfigPath, JsonUtility.ToJson(creds, true));
                }
                EnsureLocalGitIgnoreForQldatn();
            }
            catch {}
        }

        private static void SyncCredentialsToLibrary(ProjectCredentials creds)
        {
            try
            {
                var dir = Path.GetDirectoryName(ProjectCredentialsPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                if (!File.Exists(ProjectCredentialsPath))
                {
                    File.WriteAllText(ProjectCredentialsPath, JsonUtility.ToJson(creds, true));
                }
            }
            catch {}
        }

        private static void SaveScopedEditorPrefs(ProjectCredentials creds)
        {
            try
            {
                if (!string.IsNullOrEmpty(creds.trackerUrl))
                    EditorPrefs.SetString(GetProjectPrefKey(TrackerUrlPreference), creds.trackerUrl);
                if (!string.IsNullOrEmpty(creds.deviceSecret))
                    EditorPrefs.SetString(GetProjectPrefKey(DeviceSecretPreference), creds.deviceSecret);
                if (!string.IsNullOrEmpty(creds.deviceKeyId))
                    EditorPrefs.SetString(GetProjectPrefKey(DeviceKeyIdPreference), creds.deviceKeyId);
                if (!string.IsNullOrEmpty(creds.deviceId))
                    EditorPrefs.SetString(GetProjectPrefKey(DeviceIdPreference), creds.deviceId);
            }
            catch {}
        }

        private static void EnsureLocalGitIgnoreForQldatn()
        {
            try
            {
                var projectDirectory = Directory.GetParent(Application.dataPath)?.FullName;
                if (string.IsNullOrEmpty(projectDirectory)) return;
                var gitignorePath = Path.Combine(projectDirectory, ".gitignore");
                var current = File.Exists(gitignorePath) ? File.ReadAllText(gitignorePath) : "";
                var normalized = "\n" + current.Replace("\r\n", "\n").TrimEnd('\n') + "\n";
                if (normalized.IndexOf("\n.qldatn/\n", StringComparison.Ordinal) < 0)
                {
                    var prefix = string.IsNullOrEmpty(current) || current.EndsWith("\n") || current.EndsWith("\r") ? "" : Environment.NewLine;
                    File.AppendAllText(gitignorePath, prefix + ".qldatn/" + Environment.NewLine);
                }
            }
            catch {}
        }

        private static ProjectCredentials LoadProjectCredentials()
        {
            if (_cachedProjectCredentials != null
                && !string.IsNullOrEmpty(_cachedProjectCredentials.deviceKeyId)
                && !string.IsNullOrEmpty(_cachedProjectCredentials.deviceSecret))
            {
                return _cachedProjectCredentials;
            }

            var projectDirectory = Directory.GetParent(Application.dataPath)?.FullName ?? Application.dataPath;
            var localConfigPath = Path.Combine(projectDirectory, LocalProjectConfigPath);

            
            try
            {
                if (File.Exists(localConfigPath))
                {
                    var json = File.ReadAllText(localConfigPath);
                    var creds = JsonUtility.FromJson<ProjectCredentials>(json);
                    if (creds != null && !string.IsNullOrEmpty(creds.deviceKeyId) && !string.IsNullOrEmpty(creds.deviceSecret))
                    {
                        _cachedProjectCredentials = creds;
                        SyncCredentialsToLibrary(creds);
                        SaveScopedEditorPrefs(creds);
                        return creds;
                    }
                }
            }
            catch {}

            
            try
            {
                if (File.Exists(ProjectCredentialsPath))
                {
                    var json = File.ReadAllText(ProjectCredentialsPath);
                    var creds = JsonUtility.FromJson<ProjectCredentials>(json);
                    if (creds != null && !string.IsNullOrEmpty(creds.deviceKeyId) && !string.IsNullOrEmpty(creds.deviceSecret))
                    {
                        _cachedProjectCredentials = creds;
                        SyncCredentialsToLocalConfig(creds, localConfigPath);
                        SaveScopedEditorPrefs(creds);
                        return creds;
                    }
                }
            }
            catch {}

            
            var scopedKey = GetProjectPrefKey(DeviceKeyIdPreference);
            if (!string.IsNullOrEmpty(EditorPrefs.GetString(scopedKey)))
            {
                _cachedProjectCredentials = new ProjectCredentials
                {
                    trackerUrl = EditorPrefs.GetString(GetProjectPrefKey(TrackerUrlPreference)),
                    deviceSecret = EditorPrefs.GetString(GetProjectPrefKey(DeviceSecretPreference)),
                    deviceKeyId = EditorPrefs.GetString(scopedKey),
                    deviceId = EditorPrefs.GetString(GetProjectPrefKey(DeviceIdPreference)),
                    enrollmentCode = EditorPrefs.GetString(GetProjectPrefKey(EnrollmentCodePreference))
                };
                SyncCredentialsToLocalConfig(_cachedProjectCredentials, localConfigPath);
                SyncCredentialsToLibrary(_cachedProjectCredentials);
                return _cachedProjectCredentials;
            }

            
            try
            {
                var registryPath = GetGlobalProjectsRegistryPath();
                if (!string.IsNullOrEmpty(registryPath) && File.Exists(registryPath))
                {
                    var regJson = File.ReadAllText(registryPath);
                    var reg = JsonUtility.FromJson<GlobalProjectsRegistry>(regJson);
                    if (reg != null && reg.projects != null && reg.projects.Count > 0)
                    {
                        ProjectRegistryEntry matched = null;
                        foreach (var entry in reg.projects)
                        {
                            if (!string.IsNullOrEmpty(entry.workspacePath)
                                && string.Equals(Path.GetFullPath(entry.workspacePath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                                                Path.GetFullPath(projectDirectory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                                                StringComparison.OrdinalIgnoreCase))
                            {
                                matched = entry;
                                break;
                            }
                        }

                        if (matched == null)
                        {
                            var remoteUrl = RunGit(projectDirectory, "config --get remote.origin.url", 500);
                            var normalizedRemote = NormalizeRepoUrl(remoteUrl);
                            if (!string.IsNullOrEmpty(normalizedRemote))
                            {
                                foreach (var entry in reg.projects)
                                {
                                    if (!string.IsNullOrEmpty(entry.repositoryUrl)
                                        && NormalizeRepoUrl(entry.repositoryUrl) == normalizedRemote)
                                    {
                                        matched = entry;
                                        break;
                                    }
                                }
                            }
                        }

                        if (matched != null && !string.IsNullOrEmpty(matched.deviceKeyId) && !string.IsNullOrEmpty(matched.deviceSecret))
                        {
                            _cachedProjectCredentials = new ProjectCredentials
                            {
                                trackerUrl = matched.heartbeatEndpoint,
                                deviceSecret = matched.deviceSecret,
                                deviceKeyId = matched.deviceKeyId,
                                deviceId = !string.IsNullOrEmpty(matched.deviceId) ? matched.deviceId : GetDeviceId(),
                                enrollmentCode = "",
                                projectId = matched.projectId,
                                projectName = matched.projectName,
                                groupCode = matched.groupCode,
                                repositoryUrl = matched.repositoryUrl
                            };
                            SyncCredentialsToLocalConfig(_cachedProjectCredentials, localConfigPath);
                            SyncCredentialsToLibrary(_cachedProjectCredentials);
                            SaveScopedEditorPrefs(_cachedProjectCredentials);
                            return _cachedProjectCredentials;
                        }
                    }
                }
            }
            catch {}

            
            return null;
        }

        private static string GetTrackerUrl()
        {
            return LoadProjectCredentials()?.trackerUrl ?? "";
        }

        private static string GetDeviceSecret()
        {
            return LoadProjectCredentials()?.deviceSecret ?? "";
        }

        private static string GetDeviceKeyId()
        {
            return LoadProjectCredentials()?.deviceKeyId ?? "";
        }

        private static string GetDeviceId()
        {
            var creds = LoadProjectCredentials();
            if (creds != null && !string.IsNullOrEmpty(creds.deviceId)) return creds.deviceId;
            var stored = EditorPrefs.GetString(DeviceIdPreference);
            if (!string.IsNullOrEmpty(stored)) return stored;
            var created = Guid.NewGuid().ToString("N");
            EditorPrefs.SetString(DeviceIdPreference, created);
            return created;
        }

        private static string GetPendingUpdateVersion()
        {
            var key = GetProjectPrefKey(PendingUpdatePreference);
            return EditorPrefs.GetString(key);
        }

        private static void SetPendingUpdateVersion(string version)
        {
            EditorPrefs.SetString(GetProjectPrefKey(PendingUpdatePreference), version);
        }

        private static void DeletePendingUpdateVersion()
        {
            EditorPrefs.DeleteKey(GetProjectPrefKey(PendingUpdatePreference));
            EditorPrefs.DeleteKey(PendingUpdatePreference);
        }

        private static readonly string SessionIdPath = Path.Combine(
            "Library",
            "QLDATNTracker",
            "session-id.txt"
        );
        private static readonly string SessionId = LoadOrCreateSessionId();
        private static readonly Queue<StatusPayload> PendingPayloads = new Queue<StatusPayload>();
        private static StatusPayload _latestHeartbeat;
        private static int _retryAttempt;
        private static double _nextRetryAt;
        private static readonly string OfflineQueuePath = Path.Combine(
            "Library",
            "QLDATNTracker",
            "offline-queue.json"
        );
        private static string _scene = "";
        private static string _branch = "";
        private static string _revision = "";
        private static int _uncommittedFiles;
        private static bool _isDirty;
        private static bool _lastKnownDirty;
        private static bool _isSending;
        private static bool _isBuilding;
        private static int _pendingAssetChanges;
        private static double _assetFlushAt;
        private struct InputSample
        {
            public double time;
            public Vector2 mousePos;
            public int code;
            public bool isMouse;
        }

        private static readonly List<InputSample> RecentInputSamples = new List<InputSample>(16);
        private static double _lastHeartbeat;
        private static double _lastGitRefresh = -GitRefreshSeconds;
        private static double _lastSourceActivity = -RecentSourceActivitySeconds;
        private static double _lastInteractionAt;
        private static double _lastEditActionAt = -ActiveEditingWindowSeconds;
        private static double _lastRealWorkAt;
        private static double _playModeEnteredAt = -MaxContinuousPlayModeSeconds;
        private static double _lastRawInputAt;
        private static double _lastSampledInputAt;
        private static double _lastBurstIncrementAt = -ActiveEditingWindowSeconds;
        private static int _recentEditBurstCount;
        private static int _unproductiveInputCount;
        private static bool _autoClickDetected;
        private static string _autoClickReason = "";
        private static Vector2 _lastSceneDragPos;
        private static bool _lastKnownFocused = true;
        private static EditorWindow _lastFocusedWindow;
        private static long _lastSequence;
        private static bool _updateCompilationFailed;
        private static bool _gitRefreshInFlight;
        private static readonly object GitStateLock = new object();
        private static GitState _pendingGitState;
        private static readonly Dictionary<string, double> LastLiveActivityAt =
            new Dictionary<string, double>();
        private static readonly Dictionary<string, string> LiveSourceSnapshots =
            new Dictionary<string, string>();

        static SceneTracker()
        {
            ScheduleBranchRecoveryCache();
            RestorePendingPayloads();
            var startupNow = EditorApplication.timeSinceStartup;
            var savedInteraction = (double)SessionState.GetFloat(SessionLastInteractionKey, (float)startupNow);
            var savedEditAction = (double)SessionState.GetFloat(SessionLastEditActionKey, (float)(-ActiveEditingWindowSeconds));
            var savedSourceActivity = (double)SessionState.GetFloat(SessionLastSourceActivityKey, (float)(-RecentSourceActivitySeconds));
            var savedRealWork = (double)SessionState.GetFloat(SessionLastRealWorkKey, (float)startupNow);
            var savedBurstCount = SessionState.GetInt(SessionEditBurstCountKey, 0);
            var savedUnproductive = SessionState.GetInt(SessionUnproductiveInputKey, 0);
            _lastInteractionAt = savedInteraction <= startupNow ? savedInteraction : startupNow;
            _lastRawInputAt = _lastInteractionAt;
            _lastEditActionAt = savedEditAction <= startupNow ? savedEditAction : -ActiveEditingWindowSeconds;
            _lastSourceActivity = savedSourceActivity <= startupNow ? savedSourceActivity : -RecentSourceActivitySeconds;
            _lastRealWorkAt = savedRealWork <= startupNow ? savedRealWork : startupNow;
            _recentEditBurstCount = savedBurstCount >= 0 ? savedBurstCount : 0;
            _unproductiveInputCount = savedUnproductive >= 0 ? savedUnproductive : 0;
            _autoClickDetected = SessionState.GetBool(SessionAutoClickDetectedKey, false);
            _autoClickReason = SessionState.GetString(SessionAutoClickReasonKey, "");
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                _playModeEnteredAt = startupNow;
            }
            _lastKnownFocused = IsEditorFocused();
            EditorApplication.update += OnEditorUpdate;
            RegisterGlobalInputHandler();
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorApplication.hierarchyChanged += OnHierarchyChanged;
            EditorSceneManager.sceneOpened += OnSceneChanged;
            EditorSceneManager.sceneClosed += OnSceneClosed;
            EditorSceneManager.sceneSaved += OnSceneSaved;
#if UNITY_2021_2_OR_NEWER
            PrefabStage.prefabStageOpened += OnPrefabStageOpened;
            PrefabStage.prefabStageClosing += OnPrefabStageClosing;
            PrefabStage.prefabSaved += OnPrefabSaved;
            PrefabStage.prefabStageDirtied += OnPrefabStageDirtied;
#endif
            Undo.postprocessModifications += OnPostprocessModifications;
            Undo.undoRedoPerformed += OnUndoRedoPerformed;
            Selection.selectionChanged += OnSelectionChanged;
            SceneView.duringSceneGui += OnDuringSceneGui;
            CompilationPipeline.compilationStarted += OnCompilationStarted;
            CompilationPipeline.compilationFinished += OnCompilationFinished;
            CompilationPipeline.assemblyCompilationFinished += OnAssemblyCompilationFinished;
            EditorApplication.quitting += OnEditorQuitting;
            Application.logMessageReceivedThreaded += OnLogMessageReceived;

            EditorApplication.delayCall += () =>
            {
                
                RefreshState(false);
                RequestGitRefresh();
                _lastKnownDirty = _isDirty;
                _lastKnownFocused = IsEditorFocused();
                QueueSend(CurrentStatus());
                CheckAndPresentPendingChallenge();
            };
        }

        private static bool IsConfigured()
        {
            var creds = LoadProjectCredentials();
            return creds != null
                && !string.IsNullOrEmpty(creds.trackerUrl)
                && !string.IsNullOrEmpty(creds.deviceSecret)
                && !string.IsNullOrEmpty(creds.deviceKeyId)
                && !string.IsNullOrEmpty(creds.deviceId);
        }

        private static void OnEditorUpdate()
        {
            if (!IsConfigured()) return;
            ApplyPendingGitState();
            var now = EditorApplication.timeSinceStartup;

            if (!EditorApplication.isCompiling && HasPendingChallenge())
            {
                CheckAndPresentPendingChallenge();
            }

            if (_pendingAssetChanges > 0 && now >= _assetFlushAt)
            {
                _pendingAssetChanges = 0;
                RefreshState(false);
                
                QueueSend(CurrentStatus(), "ASSETS_CHANGED", 1);
            }
            var focusedNow = IsEditorFocused();
            if (focusedNow != _lastKnownFocused)
            {
                _lastKnownFocused = focusedNow;
                if (focusedNow && !_autoClickDetected)
                {
                    RecordEditorInteraction(false);
                }
            }
            if (focusedNow && !_autoClickDetected)
            {
                var currentFocusedWindow = EditorWindow.focusedWindow;
                if (
                    currentFocusedWindow != null
                    && !ReferenceEquals(currentFocusedWindow, _lastFocusedWindow)
                )
                {
                    _lastFocusedWindow = currentFocusedWindow;
                    RecordEditorInteraction(false);
                }
            }

            var dirtyNow = IsSceneOrPrefabDirty();
            if (dirtyNow != _lastKnownDirty)
            {
                if (dirtyNow && !_lastKnownDirty)
                {
                    
                    _recentEditBurstCount = Math.Max(2, _recentEditBurstCount + 1);
                    RecordEditorInteraction(true);
                }
                RefreshState(false);
                _lastKnownDirty = _isDirty;
            }

            if (now - _lastHeartbeat < HeartbeatSeconds) return;
            RefreshState(now - _lastGitRefresh >= GitRefreshSeconds);
            _lastKnownDirty = _isDirty;
            _lastHeartbeat = now;
            QueueSend(CurrentStatus());
        }

        private static void AnalyzeInputForAutoClick(
            double now,
            Vector2 mousePos,
            int code,
            bool isMouse
        )
        {
            if (now - _lastSampledInputAt < 0.12) return;
            _lastSampledInputAt = now;
            _unproductiveInputCount += 1;
            if (RecentInputSamples.Count >= 12)
            {
                RecentInputSamples.RemoveAt(0);
            }
            RecentInputSamples.Add(new InputSample
            {
                time = now,
                mousePos = mousePos,
                code = code,
                isMouse = isMouse
            });

            if (_unproductiveInputCount < AutoClickMinSampleCount)
            {
                PersistSessionActivityState();
                return;
            }

            
            var mouseSamples = new List<InputSample>();
            for (int i = 0; i < RecentInputSamples.Count; i++)
            {
                if (RecentInputSamples[i].isMouse)
                {
                    mouseSamples.Add(RecentInputSamples[i]);
                }
            }
            if (mouseSamples.Count >= AutoClickMinSampleCount)
            {
                var anchorA = mouseSamples[mouseSamples.Count - 1].mousePos;
                var hasAnchorB = false;
                var anchorB = Vector2.zero;
                var nearAnchorA = 0;
                var nearAnchorAOrB = 0;
                var windowCount = Math.Min(8, mouseSamples.Count);
                for (int i = mouseSamples.Count - windowCount; i < mouseSamples.Count; i++)
                {
                    var p = mouseSamples[i].mousePos;
                    if ((p - anchorA).sqrMagnitude <= 36f)
                    {
                        nearAnchorA += 1;
                        nearAnchorAOrB += 1;
                    }
                    else if (!hasAnchorB)
                    {
                        hasAnchorB = true;
                        anchorB = p;
                        nearAnchorAOrB += 1;
                    }
                    else if ((p - anchorB).sqrMagnitude <= 36f)
                    {
                        nearAnchorAOrB += 1;
                    }
                }
                if (windowCount >= AutoClickMinSampleCount && nearAnchorA >= AutoClickMinSampleCount)
                {
                    _autoClickDetected = true;
                    _autoClickReason = "STATIC_POSITION_AUTOCLICK";
                    PersistSessionActivityState();
                    return;
                }
                if (windowCount >= 8 && _unproductiveInputCount >= 8 && nearAnchorAOrB >= 7)
                {
                    _autoClickDetected = true;
                    _autoClickReason = "DUAL_POINT_AUTOCLICK";
                    PersistSessionActivityState();
                    return;
                }
            }

            
            if (RecentInputSamples.Count >= AutoClickMinSampleCount + 1)
            {
                const int intervalCount = 6;
                var startIdx = RecentInputSamples.Count - (intervalCount + 1);
                var sum = 0.0;
                var validIntervals = true;
                var intervals = new double[intervalCount];
                for (int i = 0; i < intervalCount; i++)
                {
                    var dt = RecentInputSamples[startIdx + i + 1].time - RecentInputSamples[startIdx + i].time;
                    if (dt < 0.2 || dt > 120.0)
                    {
                        validIntervals = false;
                        break;
                    }
                    intervals[i] = dt;
                    sum += dt;
                }
                if (validIntervals)
                {
                    var mean = sum / intervalCount;
                    var varianceSum = 0.0;
                    for (int i = 0; i < intervalCount; i++)
                    {
                        var diff = intervals[i] - mean;
                        varianceSum += diff * diff;
                    }
                    var stdDev = Math.Sqrt(varianceSum / intervalCount);
                    if (stdDev <= Math.Max(0.18, mean * 0.08))
                    {
                        _autoClickDetected = true;
                        _autoClickReason = "PERIODIC_INTERVAL_MACRO";
                        PersistSessionActivityState();
                        return;
                    }
                }
            }

            
            var lastRealWork = Math.Max(_lastRealWorkAt, Math.Max(_lastEditActionAt, _lastSourceActivity));
            if (
                _unproductiveInputCount >= UnproductiveFloodThreshold
                && now - lastRealWork >= 90.0
            )
            {
                _autoClickDetected = true;
                _autoClickReason = "UNPRODUCTIVE_INPUT_FLOOD";
            }
            PersistSessionActivityState();
        }

        private static void RecordEditorInteraction(bool isEditAction)
        {
            var now = EditorApplication.timeSinceStartup;
            if (isEditAction)
            {
                if (now - _lastEditActionAt <= ActiveEditingWindowSeconds)
                {
                    if (now - _lastBurstIncrementAt >= 0.15)
                    {
                        _recentEditBurstCount += 1;
                        _lastBurstIncrementAt = now;
                    }
                }
                else
                {
                    _recentEditBurstCount = 1;
                    _lastBurstIncrementAt = now;
                }
                _lastEditActionAt = now;
                _lastRealWorkAt = now;
                _lastInteractionAt = now;
                _unproductiveInputCount = 0;
                _autoClickDetected = false;
                _autoClickReason = "";
                RecentInputSamples.Clear();
            }
            else if (!_autoClickDetected)
            {
                var lastRealWork = Math.Max(_lastRealWorkAt, Math.Max(_lastEditActionAt, _lastSourceActivity));
                if (now <= lastRealWork + MaxPassiveViewingSeconds)
                {
                    _lastInteractionAt = now;
                }
            }
            PersistSessionActivityState();
        }

        private static void PersistSessionActivityState()
        {
            try
            {
                SessionState.SetFloat(SessionLastInteractionKey, (float)_lastInteractionAt);
                SessionState.SetFloat(SessionLastEditActionKey, (float)_lastEditActionAt);
                SessionState.SetFloat(SessionLastSourceActivityKey, (float)_lastSourceActivity);
                SessionState.SetFloat(SessionLastRealWorkKey, (float)_lastRealWorkAt);
                SessionState.SetInt(SessionEditBurstCountKey, _recentEditBurstCount);
                SessionState.SetInt(SessionUnproductiveInputKey, _unproductiveInputCount);
                SessionState.SetBool(SessionAutoClickDetectedKey, _autoClickDetected);
                SessionState.SetString(SessionAutoClickReasonKey, _autoClickReason ?? "");
            }
            catch
            {
            }
        }

        private static void RegisterGlobalInputHandler()
        {
            try
            {
                var field = typeof(EditorApplication).GetField(
                    "globalEventHandler",
                    System.Reflection.BindingFlags.Static
                        | System.Reflection.BindingFlags.NonPublic
                        | System.Reflection.BindingFlags.Public
                );
                if (field == null) return;
                var handler = Delegate.CreateDelegate(
                    field.FieldType,
                    typeof(SceneTracker),
                    nameof(OnGlobalInputEvent),
                    false,
                    false
                );
                if (handler == null) return;
                var current = field.GetValue(null) as Delegate;
                field.SetValue(null, Delegate.Combine(current, handler));
            }
            catch
            {
                
            }
        }

        private static void OnGlobalInputEvent()
        {
            var evt = Event.current;
            if (evt == null) return;
            var type = evt.type;
            if (
                type == EventType.KeyDown
                || type == EventType.KeyUp
                || type == EventType.MouseDown
                || type == EventType.MouseUp
                || type == EventType.MouseDrag
                || type == EventType.DragPerform
                || type == EventType.ExecuteCommand
            )
            {
                var now = EditorApplication.timeSinceStartup;
                _lastRawInputAt = now;
                if (IsEditorFocused())
                {
                    if (type == EventType.MouseDown || type == EventType.KeyDown)
                    {
                        AnalyzeInputForAutoClick(
                            now,
                            evt.mousePosition,
                            type == EventType.MouseDown ? evt.button : (int)evt.keyCode,
                            type == EventType.MouseDown
                        );
                    }
                    RecordEditorInteraction(false);
                }
            }
        }

        private static UndoPropertyModification[] OnPostprocessModifications(
            UndoPropertyModification[] modifications
        )
        {
            if (modifications == null || modifications.Length == 0)
            {
                return modifications;
            }
            var now = EditorApplication.timeSinceStartup;
            var hasRecentRawInput = now - _lastRawInputAt <= 5.0;
            var editorFocused = IsEditorFocused();
            for (int i = 0; i < modifications.Length; i++)
            {
                var prop = modifications[i].currentValue;
                if (prop == null || prop.target == null || (prop.target.hideFlags & HideFlags.DontSave) != 0)
                {
                    continue;
                }
                var prev = modifications[i].previousValue;
                var valueChanged =
                    prev == null
                    || prev.value != prop.value
                    || prev.objectReference != prop.objectReference;
                if (valueChanged && (hasRecentRawInput || editorFocused))
                {
                    _lastRawInputAt = now;
                    _recentEditBurstCount = Math.Max(2, _recentEditBurstCount + 1);
                    RecordEditorInteraction(true);
                    break;
                }
            }
            return modifications;
        }

        private static void OnUndoRedoPerformed()
        {
            _lastRawInputAt = EditorApplication.timeSinceStartup;
            _recentEditBurstCount = Math.Max(2, _recentEditBurstCount + 1);
            RecordEditorInteraction(true);
        }

        private static void OnHierarchyChanged()
        {
            if (
                !EditorApplication.isPlayingOrWillChangePlaymode
                && IsEditorFocused()
            )
            {
                var dirtyNow = IsSceneOrPrefabDirty();
                if (dirtyNow)
                {
                    _recentEditBurstCount = Math.Max(2, _recentEditBurstCount + 1);
                }
                RecordEditorInteraction(dirtyNow);
            }
        }

        private static void OnSelectionChanged()
        {
            if (IsEditorFocused() && !_autoClickDetected)
            {
                RecordEditorInteraction(false);
            }
        }

        private static void OnDuringSceneGui(SceneView _sceneView)
        {
            var evt = Event.current;
            if (evt == null) return;
            var type = evt.type;
            if (
                type == EventType.MouseDown
                || type == EventType.MouseDrag
                || type == EventType.KeyDown
                || type == EventType.ScrollWheel
                || type == EventType.DragPerform
                || type == EventType.ExecuteCommand
            )
            {
                var now = EditorApplication.timeSinceStartup;
                _lastRawInputAt = now;
                if (type == EventType.MouseDown || type == EventType.KeyDown)
                {
                    AnalyzeInputForAutoClick(
                        now,
                        evt.mousePosition,
                        type == EventType.MouseDown ? evt.button : (int)evt.keyCode,
                        type == EventType.MouseDown
                    );
                }
                var isDragPerform = type == EventType.DragPerform;
                var isMeaningfulPaintStroke = false;
                if (type == EventType.MouseDrag && evt.button == 0 && !evt.alt && !_autoClickDetected)
                {
                    var dragDistSqr = (evt.mousePosition - _lastSceneDragPos).sqrMagnitude;
                    if (dragDistSqr >= 36f)
                    {
                        _lastSceneDragPos = evt.mousePosition;
                        var sceneDirtyNow = _isDirty || IsSceneOrPrefabDirty();
                        
                        
                        isMeaningfulPaintStroke = sceneDirtyNow && (now - _lastEditActionAt <= 15.0);
                    }
                }
                RecordEditorInteraction(isDragPerform || isMeaningfulPaintStroke);
            }
        }

        private static void OnSceneChanged(Scene _sceneValue, OpenSceneMode _mode)
        {
            if (!string.IsNullOrEmpty(_sceneValue.path) && _sceneValue.path != _scene && !_autoClickDetected)
            {
                _lastRealWorkAt = EditorApplication.timeSinceStartup;
            }
            RecordEditorInteraction(false);
            RefreshState(false);
            _lastKnownDirty = _isDirty;
            QueueSend(CurrentStatus());
            QueueLiveActivity("UNITY_SCENE_OPENED", _sceneValue.path);
        }

        private static void OnSceneClosed(Scene _sceneValue)
        {
            EditorApplication.delayCall += () =>
            {
                RefreshState(false);
                _lastKnownDirty = _isDirty;
                QueueSend(CurrentStatus());
            };
        }

        private static void OnSceneSaved(Scene _sceneValue)
        {
            _lastRawInputAt = EditorApplication.timeSinceStartup;
            _recentEditBurstCount = Math.Max(2, _recentEditBurstCount + 1);
            RecordEditorInteraction(true);
            RefreshState(false);
            _lastKnownDirty = _isDirty;
            QueueSend(CurrentStatus(), "SCENE_SAVED", 1);
            QueueLiveActivity("UNITY_SCENE_SAVED", _sceneValue.path);
        }

#if UNITY_2021_2_OR_NEWER
        private static void OnPrefabStageOpened(PrefabStage stage)
        {
            if (stage != null && !string.IsNullOrEmpty(stage.assetPath) && stage.assetPath != _scene && !_autoClickDetected)
            {
                _lastRealWorkAt = EditorApplication.timeSinceStartup;
            }
            RecordEditorInteraction(false);
            RefreshState(false);
            _lastKnownDirty = _isDirty;
            QueueSend(CurrentStatus());
            if (stage != null && !string.IsNullOrEmpty(stage.assetPath))
            {
                QueueLiveActivity("UNITY_SCENE_OPENED", stage.assetPath);
            }
        }

        private static void OnPrefabStageClosing(PrefabStage _stage)
        {
            EditorApplication.delayCall += () =>
            {
                RefreshState(false);
                _lastKnownDirty = _isDirty;
                QueueSend(CurrentStatus());
            };
        }

        private static void OnPrefabStageDirtied(PrefabStage _stage)
        {
            _lastRawInputAt = EditorApplication.timeSinceStartup;
            _recentEditBurstCount = Math.Max(2, _recentEditBurstCount + 1);
            RecordEditorInteraction(true);
            RefreshState(false);
            _lastKnownDirty = _isDirty;
        }

        private static void OnPrefabSaved(GameObject _prefabContentsRoot)
        {
            _lastRawInputAt = EditorApplication.timeSinceStartup;
            _recentEditBurstCount = Math.Max(2, _recentEditBurstCount + 1);
            RecordEditorInteraction(true);
            RefreshState(false);
            _lastKnownDirty = _isDirty;
            QueueSend(CurrentStatus(), "SCENE_SAVED", 1);
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null && !string.IsNullOrEmpty(stage.assetPath))
            {
                QueueLiveActivity("UNITY_SCENE_SAVED", stage.assetPath);
            }
        }
#endif

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            var now = EditorApplication.timeSinceStartup;
            if (state == PlayModeStateChange.EnteredPlayMode && !_autoClickDetected)
            {
                _playModeEnteredAt = now;
                _lastRealWorkAt = now;
            }
            RecordEditorInteraction(false);
            RefreshState(false);
            if (state == PlayModeStateChange.ExitingEditMode)
            {
                if (HasRecentEditActivity() || HasRecentSourceActivity())
                {
                    QueueSend("EDITING");
                }
            }
            else if (state == PlayModeStateChange.EnteredPlayMode)
            {
                QueueSend("PLAYING", "PLAY_MODE_ENTERED");
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                
                
                QueueSend(CurrentStatus(), "PLAY_MODE_EXITED");
            }
        }

        private static void OnCompilationStarted(object _context)
        {
            QueueSend("COMPILING", "COMPILATION_STARTED");
        }

        private static void OnCompilationFinished(object _context)
        {
            FinalizePendingUpdate();
            RefreshState(true);
            QueueSend(CurrentStatus(), "COMPILATION_FINISHED");
            EditorApplication.delayCall += CheckAndPresentPendingChallenge;
        }

        private static void OnAssemblyCompilationFinished(
            string _assemblyPath,
            CompilerMessage[] messages
        )
        {
            if (string.IsNullOrEmpty(GetPendingUpdateVersion())) return;
            foreach (var message in messages)
            {
                if (message.type == CompilerMessageType.Error)
                {
                    _updateCompilationFailed = true;
                    break;
                }
            }
        }

        private static bool IsSceneOrPrefabDirty()
        {
            var active = EditorSceneManager.GetActiveScene();
            if (active.IsValid() && active.isDirty) return true;
#if UNITY_2021_2_OR_NEWER
            var prefabStage = PrefabStageUtility.GetCurrentPrefabStage();
            if (prefabStage != null && prefabStage.scene.IsValid() && prefabStage.scene.isDirty)
            {
                return true;
            }
#endif
            return false;
        }

        private static void RefreshState(bool refreshGit)
        {
            var active = EditorSceneManager.GetActiveScene();
            _isDirty = IsSceneOrPrefabDirty();
            var activeContext = !active.IsValid()
                ? ""
                : !string.IsNullOrEmpty(active.path)
                    ? active.path
                    : !string.IsNullOrEmpty(active.name)
                        ? active.name
                        : "(Untitled Scene)";
#if UNITY_2021_2_OR_NEWER
            var prefabStage = PrefabStageUtility.GetCurrentPrefabStage();
            if (prefabStage != null && !string.IsNullOrEmpty(prefabStage.assetPath))
            {
                activeContext = prefabStage.assetPath;
            }
#endif
            _scene = activeContext;
            if (refreshGit) RequestGitRefresh();
        }

        private static void RequestGitRefresh()
        {
            lock (GitStateLock)
            {
                if (_gitRefreshInFlight) return;
                _gitRefreshInFlight = true;
            }
            _lastGitRefresh = EditorApplication.timeSinceStartup;
            var projectDirectory = Directory.GetParent(Application.dataPath)?.FullName;
            if (string.IsNullOrEmpty(projectDirectory))
            {
                lock (GitStateLock)
                {
                    _gitRefreshInFlight = false;
                }
                return;
            }
            _ = Task.Run(() =>
            {
                try
                {
                    var state = ReadGitState(projectDirectory);
                    lock (GitStateLock)
                    {
                        _pendingGitState = state;
                    }
                }
                catch
                {
                    
                }
                finally
                {
                    lock (GitStateLock)
                    {
                        _gitRefreshInFlight = false;
                    }
                }
            });
        }

        private static GitState ReadGitState(string projectDirectory)
        {
            var branch = RunGit(projectDirectory, "rev-parse --abbrev-ref HEAD", 120);
            var revision = RunGit(projectDirectory, "rev-parse --short=12 HEAD", 64);
            var changes = RunGit(projectDirectory, "status --porcelain", 200000);
            return new GitState
            {
                branch = branch,
                revision = revision,
                uncommittedFiles = string.IsNullOrEmpty(changes)
                    ? 0
                    : changes.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Length
            };
        }

        private static void ApplyPendingGitState()
        {
            GitState state;
            lock (GitStateLock)
            {
                state = _pendingGitState;
                _pendingGitState = null;
            }
            if (state == null) return;
            var previousRevision = _revision;
            _branch = state.branch;
            _revision = state.revision;
            _uncommittedFiles = state.uncommittedFiles;
            if (
                !string.IsNullOrEmpty(previousRevision)
                && !string.IsNullOrEmpty(_revision)
                && previousRevision != _revision
            )
            {
                QueueSend(CurrentStatus(), "REVISION_CHANGED", 1, 0, true, _revision);
            }
        }

        
        
        
        
        
        
        private static string ComputeSourceSha256()
        {
            try
            {
                var trackerPath = Path.Combine(Application.dataPath, "Editor", TrackerFileName);
                if (!File.Exists(trackerPath)) return null;
                var source = File.ReadAllText(trackerPath, Encoding.UTF8).Replace("\r\n", "\n").Replace("\r", "\n");
                using (var sha = SHA256.Create())
                {
                    var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(source));
                    var builder = new StringBuilder(hash.Length * 2);
                    foreach (var value in hash) builder.Append(value.ToString("x2"));
                    return builder.ToString();
                }
            }
            catch
            {
                
                return null;
            }
        }

        private static void ScheduleBranchRecoveryCache()
        {
            var projectDirectory = Directory.GetParent(Application.dataPath)?.FullName;
            var trackerPath = Path.Combine(Application.dataPath, "Editor", TrackerFileName);
            if (string.IsNullOrEmpty(projectDirectory)) return;
            _ = Task.Run(() => EnsureBranchRecoveryCache(projectDirectory, trackerPath));
        }

        
        
        private static void EnsureBranchRecoveryCache(string projectDirectory, string trackerPath)
        {
            try
            {
                if (!IsQldatnTrackerFile(trackerPath)) return;

                var gitDirectory = ResolveGitDirectory(projectDirectory);
                if (string.IsNullOrEmpty(gitDirectory)) return;
                var cacheDirectory = Path.Combine(gitDirectory, "qldatn-tracker");
                Directory.CreateDirectory(cacheDirectory);
                File.Copy(
                    trackerPath,
                    Path.Combine(cacheDirectory, TrackerFileName),
                    true
                );
                InstallUnityBranchRecoveryHook(projectDirectory, gitDirectory);
            }
            catch
            {
                
            }
        }

        private static bool IsQldatnTrackerFile(string sourcePath)
        {
            try
            {
                if (!File.Exists(sourcePath)) return false;
                var source = File.ReadAllText(sourcePath, Encoding.UTF8);
                return source.Contains("namespace QLDATN.ProjectTracker")
                    && source.Contains("public static class SceneTracker")
                    && source.Contains("TrackerUrlPreference");
            }
            catch
            {
                return false;
            }
        }

        private static string ResolveGitDirectory(string projectDirectory)
        {
            var rawGitDirectory = RunGit(
                projectDirectory,
                "rev-parse --absolute-git-dir",
                2000
            );
            if (string.IsNullOrEmpty(rawGitDirectory))
            {
                rawGitDirectory = RunGit(
                    projectDirectory,
                    "rev-parse --git-dir",
                    2000
                );
            }
            if (string.IsNullOrEmpty(rawGitDirectory)) return "";
            try
            {
                return Path.GetFullPath(
                    Path.IsPathRooted(rawGitDirectory)
                        ? rawGitDirectory
                        : Path.Combine(projectDirectory, rawGitDirectory)
                );
            }
            catch
            {
                return "";
            }
        }

        private static bool IsInsideDirectory(string candidate, string parent)
        {
            try
            {
                var normalizedCandidate = Path.GetFullPath(candidate);
                var normalizedParent = Path.GetFullPath(parent)
                    .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                    + Path.DirectorySeparatorChar;
                return normalizedCandidate.StartsWith(
                    normalizedParent,
                    StringComparison.OrdinalIgnoreCase
                );
            }
            catch
            {
                return false;
            }
        }

        private static void InstallUnityBranchRecoveryHook(
            string projectDirectory,
            string gitDirectory
        )
        {
            var configuredHooksPath = RunGit(
                projectDirectory,
                "config --get core.hooksPath",
                2000
            );
            var hooksDirectory = string.IsNullOrEmpty(configuredHooksPath)
                ? Path.Combine(gitDirectory, "hooks")
                : Path.GetFullPath(
                    Path.IsPathRooted(configuredHooksPath)
                        ? configuredHooksPath
                        : Path.Combine(projectDirectory, configuredHooksPath)
                );
            var hooksInsideGitDirectory = IsInsideDirectory(hooksDirectory, gitDirectory);
            var hooksInsideProject = IsInsideDirectory(hooksDirectory, projectDirectory);
            if (!hooksInsideGitDirectory && !hooksInsideProject) return;

            Directory.CreateDirectory(hooksDirectory);
            var hookPath = Path.Combine(hooksDirectory, "post-checkout");
            var backupPath = Path.Combine(
                hooksDirectory,
                "post-checkout.qldatn-unity-original"
            );
            var existingHook = File.Exists(hookPath)
                ? File.ReadAllText(hookPath, Encoding.UTF8)
                : "";
            if (!existingHook.Contains(BranchRecoveryHookMarker))
            {
                if (!string.IsNullOrEmpty(existingHook))
                {
                    
                    if (!hooksInsideGitDirectory || File.Exists(backupPath)) return;
                    File.Move(hookPath, backupPath);
                }
                var hookSource = string.Join("\n", new[]
                {
                    "#!/bin/sh",
                    BranchRecoveryHookMarker,
                    "root=\"$(git rev-parse --show-toplevel 2>/dev/null || pwd)\"",
                    "status=0",
                    "original_hook=" + ShellQuote(backupPath),
                    "if [ -x \"$original_hook\" ]; then",
                    "  \"$original_hook\" \"$@\" || status=$?",
                    "fi",
                    "git_dir=\"$(git rev-parse --absolute-git-dir 2>/dev/null || git rev-parse --git-dir 2>/dev/null || true)\"",
                    "case \"$git_dir\" in",
                    "  /*|[A-Za-z]:/*) ;;",
                    "  *) git_dir=\"$root/$git_dir\" ;;",
                    "esac",
                    "cache=\"$git_dir/qldatn-tracker/" + TrackerFileName + "\"",
                    "target=\"$root/Assets/Editor/" + TrackerFileName + "\"",
                    "if [ ! -f \"$target\" ] && [ -f \"$cache\" ]; then",
                    "  mkdir -p \"$(dirname \"$target\")\"",
                    "  cp \"$cache\" \"$target\"",
                    "  echo \"[QLDATN Tracker] Đã khôi phục tracker Unity sau khi chuyển branch.\"",
                    "fi",
                    "exit \"$status\"",
                    ""
                });
                File.WriteAllText(hookPath, hookSource, new UTF8Encoding(false));
                MarkExecutable(hookPath, projectDirectory);
            }
            if (hooksInsideProject)
            {
                EnsureLocalGitIgnore(projectDirectory, gitDirectory, hookPath);
            }
        }

        private static string ShellQuote(string value)
        {
            return "'" + value.Replace("'", "'\"'\"'") + "'";
        }

        private static void MarkExecutable(string path, string workingDirectory)
        {
            if (Environment.OSVersion.Platform == PlatformID.Win32NT) return;
            try
            {
                var startInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "chmod",
                    Arguments = "+x \"" + path.Replace("\"", "\\\"") + "\"",
                    WorkingDirectory = workingDirectory,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using var process = System.Diagnostics.Process.Start(startInfo);
                process?.WaitForExit(2000);
            }
            catch
            {
                
            }
        }

        private struct AgentScanResult
        {
            public bool detected;
            public string name;
            public string footprint;
        }

        private static AgentScanResult ScanAgentFootprints()
        {
            var res = new AgentScanResult { detected = false, name = "", footprint = "" };
            try
            {
                string projectRoot = Directory.GetCurrentDirectory();
                string[] toolNames = { "Antigravity", "Cursor", "Claude Code", "Aider", "Windsurf", "Codex / Copilot" };
                string[][] toolPaths = {
                    new[] { "AGENTS.md", ".agents", ".gemini" },
                    new[] { ".cursorrules", ".cursor" },
                    new[] { "CLAUDE.md", ".claude", ".claude.json" },
                    new[] { ".aider.chat.history.md", ".aider.input.history", ".aider.conf.yml" },
                    new[] { ".windsurf", ".codeium" },
                    new[] { ".codex", Path.Combine(".github", "copilot-instructions.md") },
                };
                var detectedTools = new List<string>();
                var foundFootprints = new List<string>();
                for (int i = 0; i < toolNames.Length; i++)
                {
                    foreach (var rel in toolPaths[i])
                    {
                        string fullPath = Path.Combine(projectRoot, rel);
                        if (File.Exists(fullPath) || Directory.Exists(fullPath))
                        {
                            if (!detectedTools.Contains(toolNames[i])) detectedTools.Add(toolNames[i]);
                            foundFootprints.Add(rel);
                            break;
                        }
                    }
                }
                res.detected = detectedTools.Count > 0;
                res.name = string.Join(", ", detectedTools.ToArray());
                res.footprint = string.Join(", ", foundFootprints.ToArray());
            }
            catch {}
            return res;
        }

        private static void EnsureLocalGitIgnore(
            string projectDirectory,
            string gitDirectory,
            string hookPath
        )
        {
            try
            {
                var relativeHookPath = hookPath
                    .Substring(projectDirectory.TrimEnd(
                        Path.DirectorySeparatorChar,
                        Path.AltDirectorySeparatorChar
                    ).Length)
                    .TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                    .Replace(Path.DirectorySeparatorChar, '/');
                if (string.IsNullOrEmpty(relativeHookPath)) return;
                var excludePath = Path.Combine(gitDirectory, "info", "exclude");
                var current = File.Exists(excludePath)
                    ? File.ReadAllText(excludePath, Encoding.UTF8)
                    : "";
                var rules = new HashSet<string>(
                    current.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                );
                if (rules.Contains(relativeHookPath)) return;
                var parentDirectory = Path.GetDirectoryName(excludePath);
                if (!string.IsNullOrEmpty(parentDirectory)) Directory.CreateDirectory(parentDirectory);
                File.AppendAllText(
                    excludePath,
                    (string.IsNullOrEmpty(current) || current.EndsWith("\n")
                        ? ""
                        : "\n") + relativeHookPath + "\n",
                    new UTF8Encoding(false)
                );
            }
            catch
            {
                
            }
        }

        private static string RunGit(string workingDirectory, string arguments, int maxLength)
        {
            try
            {
                var startInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "git",
                    Arguments = arguments,
                    WorkingDirectory = workingDirectory,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    
                    
                    RedirectStandardError = false,
                    CreateNoWindow = true
                };
                using var process = System.Diagnostics.Process.Start(startInfo);
                if (process == null) return "";
                var output = process.StandardOutput.ReadToEnd().Trim();
                if (!process.WaitForExit(2000))
                {
                    process.Kill();
                    return "";
                }
                return output.Length <= maxLength ? output : output.Substring(0, maxLength);
            }
            catch
            {
                return "";
            }
        }

        private static string CurrentStatus()
        {
            if (_isBuilding) return "BUILDING";
            if (EditorApplication.isCompiling) return "COMPILING";
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                var playElapsed = EditorApplication.timeSinceStartup - _playModeEnteredAt;
                if (_autoClickDetected || IsEditorIdle() || playElapsed >= MaxContinuousPlayModeSeconds)
                {
                    return IsEditorFocused() ? "IDLE" : "BACKGROUND";
                }
                if (!IsEditorFocused())
                {
                    return "BACKGROUND";
                }
                return "PLAYING";
            }
            if (HasRecentEditActivity() || HasRecentSourceActivity()) return "EDITING";
            if (IsEditorIdle())
            {
                return IsEditorFocused() ? "IDLE" : "BACKGROUND";
            }
            if (!IsEditorFocused()) return "BACKGROUND";
            if (_uncommittedFiles > 0 || _isDirty) return "UNCOMMITTED";
            return string.IsNullOrEmpty(_scene) ? "SAFE" : "VIEWING";
        }

        private static string CurrentActivity()
        {
            if (_isBuilding) return "Đang build";
            if (EditorApplication.isCompiling) return "Đang biên dịch";
            if (_autoClickDetected) return "Phát hiện tương tác lặp lại tự động (Auto-Click bị chặn)";
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                if (IsEditorIdle() || (EditorApplication.timeSinceStartup - _playModeEnteredAt >= MaxContinuousPlayModeSeconds))
                {
                    return IsEditorFocused()
                        ? "Treo Play Mode không tương tác (Anti-AFK)"
                        : "Unity Editor chạy nền";
                }
                return IsEditorFocused() ? "Đang chạy Play Mode" : "Unity Editor chạy nền";
            }
            if (HasRecentEditActivity()) return "Đang chỉnh sửa scene";
            if (HasRecentSourceActivity()) return "Source/asset vừa được thay đổi";
            if (IsEditorIdle())
            {
                return IsEditorFocused()
                    ? "Không có tương tác (Anti-AFK)"
                    : "Unity Editor chạy nền";
            }
            if (!IsEditorFocused()) return "Unity Editor chạy nền";
            if (_isDirty) return "Scene có thay đổi chưa lưu";
            return string.IsNullOrEmpty(_scene) ? "Unity Editor" : "Đang xem scene";
        }

        private static string RuntimeMode()
        {
            if (_isBuilding) return "BUILD";
            if (EditorApplication.isCompiling) return "COMPILE";
            if (_autoClickDetected || IsEditorIdle() || !IsEditorFocused()) return "BACKGROUND";
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "PLAY";
            if (EditorApplication.isPaused) return "PAUSED";
            if (HasRecentEditActivity() || HasRecentSourceActivity()) return "EDIT";
            return "EDIT";
        }

        private static bool HasRecentEditActivity()
        {
            return !_autoClickDetected
                && _recentEditBurstCount >= 2
                && EditorApplication.timeSinceStartup - _lastEditActionAt
                <= ActiveEditingWindowSeconds;
        }

        private static bool HasRecentSourceActivity()
        {
            return EditorApplication.timeSinceStartup - _lastSourceActivity
                <= RecentSourceActivitySeconds;
        }

        private static int GetSecondsSinceLastRealWork()
        {
            var lastRealWork = Math.Max(_lastRealWorkAt, Math.Max(_lastEditActionAt, _lastSourceActivity));
            var elapsed = EditorApplication.timeSinceStartup - lastRealWork;
            return elapsed > 0 ? (int)Math.Floor(elapsed) : 0;
        }

        private static int GetIdleSeconds()
        {
            var now = EditorApplication.timeSinceStartup;
            var lastRealWork = Math.Max(_lastRealWorkAt, Math.Max(_lastEditActionAt, _lastSourceActivity));
            if (_autoClickDetected)
            {
                var autoClickElapsed = now - lastRealWork;
                return Math.Max(
                    (int)IdleTimeoutSeconds,
                    autoClickElapsed > 0 ? (int)Math.Floor(autoClickElapsed) : (int)IdleTimeoutSeconds
                );
            }
            var cappedInteraction = Math.Min(_lastInteractionAt, lastRealWork + MaxPassiveViewingSeconds);
            var lastActive = Math.Max(lastRealWork, cappedInteraction);
            var elapsed = now - lastActive;
            if (now - lastRealWork >= IdleTimeoutSeconds && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                var realWorkElapsed = (int)Math.Floor(now - lastRealWork);
                return Math.Max(realWorkElapsed, elapsed > 0 ? (int)Math.Floor(elapsed) : 0);
            }
            return elapsed > 0 ? (int)Math.Floor(elapsed) : 0;
        }

        private static bool IsEditorIdle()
        {
            return _autoClickDetected || GetIdleSeconds() >= (int)IdleTimeoutSeconds;
        }

        private static bool IsEditorFocused()
        {
#if UNITY_2022_2_OR_NEWER
            return EditorApplication.isFocused;
#else
            return true;
#endif
        }

        private static StatusPayload CreatePayload(
            string status,
            string eventType = null,
            int eventCount = 1,
            long eventDurationMs = 0,
            bool eventSuccess = false,
            string eventLabel = null
        )
        {
            var agentScan = ScanAgentFootprints();
            return new StatusPayload
            {
                status = status,
                context = _scene,
                activity = CurrentActivity(),
                isDirty = _isDirty,
                branch = _branch,
                revision = _revision,
                uncommittedFiles = _uncommittedFiles,
                runtimeMode = RuntimeMode(),
                sessionId = SessionId,
                clientVersion = ClientVersion,
                deviceName = SystemInfo.deviceName,
                environment = new EnvironmentPayload
                {
                    engine = Application.unityVersion,
                    operatingSystem = SystemInfo.operatingSystem,
                    target = EditorUserBuildSettings.activeBuildTarget.ToString(),
                    processorCount = SystemInfo.processorCount,
                    memoryMb = SystemInfo.systemMemorySize,
                    graphicsDevice = SystemInfo.graphicsDeviceName,
                    graphicsMemoryMb = SystemInfo.graphicsMemorySize,
                    editorFocused = IsEditorFocused(),
                    idleSeconds = GetIdleSeconds(),
                    isAfk = status == "IDLE",
                    autoClickDetected = _autoClickDetected,
                    autoClickReason = _autoClickDetected ? _autoClickReason : "",
                    unproductiveClicks = _unproductiveInputCount,
                    secondsSinceLastEdit = GetSecondsSinceLastRealWork(),
                    aiAgentDetected = agentScan.detected,
                    aiAgentName = agentScan.name,
                    aiAgentFootprint = agentScan.footprint,
                    sourceVersion = ClientVersion,
                    sourceSha256 = ComputeSourceSha256()
                },
                eventInfo = string.IsNullOrEmpty(eventType)
                    ? null
                    : new EventPayload
                    {
                        type = eventType,
                        count = eventCount,
                        durationMs = eventDurationMs,
                        success = eventSuccess,
                        label = eventLabel
                    }
            };
        }

        private static void QueueSend(
            string status,
            string eventType = null,
            int eventCount = 1,
            long eventDurationMs = 0,
            bool eventSuccess = false,
            string eventLabel = null
        )
        {
            if (!IsConfigured()) return;
            var payload = CreatePayload(
                status,
                eventType,
                eventCount,
                eventDurationMs,
                eventSuccess,
                eventLabel
            );
            lock (PendingPayloads)
            {
                if (string.IsNullOrEmpty(eventType))
                {
                    
                    
                    _latestHeartbeat = payload;
                }
                else
                {
                    while (PendingPayloads.Count >= MaximumOfflinePayloads) PendingPayloads.Dequeue();
                    PendingPayloads.Enqueue(payload);
                }
            }
            PersistPendingPayloads();
            _ = FlushQueueAsync();
        }

        private static void RestorePendingPayloads()
        {
            try
            {
                if (!File.Exists(OfflineQueuePath)) return;
                var stored = JsonUtility.FromJson<OfflineQueue>(
                    File.ReadAllText(OfflineQueuePath, Encoding.UTF8)
                );
                if (stored?.items == null) return;
                foreach (var payload in stored.items)
                {
                    if (payload == null) continue;
                    while (PendingPayloads.Count >= MaximumOfflinePayloads)
                    {
                        PendingPayloads.Dequeue();
                    }
                    PendingPayloads.Enqueue(payload);
                }
            }
            catch
            {
                
            }
        }

        private static void PersistPendingPayloads()
        {
            try
            {
                List<StatusPayload> snapshot;
                lock (PendingPayloads)
                {
                    snapshot = new List<StatusPayload>(PendingPayloads);
                }
                var directory = Path.GetDirectoryName(OfflineQueuePath);
                if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
                File.WriteAllText(
                    OfflineQueuePath,
                    JsonUtility.ToJson(new OfflineQueue { items = snapshot }),
                    new UTF8Encoding(false)
                );
            }
            catch
            {
                
            }
        }

        private static void RemoveSentPayload(StatusPayload expected, bool heartbeat)
        {
            lock (PendingPayloads)
            {
                if (heartbeat)
                {
                    if (ReferenceEquals(_latestHeartbeat, expected)) _latestHeartbeat = null;
                }
                else if (PendingPayloads.Count > 0 && ReferenceEquals(PendingPayloads.Peek(), expected))
                {
                    PendingPayloads.Dequeue();
                }
            }
            PersistPendingPayloads();
        }

        private static async Task FlushQueueAsync()
        {
            if (_isSending) return;
            var now = EditorApplication.timeSinceStartup;
            if (now < _nextRetryAt) return;
            _isSending = true;
            try
            {
                var sentThisPass = 0;
                while (sentThisPass < 5)
                {
                    StatusPayload payload;
                    bool heartbeat;
                    lock (PendingPayloads)
                    {
                        heartbeat = _latestHeartbeat != null;
                        payload = heartbeat
                            ? _latestHeartbeat
                            : PendingPayloads.Count > 0 ? PendingPayloads.Peek() : null;
                    }
                    if (payload == null) break;
                    var json = JsonUtility.ToJson(payload);
                    var body = Encoding.UTF8.GetBytes(json);
                    var timestamp = UnixTimeMilliseconds().ToString();
                    var sequence = NextSequence().ToString();
                    var secret = GetDeviceSecret();
                    var signature = SignRequest(
                        secret,
                        timestamp + "." + sequence + "." + json
                    );
                    using var request = new UnityWebRequest(
                        GetTrackerUrl(),
                        "POST"
                    );
                    
                    
                    request.timeout = 15;
                    request.uploadHandler = new UploadHandlerRaw(body);
                    request.downloadHandler = new DownloadHandlerBuffer();
                    request.SetRequestHeader("Content-Type", "application/json");
                    request.SetRequestHeader(
                        "Authorization",
                        "Device " + GetDeviceKeyId()
                    );
                    request.SetRequestHeader(_D(new byte[]{0x13,0x7f,0x0d,0x12,0x06,0x0d,0x1e,0x19,0xf1,0xa7,0xc5,0xf1,0xf2,0xc3,0xde,0xc0,0xda,0xaf,0xb9}, 0x4b), timestamp);
                    request.SetRequestHeader(_D(new byte[]{0x13,0x7f,0x0d,0x12,0x06,0x0d,0x1e,0x19,0xf1,0xa7,0xc2,0xfd,0xee,0xd3,0xc8,0xda,0xd8,0xa7}, 0x4b), sequence);
                    request.SetRequestHeader(
                        _D(new byte[]{0x13,0x7f,0x0d,0x12,0x06,0x0d,0x1e,0x19,0xf1,0xa7,0xd5,0xfd,0xe9,0xcf,0xce,0xd1}, 0x4b),
                        GetDeviceId()
                    );
                    request.SetRequestHeader(_D(new byte[]{0x13,0x7f,0x0d,0x12,0x06,0x0d,0x1e,0x19,0xf1,0xa7,0xc2,0xf1,0xf8,0xc8,0xcc,0xc0,0xce,0xb0,0xac}, 0x4b), signature);
                    var operation = request.SendWebRequest();
                    while (!operation.isDone) await Task.Delay(50);
                    if (request.result != UnityWebRequest.Result.Success)
                    {
                        var responseBody = request.downloadHandler?.text;
                        var serverMessage = string.IsNullOrWhiteSpace(responseBody)
                            ? request.error
                            : responseBody;
                        var recordedDespiteWarning =
                            request.responseCode == 422
                            && !string.IsNullOrEmpty(responseBody)
                            && responseBody.Contains("\"heartbeatRecorded\":true");
                        if (!recordedDespiteWarning)
                        {
                            Debug.LogWarning(
                                "[QLDATN Tracker] Không thể đồng bộ (HTTP "
                                + request.responseCode
                                + "): "
                                + serverMessage
                            );
                        }
                        
                        
                        await TryApplyUpdate(responseBody);
                        TryHandleChallenge(responseBody);
                        var transientFailure = request.responseCode == 0
                            || request.responseCode == 408
                            || request.responseCode == 429
                            || request.responseCode >= 500;
                        if (transientFailure)
                        {
                            var delayIndex = Math.Min(_retryAttempt, RetryDelaysSeconds.Length - 1);
                            _nextRetryAt = EditorApplication.timeSinceStartup + RetryDelaysSeconds[delayIndex];
                            _retryAttempt += 1;
                            PersistPendingPayloads();
                            break;
                        }
                        RemoveSentPayload(payload, heartbeat);
                        _retryAttempt = 0;
                        _nextRetryAt = 0;
                        sentThisPass += 1;
                    }
                    else
                    {
                        RemoveSentPayload(payload, heartbeat);
                        _retryAttempt = 0;
                        _nextRetryAt = 0;
                        sentThisPass += 1;
                        await TryApplyUpdate(request.downloadHandler?.text);
                        TryHandleChallenge(request.downloadHandler?.text);
                    }
                }
            }
            catch (Exception error)
            {
                Debug.LogWarning("[QLDATN Tracker] " + error.Message);
            }
            finally
            {
                _isSending = false;
            }
        }

        private static async Task TryApplyUpdate(string responseBody)
        {
            if (string.IsNullOrWhiteSpace(responseBody)) return;
            HeartbeatResponse response;
            try
            {
                response = JsonUtility.FromJson<HeartbeatResponse>(responseBody);
            }
            catch
            {
                return;
            }
            var update = response?.clientUpdate;
            var currentFileSha = ComputeSourceSha256();
            var isSameVersionWithSameSha = update != null
                && update.version == ClientVersion
                && !string.IsNullOrEmpty(currentFileSha)
                && ConstantTimeEquals(currentFileSha, update.sha256 != null ? update.sha256.ToLowerInvariant() : "");
            if (
                update == null
                || update.platform != "UNITY"
                || isSameVersionWithSameSha
                || string.IsNullOrEmpty(update.url)
                || string.IsNullOrEmpty(update.sha256)
                || string.IsNullOrEmpty(update.signature)
            )
            {
                return;
            }
            var manifest = "artifact."
                + update.platform + "."
                + update.version + "."
                + update.sha256 + "."
                + update.url;
            var expectedSignature = SignRequest(
                GetDeviceSecret(),
                manifest
            );
            if (!ConstantTimeEquals(expectedSignature, update.signature)) return;

            string source;
            using (var request = UnityWebRequest.Get(update.url))
            {
                var operation = request.SendWebRequest();
                while (!operation.isDone) await Task.Delay(50);
                if (request.result != UnityWebRequest.Result.Success) return;
                source = request.downloadHandler?.text;
            }
            if (
                string.IsNullOrWhiteSpace(source)
                || !ConstantTimeEquals(Sha256Hex(source), update.sha256.ToLowerInvariant())
            )
            {
                return;
            }

            var editorDirectory = Path.Combine(Application.dataPath, "Editor");
            var targetPath = Path.Combine(editorDirectory, "QLDATNSceneTracker.cs");
            var downloadPath = targetPath + ".download";
            var backupPath = targetPath + ".backup";
            File.WriteAllText(downloadPath, source, new UTF8Encoding(false));
            try
            {
                File.Copy(targetPath, backupPath, true);
                SetPendingUpdateVersion(update.version);
                _updateCompilationFailed = false;
                File.Copy(downloadPath, targetPath, true);
                File.Delete(downloadPath);
                AssetDatabase.ImportAsset(
                    "Assets/Editor/QLDATNSceneTracker.cs",
                    ImportAssetOptions.ForceUpdate
                );
                Debug.Log("[QLDATN Tracker] Đang tự cập nhật lên " + update.version + "...");
            }
            catch
            {
                DeletePendingUpdateVersion();
                if (File.Exists(backupPath))
                {
                    File.Copy(backupPath, targetPath, true);
                    File.Delete(backupPath);
                }
                if (File.Exists(downloadPath)) File.Delete(downloadPath);
                throw;
            }
        }

        private static void FinalizePendingUpdate()
        {
            var pendingVersion = GetPendingUpdateVersion();
            if (string.IsNullOrEmpty(pendingVersion)) return;
            var targetPath = Path.Combine(Application.dataPath, "Editor/QLDATNSceneTracker.cs");
            var backupPath = targetPath + ".backup";
            DeletePendingUpdateVersion();
            if (_updateCompilationFailed && File.Exists(backupPath))
            {
                File.Copy(backupPath, targetPath, true);
                AssetDatabase.ImportAsset(
                    "Assets/Editor/QLDATNSceneTracker.cs",
                    ImportAssetOptions.ForceUpdate
                );
                Debug.LogError(
                    "[QLDATN Tracker] Bản cập nhật "
                    + pendingVersion
                    + " không biên dịch được; đã tự khôi phục bản trước."
                );
            }
            else
            {
                Debug.Log("[QLDATN Tracker] Đã cập nhật thành công lên " + pendingVersion + ".");
            }
            if (File.Exists(backupPath)) File.Delete(backupPath);
            _updateCompilationFailed = false;
        }

        private static string Sha256Hex(string value)
        {
            using var sha = SHA256.Create();
            var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
            return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
        }

        private static bool ConstantTimeEquals(string first, string second)
        {
            if (first == null || second == null || first.Length != second.Length) return false;
            var difference = 0;
            for (var index = 0; index < first.Length; index++)
            {
                difference |= first[index] ^ second[index];
            }
            return difference == 0;
        }

        public static void ReportAssetChanges(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets
        )
        {
            var count = importedAssets.Length + deletedAssets.Length + movedAssets.Length;
            if (count <= 0) return;
            _lastSourceActivity = EditorApplication.timeSinceStartup;
            RecordEditorInteraction(true);
            _pendingAssetChanges += count;
            _assetFlushAt = EditorApplication.timeSinceStartup + 2.0;
            QueueLiveActivityBatch("UNITY_ASSET_CHANGED", importedAssets);
            QueueLiveActivityBatch("UNITY_ASSET_DELETED", deletedAssets);
            QueueLiveActivityBatch("UNITY_ASSET_CHANGED", movedAssets);
        }

        private static void QueueLiveActivityBatch(string action, string[] assetPaths)
        {
            if (assetPaths == null) return;
            for (var index = 0; index < assetPaths.Length && index < MaximumLiveActivitiesPerBatch; index++)
            {
                QueueLiveActivity(action, assetPaths[index]);
            }
        }

        
        private static void QueueLiveActivity(string action, string sourcePath)
        {
            if (!IsConfigured()) return;
            var path = NormalizeLiveSourcePath(sourcePath);
            if (string.IsNullOrEmpty(path)) return;
            var key = action + ":" + path;
            var now = EditorApplication.timeSinceStartup;
            if (
                LastLiveActivityAt.TryGetValue(key, out var previous)
                && now - previous < LiveActivityDebounceSeconds
            ) {
                return;
            }
            LastLiveActivityAt[key] = now;
            if (LastLiveActivityAt.Count > 1000) LastLiveActivityAt.Clear();
            var sourceChange = action != "UNITY_SCENE_OPENED";
            var diff = sourceChange ? CaptureLiveSourceDiff(path) : "";
            if (sourceChange && string.IsNullOrEmpty(diff)) return;
            _ = SendLiveActivityAsync(action, path, diff);
        }

        private static string NormalizeLiveSourcePath(string sourcePath)
        {
            if (string.IsNullOrEmpty(sourcePath)) return "";
            var normalized = sourcePath.Replace("\\", "/").Trim();
            if (
                !normalized.StartsWith("Assets/", StringComparison.Ordinal)
                || normalized.Contains("../")
                || normalized.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)
                || normalized.Contains("/QLDATNSceneTracker", StringComparison.OrdinalIgnoreCase)
            ) {
                return "";
            }
            var extension = Path.GetExtension(normalized).ToLowerInvariant();
            switch (extension)
            {
                case ".asmdef":
                case ".cs":
                case ".hlsl":
                case ".json":
                case ".prefab":
                case ".shader":
                case ".unity":
                case ".yaml":
                case ".yml":
                    return normalized.Length <= 240 ? normalized : normalized.Substring(0, 240);
                default:
                    return "";
            }
        }

        private static bool TryReadLiveSource(string sourcePath, out string source)
        {
            source = "";
            try
            {
                var projectDirectory = Directory.GetParent(Application.dataPath)?.FullName;
                if (string.IsNullOrEmpty(projectDirectory)) return false;
                var fullPath = Path.GetFullPath(Path.Combine(projectDirectory, sourcePath));
                var projectRoot = Path.GetFullPath(projectDirectory) + Path.DirectorySeparatorChar;
                if (!fullPath.StartsWith(projectRoot, StringComparison.Ordinal)) return false;
                var info = new FileInfo(fullPath);
                if (!info.Exists || info.Length > MaximumLiveSourceSnapshotChars) return false;
                source = File.ReadAllText(fullPath)
                    .Replace("\r\n", "\n")
                    .Replace("\r", "\n");
                return source.Length <= MaximumLiveSourceSnapshotChars;
            }
            catch
            {
                return false;
            }
        }

        private static string CaptureLiveSourceDiff(string sourcePath)
        {
            var hasPrevious = LiveSourceSnapshots.TryGetValue(sourcePath, out var previous);
            if (!TryReadLiveSource(sourcePath, out var current))
            {
                if (!hasPrevious) return "";
                LiveSourceSnapshots.Remove(sourcePath);
                return CreateLiveSourceDiff(previous, "", false);
            }
            if (hasPrevious || LiveSourceSnapshots.Count < MaximumLiveSourceSnapshots)
            {
                LiveSourceSnapshots[sourcePath] = current;
            }
            return CreateLiveSourceDiff(previous ?? "", current, !hasPrevious);
        }

        private static string CreateLiveSourceDiff(
            string previous,
            string current,
            bool isInitial
        )
        {
            if (!isInitial && previous == current) return "";
            var previousLines = string.IsNullOrEmpty(previous)
                ? new string[0]
                : previous.Split('\n');
            var currentLines = string.IsNullOrEmpty(current)
                ? new string[0]
                : current.Split('\n');
            var prefix = 0;
            while (
                prefix < previousLines.Length
                && prefix < currentLines.Length
                && previousLines[prefix] == currentLines[prefix]
            ) {
                prefix++;
            }
            var suffix = 0;
            while (
                suffix < previousLines.Length - prefix
                && suffix < currentLines.Length - prefix
                && previousLines[previousLines.Length - 1 - suffix]
                    == currentLines[currentLines.Length - 1 - suffix]
            ) {
                suffix++;
            }

            var output = new StringBuilder(isInitial
                ? "@@ current source snapshot (initial baseline) @@"
                : "@@ source change @@");
            var contextStart = Math.Max(0, prefix - 2);
            for (var index = contextStart; index < prefix; index++)
            {
                AppendLiveDiffLine(output, ' ', currentLines[index]);
            }
            for (var index = prefix; index < previousLines.Length - suffix; index++)
            {
                AppendLiveDiffLine(output, '-', previousLines[index]);
            }
            for (var index = prefix; index < currentLines.Length - suffix; index++)
            {
                AppendLiveDiffLine(output, '+', currentLines[index]);
            }
            var suffixStart = currentLines.Length - suffix;
            for (
                var index = suffixStart;
                index < Math.Min(currentLines.Length, suffixStart + 2);
                index++
            ) {
                AppendLiveDiffLine(output, ' ', currentLines[index]);
            }

            var text = output.ToString();
            if (text.Length <= MaximumLiveSourceDiffChars) return text;
            var marker = "\n... [live diff truncated]";
            return text.Substring(0, MaximumLiveSourceDiffChars - marker.Length) + marker;
        }

        private static void AppendLiveDiffLine(StringBuilder output, char prefix, string line)
        {
            output.Append('\n');
            output.Append(prefix);
            output.Append(line);
        }

        private static async Task SendLiveActivityAsync(
            string action,
            string sourcePath,
            string diff
        )
        {
            try
            {
                var heartbeatUrl = GetTrackerUrl();
                var heartbeatUri = new Uri(heartbeatUrl);
                var endpoint = heartbeatUri.GetLeftPart(UriPartial.Authority)
                    + "/api/project-tracker/live-activity";
                var json = JsonUtility.ToJson(new LiveActivityPayload
                {
                    action = action,
                    path = sourcePath,
                    diff = string.IsNullOrEmpty(diff) ? null : diff
                });
                var timestamp = UnixTimeMilliseconds().ToString();
                var sequence = NextSequence().ToString();
                var body = Encoding.UTF8.GetBytes(json);
                using var request = new UnityWebRequest(endpoint, "POST");
                request.timeout = 5;
                request.uploadHandler = new UploadHandlerRaw(body);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader(
                    "Authorization",
                    "Device " + GetDeviceKeyId()
                );
                request.SetRequestHeader(_D(new byte[]{0x13,0x7f,0x0d,0x12,0x06,0x0d,0x1e,0x19,0xf1,0xa7,0xc5,0xf1,0xf2,0xc3,0xde,0xc0,0xda,0xaf,0xb9}, 0x4b), timestamp);
                request.SetRequestHeader(_D(new byte[]{0x13,0x7f,0x0d,0x12,0x06,0x0d,0x1e,0x19,0xf1,0xa7,0xc2,0xfd,0xee,0xd3,0xc8,0xda,0xd8,0xa7}, 0x4b), sequence);
                request.SetRequestHeader(
                    _D(new byte[]{0x13,0x7f,0x0d,0x12,0x06,0x0d,0x1e,0x19,0xf1,0xa7,0xd5,0xfd,0xe9,0xcf,0xce,0xd1}, 0x4b),
                    GetDeviceId()
                );
                request.SetRequestHeader(
                    _D(new byte[]{0x13,0x7f,0x0d,0x12,0x06,0x0d,0x1e,0x19,0xf1,0xa7,0xc2,0xf1,0xf8,0xc8,0xcc,0xc0,0xce,0xb0,0xac}, 0x4b),
                    SignRequest(
                        GetDeviceSecret(),
                        timestamp + "." + sequence + "." + json
                    )
                );
                var operation = request.SendWebRequest();
                while (!operation.isDone) await Task.Delay(50);
                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning(
                        "[QLDATN Tracker] Live activity không gửi được (HTTP "
                        + request.responseCode
                        + "): "
                        + (request.error ?? "unknown error")
                    );
                }
            }
            catch
            {
                
            }
        }

        public static void ReportBuildStarted(string target)
        {
            _isBuilding = true;
            RefreshState(true);
            QueueSend("BUILDING", "BUILD_STARTED", 1, 0, false, target);
        }

        public static void ReportBuildCompleted(
            string target,
            long durationMs,
            bool successful
        )
        {
            _isBuilding = false;
            RefreshState(true);
            QueueSend(CurrentStatus(), "BUILD_COMPLETED", 1, durationMs, successful, target);
        }

        private static void OnEditorQuitting()
        {
            if (!IsConfigured()) return;
            try
            {
                var payload = CreatePayload("OFFLINE");
                var body = JsonUtility.ToJson(payload);
                var timestamp = UnixTimeMilliseconds().ToString();
                var sequence = NextSequence().ToString();
                var secret = GetDeviceSecret();
                using var client = new WebClient();
                client.Headers[HttpRequestHeader.ContentType] = "application/json";
                client.Headers[HttpRequestHeader.Authorization] =
                    "Device " + GetDeviceKeyId();
                client.Headers[_D(new byte[]{0x13,0x7f,0x0d,0x12,0x06,0x0d,0x1e,0x19,0xf1,0xa7,0xc5,0xf1,0xf2,0xc3,0xde,0xc0,0xda,0xaf,0xb9}, 0x4b)] = timestamp;
                client.Headers[_D(new byte[]{0x13,0x7f,0x0d,0x12,0x06,0x0d,0x1e,0x19,0xf1,0xa7,0xc2,0xfd,0xee,0xd3,0xc8,0xda,0xd8,0xa7}, 0x4b)] = sequence;
                client.Headers[_D(new byte[]{0x13,0x7f,0x0d,0x12,0x06,0x0d,0x1e,0x19,0xf1,0xa7,0xd5,0xfd,0xe9,0xcf,0xce,0xd1}, 0x4b)] =
                    GetDeviceId();
                client.Headers[_D(new byte[]{0x13,0x7f,0x0d,0x12,0x06,0x0d,0x1e,0x19,0xf1,0xa7,0xc2,0xf1,0xf8,0xc8,0xcc,0xc0,0xce,0xb0,0xac}, 0x4b)] = SignRequest(
                    secret,
                    timestamp + "." + sequence + "." + body
                );
                client.UploadString(
                    GetTrackerUrl(),
                    "POST",
                    body
                );
            }
            catch
            {
                
            }
            Application.logMessageReceivedThreaded -= OnLogMessageReceived;
            DeleteSessionId();
        }

        private static double _lastErrorLogAt = 0;
        private static string _lastErrorMessage = "";

        private static void OnLogMessageReceived(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error) return;
            if (!IsConfigured()) return;

            var now = EditorApplication.timeSinceStartup;
            var message = string.IsNullOrEmpty(condition) ? "Runtime Error" : condition.Trim();
            if (message.Length > 120) message = message.Substring(0, 120);

            
            if (now - _lastErrorLogAt < 10.0 && _lastErrorMessage == message) return;
            _lastErrorLogAt = now;
            _lastErrorMessage = message;

            EditorApplication.delayCall += () =>
            {
                QueueSend(CurrentStatus(), "RUNTIME_ERROR", 1, 0, false, message);
            };
        }

        private static string LoadOrCreateSessionId()
        {
            try
            {
                if (File.Exists(SessionIdPath))
                {
                    var stored = File.ReadAllText(SessionIdPath).Trim();
                    if (stored.Length == 32) return stored;
                }
                var directory = Path.GetDirectoryName(SessionIdPath);
                if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
                var created = Guid.NewGuid().ToString("N");
                File.WriteAllText(SessionIdPath, created, new UTF8Encoding(false));
                return created;
            }
            catch
            {
                return Guid.NewGuid().ToString("N");
            }
        }

        private static void DeleteSessionId()
        {
            try
            {
                if (File.Exists(SessionIdPath)) File.Delete(SessionIdPath);
            }
            catch
            {
                
            }
        }

        private static long UnixTimeMilliseconds()
        {
            return (long)(DateTime.UtcNow - new DateTime(
                1970,
                1,
                1,
                0,
                0,
                0,
                DateTimeKind.Utc
            )).TotalMilliseconds;
        }

        private static long NextSequence()
        {
            var candidate = UnixTimeMilliseconds() * 1000;
            _lastSequence = Math.Max(_lastSequence + 1, candidate);
            return _lastSequence;
        }

        private static string SignRequest(string secret, string message)
        {
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
            return Convert.ToBase64String(
                hmac.ComputeHash(Encoding.UTF8.GetBytes(message))
            ).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        [Serializable]
        private class GitState
        {
            public string branch;
            public string revision;
            public int uncommittedFiles;
        }

        [Serializable]
        private class OfflineQueue
        {
            public List<StatusPayload> items = new List<StatusPayload>();
        }

        [Serializable]
        private class StatusPayload
        {
            public string status;
            public string context;
            public string activity;
            public bool isDirty;
            public string branch;
            public string revision;
            public int uncommittedFiles;
            public string runtimeMode;
            public string sessionId;
            public string clientVersion;
            public string deviceName;
            public EnvironmentPayload environment;
            public EventPayload eventInfo;
        }

        [Serializable]
        private class EnvironmentPayload
        {
            public string engine;
            public string operatingSystem;
            public string target;
            public int processorCount;
            public int memoryMb;
            public string graphicsDevice;
            public int graphicsMemoryMb;
            public bool editorFocused;
            public int idleSeconds;
            public bool isAfk;
            public bool autoClickDetected;
            public string autoClickReason;
            public int unproductiveClicks;
            public int secondsSinceLastEdit;
            public bool aiAgentDetected;
            public string aiAgentName;
            public string aiAgentFootprint;
            public string sourceVersion;
            public string sourceSha256;
        }

        [Serializable]
        private class EventPayload
        {
            public string type;
            public int count;
            public long durationMs;
            public bool success;
            public string label;
        }

        [Serializable]
        private class LiveActivityPayload
        {
            public string action;
            public string path;
            public string diff;
        }

        [Serializable]
        private class HeartbeatResponse
        {
            public ClientUpdatePayload clientUpdate;
            public ChallengePayload challenge;
        }

        [Serializable]
        private class ChallengePayload
        {
            public string challengeId;
            public int expiresInSeconds;
            public string prompt;
            public string captchaSvg;
        }

        [Serializable]
        private class ChallengeVerifyBody
        {
            public string challengeId;
            public string answer;
        }

        [Serializable]
        private class ChallengeErrorResponse
        {
            public string error;
        }

        private static bool _isChallenging = false;
        private static double _challengeDeadline = 0;
        private static ChallengePayload _pendingChallenge = null;

        private static bool HasPendingChallenge()
        {
            if (_pendingChallenge != null && !string.IsNullOrEmpty(_pendingChallenge.challengeId)) return true;
            var json = SessionState.GetString(SessionPendingChallengeKey, "");
            return !string.IsNullOrEmpty(json);
        }

        private static void TryHandleChallenge(string responseBody)
        {
            if (string.IsNullOrWhiteSpace(responseBody)) return;
            try
            {
                var response = JsonUtility.FromJson<HeartbeatResponse>(responseBody);
                if (response?.challenge != null && !string.IsNullOrEmpty(response.challenge.challengeId))
                {
                    
                    
                    
                    if (EditorApplication.isCompiling)
                    {
                        _pendingChallenge = response.challenge;
                        SessionState.SetString(SessionPendingChallengeKey, JsonUtility.ToJson(response.challenge));
                        Debug.Log("[QLDATN] Nhận yêu cầu xác thực phiên hiện diện trong khi Unity đang biên dịch (Compiling). Popup xác thực sẽ tự động xuất hiện ngay sau khi biên dịch xong.");
                        return;
                    }

                    if (_isChallenging && PresenceChallengeWindow.IsOpen()) return;

                    PresentChallenge(response.challenge);
                }
            }
            catch {}
        }

        private static void PresentChallenge(ChallengePayload challenge)
        {
            if (challenge == null || string.IsNullOrEmpty(challenge.challengeId)) return;
            _pendingChallenge = null;
            SessionState.EraseString(SessionPendingChallengeKey);
            _isChallenging = true;
            var timeout = challenge.expiresInSeconds > 0 ? challenge.expiresInSeconds : 60;
            
            _challengeDeadline = EditorApplication.timeSinceStartup + timeout;
            EditorApplication.Beep();
            PresenceChallengeWindow.ShowWindow(challenge, timeout);
        }

        private static void CheckAndPresentPendingChallenge()
        {
            if (EditorApplication.isCompiling) return;
            if (_isChallenging && PresenceChallengeWindow.IsOpen()) return;

            ChallengePayload payload = _pendingChallenge;
            if (payload == null || string.IsNullOrEmpty(payload.challengeId))
            {
                var savedJson = SessionState.GetString(SessionPendingChallengeKey, "");
                if (!string.IsNullOrEmpty(savedJson))
                {
                    try
                    {
                        payload = JsonUtility.FromJson<ChallengePayload>(savedJson);
                    }
                    catch {}
                }
            }

            if (payload != null && !string.IsNullOrEmpty(payload.challengeId))
            {
                PresentChallenge(payload);
            }
        }

        private class PresenceChallengeWindow : EditorWindow
        {
            private static PresenceChallengeWindow _instance;
            private ChallengePayload _challenge;
            private string _answer = "";
            private double _deadline;
            private bool _verified = false;
            private bool _wasCompiling = false;
            private double _compilingStartTime = 0;

            public static bool IsOpen()
            {
                return _instance != null;
            }

            public static void ShowWindow(ChallengePayload challenge, int timeoutSeconds = 60)
            {
                if (_instance != null)
                {
                    try { _instance.Close(); } catch {}
                }
                _instance = CreateInstance<PresenceChallengeWindow>();
                _instance._challenge = challenge;
                _instance._deadline = EditorApplication.timeSinceStartup + timeoutSeconds;
                _instance.titleContent = new GUIContent("QLDATN - Xác thực phiên làm việc");
                _instance.minSize = new Vector2(400, 180);
                _instance.maxSize = new Vector2(400, 180);
                _instance.ShowUtility();
            }

            private void OnGUI()
            {
                
                if (EditorApplication.isCompiling)
                {
                    GUILayout.Space(10);
                    EditorGUILayout.LabelField("[QLDATN] XÁC THỰC HIỆN DIỆN PHIÊN LÀM VIỆC", EditorStyles.boldLabel);
                    EditorGUILayout.HelpBox(
                        "Unity đang biên dịch mã nguồn (Compiling)... Thời gian xác thực đã được TẠM DỪNG.\n\n" +
                        "Bạn sẽ có thể nhập mã và bấm xác nhận ngay khi Unity biên dịch xong.",
                        MessageType.Info
                    );
                    GUILayout.Space(6);
                    EditorGUI.BeginDisabledGroup(true);
                    EditorGUILayout.TextField("Mã xác nhận:", "Đang đợi Unity biên dịch...");
                    GUILayout.Space(8);
                    GUI.backgroundColor = Color.gray;
                    GUILayout.Button("ĐANG BIÊN DỊCH (VUI LÒNG ĐỢI)...", GUILayout.Height(32));
                    GUI.backgroundColor = Color.white;
                    EditorGUI.EndDisabledGroup();
                    Repaint();
                    return;
                }

                var remaining = Mathf.Max(0, (float)(_deadline - EditorApplication.timeSinceStartup));
                GUILayout.Space(10);
                EditorGUILayout.LabelField("[QLDATN] XÁC THỰC HIỆN DIỆN PHIÊN LÀM VIỆC", EditorStyles.boldLabel);
                var promptText = _challenge != null && !string.IsNullOrEmpty(_challenge.prompt)
                    ? _challenge.prompt
                    : "Nhập mã hiển thị để tiếp tục ghi nhận giờ:";
                EditorGUILayout.HelpBox($"{promptText}\nThời gian còn lại: {Mathf.CeilToInt(remaining)}s", MessageType.Warning);

                GUILayout.Space(6);
                GUI.SetNextControlName("AnswerField");
                _answer = EditorGUILayout.TextField("Mã xác nhận:", _answer);
                EditorGUI.FocusTextInControl("AnswerField");

                if (Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter))
                {
                    SubmitAnswer();
                    Event.current.Use();
                }

                GUILayout.Space(8);
                GUI.backgroundColor = new Color(0.2f, 0.75f, 0.35f);
                if (GUILayout.Button("XÁC NHẬN (TÔI ĐANG LÀM VIỆC)", GUILayout.Height(32)))
                {
                    SubmitAnswer();
                }
                GUI.backgroundColor = Color.white;
                Repaint();
            }

            private void Update()
            {
                
                if (EditorApplication.isCompiling)
                {
                    if (!_wasCompiling)
                    {
                        _wasCompiling = true;
                        _compilingStartTime = EditorApplication.timeSinceStartup;
                    }
                    return; 
                }

                
                if (_wasCompiling)
                {
                    _wasCompiling = false;
                    var pausedDuration = EditorApplication.timeSinceStartup - _compilingStartTime;
                    _deadline += pausedDuration;
                    
                    _deadline = Mathf.Max((float)_deadline, (float)(EditorApplication.timeSinceStartup + 60));
                    Repaint();
                }

                if (EditorApplication.timeSinceStartup >= _deadline)
                {
                    _isChallenging = false;
                    _autoClickDetected = true;
                    Close();
                }
            }

            private void OnDestroy()
            {
                _isChallenging = false;
                _instance = null;

                
                
                
                if (EditorApplication.isCompiling)
                {
                    if (_challenge != null && !string.IsNullOrEmpty(_challenge.challengeId))
                    {
                        SessionState.SetString(SessionPendingChallengeKey, JsonUtility.ToJson(_challenge));
                    }
                    return;
                }

                if (!_verified)
                {
                    _autoClickDetected = true;
                }
            }

            private async void SubmitAnswer()
            {
                if (string.IsNullOrWhiteSpace(_answer) || _challenge == null) return;
                var verifyBody = new ChallengeVerifyBody
                {
                    challengeId = _challenge.challengeId,
                    answer = _answer.Trim(),
                };
                var json = JsonUtility.ToJson(verifyBody);
                var body = Encoding.UTF8.GetBytes(json);
                var timestamp = UnixTimeMilliseconds().ToString();
                var sequence = NextSequence().ToString();
                var secret = GetDeviceSecret();
                var signature = SignRequest(secret, timestamp + "." + sequence + "." + json);

                try
                {
                    var trackerUrl = GetTrackerUrl();
                    var trackerUri = new Uri(trackerUrl);
                    var verifyUrl = trackerUri.GetLeftPart(UriPartial.Authority)
                        + "/api/project-tracker/challenge/verify";

                    using var request = new UnityWebRequest(verifyUrl, "POST");
                    request.timeout = 10;
                    request.uploadHandler = new UploadHandlerRaw(body);
                    request.downloadHandler = new DownloadHandlerBuffer();
                    request.SetRequestHeader("Content-Type", "application/json");
                    request.SetRequestHeader("Authorization", "Device " + GetDeviceKeyId());
                    request.SetRequestHeader(_D(new byte[]{0x13,0x7f,0x0d,0x12,0x06,0x0d,0x1e,0x19,0xf1,0xa7,0xc5,0xf1,0xf2,0xc3,0xde,0xc0,0xda,0xaf,0xb9}, 0x4b), timestamp);
                    request.SetRequestHeader(_D(new byte[]{0x13,0x7f,0x0d,0x12,0x06,0x0d,0x1e,0x19,0xf1,0xa7,0xc2,0xfd,0xee,0xd3,0xc8,0xda,0xd8,0xa7}, 0x4b), sequence);
                    request.SetRequestHeader(_D(new byte[]{0x13,0x7f,0x0d,0x12,0x06,0x0d,0x1e,0x19,0xf1,0xa7,0xd5,0xfd,0xe9,0xcf,0xce,0xd1}, 0x4b), GetDeviceId());
                    request.SetRequestHeader(_D(new byte[]{0x13,0x7f,0x0d,0x12,0x06,0x0d,0x1e,0x19,0xf1,0xa7,0xc2,0xf1,0xf8,0xc8,0xcc,0xc0,0xce,0xb0,0xac}, 0x4b), signature);

                    var op = request.SendWebRequest();
                    while (!op.isDone) await Task.Delay(50);

                    if (request.result == UnityWebRequest.Result.Success)
                    {
                        _verified = true;
                        _isChallenging = false;
                        _pendingChallenge = null;
                        SessionState.EraseString(SessionPendingChallengeKey);
                        _autoClickDetected = false;
                        RecordEditorInteraction(true);
                        EditorUtility.DisplayDialog("QLDATN", "Xác thực phiên làm việc thành công!", "Đóng");
                        Close();
                    }
                    else
                    {
                        var errorMsg = "Mã xác nhận không đúng. Hệ thống đã chuyển sang IDLE.";
                        try
                        {
                            var respText = request.downloadHandler?.text;
                            if (!string.IsNullOrEmpty(respText))
                            {
                                var errObj = JsonUtility.FromJson<ChallengeErrorResponse>(respText);
                                if (!string.IsNullOrEmpty(errObj?.error))
                                {
                                    errorMsg = errObj.error;
                                }
                            }
                        }
                        catch {}
                        EditorUtility.DisplayDialog("QLDATN", errorMsg, "Đóng");
                        _isChallenging = false;
                        _pendingChallenge = null;
                        SessionState.EraseString(SessionPendingChallengeKey);
                        Close();
                    }
                }
                catch
                {
                    _isChallenging = false;
                    _pendingChallenge = null;
                    SessionState.EraseString(SessionPendingChallengeKey);
                    Close();
                }
            }
        }

        [Serializable]
        private class ClientUpdatePayload
        {
            public string platform;
            public string version;
            public string sha256;
            public string url;
            public string signature;
        }

        [MenuItem("QLDATN/Đồng bộ tiến độ ngay (Force Sync) &#s", false, 1)]
        public static void MenuForceSync()
        {
            if (!IsConfigured())
            {
                EditorUtility.DisplayDialog(
                    "QLDATN Tracker",
                    "Chưa cấu hình liên kết dự án. Vui lòng kiểm tra mã đăng ký hoặc thiết bị.",
                    "Đóng"
                );
                return;
            }
            RefreshState(true);
            _lastKnownDirty = _isDirty;
            _lastHeartbeat = EditorApplication.timeSinceStartup;
            QueueSend(CurrentStatus());
            EditorUtility.DisplayDialog(
                "QLDATN Tracker",
                "Đã gửi tín hiệu đồng bộ tiến độ lên máy chủ!",
                "Đóng"
            );
        }

        [MenuItem("QLDATN/Kiểm tra trạng thái (Status)", false, 2)]
        public static void MenuShowStatus()
        {
            var configured = IsConfigured();
            var creds = LoadProjectCredentials();
            var sceneName = string.IsNullOrEmpty(_scene) ? "Chưa mở Scene" : _scene;
            var branchName = string.IsNullOrEmpty(_branch) ? "N/A" : _branch;
            var rev = string.IsNullOrEmpty(_revision)
                ? "N/A"
                : (_revision.Length > 8 ? _revision.Substring(0, 8) : _revision);
            var trackerUrl = GetTrackerUrl();
            var deviceId = GetDeviceId();
            var projectInfo = (creds != null && !string.IsNullOrEmpty(creds.projectName))
                ? $"{creds.projectName} ({creds.groupCode ?? "N/A"})"
                : (configured ? "Đã liên kết" : "Chưa liên kết");

            var message = $"Trạng thái: {(configured ? "Đã liên kết" : "Chưa liên kết")}\n"
                + $"Dự án: {projectInfo}\n"
                + $"Scene hiện tại: {sceneName}\n"
                + $"Git Branch: {branchName}\n"
                + $"Commit: {rev}\n"
                + $"File chưa commit: {_uncommittedFiles}\n"
                + $"Hàng đợi ngoại tuyến: {PendingPayloads.Count} bản tin\n"
                + $"Server: {(string.IsNullOrEmpty(trackerUrl) ? "N/A" : trackerUrl)}\n"
                + $"Thiết bị ID: {(string.IsNullOrEmpty(deviceId) ? "N/A" : deviceId)}\n"
                + $"Client Version: {ClientVersion}";

            var choice = EditorUtility.DisplayDialogComplex(
                "QLDATN Tracker Status",
                message,
                "Đồng bộ ngay",
                "Đóng",
                "Mở Dashboard"
            );
            if (choice == 0)
            {
                MenuForceSync();
            }
            else if (choice == 2)
            {
                MenuOpenDashboard();
            }
        }

        [MenuItem("QLDATN/Hủy liên kết dự án này (Unlink)", false, 3)]
        public static void MenuUnlinkProject()
        {
            if (!IsConfigured())
            {
                EditorUtility.DisplayDialog(
                    "QLDATN Tracker",
                    "Dự án này chưa được liên kết với máy chủ QLDATN.",
                    "Đóng"
                );
                return;
            }

            var confirm = EditorUtility.DisplayDialog(
                "Xác nhận hủy liên kết QLDATN Tracker",
                "Bạn có chắc muốn hủy liên kết dự án Unity này khỏi hệ thống QLDATN Tracker không?\n\nSau khi hủy, các thao tác trong dự án này sẽ không còn được ghi nhận lên máy chủ cho đến khi liên kết lại.",
                "Hủy liên kết",
                "Không"
            );
            if (!confirm) return;

            UnlinkCurrentProject();
            EditorUtility.DisplayDialog(
                "QLDATN Tracker",
                "Đã hủy liên kết dự án thành công. Dự án hiện ở trạng thái Chưa liên kết.",
                "Đóng"
            );
        }

        private static void UnlinkCurrentProject()
        {
            try
            {
                var creds = LoadProjectCredentials();
                var projectId = creds?.projectId;
                _cachedProjectCredentials = null;

                var projectDirectory = Directory.GetParent(Application.dataPath)?.FullName ?? Application.dataPath;
                var localConfigPath = Path.Combine(projectDirectory, LocalProjectConfigPath);
                if (File.Exists(localConfigPath)) File.Delete(localConfigPath);

                if (File.Exists(ProjectCredentialsPath)) File.Delete(ProjectCredentialsPath);

                EditorPrefs.DeleteKey(GetProjectPrefKey(TrackerUrlPreference));
                EditorPrefs.DeleteKey(GetProjectPrefKey(DeviceSecretPreference));
                EditorPrefs.DeleteKey(GetProjectPrefKey(DeviceKeyIdPreference));
                EditorPrefs.DeleteKey(GetProjectPrefKey(DeviceIdPreference));
                EditorPrefs.DeleteKey(GetProjectPrefKey(EnrollmentCodePreference));
                EditorPrefs.DeleteKey(GetProjectPrefKey(PendingUpdatePreference));
                EditorPrefs.DeleteKey(PendingUpdatePreference);

                var registryPath = GetGlobalProjectsRegistryPath();
                if (!string.IsNullOrEmpty(registryPath) && File.Exists(registryPath))
                {
                    var regJson = File.ReadAllText(registryPath);
                    var reg = JsonUtility.FromJson<GlobalProjectsRegistry>(regJson);
                    if (reg != null && reg.projects != null)
                    {
                        reg.projects.RemoveAll(p =>
                            (!string.IsNullOrEmpty(projectId) && p.projectId == projectId)
                            || (!string.IsNullOrEmpty(p.workspacePath) && string.Equals(Path.GetFullPath(p.workspacePath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), Path.GetFullPath(projectDirectory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
                        );
                        File.WriteAllText(registryPath, JsonUtility.ToJson(reg, true));
                    }
                }

                PendingPayloads.Clear();
                DeleteSessionId();
            }
            catch {}
        }

        [MenuItem("QLDATN/Mở trang quản lý dự án (Open Dashboard)", false, 4)]
        public static void MenuOpenDashboard()
        {
            var url = GetTrackerUrl();
            if (string.IsNullOrEmpty(url))
            {
                EditorUtility.DisplayDialog(
                    "QLDATN Tracker",
                    "Chưa có cấu hình máy chủ QLDATN Tracker.",
                    "Đóng"
                );
                return;
            }
            try
            {
                var uri = new Uri(url);
                var dashboardUrl = uri.GetLeftPart(UriPartial.Authority) + "/app";
                Application.OpenURL(dashboardUrl);
            }
            catch (Exception ex)
            {
                EditorUtility.DisplayDialog(
                    "QLDATN Tracker",
                    "Không thể mở URL: " + ex.Message,
                    "Đóng"
                );
            }
        }

        [MenuItem("QLDATN/Mở thư mục dữ liệu Tracker (Open Tracker Folder)", false, 4)]
        public static void MenuOpenDataFolder()
        {
            var trackerFolder = Path.Combine(Directory.GetCurrentDirectory(), "Library", "QLDATNTracker");
            if (!Directory.Exists(trackerFolder)) Directory.CreateDirectory(trackerFolder);
            EditorUtility.RevealInFinder(trackerFolder);
        }
    }

    public class QLDATNAssetTracker : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] _movedFromAssetPaths
        )
        {
            SceneTracker.ReportAssetChanges(importedAssets, deletedAssets, movedAssets);
        }
    }

    public class QLDATNBuildTracker : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        public int callbackOrder => 10000;

        public void OnPreprocessBuild(BuildReport report)
        {
            SceneTracker.ReportBuildStarted(report.summary.platform.ToString());
        }

        public void OnPostprocessBuild(BuildReport report)
        {
            SceneTracker.ReportBuildCompleted(
                report.summary.platform.ToString(),
                (long)report.summary.totalTime.TotalMilliseconds,
                report.summary.result == BuildResult.Succeeded
            );
        }
    }
}
#endif
