using UnityEngine;

namespace CozyQuest
{
    public sealed class ChoppableTree : MonoBehaviour
    {
        public Transform crown;
        public int hits = 3;
        public int logs = 2;
        public bool IsStump => hits <= 0;
        public float Feedback { get; private set; }
        Vector3 restScale;
        void Awake() { restScale = transform.localScale; }
        void Update()
        {
            Feedback = Mathf.MoveTowards(Feedback, 0f, Time.deltaTime * 3f);
            if (!IsStump) transform.localScale = restScale + Vector3.one * (Mathf.Sin(Feedback * 18f) * Feedback * .035f);
        }
        public string Chop(PlayerBag bag)
        {
            if (IsStump) return "This tree is already a stump.";
            if (hits == 1 && (!bag || bag.Space < logs)) return "Make room in your satchel for two logs.";
            hits--; Feedback = 1f;
            if (!IsStump) return "Chop! " + hits + " more hits to fell this tree.";
            if (crown) crown.gameObject.SetActive(false);
            transform.localScale = new Vector3(restScale.x, .18f, restScale.z);
            Vector3 at = transform.position; at.y -= restScale.y - .18f; transform.position = at;
            bag.Add("Wood log", logs);
            return "Two wood logs collected. A stump remains.";
        }
    }
}
