#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static VR_Koni.Cutting.VectorMathHelperMethods;

namespace VR_Koni.Tests.WilpertGenerationTests
{
    [TestFixture]
    public class VectorMathHelperMethodsTests
    {
        [SetUp] // Runs before each test
        public void Setup()
        {
            vector2s = new List<Vector2>();
            vector2s.Add(new Vector2(0, 0));
            vector2s.Add(new Vector2(1, 0));
            vector2s.Add(new Vector2(0, 1));
            vector2s.Add(new Vector2(1, 1));
            vector2s.Add(new Vector2(2, 2));
            vector2s.Add(new Vector2(1, 2));
            vector2s.Add(new Vector2(0, 2));
            vector2s.Add(new Vector2(-2.07f, 2.04f));
            vector2s.Add(new Vector2(-5.97f, -3.83f));
            vector2s.Add(new Vector2(-4.17f, 9.57f));
            vector2s.Add(new Vector2(-1.10f, -3.94f));
            vector2s.Add(new Vector2(6.68f, -2.75f));
            vector2s.Add(new Vector2(-4.07f, -9.76f));
            vector2s.Add(new Vector2(-4.31f, -3.94f));
            vector2s.Add(new Vector2(-5.50f, 4.55f));
            vector2s.Add(new Vector2(0.41f, -9.83f));
            vector2s.Add(new Vector2(-3.80f, 3.14f));

            vector2sShuffled = new List<Vector2>(vector2s);
            vector2sShuffled.Shuffle(42); //Using seed to always have the same shuffled list after Setup
        }

        [TearDown] // Runs after each test
        public void Teardown()
        {
            vector2s.Clear();
        }

        private List<Vector2> vector2s;
        private List<Vector2> vector2sShuffled;

