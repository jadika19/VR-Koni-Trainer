using System;
using System.Runtime.CompilerServices;
using Unity.Properties;
using UnityEngine.UIElements;
using VR_Koni.Domain;
using VR_Koni.ScriptableObjects;

namespace VR_Koni.Features.Admin
{
    /// <summary>
    /// Bindable ViewModel for the admin cutting depth configuration of a patient. Set by AdminPresenter as the UXML data source.
    /// </summary>
    [GeneratePropertyBag]
    public partial class PatientSettingsViewModel : INotifyBindablePropertyChanged
    {
        public event EventHandler<BindablePropertyChangedEventArgs> propertyChanged;

        private int idealCutDepthMin;
        private int idealCutDepthMax;

        // TwoWay binding: IntegerField in UXML writes directly into these properties.
        /// <summary>Minimum cutting depth in millimeters. TwoWay-bound to the IntegerField in the admin panel.</summary>
        [CreateProperty]
        public int IdealCutDepthMin
        {
            get => idealCutDepthMin;
            set { idealCutDepthMin = value; Notify(); }
        }

        /// <summary>Maximum cutting depth in millimeters. TwoWay-bound to the IntegerField in the admin panel.</summary>
        [CreateProperty]
        public int IdealCutDepthMax
        {
            get => idealCutDepthMax;
            set { idealCutDepthMax = value; Notify(); }
        }

        // Loads values from SQLite (or SO defaults if no override has been saved yet).
        /// <summary>
        /// Populates the ViewModel with SQLite overrides or SO defaults when no override is set.
        /// </summary>
        public void LoadFrom(PatientSettings settings, PatientSO patient)
        {
            IdealCutDepthMin = settings.IdealCutDepthMin != 0
                ? settings.IdealCutDepthMin
                : patient.IdealCuttingDepth.x;
            IdealCutDepthMax = settings.IdealCutDepthMax != 0
                ? settings.IdealCutDepthMax
                : patient.IdealCuttingDepth.y;
        }

        /// <summary>Creates a PatientSettings domain object from the current ViewModel values.</summary>
        public PatientSettings ToModel(int patientId) => new PatientSettings
        {
            PatientId    = patientId,
            IdealCutDepthMin = IdealCutDepthMin,
            IdealCutDepthMax = IdealCutDepthMax,
        };

        void Notify([CallerMemberName] string prop = "") =>
            propertyChanged?.Invoke(this, new BindablePropertyChangedEventArgs(prop));
    }
}
