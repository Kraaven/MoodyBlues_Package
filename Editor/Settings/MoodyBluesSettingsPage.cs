using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace MoodyBlues.EditorTools
{
    /// <summary>
    /// The UI Toolkit view of Project Settings > MoodyBlues. It is built once; <see cref="Apply"/> copies a
    /// <see cref="SettingsState"/> into it, and all wording comes from <see cref="MoodyBluesSettingsText"/>.
    /// This class gathers the state (keys, tests, .env, git, the active scene) and runs the buttons.
    ///
    /// Nothing here runs per repaint. The page re-reads the keys and the .env file when it opens, when the Editor
    /// window gets focus, and after its own changes; the active scene when the scene changes.
    /// </summary>
    internal sealed class MoodyBluesSettingsPage
    {
        public const string DashboardUrl = "https://moodyblues.kraaven.net/projects";

        private const string StyleSheetName = "MoodyBluesSettings";
        private const string FoldoutPrefix = "MoodyBlues.SettingsPage.Foldout.";
        private const long SlowCheckMilliseconds = 250;
        private const float NarrowWidth = 520f;
        private static readonly TimeSpan SceneCheckTimeout = TimeSpan.FromSeconds(10);

        // Scenes whose hash was slow to compute: they are only checked when the user asks.
        private static readonly HashSet<string> SlowScenes = new HashSet<string>();

        // The server's answer per upload key, scene ID and scene hash. Lives as long as the Editor session's domain.
        private static readonly Dictionary<string, bool> UploadRequiredCache = new Dictionary<string, bool>();

        private static MoodyBluesSettingsPage _current;

        /// <summary>Where the page reads keys from. Replaceable so a test or a screenshot run can feed it fake keys without touching the real .env.</summary>
        internal static Func<string, string> ReadKey = MoodyBluesEnvFile.Read;
        internal static Func<string, bool> KeyFromEnvironment = MoodyBluesEnvFile.IsFromEnvironment;
        internal static Func<string> FindEnvFile = MoodyBluesEnvFile.FindProjectFile;

        private readonly SettingsState _state = new SettingsState();
        private readonly KeyRow _recordRow = new KeyRow();
        private readonly KeyRow _uploadRow = new KeyRow();
        private readonly VisualElement _root;

        private Label _dot, _statusText, _projectLabel, _serverLabel;
        private Label _savedIn, _gitStatus, _gitMark;
        private Button _reveal, _testAgain;
        private Label _sceneName, _recorderMark, _recorderText, _uploadMark, _uploadText, _sceneReason, _sceneHelp;
        private Button _setUp, _upload, _check;
        private Toggle _hooks;
        private Label _hooksWarning, _configText;
        private Button _configButton;

        private int _sceneGeneration;
        private int _gitGeneration;
        private bool _active;

        private sealed class KeyRow
        {
            public KeyState State;
            public string EnvironmentName;
            public string Raw = "";
            public MoodyBluesConnection Connection;
            public int TestGeneration;
            public bool Editing;
            public Label Mask, Mark, Status, MarkBelow, StatusBelow, Detail, EditError;
            public Button Replace;
            public VisualElement Editor;
            public TextField Field;
            public Button Remove;
        }

        private MoodyBluesSettingsPage(VisualElement root)
        {
            _root = root;
            _recordRow.State = _state.Record;
            _recordRow.EnvironmentName = MoodyBluesEnvFile.RecordKeyName;
            _uploadRow.State = _state.Upload;
            _uploadRow.EnvironmentName = MoodyBluesEnvFile.UploadKeyName;
            _state.ProjectRoot = MoodyBluesEnvFile.ProjectRoot;
        }

        // ---- Opening and closing ------------------------------------------------------------------

        public static void Activate(VisualElement root)
        {
            var page = new MoodyBluesSettingsPage(root);
            page.Build();
            _current = page;
            page.Subscribe();
            page.Reload(forceTests: false);
        }

        public static void Deactivate()
        {
            _current?.Unsubscribe();
            _current = null;
        }

        /// <summary>Re-reads everything, as when the window gets focus. For tools and tests that change keys behind the page's back.</summary>
        internal static void RefreshOpenPage() => _current?.Reload(forceTests: false);

        private void Subscribe()
        {
            _active = true;
            EditorApplication.focusChanged += OnFocusChanged;
            EditorSceneManager.sceneOpened += OnSceneEvent;
            EditorSceneManager.sceneSaved += OnSceneSaved;
            EditorSceneManager.sceneClosed += OnSceneClosed;
            EditorSceneManager.newSceneCreated += OnNewScene;
            EditorSceneManager.activeSceneChangedInEditMode += OnActiveSceneChanged;
            EditorSceneManager.sceneDirtied += OnSceneSaved;
            MoodyBluesSceneExport.UploadFinished += OnUploadFinished;
        }

        private void Unsubscribe()
        {
            _active = false;
            EditorApplication.focusChanged -= OnFocusChanged;
            EditorSceneManager.sceneOpened -= OnSceneEvent;
            EditorSceneManager.sceneSaved -= OnSceneSaved;
            EditorSceneManager.sceneClosed -= OnSceneClosed;
            EditorSceneManager.newSceneCreated -= OnNewScene;
            EditorSceneManager.activeSceneChangedInEditMode -= OnActiveSceneChanged;
            EditorSceneManager.sceneDirtied -= OnSceneSaved;
            MoodyBluesSceneExport.UploadFinished -= OnUploadFinished;
        }

        private void OnFocusChanged(bool focused)
        {
            if (focused) Reload(forceTests: false);
        }

        private void OnSceneEvent(Scene scene, OpenSceneMode mode) => RefreshScene();
        private void OnSceneSaved(Scene scene) => RefreshScene();
        private void OnSceneClosed(Scene scene) => RefreshScene();
        private void OnNewScene(Scene scene, NewSceneSetup setup, NewSceneMode mode) => RefreshScene();
        private void OnActiveSceneChanged(Scene previous, Scene next) => RefreshScene();

        private void OnUploadFinished()
        {
            UploadRequiredCache.Clear();
            RefreshScene();
        }

        // ---- Gathering state ----------------------------------------------------------------------

        /// <summary>Reads the keys and the .env file again, starts any test that is not remembered, and refreshes git and the scene.</summary>
        private void Reload(bool forceTests)
        {
            if (!_active) return;

            _state.EnvFilePath = FindEnvFile();
            LoadKey(_recordRow, forceTests);
            LoadKey(_uploadRow, forceTests);
            RefreshGit();
            RefreshScene();
            Apply();
        }

        private void LoadKey(KeyRow row, bool force)
        {
            KeyState key = row.State;
            string previous = row.Raw;
            row.Raw = ReadKey(row.EnvironmentName);
            key.FromEnvironment = KeyFromEnvironment(row.EnvironmentName);
            key.IsSet = !string.IsNullOrWhiteSpace(row.Raw);
            key.ParseError = null;
            key.Host = key.ServerUrl = null;

            if (!key.IsSet)
            {
                row.TestGeneration++;
                key.Test = KeyTestStatus.NotTested;
                key.ProjectName = key.Reason = null;
                return;
            }

            if (!MoodyBluesConnection.TryParse(row.Raw, key.Prefix, out row.Connection, out string error))
            {
                row.TestGeneration++;
                key.ParseError = error;
                key.Test = KeyTestStatus.NotTested;
                key.ProjectName = key.Reason = null;
                return;
            }

            key.Host = row.Connection.DisplayHost;
            key.ServerUrl = row.Connection.BaseUrl;

            // A test already running for this very value keeps running.
            if (!force && previous == row.Raw && key.Test == KeyTestStatus.Testing) return;

            if (!force && MoodyBluesKeyTester.TryGetCached(row.Raw, out ConnectionTestResult cached)) ApplyResult(key, cached);
            else StartTest(row);
        }

        private static void ApplyResult(KeyState key, ConnectionTestResult result)
        {
            key.Test = result.outcome == ConnectionOutcome.Works ? KeyTestStatus.Works
                : result.outcome == ConnectionOutcome.Rejected ? KeyTestStatus.Rejected
                : KeyTestStatus.Unreachable;
            key.ProjectName = result.projectName;
            key.Reason = result.reason;
        }

        private async void StartTest(KeyRow row)
        {
            row.State.Test = KeyTestStatus.Testing;
            row.State.ProjectName = row.State.Reason = null;
            int generation = ++row.TestGeneration;
            ConnectionTestResult result = await MoodyBluesKeyTester.TestAsync(row.Connection, row.State.Prefix, row.Raw);
            if (generation != row.TestGeneration || !_active) return;

            ApplyResult(row.State, result);
            RefreshScene();
            Apply();
        }

        private async void RefreshGit()
        {
            int generation = ++_gitGeneration;
            string path = _state.EnvFilePath;
            if (path == null)
            {
                _state.Git = GitIgnoreState.Unknown;
                return;
            }

            GitIgnoreState result = await MoodyBluesGitCheck.CheckAsync(path);
            if (generation != _gitGeneration || !_active) return;
            _state.Git = result;
            Apply();
        }

        /// <summary>Reads the active scene and, when it is cheap and safe, asks the server whether it holds this version.</summary>
        private void RefreshScene() => RefreshScene(userAsked: false);

        private async void RefreshScene(bool userAsked)
        {
            if (!_active) return;
            int generation = ++_sceneGeneration;

            Scene scene = SceneManager.GetActiveScene();
            bool open = scene.IsValid() && scene.isLoaded;
            _state.SceneName = open ? (string.IsNullOrEmpty(scene.name) ? "Untitled" : scene.name) : "";
            _state.SceneSaved = open && !string.IsNullOrEmpty(scene.path);
            _state.HasRecorder = open && MoodyBluesSceneSetup.HasRecorder(scene);
            _state.SceneUpload = SceneUploadState.NotChecked;

            bool candidate = _state.HasRecorder && _state.SceneSaved && _state.Upload.IsValid && _state.Upload.Test == KeyTestStatus.Works;
            if (candidate && scene.isDirty) _state.SceneUpload = SceneUploadState.ChangedSinceSave;
            else if (candidate && !EditorApplication.isPlayingOrWillChangePlaymode && (userAsked || !SlowScenes.Contains(scene.path)))
            {
                var stopwatch = Stopwatch.StartNew();
                if (MoodyBluesSceneExport.TryComputeOpenSceneVersion(scene, out string sceneId, out string sceneHash))
                {
                    stopwatch.Stop();
                    if (stopwatch.ElapsedMilliseconds > SlowCheckMilliseconds) SlowScenes.Add(scene.path);

                    string cacheKey = SceneHasher.HashText(_uploadRow.Raw) + "|" + sceneId + "|" + sceneHash;
                    if (UploadRequiredCache.TryGetValue(cacheKey, out bool required))
                    {
                        _state.SceneUpload = required ? SceneUploadState.NotUploaded : SceneUploadState.Uploaded;
                    }
                    else
                    {
                        _state.SceneUpload = SceneUploadState.Checking;
                        Apply();
                        SceneCheckResponse response = await MoodyBluesUploadClient.CheckSceneAsync(
                            _uploadRow.Connection, new SceneCheckRequest { sceneId = sceneId, sceneHash = sceneHash }, DateTime.UtcNow + SceneCheckTimeout);
                        if (generation != _sceneGeneration || !_active) return;

                        if (response != null)
                        {
                            UploadRequiredCache[cacheKey] = response.sceneUploadRequired;
                            _state.SceneUpload = response.sceneUploadRequired ? SceneUploadState.NotUploaded : SceneUploadState.Uploaded;
                        }
                        else
                        {
                            _state.SceneUpload = SceneUploadState.NotChecked;
                        }
                    }
                }
            }

            RefreshHooksAndConfig();
            Apply();
        }

        // ---- Building the view --------------------------------------------------------------------

        private void Build()
        {
            _root.Clear();
            StyleSheet sheet = LoadStyleSheet();
            if (sheet != null) _root.styleSheets.Add(sheet);

            // The page scrolls itself: when it is taller than the window, its parts must not shrink to fit.
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexGrow = 1;
            _root.Add(scroll);

            var page = new VisualElement();
            page.AddToClassList("mb-page");
            scroll.Add(page);
            _pageElement = page;
            page.RegisterCallback<GeometryChangedEvent>(evt => page.EnableInClassList("mb-narrow", evt.newRect.width < NarrowWidth));

            BuildHeader(page);
            BuildKeys(page);
            BuildScene(page);
            BuildFoldouts(page);
        }

        private VisualElement _pageElement;

        /// <summary>The USS sits in the package, wherever Unity put the package (Packages/, a Git install, the package cache).</summary>
        private static StyleSheet LoadStyleSheet()
        {
            string folder = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(MoodyBluesSettingsPage).Assembly)?.assetPath;
            StyleSheet sheet = folder == null ? null : AssetDatabase.LoadAssetAtPath<StyleSheet>($"{folder}/Editor/Settings/{StyleSheetName}.uss");
            if (sheet != null) return sheet;

            foreach (string guid in AssetDatabase.FindAssets($"{StyleSheetName} t:StyleSheet"))
            {
                sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(AssetDatabase.GUIDToAssetPath(guid));
                if (sheet != null) return sheet;
            }
            return null;
        }

        private void BuildHeader(VisualElement page)
        {
            var header = new VisualElement();
            header.AddToClassList("mb-header");
            var logo = new Image { image = MoodyBluesIcons.Mark, scaleMode = ScaleMode.ScaleToFit };
            logo.AddToClassList("mb-logo");
            var brand = new VisualElement();
            brand.AddToClassList("mb-brand");
            brand.Add(logo);
            brand.Add(Text("MoodyBlues", "mb-title"));
            header.Add(brand);

            var status = new VisualElement();
            status.AddToClassList("mb-status");
            _dot = new Label();
            _dot.AddToClassList("mb-dot");
            _statusText = Text("", "mb-status-text", "mb-wrap");
            status.Add(_dot);
            status.Add(_statusText);
            header.Add(status);
            page.Add(header);

            var meta = new VisualElement();
            meta.AddToClassList("mb-meta");
            meta.AddToClassList("mb-dim");
            _projectLabel = Text("", "mb-meta-item", "mb-wrap");
            _serverLabel = Text("", "mb-meta-item", "mb-wrap");
            meta.Add(_projectLabel);
            meta.Add(_serverLabel);
            page.Add(meta);
        }

        private void BuildKeys(VisualElement page)
        {
            VisualElement section = Section(page, "KEYS", out VisualElement head);
            var dashboard = new Button(() => Application.OpenURL(DashboardUrl)) { text = "Open dashboard", tooltip = DashboardUrl };
            head.Add(dashboard);

            BuildKeyRow(section, _recordRow, "Record key");
            BuildKeyRow(section, _uploadRow, "Upload key");

            var tests = new VisualElement();
            tests.AddToClassList("mb-row");
            _testAgain = new Button(() => Reload(forceTests: true)) { text = "Test again", tooltip = "Ask the server again whether each key works." };
            tests.Add(_testAgain);
            tests.Add(Text("The record key goes into builds and can only start recordings. The upload key stays on this computer.", "mb-tool-text"));
            section.Add(tests);

            var saved = new VisualElement();
            saved.AddToClassList("mb-saved");
            var savedText = new VisualElement();
            savedText.AddToClassList("mb-saved-text");
            _savedIn = Text("", "mb-wrap");
            _gitMark = Text("", "mb-mark");
            _gitStatus = Text("", "mb-wrap");
            var git = new VisualElement();
            git.AddToClassList("mb-git");
            git.Add(_gitMark);
            git.Add(_gitStatus);
            savedText.Add(_savedIn);
            savedText.Add(git);
            saved.Add(savedText);
            _reveal = new Button(RevealEnvFile) { text = "Reveal", tooltip = "Show the .env file in your file browser." };
            saved.Add(_reveal);
            section.Add(saved);
        }

        private void BuildKeyRow(VisualElement section, KeyRow row, string name)
        {
            var line = new VisualElement();
            line.AddToClassList("mb-key-line");
            line.AddToClassList("mb-row");
            line.Add(Text(name, "mb-key-name"));
            row.Mask = Text("", "mb-key-mask");
            line.Add(row.Mask);

            var status = new VisualElement();
            status.AddToClassList("mb-key-status");
            row.Mark = Text("", "mb-mark");
            row.Status = Text("", "mb-wrap");
            status.Add(row.Mark);
            status.Add(row.Status);
            line.Add(status);

            row.Replace = new Button(() => OpenEditor(row));
            line.Add(row.Replace);
            section.Add(line);

            // On a narrow page the status moves under the key, as a copy of the one beside it.
            var below = new VisualElement();
            below.AddToClassList("mb-key-status-below");
            row.MarkBelow = Text("", "mb-mark");
            row.StatusBelow = Text("", "mb-wrap");
            below.Add(row.MarkBelow);
            below.Add(row.StatusBelow);
            section.Add(below);

            row.Detail = Text("", "mb-detail");
            section.Add(row.Detail);

            row.Editor = new VisualElement();
            row.Editor.AddToClassList("mb-editor");
            row.Field = new TextField { isPasswordField = true, maskChar = '\u2022' };
            row.Field.tooltip = $"Paste the {MoodyBluesConnection.KindName(row.State.Prefix)} key from your project's page in the dashboard.";
            row.Field.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter) SaveKey(row);
                else if (evt.keyCode == KeyCode.Escape) CloseEditor(row);
            });
            row.Editor.Add(Text($"Paste the {MoodyBluesConnection.KindName(row.State.Prefix)} key from your project's page in the dashboard.", "mb-wrap", "mb-dim"));
            row.Editor.Add(row.Field);

            var buttons = new VisualElement();
            buttons.AddToClassList("mb-editor-buttons");
            buttons.Add(new Button(() => SaveKey(row)) { text = "Save" });
            buttons.Add(new Button(() => CloseEditor(row)) { text = "Cancel" });
            row.Remove = new Button(() => RemoveKey(row)) { text = "Remove", tooltip = "Delete this key from the .env file." };
            buttons.Add(row.Remove);
            row.Editor.Add(buttons);

            row.EditError = Text("", "mb-error");
            row.Editor.Add(row.EditError);
            row.Editor.style.display = DisplayStyle.None;
            section.Add(row.Editor);
        }

        private void BuildScene(VisualElement page)
        {
            VisualElement section = Section(page, "THIS SCENE", out VisualElement head);
            _sceneName = Text("", "mb-scene-name");
            head.Add(_sceneName);

            var recorder = new VisualElement();
            recorder.AddToClassList("mb-scene-row");
            var recorderStatus = new VisualElement();
            recorderStatus.AddToClassList("mb-scene-status");
            _recorderMark = Text("", "mb-mark");
            _recorderText = Text("", "mb-wrap");
            recorderStatus.Add(_recorderMark);
            recorderStatus.Add(_recorderText);
            recorder.Add(recorderStatus);
            _setUp = new Button(RunSetUp) { text = "Set up scene", tooltip = "Adds the recorder if the scene lacks it, and collects the scene's prefabs." };
            recorder.Add(_setUp);
            section.Add(recorder);

            var upload = new VisualElement();
            upload.AddToClassList("mb-scene-row");
            var uploadStatus = new VisualElement();
            uploadStatus.AddToClassList("mb-scene-status");
            _uploadMark = Text("", "mb-mark");
            _uploadText = Text("", "mb-wrap");
            uploadStatus.Add(_uploadMark);
            uploadStatus.Add(_uploadText);
            upload.Add(uploadStatus);
            _check = new Button(() => RefreshScene(userAsked: true)) { text = "Check", tooltip = "Ask the server whether it has this version of the scene." };
            upload.Add(_check);
            _upload = new Button(RunUpload) { text = "Upload scene", tooltip = "Exports this scene and uploads it with the upload key (MoodyBlues > Export This Scene)." };
            upload.Add(_upload);
            section.Add(upload);

            _sceneReason = Text("", "mb-help");
            section.Add(_sceneReason);
            _sceneHelp = Text("", "mb-help");
            section.Add(_sceneHelp);
        }

        private void BuildFoldouts(VisualElement page)
        {
            var holder = new VisualElement();
            holder.AddToClassList("mb-foldouts");
            page.Add(holder);

            Foldout options = MakeFoldout(holder, "Recording options");
            var toggleRow = new VisualElement();
            toggleRow.AddToClassList("mb-toggle-row");
            _hooks = new Toggle();
            _hooks.RegisterValueChangedCallback(evt =>
            {
                MoodyBluesObjectHooksSetting.Enabled = evt.newValue;
                RefreshHooksAndConfig();
            });
            toggleRow.Add(_hooks);
            var toggleText = new VisualElement();
            toggleText.AddToClassList("mb-toggle-text");
            toggleText.Add(Text("Record object calls automatically", "mb-wrap"));
            toggleText.Add(Text(
                "Records Instantiate, Destroy, SetActive and SetParent in your scripts without changing them. Turning it off records " +
                "only direct MoodyBluesObjects calls. Changing it recompiles scripts.", "mb-wrap", "mb-dim"));
            toggleRow.Add(toggleText);
            options.Add(toggleRow);
            _hooksWarning = Text("The build targets disagree. Switching the setting applies it to all of them.", "mb-help");
            options.Add(_hooksWarning);

            var configRow = new VisualElement();
            configRow.AddToClassList("mb-tool-row");
            _configButton = new Button(RunConfig);
            configRow.Add(_configButton);
            _configText = Text("", "mb-tool-text");
            configRow.Add(_configText);
            options.Add(configRow);

            Foldout tools = MakeFoldout(holder, "All scenes and tools");
            AddTool(tools, "Export All Scenes", "Export and upload every scene under Assets/ that has a recorder.", MoodyBluesMenu.ExportAllScenes);
            AddTool(tools, "Upload Pending Exports", "Upload exports that were saved but not uploaded yet.", MoodyBluesMenu.UploadPendingExports);
            AddTool(tools, "Collect Prefabs", "Gather the prefabs the recorder can spawn in the open recorded scenes.", MoodyBluesMenu.CollectPrefabs);
            AddTool(tools, "Validate Scenes", "List problems that would make a replay differ from the game.", MoodyBluesMenu.ValidateScenes);
            AddTool(tools, "Runtime Profiler", "See what the recorder costs while the game runs.", MoodyBlues.EditorTools.RuntimeProfiler.RuntimeProfilerWindow.Open);
        }

        private static Foldout MakeFoldout(VisualElement parent, string title)
        {
            var foldout = new Foldout { text = title, value = SessionState.GetBool(FoldoutPrefix + title, false) };
            foldout.AddToClassList("mb-foldout");
            foldout.RegisterValueChangedCallback(evt =>
            {
                if (evt.target == foldout) SessionState.SetBool(FoldoutPrefix + title, evt.newValue);
            });
            parent.Add(foldout);
            return foldout;
        }

        private static void AddTool(VisualElement foldout, string label, string description, Action action)
        {
            var row = new VisualElement();
            row.AddToClassList("mb-tool-row");
            // Deferred: these open dialogs and scenes, which must not happen inside a layout or event pass.
            row.Add(new Button(() => EditorApplication.delayCall += () => action()) { text = label });
            row.Add(Text(description, "mb-tool-text"));
            foldout.Add(row);
        }

        private static VisualElement Section(VisualElement page, string title, out VisualElement head)
        {
            var section = new VisualElement();
            section.AddToClassList("mb-section");
            head = new VisualElement();
            head.AddToClassList("mb-section-head");
            head.Add(Text(title, "mb-section-title"));
            section.Add(head);
            page.Add(section);
            return section;
        }

        private static Label Text(string text, params string[] classes)
        {
            var label = new Label(text);
            foreach (string name in classes) label.AddToClassList(name);
            return label;
        }

        // ---- Showing the state --------------------------------------------------------------------

        private void Apply()
        {
            if (!_active || _pageElement == null) return;

            _pageElement.EnableInClassList("mb-light", !EditorGUIUtility.isProSkin);

            StatusLine header = MoodyBluesSettingsText.Header(_state);
            _statusText.text = (header.Level == StatusLevel.Problem ? MoodyBluesSettingsText.Cross + " " : "") + header.Text;
            _dot.EnableInClassList("mb-dot--ready", header.Level == StatusLevel.Ready);
            _dot.EnableInClassList("mb-dot--attention", header.Level == StatusLevel.Attention);

            string project = MoodyBluesSettingsText.ProjectName(_state);
            string server = MoodyBluesSettingsText.Server(_state);
            _projectLabel.text = "Project: " + (project.Length > 0 ? project : "not connected yet");
            _serverLabel.text = "Server: " + (server.Length > 0 ? server : "none");

            ApplyKey(_recordRow);
            ApplyKey(_uploadRow);

            _savedIn.text = MoodyBluesSettingsText.SavedIn(_state);
            SetMarked(_gitMark, _gitStatus, MoodyBluesSettingsText.GitStatus(_state));
            _reveal.SetEnabled(_state.EnvFilePath != null);
            _reveal.tooltip = _state.EnvFilePath != null ? "Show the .env file in your file browser." : "The file does not exist yet. It is created when you save a key.";

            _sceneName.text = _state.SceneName;
            SetMarked(_recorderMark, _recorderText, MoodyBluesSettingsText.RecorderStatus(_state));
            SetMarked(_uploadMark, _uploadText, MoodyBluesSettingsText.UploadStatus(_state));

            string setUpReason = MoodyBluesSettingsText.SetUpDisabledReason(_state);
            string uploadReason = MoodyBluesSettingsText.UploadDisabledReason(_state);
            _setUp.SetEnabled(setUpReason == null);
            _upload.SetEnabled(uploadReason == null);
            _setUp.tooltip = setUpReason ?? "Adds the recorder if the scene lacks it, and collects the scene's prefabs.";
            _upload.tooltip = uploadReason ?? "Exports this scene and uploads it with the upload key (MoodyBlues > Export This Scene).";
            _check.style.display = MoodyBluesSettingsText.CanCheck(_state) ? DisplayStyle.Flex : DisplayStyle.None;

            _sceneReason.text = setUpReason ?? uploadReason ?? "";
            _sceneReason.style.display = string.IsNullOrEmpty(_sceneReason.text) ? DisplayStyle.None : DisplayStyle.Flex;
            _sceneHelp.text = MoodyBluesSettingsText.SceneHelp(_state);
            _sceneHelp.style.display = _sceneReason.text.Length > 0 ? DisplayStyle.None : DisplayStyle.Flex;

            _testAgain.SetEnabled(_state.Record.IsValid || _state.Upload.IsValid);
        }

        private void ApplyKey(KeyRow row)
        {
            KeyState key = row.State;
            row.Mask.text = MoodyBluesSettingsText.Mask(key);
            row.Mask.EnableInClassList("mb-dim", !key.IsSet);
            string keyStatus = MoodyBluesSettingsText.KeyStatus(key, _state);
            SetMarked(row.Mark, row.Status, keyStatus);
            SetMarked(row.MarkBelow, row.StatusBelow, keyStatus);

            string detail = MoodyBluesSettingsText.KeyDetail(key, _state);
            if (key.FromEnvironment)
            {
                detail = (detail.Length > 0 ? detail + " " : "") + $"This key comes from the {row.EnvironmentName} environment variable, not the .env file.";
            }
            row.Detail.text = detail;
            row.Detail.style.display = detail.Length == 0 ? DisplayStyle.None : DisplayStyle.Flex;

            row.Replace.text = MoodyBluesSettingsText.ReplaceLabel(key);
            string disabled = MoodyBluesSettingsText.ReplaceDisabledReason(key, row.EnvironmentName);
            row.Replace.SetEnabled(disabled == null && !row.Editing);
            row.Replace.tooltip = disabled ?? "";
            row.Remove.style.display = key.IsSet ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>Puts a leading tick or cross into the amber mark label and the rest into the text.</summary>
        private static void SetMarked(Label mark, Label text, string value)
        {
            bool marked = value.StartsWith(MoodyBluesSettingsText.Tick, StringComparison.Ordinal) ||
                          value.StartsWith(MoodyBluesSettingsText.Cross, StringComparison.Ordinal);
            mark.text = marked ? value.Substring(0, 1) : "";
            mark.style.display = marked ? DisplayStyle.Flex : DisplayStyle.None;
            text.text = marked ? value.Substring(1).TrimStart() : value;
        }

        private void RefreshHooksAndConfig()
        {
            if (_hooks == null) return;

            bool consistent = MoodyBluesObjectHooksSetting.Consistent;
            _hooks.showMixedValue = !consistent;
            _hooks.SetValueWithoutNotify(MoodyBluesObjectHooksSetting.Enabled);
            _hooksWarning.style.display = consistent ? DisplayStyle.None : DisplayStyle.Flex;

            MoodyBluesSessionManager recorder = RecorderOfActiveScene();
            MoodyBluesClientConfig config = recorder == null ? null : ConfigOf(recorder);
            _configButton.text = config != null ? "Select scene config" : "Create scene config";
            _configButton.SetEnabled(recorder != null && _state.SceneSaved);
            _configText.text = config != null
                ? "Per-scene settings (recording mode, message size, export, ranges) live in this scene's config asset."
                : recorder == null
                    ? "Per-scene settings live in a config asset on the scene's recorder. Set up the scene first."
                    : !_state.SceneSaved
                        ? "Per-scene settings live in a config asset on the scene's recorder. Save the scene first."
                        : "Per-scene settings live in a config asset on the scene's recorder. This scene uses the defaults.";
        }

        // ---- Key editing --------------------------------------------------------------------------

        private void OpenEditor(KeyRow row)
        {
            row.Editing = true;
            row.Field.SetValueWithoutNotify("");
            row.EditError.text = "";
            row.EditError.style.display = DisplayStyle.None;
            row.Editor.style.display = DisplayStyle.Flex;
            Apply();
            row.Field.Focus();
        }

        private void CloseEditor(KeyRow row)
        {
            row.Editing = false;
            row.Field.SetValueWithoutNotify("");
            row.Editor.style.display = DisplayStyle.None;
            Apply();
        }

        private void ShowEditError(KeyRow row, string message)
        {
            row.EditError.text = message;
            row.EditError.style.display = DisplayStyle.Flex;
        }

        private void SaveKey(KeyRow row)
        {
            string text = (row.Field.value ?? "").Trim();
            if (!MoodyBluesConnection.TryParse(text, row.State.Prefix, out _, out string error))
            {
                ShowEditError(row, error);
                return;
            }

            MoodyBluesEnvFile.WriteResult result = MoodyBluesEnvFile.Write(row.EnvironmentName, text);
            if (result.Path == null)
            {
                ShowEditError(row, result.Warnings.Count > 0 ? result.Warnings[0] : "The key could not be saved.");
                return;
            }

            CloseEditor(row);
            Reload(forceTests: false);
        }

        private void RemoveKey(KeyRow row)
        {
            string kind = row.State.Kind;
            string consequence = row.State.IsRecord ? "Nothing is recorded until you add one again." : "Scenes cannot be uploaded until you add one again.";
            if (!EditorUtility.DisplayDialog("MoodyBlues", $"Remove the {kind} key from the .env file?\n\n{consequence}", "Remove", "Cancel")) return;

            MoodyBluesEnvFile.Write(row.EnvironmentName, "");
            CloseEditor(row);
            Reload(forceTests: false);
        }

        private void RevealEnvFile()
        {
            if (_state.EnvFilePath != null && File.Exists(_state.EnvFilePath)) EditorUtility.RevealInFinder(_state.EnvFilePath);
        }

        // ---- Scene buttons ------------------------------------------------------------------------

        private void RunSetUp()
        {
            EditorApplication.delayCall += () =>
            {
                MoodyBluesMenu.SetUpThisScene();
                RefreshScene();
            };
        }

        private void RunUpload()
        {
            EditorApplication.delayCall += () =>
            {
                MoodyBluesMenu.ExportThisScene();
                RefreshScene();
            };
        }

        private static MoodyBluesSessionManager RecorderOfActiveScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            return scene.IsValid() && scene.isLoaded ? MoodyBluesSceneSetup.FindRecorder(scene) : null;
        }

        private static MoodyBluesClientConfig ConfigOf(MoodyBluesSessionManager recorder) =>
            new SerializedObject(recorder).FindProperty("config")?.objectReferenceValue as MoodyBluesClientConfig;

        /// <summary>Selects the scene's config asset, or creates one next to the scene and assigns it to the recorder.</summary>
        private void RunConfig()
        {
            MoodyBluesSessionManager recorder = RecorderOfActiveScene();
            if (recorder == null) return;

            MoodyBluesClientConfig config = ConfigOf(recorder);
            if (config == null)
            {
                Scene scene = recorder.gameObject.scene;
                string folder = Path.GetDirectoryName(scene.path).Replace('\\', '/');
                string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{scene.name}Config.asset");
                config = ScriptableObject.CreateInstance<MoodyBluesClientConfig>();
                AssetDatabase.CreateAsset(config, path);

                var serialized = new SerializedObject(recorder);
                serialized.FindProperty("config").objectReferenceValue = config;
                serialized.ApplyModifiedProperties();
                EditorSceneManager.MarkSceneDirty(scene);
                UnityEngine.Debug.Log($"MoodyBlues: created {path} and assigned it to the recorder in '{scene.name}'. Save the scene to keep it.");
            }

            Selection.activeObject = config;
            EditorGUIUtility.PingObject(config);
            RefreshHooksAndConfig();
            RefreshScene();
        }
    }
}
