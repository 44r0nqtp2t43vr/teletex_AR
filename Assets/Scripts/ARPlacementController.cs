//using System.Collections.Generic;
//using UnityEngine;
//using UnityEngine.XR.ARFoundation;
//using UnityEngine.XR.ARSubsystems;

//public class ARPlacementController : MonoBehaviour
//{
//    [SerializeField] private ARRaycastManager raycastManager;

//    private static readonly List<ARRaycastHit> hits = new List<ARRaycastHit>();

//    private void Update()
//    {
//        if (Input.touchCount == 0)
//            return;

//        Touch touch = Input.GetTouch(0);

//        if (touch.phase != TouchPhase.Began)
//            return;

//        if (raycastManager.Raycast(touch.position, hits, TrackableType.PlaneWithinPolygon))
//        {
//            Pose hitPose = hits[0].pose;

//            if (TextilePreviewManager.Instance != null)
//            {
//                TextilePreviewManager.Instance.PlaceSelectedTextileAtPose(
//                    hitPose.position,
//                    hitPose.rotation
//                );
//            }
//        }
//    }

//    private void TryPlace(Vector2 screenPos)
//    {
//        if (raycastManager != null && raycastManager.Raycast(screenPos, hits, TrackableType.PlaneWithinPolygon))
//        {
//            Pose hitPose = hits[0].pose;
//            Debug.Log("[ARPlacement] Plane hit at: " + hitPose.position);

//            if (TextilePreviewManager.Instance != null)
//            {
//                TextilePreviewManager.Instance.PlaceSelectedTextileAtPose(
//                    hitPose.position,
//                    hitPose.rotation
//                );
//            }
//            return;
//        }

//#if UNITY_EDITOR
//    Debug.Log("[ARPlacement] No plane hit in Editor. Using fallback placement.");

//    Vector3 fallbackPosition = new Vector3(0f, 0f, 1.5f);
//    Quaternion fallbackRotation = Quaternion.identity;

//    if (TextilePreviewManager.Instance != null)
//    {
//        TextilePreviewManager.Instance.PlaceSelectedTextileAtPose(
//            fallbackPosition,
//            fallbackRotation
//        );
//    }
//    else
//    {
//        Debug.LogError("[ARPlacement] TextilePreviewManager.Instance is null");
//    }
//#else
//        Debug.Log("[ARPlacement] No plane hit");
//#endif
//    }
//}