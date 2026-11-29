using UnityEngine;

namespace RecruitRush
{
    public class Billboard : MonoBehaviour
    {
        static Camera cam;

        void LateUpdate()
        {
            if (!cam) cam = Camera.main;
            if (cam) transform.rotation = cam.transform.rotation;
        }
    }
}
