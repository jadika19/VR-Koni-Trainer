using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using VR_Koni.Features.DataTransfer.Data.Import;

namespace VR_Koni.Tests.Editor
{
    [TestFixture]
    public class PackageExtractorTests
    {
        private string testRoot;
        private string zipPath;
        private string destinationDir;
        private PackageExtractor extractor;

        [SetUp]
        public void SetUp()
        {
            testRoot = Path.Combine(Application.temporaryCachePath, "extractor_tests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(testRoot);

            zipPath = Path.Combine(testRoot, "package.zip");
            destinationDir = Path.Combine(testRoot, "out");
            extractor = new PackageExtractor();
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(testRoot)) Directory.Delete(testRoot, true);
        }

        [Test]
        public void ExtractAsync_ExtractsFilesAndPreservesStructure()
        {
            using (ZipArchive archive = ZipFile.Open(zipPath, ZipArchiveMode.Create))
            {
                WriteEntry(archive, "koni.sqlite", "db-bytes");
                WriteEntry(archive, "manifest.json", "{}");
                WriteEntry(archive, "surgeries/1/shot.png", "image-bytes");
            }

            extractor.ExtractAsync(zipPath, destinationDir).GetAwaiter().GetResult();

            Assert.IsTrue(File.Exists(Path.Combine(destinationDir, "koni.sqlite")));
            Assert.IsTrue(File.Exists(Path.Combine(destinationDir, "manifest.json")));
            Assert.IsTrue(File.Exists(Path.Combine(destinationDir, "surgeries", "1", "shot.png")));
        }

        [Test]
        public void ExtractAsync_RejectsZipSlipEntry()
        {
            using (ZipArchive archive = ZipFile.Open(zipPath, ZipArchiveMode.Create))
            {
                WriteEntry(archive, "../escaped.txt", "evil");
            }

            Assert.Throws<IOException>(() =>
                extractor.ExtractAsync(zipPath, destinationDir).GetAwaiter().GetResult());

            string escapedPath = Path.GetFullPath(Path.Combine(destinationDir, "..", "escaped.txt"));
            Assert.IsFalse(File.Exists(escapedPath), "Zip-Slip entry must not be written outside the destination");
        }

        private static void WriteEntry(ZipArchive archive, string entryName, string content)
        {
            ZipArchiveEntry entry = archive.CreateEntry(entryName);
            using Stream stream = entry.Open();
            byte[] bytes = Encoding.UTF8.GetBytes(content);
            stream.Write(bytes, 0, bytes.Length);
        }
    }
}
