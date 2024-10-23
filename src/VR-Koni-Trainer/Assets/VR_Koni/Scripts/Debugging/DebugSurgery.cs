using System.Collections;
using EditorCools;
using UnityEngine;
using Valve.VR.InteractionSystem.Sample;
using VR_Koni.ElectroSnare;

namespace VR_Koni.Debugging
{
    public class DebugSurgery : MonoBehaviour
    {
        public float Duration = 2f;
        private GameObject snareSnapToPostition;
        private readonly float timeStep = 60;
        private int steps;
        private int currentStep;
        private Vector3 startPoint;
        private Vector3 middlePoint;
        private Vector3 endPoint;

        [Button]
        public void StartOperation()
        {
            snareSnapToPostition = GameObject.Find("SnapPositionSnareOP");
            StartCoroutine(DebugSurgeryRoutine());
        }

        // ReSharper disable Unity.PerformanceAnalysis
        private IEnumerator DebugSurgeryRoutine()
        {
            GetComponent<LockToPoint>().enabled = false;

            Rigidbody rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            transform.position = snareSnapToPostition.transform.position;
            transform.rotation = snareSnapToPostition.transform.rotation;

            GetComponent<ElectroSnareVR>().SetDebugWireState(true);

            //Surgery-Bewegung

            startPoint = transform.position;
            middlePoint = transform.position + new Vector3(0.011f, -0.003f, 0.01f);
            endPoint = transform.position + new Vector3(-0.003f, 0.0032f, 0.0154f);
            steps = Mathf.RoundToInt(Duration * 60);

            InvokeRepeating(nameof(SurgeryMove), 0f, 1 / timeStep);

            rb.isKinematic = false;

            yield return null;
        }

        // ReSharper disable Unity.PerformanceAnalysis
        private void SurgeryMove()
        {
            if (currentStep <= steps)
            {
                float t = (float)currentStep / steps;

                // Berechnung der Parabelpunkte
                Vector3 a = Vector3.Lerp(startPoint, middlePoint, t);
                Vector3 b = Vector3.Lerp(middlePoint, endPoint, t);
                Vector3 position = Vector3.Lerp(a, b, t);

                // Setzen der neuen Position
                transform.position = position;

                // Erhöhe den Schrittzähler
                currentStep++;
            }
            else
            {
                // Beende die Wiederholung, wenn die Bewegung abgeschlossen ist
                GetComponent<ElectroSnareVR>().SetDebugWireState(false);
                GetComponent<ElectroSnareVR>().debugOver = true;

                CancelInvoke(nameof(SurgeryMove));
            }
        }
    }
}
