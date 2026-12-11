using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using System.Text.RegularExpressions;
using UnityEngine.TestTools;

namespace HeavyHaulers.Vehicle.Tests
{
    public sealed class TruckWorkshopTests
    {
        [Test]
        public void WorkshopModifiersCombineMultipliersAndAdditiveMass()
        {
            TruckWorkshopModifiers modifiers = TruckWorkshopModifiers.Identity;
            modifiers.Add(new TruckWorkshopPart
            {
                enginePowerMultiplier = 1.1f,
                engineTorqueMultiplier = 1.2f,
                kerbMassDeltaKg = 50f,
                tyreGripMultiplier = 1.15f,
                differentialBiasStrength = 0.4f,
                antiRollBarStiffnessNPerMetre = 12000f
            });
            modifiers.Add(new TruckWorkshopPart
            {
                enginePowerMultiplier = 1.05f,
                engineTorqueMultiplier = 1f,
                kerbMassDeltaKg = -20f,
                tyreGripMultiplier = 0.95f,
                differentialBiasStrength = 0.2f,
                antiRollBarStiffnessNPerMetre = 6000f
            });

            Assert.That(modifiers.enginePowerMultiplier, Is.EqualTo(1.155f).Within(0.0001f));
            Assert.That(modifiers.engineTorqueMultiplier, Is.EqualTo(1.2f).Within(0.0001f));
            Assert.That(modifiers.kerbMassDeltaKg, Is.EqualTo(30f).Within(0.001f));
            Assert.That(modifiers.tyreGripMultiplier, Is.EqualTo(1.0925f).Within(0.0001f));
            Assert.That(modifiers.differentialBiasStrength, Is.EqualTo(0.4f).Within(0.0001f));
            Assert.That(modifiers.antiRollBarStiffnessNPerMetre, Is.EqualTo(18000f).Within(0.001f));
        }

        [Test]
        public void WorkshopCatalogueUsesUniquePartIdsAndValidSlots()
        {
            TruckWorkshopPart[] parts = TruckWorkshopSystem.CreateStarterPrototypeCatalogue();
            TruckWorkshopPart[] dafFactoryParts = TruckWorkshopSystem.CreateDafFactoryConfigurationCatalogue();
            Assert.That(dafFactoryParts.Length, Is.EqualTo(9));
            foreach (TruckWorkshopPart dafPart in dafFactoryParts)
                Assert.That(dafPart.partId.StartsWith("daf-"), Is.True);
            var ids = new HashSet<string>();
            Assert.That(parts.Length, Is.GreaterThanOrEqualTo(15));

            foreach (TruckWorkshopPart part in parts)
            {
                Assert.That(part, Is.Not.Null);
                Assert.That(string.IsNullOrWhiteSpace(part.partId), Is.False);
                Assert.That(string.IsNullOrWhiteSpace(part.slotId), Is.False);
                Assert.That(ids.Add(part.partId), Is.True, "Duplicate workshop part ID: " + part.partId);
            }
        }

