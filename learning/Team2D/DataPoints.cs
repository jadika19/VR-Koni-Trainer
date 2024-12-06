using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace VR_Koni.ResultGraph
{
    //public enum GraphDimensions
    //{
    //    X,
    //    Y,
    //    //Z, For now we are sticking to a 2D Graph
    //    Time = X, //Alias for X
    //    Depth = Y // Alias for Y
    //}

    /// <summary>
    /// Generic helper class that represents an organized version of the data points for graph rendering
    /// </summary>
    /// <typeparam name="T">The type of data like Vector2, Vector3, Vector4 or a custom type</typeparam>
    public class DataPoints<T>
    {
        /// <summary>
        /// Container to store the received data.
        /// </summary>
        private readonly ICollection<T> _dataPoints; //example: List<Tuple<float,float>>

        #region Constructors
        /// <summary>
        /// Default constructor initializing an empty collection
        /// </summary>
        public DataPoints()
        {
            _dataPoints = new List<T>();
        }

        /// <summary>
        /// Parameterized constructor for initializing with existing data points
        /// </summary>
        /// <param name="dataPoints">Collection of data points</param>
        /// <exception cref="ArgumentNullException"></exception>
        public DataPoints(ICollection<T> dataPoints) //example: List<Tuple<float,float>>
        {
            _dataPoints = dataPoints
            ?? throw new ArgumentNullException($"{nameof(DataPoints<T>)}: Cannot instantiate {nameof(_dataPoints)} with a null value", nameof(dataPoints));
        }
        #endregion

        /// <summary>
        /// Adds a data point to the collection
        /// </summary>
        /// <param name="point">The point to add</param>
        public void AddDataPoint(T point)
        {
            if (point == null)
            {
                Debug.LogWarning($"{nameof(AddDataPoint)}: Attempted to add null point to {nameof(_dataPoints)}");
                return;
            }

            _dataPoints.Add(point);
        }

        /// <summary>
        /// Gets a copy of <see cref="_dataPoints"/> as a read-only collection
        /// </summary>
        public IReadOnlyCollection<T> GetDataPointsAsReadOnly()
        {
            _ = IsDataValid(hardFail: true);
            return _dataPoints.ToList().AsReadOnly();
        }

        /// <summary>
        /// Gets the minimum and maximum values for the specified dimension using a value selector
        /// </summary>
        /// <param name="valueSelector">Function to select the value for the specified dimension</param>
        public Vector2 GetMinMax(Func<T, float> valueSelector)
        {
            _ = IsDataValid(hardFail: true);
            return new Vector2(_dataPoints.Min(valueSelector), _dataPoints.Max(valueSelector));
        }

        /// <summary>
        /// Make sure <see cref="_dataPoints"/> is not <see langword="null"/> or <see cref="_dataPoints.Count"/> is not <see langword="0"/>.
        /// When <paramref name="hardFail"/> is set to <see langword="true"/>, the program will throw a <see cref="ArgumentNullException"/> if <see cref="_dataPoints"/> is <see langword="null"/>
        /// or <see cref="_dataPoints.Count"/> is <see langword="0"/>.
        /// </summary>
        /// <param name="hardFail"> specifies whether the application should thrown an exception or silently continue.</param>
        /// <exception cref="ArgumentNullException"></exception>
        private bool IsDataValid(bool hardFail = false)
        {
            if (_dataPoints == null || _dataPoints.Count == 0)
            {
                if (!hardFail)
                {
                    Debug.LogWarning($"{nameof(IsDataValid)}: Property {nameof(_dataPoints)} was null/empty when it " +
                                     $"was probably not intended to be. Count: {_dataPoints?.Count}");
                    return false;
                }
                else //throw an exception if the user set the hardFail to be true
                {
                    throw new ArgumentNullException($"{nameof(IsDataValid)}: Property {nameof(_dataPoints)} was null/empty when it " +
                            $"was probably not intended to be. Count: {_dataPoints?.Count}", nameof(_dataPoints));
                }
            }
            return true; //the data was valid, return true to indicate that the data was valid
        }

        #region DEBUG_REGION
        //this region is only for debugging purposes to call ToString() to see the contents of the collection, not related to the core logic

        /// <summary>
        /// Returns a detailed string representation of all data points
        /// </summary>
        /// <returns>A formatted string containing all data points and collection information</returns>
        public override string ToString()
        {
            StringBuilder sb = new();

            _ = sb.AppendLine($"DataPoints<{typeof(T).Name}>");
            _ = sb.AppendLine($"Count: {_dataPoints?.Count ?? 0}");
            _ = sb.AppendLine("----------------------------------------");

            if (_dataPoints == null || _dataPoints.Count == 0)
            {
                _ = sb.AppendLine("Collection was either empty or null");
                return sb.ToString();
            }

            // Add each data point with index
            int index = 0;
            foreach (T point in _dataPoints)
            {
                _ = sb.AppendLine($"{index++} {FormatDataPoint(point)}");
            }

            if (typeof(T) == typeof(Vector2) ||
                typeof(T) == typeof(Vector3) ||
                typeof(T) == typeof(Tuple<float, float>) ||
                typeof(T) == typeof(Tuple<float, float, float>))
            {
                _ = sb.AppendLine("----------------------------------------");
                _ = sb.AppendLine("Info:");
                AppendStatistics(sb);
            }

            return sb.ToString();
        }

        /// <summary>
        /// Formats a single data point based on its type
        /// </summary>
        private string FormatDataPoint(T point)
        {
            if (point == null)
            {
                //return string.Empty;
                return "PARAM_POINT_NULL";
            }

            return point switch
            {
                Vector2 v2 => $"(x: {v2.x:F2}, y: {v2.y:F2})",
                Vector3 v3 => $"(x: {v3.x:F2}, y: {v3.y:F2}, z: {v3.z:F2})",
                Tuple<float, float> tuple => $"(x: {tuple.Item1:F2}, y: {tuple.Item2:F2})",
                Tuple<float, float, float> tuple => $"(x: {tuple.Item1:F2}, y: {tuple.Item2:F2}, z: {tuple.Item3:F2})",
                _ => point.ToString()
            };
        }

        /// <summary>
        /// Appends statistical information for numeric data types
        /// </summary>
        private void AppendStatistics(StringBuilder sb)
        {
            //could probably use some refactoring to remove some of the boilerplate but will probably not be worth it in terms of readability
            Vector2 xDimensionStats;
            Vector2 yDimensionStats;
            Vector2 zDimensionStats;
            try
            {
                if (typeof(T) == typeof(Vector2))
                {
                    xDimensionStats = GetMinMax(p => ((Vector2)(object)p).x);
                    yDimensionStats = GetMinMax(p => ((Vector2)(object)p).y);
                    _ = sb.AppendLine($"X Range: {xDimensionStats.x:F2} to {xDimensionStats.y:F2}");
                    _ = sb.AppendLine($"Y Range: {yDimensionStats.x:F2} to {yDimensionStats.y:F2}");
                }
                else if (typeof(T) == typeof(Vector3))
                {
                    xDimensionStats = GetMinMax(p => ((Vector3)(object)p).x);
                    yDimensionStats = GetMinMax(p => ((Vector3)(object)p).y);
                    zDimensionStats = GetMinMax(p => ((Vector3)(object)p).z);
                    _ = sb.AppendLine($"X Range: {xDimensionStats.x:F2} to {xDimensionStats.y:F2}");
                    _ = sb.AppendLine($"Y Range: {yDimensionStats.x:F2} to {yDimensionStats.y:F2}");
                    _ = sb.AppendLine($"Z Range: {zDimensionStats.x:F2} to {zDimensionStats.y:F2}");
                }
                else if (typeof(T) == typeof(Tuple<float, float>))
                {
                    xDimensionStats = GetMinMax(p => ((Tuple<float, float>)(object)p).Item1);
                    yDimensionStats = GetMinMax(p => ((Tuple<float, float>)(object)p).Item2);
                    _ = sb.AppendLine($"Time Range: {xDimensionStats.x:F2} to {xDimensionStats.y:F2}");
                    _ = sb.AppendLine($"Depth Range: {yDimensionStats.x:F2} to {yDimensionStats.y:F2}");
                }
                else if (typeof(T) == typeof(Tuple<float, float, float>))
                {
                    xDimensionStats = GetMinMax(p => ((Tuple<float, float, float>)(object)p).Item1);
                    yDimensionStats = GetMinMax(p => ((Tuple<float, float, float>)(object)p).Item2);
                    zDimensionStats = GetMinMax(p => ((Tuple<float, float, float>)(object)p).Item3);
                    _ = sb.AppendLine($"Time Range: {xDimensionStats.x:F2} to {xDimensionStats.y:F2}");
                    _ = sb.AppendLine($"Depth Range: {yDimensionStats.x:F2} to {yDimensionStats.y:F2}");
                    _ = sb.AppendLine($"Z Range: {zDimensionStats.x:F2} to {zDimensionStats.y:F2}");
                }
            }
            catch (Exception ex)
            {
                _ = sb.AppendLine($"{nameof(AppendStatistics)}: Error calculating statistics: {ex.Message}");
            }
        }
        #endregion
    }

    #region ExtensionHelperMethodsForDataPoints
    /// <summary>
    /// Helper class for extension methods for <see cref="DataPoints{T}"/>.
    /// A Helper class is needed to extend the functionality of the <see cref="DataPoints{T}"/> class because of the 
    /// nature of the class being type instantiated which cannot hold multiple types at a same time.
    /// </summary>
    public static class DataPointsExtensions
    {
        #region ReturnTime
        //for when Vector2 was used as template type, new DataPoints<Vector2>
        public static Vector2 GetMinMaxTime(this DataPoints<Vector2> instance)
            => instance.GetMinMax(p => p.x);

        //for when Tuple<float, float> was used as template type, new DataPoints<Tuple<float, float>>
        public static Vector2 GetMinMaxTime(this DataPoints<Tuple<float, float>> instance)
            => instance.GetMinMax(p => p.Item1);

        //for when Vector3 was used as template type, new DataPoints<Vector3>
        public static Vector2 GetMinMaxTime(this DataPoints<Vector3> instance)
            => instance.GetMinMax(p => p.x);

        //for when Tuple<float, float, float> was used as template type, new DataPoints<Tuple<float, float, float>>
        public static Vector2 GetMinMaxTime(this DataPoints<Tuple<float, float, float>> instance)
            => instance.GetMinMax(p => p.Item1);
        #endregion

        #region ReturnDepth
        //for when Vector2 was used as template type, new DataPoints<Vector2>
        public static Vector2 GetMinMaxDepth(this DataPoints<Vector2> dataPoints)
            => dataPoints.GetMinMax(p => p.y);
        //for when Tuple<float, float> was used as template type, new DataPoints<Tuple<float, float>>
        public static Vector2 GetMinMaxDepth(this DataPoints<Tuple<float, float>> dataPoints)
           => dataPoints.GetMinMax(p => p.Item2);
        //for when Vector3 was used as template type, new DataPoints<Vector3>
        public static Vector2 GetMinMaxDepth(this DataPoints<Vector3> dataPoints)
            => dataPoints.GetMinMax(p => p.y);

        //for when Tuple<float, float, float> was used as template type, new DataPoints<Tuple<float, float, float>>
        public static Vector2 GetMinMaxDepth(this DataPoints<Tuple<float, float, float>> dataPoints)
           => dataPoints.GetMinMax(p => p.Item2);
        #endregion

    }
    #endregion


    ////demo use case of the class
    //public class Test
    //{
    //    public static void Main()
    //    {
    //        var dummyPoints = new List<Tuple<float, float>>
    //        {
    //            new (0.0f, 1.0f),
    //            new (0.5f, 2.3f),  //0.5 sec, 2.3mm depth
    //            new (1.0f, 2.5f),
    //            new (1.5f, 3.4f),
    //            new (2.0f, 5.4f),
    //            new (2.5f, 2.3f),
    //            new (3.0f, 6.6f),
    //            new (4.0f, 7.6f),
    //            new (4.2f, 7.6f),
    //            new (4.22f, -6.6f),
    //            new (4.5f, -8.6f),
    //            new (4.888f, -9.6f),
    //        };

    //        var dp = new DataPoints<Tuple<float, float>>(dummyPoints);
    //        Console.WriteLine(dp.ToString());

    //        var mt = dp.GetMinMaxTime();
    //        Console.WriteLine($"{mt.x}, {mt.y}");

    //        var md = dp.GetMinMaxDepth();
    //        Console.WriteLine($"{mt.x}, {mt.y}");
    //    }
    //}
}
