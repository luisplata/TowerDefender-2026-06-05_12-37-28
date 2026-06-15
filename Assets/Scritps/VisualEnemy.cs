using Unity.Cinemachine;
using UnityEngine;

public class VisualEnemy : MonoBehaviour
{
    private CinemachineCamera _camera;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        _camera = FindFirstObjectByType<CinemachineCamera>();
    }

    private void FixedUpdate()
    {
        if (_camera == null) return;
        
        // In orthographic view, sprites should be perfectly parallel to the camera plane 
        // to avoid the "shrinking" effect caused by perspective tilt.
        transform.rotation = _camera.transform.rotation;
    }
}