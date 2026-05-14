#if UNITY_EDITOR
using System;
using NUnit.Framework;
using UnityEngine;
using VR_Koni.Core;
using VR_Koni.Domain;
using VR_Koni.Infrastructure.Services;

namespace VR_Koni.Tests.PatientSelection
{
    /// <summary>Minimal IPatientData stub for unit tests.</summary>
    internal class StubPatient : IPatientData
    {
        public int               ID                { get; set; }
        public string            Name              { get; set; } = "";
        public int               Age               { get; set; }
        public bool              ChildWish         { get; set; }
        public int               CancerDiagnosis   { get; set; }
        public string            Anamnese          { get; set; } = "";
        public string            Findings          { get; set; } = "";
        public Texture2D         CervixUIScreenshot { get; set; }
        public Texture2D         CervixCancerTexture { get; set; }
        public PatientDifficulty Difficulty        { get; set; }
        public Vector2Int        IdealCuttingDepth { get; set; }
        public float             MaxDepthMm        { get; set; }
        public DateTime          GetBirthDate()    => DateTime.MinValue;
    }

    [TestFixture]
    public class PatientSelectionServiceTests
    {
        private MockPatientRepository      patientRepo;
        private MockAdminSettingsRepository adminRepo;
        private PatientSelectionService    service;

        private StubPatient patient1;
        private StubPatient patient2;

        [SetUp]
        public void SetUp()
        {
            patientRepo = new MockPatientRepository();
            adminRepo   = new MockAdminSettingsRepository();

            patient1 = new StubPatient { ID = 1, Name = "Alice" };
            patient2 = new StubPatient { ID = 2, Name = "Bob" };

            patientRepo.Seed(patient1);
            patientRepo.Seed(patient2);

            // IPatientSettingsRepository is not used by PatientSelectionService — pass null
            service = new PatientSelectionService(patientRepo, null, adminRepo);
        }

        // ─── Initialize ──────────────────────────────────────────────────────────

        [Test]
        public void Initialize_RestoredPersistedPatient()
        {
            AdminOperationSettings settings = adminRepo.GetForUser(null);
            settings.SelectedPatientId = 2;
            adminRepo.Save(null, settings);

            service.Initialize("");

            Assert.AreEqual(2, service.SelectedPatient.ID);
        }

        [Test]
        public void Initialize_FallsBackToFirstPatient_WhenIdUnknown()
        {
            // SelectedPatientId defaults to 0, which is not a valid patient ID
            service.Initialize("");

            Assert.AreEqual(1, service.SelectedPatient.ID);
        }

        // ─── SelectPatient ───────────────────────────────────────────────────────

        [Test]
        public void SelectPatient_UpdatesSelectedPatient()
        {
            service.Initialize("");

            service.SelectPatient(2);

            Assert.AreEqual(2, service.SelectedPatient.ID);
        }

        [Test]
        public void SelectPatient_PersistsToAdminSettings()
        {
            service.Initialize("");

            service.SelectPatient(2);

            Assert.AreEqual(2, adminRepo.GetForUser("").SelectedPatientId);
        }

        [Test]
        public void SelectPatient_FiresOnPatientSelected()
        {
            service.Initialize("");
            IPatientData fired = null;
            service.OnPatientSelected += p => fired = p;

            service.SelectPatient(2);

            Assert.IsNotNull(fired);
            Assert.AreEqual(2, fired.ID);
        }

        [Test]
        public void SelectPatient_NoOpForSamePatient()
        {
            service.Initialize("");
            service.SelectPatient(1); // select patient1 explicitly (already selected after init)

            // Now seed event listener and select same patient again
            int callCount = 0;
            service.OnPatientSelected += _ => callCount++;

            service.SelectPatient(1);

            Assert.AreEqual(0, callCount);
        }

        [Test]
        public void SelectPatient_NoOpForUnknownId()
        {
            service.Initialize("");
            IPatientData before = service.SelectedPatient;

            Assert.DoesNotThrow(() => service.SelectPatient(999));
            Assert.AreEqual(before, service.SelectedPatient);
        }
    }
}
#endif
