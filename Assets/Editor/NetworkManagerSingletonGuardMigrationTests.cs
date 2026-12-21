using NUnit.Framework;

namespace Pavo.EditorAudit.Tests
{
    public sealed class NetworkManagerSingletonGuardMigrationTests
    {
        [Test]
        public void MultiplayerNetworkRootRejectsDuplicateManagersBeforeNgoAwake()
        {
            NetworkManagerSingletonGuardMigration.ValidateCurrentProject();
        }
    }
}
