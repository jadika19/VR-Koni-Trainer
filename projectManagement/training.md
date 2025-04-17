# Familiarization 

In order for everyone to launch at full speed, a good and solid induction is necessary. 
According to the 7.5 ECTS and a 42 time hours week you have therefore approx. 10.5 time hours per week available for the project -- for averagely talented students with a solid programming education according to the bachelor degree. 

## 1. Week: 2025-04-09 - 2025-04-15
Create an issue, assign yourself and track time spent and progress.
- Installation, more detailed instructions in the [Wiki](https://gitlab.com/darmstadt-university-of-applied-sciences-trapp/vr-koni-trainer/-/wikis/home/Setup/Toolchain)  (1h, during first meeting)
- [ ] [Rider](https://www.jetbrains.com/rider/) from Jetbrains (students of the hda get a free version)
- [ ] [Unity](https://unity.com/download), **version 6000.0.45f1**, development with C#
- [ ] [Rider - Unity](https://www.jetbrains.com/help/rider/Unity.html) and [tips](https://unity.com/how-to/tips-optimize-jetbrains-rider-cross-platform-c-script-editor-game-developers)
  - [ ] Alternatively [VS Code](https://code.visualstudio.com/download)
    - [Video-Tutorial](https://www.youtube.com/watch?v=ihVAKiJdd40)
- [ ] [Git](https://git-scm.com/), ensure that [Git-LFS](https://git-lfs.com/) is available on the system (check with `git lfs --version`)!  
- C# (approx. 3h)
    - [ ] [C# basics](https://net-framework.h-da.io/net-material/theory/basics/)
- Familiarization with Unity (approx. 3h)
  - [ ] [Unity Essentials](https://learn.unity.com/pathway/unity-essentials), this gets you started with the Unitor Editor
  - [ ] [Creating a Clock](https://catlikecoding.com/unity/tutorials/basics/game-objects-and-scripts/), getting a hang on Game Objects, MonoBehaviour, Transforms, Update etc.
  
- Understand the following concepts (approx. 2h)
  - Shader
  - Texture, Mesh, Vertices, Triangle, Material
  - Prefab
  - [ScriptableObject](https://docs.unity3d.com/6000.0/Documentation/Manual/class-ScriptableObject.html) and [6 ways ScriptableObjects can benefit your team and your code](https://unity.com/blog/engine-platform/6-ways-scriptableobjects-can-benefit-your-team-and-your-code)
  - MonoBehaviour
  - RayCast
  - RigidBody, Trigger, Collider
  - Awake, Update
  - Camera
  - world space, Transform
  - [SerializedField] Transform hoursPivot;
  - event, Action delegate, Invoke, public static event Action<int,String> SurgeryFailed;
  - Lambda
  - ExtensionMethod
  - interface vs. abstract class
  - Gitlab conventions of the project 
  - Coding Conventions of the project 

## 2. Week: 2025-04-16 - 2025-04-23
Create an issue, assign yourself and track time spent and progress.
- VR
    - [ ]  Read and understand the docs of [XR Interaction Toolkit](https://docs.unity3d.com/Packages/com.unity.xr.interaction.toolkit@3.0/manual/index.html)
    - [ ]  Analyze and understand the concepts of the [samples](https://github.com/Unity-Technologies/XR-Interaction-Toolkit-Examples), especially stations 2,3,4,5, 8 -- play with the project and make small adaptations
    - [ ]  Analyze the VR scene of our project
    - [ ]  Understand the issues labeled with VR and the [epcis](epics.md) related to VR

- 2D
  - Get started with Unity UI Toolkit
    - [ ] 📹 [Working with UI Toolkit](https://www.youtube-nocookie.com/embed/6DcwHPxCE54)
    - [ ] 📹 [Playlist Unity UI Toolkit](https://www.youtube.com/playlist?list=PLosiZFS_rnz5pjWsiFKPmf-n_hbCW2m8B)
    - [ ] Understand 
      - [ ] [Layout](https://docs.unity3d.com/6000.0/Documentation/Manual/UIE-LayoutEngine.html)
      - [ ] [Best practices for USS and BEM](https://docs.unity3d.com/2023.2/Documentation/Manual/UIE-USS-WritingStyleSheets.html)
      - [ ] [Custom Controls](https://docs.unity3d.com/6000.0/Documentation/Manual/UIE-create-custom-controls.html)
    - [ ]  Analyze the login and mainmenu scene of our project
    - [ ]  Understand the issues labeled with 2d and the [epcis](epics.md) related to 2d
    - [ ]. Implement one reasonable improvement (small is ok, but get started)

### Further Reading/Links
- [Unity best practices](https://unity.com/how-to)
- VR
  - [Unity Manual](https://docs.unity3d.com/Manual/VROverview.html)
  - Setup VR with OpenXR
      - [VR Setup](https://www.youtube.com/watch?v=F4gDjCLYX88&list=PLwz27aQG0IIK88An7Gd16An9RrdCXKBAB&index=13)
      - [VR Interactables](https://www.youtube.com/watch?v=furfe8E7SOA&list=PLwz27aQG0IIK88An7Gd16An9RrdCXKBAB&index=11)
      - [Playlist VR Basics](https://www.youtube.com/playlist?list=PLX8u1QKl_yPD4IQhcPlkqxMt35X2COvm0)
- 2D: Unity Toolkit 
  - [Welcome to the new UI Toolkit sample project QuizU](https://discussions.unity.com/t/welcome-to-the-new-ui-toolkit-sample-project-quizu/308607)
  - [MVP](https://discussions.unity.com/t/quizu-the-model-view-presenter-pattern/311043) and [Data Binding](https://docs.unity3d.com/2023.2/Documentation/Manual/UIE-data-binding.html) -- unfortunately there is no command binding, i.e. you need to register events
      

