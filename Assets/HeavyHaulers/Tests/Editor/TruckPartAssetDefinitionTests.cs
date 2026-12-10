using NUnit.Framework;
using UnityEngine;

namespace HeavyHaulers.Vehicle.Tests
{
    public sealed class TruckPartAssetDefinitionTests
    {
        [Test]
        public void ProductionPartWithoutVisualPrefabIsRejected()
        {
            TruckPartAssetDefinition definition = ScriptableObject.CreateInstance<TruckPartAssetDefinition>();
            try
            {
                PopulateIdentityAndFitment(definition);
                definition.visualFidelity = TruckPartVisualFidelity.ReferenceBased;
                definition.sourceReference = "service-manual-page-12";
                definition.measuredEnvelopeMetres = new Vector3(0.2f, 0.2f, 0.2f);

                Assert.That(definition.ValidateForProduction(out string error), Is.False);
                StringAssert.Contains("visual prefab", error);
            }
            finally
            {
                Object.DestroyImmediate(definition);
            }
        }

        [Test]
        public void ReferencePartWithoutTraceableSourceIsRejected()
        {
            TruckPartAssetDefinition definition = ScriptableObject.CreateInstance<TruckPartAssetDefinition>();
            GameObject prefab = new GameObject("TestPartPrefab");
            try
            {
                PopulateIdentityAndFitment(definition);
                definition.visualPrefab = prefab;
                definition.visualFidelity = TruckPartVisualFidelity.ReferenceBased;
                definition.measuredEnvelopeMetres = new Vector3(0.2f, 0.2f, 0.2f);

                Assert.That(definition.ValidateForProduction(out string error), Is.False);
                StringAssert.Contains("source reference", error);
            }
            finally
            {
                Object.DestroyImmediate(prefab);
                Object.DestroyImmediate(definition);
            }
        }

        [Test]
        public void PrototypeCanRemainUnverifiedButCannotPassProductionValidation()
        {
            TruckPartAssetDefinition definition = ScriptableObject.CreateInstance<TruckPartAssetDefinition>();
            try
            {
                PopulateIdentityAndFitment(definition);
                definition.visualFidelity = TruckPartVisualFidelity.GameplayPrototype;
                definition.fitmentRecords[0].fitmentType = TruckPartFitmentType.Unverified;

                Assert.That(definition.ValidateForProduction(out string error), Is.False);
                StringAssert.Contains("unverified", error);
            }
            finally
            {
                Object.DestroyImmediate(definition);
            }
        }

        private static void PopulateIdentityAndFitment(TruckPartAssetDefinition definition)
        {
            definition.partId = "test-daf-air-filter";
            definition.displayName = "Test DAF Air Filter";
            definition.truckId = "daf-1600-f218";
            definition.slotId = "air-intake";
            definition.fitmentRecords = new[]
            {
                new TruckPartFitmentRecord
                {
                    truckId = "daf-1600-f218",
                    fitmentType = TruckPartFitmentType.DirectBoltOn,
                    partMountingInterfaceId = "daf-airbox-interface-a",
                    truckMountingInterfaceId = "daf-airbox-interface-a",
                    partEnvelopeMetres = new Vector3(0.2f, 0.2f, 0.2f),
                    availableEnvelopeMetres = new Vector3(0.3f, 0.3f, 0.3f)
                }
            };
        }
    }
}
