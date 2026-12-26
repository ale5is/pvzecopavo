using NUnit.Framework;

namespace Pavo.EditorAudit.Tests
{
    public sealed class OnlineNetworkClientDuplicateDestroyTests
    {
        [Test]
        public void DestroyingDuplicateClientPreservesPersistentOwnerAndCallbacks()
        {
            MultiplayerConnectionArchitectureMigration.OnlineNetworkClientDuplicateDestroyPreview();
        }
    }
}
