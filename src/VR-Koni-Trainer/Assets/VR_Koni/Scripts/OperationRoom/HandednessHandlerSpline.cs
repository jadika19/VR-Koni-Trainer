using UnityEngine;
using UnityEngine.Splines;
using VContainer;
using VR_Koni.Core.Services;

namespace VR_Koni.OperationRoom
{
    [RequireComponent(typeof(SplineContainer))]
    public class HandednessHandlerSpline : MonoBehaviour
    {
        private ISessionService sessionService;

        [Inject]
        public void Construct(ISessionService sessionService)
        {
            this.sessionService = sessionService;
        }

        private void Awake()
        {
            if (sessionService?.CurrentUser == null) return;
            if (!sessionService.CurrentUser.Preferences.IsLeftHanded) return;

            MirrorSpline();
        }

        private void MirrorSpline()
        {
            SplineContainer container = GetComponent<SplineContainer>();
            Spline spline = container.Spline;
            Transform containerTrans = container.transform;
            int count = spline.Count;

            for (int i = 0; i < count; i++)
            {
                BezierKnot knot = spline[i];
                
                Vector3 worldPos = containerTrans.TransformPoint(knot.Position);
                Quaternion worldRot = containerTrans.rotation * knot.Rotation;
                
                Vector3 worldTanInDir = worldRot * knot.TangentIn;
                Vector3 worldTanOutDir = worldRot * knot.TangentOut;

                worldPos.z *= -1f;
                
                Vector3 worldForward = worldRot * Vector3.forward;
                Vector3 worldUp = worldRot * Vector3.up;
                worldForward.z *= -1f;
                worldUp.z *= -1f;
                Quaternion newWorldRot = Quaternion.LookRotation(worldForward, worldUp);
                
                worldTanInDir.z *= -1f;
                worldTanOutDir.z *= -1f;

                knot.Position = containerTrans.InverseTransformPoint(worldPos);
                knot.Rotation = Quaternion.Inverse(containerTrans.rotation) * newWorldRot;
                
                Quaternion totalRotInv = Quaternion.Inverse(containerTrans.rotation * knot.Rotation);
                
                knot.TangentIn = totalRotInv * worldTanInDir;
                knot.TangentOut = totalRotInv * worldTanOutDir;

                spline[i] = knot;
            }
        }
    }
}
