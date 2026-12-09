using System.Collections.Generic;
using NUnit.Framework;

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
                tyreGripMultiplier = 1.15f
            });
            modifiers.Add(new TruckWorkshopPart
            {
                enginePowerMultiplier = 1.05f,
                engineTorqueMultiplier = 1f,
                kerbMassDeltaKg = -20f,
                tyreGripMultiplier = 0.95f
            });

            Assert.That(modifiers.enginePowerMultiplier, Is.EqualTo(1.155f).Within(0.0001f));
            Assert.That(modifiers.engineTorqueMultiplier, Is.EqualTo(1.2f).Within(0.0001f));
            Assert.That(modifiers.kerbMassDeltaKg, Is.EqualTo(30f).Within(0.001f));
            Assert.That(modifiers.tyreGripMultiplier, Is.EqualTo(1.0925f).Within(0.0001f));
        }

        [Test]
        public void WorkshopCatalogueUsesUniquePartIdsAndSlots()
        {
            TruckWorkshopPart[] parts = TruckWorkshopSystem.CreateStarterPrototypeCatalogue();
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
        public void UnsupportedWorkshopSubsystemPartsAreExplicitlyGated()
        {
            TruckWorkshopPart[] parts = TruckWorkshopSystem.CreateStarterPrototypeCatalogue();
            TruckWorkshopPart clutch = System.Array.Find(parts, part => part.partId == "heavy-duty-clutch");
            TruckWorkshopPart diff = System.Array.Find(parts, part => part.partId == "limited-slip-diff");
            TruckWorkshopPart antiRoll = System.Array.Find(parts, part => part.partId == "anti-roll-kit");

            Assert.That(clutch.requiresFuturePhysicsSystem, Is.True);
            Assert.That(diff.requiresFuturePhysicsSystem, Is.True);
            Assert.That(antiRoll.requiresFuturePhysicsSystem, Is.True);
        }
    }
}