using NUnit.Framework;

namespace Pavo.EditorAudit.Tests
{
    [TestFixture]
    public sealed class MultiplayerConnectionFormsPresenterTests
    {
        [Test]
        public void FourCanvasPresentersPreserveSerializedBindingsAndFormLifecycleContract()
        {
            MultiplayerConnectionArchitectureMigration.ValidateConnectionFormPresenterContract();
        }
    }
}
