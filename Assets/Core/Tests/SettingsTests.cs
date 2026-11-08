using NUnit.Framework;

namespace Core.Tests
{
    public class SettingsTests
    {
        /// <summary>No asset exists for this type, so it exercises the fallback.</summary>
        public sealed class MissingSettings : SettingsAsset<MissingSettings>
        {
            public float Value = 3f;
        }

        [Test]
        public void AMissingAssetFallsBackToDefaultsAndKeepsTheSameInstance()
        {
            var first = MissingSettings.Instance;
            Assert.IsNotNull(first);
            Assert.AreEqual(3f, first.Value);
            Assert.AreSame(first, MissingSettings.Instance);
        }

        [Test]
        public void SettingsLiveInTheSettingsFolderUnderTheirTypeName()
        {
            Assert.AreEqual("Settings/MissingSettings", MissingSettings.ResourcePath);
        }
    }
}
