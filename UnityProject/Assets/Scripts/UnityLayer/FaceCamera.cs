using UnityEngine;

namespace Valley.UnityLayer
{
    /// <summary>Turns a label (TextMesh) toward the main camera so place names are readable. UNVERIFIED.</summary>
    public sealed class FaceCamera : MonoBehaviour
    {
        private void LateUpdate()
        {
            Camera c = Camera.main;
            if (c != null) transform.rotation = c.transform.rotation;
        }
    }
}