        [Test]
        public void TestIsCcw()
        {
            //Collinear
            Assert.AreEqual(0, IsCcw(new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0)));
            Assert.AreEqual(0, IsCcw(new Vector2(12.34f, 0), new Vector2(2.34f, 0), new Vector2(2.34f, 0)));
            Assert.AreEqual(0, IsCcw(new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 2)));
            Assert.AreEqual(0, IsCcw(new Vector2(0, 1), new Vector2(0, 0), new Vector2(0, 1)));
            Assert.AreEqual(0, IsCcw(new Vector2(1, 1), new Vector2(0, 1), new Vector2(2, 1)));
            //Clockwise
            Assert.AreEqual(1, IsCcw(new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1)));
            Assert.AreEqual(1, IsCcw(new Vector2(20, -10), new Vector2(100, -11), new Vector2(-3456.123123f, -12)));
            Assert.AreEqual(1, IsCcw(new Vector2(0, 1), new Vector2(-1.5f, 1.5f), new Vector2(2, 2)));
            //Counter-Clockwise
            Assert.AreEqual(2, IsCcw(new Vector2(-1.5f, -0.5f), new Vector2(-1.5f, 4), new Vector2(-6, 0.4f)));
            Assert.AreEqual(2, IsCcw(new Vector2(-1, -1), new Vector2(1, 1), new Vector2(-1, 1)));
            Assert.AreEqual(2, IsCcw(new Vector2(-1, 1), new Vector2(4.5f, -4), new Vector2(8, 4)));
        }

        [Test]
        public void TestGiftWrappingAlgorithm()
        {
            Assert.AreNotSame(vector2s, GiftwrappingAlgorithm(vector2s));
            Assert.LessOrEqual(GiftwrappingAlgorithm(vector2s).Count, vector2s.Count);
            Assert.AreEqual(6, GiftwrappingAlgorithm(vector2s).Count);
            Assert.AreEqual(new List<Vector2>
            {
                new(0.41f, -9.83f),
                new(-4.07f, -9.76f),
                new(-5.97f, -3.83f),
                new(-5.50f, 4.55f),
                new(-4.17f, 9.57f),
                new(6.68f, -2.75f)
            }, GiftwrappingAlgorithm(vector2s));
            Assert.AreEqual(null, GiftwrappingAlgorithm(new List<Vector2>()));
            Assert.AreEqual(null, GiftwrappingAlgorithm(new List<Vector2>
            {
                new(0, 1),
                new(5, 2)
            }));
        }

        [Test]
        public void TestSortCcw()
        {
            vector2s = SortCcw(vector2s);

            List<float> edges = new();
            for (int i = 0; i < vector2s.Count; i++)
            {
                int j = (i + 1) % vector2s.Count;
                edges.Add((vector2s[j].x - vector2s[i].x) * (vector2s[j].y - vector2s[i].y));
            }

            float sumOfEdges = edges.Sum();
            Assert.LessOrEqual(sumOfEdges, 0); //this checks for Ccw

            vector2s = SortCcw(vector2s);

            edges = new List<float>();
            for (int i = 0; i < vector2s.Count; i++)
            {
                int j = (i + 1) % vector2s.Count;
                edges.Add((vector2s[j].x - vector2s[i].x) * (vector2s[j].y - vector2s[i].y));
            }

            sumOfEdges = edges.Sum();
            Assert.LessOrEqual(sumOfEdges, 0);
            //Both lists should be the same because their elements were the same, just different order
            Assert.AreEqual(SortCcw(vector2s), SortCcw(vector2sShuffled));
        }

        [Test]
        public void TestIsConvex()
        {
            Assert.False(IsConvex(vector2s));
            Assert.False(IsConvex(vector2sShuffled));
            Assert.False(IsConvex(new List<Vector2>
            {
                new(0, 1)
            }));
            Assert.False(IsConvex(new List<Vector2>()));
            Assert.False(IsConvex(new List<Vector2>
            {
                new(0, 1),
                new(1, 1)
            }));
            Assert.True(IsConvex(new List<Vector2>
            {
                new(0, 0),
                new(1, 1),
                new(1, 0)
            }));
            Assert.False(IsConvex(new List<Vector2>
            {
                new(-6.22f, -2.01f),
                new(-6.84f, 2.87f),
                new(-3.6f, 4.39f),
                new(-6, 2.23f)
            }));
            Assert.True(IsConvex(new List<Vector2>
            {
                new(-6.22f, -2.01f),
                new(-6.84f, 2.87f),
                new(-3.6f, 4.39f),
                new(-4.44f, 1.11f)
            }));
            Assert.True(IsConvex(new List<Vector2>
            {
                new(0, 0),
                new(0.5f, 0.5f),
                new(1, 1)
            }));
            Assert.True(IsConvex(new List<Vector2>
            {
                new(0, 0),
                new(0, 0),
                new(0, 0)
            }));
        }

        [Test]
        public void TestCrossProduct()
        {
            Assert.AreEqual(0, CrossProduct(new Vector2(0, 0), new Vector2(1, 1), new Vector2(2, 2)));
            Assert.AreEqual(0, CrossProduct(new Vector2(0, 0), new Vector2(-2, -2), new Vector2(2, 2)));
            Assert.AreEqual(-2, CrossProduct(new Vector2(0, 0), new Vector2(-1, 1), new Vector2(1, 1)));
            Assert.AreEqual(141, CrossProduct(new Vector2(0, 0), new Vector2(5, 9), new Vector2(-14, 3)));
            Assert.AreEqual(-2934, CrossProduct(new Vector2(0, 0), new Vector2(100, -1231), new Vector2(-14, 143)));
            Assert.AreEqual(62.742f,
                            CrossProduct(new Vector2(0, 0), new Vector2(4.5f, -1.2f), new Vector2(-1.34f, 14.3f)));
        }

        [Test]
        public void TestCompareByYCoordinate()
        {
            Assert.AreEqual(0, CompareByYCoordinate(new Vector2(0, 0), new Vector2(1, 0)));
            Assert.AreEqual(0, CompareByYCoordinate(new Vector2(123, -12.45f), new Vector2(1, -12.45f)));
            Assert.AreEqual(0, CompareByYCoordinate(new Vector2(0, 0), new Vector2(1, 0)));
            Assert.AreEqual(-1, CompareByYCoordinate(new Vector2(0, -34), new Vector2(1, 0)));
            Assert.AreEqual(-1, CompareByYCoordinate(new Vector2(0, 0), new Vector2(0, 3)));
            Assert.AreEqual(1, CompareByYCoordinate(new Vector2(0, 1), new Vector2(1, 0)));
            Assert.AreEqual(1, CompareByYCoordinate(new Vector2(0, 345345), new Vector2(1, -12123)));
        }

        [Test]
        public void TestUVToPixel()
        {
            Assert.AreEqual((0, 0), UVToPixel(new Vector2(1, 1), 1, 1));
            Assert.AreEqual((0, 0), UVToPixel(new Vector2(0, 0), 1, 1));
            Assert.AreEqual((4, 7), UVToPixel(new Vector2(0.5f, 0.8f), 10, 10));
            Assert.AreEqual((4, 15), UVToPixel(new Vector2(0.5f, 0.8f), 10, 20));
            Assert.AreEqual((2, 15), UVToPixel(new Vector2(0.25f, 0.8f), 10, 20));
            Assert.AreEqual((3, 15), UVToPixel(new Vector2(0.3f, 0.8f), 10, 20));
        }

        [Test]
        public void TestCouldFormTriangle()
        {
            Assert.Throws<NullReferenceException>(() => CouldFormTriangle(null));
            Assert.False(CouldFormTriangle(new List<Vector2>()));
            Assert.False(CouldFormTriangle(new List<Vector2>
            {
                new(0, 1),
                new(1, 0)
            }));
            Assert.True(CouldFormTriangle(vector2s));
            Assert.True(CouldFormTriangle(vector2sShuffled));
        }

        [Test]
        public void TestTriangleArea()
        {
            Assert.AreEqual(0, TriangleArea(new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0)));
            Assert.AreEqual(0, TriangleArea(new Vector2(1, 1), new Vector2(2, 2), new Vector2(0, 0)));
            Assert.AreEqual(38, TriangleArea(new Vector2(12, 14), new Vector2(-2, 4), new Vector2(0, 0)));
            Assert.That(22.75f,
                        Is.EqualTo(TriangleArea(new Vector2(-6, -2), new Vector2(-2.5f, 4.3f), new Vector2(4, 3)))
                          .Within(0.001));
            Assert.That(15.4f,
                        Is.EqualTo(TriangleArea(new Vector2(6, 2), new Vector2(-2.5f, 4.3f), new Vector2(0, 0)))
                          .Within(0.001));
        }

        [Test]
        public void TestReverseTriangleOrder()
        {
            List<int> triangles = new()
            {
                1,
                4,
                6,
                8,
                1,
                2,
                5,
                7,
                1,
                6,
                8,
                1
            };
            List<int> trianglesReversed = new()
            {
                6,
                4,
                1,
                2,
                1,
                8,
                1,
                7,
                5,
                1,
                8,
                6
            };
            List<int> trianglesWrong = new()
            {
                1,
                4,
                6,
                8,
                1,
                2,
                5,
                7,
                1,
                6,
                8
            };
            List<int> triangle = new()
            {
                1,
                4,
                6
            };
            List<int> triangleReversed = new()
            {
                6,
                4,
                1
            };

            Assert.AreEqual(trianglesReversed, ConvertToCwOrder(triangles));
            Assert.AreEqual(triangles, ConvertToCwOrder(trianglesReversed));
            Assert.AreNotEqual(triangles, trianglesReversed);
            Assert.Throws<ArgumentException>(() => ConvertToCwOrder(trianglesWrong));
            Assert.AreEqual(new List<int>(), ConvertToCwOrder(new List<int>()));
            Assert.AreEqual(triangle, ConvertToCwOrder(triangleReversed));
        }

        [Test]
        public void TestIsOnLine()
        {
            Assert.True(IsOnSegment2D(new Vector2(0,0), new Vector2(1,0), new Vector2(0.5f,0)));
            Assert.True(IsOnSegment2D(new Vector2(1,1), new Vector2(2,1), new Vector2(1,1)));
            Assert.True(IsOnSegment2D(new Vector2(-1,1), new Vector2(2,1), new Vector2(2,1)));
            Assert.True(IsOnSegment2D(new Vector2(0,0), new Vector2(10,10), new Vector2(5,5)));
            Assert.False(IsOnSegment2D(new Vector2(1,1), new Vector2(2,1), new Vector2(1,2)));
            Assert.False(IsOnSegment2D(new Vector2(0,0), new Vector2(10,10), new Vector2(5,5.5f)));
            Assert.False(IsOnSegment2D(new Vector2(-4,0), new Vector2(10,10), new Vector2(5,5.5f)));
        }

        [Test]
        public void TestIsPointInsideTriangle()
        {
            List<Vector2> triangle = new List<Vector2>()
            {
                new Vector2(10, 0),
                new Vector2(0, 10),
                new Vector2(-5, 4.3f)
            };

            List<Vector2> pointsInside = new List<Vector2>()
            {

                new Vector2(10, 0),
                new Vector2(0, 10),
                new Vector2(-5, 4.3f),
                new Vector2(3, 3),
                new Vector2(-1, 4.3f),
                new Vector2(-0.1f, 3.8f),
                new Vector2(8, 1)
            };

            List<Vector2> pointsOutside = new List<Vector2>()
            {
                new Vector2(11, 0),
                new Vector2(-1, 10),
                new Vector2(-5, 4.4f),
                new Vector2(0, 0),
                new Vector2(-12124, 2.545f),
                new Vector2(8, 3),
                new Vector2(8, 0.25f)
            };
            foreach (Vector2 point in pointsInside)
            {
                Assert.True(IsPointInsideTriangle(point, triangle[0], triangle[1], triangle[2]));
            }
            foreach (Vector2 point in pointsOutside)
            {
                Assert.False(IsPointInsideTriangle(point, triangle[0], triangle[1], triangle[2]));
            }
            Assert.True(IsPointInsideTriangle(new Vector2(3,3), new Vector2(3,3), new Vector2(3,3), new Vector2(3,3)));
            Assert.True(IsPointInsideTriangle(new Vector2(4,4.5f), new Vector2(4,4), new Vector2(4,5), new Vector2(4,4)));
            Assert.False(IsPointInsideTriangle(new Vector2(3,3.01f), new Vector2(3,3), new Vector2(3,3), new Vector2(3,3)));
        }

        [Test]
        public void TestIsMultipleOfThree()
        {
            Assert.True(IsMultipleOfThree(3));
            Assert.True(IsMultipleOfThree(-3));
            Assert.True(IsMultipleOfThree(0));
            Assert.True(IsMultipleOfThree(297));
            Assert.True(IsMultipleOfThree(-333));
            Assert.False(IsMultipleOfThree(1));
            Assert.False(IsMultipleOfThree(4));
            Assert.False(IsMultipleOfThree(-2));
            Assert.False(IsMultipleOfThree(-11));
        }

        [Test]
        public void TestCalcIntersectionPoint()
        {
            Vector2 intersectionPoint;

            Vector2 a = new Vector2(-4, 6.6f);
            Vector2 b = new Vector2(4.9f, 0.76f);
            Vector2 c = new Vector2(-5.7f, -7.5f);
            Vector2 d = new Vector2(-8.5f, 3.9f);
            Vector2 e = new Vector2(-7.3f, -6.8f);
            Vector2 f = new Vector2(4.8f, 2.9f);
            Vector2 g = new Vector2(-4, 6);
            Vector2 h = new Vector2(-4, 5);
            
            Assert.True(CalcIntersectionPoint2D(new Vector2(-1,-1), new Vector2(1,1), new Vector2(0,1), new Vector2(0,-1), out intersectionPoint));
            Assert.AreEqual(intersectionPoint, new Vector2(0,0));
            
            Assert.False(CalcIntersectionPoint2D(a,b,g,h,out intersectionPoint));
            Assert.AreEqual(intersectionPoint, new Vector2(0,0));
            
            Assert.True(CalcIntersectionPoint2D(d,c,e,f,out intersectionPoint));
            Assert.That(intersectionPoint.x, Is.EqualTo(-6.106856450636f).Within(0.01));
            Assert.That(intersectionPoint.y, Is.EqualTo(-5.8434130224107f).Within(0.01f));
            
            Assert.True(CalcIntersectionPoint2D(a,b,e,f,out intersectionPoint));
            Assert.That(intersectionPoint.x, Is.EqualTo(3.3770781048957f).Within(0.01));
            Assert.That(intersectionPoint.y, Is.EqualTo(1.7593105468999f).Within(0.01f));
            
            Assert.False(CalcIntersectionPoint2D(a,b,a,b,out intersectionPoint));
            Assert.AreEqual(intersectionPoint, new Vector2(0,0));
            
            Assert.False(CalcIntersectionPoint2D(new Vector2(0,0),new Vector2(0,3),new Vector2(0,-1),new Vector2(0,2),out intersectionPoint));
            Assert.AreEqual(intersectionPoint, new Vector2(0,0));
            
            Assert.False(CalcIntersectionPoint2D(new Vector2(0,0),new Vector2(0,3),new Vector2(0,-1),new Vector2(0,3.4f),out intersectionPoint));
            Assert.AreEqual(intersectionPoint, new Vector2(0,0));
            
            Assert.False(CalcIntersectionPoint2D(new Vector2(0,0),new Vector2(0,1),new Vector2(0,0),new Vector2(1,0), out intersectionPoint));
            Assert.AreEqual(intersectionPoint, new Vector2(0,0));
        }

        [Test]
        public void TestFindClosestUVIndex()
        {
            Assert.AreEqual(0, FindClosestUVIndex(new Vector2(0, 0.2f), vector2s, 100));
            Assert.AreEqual(-1, FindClosestUVIndex(new Vector2(3, 3), vector2s, 0.01f));
            Assert.AreEqual(12, FindClosestUVIndex(new Vector2(-10, -10), vector2s, 6));
            Assert.AreEqual(-1, FindClosestUVIndex(new Vector2(-10, -10), vector2s, 5));
            Assert.AreEqual(8, FindClosestUVIndex(new Vector2(-6, -3), vector2s, 100));
            Assert.AreEqual(4, FindClosestUVIndex(new Vector2(2, 2), vector2s, 100));
            Assert.AreEqual(0, FindClosestUVIndex(new Vector2(0, 0), vector2s, 0.001f));
            Assert.AreEqual(1, FindClosestUVIndex(new Vector2(0.51f, 0), vector2s, 100));
            Assert.AreEqual(2, FindClosestUVIndex(new Vector2(0f, 0.51f), vector2s, 100));
        }

        [Test]
        public void TestGenerateVertex()
        {
            //Not the greatest test cases ever, but coming up with the expected values is really hard
            Vector2 uvPosition = new Vector2(0.5f, 0.5f);
            Vector2 uvp1 = new Vector2(0,0);
            Vector2 uvp2 = new Vector2(1,1);
            Vector3 vertex1 = new Vector3(0,0,0);
            Vector3 vertex2 = new Vector3(10,10,10);
            Vector3 normal1 = new Vector3(3,3,3).normalized;
            Vector3 normal2 = new Vector3(6,6,6).normalized;
            
            (Vector3 vertex, Vector3 normal) = GenerateVertex(uvPosition, uvp1, uvp2, vertex1, vertex2, normal1, normal2);
            Assert.AreEqual(new Vector3(5,5,5), vertex);
            Assert.AreEqual(new Vector3(4.5f,4.5f,4.5f).normalized, normal);
            
            uvPosition = new Vector2(0, 0);
            uvp1 = new Vector2(0,0);
            uvp2 = new Vector2(1,1);
            vertex1 = new Vector3(0,0,0);
            vertex2 = new Vector3(10,10,10);
            normal1 = new Vector3(3,3,3).normalized;
            normal2 = new Vector3(6,6,6).normalized;
            
            (vertex, normal) = GenerateVertex(uvPosition, uvp1, uvp2, vertex1, vertex2, normal1, normal2);
            Assert.AreEqual(new Vector3(0,0,0), vertex);
            float normalizedX = new Vector3(3, 3, 3).normalized.x;
            Assert.That(normal.x, Is.EqualTo(normalizedX).Within(0.0001f));
            Assert.That(normal.y, Is.EqualTo(normalizedX).Within(0.0001f));
            Assert.That(normal.z, Is.EqualTo(normalizedX).Within(0.0001f));
            
            uvPosition = new Vector2(1, 1);
            uvp1 = new Vector2(0,0);
            uvp2 = new Vector2(1,1);
            vertex1 = new Vector3(0,0,0);
            vertex2 = new Vector3(10,10,10);
            normal1 = new Vector3(3,3,3).normalized;
            normal2 = new Vector3(6,6,6).normalized;
            
            (vertex, normal) = GenerateVertex(uvPosition, uvp1, uvp2, vertex1, vertex2, normal1, normal2);
            Assert.AreEqual(new Vector3(10,10,10), vertex);
            normalizedX = new Vector3(6, 6, 6).normalized.x;
            Assert.That(normal.x, Is.EqualTo(normalizedX).Within(0.0001f));
            Assert.That(normal.y, Is.EqualTo(normalizedX).Within(0.0001f));
            Assert.That(normal.z, Is.EqualTo(normalizedX).Within(0.0001f));
            
            
            uvPosition = new Vector2(0.75f, 0.75f);
            uvp1 = new Vector2(0.5f,0.5f);
            uvp2 = new Vector2(1,1);
            vertex1 = new Vector3(5,5,5);
            vertex2 = new Vector3(10,10,10);
            normal1 = new Vector3(4,4,4).normalized;
            normal2 = new Vector3(6,6,6).normalized;
            
            (vertex, normal) = GenerateVertex(uvPosition, uvp1, uvp2, vertex1, vertex2, normal1, normal2);
            Assert.AreEqual(new Vector3(7.5f,7.5f,7.5f), vertex);
            normalizedX = new Vector3(5, 5, 5).normalized.x;
            Assert.That(normal.x, Is.EqualTo(normalizedX).Within(0.0001f));
            Assert.That(normal.y, Is.EqualTo(normalizedX).Within(0.0001f));
            Assert.That(normal.z, Is.EqualTo(normalizedX).Within(0.0001f));
        }

        [Test]
        public void TestAverageDistanceElementwise()
        {
            Assert.AreEqual(1, AverageDistanceElementwise(new List<Vector3>()
            {
                new Vector3(1,0,0),
                new Vector3(1,0,0),
                new Vector3(1,0,0),
                new Vector3(1,0,0),
            }, new List<Vector3>()
            {
                
                new Vector3(0,0,0),
                new Vector3(0,0,0),
                new Vector3(0,0,0),
                new Vector3(0,0,0),
            }));
            Assert.AreEqual(0, AverageDistanceElementwise(new List<Vector3>()
            {
                new Vector3(0,0,0),
                new Vector3(0,0,0),
                new Vector3(0,0,0),
                new Vector3(0,0,0),
            }, new List<Vector3>()
            {
                
                new Vector3(0,0,0),
                new Vector3(0,0,0),
                new Vector3(0,0,0),
                new Vector3(0,0,0),
            }));
            Assert.AreEqual(1, AverageDistanceElementwise(new List<Vector3>()
            {
                new Vector3(-1,0,0),
                new Vector3(-1,0,0),
                new Vector3(-1,0,0),
                new Vector3(0,0,-1)
            }, new List<Vector3>()
            {
                
                new Vector3(0,0,0),
                new Vector3(0,0,0),
                new Vector3(0,0,0),
                new Vector3(0,0,0),
            }));
            Assert.AreEqual(3, AverageDistanceElementwise(new List<Vector3>()
            {
                new Vector3(0,0.5f,0),
                new Vector3(1,0,0),
                new Vector3(0,-5,0),
                new Vector3(0,0,-3),
            }, new List<Vector3>()
            {
                
                new Vector3(0,0,0),
                new Vector3(1,3,0),
                new Vector3(0,-2,0),
                new Vector3(0,-5.5f,-3),
            }));
            ArgumentException exception = Assert.Throws<ArgumentException>(() => AverageDistanceElementwise(new List<Vector3>()
            {
                new Vector3(0, 0, 0)
            }, new List<Vector3>()
            {
                new Vector3(1, 4, 5),
                new Vector3(5, 6, 7)
            }));
            Assert.AreEqual(exception.Message, "Both Lists have to be of the same size!");
        }

        [Test]
        public void TestPolygonIntersectsItself()
        {
            Assert.False(PolygonIntersectsItself(new List<Vector2>
            {
                new Vector2(0,0),
                new Vector2(0,0),
                new Vector2(0,0)
            }));
            Assert.False(PolygonIntersectsItself(new List<Vector2>
            {
                new Vector2(0,0),
                new Vector2(0,2),
                new Vector2(0,0)
            }));
            Assert.False(PolygonIntersectsItself(new List<Vector2>
            {
                new Vector2(0,0),
                new Vector2(0,2),
                new Vector2(2,0),
                new Vector2(1,1)
            }));
            Assert.False(PolygonIntersectsItself(new List<Vector2>
            {
                new Vector2(-2,0),
                new Vector2(-4,-2),
                new Vector2(-4,2)
            }));
            Assert.True(PolygonIntersectsItself(new List<Vector2>
            {
                new Vector2(5,0),
                new Vector2(5,3),
                new Vector2(7,2),
                new Vector2(4,2),
                new Vector2(6,1)
            }));
            Assert.True(PolygonIntersectsItself(new List<Vector2>
            {
                new Vector2(2,-2),
                new Vector2(0,-6),
                new Vector2(-2,-6),
                new Vector2(-1,-5.5f),
                new Vector2(-2,-7),
                new Vector2(-3,-6),
                new Vector2(-2,-2)
            }));
        }

        [Test]
        public void TestPolygonIntersectsItselfWithParameters()
        {
            Assert.False(PolygonIntersectsItself(new List<Vector2>
            {
                new(0, 0),
                new(0, 0),
                new(0, 0)
            }, out List<Vector2> intersectionPoints, out List<(int, int)> indicesOfIntersectingEdges));
            Assert.AreEqual(0, intersectionPoints.Count);
            Assert.AreEqual(0, indicesOfIntersectingEdges.Count);

            Assert.False(PolygonIntersectsItself(new List<Vector2>
            {
                new(0, 0),
                new(0, 2),
                new(0, 0)
            }, out intersectionPoints, out indicesOfIntersectingEdges));
            Assert.AreEqual(0, intersectionPoints.Count);
            Assert.AreEqual(0, indicesOfIntersectingEdges.Count);

            Assert.False(PolygonIntersectsItself(new List<Vector2>
            {
                new(0, 0),
                new(0, 2),
                new(2, 0),
                new(1, 1)
            }, out intersectionPoints, out indicesOfIntersectingEdges));
            Assert.AreEqual(0, intersectionPoints.Count);
            Assert.AreEqual(0, indicesOfIntersectingEdges.Count);

            Assert.False(PolygonIntersectsItself(new List<Vector2>
            {
                new(-2, 0),
                new(-4, -2),
                new(-4, 2)
            }, out intersectionPoints, out indicesOfIntersectingEdges));
            Assert.AreEqual(0, intersectionPoints.Count);
            Assert.AreEqual(0, indicesOfIntersectingEdges.Count);

            Assert.True(PolygonIntersectsItself(new List<Vector2>
            {
                new(5, 0),
                new(5, 3),
                new(7, 2),
                new(4, 2),
                new(6, 1)
            }, out intersectionPoints, out indicesOfIntersectingEdges));
            Assert.AreEqual(2, intersectionPoints.Count);
            Assert.AreEqual(2, indicesOfIntersectingEdges.Count);
            Assert.AreEqual((0, 2), indicesOfIntersectingEdges[0]);
            Assert.AreEqual(new Vector2(5, 2), intersectionPoints[0]);
            Assert.AreEqual((0, 3), indicesOfIntersectingEdges[1]);
            Assert.AreEqual(new Vector2(5, 1.5f), intersectionPoints[1]);

            Assert.True(PolygonIntersectsItself(new List<Vector2>
            {
                new(2, -2),
                new(0, -6),
                new(-2, -6),
                new(-1, -5.5f),
                new(-2, -7),
                new(-3, -6),
                new(-2, -2)
            }, out intersectionPoints, out indicesOfIntersectingEdges));
            Assert.AreEqual(1, intersectionPoints.Count);
            Assert.AreEqual(1, indicesOfIntersectingEdges.Count);
            Assert.AreEqual((1, 3), indicesOfIntersectingEdges[0]);
        }

        [Test]
        public void TestIntersectsTriangle3D()
        {
            Vector3 intersectionPoint;
            Assert.True(IntersectsTriangle3D(new Vector3(0,0,0), new Vector3(0,0,1),new Vector3(-1,-1,0.5f),new Vector3(1,-1,0.5f),new Vector3(0,1,0.5f), out intersectionPoint));
            Assert.True(intersectionPoint == new Vector3(0,0,0.5f));
            
            Assert.True(IntersectsTriangle3D(new Vector3(0,-1,0), new Vector3(0,-1,1),new Vector3(-1,-1,0.5f),new Vector3(1,-1,0.5f),new Vector3(0,1,0.5f), out intersectionPoint));
            Assert.True(intersectionPoint == new Vector3(0,-1,0.5f));
            
            Assert.True(IntersectsTriangle3D(new Vector3(0,-0.2f,0), new Vector3(0,0,1),new Vector3(-1,-1,0.5f),new Vector3(1,-1,0.5f),new Vector3(0,1,0.5f), out intersectionPoint));
            Assert.True(intersectionPoint == new Vector3(0,-0.1f,0.5f));
            
            Assert.False(IntersectsTriangle3D(new Vector3(0,0,0), new Vector3(0,0,-1),new Vector3(-1,-1,0.5f),new Vector3(1,-1,0.5f),new Vector3(0,1,0.5f), out intersectionPoint));
            Assert.True(intersectionPoint == new Vector3(0,0,0));
            
            Assert.False(IntersectsTriangle3D(new Vector3(0,-1,0), new Vector3(0,-1.1f,1),new Vector3(-1,-1,0.5f),new Vector3(1,-1,0.5f),new Vector3(0,1,0.5f), out intersectionPoint));
            Assert.True(intersectionPoint == new Vector3(0,0,0));
            
            
            Assert.False(IntersectsTriangle3D(new Vector3(0,0,0), new Vector3(0,1,0),new Vector3(-1,0,0),new Vector3(1,0,0),new Vector3(0,1,0), out intersectionPoint));
            Assert.True(intersectionPoint == new Vector3(0,0,0));
        }

        [Test]
        public void TestCalculateLineLineIntersection()
        {
            Vector3 outPoint1, outPoint2;
            CalculateLineLineIntersection(new Vector3(0, 0, 0), new Vector3(0, 0, 10), new Vector3(0, -5, 5),
                                          new Vector3(0, 5, 5), out outPoint1, out outPoint2);
            Assert.LessOrEqual(Vector3.Distance(outPoint1, outPoint2), 0.0001f);
            Assert.True(outPoint1==new Vector3(0,0,5));
            
            CalculateLineLineIntersection(new Vector3(0, 0, 0), new Vector3(0, 0, 10), new Vector3(5, -5, 5),
                                          new Vector3(5, 5, 5), out outPoint1, out outPoint2);
            Assert.LessOrEqual(Vector3.Distance(outPoint1, outPoint2), 5.1f);
            Assert.GreaterOrEqual(Vector3.Distance(outPoint1, outPoint2), 4.9f);
            Assert.True(outPoint1==new Vector3(0,0,5));
            
            CalculateLineLineIntersection(new Vector3(0, 0, 3), new Vector3(0, 0, 10), new Vector3(0, 5, 0), new Vector3(0, 0, 10), out outPoint1, out outPoint2);
            Assert.LessOrEqual(Vector3.Distance(outPoint1, outPoint2), 0.000001f);
            Assert.True(outPoint1==outPoint2);
            
            CalculateLineLineIntersection(new Vector3(0, 0, 0), new Vector3(0, 0, 0), new Vector3(0, 0, 2), new Vector3(0, 0, 2), out outPoint1, out outPoint2);
            Assert.True(outPoint1==new Vector3(0,0,0) && outPoint2==outPoint1);
            
            CalculateLineLineIntersection(new Vector3(0, 0, 0), new Vector3(1, 0, 1), new Vector3(0, -2, 0), new Vector3(0, -2, 1), out outPoint1, out outPoint2);
            Assert.LessOrEqual(Vector3.Distance(outPoint1, outPoint2), 2.1f);
            Assert.GreaterOrEqual(Vector3.Distance(outPoint1, outPoint2), 1.9f);
            Assert.True(outPoint1==new Vector3(0,0,0));
            Assert.True(outPoint2==new Vector3(0,-2,0));
            
            
            CalculateLineLineIntersection(new Vector3(5, 5, 5), new Vector3(5, 5, 5), new Vector3(8, 8, 8), new Vector3(8, 8, 8), out outPoint1, out outPoint2);
            Assert.True(outPoint1==new Vector3(0,0,0) && outPoint2==outPoint1);
            
        }

        [Test]
        public void TestCalculatePlaneNormal()
        {
            Assert.AreEqual(new Vector3(-1,0,0), CalculatePlaneNormal(new Vector3(0,0,0), new Vector3(0,0,1), new Vector3(0,1,0)));
            Assert.AreEqual(new Vector3(-1,0,0), CalculatePlaneNormal(new Vector3(0,0,0), new Vector3(0,0,0.5f), new Vector3(0,10,0)));
            Assert.AreEqual(new Vector3(1,0,0), CalculatePlaneNormal(new Vector3(0,0,0), new Vector3(0,0,0.5f), new Vector3(0,-10,0)));
            Assert.AreEqual(new Vector3(0,0,0), CalculatePlaneNormal(new Vector3(0,0,0), new Vector3(0,0,0), new Vector3(0,0,0)));
        }

        [Test]
        public void TestArePointsOnSameSideOfPlane()
        {
            List<Vector3> plane = new List<Vector3>()
                {
                    new Vector3(0,0,0), 
                    new Vector3(0,0,1), 
                    new Vector3(0,1,0)};
            Assert.AreEqual(true, ArePointsOnSameSideOfPlane(new List<Vector3>()
            {
                new Vector3(10,0,0),
                new Vector3(8,0,0),
                new Vector3(11,0,0),
                new Vector3(0.1f,0,0)
            }, plane));
            Assert.AreEqual(false, ArePointsOnSameSideOfPlane(new List<Vector3>()
            {
                new Vector3(10,0,0),
                new Vector3(-8,0,0),
                new Vector3(11,0,0),
                new Vector3(0.1f,0,0)
            }, plane));
            Assert.AreEqual(false, ArePointsOnSameSideOfPlane(new List<Vector3>()
            {
                new Vector3(10,0,0),
                new Vector3(8,0,0),
                new Vector3(11,0,0),
                new Vector3(-0.1f,0,0)
            }, plane));
            Assert.AreEqual(true, ArePointsOnSameSideOfPlane(new List<Vector3>()
            {
                new Vector3(-10,0,0),
                new Vector3(-8,0,0),
                new Vector3(-11,0,0),
                new Vector3(-0.1f,0,0)
            }, plane));
        }

        [Test]
        public void TestGetSideOfPlane()
        {
            List<Vector3> plane = new List<Vector3>()
            {
                new Vector3(0,0,0), 
                new Vector3(0,0,1), 
                new Vector3(0,1,0)};
            Vector3 planePoint = plane[0];
            Vector3 planeNormal = CalculatePlaneNormal(plane[0],plane[1],plane[2]);
            
            Assert.AreEqual(-1, GetSideOfPlane(planePoint,planeNormal, new Vector3(10,0,0)));
            Assert.AreEqual(-1, GetSideOfPlane(planePoint,planeNormal, new Vector3(3,0,0)));
            Assert.AreEqual(-1, GetSideOfPlane(planePoint,planeNormal, new Vector3(0.01f,0,0)));
            Assert.AreEqual(1, GetSideOfPlane(planePoint,planeNormal, new Vector3(-10,0,0)));
            Assert.AreEqual(1, GetSideOfPlane(planePoint,planeNormal, new Vector3(-3,0,0)));
            Assert.AreEqual(1, GetSideOfPlane(planePoint,planeNormal, new Vector3(-0.01f,123,0)));
            Assert.AreEqual(0, GetSideOfPlane(planePoint,planeNormal, new Vector3(0,0,0)));
        }
    }
}
#endif
