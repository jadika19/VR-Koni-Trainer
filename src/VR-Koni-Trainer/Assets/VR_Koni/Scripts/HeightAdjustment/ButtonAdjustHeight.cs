namespace VR_Koni.HeightAdjustment
{
    using UnityEngine;
    using UnityEngine.UI;
    using UnityEngine.EventSystems;

    public class ButtonAdustHeight : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private string tagToMove; 
        [SerializeField] private float speed = 0.01f;
        [SerializeField] private string direction;
        private bool isButtonHeld = false;
        private GameObject[] gameObjectsToMove;

        void Start()
        {
            gameObjectsToMove = GameObject.FindGameObjectsWithTag(tagToMove);
        }

        void Update()
        {
            if (isButtonHeld)
            {
                foreach (GameObject obj in gameObjectsToMove)
                {
                    if (direction == "up")
                    {
                        obj.transform.Translate(Vector3.up * (speed * Time.deltaTime), Space.World);
                    }
                    else
                    {
                        obj.transform.Translate(Vector3.down * (speed * Time.deltaTime), Space.World);
                    }
                }
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            isButtonHeld = true;
            gameObjectsToMove = GameObject.FindGameObjectsWithTag(tagToMove);

        }

        public void OnPointerUp(PointerEventData eventData)
        {
            isButtonHeld = false;
        }
    }
}
