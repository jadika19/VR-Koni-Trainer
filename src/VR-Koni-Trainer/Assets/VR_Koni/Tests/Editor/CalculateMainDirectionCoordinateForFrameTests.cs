using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VR_Koni.OperationRoom;
using VR_Koni.SDF.Raymarching.Scripts;
using VR_Koni.Tests.Editor.Helper;
using VR_Koni.Domain;

namespace VR_Koni.Tests.Editor
{
    [Ignore("Not working till after the implementation of the assembly files")]
    public class CalculateMainDirectionCoordinateForFrameTests
    {
        [Test]
        public void CalculateMainDirectionCoordinateForFrame_ReturnsCorrectValue_ForSingleFrame()
        {
            // Arrange
            List<SurgeryFrame> frames = new()
            {
                new SurgeryFrame { Position = new Vector3(10, 0, 0) }
            };
            ReflectionHelper<Surgery> reflectionHelper =
                new(frames, 1.0f, 0.5f, 0.2f, new List<LoseCriteria>(),null, -1);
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
            List<SurgeryFrame> frames = new()
            {
                new SurgeryFrame { Position = new Vector3(5, 5, 5) },
                new SurgeryFrame { Position = new Vector3(5, 5, 5) }
            };
            ReflectionHelper<Surgery> reflectionHelper = new(frames, 1.0f, 0.5f, 0.2f, new List<LoseCriteria>(), null, -1);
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
            List<SurgeryFrame> frames = new()
            {
                new SurgeryFrame { Position = new Vector3(1, 2, 3) },
                new SurgeryFrame { Position = new Vector3(4, 6, 3) }
            };
            ReflectionHelper<Surgery> reflectionHelper = new(frames, 1.0f, 0.5f, 0.2f, new List<LoseCriteria>(), null, -1);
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
            List<SurgeryFrame> frames = new()
            {
                new SurgeryFrame { Position = new Vector3(1, 2, 3) }
            };
            ReflectionHelper<Surgery> reflectionHelper = new(frames, 1.0f, 0.5f, 0.2f, new List<LoseCriteria>(), null, -1);
            MethodInfo method = reflectionHelper.GetMethod("CalculateMainDirectionCoordinateForFrame", BindingFlags.Instance | BindingFlags.NonPublic);

            // Act
            float result = (float)method.Invoke(reflectionHelper.Instance, new object[] { 0, frames });

            // Assert
            Assert.AreEqual(0f, result, 0.01f);
        }
    }
}
