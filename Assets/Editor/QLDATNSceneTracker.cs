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
        private const double RecentSourceActivitySeconds = 90.0;
        private const string ClientVersion = "qldatn-unity-3.10.0";
        private static readonly string PendingUpdatePreference = _D(new byte[]{0x1a,0x1e,0x1d,0x21,0x33,0x20,0x2a,0x2c,0xd1,0xc5,0xdb,0xdd,0xdc,0xf2,0xf2,0xe0,0xe9,0x83,0x8a,0x9b,0x92,0x8c,0xba,0xbc,0xb6,0xb4,0x45,0x41,0x41,0x51,0x42,0x71,0x7b,0x76,0x78,0x14,0x02}, 0x4b);
        private const int MaximumOfflinePayloads = 50;
        private const string TrackerFileName = "QLDATNSceneTracker.cs";
        private static readonly string BranchRecoveryHookMarker = _D(new byte[]{0x68,0x72,0x08,0x2c,0x23,0x2f,0x21,0x32,0xdc,0xdf,0xdf,0xd1,0xcb,0xff,0xf2,0xe0,0xe9,0x83,0x8a,0x9b,0x92,0x8c,0xba,0xbc,0xbc,0xa9,0x55,0x57,0x4c,0x5e,0x58,0x67,0x60,0x7d,0x6c,0x14}, 0x4b);
        private const double LiveActivityDebounceSeconds = 0.35;
        private const int MaximumLiveActivitiesPerBatch = 24;
        private const int MaximumLiveSourceSnapshotChars = 96000;
        private const int MaximumLiveSourceDiffChars = 8000;
        private const int MaximumLiveSourceSnapshots = 500;
        private const double ScreenshotIntervalSeconds = 15.0 * 60.0;
        private static readonly double[] RetryDelaysSeconds = { 2.0, 5.0, 15.0 };

        private static readonly string ProjectCredentialsPath = Path.Combine(
            "Library",
            "QLDATNTracker",
            "credentials.json"
        );

        [Serializable]
        private class ProjectCredentials
        {
            public string trackerUrl;
            public string deviceSecret;
            public string deviceKeyId;
            public string deviceId;
            public string enrollmentCode;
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

        private static ProjectCredentials LoadProjectCredentials()
        {
            if (_cachedProjectCredentials != null
                && !string.IsNullOrEmpty(_cachedProjectCredentials.deviceKeyId)
                && !string.IsNullOrEmpty(_cachedProjectCredentials.deviceSecret))
            {
                return _cachedProjectCredentials;
            }

            try
            {
                if (File.Exists(ProjectCredentialsPath))
                {
                    var json = File.ReadAllText(ProjectCredentialsPath);
                    var creds = JsonUtility.FromJson<ProjectCredentials>(json);
                    if (creds != null && !string.IsNullOrEmpty(creds.deviceKeyId) && !string.IsNullOrEmpty(creds.deviceSecret))
                    {
                        _cachedProjectCredentials = creds;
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
            }
            else if (!string.IsNullOrEmpty(EditorPrefs.GetString(DeviceKeyIdPreference)))
            {
                _cachedProjectCredentials = new ProjectCredentials
                {
                    trackerUrl = EditorPrefs.GetString(TrackerUrlPreference),
                    deviceSecret = EditorPrefs.GetString(DeviceSecretPreference),
                    deviceKeyId = EditorPrefs.GetString(DeviceKeyIdPreference),
                    deviceId = EditorPrefs.GetString(DeviceIdPreference),
                    enrollmentCode = EditorPrefs.GetString(EnrollmentCodePreference)
                };
            }

            if (_cachedProjectCredentials != null)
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
                        File.WriteAllText(ProjectCredentialsPath, JsonUtility.ToJson(_cachedProjectCredentials, true));
                    }
                }
                catch {}
                return _cachedProjectCredentials;
            }

            return null;
        }

        private static string GetTrackerUrl()
        {
            return LoadProjectCredentials()?.trackerUrl ?? EditorPrefs.GetString(TrackerUrlPreference);
        }

        private static string GetDeviceSecret()
        {
            return LoadProjectCredentials()?.deviceSecret ?? EditorPrefs.GetString(DeviceSecretPreference);
        }

        private static string GetDeviceKeyId()
        {
            return LoadProjectCredentials()?.deviceKeyId ?? EditorPrefs.GetString(DeviceKeyIdPreference);
        }

        private static string GetDeviceId()
        {
            return LoadProjectCredentials()?.deviceId ?? EditorPrefs.GetString(DeviceIdPreference);
        }

        private static string GetPendingUpdateVersion()
        {
            var key = GetProjectPrefKey(PendingUpdatePreference);
            var version = EditorPrefs.GetString(key);
            if (string.IsNullOrEmpty(version))
            {
                version = EditorPrefs.GetString(PendingUpdatePreference);
            }
            return version;
        }

        private static void SetPendingUpdateVersion(string version)
        {
            EditorPrefs.SetString(GetProjectPrefKey(PendingUpdatePreference), version);
            EditorPrefs.SetString(PendingUpdatePreference, version);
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
        private static double _lastHeartbeat;
        private static double _lastGitRefresh = -GitRefreshSeconds;
        private static double _lastSourceActivity = -RecentSourceActivitySeconds;
        private static long _lastSequence;
        private static bool _updateCompilationFailed;
        private static bool _gitRefreshInFlight;
        private static readonly object GitStateLock = new object();
        private static GitState _pendingGitState;
        private static readonly Dictionary<string, double> LastLiveActivityAt =
            new Dictionary<string, double>();
        private static readonly Dictionary<string, string> LiveSourceSnapshots =
            new Dictionary<string, string>();
        private static double _lastScreenshotCheck;
        private static bool _isCapturingScreenshot;
        private static int _screenshotsCaptured;

        static SceneTracker()
        {
            _screenshotsCaptured = SessionState.GetInt("QLDATN_SCREENSHOTS_CAPTURED", 0);
            ScheduleBranchRecoveryCache();
            RestorePendingPayloads();
            EditorApplication.update += OnEditorUpdate;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorSceneManager.sceneOpened += OnSceneChanged;
            EditorSceneManager.sceneClosed += OnSceneClosed;
            EditorSceneManager.sceneSaved += OnSceneSaved;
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
                QueueSend(CurrentStatus());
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

            
            if (now - _lastScreenshotCheck >= 5.0)
            {
                _lastScreenshotCheck = now;
                CheckAndTriggerScreenshot();
            }

            if (_pendingAssetChanges > 0 && now >= _assetFlushAt)
            {
                _pendingAssetChanges = 0;
                RefreshState(false);
                
                QueueSend(CurrentStatus(), "ASSETS_CHANGED", 1);
            }
            var active = EditorSceneManager.GetActiveScene();
            var dirtyNow = active.IsValid() && active.isDirty;
            if (dirtyNow != _lastKnownDirty)
            {
                RefreshState(false);
                _lastKnownDirty = _isDirty;
                _lastHeartbeat = EditorApplication.timeSinceStartup;
                QueueSend(CurrentStatus());
            }

            if (now - _lastHeartbeat < HeartbeatSeconds) return;
            RefreshState(now - _lastGitRefresh >= GitRefreshSeconds);
            _lastKnownDirty = _isDirty;
            _lastHeartbeat = now;
            QueueSend(CurrentStatus());
        }

        private static void OnSceneChanged(Scene _sceneValue, OpenSceneMode _mode)
        {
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
            RefreshState(false);
            _lastKnownDirty = _isDirty;
            QueueSend(CurrentStatus(), "SCENE_SAVED", 1);
            QueueLiveActivity("UNITY_SCENE_SAVED", _sceneValue.path);
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            RefreshState(false);
            if (state == PlayModeStateChange.EnteredPlayMode)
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

        private static void RefreshState(bool refreshGit)
        {
            var active = EditorSceneManager.GetActiveScene();
            _isDirty = active.IsValid() && active.isDirty;
            _scene = !active.IsValid()
                ? ""
                : !string.IsNullOrEmpty(active.path)
                    ? active.path
                    : !string.IsNullOrEmpty(active.name)
                        ? active.name
                        : "(Untitled Scene)";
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
                    && source.Contains(_D(new byte[]{0x1a,0x1e,0x1d,0x21,0x33,0x20,0x2a,0x2c,0xd1,0xc5,0xdb,0xdd,0xdc,0xf2,0xf2,0xe0,0xe9,0x83,0x8a,0x9b,0x92,0x8c,0xba,0xb9,0xa1,0xb6}, 0x4b));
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
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "PLAYING";
            if (_isDirty || HasRecentSourceActivity()) return "EDITING";
            if (!IsEditorFocused()) return "BACKGROUND";
            if (_uncommittedFiles > 0) return "UNCOMMITTED";
            return string.IsNullOrEmpty(_scene) ? "SAFE" : "VIEWING";
        }

        private static string CurrentActivity()
        {
            if (_isBuilding) return "Đang build";
            if (EditorApplication.isCompiling) return "Đang biên dịch";
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "Đang chạy Play Mode";
            if (_isDirty) return "Đang chỉnh sửa scene";
            if (HasRecentSourceActivity()) return "Source/asset vừa được thay đổi";
            if (!IsEditorFocused()) return "Unity Editor chạy nền";
            return string.IsNullOrEmpty(_scene) ? "Unity Editor" : "Đang xem scene";
        }

        private static string RuntimeMode()
        {
            if (_isBuilding) return "BUILD";
            if (EditorApplication.isCompiling) return "COMPILE";
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "PLAY";
            if (EditorApplication.isPaused) return "PAUSED";
            if (_isDirty || HasRecentSourceActivity()) return "EDIT";
            if (!IsEditorFocused()) return "BACKGROUND";
            return "EDIT";
        }

        private static bool HasRecentSourceActivity()
        {
            return EditorApplication.timeSinceStartup - _lastSourceActivity
                <= RecentSourceActivitySeconds;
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
                    aiAgentDetected = agentScan.detected,
                    aiAgentName = agentScan.name,
                    aiAgentFootprint = agentScan.footprint,
                    sourceVersion = ClientVersion,
                    sourceSha256 = ComputeSourceSha256(),
                    screenshotsCaptured = _screenshotsCaptured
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
                        Debug.LogWarning(
                            "[QLDATN Tracker] Không thể đồng bộ (HTTP "
                            + request.responseCode
                            + "): "
                            + serverMessage
                        );
                        
                        
                        await TryApplyUpdate(responseBody);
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
            if (
                update == null
                || update.platform != "UNITY"
                || update.version == ClientVersion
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

        private static void CheckAndTriggerScreenshot()
        {
            if (!IsConfigured() || _isCapturingScreenshot) return;
            if (!IsEditorFocused()) return;

            var lastAtStr = SessionState.GetString("QLDATN_LAST_SCREENSHOT_AT", "");
            long lastAtMs = 0;
            long.TryParse(lastAtStr, out lastAtMs);
            var nowMs = UnixTimeMilliseconds();

            if (lastAtMs == 0)
            {
                
                var initialAtMs = nowMs - (long)((ScreenshotIntervalSeconds - 30.0) * 1000);
                SessionState.SetString("QLDATN_LAST_SCREENSHOT_AT", initialAtMs.ToString());
                return;
            }

            if (nowMs - lastAtMs < (long)(ScreenshotIntervalSeconds * 1000))
            {
                return;
            }

            SessionState.SetString("QLDATN_LAST_SCREENSHOT_AT", nowMs.ToString());
            _ = CaptureAndUploadScreenshotAsync(false);
        }

        private static string CaptureScreenshotBase64()
        {
            try
            {
                if (Application.platform == RuntimePlatform.WindowsEditor || Environment.OSVersion.Platform == PlatformID.Win32NT)
                {
                    var psScript = "$ErrorActionPreference = 'SilentlyContinue'; "
                        + "Add-Type -AssemblyName System.Windows.Forms; "
                        + "Add-Type -AssemblyName System.Drawing; "
                        + "$bounds = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds; "
                        + "$bmp = New-Object System.Drawing.Bitmap($bounds.Width, $bounds.Height); "
                        + "$gfx = [System.Drawing.Graphics]::FromImage($bmp); "
                        + "$gfx.CopyFromScreen($bounds.Location, [System.Drawing.Point]::Empty, $bounds.Size); "
                        + "$targetW = 800; "
                        + "$targetH = [int]($bounds.Height * ($targetW / $bounds.Width)); "
                        + "$resized = New-Object System.Drawing.Bitmap($targetW, $targetH); "
                        + "$rgfx = [System.Drawing.Graphics]::FromImage($resized); "
                        + "$rgfx.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic; "
                        + "$rgfx.DrawImage($bmp, 0, 0, $targetW, $targetH); "
                        + "$ms = New-Object System.IO.MemoryStream; "
                        + "$codec = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object { $_.FormatDescription -eq 'JPEG' }; "
                        + "$p = New-Object System.Drawing.Imaging.EncoderParameters(1); "
                        + "$p.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter([System.Drawing.Imaging.Encoder]::Quality, [long]55); "
                        + "$resized.Save($ms, $codec, $p); "
                        + "[Convert]::ToBase64String($ms.ToArray()); "
                        + "$gfx.Dispose(); $bmp.Dispose(); $rgfx.Dispose(); $resized.Dispose(); $ms.Dispose()";

                    var encodedCommand = Convert.ToBase64String(Encoding.Unicode.GetBytes(psScript));
                    var startInfo = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "powershell.exe",
                        Arguments = "-NoProfile -NonInteractive -WindowStyle Hidden -EncodedCommand " + encodedCommand,
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = false,
                        CreateNoWindow = true
                    };
                    using var process = System.Diagnostics.Process.Start(startInfo);
                    if (process == null) return null;
                    var output = process.StandardOutput.ReadToEnd().Trim();
                    if (!process.WaitForExit(20000))
                    {
                        process.Kill();
                        return null;
                    }
                    return output;
                }
                else if (Application.platform == RuntimePlatform.OSXEditor)
                {
                    var tmpFile = Path.Combine(Path.GetTempPath(), "qldatn_unity_screen_" + Guid.NewGuid().ToString("N") + ".jpg");
                    var startInfo = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "screencapture",
                        Arguments = "-x -t jpg \"" + tmpFile + "\"",
                        UseShellExecute = false,
                        RedirectStandardOutput = false,
                        RedirectStandardError = false,
                        CreateNoWindow = true
                    };
                    using var process = System.Diagnostics.Process.Start(startInfo);
                    if (process != null && process.WaitForExit(10000) && File.Exists(tmpFile))
                    {
                        try
                        {
                            var bytes = File.ReadAllBytes(tmpFile);
                            File.Delete(tmpFile);
                            if (bytes.Length > 5000)
                            {
                                return Convert.ToBase64String(bytes);
                            }
                        }
                        catch {}
                    }
                }
                else if (Application.platform == RuntimePlatform.LinuxEditor)
                {
                    var tmpFile = Path.Combine(Path.GetTempPath(), "qldatn_unity_screen_" + Guid.NewGuid().ToString("N") + ".jpg");
                    var startInfo = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "sh",
                        Arguments = "-c \"import -window root -resize 800x -quality 55 '" + tmpFile + "' 2>/dev/null || scrot -q 55 '" + tmpFile + "' 2>/dev/null\"",
                        UseShellExecute = false,
                        RedirectStandardOutput = false,
                        RedirectStandardError = false,
                        CreateNoWindow = true
                    };
                    using var process = System.Diagnostics.Process.Start(startInfo);
                    if (process != null && process.WaitForExit(15000) && File.Exists(tmpFile))
                    {
                        try
                        {
                            var bytes = File.ReadAllBytes(tmpFile);
                            File.Delete(tmpFile);
                            if (bytes.Length > 0)
                            {
                                return Convert.ToBase64String(bytes);
                            }
                        }
                        catch {}
                    }
                }
            }
            catch
            {
                
            }
            return null;
        }

        private static async Task CaptureAndUploadScreenshotAsync(bool manual = false)
        {
            if (_isCapturingScreenshot) return;
            _isCapturingScreenshot = true;
            try
            {
                var imageBase64 = await Task.Run(() => CaptureScreenshotBase64());
                if (string.IsNullOrEmpty(imageBase64) || imageBase64.Length < 100)
                {
                    if (manual)
                    {
                        Debug.LogWarning("[QLDATN Tracker] Không thể chụp ảnh màn hình trên môi trường hiện tại.");
                    }
                    return;
                }

                var activeScene = EditorSceneManager.GetActiveScene();
                var sceneName = string.IsNullOrEmpty(activeScene.name) ? "Untitled" : activeScene.name;
                var windowTitle = "Unity - " + Application.productName + " - " + sceneName + " (" + Application.unityVersion + ")";

                var platform = "win32";
                if (Application.platform == RuntimePlatform.LinuxEditor) platform = "linux";
                else if (Application.platform == RuntimePlatform.OSXEditor) platform = "darwin";

                var payload = JsonUtility.ToJson(new ScreenshotUploadPayload
                {
                    imageBase64 = imageBase64,
                    windowTitle = windowTitle.Length <= 200 ? windowTitle : windowTitle.Substring(0, 200),
                    platform = platform,
                    capturedAt = DateTime.UtcNow.ToString("o")
                });

                var timestamp = UnixTimeMilliseconds().ToString();
                var sequence = NextSequence().ToString();
                var secret = GetDeviceSecret();
                var signature = SignRequest(secret, timestamp + "." + sequence + "." + payload);

                var heartbeatUrl = GetTrackerUrl();
                var heartbeatUri = new Uri(heartbeatUrl);
                var endpoint = heartbeatUri.GetLeftPart(UriPartial.Authority) + _D(new byte[]{0x64,0x33,0x29,0x09,0x48,0x1e,0x07,0x13,0xe9,0xef,0xf2,0xec,0xb2,0xd2,0xdf,0xd5,0xd8,0xa9,0xac,0xa2,0xf8,0xad,0x86,0x9e,0x96,0x9f,0x6f,0x7b,0x67,0x79,0x69,0x57}, 0x4b);

                var body = Encoding.UTF8.GetBytes(payload);
                using var request = new UnityWebRequest(endpoint, "POST");
                request.timeout = 25;
                request.uploadHandler = new UploadHandlerRaw(body);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("Authorization", "Device " + GetDeviceKeyId());
                request.SetRequestHeader(_D(new byte[]{0x13,0x7f,0x0d,0x12,0x06,0x0d,0x1e,0x19,0xf1,0xa7,0xc5,0xf1,0xf2,0xc3,0xde,0xc0,0xda,0xaf,0xb9}, 0x4b), timestamp);
                request.SetRequestHeader(_D(new byte[]{0x13,0x7f,0x0d,0x12,0x06,0x0d,0x1e,0x19,0xf1,0xa7,0xc2,0xfd,0xee,0xd3,0xc8,0xda,0xd8,0xa7}, 0x4b), sequence);
                request.SetRequestHeader(_D(new byte[]{0x13,0x7f,0x0d,0x12,0x06,0x0d,0x1e,0x19,0xf1,0xa7,0xd5,0xfd,0xe9,0xcf,0xce,0xd1}, 0x4b), GetDeviceId());
                request.SetRequestHeader(_D(new byte[]{0x13,0x7f,0x0d,0x12,0x06,0x0d,0x1e,0x19,0xf1,0xa7,0xc2,0xf1,0xf8,0xc8,0xcc,0xc0,0xce,0xb0,0xac}, 0x4b), signature);

                var operation = request.SendWebRequest();
                while (!operation.isDone) await Task.Delay(50);

                if (request.result == UnityWebRequest.Result.Success)
                {
                    _screenshotsCaptured += 1;
                    SessionState.SetInt("QLDATN_SCREENSHOTS_CAPTURED", _screenshotsCaptured);
                    if (manual)
                    {
                        Debug.Log("[QLDATN Tracker] Đã chụp và đồng bộ ảnh minh chứng màn hình thành công (" + _screenshotsCaptured + " ảnh đã lưu).");
                    }
                }
                else if (manual)
                {
                    Debug.LogWarning("[QLDATN Tracker] Gửi ảnh minh chứng không thành công: " + (request.downloadHandler?.text ?? request.error));
                }
            }
            catch (Exception ex)
            {
                if (manual)
                {
                    Debug.LogError("[QLDATN Tracker] Lỗi khi chụp ảnh minh chứng: " + ex.Message);
                }
            }
            finally
            {
                _isCapturingScreenshot = false;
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
            public bool aiAgentDetected;
            public string aiAgentName;
            public string aiAgentFootprint;
            public string sourceVersion;
            public string sourceSha256;
            public int screenshotsCaptured;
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

        [Serializable]
        private class ScreenshotUploadPayload
        {
            public string imageBase64;
            public string windowTitle;
            public string platform;
            public string capturedAt;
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

        [MenuItem("QLDATN/Chụp ảnh minh chứng ngay (Capture Screenshot)", false, 2)]
        public static void MenuCaptureScreenshot()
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
            _ = CaptureAndUploadScreenshotAsync(true);
        }

        [MenuItem("QLDATN/Kiểm tra trạng thái (Status)", false, 3)]
        public static void MenuShowStatus()
        {
            var configured = IsConfigured();
            var sceneName = string.IsNullOrEmpty(_scene) ? "Chưa mở Scene" : _scene;
            var branchName = string.IsNullOrEmpty(_branch) ? "N/A" : _branch;
            var rev = string.IsNullOrEmpty(_revision)
                ? "N/A"
                : (_revision.Length > 8 ? _revision.Substring(0, 8) : _revision);
            var trackerUrl = GetTrackerUrl();
            var deviceId = GetDeviceId();

            var message = $"Trạng thái: {(configured ? "Đã liên kết" : "Chưa liên kết")}\n"
                + $"Scene hiện tại: {sceneName}\n"
                + $"Git Branch: {branchName}\n"
                + $"Commit: {rev}\n"
                + $"File chưa commit: {_uncommittedFiles}\n"
                + $"Ảnh minh chứng: {_screenshotsCaptured} ảnh đã lưu (mỗi 15 phút)\n"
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
