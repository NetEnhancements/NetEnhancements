using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using NetEnhancements.AspNet.StaticFiles;

namespace NetEnhancements.AspNet.Tests
{
    public class CachingPhysicalFileProviderTests
    {
        private const int MaxCacheSize = 64 * 1024;

        private string _root = null!;
        private CachingPhysicalFileProvider _provider = null!;

        [SetUp]
        public void SetUp()
        {
            _root = Directory.CreateTempSubdirectory("caching-provider-").FullName;
            File.WriteAllText(Path.Combine(_root, "site.css"), "body{}");

            _provider = new CachingPhysicalFileProvider(new TestEnvironment(), new PhysicalFileCachingOptions
            {
                Root = _root,
                MaxCacheSize = MaxCacheSize,
                MaxSingleFileSize = 1024,
            });
        }

        [TearDown]
        public void TearDown() => Directory.Delete(_root, recursive: true);

        [Test]
        public void GetFileInfo_ManyMissingFiles_StaysWithinTheCacheLimit()
        {
            const int requests = 5_000;

            for (var i = 0; i < requests; i++)
            {
                Assert.That(_provider.GetFileInfo($"/missing-{i}").Exists, Is.False);
            }

            // Every entry takes at least 512 bytes.
            Assert.That(_provider.CachedEntryCount, Is.InRange(1, MaxCacheSize / 512));
        }

        [Test]
        public void GetFileInfo_MissingFile_IsRemembered()
        {
            _provider.GetFileInfo("/later.css");
            File.WriteAllText(Path.Combine(_root, "later.css"), "body{}");

            Assert.That(_provider.GetFileInfo("/later.css").Exists, Is.False);
        }

        [Test]
        public void GetFileInfo_ExistingFile_IsServedFromTheCache()
        {
            Read();
            File.WriteAllText(Path.Combine(_root, "site.css"), "changed");

            Assert.That(Read(), Is.EqualTo("body{}"));
        }

        private string Read()
        {
            using var reader = new StreamReader(_provider.GetFileInfo("/site.css").CreateReadStream());

            return reader.ReadToEnd();
        }

        private sealed class TestEnvironment : IWebHostEnvironment
        {
            public string WebRootPath { get; set; } = "";
            public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
            public string ApplicationName { get; set; } = "";
            public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
            public string ContentRootPath { get; set; } = "";
            public string EnvironmentName { get; set; } = "";
        }
    }
}
