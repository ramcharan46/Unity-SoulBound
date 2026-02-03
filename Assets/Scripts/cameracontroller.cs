using UnityEngine;

/// <summary>
/// A simple camera script that locks onto a target (the player)
/// and follows them, keeping them centered.
/// </summary>
public class CameraController : MonoBehaviour
{
    [Header("Target Settings")]
    [Tooltip("The target the camera should follow (e.g., the Player).")]
    public Transform target;
    
    [Tooltip("The Z-axis offset from the player (e.g., -10).")]
    public float zOffset = -10f;

    // LateUpdate is called after all physics and movement updates.
    // This is the best place to move a camera to avoid jitter.
    void LateUpdate()
    {
        if (target != null)
        {
            // Get the target's position
            Vector3 targetPosition = target.position;
            
            // Set our camera's position to match the target's X and Y,
            // but use our own 'zOffset' for the Z-axis.
            transform.position = new Vector3(targetPosition.x, targetPosition.y, zOffset);
        }
    }
}