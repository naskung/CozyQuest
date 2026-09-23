using UnityEngine;

namespace CozyQuest
{
    [RequireComponent(typeof(Camera))]
    public sealed class VillageCamera : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(15.4f, 28.3f, -23.8f);
        public float smoothTime = .18f;
        Vector3 velocity;
        Vector3 lookAhead;
        float footfall;
        VillagePlayer player;
        void OnEnable() { Snap(); }
        public void Snap()
        {
            if (!target) return;
            transform.position = target.position + offset;
            transform.rotation = Quaternion.LookRotation(-offset);
            velocity = lookAhead = Vector3.zero;
            footfall = 0f;
            player = target.GetComponent<VillagePlayer>();
        }
        // Only a two-to-three-centimetre vertical response. No rotation or random camera shake.
        public void Footfall(float runAmount = 0f) { footfall = Mathf.Lerp(.02f, .03f, runAmount); }
        void LateUpdate()
        {
            if (!target) return;
            Vector3 desiredLookAhead = player ? Vector3.ClampMagnitude(player.PlanarVelocity * .12f, Mathf.Lerp(.5f, .8f, player.RunAmount)) : Vector3.zero;
            lookAhead = Vector3.Lerp(lookAhead, desiredLookAhead, 1f - Mathf.Exp(-6f * Time.deltaTime));
            footfall *= Mathf.Exp(-15f * Time.deltaTime);
            transform.position = Vector3.SmoothDamp(transform.position, target.position + offset + lookAhead + Vector3.up * footfall, ref velocity, smoothTime);
        }
    }
}
