using UnityEngine;
using UnityEngine.UIElements;

namespace VR_Koni.UI.Components.Spinner
{
    /// <summary>
    /// Rotates whatever element it is attached to. Pure behaviour, no look.
    /// Drives the rotation with a scheduler tick because USS transitions fire
    /// once and cannot loop.
    /// </summary>
    public class SpinnerManipulator : Manipulator
    {
        private readonly float degreesPerSecond;
        private IVisualElementScheduledItem tick;

        public SpinnerManipulator(float degreesPerSecond = 360f) =>
            this.degreesPerSecond = degreesPerSecond;

        protected override void RegisterCallbacksOnTarget()
        {
            // Angle derived from wall-clock time, so the speed is independent of tick jitter.
            // Time.unscaledTime keeps it spinning even if Time.timeScale == 0 during a load.
            tick = target.schedule.Execute(() =>
            {
                float angle = (Time.unscaledTime * degreesPerSecond) % 360f;
                target.style.rotate = new StyleRotate(new Rotate(angle));
            }).Every(16); // ~60 fps
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            tick?.Pause();
            tick = null;
            target.style.rotate = new StyleRotate(new Rotate(0f)); // reset, don't freeze mid-angle
        }
    }
}