        [Test]
        public void WorkshopSaveMethodExposesPersistenceFailureToTransactions()
        {
            MethodInfo saveMethod = typeof(TruckWorkshopSystem).GetMethod(
                "SaveInstalledPartIds", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(saveMethod, Is.Not.Null);
            Assert.That(saveMethod.ReturnType, Is.EqualTo(typeof(bool)));

            var gameObject = new UnityEngine.GameObject("WorkshopSaveFailureContractTest");
            try
            {
                TruckWorkshopSystem workshop = gameObject.AddComponent<TruckWorkshopSystem>();
                LogAssert.Expect(UnityEngine.LogType.Error, new Regex("vehicle state save failed"));
                Assert.That(saveMethod.Invoke(workshop, null), Is.EqualTo(false));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void UralFactoryGearboxesAreMutuallyExclusiveWorkshopConfigurations()
        {
            TruckWorkshopPart[] parts = TruckWorkshopSystem.CreateStarterPrototypeCatalogue();
            TruckWorkshopPart nineSpeed = System.Array.Find(parts, part => part.partId == "ural-gearbox-zf-9s1310to");
            TruckWorkshopPart fiveSpeed = System.Array.Find(parts, part => part.partId == "ural-gearbox-kp-1105");

            Assert.That(nineSpeed, Is.Not.Null);
            Assert.That(fiveSpeed, Is.Not.Null);
            Assert.That(nineSpeed.slotId, Is.EqualTo("gearbox-assembly"));
            Assert.That(fiveSpeed.slotId, Is.EqualTo(nineSpeed.slotId));
            Assert.That(nineSpeed.configurationOnly, Is.True);
            Assert.That(fiveSpeed.configurationOnly, Is.True);
            Assert.That(nineSpeed.prototypeGameplayPart, Is.False);
            Assert.That(fiveSpeed.prototypeGameplayPart, Is.False);
            Assert.That(nineSpeed.configuredGearboxModel, Is.EqualTo("ZF 9S1310TO"));
            Assert.That(nineSpeed.configuredForwardGearCount, Is.EqualTo(9));
            Assert.That(fiveSpeed.configuredGearboxModel, Is.EqualTo("KP-1105"));
            Assert.That(fiveSpeed.configuredForwardGearCount, Is.EqualTo(5));
            Assert.That(nineSpeed.compatibleTruckIds, Does.Contain("ural-next-55571-5121-74"));
            Assert.That(fiveSpeed.compatibleTruckIds, Does.Contain("ural-next-55571-5121-74"));
            Assert.That(nineSpeed.priceRequiresQuote, Is.True);
            Assert.That(fiveSpeed.priceRequiresQuote, Is.True);
        }

        [Test]
        public void DafF1600FactoryPowertrainOptionsExposeSourcedValuesAndExclusiveSlots()
        {
            TruckWorkshopPart[] parts = TruckWorkshopSystem.CreateStarterPrototypeCatalogue();
            TruckWorkshopPart Find(string id) => System.Array.Find(parts, part => part.partId == id);

            TruckWorkshopPart df = Find("daf-engine-df615");
            TruckWorkshopPart dtd = Find("daf-engine-dtd615");
            TruckWorkshopPart ak = Find("daf-gearbox-ak5-35-2");
            TruckWorkshopPart s5 = Find("daf-gearbox-s5-35-2");
            TruckWorkshopPart ts = Find("daf-axle-1635-ts");
            TruckWorkshopPart ss = Find("daf-axle-1635-ss");
            TruckWorkshopPart ratio514 = Find("daf-final-drive-5-14");
            TruckWorkshopPart ratio572 = Find("daf-final-drive-5-72");
            TruckWorkshopPart ratio633 = Find("daf-final-drive-6-33");

            Assert.That(df, Is.Not.Null);
            Assert.That(dtd, Is.Not.Null);
            Assert.That(df.configurationOnly, Is.True);
            Assert.That(dtd.configurationOnly, Is.True);
            Assert.That(df.prototypeGameplayPart, Is.False);
            Assert.That(dtd.prototypeGameplayPart, Is.False);
            Assert.That(df.configuredEnginePowerHp, Is.EqualTo(124.3f).Within(0.1f));
            Assert.That(df.configuredEnginePeakTorqueNm, Is.EqualTo(382.46f).Within(0.1f));
            Assert.That(dtd.configuredEnginePowerHp, Is.EqualTo(134.1f).Within(0.1f));
            Assert.That(dtd.configuredEnginePeakTorqueNm, Is.EqualTo(451.10f).Within(0.1f));
            Assert.That(df.configuredEngineTurbocharged, Is.False);
            Assert.That(dtd.configuredEngineTurbocharged, Is.True);
            Assert.That(df.configuredEngineClutchDiameterMm, Is.EqualTo(310f));
            Assert.That(dtd.configuredEngineClutchDiameterMm, Is.EqualTo(350f));

            Assert.That(ak.slotId, Is.EqualTo("gearbox-assembly"));
            Assert.That(s5.slotId, Is.EqualTo(ak.slotId));
            CollectionAssert.AreEqual(new[] { 7.65f, 4.03f, 2.26f, 1.42f, 1.00f }, ak.configuredForwardGearRatios);
            Assert.That(ak.configuredReverseGearRatio, Is.EqualTo(6.86f));
            Assert.That(ts.slotId, Is.EqualTo("rear-axle-assembly"));
            Assert.That(ss.slotId, Is.EqualTo(ts.slotId));
            Assert.That(ratio514.configuredFinalDriveRatio, Is.EqualTo(5.14f));
            Assert.That(ratio572.configuredFinalDriveRatio, Is.EqualTo(5.72f));
            Assert.That(ratio633.configuredFinalDriveRatio, Is.EqualTo(6.33f));
        }

        [Test]
        public void UralGearboxSelectionChangesForwardGearCountWithoutInventingRatios()
        {
            var profile = new TruckPhysicsProfile
            {
                truckId = "ural-next-55571-5121-74",
                forwardGears = 9,
                forwardGearRatios = System.Array.Empty<float>()
            };

            Assert.That(profile.TryConfigureForwardGears(5, null, out string fiveSpeedError), Is.True, fiveSpeedError);
            Assert.That(profile.forwardGears, Is.EqualTo(5));
            Assert.That(profile.forwardGearRatios, Is.Empty);

            Assert.That(profile.TryConfigureForwardGears(9, null, out string nineSpeedError), Is.True, nineSpeedError);
            Assert.That(profile.forwardGears, Is.EqualTo(9));
            Assert.That(profile.forwardGearRatios, Is.Empty);
            Assert.That(profile.TryConfigureForwardGears(5, new[] { 1f, 2f, 3f, 4f, 5f }, out _), Is.False,
                "Invalid ascending ratios must not be accepted as sourced gearbox data.");
            Assert.That(profile.forwardGears, Is.EqualTo(9), "A rejected ratio set must leave the current gearbox unchanged.");
        }

        [Test]
        public void ProfileCloneDoesNotShareGearRatioOrTorqueCurveArrays()
        {
            var source = new TruckPhysicsProfile
            {
                truckId = "test-truck",
                forwardGearRatios = new[] { 4f, 2f, 1f },
                engineTorqueCurve = new[]
                {
                    new EngineTorquePoint { rpm = 700f, torqueNm = 100f },
                    new EngineTorquePoint { rpm = 1800f, torqueNm = 200f }
                }
            };

            TruckPhysicsProfile clone = source.Clone();
            clone.forwardGearRatios[0] = 9f;
            clone.engineTorqueCurve[0] = new EngineTorquePoint { rpm = 800f, torqueNm = 50f };

            Assert.That(source.forwardGearRatios[0], Is.EqualTo(4f));
            Assert.That(source.engineTorqueCurve[0].rpm, Is.EqualTo(700f));
            Assert.That(clone.forwardGearRatios, Is.Not.SameAs(source.forwardGearRatios));
            Assert.That(clone.engineTorqueCurve, Is.Not.SameAs(source.engineTorqueCurve));
        }

        [Test]
        public void ThermalAndFitmentDependentPartsAreExplicitlyGated()
        {
            TruckWorkshopPart[] parts = TruckWorkshopSystem.CreateStarterPrototypeCatalogue();
            TruckWorkshopPart clutch = System.Array.Find(parts, part => part.partId == "heavy-duty-clutch");
            TruckWorkshopPart diff = System.Array.Find(parts, part => part.partId == "limited-slip-diff");
            TruckWorkshopPart antiRoll = System.Array.Find(parts, part => part.partId == "anti-roll-kit");
            TruckWorkshopPart radiator = System.Array.Find(parts, part => part.partId == "heavy-duty-radiator");

            Assert.That(clutch.requiresPowertrainConditionSystem, Is.True);
            Assert.That(radiator.requiresPowertrainConditionSystem, Is.True);
            Assert.That(diff.requiresFuturePhysicsSystem, Is.False);
            Assert.That(antiRoll.requiresFuturePhysicsSystem, Is.False);
        }


        [Test]
        public void IntercoolerRequiresTurbochargedEngineAndConditionSystem()
        {
            TruckWorkshopPart[] parts = TruckWorkshopSystem.CreateStarterPrototypeCatalogue();
            TruckWorkshopPart intercooler = System.Array.Find(parts, part => part.partId == "intercooler-upgrade");
            TruckWorkshopPart turbo = System.Array.Find(parts, part => part.partId == "turbo-upgrade");
            Assert.That(turbo.requiresPowertrainConditionSystem, Is.True);
            Assert.That(turbo.addsTurbocharger, Is.True);
            Assert.That(intercooler.requiresPowertrainConditionSystem, Is.True);
            Assert.That(intercooler.requiresTurbochargedEngine, Is.True);
            Assert.That(intercooler.chargeAirCoolingMultiplier, Is.GreaterThan(1f));
        }

        [Test]
        public void WorkshopRemovalAndReplacementMustPreserveInstalledDependencies()
        {
            var turbo = new TruckWorkshopPart { partId = "turbo-upgrade" };
            var intercooler = new TruckWorkshopPart
            {
                partId = "intercooler-upgrade",
                requiredPartIds = new[] { "TURBO-UPGRADE" }
            };

            Assert.That(TruckWorkshopSystem.HasDependencyOnPart(
                new[] { turbo, intercooler }, "turbo-upgrade"), Is.True);
            Assert.That(TruckWorkshopSystem.HasDependencyOnPart(
                new[] { turbo }, "turbo-upgrade"), Is.False);
        }

        [Test]
        public void IntercoolerUpgradeProducesMeasurableChargeAirCooling()
        {
            var stockObject = new UnityEngine.GameObject("StockTurboThermalTest");
            var upgradedObject = new UnityEngine.GameObject("UpgradedTurboThermalTest");
            try
            {
                var stock = stockObject.AddComponent<TruckPowertrainConditionSystem>();
                var upgraded = upgradedObject.AddComponent<TruckPowertrainConditionSystem>();
                var stockSettings = new UnityEditor.SerializedObject(stock);
                stockSettings.FindProperty("turbochargedEngine").boolValue = true;
                stockSettings.ApplyModifiedPropertiesWithoutUndo();
                upgraded.ApplyWorkshopUpgrades(1f, 1.25f, 1f, true);
                for (int i = 0; i < 3000; i++)
                {
                    stock.Simulate(120f, 1600f, 1f, 1f, 70f, 25f, 0.02f);
                    upgraded.Simulate(120f, 1600f, 1f, 1f, 70f, 25f, 0.02f);
                }
                Assert.That(upgraded.IntakeAirTemperatureC, Is.LessThan(stock.IntakeAirTemperatureC));
                Assert.That(upgraded.ChargeAirTorqueAvailability, Is.GreaterThan(stock.ChargeAirTorqueAvailability));
                Assert.That(stock.ChargeAirTorqueAvailability, Is.LessThanOrEqualTo(1f));
                Assert.That(upgraded.ChargeAirTorqueAvailability, Is.LessThanOrEqualTo(1f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(stockObject);
                UnityEngine.Object.DestroyImmediate(upgradedObject);
            }
        }

        [Test]
        public void FuelCapacityUpgradePreservesLitresInsteadOfFillPercentage()
        {
            var gameObject = new UnityEngine.GameObject("FuelCapacityTest");
            try
            {
                var fuel = gameObject.AddComponent<TruckFuelSystem>();
                Assert.That(fuel.ConfigureSourcedTankCapacity(200f), Is.True);
                Assert.That(fuel.SetFuelLevel(80f), Is.True);
                fuel.ApplyWorkshopCapacityDelta(120f);
                Assert.That(fuel.TankCapacityLitres, Is.EqualTo(320f).Within(0.001f));
                Assert.That(fuel.FuelLitres, Is.EqualTo(80f).Within(0.001f));
                fuel.ApplyWorkshopCapacityDelta(0f);
                Assert.That(fuel.FuelLitres, Is.EqualTo(80f).Within(0.001f));
            }
            finally { UnityEngine.Object.DestroyImmediate(gameObject); }
        }

        [Test]
        public void WorkshopCatalogueDeclaresCompatibilityForEveryPart()
        {
            TruckWorkshopPart[] parts = TruckWorkshopSystem.CreateStarterPrototypeCatalogue();
            foreach (TruckWorkshopPart part in parts)
            {
                Assert.That(part.compatibleTruckIds, Is.Not.Null, part.partId);
                Assert.That(part.compatibleTruckIds.Length, Is.GreaterThan(0), part.partId);
            }

            TruckWorkshopPart exhaust = System.Array.Find(parts, part => part.partId == "exhaust-brake-upgrade");
            TruckWorkshopPart intercooler = System.Array.Find(parts, part => part.partId == "intercooler-upgrade");
            CollectionAssert.DoesNotContain(exhaust.compatibleTruckIds, "shacman-f3000");
            CollectionAssert.DoesNotContain(intercooler.compatibleTruckIds, "daf-1600-f218");
            CollectionAssert.DoesNotContain(intercooler.compatibleTruckIds, "toyota-da116-1976");
            CollectionAssert.Contains(intercooler.compatibleTruckIds, "hino-700-zs-4041");
        }

        [Test]
        public void TruckIdentityCanBeAssignedByOwnershipRecordBeforePersistence()
        {
            var gameObject = new UnityEngine.GameObject("OwnedTruckIdentityTest");
            try
            {
                var identity = gameObject.AddComponent<TruckInstanceIdentity>();
                Assert.That(identity.IsRuntimeOnlyIdentity, Is.True);
                Assert.That(identity.InitializePersistentId("owned-truck-00042"), Is.True);
                Assert.That(identity.PersistentId, Is.EqualTo("owned-truck-00042"));
                Assert.That(identity.IsRuntimeOnlyIdentity, Is.False);
            }
            finally { UnityEngine.Object.DestroyImmediate(gameObject); }
        }

        [Test]
        public void PowertrainPersistentRestoreClampsAndRestoresWear()
        {
            var gameObject = new UnityEngine.GameObject("PowertrainPersistenceTest");
            try
            {
                var condition = gameObject.AddComponent<TruckPowertrainConditionSystem>();
                condition.RestorePersistentCondition(118f, 42f, 155f, 0.65f);
                Assert.That(condition.EngineTemperatureC, Is.EqualTo(118f).Within(0.001f));
                Assert.That(condition.IntakeAirTemperatureC, Is.EqualTo(42f).Within(0.001f));
                Assert.That(condition.ClutchTemperatureC, Is.EqualTo(155f).Within(0.001f));
                Assert.That(condition.ClutchWear01, Is.EqualTo(0.65f).Within(0.001f));
            }
            finally { UnityEngine.Object.DestroyImmediate(gameObject); }
        }

        [Test]
        public void WorkshopIdentityKeepsThermalAndClutchSystemsUnmodified()
        {
            TruckWorkshopModifiers modifiers = TruckWorkshopModifiers.Identity;
            Assert.That(modifiers.engineCoolingMultiplier, Is.EqualTo(1f));
            Assert.That(modifiers.chargeAirCoolingMultiplier, Is.EqualTo(1f));
            Assert.That(modifiers.clutchCapacityMultiplier, Is.EqualTo(1f));
            Assert.That(modifiers.differentialBiasStrength, Is.EqualTo(0f));
            Assert.That(modifiers.antiRollBarStiffnessNPerMetre, Is.EqualTo(0f));
        }

        [Test]
        public void PowertrainConditionDeratesEngineWhenOverheated()
        {
            var gameObject = new UnityEngine.GameObject("PowertrainConditionTest");
            try
            {
                var condition = gameObject.AddComponent<TruckPowertrainConditionSystem>();
                condition.SetConditionForTesting(115f, 45f, 0f);
                Assert.That(condition.EngineTorqueAvailability, Is.LessThan(1f));
                Assert.That(condition.EngineOverheatWarning, Is.True);
            }
            finally { UnityEngine.Object.DestroyImmediate(gameObject); }
        }

        [Test]
        public void ClutchWearReducesAvailableTorqueCapacity()
        {
            var gameObject = new UnityEngine.GameObject("ClutchCapacityTest");
            try
            {
                var condition = gameObject.AddComponent<TruckPowertrainConditionSystem>();
                float newClutchCapacity = condition.ClutchTorqueCapacityNm;
                condition.SetConditionForTesting(85f, 170f, 0.6f);
                Assert.That(condition.ClutchTorqueCapacityNm, Is.LessThan(newClutchCapacity));
            }
            finally { UnityEngine.Object.DestroyImmediate(gameObject); }
        }

        [Test]
        public void DrivelineHardwareDoesNotImplyASelectableHudControl()
        {
            Assert.That(TruckFleetSpecifications.TryGet("hino-700-zs-4041", out TruckFleetSpecification hino), Is.True);
            Assert.That(hino.HasConfirmedDrivelineFeature(TruckDrivelineFeature.InterAxleDifferentialLock), Is.True);
            Assert.That(hino.HasConfirmedSelectableControl(TruckDrivelineFeature.InterAxleDifferentialLock), Is.False);
            Assert.That(hino.HasConfirmedSelectableControl(TruckDrivelineFeature.SelectableFourWheelDrive), Is.False);

            string[] unconfirmedTrucks =
            {
                "daf-1600-f218",
                "toyota-da116-1976",
                "shacman-f3000",
                "renault-kerax-380-34"
            };

            foreach (string truckId in unconfirmedTrucks)
            {
                Assert.That(TruckFleetSpecifications.TryGet(truckId, out TruckFleetSpecification truck), Is.True);
                Assert.That(truck.HasConfirmedDrivelineFeature(TruckDrivelineFeature.InterAxleDifferentialLock), Is.False, truckId);
                Assert.That(truck.HasConfirmedSelectableControl(TruckDrivelineFeature.SelectableFourWheelDrive), Is.False, truckId);
            }
        }

        [Test]
        public void FleetCatalogueKeepsUnverifiedBuildValuesOutOfConfirmedFields()
        {
            Assert.That(TruckFleetSpecifications.TryGet("toyota-da116-1976", out TruckFleetSpecification toyota), Is.True);
            Assert.That(toyota.Gearbox, Does.Contain("5FD"));
            Assert.That(toyota.Gearbox, Does.Contain("5F shift type"));

            Assert.That(TruckFleetSpecifications.TryGet("renault-kerax-380-34", out TruckFleetSpecification renault), Is.True);
            Assert.That(renault.EngineDisplacementLitres, Is.EqualTo(10.8f));
            Assert.That(renault.RatedPowerHp, Is.Null);
            Assert.That(renault.PeakTorqueNm, Is.Null);
            Assert.That(renault.ForwardGears, Is.Null);
            Assert.That(renault.ClutchDiameterMm, Is.Null);
            Assert.That(renault.BrakeArchitectureConfirmed, Is.False);

            Assert.That(TruckFleetSpecifications.TryGet("shacman-f3000", out TruckFleetSpecification shacman), Is.True);
            Assert.That(shacman.BodyCapacityCubicMetres, Is.EqualTo(16f));
            Assert.That(shacman.Gearbox, Does.Contain("12JSD200T-B + QH50"));
            Assert.That(shacman.ClutchDiameterMm, Is.EqualTo(430));
            Assert.That(shacman.FuelTankLitres, Is.EqualTo(400f));
            Assert.That(TruckFleetSpecifications.TryGet("hino-700-zs-4041", out TruckFleetSpecification hino), Is.True);
            Assert.That(hino.BodyCapacityCubicMetres, Is.EqualTo(18f));
        }

        [Test]
        public void UralNextDumpTruckUsesItsOwnVerifiedSixBySixSpecification()
        {
            Assert.That(TruckFleetSpecifications.TryGet("ural-next-55571-5121-74", out TruckFleetSpecification ural), Is.True);
            Assert.That(ural.TotalAxles, Is.EqualTo(3));
            Assert.That(ural.DrivenAxles, Is.EqualTo(3));
            Assert.That(ural.DriveLayout, Is.EqualTo("6x6"));
            Assert.That(ural.BodyCapacityCubicMetres, Is.EqualTo(10f));
            Assert.That(ural.RatedPayloadMassKg, Is.EqualTo(10000f));
            Assert.That(ural.ReinforcedSuspensionPayloadMassKg, Is.Null);
            Assert.That(ural.DifferentialRatio, Is.Null, "7.49 is the drive axle ratio, not a differential ratio.");
            Assert.That(ural.DumpBodyOptions.Count, Is.EqualTo(5));
            Assert.That(ural.DumpBodyOptions[0].ConfigurationId, Is.EqualTo("bucket-8-tailgate"));
            Assert.That(ural.DumpBodyOptions[0].BodyType, Is.EqualTo(TruckDumpBodyType.Bucket));
            Assert.That(ural.DumpBodyOptions[0].CapacityCubicMetres, Is.EqualTo(8f));
            Assert.That(ural.DumpBodyOptions[0].HasTailgate, Is.True);
            Assert.That(ural.DumpBodyOptions[0].MaximumTippingAngleDegrees, Is.EqualTo(55f));
            Assert.That(ural.DumpBodyOptions[1].ConfigurationId, Is.EqualTo("bucket-8-no-tailgate"));
            Assert.That(ural.DumpBodyOptions[1].CapacityCubicMetres, Is.EqualTo(8f));
            Assert.That(ural.DumpBodyOptions[1].HasTailgate, Is.False);
            Assert.That(ural.DumpBodyOptions[1].MaximumTippingAngleDegrees, Is.Null);
            Assert.That(ural.DumpBodyOptions[2].ConfigurationId, Is.EqualTo("bucket-10-tailgate"));
            Assert.That(ural.DumpBodyOptions[2].CapacityCubicMetres, Is.EqualTo(10f));
            Assert.That(ural.DumpBodyOptions[2].BodyType, Is.EqualTo(TruckDumpBodyType.Bucket));
            Assert.That(ural.DumpBodyOptions[3].ConfigurationId, Is.EqualTo("box-8_5-tailgate"));
            Assert.That(ural.DumpBodyOptions[3].CapacityCubicMetres, Is.EqualTo(8.5f));
            Assert.That(ural.DumpBodyOptions[3].BodyType, Is.EqualTo(TruckDumpBodyType.Box));
            Assert.That(ural.DumpBodyOptions[3].MaximumTippingAngleDegrees, Is.EqualTo(50f));
            Assert.That(ural.DumpBodyOptions[4].ConfigurationId, Is.EqualTo("box-11_5-tailgate"));
            Assert.That(ural.DumpBodyOptions[4].CapacityCubicMetres, Is.EqualTo(11.5f));
            Assert.That(ural.DumpBodyOptions[4].BodyType, Is.EqualTo(TruckDumpBodyType.Box));
            Assert.That(ural.DumpBodyOptions[4].MaximumTippingAngleDegrees, Is.EqualTo(50f));
            Assert.That(ural.Engine, Does.Contain("YaMZ-53613-10"));
            Assert.That(ural.Gearbox, Does.Contain("KP-1105"));
            Assert.That(ural.ForwardGears, Is.EqualTo(9), "ZF 9S1310TO is the default launch gearbox; KP-1105 is workshop-selectable.");
            Assert.That(ural.EngineDisplacementLitres, Is.EqualTo(6.65f));
            Assert.That(ural.RatedPowerHp, Is.EqualTo(310f));
            Assert.That(ural.PeakTorqueNm, Is.EqualTo(1226f));
            Assert.That(ural.Gearbox, Does.Contain("ZF 9S1310TO"));
            Assert.That(ural.Gearbox, Does.Contain("KP-1105"), "The 5-speed remains documented as an alternative factory option.");
            Assert.That(ural.FuelTankLitres, Is.EqualTo(480f));
            Assert.That(ural.HasConfirmedDrivelineFeature(TruckDrivelineFeature.InterAxleDifferentialLock), Is.True);
            Assert.That(ural.HasConfirmedDrivelineFeature(TruckDrivelineFeature.MiddleAxleDifferentialLock), Is.True);
            Assert.That(ural.HasConfirmedDrivelineFeature(TruckDrivelineFeature.RearAxleDifferentialLock), Is.True);
            Assert.That(ural.HasConfirmedSelectableControl(TruckDrivelineFeature.SelectableFourWheelDrive), Is.False);
        }

        [Test]
        public void UralNextIsAFullLaunchFleetMemberWithApplicableWorkshopCoverage()
        {
            Assert.That(TruckFleetSpecifications.All.Count, Is.EqualTo(6));
            Assert.That(TruckFleetSpecifications.IsApprovedLaunchTruck("ural-next-55571-5121-74"), Is.True);
            Assert.That(TruckFleetSpecifications.TryGetResearchSpecification("ural-next-55571-5121-74", out _), Is.False);

            TruckWorkshopPart[] parts = TruckWorkshopSystem.CreateStarterPrototypeCatalogue();
            bool foundGeneric = false;
            bool foundTurbo = false;
            bool foundAirBrake = false;
            foreach (TruckWorkshopPart part in parts)
            {
                if (part.partId == "lightweight-chassis-kit")
                    foundGeneric = System.Array.IndexOf(part.compatibleTruckIds, "ural-next-55571-5121-74") >= 0;
                if (part.partId == "turbo-upgrade")
                    foundTurbo = System.Array.IndexOf(part.compatibleTruckIds, "ural-next-55571-5121-74") >= 0;
                if (part.partId == "brake-overhaul")
                    foundAirBrake = System.Array.IndexOf(part.compatibleTruckIds, "ural-next-55571-5121-74") >= 0;
            }

            Assert.That(foundGeneric, Is.True, "Ural must receive the generic launch workshop catalogue coverage.");
            Assert.That(foundTurbo, Is.True, "YaMZ-53613-10 is a confirmed turbocharged engine.");
            Assert.That(foundAirBrake, Is.True, "The selected Ural configuration has a confirmed pneumatic brake system.");
        }

        [Test]
        public void DumpBodyMaximumLiftAngleRejectsValuesOutsideFactoryRange()
        {
            var gameObject = new UnityEngine.GameObject("DumpBodyAngleConfigurationTest");
            try
            {
                var dumpBody = gameObject.AddComponent<TruckDumpBodyController>();
                Assert.That(dumpBody.ConfigureMaximumDumpAngle(55f), Is.True);
                Assert.That(dumpBody.MaximumDumpAngleDegrees, Is.EqualTo(55f));
                Assert.That(dumpBody.ConfigureMaximumDumpAngle(50f), Is.True);
                Assert.That(dumpBody.MaximumDumpAngleDegrees, Is.EqualTo(50f));
                Assert.That(dumpBody.ConfigureMaximumDumpAngle(90f), Is.False);
                Assert.That(dumpBody.MaximumDumpAngleDegrees, Is.EqualTo(50f));
                dumpBody.ResetMaximumDumpAngleToPrefabDefault();
                Assert.That(dumpBody.MaximumDumpAngleDegrees, Is.EqualTo(48f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void ClutchHeatUsesEngineToInputShaftSpeedDifference()
        {
            var slippingObject = new UnityEngine.GameObject("SlippingClutchThermalTest");
            var matchedObject = new UnityEngine.GameObject("MatchedClutchThermalTest");
            var disengagedObject = new UnityEngine.GameObject("DisengagedClutchThermalTest");
            try
            {
                var slipping = slippingObject.AddComponent<TruckPowertrainConditionSystem>();
                var matched = matchedObject.AddComponent<TruckPowertrainConditionSystem>();
                var disengaged = disengagedObject.AddComponent<TruckPowertrainConditionSystem>();

                for (int i = 0; i < 500; i++)
                {
                    slipping.Simulate(80f, 1800f, 1f, 0.5f, 0f, 25f, 0.02f, 0f);
                    matched.Simulate(80f, 1800f, 1f, 1f, 0f, 25f, 0.02f, 1800f);
                    disengaged.Simulate(80f, 1800f, 1f, 0f, 0f, 25f, 0.02f, 0f);
                }

                Assert.That(slipping.ClutchTemperatureC, Is.GreaterThan(matched.ClutchTemperatureC));
                Assert.That(disengaged.ClutchTemperatureC, Is.LessThanOrEqualTo(matched.ClutchTemperatureC + 0.001f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(slippingObject);
                UnityEngine.Object.DestroyImmediate(matchedObject);
                UnityEngine.Object.DestroyImmediate(disengagedObject);
            }
        }

        [Test]
        public void EngineeringFitmentRequiresMeasuredEnvelopeAndMatchingMounts()
        {
            var direct = new TruckPartFitmentRecord
            {
                truckId = "ural-next-55571-5121-74",
                fitmentType = TruckPartFitmentType.DirectBoltOn,
                partMountingInterfaceId = "M16-4-BOLT",
                truckMountingInterfaceId = "M16-4-BOLT",
                partEnvelopeMetres = new UnityEngine.Vector3(0.4f, 0.3f, 0.2f),
                availableEnvelopeMetres = new UnityEngine.Vector3(0.45f, 0.35f, 0.25f)
            };
            Assert.That(TruckPartFitmentCompatibility.IsCompatible(direct, out string directReason), Is.True);
            Assert.That(directReason, Does.Contain("direct-fit"));
            direct.truckMountingInterfaceId = "M20-6-BOLT";
            Assert.That(TruckPartFitmentCompatibility.IsCompatible(direct, out _), Is.False);
            direct.truckMountingInterfaceId = "M16-4-BOLT";
            direct.partEnvelopeMetres = new UnityEngine.Vector3(0.5f, 0.3f, 0.2f);
            Assert.That(TruckPartFitmentCompatibility.IsCompatible(direct, out _), Is.False);
        }

        [Test]
        public void FabricationFitmentRequiresAdapterAndDocumentedWork()
        {
            var fabricated = new TruckPartFitmentRecord
            {
                truckId = "ural-next-55571-5121-74",
                fitmentType = TruckPartFitmentType.RequiresFabrication,
                partEnvelopeMetres = new UnityEngine.Vector3(0.4f, 0.3f, 0.2f),
                availableEnvelopeMetres = new UnityEngine.Vector3(0.45f, 0.35f, 0.25f),
                fabricationAdapterId = "URAL-BODY-ADAPTER-01",
                fabricationDescription = "Fabricate and verify the specified mounting adapter."
            };
            Assert.That(TruckPartFitmentCompatibility.IsCompatible(fabricated, out string reason), Is.True);
            Assert.That(reason, Does.Contain("adapter"));
            fabricated.fabricationAdapterId = string.Empty;
            Assert.That(TruckPartFitmentCompatibility.IsCompatible(fabricated, out _), Is.False);
        }

        [Test]
        public void UnverifiedOrExplicitlyIncompatibleFitmentIsRejected()
        {
            var record = new TruckPartFitmentRecord
            {
                truckId = "ural-next-55571-5121-74",
                fitmentType = TruckPartFitmentType.Unverified,
                partEnvelopeMetres = new UnityEngine.Vector3(0.2f, 0.2f, 0.2f),
                availableEnvelopeMetres = new UnityEngine.Vector3(0.3f, 0.3f, 0.3f)
            };
            Assert.That(TruckPartFitmentCompatibility.IsCompatible(record, out _), Is.False);
            record.fitmentType = TruckPartFitmentType.Incompatible;
            Assert.That(TruckPartFitmentCompatibility.IsCompatible(record, out _), Is.False);
        }


        [Test]
        public void FabricatedFitmentRequiresAnExplicitWorkshopAdapterPartId()
        {
            var record = new TruckPartFitmentRecord
            {
                truckId = "test-truck",
                fitmentType = TruckPartFitmentType.RequiresFabrication,
                partEnvelopeMetres = new UnityEngine.Vector3(0.2f, 0.2f, 0.2f),
                availableEnvelopeMetres = new UnityEngine.Vector3(0.3f, 0.3f, 0.3f),
                fabricationAdapterId = "adapter-interface-a-to-b",
                fabricationDescription = "Fabricate and install the measured adapter plate."
            };

            Assert.That(TruckPartFitmentCompatibility.IsCompatible(record, out _), Is.False,
                "A descriptive adapter name is not proof that a workshop adapter part exists.");

            record.requiredAdapterPartId = "adapter-part-a-to-b";
            Assert.That(TruckPartFitmentCompatibility.IsCompatible(record, out string reason), Is.True, reason);

            var adapter = new TruckWorkshopPart
            {
                partId = "adapter-part-a-to-b",
                category = TruckPartCategory.MountingAdapter,
                adapterInterfaceId = "adapter-interface-a-to-b",
                prototypeGameplayPart = false,
                fitmentRecords = new[]
                {
                    new TruckPartFitmentRecord
                    {
                        truckId = "test-truck",
                        fitmentType = TruckPartFitmentType.DirectBoltOn,
                        partMountingInterfaceId = "truck-frame-interface",
                        truckMountingInterfaceId = "truck-frame-interface",
                        partEnvelopeMetres = new UnityEngine.Vector3(0.1f, 0.1f, 0.1f),
                        availableEnvelopeMetres = new UnityEngine.Vector3(0.2f, 0.2f, 0.2f)
                    }
                }
            };

            Assert.That(TruckWorkshopSystem.TryGetRequiredFitmentAdapter(
                record, new[] { adapter }, out TruckWorkshopPart selectedAdapter, out string adapterError), Is.True, adapterError);
            Assert.That(selectedAdapter, Is.SameAs(adapter));
            Assert.That(TruckWorkshopSystem.TryGetRequiredFitmentAdapter(
                record, System.Array.Empty<TruckWorkshopPart>(), out _, out _), Is.False,
                "A fabrication note must not allow installation without the actual adapter part.");

            adapter.adapterInterfaceId = "wrong-interface";
            Assert.That(TruckWorkshopSystem.TryGetRequiredFitmentAdapter(
                record, new[] { adapter }, out _, out _), Is.False,
                "An adapter with a different interface must be rejected.");
        }

        [Test]
        public void UralProductionTyreOptionsHaveMeasuredRecordsAndNeutralUnimplementedPhysics()
        {
            TruckWorkshopPart[] parts = TruckWorkshopSystem.CreateStarterPrototypeCatalogue();
            string[] tyreIds =
            {
                "ural-kama-1260-2-156g",
                "ural-o184-156j",
                "ural-hilo-kt666-156"
            };

            foreach (string tyreId in tyreIds)
            {
                TruckWorkshopPart tyre = System.Array.Find(parts, part => part.partId == tyreId);
                Assert.That(tyre, Is.Not.Null, tyreId);
                Assert.That(tyre.prototypeGameplayPart, Is.False, tyreId);
                Assert.That(tyre.configurationOnly, Is.True, tyreId);
                Assert.That(tyre.fitmentRecords, Has.Length.EqualTo(1), tyreId);
                Assert.That(TruckPartFitmentCompatibility.IsCompatible(tyre.fitmentRecords[0], out string reason), Is.True,
                    tyreId + ": " + reason);
                Assert.That(tyre.tyreGripMultiplier, Is.EqualTo(1f), tyreId);
                Assert.That(tyre.rollingResistanceMultiplier, Is.EqualTo(1f), tyreId);
            }
        }

        [Test]
        public void UralNextFactoryReplacementTyrePassesMeasuredFitment()
        {
            var kama = new TruckPartFitmentRecord
            {
                truckId = "ural-next-55571-5121-74",
                fitmentType = TruckPartFitmentType.DirectBoltOn,
                isTyreFitment = true,
                tyreSize = "425/85R21",
                requiredTyreSize = "425/85R21",
                wheelRimSizeId = "310-533",
                requiredWheelRimSizeId = "310-533",
                tyreLoadIndex = 156,
                minimumTyreLoadIndex = 156,
                tyreMaximumSpeedKph = 90f,
                minimumTyreSpeedKph = 85f,
                tyreStaticLoadedRadiusMetres = 0.585f,
                tyreOverallDiameterMetres = 1.260f,
                maximumTyreOverallDiameterMetres = 1.279f,
                tyreSectionWidthMetres = 0.425f,
                maximumTyreSectionWidthMetres = 0.430f,
                tyreNominalPressureKpa = 560f
            };

            Assert.That(TruckPartFitmentCompatibility.IsCompatible(kama, out string reason), Is.True);
            Assert.That(reason, Does.Contain("load index and speed rating match"));
        }

        [Test]
        public void UralNextTyreFitmentRejectsWrongSizeRimOrInsufficientRating()
        {
            var tyre = new TruckPartFitmentRecord
            {
                truckId = "ural-next-55571-5121-74",
                fitmentType = TruckPartFitmentType.DirectBoltOn,
                isTyreFitment = true,
                tyreSize = "425/85R21",
                requiredTyreSize = "425/85R21",
                wheelRimSizeId = "310-533",
                requiredWheelRimSizeId = "310-533",
                tyreLoadIndex = 156,
                minimumTyreLoadIndex = 156,
                tyreMaximumSpeedKph = 100f,
                minimumTyreSpeedKph = 85f,
                tyreStaticLoadedRadiusMetres = 0.580f,
                tyreOverallDiameterMetres = 1.260f,
                maximumTyreOverallDiameterMetres = 1.279f,
                tyreSectionWidthMetres = 0.430f,
                maximumTyreSectionWidthMetres = 0.430f,
                tyreNominalPressureKpa = 490f
            };

            Assert.That(TruckPartFitmentCompatibility.IsCompatible(tyre, out _), Is.True);
            tyre.tyreSize = "12.00R20";
            Assert.That(TruckPartFitmentCompatibility.IsCompatible(tyre, out _), Is.False);
            tyre.tyreSize = "425/85R21";
            tyre.wheelRimSizeId = "254-508";
            Assert.That(TruckPartFitmentCompatibility.IsCompatible(tyre, out _), Is.False);
            tyre.wheelRimSizeId = "310-533";
            tyre.tyreLoadIndex = 149;
            Assert.That(TruckPartFitmentCompatibility.IsCompatible(tyre, out _), Is.False);
            tyre.tyreLoadIndex = 156;
            tyre.tyreMaximumSpeedKph = 80f;
            Assert.That(TruckPartFitmentCompatibility.IsCompatible(tyre, out _), Is.False);
            tyre.tyreMaximumSpeedKph = 100f;
            tyre.tyreSectionWidthMetres = 0.450f;
            Assert.That(TruckPartFitmentCompatibility.IsCompatible(tyre, out _), Is.False);
        }


        [Test]
        public void PrototypeGameplayUpgradesCannotBeInstalledWithoutMeasuredFitment()
        {
            var gameObject = new UnityEngine.GameObject("PrototypeFitmentGateTest");
            try
            {
                var vehicle = gameObject.AddComponent<TruckVehicleController>();
                FieldInfo profileField = typeof(TruckVehicleController).GetField(
                    "profile", BindingFlags.Instance | BindingFlags.NonPublic);
                profileField.SetValue(vehicle, new TruckPhysicsProfile
                {
                    truckId = "ural-next-55571-5121-74",
                    displayName = "Ural NEXT test profile"
                });

                var workshop = gameObject.AddComponent<TruckWorkshopSystem>();
                TruckWorkshopPart prototype = System.Array.Find(
                    TruckWorkshopSystem.CreateStarterPrototypeCatalogue(),
                    part => part.partId == "engine-stage1");
                MethodInfo compatibilityMethod = typeof(TruckWorkshopSystem).GetMethod(
                    "IsCompatible", BindingFlags.Instance | BindingFlags.NonPublic);
                object[] arguments = { prototype, null };

                bool canInstall = (bool)compatibilityMethod.Invoke(workshop, arguments);
                Assert.That(canInstall, Is.False);
                Assert.That((string)arguments[1], Does.Contain("prototype gameplay upgrade"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void StarterCatalogueContainsOnlyVerifiedUralTyreFitmentsAsProductionParts()
        {
            TruckWorkshopPart[] catalogue = TruckWorkshopSystem.CreateStarterPrototypeCatalogue();
            TruckWorkshopPart kama = null;
            TruckWorkshopPart o184 = null;
            TruckWorkshopPart hilo = null;
            foreach (TruckWorkshopPart part in catalogue)
            {
                if (part == null) continue;
                if (part.partId == "ural-kama-1260-2-156g") kama = part;
                if (part.partId == "ural-o184-156j") o184 = part;
                if (part.partId == "ural-hilo-kt666-156") hilo = part;
            }

            Assert.That(kama, Is.Not.Null);
            Assert.That(o184, Is.Not.Null);
            Assert.That(hilo, Is.Not.Null);
            Assert.That(kama.prototypeGameplayPart, Is.False);
            Assert.That(o184.prototypeGameplayPart, Is.False);
            Assert.That(hilo.prototypeGameplayPart, Is.False);
            Assert.That(kama.configurationOnly, Is.True);
            Assert.That(o184.configurationOnly, Is.True);
            Assert.That(hilo.configurationOnly, Is.True);
            Assert.That(kama.priceRequiresQuote, Is.True);
            Assert.That(o184.priceRequiresQuote, Is.True);
            Assert.That(hilo.priceRequiresQuote, Is.True);
            Assert.That(kama.fitmentRecords.Length, Is.EqualTo(1));
            Assert.That(o184.fitmentRecords.Length, Is.EqualTo(1));
            Assert.That(hilo.fitmentRecords.Length, Is.EqualTo(1));
            Assert.That(TruckPartFitmentCompatibility.IsCompatible(kama.fitmentRecords[0], out _), Is.True);
            Assert.That(TruckPartFitmentCompatibility.IsCompatible(o184.fitmentRecords[0], out _), Is.True);
            Assert.That(TruckPartFitmentCompatibility.IsCompatible(hilo.fitmentRecords[0], out _), Is.True);
            Assert.That(hilo.fitmentRecords[0].tyreStaticLoadedRadiusMetres, Is.EqualTo(0f),
                "Do not invent an unpublished static loaded radius.");
        }

        [Test]
        public void RaisedDumpBodyPreservesNeutralAndAllowsOnlyLowSpeedRecoveryGears()
        {
            var truckObject = new UnityEngine.GameObject("DumpBodyNeutralGearTest");
            try
            {
                truckObject.AddComponent<UnityEngine.Rigidbody>();
                var truck = truckObject.AddComponent<TruckVehicleController>();
                typeof(TruckVehicleController).GetField(
                    "profile", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(truck, new TruckPhysicsProfile
                    {
                        truckId = "dump-body-test",
                        forwardGears = 5
                    });

                var pivotObject = new UnityEngine.GameObject("DumpBodyPivot");
                pivotObject.transform.SetParent(truckObject.transform, false);
                var dumpBody = truckObject.AddComponent<TruckDumpBodyController>();
                typeof(TruckDumpBodyController).GetField(
                    "dumpBodyPivot", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(dumpBody, pivotObject.transform);

                MethodInfo automaticShift = typeof(TruckVehicleController).GetMethod(
                    "UpdateAutomaticTransmission", BindingFlags.Instance | BindingFlags.NonPublic);

                // Automatic transmission: the operator selects neutral before activating hydraulics.
                typeof(TruckVehicleController).GetField(
                    "currentGear", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(truck, 3);
                truck.SetTransmissionMode(true);
                dumpBody.SetRaiseCommand(true);
                Assert.That(dumpBody.IsRaisedOrRaising, Is.False,
                    "Hydraulic lifting must not start while a drive gear is selected.");
                Assert.That(truck.TrySetGear(0), Is.True);
                dumpBody.SetRaiseCommand(true);

                Assert.That(dumpBody.IsRaisedOrRaising, Is.True);
                Assert.That(truck.CurrentGear, Is.EqualTo(0));
                Assert.That(truck.TrySetGear(2), Is.False);
                Assert.That(truck.TrySetGear(0), Is.True);
                automaticShift.Invoke(truck, null);
                Assert.That(truck.CurrentGear, Is.EqualTo(0),
                    "Automatic transmission must preserve neutral while the dump body is raised.");

                Assert.That(truck.TrySetGear(1), Is.True);
                automaticShift.Invoke(truck, null);
                Assert.That(truck.CurrentGear, Is.EqualTo(1),
                    "Automatic transmission must not upshift while the dump body is raised.");
                Assert.That(truck.TrySetGear(-1), Is.True);
                automaticShift.Invoke(truck, null);
                Assert.That(truck.CurrentGear, Is.EqualTo(-1),
                    "Automatic transmission must preserve reverse while the dump body is raised.");

                typeof(TruckDumpBodyController).GetField(
                    "currentAngleDegrees", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(dumpBody, 10f);
                dumpBody.SetRaiseCommand(false);
                Assert.That(dumpBody.IsRaisedOrRaising, Is.True);
                Assert.That(truck.TrySetGear(2), Is.False);
                Assert.That(truck.TrySetGear(0), Is.True);

                typeof(TruckDumpBodyController).GetField(
                    "currentAngleDegrees", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(dumpBody, 0f);
                Assert.That(dumpBody.IsRaisedOrRaising, Is.False);
                Assert.That(truck.TrySetGear(2), Is.True);

                // Manual transmission follows the same body interlock and requires clutch input to shift.
                truck.SetTransmissionMode(false);
                truck.SetClutch(1f);
                typeof(TruckVehicleController).GetField(
                    "currentGear", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(truck, 3);
                dumpBody.SetRaiseCommand(true);
                Assert.That(dumpBody.IsRaisedOrRaising, Is.False,
                    "Manual transmission must also be in neutral before hydraulic lifting.");
                Assert.That(truck.TrySetGear(0), Is.True);
                dumpBody.SetRaiseCommand(true);

                Assert.That(dumpBody.IsRaisedOrRaising, Is.True);
                Assert.That(truck.CurrentGear, Is.EqualTo(0));
                Assert.That(truck.TrySetGear(2), Is.False);
                Assert.That(truck.TrySetGear(0), Is.True);
                Assert.That(truck.TrySetGear(1), Is.True);
                Assert.That(truck.TrySetGear(-1), Is.True);

                typeof(TruckDumpBodyController).GetField(
                    "currentAngleDegrees", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(dumpBody, 10f);
                dumpBody.SetRaiseCommand(false);
                Assert.That(truck.IsDumpBodyGearLocked, Is.True);
                Assert.That(truck.TrySetGear(2), Is.False);

                typeof(TruckDumpBodyController).GetField(
                    "currentAngleDegrees", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(dumpBody, 0f);
                Assert.That(truck.IsDumpBodyGearLocked, Is.False);
                Assert.That(truck.TrySetGear(2), Is.True);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(truckObject);
            }
        }

        [Test]
        public void DumpBodyCanContinueLoweringWhileTruckMovesInFirstGear()
        {
            var truckObject = new UnityEngine.GameObject("DumpBodyMovingLowerTest");
            try
            {
                var rigidbody = truckObject.AddComponent<UnityEngine.Rigidbody>();
                truckObject.AddComponent<TruckVehicleController>();
                var pivotObject = new UnityEngine.GameObject("DumpBodyPivot");
                pivotObject.transform.SetParent(truckObject.transform, false);
                var dumpBody = truckObject.AddComponent<TruckDumpBodyController>();

                typeof(TruckDumpBodyController).GetField(
                    "dumpBodyPivot", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(dumpBody, pivotObject.transform);
                typeof(TruckDumpBodyController).GetField(
                    "currentAngleDegrees", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(dumpBody, 30f);

                rigidbody.linearVelocity = UnityEngine.Vector3.forward * 2f;
                MethodInfo fixedUpdate = typeof(TruckDumpBodyController).GetMethod(
                    "FixedUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
                fixedUpdate.Invoke(dumpBody, null);

                Assert.That(dumpBody.CurrentDumpAngleDegrees, Is.LessThan(30f));
                Assert.That(dumpBody.IsRaisedOrRaising, Is.True);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(truckObject);
            }
        }

    }
}