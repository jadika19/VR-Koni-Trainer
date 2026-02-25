using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VR_Koni.OperationRoom;
using VR_Koni.SDF.Raymarching.Scripts;
using VR_Koni.Tests.Editor.Helper;
using VR_Koni.UserData;

namespace VR_Koni.Tests.Editor
{
    public class CalculateMainDirectionCoordinateForFrameTests
    {
        [Test]
        public void CalculateMainDirectionCoordinateForFrame_ReturnsCorrectValue_ForSingleFrame()
        {
            // Arrange
            List<SDFShapes.TransformData> frames = new()
            {
                new SDFShapes.TransformData { position = new Vector3(10, 0, 0) }
            };
            ReflectionHelper<Surgery> reflectionHelper =
                new(frames, 1.0f, 0.5f, 0.2f, new List<FailureChecker.LoseCriteria>(),null, -1);
            MethodInfo method = reflectionHelper.GetMethod("CalculateMainDirectionCoordinateForFrame", BindingFlags.Instance | BindingFlags.NonPublic);

            // Act
            object[] parms = { 0, frames };
            float result = (float)method.Invoke(reflectionHelper.Instance, parms);

            // Assert
            Assert.AreEqual(0f, result, 0.01f);
        }

        [Test]
        public void CalculateMainDirectionCoordinateForFrame_ReturnsZero_ForIdenticalPositions()
        {
            // Arrange
            List<SDFShapes.TransformData> frames = new()
            {
                new SDFShapes.TransformData { position = new Vector3(5, 5, 5) },
                new SDFShapes.TransformData { position = new Vector3(5, 5, 5) }
            };
            ReflectionHelper<Surgery> reflectionHelper = new(frames, 1.0f, 0.5f, 0.2f, new List<FailureChecker.LoseCriteria>(), null, -1);
            MethodInfo method = reflectionHelper.GetMethod("CalculateMainDirectionCoordinateForFrame", BindingFlags.Instance | BindingFlags.NonPublic);

            // Act
            object[] parms = { 1, frames };
            float result = (float)method.Invoke(reflectionHelper.Instance, parms);

            // Assert
            Assert.AreEqual(0f, result, 0.01f);
        }

        [Test]
        public void CalculateMainDirectionCoordinateForFrame_ReturnsDistanceBetweenFrames()
        {
            // Arrange
            List<SDFShapes.TransformData> frames = new()
            {
                new SDFShapes.TransformData { position = new Vector3(1, 2, 3) },
                new SDFShapes.TransformData { position = new Vector3(4, 6, 3) }
            };
            ReflectionHelper<Surgery> reflectionHelper = new(frames, 1.0f, 0.5f, 0.2f, new List<FailureChecker.LoseCriteria>(), null, -1);
            MethodInfo method = reflectionHelper.GetMethod("CalculateMainDirectionCoordinateForFrame", BindingFlags.Instance | BindingFlags.NonPublic);

            // Act
            object[] parms = { 1, frames };
            float result = (float)method.Invoke(reflectionHelper.Instance, parms);

            // Assert
            // Distance between (1,2,3) and (4,6,3) is 5
            Assert.AreEqual(5000f, result, 0.01f);
        }
        
        [Test]
        public void CalculateMainDirectionCoordinateForFrame_ReturnsZero_WhenOneFrame()
        {
            // Arrange
            List<SDFShapes.TransformData> frames = new()
            {
                new SDFShapes.TransformData { position = new Vector3(1, 2, 3) }
            };
            ReflectionHelper<Surgery> reflectionHelper = new(frames, 1.0f, 0.5f, 0.2f, new List<FailureChecker.LoseCriteria>(), null, -1);
            MethodInfo method = reflectionHelper.GetMethod("CalculateMainDirectionCoordinateForFrame", BindingFlags.Instance | BindingFlags.NonPublic);

            // Act
            float result = (float)method.Invoke(reflectionHelper.Instance, new object[] { 0, frames });

            // Assert
            Assert.AreEqual(0f, result, 0.01f);
        }
    }
}
