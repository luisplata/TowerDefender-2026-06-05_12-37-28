using NUnit.Framework;

namespace TowerDefender.Tests
{
    /// <summary>
    /// Scaffold smoke test — proves the V2 assembly graph compiles and the
    /// EditMode test runner can execute code inside TowerDefender.Tests.
    /// Spec-mandated minimal assert (see design: "spec says assert-true only; kept minimal").
    /// </summary>
    public class ScaffoldSmokeTests
    {
        [Test]
        public void Scaffold_Smoke()
        {
            Assert.That(true, Is.True);
        }
    }
}
