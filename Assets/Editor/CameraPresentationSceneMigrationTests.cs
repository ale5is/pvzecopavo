using NUnit.Framework;

namespace Pavo.EditorAudit.Tests
{
    public sealed class CameraPresentationSceneMigrationTests
    {
        [Test]
        public void CameraVolumeHasAnIndependentProviderAndTimetableUsesItsRuntimeProfile()
        {
            CameraPresentationSceneMigration.ValidateCurrentProject();
        }
    }
}
