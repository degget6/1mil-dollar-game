using UnityEngine;

namespace Night
{
    // Slowly turns a landmark of the city: the big wheel, a carousel, a shop sign. Cabins keep hanging down.
    public class FerrisWheel : MonoBehaviour
    {
        public Transform wheel; public Transform[] cabins; public Vector3 axis = Vector3.forward; public float speed = 4; // degrees per second
        void Update()
        {
            wheel.localRotation = Quaternion.AngleAxis(Time.time * speed, axis); var up = transform.rotation; foreach (var c in cabins) c.rotation = up;
        }
    }
}
