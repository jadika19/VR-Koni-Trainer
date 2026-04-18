using UnityEngine;
using VContainer;
using VR_Koni.Core.Services;

namespace VR_Koni.OperationRoom
{
    /// <summary>
    /// a handler to perform mirroring based on the current user's handedness preference.
    /// The initial transformation of a gameobject is mirrored. As a default the initial transformation should be on
    /// the righthand side
    /// </summary>
    public class HandednessHandler : MonoBehaviour
    {   
        // Start is called once before the first execution of Update after the MonoBehaviour is created
        private Transform gameObjektTransform;
        [SerializeField] private bool scaleMirror = true;
        [SerializeField] private bool rotateMirror = false;
        [SerializeField] private string mirrorGameObjectName = "Room";
        [SerializeField] private bool flip = false;
        private bool isLeftHanded = false;
        private ISessionService sessionService;

        [Inject]
        public void Construct(ISessionService sessionService)
        {
            this.sessionService = sessionService;
        }
        
        /// <summary>
        /// calculate the bounds of a given transformation
        /// </summary>
        /// <param name="root">the transformation which bounds should be calculated</param>
        /// <returns>the bounds of a transformation</returns>
        private Bounds CalculateBounds(Transform root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return new Bounds(root.position, Vector3.zero);

            Bounds bounds = renderers[0].bounds;
            foreach (Renderer r in renderers)
            {
                bounds.Encapsulate(r.bounds);
            }
            return bounds;
        }

        private void Awake()
        {
            GameObject room = GameObject.Find(mirrorGameObjectName);
            if (room == null)
                return;
            
            gameObjektTransform = room.transform;
            
            if (sessionService?.CurrentUser == null)
                return;
        
            isLeftHanded = sessionService.CurrentUser.Preferences.IsLeftHanded;

            if (!isLeftHanded) return;

            if (flip)
            {
                Vector3 position = transform.position;
                position.z *= -1;
                transform.position = position;
            }
            else
            {   
                if (gameObjektTransform == null)
                {
                    Debug.LogError("No game object transform is set");
                    return;
                }

                // Calculate the middlepoint of the z-axis of the gameobject
                Bounds bounds = CalculateBounds(gameObjektTransform);
                float centerZ = bounds.center.z;

                // current Position
                Vector3 pos = transform.position;

                // mirror on z-axis
                float distanceToCenterZ = pos.z - centerZ;

                pos.z = centerZ - distanceToCenterZ;
 

                transform.position = pos;
            }
            
            if(rotateMirror)
            {
                if (flip)
                {
                    Vector3 rotation = transform.rotation.eulerAngles;
                    rotation.y = -rotation.y;
                    transform.rotation = Quaternion.Euler(rotation);
                }
                else
                {
                    Vector3 forward = transform.forward;
                    forward.z *= -1;
                    transform.rotation = Quaternion.LookRotation(forward, transform.up);
                }
            }
            
            if(scaleMirror){            // mirror scale on z-axis
                Vector3 scale = transform.localScale;
                scale.z *= -1;  
                transform.localScale = scale;}
        }
        
    
    }
    
    
}
