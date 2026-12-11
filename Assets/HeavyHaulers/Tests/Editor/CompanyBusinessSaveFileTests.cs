using System;
using System.IO;
using HeavyHaulers.Vehicle;
using NUnit.Framework;
using UnityEngine;

namespace HeavyHaulers.Tests
{
    public sealed class CompanyBusinessSaveFileTests
    {
        private string temporaryDirectory;
        private string savePath;

        [SetUp]
        public void SetUp()
        {
            temporaryDirectory = Path.Combine(Path.GetTempPath(), "HeavyHaulersBusinessSaveTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temporaryDirectory);
            savePath = Path.Combine(temporaryDirectory, "business.json");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(temporaryDirectory))
                Directory.Delete(temporaryDirectory, true);
        }

        [Test]
        public void ReplacingPrimarySaveKeepsPreviousValidatedSaveAsBackup()
        {
            Assert.That(CompanyBusinessSystem.TrySaveBusinessFile(savePath, CreateData(0), out string firstError),
                Is.True, firstError);
            Assert.That(CompanyBusinessSystem.TrySaveBusinessFile(savePath, CreateData(1), out string secondError),
                Is.True, secondError);

            CompanyBusinessSaveData primary =
                JsonUtility.FromJson<CompanyBusinessSaveData>(File.ReadAllText(savePath));
            CompanyBusinessSaveData backup =
                JsonUtility.FromJson<CompanyBusinessSaveData>(File.ReadAllText(savePath + ".bak"));

            Assert.That(primary.businessDay, Is.EqualTo(1));
            Assert.That(backup.businessDay, Is.EqualTo(0));
            Assert.That(CompanyBusinessSystem.ValidateBusinessData(primary, out _), Is.True);
            Assert.That(CompanyBusinessSystem.ValidateBusinessData(backup, out _), Is.True);
        }

        [Test]
        public void InvalidDataDoesNotReplaceExistingPrimarySave()
        {
            Assert.That(CompanyBusinessSystem.TrySaveBusinessFile(savePath, CreateData(4), out string saveError),
                Is.True, saveError);

            CompanyBusinessSaveData invalid = CreateData(9);
            invalid.schemaVersion = 999;
            Assert.That(CompanyBusinessSystem.TrySaveBusinessFile(savePath, invalid, out string error), Is.False);
            Assert.That(error, Is.Not.Empty);

            CompanyBusinessSaveData primary =
                JsonUtility.FromJson<CompanyBusinessSaveData>(File.ReadAllText(savePath));
            Assert.That(primary.businessDay, Is.EqualTo(4));
        }

        [Test]
        public void CorruptPrimaryIsNotCopiedOverTheLastKnownGoodBackup()
        {
            Assert.That(CompanyBusinessSystem.TrySaveBusinessFile(savePath, CreateData(2), out string firstError),
                Is.True, firstError);
            Assert.That(CompanyBusinessSystem.TrySaveBusinessFile(savePath, CreateData(3), out string secondError),
                Is.True, secondError);

            File.WriteAllText(savePath, "{ invalid json");
            Assert.That(CompanyBusinessSystem.TrySaveBusinessFile(savePath, CreateData(5), out string thirdError),
                Is.True, thirdError);

            CompanyBusinessSaveData backup =
                JsonUtility.FromJson<CompanyBusinessSaveData>(File.ReadAllText(savePath + ".bak"));
            CompanyBusinessSaveData primary =
                JsonUtility.FromJson<CompanyBusinessSaveData>(File.ReadAllText(savePath));

            Assert.That(primary.businessDay, Is.EqualTo(5));
            Assert.That(backup.businessDay, Is.EqualTo(2));
            Assert.That(CompanyBusinessSystem.ValidateBusinessData(backup, out _), Is.True);
        }

        private static CompanyBusinessSaveData CreateData(long businessDay)
        {
            return new CompanyBusinessSaveData
            {
                schemaVersion = 2,
                businessDay = businessDay
            };
        }
    }
}
