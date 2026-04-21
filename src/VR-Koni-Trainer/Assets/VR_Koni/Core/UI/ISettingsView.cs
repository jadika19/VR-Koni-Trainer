using System;

namespace VR_Koni.Core.UI
{
    public interface ISettingsView
    {
        event Action<float>  OnVolumeChanged;
        event Action<string> OnLanguageCodeChanged;
        event Action<bool>   OnHandednessChanged;
        event Action<bool>   OnMirrorMovementToggled;

        void SetVolume(float volume);
        void SetHandedness(bool isLeftHanded);
        void SetMirrorMovement(bool value);
    }
}
