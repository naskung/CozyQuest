using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace CozyQuest
{
    /// <summary>The high isometric view: an orthographic camera up to the south-east of the wanderer, looking down about 52°,
    /// that follows them softly. The mouse wheel zooms between a close look and the lie of the land (houses, the market, the
    /// fields and the brook at once); with the hammer in hand it draws back a little and may go further out, for building.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class VillageCamera : MonoBehaviour
    {
        public Transform target;
        [Tooltip("From the wanderer to the camera. Its direction is the view (high to the south-east); its length only keeps "
            + "the near plane clear of the roofs, since the camera is orthographic.")]
        public Vector3 offset = new Vector3(15.1f, 35.5f, -23.3f);
        public float smoothTime = .18f;
        [Header("Zoom (mouse wheel): half the height of the view, in metres")]
        [Tooltip("Where play starts.")] public float zoom = 13f;
        public float closest = 6.5f, farthest = 24f;
        [Tooltip("How far out it may go with the hammer in hand, and how far it draws back when the hammer is taken.")]
        public float buildingFarthest = 34f, buildingView = 17f;
        [Tooltip("How much one notch of the wheel zooms.")] public float zoomStep = 1.14f;
        public float zoomTime = .14f;
        Vector3 velocity;
        Vector3 lookAhead;
        float footfall;
        float wanted, zoomVelocity, remembered = -1f;
        bool building;
        VillagePlayer player;
        Camera view;
        /// <summary>The zoom it is easing to (half the view's height, metres).</summary>
        public float Wanted => wanted;
        public bool Building => building;

        void OnEnable() { Snap(); }
        public void Snap()
        {
            view = GetComponent<Camera>();
            if (wanted <= 0f) wanted = zoom;
            if (view.orthographic) view.orthographicSize = wanted;
            zoomVelocity = 0f;
            if (!target) return;
            transform.position = target.position + offset;
            transform.rotation = Quaternion.LookRotation(-offset);
            velocity = lookAhead = Vector3.zero;
            footfall = 0f;
            player = target.GetComponent<VillagePlayer>();
        }
        /// <summary>Zooms to this half-height at once (the checks and the review shots).</summary>
        public void ZoomTo(float halfHeight)
        {
            wanted = Mathf.Clamp(halfHeight, closest, building ? buildingFarthest : farthest);
            zoomVelocity = 0f;
            if (view && view.orthographic) view.orthographicSize = wanted;
        }
        // Only a two-to-three-centimetre vertical response. No rotation or random camera shake.
        public void Footfall(float runAmount = 0f) { footfall = Mathf.Lerp(.02f, .03f, runAmount); }
        void LateUpdate()
        {
            if (!target) return;
            Zoom();
            Vector3 desiredLookAhead = player ? Vector3.ClampMagnitude(player.PlanarVelocity * .12f, Mathf.Lerp(.5f, .8f, player.RunAmount)) : Vector3.zero;
            lookAhead = Vector3.Lerp(lookAhead, desiredLookAhead, 1f - Mathf.Exp(-6f * Time.deltaTime));
            footfall *= Mathf.Exp(-15f * Time.deltaTime);
            transform.position = Vector3.SmoothDamp(transform.position, target.position + offset + lookAhead + Vector3.up * footfall, ref velocity, smoothTime);
        }
        void Zoom()
        {
            if (!view || !view.orthographic) return;
            if (wanted <= 0f) wanted = zoom;
            // The hammer draws the view back to see the plot; putting it away goes back to where it was, unless the wheel moved.
            bool hammer = player && player.InHand == ToolKind.Hammer;
            if (hammer != building)
            {
                building = hammer;
                if (building) { remembered = wanted; wanted = Mathf.Max(wanted, buildingView); }
                else if (remembered > 0f) { if (Mathf.Approximately(wanted, Mathf.Max(remembered, buildingView))) wanted = remembered; remembered = -1f; }
            }
            Mouse mouse = Mouse.current;
            if (mouse != null && !VillageKeys.Listening && !VillageWindows.AnyOpen && !(EventSystem.current && EventSystem.current.IsPointerOverGameObject()))
            {
                // The wheel reads about one a notch (a trackpad in smaller steps); anything far larger is a raw platform value.
                float notches = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(notches) > 10f) notches /= 120f;
                if (Mathf.Abs(notches) > .01f) wanted *= Mathf.Pow(zoomStep, -Mathf.Clamp(notches, -3f, 3f));
            }
            wanted = Mathf.Clamp(wanted, closest, building ? buildingFarthest : farthest);
            view.orthographicSize = Mathf.SmoothDamp(view.orthographicSize, wanted, ref zoomVelocity, zoomTime);
        }
    }
}
