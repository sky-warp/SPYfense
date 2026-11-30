using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Editor.Tests
{
    public sealed class TileAdjacencyTests
    {
        private const string AdjacencyTypeName = "_Project.Code.App.Game.Spies.Pathfinding.TileAdjacency";

        [Test]
        public void AreAdjacent_ReturnsTrueForTouchingEdgesWithSharedSpan()
        {
            bool adjacent = AreAdjacent(new Rect(0f, 0f, 100f, 100f), new Rect(100f, 20f, 50f, 50f), 1f);

            Assert.That(adjacent, Is.True);
        }

        [Test]
        public void AreAdjacent_ReturnsFalseForCornerContact()
        {
            bool adjacent = AreAdjacent(new Rect(0f, 0f, 100f, 100f), new Rect(100f, 100f, 50f, 50f), 1f);

            Assert.That(adjacent, Is.False);
        }

        [Test]
        public void AreAdjacent_ReturnsFalseForOverlappingTiles()
        {
            bool adjacent = AreAdjacent(new Rect(0f, 0f, 100f, 100f), new Rect(50f, 0f, 100f, 100f), 1f);

            Assert.That(adjacent, Is.False);
        }

        private static bool AreAdjacent(Rect first, Rect second, float tolerance)
        {
            Type adjacencyType = null;
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                adjacencyType = assembly.GetType(AdjacencyTypeName, false);
                if (adjacencyType != null)
                    break;
            }

            Assert.That(adjacencyType, Is.Not.Null, "Tile adjacency should be implemented in the runtime assembly.");
            MethodInfo method = adjacencyType.GetMethod("AreAdjacent", BindingFlags.Public | BindingFlags.Static);
            Assert.That(method, Is.Not.Null, "Tile adjacency should expose AreAdjacent.");

            return (bool)method.Invoke(null, new object[] { first, second, tolerance });
        }
    }
}
