using System.Collections;
using UnityEngine;
using Mediapipe.Unity.Sample;

namespace Mediapipe.Unity.Sample.HandLandmarkDetection
{
    public class ARHandTrackingStarter : MonoBehaviour
    {
        [SerializeField] private GameObject bootstrapPrefab;
        private ARHandLandmarkerRunner _runner;

        private void Start()
        {
            _runner = GetComponent<ARHandLandmarkerRunner>();

            if (_runner == null)
            {
                Debug.LogWarning("ARHandTrackingStarter: Runner not on same GameObject, searching scene...");
                _runner = FindObjectOfType<ARHandLandmarkerRunner>();
            }

            if (_runner == null)
            {
                Debug.LogError("ARHandTrackingStarter: No ARHandLandmarkerRunner found anywhere!");
                return;
            }

            Debug.Log("ARHandTrackingStarter: Runner found, starting coroutine");
            StartCoroutine(WaitForBootstrapThenPlay());
        }

        private IEnumerator WaitForBootstrapThenPlay()
        {
            Debug.Log("ARHandTrackingStarter: Starting");

            Bootstrap bootstrap = FindObjectOfType<Bootstrap>();
            if (bootstrap == null)
            {
                Debug.Log("ARHandTrackingStarter: Instantiating Bootstrap...");
                if (bootstrapPrefab != null)
                {
                    var go = Instantiate(bootstrapPrefab);
                    bootstrap = go.GetComponent<Bootstrap>();
                }
            }

            if (bootstrap == null)
            {
                Debug.LogError("ARHandTrackingStarter: No Bootstrap found or created!");
                yield break;
            }

            Debug.Log("ARHandTrackingStarter: Bootstrap found, waiting...");

            float elapsed = 0f;
            while (!bootstrap.isFinished && elapsed < 15f)
            {
                elapsed += Time.deltaTime;
                if (Mathf.FloorToInt(elapsed) % 3 == 0 && elapsed % 1f < Time.deltaTime)
                    Debug.Log($"ARHandTrackingStarter: Still waiting... {elapsed:F1}s");
                yield return null;
            }

            if (bootstrap.isFinished)
                Debug.Log("ARHandTrackingStarter: Bootstrap finished cleanly");
            else
                Debug.LogWarning("ARHandTrackingStarter: Bootstrap timed out after 15s, proceeding anyway");

            yield return new WaitForSeconds(3f);

            Debug.Log("ARHandTrackingStarter: Calling Play()");
            try
            {
                _runner.Play();
                Debug.Log("ARHandTrackingStarter: Play() called successfully");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"ARHandTrackingStarter: Play() threw: {e.Message}\n{e.StackTrace}");
            }
        }
    }
}