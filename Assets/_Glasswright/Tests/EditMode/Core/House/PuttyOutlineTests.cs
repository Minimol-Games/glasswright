using System.Collections.Generic;
using Glasswright.Core.House;
using Glasswright.Core.Windows;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.House
{
    /// <summary>C10 · o contorno do caixilho e a faca sobre ele (HTML: H.pCen, H.pNrm, n.GWmFaca e o n.fx da massa).</summary>
    public sealed class PuttyOutlineTests
    {
        // Um quadrado de 1 m, do alto à esquerda, no sentido do relógio (como a silhueta de um retângulo do HTML).
        private static readonly List<double2> Square = new List<double2>
        {
            new double2(0, 1), new double2(1, 1), new double2(1, 0), new double2(0, 0),
        };

        private static PuttyOutline Outline() => new PuttyOutline(Square, new double2(0.5, 0.5));

        private static void Same(double2 expected, double2 actual, double tolerance = 1e-9)
        {
            Assert.AreEqual(expected.x, actual.x, tolerance);
            Assert.AreEqual(expected.y, actual.y, tolerance);
        }

        [Test]
        public void Points_AreEvenlySpacedFromTheFirstCorner()
        {
            var o = Outline();
            Same(new double2(0, 1), o.Point(0));
            Same(new double2(0.5, 1), o.Point(48));
            Same(new double2(1, 1), o.Point(96));
            Same(new double2(0, 0.5), o.Point(336));
            Same(o.Point(48), o.PointAt(3.125), 1e-9);
            Same(o.Point(336), o.PointAt(-0.125), 1e-9);
        }

        [Test]
        public void Of_TheOpening_IsInsetFromTheFrame()
        {
            var layout = new InstallLayout(new WindowShape(600, 480, "retangulo", 0), new double2(-0.55, 1.05));
            var pixels = new[] { new double2(0, 0), new double2(600, 0), new double2(600, 480), new double2(0, 480) };
            var o = PuttyOutline.Of(pixels, new double2(600, 480), layout);
            Same(new double2(-0.55 - 0.42, 1.07 + 0.67), o.PointAt(0));
            Same(new double2(-0.55 + 0.42, 1.07), o.PointAt(0.5), 1e-6);
        }

        [Test]
        public void Tangent_FollowsTheSide_AndRoundsTheCorner()
        {
            var o = Outline();
            Same(new double2(1, 0), o.Tangent(48));
            Same(new double2(0, -1), o.Normal(48)); // HTML: nrm = [ty, −tx]
            var r = math.sqrt(0.5);
            Same(new double2(r, -r), o.Tangent(96));
        }

        [Test]
        public void KnifeAngle_AtRest_PointsTheHandleOutward()
        {
            var o = Outline();
            Assert.AreEqual(0, o.KnifeAngle(0.125, 1, 0), 1e-9, "no alto, o cabo para cima");
            Assert.AreEqual(-math.PI_DBL / 2, o.KnifeAngle(0.375, 1, 0), 1e-9, "à direita, para a direita");
        }

        [Test]
        public void KnifeAngle_Moving_LeavesTheHandleBehind()
        {
            var o = Outline();
            var lean = math.atan2(0.6, 0.8);
            Assert.AreEqual(lean, o.KnifeAngle(0.125, 1, 1), 1e-9, "indo para a direita, o cabo fica à esquerda");
            Assert.AreEqual(-lean, o.KnifeAngle(0.125, -1, 1), 1e-9);
        }

        [Test]
        public void KnifeLift_OnTheSill_IsHigher()
        {
            var o = Outline();
            Assert.AreEqual(0.3, o.KnifeLift(0.125, 0), 1e-9);
            Assert.AreEqual(0.55, o.KnifeLift(0.125, 2), 1e-9);
            Assert.AreEqual(1.1, o.KnifeLift(0.625, 0), 1e-9, "HTML: 0,3 + 0,8 embaixo");
        }

        [Test]
        public void Nearest_ProjectsOnTheSide()
        {
            var turns = PuttyOutline.Nearest(Square, new double2(0.4, 1.2), out var distance);
            Assert.AreEqual(0.1, turns, 1e-9);
            Assert.AreEqual(0.2, distance, 1e-9);
            turns = PuttyOutline.Nearest(Square, new double2(-0.1, 0.25), out distance);
            Assert.AreEqual(0.8125, turns, 1e-9, "o último lado fecha a volta");
            Assert.AreEqual(0.1, distance, 1e-9);
        }

        [Test]
        public void RadiusAndGap_FollowTheAmount()
        {
            var b = new PuttyBead();
            Assert.AreEqual(0, b.Radius(0), "sem massa, sem cordão");
            Assert.AreEqual(0.036, b.Gap(0), 1e-12, "a fresta de luz inteira");
            b.Fill(1);
            Assert.AreEqual(0.022, b.Radius(10), 1e-12);
            Assert.AreEqual(0, b.Gap(10));
            b.Fill(0);
            b.Deposit(0.2, 0.3, 0.225, 0);
            var ring = (int)(0.25 * PuttyBead.Rings);
            Assert.AreEqual(0.018, b.Gap(ring), 1e-9, "metade do que veda fecha metade da fresta");
        }

        [Test]
        public void Radius_RoughPutty_IsLumpy()
        {
            var b = new PuttyBead();
            b.Deposit(0.2, 0.3, 1, 0.7);
            const int q = 96;
            var noise = math.sin(q * 1.7) * 0.5 + math.sin(q * 0.61 + 1.3) * 0.35 + math.sin(q * 3.9 + 0.4) * 0.15;
            Assert.AreEqual(0.022 * (1 + 0.7 * 0.3 * noise), b.Radius(q), 1e-9, "HTML: rad, em H.puttySync");
        }
    }
}
