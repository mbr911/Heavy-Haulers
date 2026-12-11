using System;
using HeavyHaulers.World;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HeavyHaulers.Tests
{
    public sealed class RoadJunctionTests
    {
        [Test]
        public void FourApproachJunctionGeneratesUpwardFacingCollisionMesh()
        {
            GameObject go = new GameObject("FourWayJunction");
            RoadJunction junction = go.AddComponent<RoadJunction>();
            SetField(junction, "junctionId", "four-way");
            SetField(junction, "approaches", new[]
            {
                Approach(new Vector3(0f, 0f, 6f), Vector3.forward),
                Approach(new Vector3(6f, 0f, 0f), Vector3.right),
                Approach(new Vector3(0f, 0f, -6f), Vector3.back),
                Approach(new Vector3(-6f, 0f, 0f), Vector3.left)
            });

            Mesh mesh = junction.GenerateMesh();
            Assert.That(mesh.vertexCount, Is.GreaterThanOrEqualTo(5));
            Assert.That(mesh.triangles.Length, Is.GreaterThan(0));
            Assert.That(mesh.normals[0].y, Is.GreaterThan(0.9f));

            junction.AssignGeneratedMesh(mesh);
            Assert.That(go.GetComponent<MeshCollider>().sharedMesh, Is.SameAs(mesh));

            Object.DestroyImmediate(go);
        }

        private static RoadJunctionApproach Approach(Vector3 position, Vector3 direction)
        {
            return new RoadJunctionApproach
            {
                localPosition = position,
                outwardDirection = direction,
                widthMetres = 7f
            };
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Missing serialized field {fieldName}.");
            field.SetValue(target, value);
        }
    }
}
