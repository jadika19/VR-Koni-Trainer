using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VR_Koni.Domain;

namespace VR_Koni.Tests.Editor
{
    //ToDo
    // public class SurgeryTests
    // {
    //     private const float TEST_VOLUME = 1f;
    //     private const float TEST_SLING_TIME_MS = 1000f;
    //     private const float TEST_CONTACT_TIME_MS = 1000f;
    //     private const float TEST_DELTA = 1e-4f;
    //     // Dummy-Frames for Testdata
    //     private List<SurgeryFrame> GetDummyFrames()
    //     {
    //         return new List<SurgeryFrame>
    //         {
    //             new SurgeryFrame { Timestamp = 0f, Position = Vector3.zero },
    //             new SurgeryFrame { Timestamp = 1f, Position = new Vector3(0, 0, 0.001f) },
    //             new SurgeryFrame { Timestamp = 2f, Position = new Vector3(0, 0, 0.002f) }
    //         };
    //     }
    //     
    //     /// <summary>
    //     /// Checks that the Surgery constructor correctly computes Depth and time-related values.
    //     /// Validates VolumeInMm, SlingOnTimeInSeconds, ContactTimeInSeconds, and MaxDepthInMm.
    //     /// </summary>
    //     [Test]
    //     public void Constructor_ComputesDepthAndTimesCorrectly()
    //     {
    //         // ARRANGE – Testdaten vorbereiten
    //         var frames = GetDummyFrames();
    //     
    //         // ACT – Surgery-Objekt erstellen (führt interne Berechnungen aus)
    //         //ToDo
    //         // var surgery = new Surgery(frames, 2f, 5000f, 3000f, new List<LoseCriteria>());
    //         //
    //         // // ASSERT – Ergebnisse prüfen
    //         // Assert.AreEqual(2000f, surgery.VolumeInMm, TEST_DELTA, "Volume should be correctly scaled in mm³");
    //         // Assert.AreEqual(5f, surgery.SlingOnTimeInSeconds, TEST_DELTA, "SlingOnTime should be correctly converted to seconds");
    //         // Assert.AreEqual(3f, surgery.ContactTimeInSeconds, TEST_DELTA, "ContactTime should be correctly converted to seconds");
    //         // Assert.GreaterOrEqual(surgery.MaxDepthInMm, 0f, "MaxDepth should not be negative");
    //     }
    //     
    //     /// <summary>
    //     /// Tests that the LEETZ Score calculation in the constructor works correctly.
    //     /// Ensures that LEETZ Score is 0 when MaxDepthInMm is between 8 and 10 (after internal multiplication in constructor).
    //     /// </summary>
    //     [Test]
    //     public void Constructor_ComputesLLETZ_Correctly()
    //     {
    //         // ARRANGE
    //         var frames = new List<SurgeryFrame>
    //         {
    //             new SurgeryFrame { Timestamp = 0, Position = Vector3.zero, Depth = -0.009f }
    //         };
    //
    //         // ACT
    //         var surgery = new Surgery(frames, 1f, TEST_SLING_TIME_MS, TEST_CONTACT_TIME_MS, new List<LoseCriteria>());
    //
    //         // ASSERT
    //         Assert.AreEqual(0, surgery.LLETZ, "LEETZ Score should be 0 if Depth is between 8 and 10 after multiplication");
    //     }
    //     
    //     /// <summary>
    //     /// Tests that LEETZ Score calculation handles MaxDepth < 8 correctly.
    //     /// </summary>
    //     [Test]
    //     public void Constructor_LLETZ_Below8()
    //     {
    //         // ARRANGE
    //         var frames = new List<SurgeryFrame>
    //         {
    //             new SurgeryFrame { Timestamp = 0f, Position = Vector3.zero, Depth = -0.007f }
    //         };
    //
    //         // ACT
    //         var surgery = new Surgery(frames, 1f, TEST_SLING_TIME_MS, TEST_CONTACT_TIME_MS, new List<LoseCriteria>());
    //
    //         // ASSERT: LEETZ Score should be > 0 when MaxDepth < 8
    //         Assert.AreEqual(1, surgery.LLETZ, "LEETZ Score should be the difference from 8 when MaxDepth < 8");
    //     }
    //
    //     /// <summary>
    //     /// Tests that LEETZ Score calculation handles MaxDepth > 10 correctly.
    //     /// </summary>
    //     [Test]
    //     public void Constructor_LLETZ_Above10()
    //     {
    //         // ARRANGE
    //         var frames = new List<SurgeryFrame>
    //         {
    //             new SurgeryFrame { Timestamp = 0f, Position = Vector3.zero, Depth = -0.011f }
    //         };
    //
    //         // ACT
    //         var surgery = new Surgery(frames, 1f, TEST_SLING_TIME_MS, TEST_CONTACT_TIME_MS, new List<LoseCriteria>());
    //
    //         // ASSERT: LEETZ Score should be difference from 10+1 when MaxDepth > 10
    //         Assert.AreEqual(2, surgery.LLETZ, "LEETZ Score should handle Depth > 10 correctly according to constructor logic");
    //     }
    //
    //     /// <summary>
    //     /// Verifies that GetSqlParameters returns a dictionary containing all expected keys 
    //     /// and that Timestamp formatting is correct.
    //     /// </summary>
    //     [Test]
    //     public void GetSqlParameters_ContainsExpectedKeysAndFormats()
    //     {
    //         // ARRANGE
    //         var surgery = new Surgery(GetDummyFrames(), 1f, TEST_SLING_TIME_MS, TEST_CONTACT_TIME_MS, new List<LoseCriteria>());
    //
    //         // ACT
    //         var dict = surgery.GetSqlParameters();
    //
    //         // ASSERT
    //         string[] expectedKeys =
    //         {
    //             "@username","@Timestamp","@max_depth","@lletz",
    //             "@contact_time","@sling_on_time","@volume",
    //             "@data","@failure_reason"
    //         };
    //
    //         foreach (var key in expectedKeys)
    //             Assert.IsTrue(dict.ContainsKey(key), $"Missing SQL parameter: {key}");
    //
    //         Assert.IsInstanceOf<string>(dict["@Timestamp"]);
    //         Assert.IsTrue(((string)dict["@Timestamp"]).Contains("."), "Timestamp should be correctly formatted");
    //     }
    //     
    //     /// <summary>
    //     /// Checks that FailureReasons are stored as a List (implicitly testing GetFailureReasons()
    //     /// </summary>
    //     [Test]
    //     public void GetSqlParameters_FailureReasonsAreStoredAsNumbers()
    //     {
    //         var frames = GetDummyFrames();
    //         var criteria = new List<LoseCriteria>
    //         {
    //             LoseCriteria.SURGERY_TOOK_TOO_LONG,
    //             LoseCriteria.TOOL_TOO_DEEP
    //         };
    //         var surgery = new Surgery(frames, 1f, TEST_SLING_TIME_MS, TEST_CONTACT_TIME_MS, criteria);
    //
    //         var parameters = surgery.GetSqlParameters();
    //
    //         Assert.AreEqual("-1,-2", parameters["@failure_reason"]);
    //     }
    //
    //     /// <summary>
    //     /// Checks that GetDepthData returns timestamps relative to the first frame.
    //     /// </summary>
    //     [Test]
    //     public void GetDepthData_ReturnsRelativeTimestamps()
    //     {
    //         // ARRANGE
    //         var surgery = new Surgery(GetDummyFrames(), 1f, TEST_SLING_TIME_MS, TEST_CONTACT_TIME_MS, new List<LoseCriteria>());
    //
    //         // ACT
    //         var depthData = surgery.GetDepthData();
    //
    //         // ASSERT
    //         Assert.AreEqual(0f, depthData[0].Item1, 1e-6, "First Timestamp should be 0 (relative)");
    //         Assert.AreEqual(3, depthData.Count, "There should be 3 data points");
    //     }
    //
    //     /// <summary>
    //     /// Checks that GetVelocityData returns the same number of entries as frames.
    //     /// </summary>
    //     [Test]
    //     public void GetVelocityData_ReturnsExpectedNumberOfEntries()
    //     {
    //         // ARRANGE
    //         var surgery = new Surgery(GetDummyFrames(), 1f, TEST_SLING_TIME_MS, TEST_CONTACT_TIME_MS, new List<LoseCriteria>());
    //
    //         // ACT
    //         var velData = surgery.GetVelocityData();
    //
    //         // ASSERT
    //         Assert.AreEqual(3, velData.Count, "Velocity data should have the same number of entries as frames");
    //         Assert.AreEqual(0f, velData[0].Item1, "First Timestamp should be 0");
    //     }
    //     
    //     /// <summary>
    //     /// Checks that GetMainDirectionData returns tuples pairing main direction coordinates with Depth.
    //     /// </summary>
    //     [Test]
    //     public void GetMainDirectionData_PairsCoordinateAndDepth()
    //     {
    //         // ARRANGE
    //         var surgery = new Surgery(GetDummyFrames(), 1f, TEST_SLING_TIME_MS, TEST_CONTACT_TIME_MS, new List<LoseCriteria>());
    //
    //         // ACT
    //         var dirData = surgery.GetMainDirectionData();
    //
    //         // ASSERT
    //         Assert.AreEqual(3, dirData.Count, "There should be 3 data points returned");
    //         Assert.IsTrue(dirData.TrueForAll(t => t.Item2 >= 0f), "Depth values should not be negative");
    //     }
    //
    //     /// <summary>
    //     /// Checks that GetImagePath returns a valid path within the application persistent data directory
    //     /// and includes the Surgery ID.
    //     /// </summary>
    //     [Test]
    //     public void GetImagePath_ReturnsValidApplicationPath()
    //     {
    //         // ARRANGE
    //         var surgery = new Surgery(GetDummyFrames(), 1f, TEST_SLING_TIME_MS, TEST_CONTACT_TIME_MS, new List<LoseCriteria>())
    //         {
    //             Id = 42
    //         };
    //     
    //         // ACT
    //         string path = surgery.GetImagePath();
    //     
    //         // ASSERT
    //         Assert.IsTrue(path.Contains("surgeries"), "Path should be inside the 'surgeries' folder");
    //         Assert.IsTrue(path.EndsWith("42"), "Path should include the Surgery ID");
    //     }
    //     
    //     /// <summary>
    //     /// Tests that Surgery handles multiple frames with identical positions correctly.
    //     /// Depth should be calculated, Velocity should be zero for identical frames.
    //     /// </summary>
    //     [Test]
    //     public void Constructor_WithIdenticalFrames_CalculatesDepthAndVelocity()
    //     {
    //         // ARRANGE
    //         var frames = new List<SurgeryFrame>
    //         {
    //             new SurgeryFrame { Timestamp = 0f, Position = Vector3.zero },
    //             new SurgeryFrame { Timestamp = 1f, Position = Vector3.zero },
    //             new SurgeryFrame { Timestamp = 2f, Position = Vector3.zero }
    //         };
    //     
    //         // ACT
    //         var surgery = new Surgery(frames, 1f, TEST_SLING_TIME_MS, TEST_CONTACT_TIME_MS, new List<LoseCriteria>());
    //     
    //         // ASSERT
    //         Assert.AreEqual(0f, surgery.MaxDepthInMm, "MaxDepth should be 0 when all frames have same Depth");
    //         var velocityData = surgery.GetVelocityData();
    //         Assert.AreEqual(frames.Count, velocityData.Count, "Velocity data should have the same number of entries as frames");
    //         for (int i = 0; i < velocityData.Count; i++)
    //         {
    //             Assert.AreEqual(0f, velocityData[i].Item2, 0.01f, $"Velocity at index {i} should be 0 for identical frames");
    //         }
    //     }
    //
    //     /// <summary>
    //     /// Tests that Surgery handles an empty frame list without throwing exceptions.
    //     /// Depth and Velocity data should return empty lists, default values are used.
    //     /// </summary>
    //     [Test]
    //     public void Constructor_WithEmptyFramesList_HandlesGracefully()
    //     {
    //         // ARRANGE
    //         var frames = new List<SurgeryFrame>();
    //     
    //         // ACT
    //         var surgery = new Surgery(frames, 1f, 0f, 0f, new List<LoseCriteria>());
    //         
    //         // ASSERT
    //         Assert.AreEqual(0f, surgery.MaxDepthInMm, "MaxDepth should be 0 for empty frame list");
    //         Assert.AreEqual(0f, surgery.SlingOnTimeInSeconds, "SlingOnTime should still be set from constructor argument");
    //         Assert.AreEqual(0f, surgery.ContactTimeInSeconds, "ContactTime should still be set from constructor argument");
    //         Assert.IsEmpty(surgery.GetDepthData(), "Depth data should be empty for empty frame list");
    //         Assert.IsEmpty(surgery.GetVelocityData(), "Velocity data should be empty for empty frame list");
    //     }
    // }
}

