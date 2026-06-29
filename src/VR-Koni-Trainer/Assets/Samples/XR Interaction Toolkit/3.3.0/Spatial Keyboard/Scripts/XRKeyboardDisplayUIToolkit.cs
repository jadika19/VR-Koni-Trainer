#if TEXT_MESH_PRO_PRESENT || (UGUI_2_0_PRESENT && UNITY_6000_0_OR_NEWER)
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine.Events;
using UnityEngine.UIElements;

namespace UnityEngine.XR.Interaction.Toolkit.Samples.SpatialKeyboard
{
    /// <summary>
    /// Utility class to facilitate UI Toolkit TextField usage with <see cref="XRKeyboard"/>.
    /// Supports multiple TextFields in a UI Document, including ones created at runtime.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class XRKeyboardDisplayUIToolkit : MonoBehaviour
    {
        [SerializeField] [Tooltip("UI Document containing the text fields.")]
        private UIDocument m_UIDocument;

        public UIDocument uiDocument
        {
            get => m_UIDocument;
            set
            {
                m_UIDocument = value;
                RebindTextFields();
            }
        }

        [SerializeField]
        [Tooltip("Keyboard for this display to monitor and interact with. If empty this will default to the GlobalNonNativeKeyboard keyboard.")]
        private XRKeyboard m_Keyboard;

        public XRKeyboard keyboard
        {
            get => m_Keyboard;
            set => SetKeyboard(value);
        }

        [SerializeField]
        [Tooltip("If true, this display will use the keyboard reference. If false or if the keyboard field is empty, this display will use global keyboard.")]
        private bool m_UseSceneKeyboard;

        public bool useSceneKeyboard
        {
            get => m_UseSceneKeyboard;
            set => m_UseSceneKeyboard = value;
        }

        [SerializeField]
        [Tooltip("If true, this display will update with each key press. If false, this display will update on OnTextSubmit.")]
        private bool m_UpdateOnKeyPress = true;

        public bool updateOnKeyPress
        {
            get => m_UpdateOnKeyPress;
            set => m_UpdateOnKeyPress = value;
        }

        [SerializeField]
        [Tooltip("If true, this display will always subscribe to the keyboard updates. If false, this display will subscribe to keyboard when a text field gains focus.")]
        private bool m_AlwaysObserveKeyboard;

        public bool alwaysObserveKeyboard
        {
            get => m_AlwaysObserveKeyboard;
            set => m_AlwaysObserveKeyboard = value;
        }

        [SerializeField]
        [Tooltip("If true, this display will use the text field's max length to limit the update text from the keyboard and will pass this into the keyboard when opening.")]
        private bool m_MonitorTextFieldMaxLength = true;

        public bool monitorTextFieldMaxLength
        {
            get => m_MonitorTextFieldMaxLength;
            set => m_MonitorTextFieldMaxLength = value;
        }

        [SerializeField]
        [Tooltip("If true, this display will clear the text field text on text submit from the keyboard.")]
        private bool m_ClearTextOnSubmit;

        public bool clearTextOnSubmit
        {
            get => m_ClearTextOnSubmit;
            set => m_ClearTextOnSubmit = value;
        }

        [SerializeField] [Tooltip("If true, this display will clear the text field text when the keyboard opens.")]
        private bool m_ClearTextOnOpen;

        public bool clearTextOnOpen
        {
            get => m_ClearTextOnOpen;
            set => m_ClearTextOnOpen = value;
        }

        [SerializeField]
        [Tooltip("If true, this display will close the keyboard it is observing when this GameObject is disabled.")]
        private bool m_HideKeyboardOnDisable = true;

        public bool hideKeyboardOnDisable
        {
            get => m_HideKeyboardOnDisable;
            set => m_HideKeyboardOnDisable = value;
        }

        [Header("Dynamic TextFields")]
        [SerializeField]
        [Tooltip("Automatically rebind when TextFields are added/removed at runtime.")]
        private bool m_AutoRebindDynamicFields = true;

        [SerializeField] [Tooltip("Seconds between dynamic rebind checks.")]
        private float m_DynamicRebindInterval = 0.5f;

        [Header("Events")] public UnityEvent<string> onTextSubmitted = new();
        public UnityEvent onKeyboardOpened = new();
        public UnityEvent onKeyboardClosed = new();
        public UnityEvent onKeyboardFocusChanged = new();

        private XRKeyboard m_ActiveKeyboard;
        private bool m_IsActivelyObservingKeyboard;
        private TextField m_FocusedTextField;
        private GameObject m_CurrentProxyObject;
        private TMP_InputField m_CurrentProxyInputField;
        private List<TextField> m_TextFields = new();
        private Coroutine m_RebindCoroutine;

        public TextField focusedTextField => m_FocusedTextField;

        private void Awake()
        {
            if (m_UIDocument == null)
                m_UIDocument = GetComponent<UIDocument>();

            m_ActiveKeyboard = m_Keyboard;

            if (m_AlwaysObserveKeyboard && m_ActiveKeyboard != null)
                StartObservingKeyboard(m_ActiveKeyboard);
        }

        private void OnEnable()
        {
            RebindTextFields();
            StartDynamicRebind();
        }

        private void OnDisable()
        {
            StopDynamicRebind();
            UnbindTextFields();

            bool isObservingKeyboard = m_ActiveKeyboard != null && m_ActiveKeyboard.gameObject.activeInHierarchy &&
                                       m_IsActivelyObservingKeyboard;
            if (m_HideKeyboardOnDisable && isObservingKeyboard && m_ActiveKeyboard.isOpen)
                m_ActiveKeyboard.Close();
        }

        private void OnDestroy()
        {
            if (m_ActiveKeyboard != null && m_ActiveKeyboard.isOpen)
                m_ActiveKeyboard.Close();
            StopDynamicRebind();
            UnbindTextFields();
            StopObservingKeyboard(m_ActiveKeyboard);
            DestroyProxyInputField();
        }

        private void Start()
        {
            if (m_ActiveKeyboard == null || !m_UseSceneKeyboard)
                m_ActiveKeyboard = GlobalNonNativeKeyboard.instance.keyboard;

            bool observeOnStart = m_AlwaysObserveKeyboard && m_ActiveKeyboard != null && !m_IsActivelyObservingKeyboard;
            if (observeOnStart)
                StartObservingKeyboard(m_ActiveKeyboard);
        }

        private void StartDynamicRebind()
        {
            if (m_AutoRebindDynamicFields && m_RebindCoroutine == null)
                m_RebindCoroutine = StartCoroutine(DynamicRebindRoutine());
        }

        private void StopDynamicRebind()
        {
            if (m_RebindCoroutine != null)
            {
                StopCoroutine(m_RebindCoroutine);
                m_RebindCoroutine = null;
            }
        }

        private IEnumerator DynamicRebindRoutine()
        {
            WaitForSeconds wait = new(m_DynamicRebindInterval);
            while (true)
            {
                TryRebindIfChanged();
                yield return wait;
            }
        }

        private void TryRebindIfChanged()
        {
            if (m_UIDocument == null || m_UIDocument.rootVisualElement == null)
                return;

            int count = 0;
            bool allTracked = true;
            m_UIDocument.rootVisualElement.Query<TextField>().ForEach(textField =>
            {
                count++;
                if (!m_TextFields.Contains(textField))
                    allTracked = false;
            });

            // Rebind not only when the field count changes, but also when the set of
            // fields was swapped while keeping the same count (e.g. a container is
            // Clear()-ed and immediately re-populated with a new TextField instance,
            // as the Nextcloud provider UI does). A pure count comparison misses that
            // swap and leaves the live field without keyboard callbacks.
            if (count != m_TextFields.Count || !allTracked)
                RebindTextFields();
        }

        private void SetKeyboard(XRKeyboard updateKeyboard, bool observeKeyboard = true)
        {
            if (ReferenceEquals(updateKeyboard, m_Keyboard))
                return;

            StopObservingKeyboard(m_ActiveKeyboard);
            m_Keyboard = updateKeyboard;
            m_ActiveKeyboard = m_Keyboard;

            if (m_ActiveKeyboard != null && (observeKeyboard || m_AlwaysObserveKeyboard))
                StartObservingKeyboard(m_ActiveKeyboard);
        }

        private void StartObservingKeyboard(XRKeyboard activeKeyboard)
        {
            if (activeKeyboard == null || m_IsActivelyObservingKeyboard)
                return;

            activeKeyboard.onTextUpdated.AddListener(OnTextUpdate);
            activeKeyboard.onTextSubmitted.AddListener(OnTextSubmit);
            activeKeyboard.onClosed.AddListener(KeyboardClosing);
            activeKeyboard.onOpened.AddListener(KeyboardOpening);
            activeKeyboard.onFocusChanged.AddListener(KeyboardFocusChanged);

            m_IsActivelyObservingKeyboard = true;
        }

        private void StopObservingKeyboard(XRKeyboard activeKeyboard)
        {
            if (activeKeyboard == null)
                return;

            activeKeyboard.onTextUpdated.RemoveListener(OnTextUpdate);
            activeKeyboard.onTextSubmitted.RemoveListener(OnTextSubmit);
            activeKeyboard.onClosed.RemoveListener(KeyboardClosing);
            activeKeyboard.onOpened.RemoveListener(KeyboardOpening);
            activeKeyboard.onFocusChanged.RemoveListener(KeyboardFocusChanged);

            m_IsActivelyObservingKeyboard = false;
        }

        public void RebindTextFields()
        {
            UnbindTextFields();

            if (m_UIDocument == null || m_UIDocument.rootVisualElement == null)
                return;

            m_TextFields.Clear();
            m_UIDocument.rootVisualElement.Query<TextField>()
                        .ForEach(textField =>
                        {
                            m_TextFields.Add(textField);
                            RegisterTextFieldCallbacks(textField);
                        });
        }

        private void UnbindTextFields()
        {
            foreach (TextField textField in m_TextFields)
            {
                if (textField != null)
                    UnregisterTextFieldCallbacks(textField);
            }

            m_TextFields.Clear();
        }

        private void RegisterTextFieldCallbacks(TextField textField)
        {
            textField.RegisterCallback<FocusInEvent>(OnTextFieldFocusIn);
            textField.RegisterCallback<FocusOutEvent>(OnTextFieldFocusOut);
        }

        private void UnregisterTextFieldCallbacks(TextField textField)
        {
            textField.UnregisterCallback<FocusInEvent>(OnTextFieldFocusIn);
            textField.UnregisterCallback<FocusOutEvent>(OnTextFieldFocusOut);
        }

        private void OnTextFieldFocusIn(FocusInEvent evt)
        {
            TextField textField = evt.currentTarget as TextField;
            if (textField == null) return;

            m_FocusedTextField = textField;

            if (m_ClearTextOnOpen)
                textField.value = string.Empty;

            TMP_InputField tempInputField = CreateTemporaryInputField(textField);

            if (!m_UseSceneKeyboard || m_Keyboard == null)
            {
                m_ActiveKeyboard = GlobalNonNativeKeyboard.instance.keyboard;
                GlobalNonNativeKeyboard.instance.ShowKeyboard(tempInputField, m_MonitorTextFieldMaxLength);
            }
            else
                m_ActiveKeyboard.Open(tempInputField, m_MonitorTextFieldMaxLength);

            SyncCaretPosition(textField);
            onKeyboardOpened.Invoke();
            StartObservingKeyboard(m_ActiveKeyboard);
        }

        private void OnTextFieldFocusOut(FocusOutEvent evt)
        {
            TextField textField = evt.currentTarget as TextField;

            // In VR, clicking a World Space keyboard key causes the EventSystem to switch focus 
            // from the UI Toolkit TextField to the Keyboard Button. 
            // If the keyboard is OPEN, we assume the user is still "logically" interacting with this field,
            // so we DO NOT clear m_FocusedTextField. 
            if (m_ActiveKeyboard != null && m_ActiveKeyboard.isOpen)
                return;

            if (m_FocusedTextField == textField)
                m_FocusedTextField = null;
        }

        private void OnTextSubmit(KeyboardTextEventArgs args)
        {
            if (m_FocusedTextField == null) return;

            UpdateText(args.keyboardText);
            onTextSubmitted?.Invoke(args.keyboardText);

            if (m_ClearTextOnSubmit)
                m_FocusedTextField.value = string.Empty;
            
            NavigationSubmitEvent evt = NavigationSubmitEvent.GetPooled();
            evt.target = m_FocusedTextField;
            m_FocusedTextField.SendEvent(evt);
        }

        private void OnTextUpdate(KeyboardTextEventArgs args)
        {
            if (!m_UpdateOnKeyPress || m_FocusedTextField == null)
                return;

            UpdateText(args.keyboardText);
        }

        private void UpdateText(string text)
        {
            if (m_FocusedTextField == null) return;

            string updatedText = text;

            if (m_MonitorTextFieldMaxLength && m_FocusedTextField.maxLength > 0 &&
                updatedText.Length > m_FocusedTextField.maxLength)
                updatedText = updatedText.Substring(0, m_FocusedTextField.maxLength);

            m_FocusedTextField.value = updatedText;
            SyncCaretPosition(m_FocusedTextField);
        }

        private void SyncCaretPosition(TextField textField)
        {
            if (textField == null || m_ActiveKeyboard == null) return;

            int caretPosition = Mathf.Clamp(m_ActiveKeyboard.caretPosition, 0, textField.value?.Length ?? 0);

            textField.schedule.Execute(() =>
            {
                textField.selectIndex = caretPosition;
                textField.cursorIndex = caretPosition;
            });
        }

        private TMP_InputField CreateTemporaryInputField(TextField textField)
        {
            DestroyProxyInputField();

            m_CurrentProxyObject =
                new GameObject("TempInputField_Proxy", typeof(RectTransform), typeof(TMP_InputField));
            m_CurrentProxyObject.hideFlags = HideFlags.HideAndDontSave;
            m_CurrentProxyObject.transform.position = new Vector3(-10000, -10000, -10000);

            m_CurrentProxyInputField = m_CurrentProxyObject.GetComponent<TMP_InputField>();

            m_CurrentProxyInputField.text = textField.value ?? string.Empty;
            m_CurrentProxyInputField.characterLimit = m_MonitorTextFieldMaxLength && textField.maxLength > 0
                ? textField.maxLength : int.MaxValue;

            if (textField.isPasswordField)
            {
                m_CurrentProxyInputField.contentType = TMP_InputField.ContentType.Password;
                m_CurrentProxyInputField.inputType = TMP_InputField.InputType.Password;
            }
            else
            {
                m_CurrentProxyInputField.contentType = TMP_InputField.ContentType.Standard;
                m_CurrentProxyInputField.inputType = TMP_InputField.InputType.Standard;
            }

            if (textField.multiline)
                m_CurrentProxyInputField.lineType = TMP_InputField.LineType.MultiLineNewline;

            m_CurrentProxyInputField.shouldHideSoftKeyboard = true;

            return m_CurrentProxyInputField;
        }

        private void DestroyProxyInputField()
        {
            if (m_CurrentProxyObject != null)
            {
                Destroy(m_CurrentProxyObject);
                m_CurrentProxyObject = null;
                m_CurrentProxyInputField = null;
            }
        }

        private void KeyboardOpening(KeyboardTextEventArgs args)
        {
            Debug.Assert(args.keyboard == m_ActiveKeyboard);
            if (args.keyboard != m_ActiveKeyboard) return;

            if (m_FocusedTextField == null && !m_AlwaysObserveKeyboard)
                StopObservingKeyboard(m_ActiveKeyboard);
        }

        private void KeyboardClosing(KeyboardTextEventArgs args)
        {
            Debug.Assert(args.keyboard == m_ActiveKeyboard);
            if (args.keyboard != m_ActiveKeyboard) return;

            if (!m_AlwaysObserveKeyboard)
                StopObservingKeyboard(m_ActiveKeyboard);

            if (m_FocusedTextField != null)
            {
                m_FocusedTextField.Blur();
                m_FocusedTextField = null;
            }

            DestroyProxyInputField();

            onKeyboardClosed.Invoke();
        }

        private void KeyboardFocusChanged(KeyboardTextEventArgs args)
        {
            Debug.Assert(args.keyboard == m_ActiveKeyboard);
            if (args.keyboard != m_ActiveKeyboard) return;

            if (m_FocusedTextField == null && !m_AlwaysObserveKeyboard)
                StopObservingKeyboard(m_ActiveKeyboard);

            if (m_FocusedTextField == null)
                onKeyboardFocusChanged.Invoke();
        }
    }
}
#endif
