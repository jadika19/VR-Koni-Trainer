using System;
using System.Reflection;

namespace VR_Koni.Tests.Editor.Helper
{
    public class ReflectionHelper<T>
    {
        public T Instance { get; }

        public ReflectionHelper(params object[] constructorArgs)
        {
            Instance = (T)Activator.CreateInstance(typeof(T), constructorArgs);
        }

        public MethodInfo GetMethod(string methodName, BindingFlags bindingFlags)
        {
            return typeof(T).GetMethod(methodName, bindingFlags);
        }
    }
}
