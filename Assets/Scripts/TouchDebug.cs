using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TouchDebug : MonoBehaviour
{
    void Update()
    {
        // Check if a finger is touching the screen
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Began)
            {
                Debug.Log("TOUCH DETECTED AT: " + touch.position);
            }
        }

        // Check for mouse click (for the Unity Editor)
        if (Input.GetMouseButtonDown(0))
        {
            Debug.Log("MOUSE CLICK DETECTED AT: " + Input.mousePosition);
        }
    }
}