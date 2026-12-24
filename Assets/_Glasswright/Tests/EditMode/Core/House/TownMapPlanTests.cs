using System.Collections.Generic;
using Glasswright.Core.House;
using NUnit.Framework;

namespace Glasswright.Core.Tests.House
{
    /// <summary>
    /// C12 · os sorteios do desenho do mapa batem com os geradores do HTML (cw: LCG 9301/49297/233280 com semente 11 e
    /// Park–Miller com semente 7). Valores de referência calculados com a mesma conta do JS.
    /// </summary>
    public sealed class TownMapPlanTests
    {
        private const double Eps = 1e-9;

        [Test]
        public void Paper_SpecksAndHouses_FollowTheHtmlGenerator()
        {
            var specks = new List<MapMark>();
            var houses = new List<MapMark>();
            TownMapPlan.Paper(specks, houses);
            Assert.AreEqual(900, specks.Count);
            Assert.AreEqual(1356.642232510288, specks[0].X, Eps);
            Assert.AreEqual(273.7836076817558, specks[0].Y, Eps);
            Assert.AreEqual(0.03249485596707819, specks[0].Value, Eps);
            Assert.AreEqual(961.1625514403291, specks[899].X, Eps);
            Assert.AreEqual(120, houses.Count, "30 das 150 caem perto das casas-chave");
            Assert.AreEqual(973.6296296296297, houses[0].X, Eps);
            Assert.AreEqual(26.45884516460906, houses[0].Width, Eps);
            Assert.AreEqual(18.280164609053497, houses[0].Height, Eps);
            Assert.AreEqual(2, houses[119].Value, "telhado u % 3");
            Assert.AreEqual(327.858024691358, houses[119].X, Eps);
        }

        [Test]
        public void Trees_FollowParkMiller()
        {
            var trees = new List<MapMark>();
            TownMapPlan.Trees(trees);
            Assert.AreEqual(16, trees.Count);
            Assert.AreEqual(30.078889802134995, trees[0].X, Eps);
            Assert.AreEqual(746.0382258501082, trees[0].Y, Eps);
            Assert.AreEqual(566.0339713357547, trees[15].X, Eps);
        }

        [Test]
        public void Coordinates_MapToTheCanvas()
        {
            Assert.AreEqual(0, TownMapPlan.X(-0.75), Eps);
            Assert.AreEqual(1500, TownMapPlan.X(0.75), Eps);
            Assert.AreEqual(460, TownMapPlan.Y(0), Eps);
        }

        [Test]
        public void KeyHouseSites_SitBesideThePins()
        {
            var sites = TownMapPlan.KeyHouseSites;
            Assert.AreEqual(5, sites.Length);
            Assert.AreEqual("ofi", sites[0].Kind);
            Assert.AreEqual(265, sites[0].X, Eps, "i(−0,4 − 0,085)");
            Assert.AreEqual(358, sites[0].Y, Eps, "s(−0,1 − 0,002)");
            Assert.AreEqual("glass", sites[3].Kind);
            Assert.AreEqual(1105, sites[3].X, Eps, "i(0,46 − 0,105)");
        }
    }
}
