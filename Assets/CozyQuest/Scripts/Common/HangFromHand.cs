using UnityEngine;

namespace CozyQuest
{
    /// <summary>Something carried hanging from a hand — a basket, a lantern, a bucket — kept upright under the hand as the
    /// arm swings, turned the way its carrier faces. Put it on the carried thing (a child of the carrier, not of the hand
    /// bone, so it does not tilt with the wrist); whoever carries it shows and hides it with SetActive.</summary>
    public sealed class HangFromHand : MonoBehaviour
    {
        [Tooltip("The hand bone it hangs from.")] public Transform hand;
        [Tooltip("Who carries it: it faces the way they face.")] public Transform carrier;
        [Tooltip("How far below the hand its foot hangs (its handle's height).")] public float drop = .3f;

        void LateUpdate() => Place();
        /// <summary>Under the hand now (the carrier calls it before drawing anything in it, so the two never part).</summary>
        public void Place()
        {
            Transform by = carrier ? carrier : transform.parent;
            Vector3 at = hand ? hand.position : by ? by.position + by.right * -.3f + Vector3.up * .9f : transform.position;
            transform.SetPositionAndRotation(at + Vector3.down * drop, Quaternion.Euler(0f, by ? by.eulerAngles.y : 0f, 0f));
        }
    }
}
