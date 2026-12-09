using System.Reflection;
using HeavyHaulers.Vehicle;
using NUnit.Framework;
using UnityEngine;

namespace HeavyHaulers.Tests
{
    public sealed class TruckDumpBodyDischargeTests
    {
        private GameObject truckObject;
        private TruckDumpBodyController dumpBody;

        [SetUp]
        public void SetUp()
        {
            truckObject = new GameObject("DumpDischargeTestTruck");
            truckObject.SetActive(false);
            truckObject.AddComponent<Rigidbody>();
            truckObject.AddComponent<TruckVehicleController>();
            dumpBody = truckObject.AddComponent<TruckDumpBodyController>();
            truckObject.SetActive(true);

            SetPrivateField(dumpBody, "currentAngleDegrees", 48f);
            SetPrivateField(dumpBody, "maximumDumpAngleDegrees", 48f);
            SetPrivateField(dumpBody, "dischargeStartAngleDegrees", 22f);
            SetPrivateField(dumpBody, "dischargeRateCubicMetresPerSecond", 0.5f);
        }

        [TearDown]
        public void TearDown()
        {
            if (truckObject != null)
                Object.DestroyImmediate(truckObject);
        }

        [Test]
        public void DumpBodyRaiseRequiresConfiguredPivotAndNeutralGear()
        {
            Transform pivot = new GameObject("DumpPivot").transform;
            pivot.SetParent(truckObject.transform, false);
            SetPrivateField(dumpBody, "dumpBodyPivot", pivot);

            Assert.IsFalse(dumpBody.CanBeginRaise(out string missingNeutralReason));
            Assert.That(missingNeutralReason, Does.Contain("neutral"));

            TruckVehicleController truck = truckObject.GetComponent<TruckVehicleController>();
            Assert.IsTrue(truck.TrySetGear(0));
            Assert.IsTrue(dumpBody.CanBeginRaise(out string readyReason), readyReason);
        }

        [Test]
        public void DumpBodyCannotBeLoweredAboveConfiguredOperatingSpeed()
        {
            Rigidbody body = truckObject.GetComponent<Rigidbody>();
            body.linearVelocity = Vector3.forward * 2f;

            Assert.IsFalse(dumpBody.CanBeginLower(out string movingReason));
            Assert.That(movingReason, Does.Contain("Stop the truck"));

            body.linearVelocity = Vector3.zero;
            Assert.IsTrue(dumpBody.CanBeginLower(out string stoppedReason), stoppedReason);
        }

        [Test]
        public void PhysicalDischargeEmitsActualMaterialAndVolume()
        {
            Assert.IsTrue(dumpBody.SetLoad(new PayloadMassModel
            {
                volumeCubicMetres = 1f,
                densityKgPerCubicMetre = 1600f,
                materialType = PayloadMaterialType.Sand,
                hasMaterialType = true
            }));

            float dischargedVolume = 0f;
            PayloadMaterialType dischargedMaterial = PayloadMaterialType.Concrete;
            int eventCount = 0;
            dumpBody.MaterialDischarged += (material, volume) =>
            {
                dischargedMaterial = material;
                dischargedVolume += volume;
                eventCount++;
            };

            InvokeDischarge(1f);
            Assert.AreEqual(0.5f, dischargedVolume, 0.0001f);
            Assert.AreEqual(PayloadMaterialType.Sand, dischargedMaterial);
            Assert.AreEqual(1, eventCount);
            Assert.AreEqual(0.5f, dumpBody.RemainingPayloadVolumeCubicMetres, 0.0001f);

            InvokeDischarge(1f);
            Assert.AreEqual(1f, dischargedVolume, 0.0001f);
            Assert.AreEqual(2, eventCount);
            Assert.AreEqual(0f, dumpBody.RemainingPayloadVolumeCubicMetres, 0.0001f);
        }

        [Test]
        public void LegacyPayloadWithoutMaterialIdentityDoesNotEmitContractDelivery()
        {
            Assert.IsTrue(dumpBody.SetLoad(new PayloadMassModel
            {
                volumeCubicMetres = 1f,
                densityKgPerCubicMetre = 1600f,
                hasMaterialType = false
            }));

            int eventCount = 0;
            dumpBody.MaterialDischarged += (_, __) => eventCount++;
            InvokeDischarge(1f);
            Assert.AreEqual(0, eventCount);
        }

        private void InvokeDischarge(float deltaTime)
        {
            MethodInfo method = typeof(TruckDumpBodyController).GetMethod(
                "DischargeMaterial", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method);
            method.Invoke(dumpBody, new object[] { deltaTime });
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(
                fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Missing field: " + fieldName);
            field.SetValue(target, value);
        }
    }
}