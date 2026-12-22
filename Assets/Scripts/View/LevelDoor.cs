using UnityEngine;

namespace Night
{
    // The big door to the next level. Set Opened; the leaves swing by themselves and the light behind them comes on.
    public class LevelDoor : MonoBehaviour
    {
        public Transform left, right, glow, beam; public Light lamp;
        public bool Opened; [Range(0, 1)] public float Open; // 0 closed .. 1 open
        const float Seconds = 3.5f, Angle = 105, Bright = 6;
        void Awake() => Show();
        void Update()
        {
            float to = Opened ? 1 : 0; if (Open == to) return; Open = Mathf.MoveTowards(Open, to, Time.deltaTime / Seconds); Show();
        }
        public void Show()
        {
            float e = Mathf.SmoothStep(0, 1, Open); left.localRotation = Quaternion.Euler(0, Angle * e, 0); right.localRotation = Quaternion.Euler(0, -Angle * e, 0);
            glow.gameObject.SetActive(Open > 0); beam.gameObject.SetActive(Open > 0); beam.localScale = new Vector3(e, 1, e); lamp.enabled = Open > 0; lamp.intensity = Bright * e;
        }
    }
}
