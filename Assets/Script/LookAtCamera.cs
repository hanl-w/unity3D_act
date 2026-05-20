using UnityEngine;

public class LookAtCamera : MonoBehaviour
{
    private Transform mainCam;

    private void Start()
    {
        mainCam = Camera.main.transform;
    }

    private void Update()
    {
        if (mainCam != null)
            transform.rotation = Quaternion.LookRotation(transform.position - mainCam.position);
    }
}