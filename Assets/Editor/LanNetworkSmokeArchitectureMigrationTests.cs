using NUnit.Framework;

namespace Pavo.EditorAudit.Tests
{
    public sealed class LanNetworkSmokeArchitectureMigrationTests
    {
        [Test]
        public void TwoProcessLanSmokePreservesPersistenceAndDtlsBoundaries()
        {
            LanNetworkSmokeArchitectureMigration.ValidateCurrentProject();
        }
    }
}
