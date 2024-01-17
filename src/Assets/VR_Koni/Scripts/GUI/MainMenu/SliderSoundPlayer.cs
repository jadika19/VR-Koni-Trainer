using UnityEngine;
using UnityEngine.EventSystems;
using VR_Koni.Helper;

namespace VR_Koni
{
    public class SliderSoundPlayer : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private AudioSourceFade audioSource;

        public void OnPointerDown(PointerEventData eventData)
        {
            audioSource.Play();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            audioSource.Stop();
        }
    }
}
