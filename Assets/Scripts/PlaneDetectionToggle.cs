using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using TMPro;

public class PlaneDetectionToggle : MonoBehaviour
{
    [SerializeField] private ARPlaneManager planeManager;
    [SerializeField] private ARSession arSession;
    [SerializeField] private Button toggleButton;
    [SerializeField] private TMP_Text buttonText;

    private enum ScanState { Off, Scanning, Locked }
    private ScanState currentState = ScanState.Off;

    private List<GameObject> snapshotPlanes = new List<GameObject>();

    void Start()
    {
        planeManager.enabled = false;
        planeManager.SetTrackablesActive(false);
        toggleButton.onClick.AddListener(OnToggleButtonPressed);
        UpdateButtonLabel();
    }

    void OnToggleButtonPressed()
    {
        switch (currentState)
        {
            case ScanState.Off: EnterScanning(); break;
            case ScanState.Scanning: EnterLocked(); break;
            case ScanState.Locked: EnterOff(); break;
        }
    }

    void EnterScanning()
    {
        currentState = ScanState.Scanning;
        planeManager.enabled = true;
        UpdateButtonLabel();
    }

    // void EnterLocked()
    // {
    //     currentState = ScanState.Locked;

    //     // Discard any snapshots from previous scans
    //     foreach (var go in snapshotPlanes)
    //         if (go != null) Destroy(go);
    //     snapshotPlanes.Clear();

    //     foreach (var plane in planeManager.trackables)
    //     {
    //         MeshFilter mf = plane.GetComponent<MeshFilter>();
    //         MeshRenderer mr = plane.GetComponent<MeshRenderer>();
    //         if (mf == null || mr == null) continue;

    //         GameObject snapshot = new GameObject("LockedPlane");
    //         snapshot.transform.SetPositionAndRotation(
    //             plane.transform.position,
    //             plane.transform.rotation
    //         );
    //         snapshot.transform.localScale = plane.transform.localScale;

    //         snapshot.AddComponent<MeshFilter>().mesh = Instantiate(mf.sharedMesh);
    //         snapshot.AddComponent<MeshRenderer>().materials = mr.materials;

    //         snapshotPlanes.Add(snapshot);
    //     }

    //     planeManager.SetTrackablesActive(false);
    //     planeManager.enabled = false;

    //     UpdateButtonLabel();
    // }

    void EnterLocked()
    {
        currentState = ScanState.Locked;

        foreach (var go in snapshotPlanes)
            if (go != null) Destroy(go);
        snapshotPlanes.Clear();

        foreach (var plane in planeManager.trackables)
        {
            MeshFilter mf = plane.GetComponent<MeshFilter>();
            MeshRenderer mr = plane.GetComponent<MeshRenderer>();
            if (mf == null || mr == null) continue;

            GameObject snapshot = new GameObject("LockedPlane");
            snapshot.transform.SetPositionAndRotation(
                plane.transform.position,
                plane.transform.rotation
            );
            snapshot.transform.localScale = plane.transform.localScale;

            snapshot.AddComponent<MeshFilter>().mesh = Instantiate(mf.sharedMesh);
            snapshot.AddComponent<MeshRenderer>().materials = mr.materials;

            snapshotPlanes.Add(snapshot);
        }

        planeManager.SetTrackablesActive(false);
        planeManager.enabled = false;

        // Notify TextilePreviewManager to place the model on the highest plane
        if (TextilePreviewManager.Instance != null)
            TextilePreviewManager.Instance.OnPlaneLocked(snapshotPlanes);

        UpdateButtonLabel();
    }

    // void EnterOff()
    // {
    //     currentState = ScanState.Off;

    //     foreach (var go in snapshotPlanes)
    //         if (go != null) Destroy(go);
    //     snapshotPlanes.Clear();

    //     StartCoroutine(ResetAndDisable());
    //     UpdateButtonLabel();
    // }

    void EnterOff()
    {
        currentState = ScanState.Off;

        foreach (var go in snapshotPlanes)
            if (go != null) Destroy(go);
        snapshotPlanes.Clear();

        if (TextilePreviewManager.Instance != null)
            TextilePreviewManager.Instance.ClearPreview();

        StartCoroutine(ResetAndDisable());
        UpdateButtonLabel();
    }

    IEnumerator ResetAndDisable()
    {
        toggleButton.interactable = false;

        planeManager.SetTrackablesActive(false);
        planeManager.enabled = false;
        arSession.Reset();

        yield return new WaitForSeconds(0.5f);

        toggleButton.interactable = true;
    }

    void UpdateButtonLabel()
    {
        if (buttonText == null) return;

        buttonText.text = currentState switch
        {
            ScanState.Off => "Scan for Plane",
            ScanState.Scanning => "Lock Plane",
            ScanState.Locked => "Reset",
            _ => "Scan for Plane"
        };
    }
}