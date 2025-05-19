#if UNITY_EDITOR
using System;
using System.Collections.Generic;

namespace VR_Koni.Tests.WilpertGenerationTests
{
    /// <summary>
    /// Extension Method to provide shuffle funcionality to Lists
    /// </summary>
    public static class ShuffleExtensionMethod
    {

        /// <summary>
        /// Shuffles the Elements in the List randomly
        /// </summary>
        /// <param name="list"></param>
        /// <typeparam name="T"></typeparam>
        public static void Shuffle<T>(this IList<T> list, int seed=-1)
        {
            Random rng = seed != -1 ? new Random(seed) : new Random();
            
            int n = list.Count;  
            while (n > 1) {  
                n--;  
                int k = rng.Next(n + 1);  
                T value = list[k];  
                list[k] = list[n];  
                list[n] = value;  
            }  
        }
    }
}
#endif
