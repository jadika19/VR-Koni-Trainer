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
    public class CalculateVelocityForFrameTests
    {
        [Test]
        public void CalculateVelocityForFrame_ReturnsZero_ForSingleFrame()
        {
            // Arrange
            List<SurgeryFrame> frames = new()
            {
                new SurgeryFrame { Position = new Vector3(10, 0, 0) }
            };
            ReflectionHelper<Surgery> reflectionHelper = new(frames, 1.0f, 0.5f, 0.2f, new List<LoseCriteria>(), null, -1);
            MethodInfo method = reflectionHelper.GetMethod("CalculateVelocityForFrame", BindingFlags.Instance | BindingFlags.NonPublic);

            // Act
            object[] parms = { 0, frames };
            float result = (float)method.Invoke(reflectionHelper.Instance, parms);

            // Assert
            Assert.AreEqual(0f, result, 0.01f);
        }
        
        [Test]
        public void CalculateVelocityForFrame_ReturnsZero_WhenFramesAreIdentical()
        {
            // Arrange
            List<SurgeryFrame> frames = new()
            {
                new SurgeryFrame { Position = new Vector3(0, 0, 0), Timestamp = 0f },
                new SurgeryFrame { Position = new Vector3(0, 0, 0), Timestamp = 1f }
            };
            ReflectionHelper<Surgery> reflectionHelper = new(frames, 1.0f, 0.5f, 0.2f, new List<LoseCriteria>(), null, -1);
            MethodInfo method = reflectionHelper.GetMethod("CalculateVelocityForFrame", BindingFlags.Instance | BindingFlags.NonPublic);

            // Act
            object[] parms = { 1, frames };
            float result = (float)method.Invoke(reflectionHelper.Instance, parms);

            // Assert
            // Velocity = 0 / 1 * 1000 = 0
            Assert.AreEqual(0f, result, 0.01f);
        }

        [Test]
        public void CalculateVelocityForFrame_ReturnsCorrectVelocity_ForLinearMovement()
        {
            // Arrange
            List<SurgeryFrame> frames = new()
            {
                new SurgeryFrame { Position = new Vector3(0, 0, 0), Timestamp = 0f },
                new SurgeryFrame { Position = new Vector3(10, 0, 0), Timestamp = 1f }
            };
            ReflectionHelper<Surgery> reflectionHelper = new(frames, 1.0f, 0.5f, 0.2f, new List<LoseCriteria>(), null, -1);
            MethodInfo method = reflectionHelper.GetMethod("CalculateVelocityForFrame", BindingFlags.Instance | BindingFlags.NonPublic);

            // Act
            object[] parms = { 1, frames };
            float result = (float)method.Invoke(reflectionHelper.Instance, parms);

            // Assert
            // Velocity uses sliding window
            Assert.AreEqual(6400f, result, 0.01f);
        }

        [Test]
        public void CalculateVelocityForFrame_ReturnsAverageVelocity_ForMultipleFrames()
        {
            // Arrange
            List<SurgeryFrame> frames = new()
            {
                new SurgeryFrame { Position = new Vector3(0, 0, 0), Timestamp = 0f },
                new SurgeryFrame { Position = new Vector3(5, 0, 0), Timestamp = 0.5f },
                new SurgeryFrame { Position = new Vector3(15, 0, 0), Timestamp = 1.0f }
            };
            ReflectionHelper<Surgery> reflectionHelper = new(frames, 1.0f, 0.5f, 0.2f, new List<LoseCriteria>(), null, -1);
            MethodInfo method = reflectionHelper.GetMethod("CalculateVelocityForFrame", BindingFlags.Instance | BindingFlags.NonPublic);

            // Act
            object[] parms = { 2, frames };
            float result = (float)method.Invoke(reflectionHelper.Instance, parms);

            // Assert
            // Velocity uses sliding window
            Assert.AreEqual(11706.666f, result, 0.01f);
        }
    }
}
