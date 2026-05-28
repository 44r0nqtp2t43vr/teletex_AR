using System.Collections;
using Unity.Collections;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Mediapipe;
using Mediapipe.Tasks.Vision.HandLandmarker;

namespace Mediapipe.Unity.Sample.HandLandmarkDetection
{
    public class ARHandLandmarkerRunner : VisionTaskApiRunner<HandLandmarker>
    {
        [SerializeField] private ARCameraManager arCameraManager;
        [SerializeField] private HandLandmarkerResultAnnotationController _handLandmarkerResultAnnotationController;

        private Texture2D arTexture;
        private HandLandmarkerResult result;
        private Experimental.TextureFramePool textureFramePool;

        private int capturedWidth;
        private int capturedHeight;
        private long _lastTimestamp = 0;

        // ── Added: cached reference to touch detector ──
        private FingerFabricTouchDetector _touchDetector;

        // Guard to prevent double initialization
        private bool _isRunning = false;

        public readonly HandLandmarkDetectionConfig config = new HandLandmarkDetectionConfig();

        public override void Play()
        {
            if (_isRunning)
            {
                Debug.LogWarning("ARHandLandmarkerRunner: Play() called but already running — ignoring.");
                return;
            }
            _isRunning = true;
            StopAllCoroutines();
            StartCoroutine(Run());
        }

        public override void Stop()
        {
            _isRunning = false;
            textureFramePool?.Dispose();
            textureFramePool = null;
            taskApi?.Close();
            taskApi = null;
        }

        protected override IEnumerator Run()
        {
            Debug.Log("ARHandLandmarkerRunner: Starting");

            try
            {
                AndroidJNI.AttachCurrentThread();
                Debug.Log("ARHandLandmarkerRunner: JNI attached");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"ARHandLandmarkerRunner: JNI attach failed: {e.Message}");
            }

            try
            {
                AssetLoader.Provide(new StreamingAssetsResourceManager());
                Debug.Log("ARHandLandmarkerRunner: AssetLoader provided");
            }
            catch (System.Exception e)
            {
                Debug.Log($"ARHandLandmarkerRunner: AssetLoader already provided ({e.Message})");
            }

            Debug.Log("ARHandLandmarkerRunner: Loading asset...");
            yield return AssetLoader.PrepareAssetAsync(config.ModelPath);
            Debug.Log("ARHandLandmarkerRunner: Asset loaded");

            config.RunningMode = Tasks.Vision.Core.RunningMode.LIVE_STREAM;
            config.Delegate = Tasks.Core.BaseOptions.Delegate.CPU;

            var options = config.GetHandLandmarkerOptions(OnHandLandmarkDetectionOutput);
            taskApi = HandLandmarker.CreateFromOptions(options, GpuManager.GpuResources);
            Debug.Log("ARHandLandmarkerRunner: HandLandmarker created");

            // ── Cache touch detector after taskApi is ready ──
            _touchDetector = FindObjectOfType<FingerFabricTouchDetector>();
            if (_touchDetector == null)
                Debug.LogWarning("ARHandLandmarkerRunner: FingerFabricTouchDetector not found in scene.");

            result = HandLandmarkerResult.Alloc(options.numHands);
            Debug.Log("ARHandLandmarkerRunner: Result allocated, entering WaitForFirstARFrame");

            yield return WaitForFirstARFrame();

            Debug.Log($"ARHandLandmarkerRunner: AR ready {capturedWidth}x{capturedHeight}");

            float screenAspectPre = (float)UnityEngine.Screen.height / UnityEngine.Screen.width;
            int cropWidthPre = Mathf.RoundToInt(capturedWidth / screenAspectPre);
            cropWidthPre = Mathf.Min(cropWidthPre, capturedWidth);

            var arImageSource = ARImageSource.Create(capturedWidth, capturedHeight);
            screen.Initialize(arImageSource);

            var screenRT = screen.GetComponent<RectTransform>();
            if (screenRT != null)
            {
                screenRT.anchorMin = Vector2.zero;
                screenRT.anchorMax = Vector2.one;
                screenRT.offsetMin = Vector2.zero;
                screenRT.offsetMax = Vector2.zero;
            }

            SetupAnnotationController(
                _handLandmarkerResultAnnotationController,
                arImageSource,
                expectedToBeMirrored: false);

            yield return null;

            _handLandmarkerResultAnnotationController.imageSize =
                new Vector2Int(UnityEngine.Screen.width, UnityEngine.Screen.height);

