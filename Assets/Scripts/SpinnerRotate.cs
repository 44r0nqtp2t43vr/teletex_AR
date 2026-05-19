using UnityEngine;

public class SpinnerRotate : MonoBehaviour
{
    [SerializeField] private float rotateSpeed = 180f;

    private void Update()
    {
        transform.Rotate(0f, 0f, -rotateSpeed * Time.deltaTime);
    }
}