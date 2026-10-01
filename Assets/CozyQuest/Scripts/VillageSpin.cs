using UnityEngine;

namespace CozyQuest
{
    /// <summary>Turns steadily about its own axis: the watermill's wheel in the river.</summary>
    public sealed class VillageSpin : MonoBehaviour
    {
        [Tooltip("The axis it turns about, in its own space.")] public Vector3 axis = Vector3.right;
        [Tooltip("Degrees a second.")] public float speed = 24f;
        void Update() => transform.Rotate(axis, speed * Time.deltaTime, Space.Self);
    }
}
