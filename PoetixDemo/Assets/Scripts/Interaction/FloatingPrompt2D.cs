using UnityEngine;

namespace PoetixDemo.Interaction
{
    /// <summary>
    /// Gently bobs the "[E] Talk" label above an NPC. The NPC's Dialogue Starter shows and hides this object
    /// (its Interaction Prompt), so this script only handles the motion.
    /// </summary>
    public class FloatingPrompt2D : MonoBehaviour
    {
        [SerializeField] private float bobSpeed = 3.5f;
        [SerializeField] private float bobHeight = 0.08f;

        private Vector3 _initialLocalPos;

        private void Awake()
        {
            _initialLocalPos = transform.localPosition;
        }

        private void OnDisable()
        {
            transform.localPosition = _initialLocalPos;
        }

        private void Update()
        {
            float y = _initialLocalPos.y + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            transform.localPosition = new Vector3(_initialLocalPos.x, y, _initialLocalPos.z);
        }
    }
}