            var transformationOptions = arImageSource.GetTransformationOptions();
            var flipHorizontally = transformationOptions.flipHorizontally;
            var flipVertically = transformationOptions.flipVertically;
            var imageProcessingOptions = new Tasks.Vision.Core.ImageProcessingOptions(rotationDegrees: 90);

            textureFramePool = new Experimental.TextureFramePool(
                cropWidthPre, capturedHeight, TextureFormat.RGBA32, 10);

            while (true)
            {
                if (isPaused)
                    yield return new WaitWhile(() => isPaused);

                if (!arCameraManager.TryAcquireLatestCpuImage(out XRCpuImage cpuImage))
                {
                    yield return null;
                    continue;
                }

                using (cpuImage)
                {
                    float screenAspect = (float)UnityEngine.Screen.height / UnityEngine.Screen.width;
                    int cropWidth = Mathf.RoundToInt(capturedWidth / screenAspect);
                    cropWidth = Mathf.Min(cropWidth, capturedWidth);
                    int xOffset = (capturedWidth - cropWidth) / 2;

                    var conversionParams = new XRCpuImage.ConversionParams
                    {
                        inputRect = new RectInt(xOffset, 0, cropWidth, capturedHeight),
                        outputDimensions = new Vector2Int(cropWidth, capturedHeight),
                        outputFormat = TextureFormat.RGBA32,
                        transformation = XRCpuImage.Transformation.None
                    };

                    int size = cpuImage.GetConvertedDataSize(conversionParams);
                    using var buffer = new NativeArray<byte>(size, Allocator.Temp);
                    cpuImage.Convert(conversionParams, buffer);

                    if (arTexture == null ||
                        arTexture.width != cropWidth ||
                        arTexture.height != capturedHeight)
                    {
                        arTexture = new Texture2D(cropWidth, capturedHeight, TextureFormat.RGBA32, false);
                    }

                    arTexture.LoadRawTextureData(buffer);
                    arTexture.Apply();
                }

                if (!textureFramePool.TryGetTextureFrame(out var textureFrame))
                {
                    yield return null;
                    continue;
                }

                yield return new WaitForEndOfFrame();

                textureFrame.ReadTextureOnCPU(arTexture, flipHorizontally, flipVertically);
                var mpImage = textureFrame.BuildCPUImage();
                textureFrame.Release();

                try
                {
                    taskApi.DetectAsync(mpImage, GetMonotonicTimestamp(), imageProcessingOptions);
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"ARHandDetectAsync failed: {e.Message}");
                }

                yield return null;
            }
        }

        // ── Updated callback: also forwards result to touch detector ──
        private void OnHandLandmarkDetectionOutput(HandLandmarkerResult result, Image image, long timestamp)
        {
            _handLandmarkerResultAnnotationController.DrawLater(result);
            _touchDetector?.OnNewResult(result);
        }

        private IEnumerator WaitForFirstARFrame()
        {
            Debug.Log("ARHandWaitForFirstARFrame: waiting for AR session...");

            yield return new WaitUntil(() =>
                ARSession.state == ARSessionState.SessionTracking);

            Debug.Log("ARHandWaitForFirstARFrame: session tracking, getting frame...");

            int attempts = 0;
            while (true)
            {
                attempts++;
                if (attempts % 60 == 0)
                    Debug.Log($"ARHandWaitForFirstARFrame: attempt {attempts}");

                if (arCameraManager != null &&
                    arCameraManager.TryAcquireLatestCpuImage(out XRCpuImage cpuImage))
                {
                    using (cpuImage)
                    {
                        capturedWidth = cpuImage.width;
                        capturedHeight = cpuImage.height;
                    }
                    Debug.Log($"ARHandWaitForFirstARFrame: got frame {capturedWidth}x{capturedHeight}");
                    yield break;
                }
                yield return null;
            }
        }

        private long GetMonotonicTimestamp()
        {
            var ts = GetCurrentTimestampMillisec();
            if (ts <= _lastTimestamp)
                ts = _lastTimestamp + 1;
            _lastTimestamp = ts;
            return ts;
        }

        private int GetARCameraRotation()
        {
            switch (UnityEngine.Screen.orientation)
            {
                case ScreenOrientation.Portrait: return 90;
                case ScreenOrientation.PortraitUpsideDown: return 270;
                case ScreenOrientation.LandscapeRight: return 180;
                case ScreenOrientation.LandscapeLeft:
                default: return 0;
            }
        }
    }
}