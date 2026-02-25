using System.ComponentModel;

namespace System.Runtime.CompilerServices
{
    /// <summary>
    /// Ermöglicht die Nutzung von C# 'init' und 'records' in Unity-Versionen, 
    /// die .NET Standard 2.1 nutzen, aber die Klasse noch nicht im System haben.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    internal static class IsExternalInit { }
}
