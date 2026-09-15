using UnityEngine;

namespace CozyQuest
{
    [RequireComponent(typeof(Camera))]
    public sealed class VillageCamera : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(11f, 17f, -17f);
        public float smoothTime = .18f;
        Vector3 velocity;
        void OnEnable() { Snap(); }
        public void Snap()
        {
            if (!target) return;
            transform.position = target.position + offset;
            transform.rotation = Quaternion.LookRotation(-offset);
            velocity = Vector3.zero;
        }
        void LateUpdate()
        {
            if (!target) return;
            transform.position = Vector3.SmoothDamp(transform.position, target.position + offset, ref velocity, smoothTime);
        }
    }
}
