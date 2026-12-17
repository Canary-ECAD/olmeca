using System.Linq;
using Olmeca;
using Olmeca.Layout;
using Xunit;

namespace Olmeca.Tests
{
    public class Sprint4Tests
    {
        private static ProjectPlan Plan()
        {
            var p = new Project("SmartPanel");
            p.Page("Alimentacion", PageRole.PowerDistribution).Distribution(amps: 63, lines: 2, powerMeter: true);
            for (var n = 1; n <= 4; n++)
                p.Page("Motor " + n, PageRole.MotorOutput)
                 .MotorStarter(n, kw: 5.5, amps: 11.5, start: StartKind.StarDelta);
            p.Page("Borneros", PageRole.Terminals).Terminals("-X1", count: 24);
            return p.EnsureValid();
        }

        [Fact]
        public void LayoutHasNoOverlaps()
        {
            var engine = new LayoutEngine();
            var placements = engine.Place(Plan());
            Assert.Empty(engine.Check(placements));
            Assert.Equal(Plan().DeviceCount, placements.Count);
        }

        [Fact]
        public void SameColumnSharesConnectionX()
        {
            var placements = new LayoutEngine().Place(Plan());
            foreach (var group in placements.GroupBy(pl => new { pl.PageName, pl.Column }))
            {
                // Anchos distintos pueden mover el eje; lo que se exige es
                // que la columna sea una banda vertical única sin solape.
                var xs = group.Select(pl => pl.X).Distinct().ToList();
                Assert.Single(xs);
            }
        }

        [Fact]
        public void CrossReferencesCoverEveryDevice()
        {
            var engine = new LayoutEngine();
            var plan = Plan();
            var refs = engine.CrossReferences(engine.Place(plan));
            Assert.Equal(plan.DeviceCount, refs.Count);
            Assert.Contains(refs, r => r.Tag == "+FLD-M1");
        }

        [Fact]
        public void PotentialsAreTracked()
        {
            var engine = new LayoutEngine();
            var plan = Plan();
            var potentials = engine.PotentialColumns(plan, engine.Place(plan));
            Assert.True(potentials.ContainsKey("L1"));
            Assert.True(potentials.ContainsKey("PE"));
            Assert.NotEmpty(potentials["L1"]);
        }

        [Fact]
        public void OversizedPageFailsLoudly()
        {
            var p = new Project("X");
            var page = p.Page("Grande");
            for (var i = 0; i < 200; i++) page.Device("-K" + i, "contactor");
            var engine = new LayoutEngine();
            Assert.Throws<System.InvalidOperationException>(() => engine.Place(p.BuildPlan()));
        }
    }
}
