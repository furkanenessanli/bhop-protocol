using System;
using System.IO;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;
using BhopGame.Utils;

namespace BhopGame.EditorTools
{
    [InitializeOnLoad]
    public static class BhopProtocolCapture
    {
        private const string PendingKey = "BhopProtocol.MarketingCapturePending";
        private const string CaptureRoot = "Release/Trailer";
        private const string CaptureRequestPath = "Release/Trailer/.capture-request";
        private static RecorderController recorderController;
        private static MovieRecorderSettings movieSettings;

        static BhopProtocolCapture()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            if (File.Exists(CaptureRequestPath))
            {
                File.Delete(CaptureRequestPath);
                EditorApplication.delayCall += CreateMarketingCapture;
            }
        }

        [MenuItem("BHOP PROTOCOL/Capture/Create Store Screenshots + Trailer")]
        public static void CreateMarketingCapture()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Stop Play Mode before starting the automated marketing capture.");
                return;
            }

            Directory.CreateDirectory(Path.Combine(CaptureRoot, "Screenshots"));
            Directory.CreateDirectory(Path.Combine(CaptureRoot, "Video"));
            SessionState.SetBool(PendingKey, true);
            EditorApplication.EnterPlaymode();
        }

        [MenuItem("BHOP PROTOCOL/Capture/Stop Recording")]
        public static void StopRecording()
        {
            if (recorderController != null && recorderController.IsRecording())
                recorderController.StopRecording();
            recorderController = null;
            movieSettings = null;
            SessionState.SetBool(PendingKey, false);
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(PendingKey, false))
                StartCapture();
            else if (state == PlayModeStateChange.ExitingPlayMode)
                StopRecording();
        }

        private static void StartCapture()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string videoDirectory = Path.Combine(projectRoot, CaptureRoot, "Video");
            string screenshotDirectory = Path.Combine(projectRoot, CaptureRoot, "Screenshots");
            Directory.CreateDirectory(videoDirectory);

            RecorderControllerSettings controllerSettings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
            recorderController = new RecorderController(controllerSettings);
            movieSettings = ScriptableObject.CreateInstance<MovieRecorderSettings>();
            movieSettings.name = "BHOP PROTOCOL 1080p60 Marketing Capture";
            movieSettings.Enabled = true;
            movieSettings.CaptureAlpha = false;
            movieSettings.EncoderSettings = new CoreEncoderSettings
            {
                EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High,
                Codec = CoreEncoderSettings.OutputCodec.MP4
            };
            movieSettings.ImageInputSettings = new GameViewInputSettings
            {
                OutputWidth = 1920,
                OutputHeight = 1080
            };
            movieSettings.AudioInputSettings.PreserveAudio = true;
            movieSettings.OutputFile = Path.Combine(videoDirectory,
                "BHOP-PROTOCOL-gameplay-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));

            controllerSettings.AddRecorderSettings(movieSettings);
            controllerSettings.SetRecordModeToManual();
            controllerSettings.FrameRate = 60f;
            RecorderOptions.VerboseMode = false;
            recorderController.PrepareRecording();
            if (!recorderController.StartRecording())
            {
                Debug.LogError("BHOP PROTOCOL Recorder could not start.");
                EditorApplication.ExitPlaymode();
                return;
            }

            GameObject directorObject = new GameObject("[MARKETING_CAPTURE_DIRECTOR]");
            MarketingCaptureDirector director = directorObject.AddComponent<MarketingCaptureDirector>();
            director.CaptureCompleted += FinishCapture;
            director.Begin(screenshotDirectory);
            Debug.Log("BHOP PROTOCOL marketing capture started at 1920x1080, 60 FPS.");
        }

        private static void FinishCapture()
        {
            StopRecording();
            Debug.Log("BHOP PROTOCOL screenshots and trailer capture completed: " + CaptureRoot);
            EditorApplication.delayCall += EditorApplication.ExitPlaymode;
        }
    }
}
