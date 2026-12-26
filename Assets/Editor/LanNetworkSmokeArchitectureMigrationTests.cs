using NUnit.Framework;

namespace Pavo.EditorAudit.Tests
{
    public sealed class LanNetworkSmokeArchitectureMigrationTests
    {
        [Test]
        public void TwoProcessLanSmokePreservesPersistenceAndUdpTransport()
        {
            LanNetworkSmokeArchitectureMigration.ValidateCurrentProject();
        }
    }
}
