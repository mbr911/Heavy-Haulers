using System;
using System.Collections.Generic;
using System.Reflection;
using HeavyHaulers.Vehicle;
using NUnit.Framework;
using UnityEngine;

namespace HeavyHaulers.Tests
{
    public sealed class HudLayoutCustomizerTests
    {
        private GameObject customizerObject;
        private GameObject controlObject;
        private HudLayoutCustomizer customizer;
        private RectTransform target;
        private CanvasGroup canvasGroup;
        private string profileId;

        [SetUp]
        public void SetUp()
        {
            profileId = "test-" + Guid.NewGuid().ToString("N");
            customizerObject = new GameObject("HudLayoutCustomizerTest");
            customizer = customizerObject.AddComponent<HudLayoutCustomizer>();

            controlObject = new GameObject("SteeringControl", typeof(RectTransform), typeof(CanvasGroup));
            target = controlObject.GetComponent<RectTransform>();
            canvasGroup = controlObject.GetComponent<CanvasGroup>();
            target.anchoredPosition = new Vector2(24f, 32f);
            target.sizeDelta = new Vector2(100f, 100f);
            canvasGroup.alpha = 0.8f;

            SetPrivateField(customizer, "profileId", profileId);
            SetPrivateField(customizer, "controls", new List<HudLayoutControl>
            {
                new HudLayoutControl
                {
                    id = "steering",
                    target = target,
                    canvasGroup = canvasGroup,
                    minimumSize = new Vector2(48f, 48f),
                    maximumSize = new Vector2(320f, 320f)
                }
            });
            customizer.CaptureDefaultLayout();
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey("HeavyHaulers.HudLayout." + profileId);
            if (customizerObject != null)
                UnityEngine.Object.DestroyImmediate(customizerObject);
            if (controlObject != null)
                UnityEngine.Object.DestroyImmediate(controlObject);
        }

        [Test]
        public void LayoutChangesPersistClampAndResetToAuthoredDefaults()
        {
            customizer.SetCustomizationEnabled(true);
            CollectionAssert.AreEqual(new[] { "steering" }, customizer.GetRegisteredControlIds());
            Assert.IsTrue(customizer.SelectControl("steering"));
            Assert.IsTrue(customizer.SetSelectedSize(new Vector2(900f, 10f)));
            Assert.AreEqual(new Vector2(320f, 48f), target.sizeDelta);
            Assert.IsTrue(customizer.SetSelectedPosition(new Vector2(200f, -75f)));
            Assert.IsTrue(customizer.SetSelectedOpacity(0.25f));
            customizer.SaveLayout();

            target.anchoredPosition = Vector2.zero;
            target.sizeDelta = new Vector2(80f, 80f);
            canvasGroup.alpha = 1f;

            Assert.IsTrue(customizer.LoadLayout());
            Assert.AreEqual(new Vector2(200f, -75f), target.anchoredPosition);
            Assert.AreEqual(new Vector2(320f, 48f), target.sizeDelta);
            Assert.AreEqual(0.25f, canvasGroup.alpha, 0.0001f);

            customizer.ResetLayout();
            Assert.AreEqual(new Vector2(24f, 32f), target.anchoredPosition);
            Assert.AreEqual(new Vector2(100f, 100f), target.sizeDelta);
            Assert.AreEqual(0.8f, canvasGroup.alpha, 0.0001f);
            Assert.IsFalse(PlayerPrefs.HasKey("HeavyHaulers.HudLayout." + profileId));
        }

        [Test]
        public void LayoutMutationsRequireCustomizationModeAndRejectNonFiniteValues()
        {
            Assert.IsFalse(customizer.SelectControl("steering"));
            customizer.SetCustomizationEnabled(true);
            Assert.IsTrue(customizer.SelectControl("steering"));
            Assert.IsFalse(customizer.SetSelectedPosition(
                new Vector2(float.NaN, 0f)));
            Assert.IsFalse(customizer.SetSelectedSize(
                new Vector2(100f, float.PositiveInfinity)));
            Assert.IsFalse(customizer.SetSelectedOpacity(float.NaN));
            Assert.AreEqual(new Vector2(100f, 100f), target.sizeDelta);
            Assert.AreEqual(new Vector2(24f, 32f), target.anchoredPosition);
            Assert.AreEqual(0.8f, canvasGroup.alpha, 0.0001f);
        }

        private static void SetPrivateField(object targetObject, string fieldName, object value)
        {
            FieldInfo field = targetObject.GetType().GetField(
                fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Missing field: " + fieldName);
            field.SetValue(targetObject, value);
        }
    }
}