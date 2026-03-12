using System;
using System.Runtime.CompilerServices;
using Unity.Properties;
using UnityEngine.UIElements;

namespace VR_Koni.Features.Authentication
{
    [GeneratePropertyBag]
    public partial class RegisterViewModel : INotifyBindablePropertyChanged
    {
        public event EventHandler<BindablePropertyChangedEventArgs> propertyChanged;

        [CreateProperty]
        public string ErrorMessage { get => errorMessage; private set { errorMessage = value; Notify(); } }
        private string errorMessage;

        [CreateProperty]
        public bool IsErrorVisible { get => isErrorVisible; private set { isErrorVisible = value; Notify(); } }
        private bool isErrorVisible;

        [CreateProperty]
        public bool IsNotLoading => !isLoading;

        [CreateProperty]
        public bool IsLoading { get => isLoading; private set { isLoading = value; Notify(); Notify(nameof(IsNotLoading)); } }
        private bool isLoading;

        public void SetError(string message) { ErrorMessage = message; IsErrorVisible = true; }
        public void ClearError()             { ErrorMessage = null;    IsErrorVisible = false; }
        public void SetLoading(bool loading) { IsLoading = loading; }
        public void Reset()                  { ClearError(); IsLoading = false; }

        private void Notify([CallerMemberName] string property = "") =>
            propertyChanged?.Invoke(this, new BindablePropertyChangedEventArgs(property));
    }
}
