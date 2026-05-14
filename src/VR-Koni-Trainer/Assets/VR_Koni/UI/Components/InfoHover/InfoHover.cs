using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Localization;

namespace VR_Koni.UI.Common.Scripts.Components.InfoHover
{
    [UxmlElement]
    public partial class InfoHover : VisualElement
    {
        private Label info;
        private Label infoBox;
        [UxmlAttribute]
        private string table { get; set; }
        [UxmlAttribute]
        private string tableentry {get;set;}
        [UxmlAttribute] 
        private int hierarchydepth {get;set;}
        private bool built;
        private VisualElement root;
        
        public InfoHover()
        {
            RegisterCallback<AttachToPanelEvent>(OnAttach);
            RegisterCallback<DetachFromPanelEvent>(OnDetach);
        }
        
        private void OnAttach(AttachToPanelEvent evt)
        {
            if (built)
            {
                return;
            }
            built = true;
            root = GetRoot(this);
            AddVisualElements();
            ApplyLocalization();
        }
        
        private void OnDetach(DetachFromPanelEvent evt)
        {
        }

        private void AddVisualElements()
        {
            infoBox?.parent?.Remove(infoBox);
            if (info?.parent != null) Remove(info);

            infoBox = new Label
            {
                text = "Cant find table entry",
            };
            infoBox.AddToClassList("info-box");

            info = new Label
            {
                text = "i",
                focusable = true,
                tabIndex = 0,
            };
            info.AddToClassList("info-button");

            info.RegisterCallback<PointerEnterEvent>(_ => ShowInfo());
            info.RegisterCallback<PointerLeaveEvent>(_ => HideInfo());

            info.RegisterCallback<FocusInEvent>(_ => ShowInfo());
            info.RegisterCallback<FocusOutEvent>(_ => HideInfo());

            VisualElement top = this;
            for (int i = 0; i < hierarchydepth; i++)
            {
                if (top.parent == null) break;
                top = top.parent;
            }
            top.Add(infoBox);
            Add(info);
        }

        private void ShowInfo()
        {
            Vector2 worldPos = info.worldBound.position;
            Vector2 localPs = infoBox.parent.WorldToLocal(worldPos);
            
            infoBox.style.position = Position.Absolute;
            infoBox.style.left  = localPs.x;
            infoBox.style.top   = localPs.y - infoBox.resolvedStyle.height + 60f;
            infoBox.style.display =  DisplayStyle.Flex;
            infoBox.BringToFront();
        }

        private void HideInfo()
        {
            infoBox.style.display = DisplayStyle.None;
        }
        
        [UxmlAttribute]
        public string Table
        {
            get => table;
            set
            {
                table = value;
                ApplyLocalization();
            }
        }
        
        [UxmlAttribute]
        public string TableEntry
        {
            get => tableentry;
            set
            {
                tableentry = value;
                ApplyLocalization();
            }
        }

        public int HierarchyDepth
        {
            get => hierarchydepth;
            set
            {
                hierarchydepth = value;
                AddVisualElements();
            }
        }
        
        private void ApplyLocalization()
        {
            if (infoBox == null)
                return;

            if (!string.IsNullOrEmpty(Table) && !string.IsNullOrEmpty(TableEntry)) 
            {
                infoBox.SetBinding("text", new LocalizedString(Table, TableEntry));
            }
            
        }
        private VisualElement GetRoot(VisualElement element)
        {
            while (element.parent != null)
            {
                element = element.parent;
            }
            return element;
        }
    }
}
