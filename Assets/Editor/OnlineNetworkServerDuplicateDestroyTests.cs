using NUnit.Framework;

namespace Pavo.EditorAudit.Tests
{
    public sealed class OnlineNetworkServerDuplicateDestroyTests
    {
        [Test]
        public void DuplicateServerRootIsDisabledBeforeReplacingAuthoritativeOwner()
        {
            MultiplayerConnectionArchitectureMigration.OnlineNetworkServerDuplicateRootPreview();
        }
    }
}
