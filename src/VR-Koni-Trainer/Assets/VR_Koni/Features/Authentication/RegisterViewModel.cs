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
        public string ErrorMessage { get => _errorMessage; private set { _errorMessage = value; Notify(); } }
        private string _errorMessage;

        [CreateProperty]
        public bool IsErrorVisible { get => _isErrorVisible; private set { _isErrorVisible = value; Notify(); } }
        private bool _isErrorVisible;

        [CreateProperty]
        public bool IsNotLoading { get => !_isLoading; }

        [CreateProperty]
        public bool IsLoading { get => _isLoading; private set { _isLoading = value; Notify(); Notify(nameof(IsNotLoading)); } }
        private bool _isLoading;

        public void SetError(string message) { ErrorMessage = message; IsErrorVisible = true; }
        public void ClearError()             { ErrorMessage = null;    IsErrorVisible = false; }
        public void SetLoading(bool loading) { IsLoading = loading; }
        public void Reset()                  { ClearError(); IsLoading = false; }

        private void Notify([CallerMemberName] string property = "") =>
            propertyChanged?.Invoke(this, new BindablePropertyChangedEventArgs(property));
    }
}
