using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace VR_Koni.UI.Common.Scripts.Components.Gallery
{   
    [UxmlElement]
    public partial class ImageGallery : VisualElement
    {
        private Dictionary<string, Texture2D> images = new Dictionary<string, Texture2D>();
        
        private ScrollView scrollView;
        private VisualElement fullscreenContainer;
        
        private int imageHeight = 90;
        private int imageWidth = 160;
        private int galleryWidth = 1920;
        private string folderPath = "no path";
        private bool showTitle = true;
        
        
        public ImageGallery()
        {   
            RegisterCallback<AttachToPanelEvent>(OnAttach);
            RegisterCallback<DetachFromPanelEvent>(OnDetach);
        }

        
        private void OnAttach(AttachToPanelEvent evt)
        {
            AddVisualElements();
        }
        
        
        private void OnDetach(DetachFromPanelEvent evt)
        {
            if (fullscreenContainer != null)
            {
                fullscreenContainer.UnregisterCallback<KeyDownEvent>(OnFullscreenKeyDown);
                fullscreenContainer.Q<Button>("fullscreenCloseButton").UnregisterCallback<ClickEvent>(OnFullscreenClose);
            }
        }
        
        
        private void AddVisualElements()
        {
            if (scrollView == null)
            {
                scrollView = new ScrollView
                            {
                                mode = ScrollViewMode.Horizontal, 
                                style = 
                                { 
                                    width = galleryWidth
                                }
                                
                            };
                            
                Add(scrollView);
            }
            else
            {
                scrollView.style.width= galleryWidth; 
                scrollView.Clear();
            }

            if (images == null) return;
            
            foreach (var image in images)
            {
                AddGalleryImage(image.Value, image.Key);
            }
        }
        
        
        private void LoadImagesFromFolder(string path)
        {
            if (!Directory.Exists(path)) return;
            images.Clear();
            
            string[] imageFiles = Directory.GetFiles(path, "*.*")
                                           .Where(f => f.EndsWith(".png") || f.EndsWith(".jpg") ||
                                                       f.EndsWith(".jpeg"))
                                           .ToArray();
            
            foreach (var file in imageFiles)
            {
                byte[] imageData = File.ReadAllBytes(file);
                    
                Texture2D texture = new Texture2D(2, 2);
                string fileName = Path.GetFileNameWithoutExtension(file);
                    
                    
                if (texture.LoadImage(imageData))
                {   
                    images.Add(fileName, texture);
                }
            }
        }
        
        
        private void AddGalleryImage(Texture2D texture, string title)
        {   
            VisualElement galleryImageContainer = new VisualElement
            {  
               style =
                {   
                    overflow = Overflow.Hidden,
                    position = Position.Relative,
                    width = imageWidth,
                    height = imageHeight + 10,
                    flexShrink = 0
                }
            };
            galleryImageContainer.AddToClassList("image-container");
            
            Image imageIcon = new Image
            {
                image = texture,
                style =
                {   
                    position = Position.Absolute,
                    top = 0,
                    left = 0,
                    width = imageWidth,
                    height = imageHeight,
                }
            };
            galleryImageContainer.Add(imageIcon);
            
            Label imageTitle = new Label
            {
                text = title,
                style =
                {
                    unityTextAlign = TextAnchor.MiddleCenter,
                    width = imageWidth,
                    height = 30
                }
            };
            galleryImageContainer.Add(imageTitle);
            imageTitle.style.display = showTitle ? DisplayStyle.Flex : DisplayStyle.None;
            
            Image fullscreenIcon = new Image()
            {
                style =
                {
                    position = Position.Absolute,
                    top = 0,
                    right = 0,
                }
            };
            fullscreenIcon.AddToClassList("fullscreen-icon");
            galleryImageContainer.Add(fullscreenIcon);
            
            galleryImageContainer.RegisterCallback<ClickEvent>( evt => 
            {   
                SetFullscreenImage(texture);
            });
            scrollView.Add(galleryImageContainer);
        }
        
        
        private void SetFullscreenImage(Texture2D texture)
        {
            if (fullscreenContainer == null)
            {   
                fullscreenContainer = new VisualElement
                {
                    focusable = true,
                    tabIndex = 0,
                    style =
                    {
                        position = Position.Absolute,
                        top = 0,
                        left = 0,
                        width = Length.Percent(100),
                        height = Length.Percent(100),
                        display = DisplayStyle.Flex 
                    }
                };
                
                Image fullscreenImage = new Image
                {
                    image = texture,
                    scaleMode = ScaleMode.ScaleToFit,
                    name = "fullscreenImage",
                    style =
                    {
                        width = Length.Percent(100),
                        height = Length.Percent(100) 
                    }
                };
                fullscreenContainer.Add(fullscreenImage);

                Button fullscreenCloseButton = new Button()
                {   name = "fullscreenCloseButton",
                    style =
                    {
                        position = Position.Absolute,
                        top = 0,
                        right = 0,
                    }
                };
                fullscreenCloseButton.AddToClassList("fullscreen-close-button");
                fullscreenCloseButton.AddToClassList("button");
                fullscreenContainer.Add(fullscreenCloseButton);
                
                UIDocument uiDocument = UnityEngine.Object.FindFirstObjectByType<UIDocument>();
                if (uiDocument == null)
                {
                    Debug.LogError("ImageGallery: No UIDocument found in scene");
                    return;
                }
                uiDocument.rootVisualElement.Add(fullscreenContainer);
                fullscreenContainer.Focus();
                
                fullscreenCloseButton.RegisterCallback<ClickEvent>(OnFullscreenClose);
                
                fullscreenContainer.RegisterCallback<KeyDownEvent>(OnFullscreenKeyDown);
            }
            else
            {
                Image fullscreenImage = fullscreenContainer.Q<Image>("fullscreenImage");
                fullscreenImage.image = texture;
                fullscreenContainer.style.display = DisplayStyle.Flex;
                fullscreenContainer.Focus();
            }
        }

        
        private void OnFullscreenKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Escape)
            {
                fullscreenContainer.style.display = DisplayStyle.None;
            }
        }

        
        private void OnFullscreenClose(ClickEvent evt)
        {
            fullscreenContainer.style.display = DisplayStyle.None;
        }

        
        private VisualElement GetRoot(VisualElement element)
        {
            while (element.parent != null)
            {
                element = element.parent;
            }
            return element;
        }
        
        
        [UxmlAttribute] 
        public string FolderPath { 
            get => folderPath;
            set
            {
                if (folderPath == value) return;
                
                folderPath = value;
                    
                LoadImagesFromFolder(folderPath);
                AddVisualElements();
            }
        }
        
        
        [UxmlAttribute]
        public int ImageHeight
        {
            get => imageHeight;
            set
            {
                if (imageHeight == value) return;
                
                imageHeight = value;
                AddVisualElements();
            }
        }
        
        
        [UxmlAttribute]
        public int ImageWidth
        {
            get => imageWidth;
            set
            {
                if (imageWidth == value) return;
                
                imageWidth = value;
                AddVisualElements();
            }
        }
        
        
        [UxmlAttribute]
        public int GalleryWidth
        {
            get => galleryWidth;
            set
            {
                if (galleryWidth == value) return;
                
                galleryWidth = value;
                AddVisualElements();
            }
        }

        
        [UxmlAttribute]
        public bool ShowTitle
        {
            get => showTitle;
            set
            {
                if (showTitle == value) return;

                showTitle = value;
                AddVisualElements();
            }
        }
    }
}
