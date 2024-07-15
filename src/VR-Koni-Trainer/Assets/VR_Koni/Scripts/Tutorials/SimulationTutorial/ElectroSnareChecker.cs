using System;
using UnityEngine;
using UnityEngine.UI;
using Valve.VR.InteractionSystem;

namespace VR_Koni.Tutorials
{
    public class ElectroSnareChecker : MonoBehaviour
    {
        public GameObject electroSnare;
        public Button nextButtonTask2_1;
        public Button nextButtonTask2_2;
        public GameObject task2_1;
        public GameObject task2_2;

        private void Start()
        {
            Debug.Log("Electro Snare Checker Start");
            nextButtonTask2_1.gameObject.SetActive(false);
            nextButtonTask2_2.gameObject.SetActive(false);
            SetupEvents(electroSnare);
        }

        private void OnDestroy()
        {
            RemoveEvents(electroSnare);
        }

        private void SetupEvents(GameObject snare)
        {
            Debug.Log("Setting up events");
            if (snare != null)
            {
                var interactable = snare.GetComponent<Interactable>();
                if (interactable != null)
                {
                    Debug.Log("registering events");
                    interactable.onAttachedToHand += OnSnareGrabbed;
                    interactable.onDetachedFromHand += OnSnareReleased;
                }
                else
                {
                    Debug.LogWarning($"{snare.name} does not have an Interactable component.");
                }
            }
            else
            {
                Debug.LogWarning("Electro Snare not found.");
            }
        }

        private void RemoveEvents(GameObject snare)
        {
            if (snare != null)
            {
                var interactable = snare.GetComponent<Interactable>();
                if (interactable != null)
                {
                    interactable.onAttachedToHand -= OnSnareGrabbed;
                    interactable.onDetachedFromHand -= OnSnareReleased;
                }
            }
        }
        
        private void OnSnareGrabbed(Hand hand)
        {
            if (IsTask2_1Active())
            {
                Debug.Log("Snare grabbed");
                nextButtonTask2_1.gameObject.SetActive(true);
            }
        }
        
        private void OnSnareReleased(Hand hand)
        {
            if (IsTask2_2Active())
            {
                Debug.Log("Snare released");
                nextButtonTask2_2.gameObject.SetActive(true);
            }
        }
        
        private bool IsTask2_1Active()
        {
            return task2_1 != null && task2_1.activeSelf;
        }
        
        private bool IsTask2_2Active()
        {
            return task2_2 != null && task2_2.activeSelf;
        }
    }
}
