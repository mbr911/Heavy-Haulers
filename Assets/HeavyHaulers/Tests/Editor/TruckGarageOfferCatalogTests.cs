using System.Collections.Generic;
using System.Reflection;
using HeavyHaulers.Vehicle;
using NUnit.Framework;
using UnityEngine;

namespace HeavyHaulers.Tests
{
    public sealed class TruckGarageOfferCatalogTests
    {
        private TruckGarageOfferCatalog catalog;

        [SetUp]
        public void SetUp()
        {
            catalog = ScriptableObject.CreateInstance<TruckGarageOfferCatalog>();
        }

        [TearDown]
        public void TearDown()
        {
            if (catalog != null)
                Object.DestroyImmediate(catalog);
        }

        [Test]
        public void ValidExplicitOfferPassesAndCanBeResolved()
        {
            SetOffers(new[]
            {
                new TruckGarageOffer
                {
                    truckId = "daf-1600-f218",
                    availableForPurchase = true,
                    purchasePrice = 25000L
                }
            });

            Assert.IsTrue(catalog.Validate(out List<string> errors), string.Join("; ", errors));
            Assert.IsTrue(catalog.TryGetOffer("DAF-1600-F218", out TruckGarageOffer offer));
            Assert.AreEqual(25000L, offer.purchasePrice);
            Assert.IsTrue(offer.availableForPurchase);
        }

        [Test]
        public void DuplicateUnknownAndNegativeOffersAreRejected()
        {
            SetOffers(new[]
            {
                new TruckGarageOffer { truckId = "daf-1600-f218", purchasePrice = 100L },
                new TruckGarageOffer { truckId = "DAF-1600-F218", purchasePrice = 200L },
                new TruckGarageOffer { truckId = "unknown-truck", purchasePrice = 0L },
                new TruckGarageOffer { truckId = "shacman-f3000", purchasePrice = -1L }
            });

            Assert.IsFalse(catalog.Validate(out List<string> errors));
            Assert.That(errors.Count, Is.GreaterThanOrEqualTo(3));
        }

        [Test]
        public void ResearchOnlyTruckCannotBeOfferedForLaunchPurchase()
        {
            SetOffers(new[]
            {
                new TruckGarageOffer
                {
                    truckId = "ural-next-55571-5121-74",
                    availableForPurchase = true,
                    purchasePrice = 100L
                }
            });

            Assert.IsFalse(catalog.Validate(out List<string> errors));
            Assert.That(errors.Exists(error => error.Contains("research-only")), Is.True);
            Assert.IsFalse(catalog.TryGetOffer("ural-next-55571-5121-74", out _));
        }

        [Test]
        public void PurchasableTruckNeedsPositiveStaticPriceOrMarketQuoteId()
        {
            SetOffers(new[]
            {
                new TruckGarageOffer
                {
                    truckId = "daf-1600-f218",
                    availableForPurchase = true,
                    purchasePrice = 0L
                }
            });

            Assert.IsFalse(catalog.Validate(out List<string> errors));
            Assert.That(errors.Exists(error => error.Contains("market product quote ID")), Is.True);

            SetOffers(new[]
            {
                new TruckGarageOffer
                {
                    truckId = "daf-1600-f218",
                    availableForPurchase = true,
                    purchasePrice = 0L,
                    marketProductId = "truck.daf-1600-f218.new"
                }
            });

            Assert.IsTrue(catalog.Validate(out errors), string.Join("; ", errors));
        }

        private void SetOffers(TruckGarageOffer[] offers)
        {
            FieldInfo field = typeof(TruckGarageOfferCatalog).GetField(
                "offers", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field);
            field.SetValue(catalog, offers);
        }
    }
}