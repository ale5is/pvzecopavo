using NUnit.Framework;

namespace Pavo.EditorAudit.Tests
{
    public sealed class StartSceneManagerPresentationMigrationTests
    {
        [Test]
        public void FrontendCatalogPreservesStartSceneBindingsAndCompatibility()
        {
            StartSceneManagerPresentationMigration.ValidateCurrentProject();
        }
    }
}
