using System.Security.Cryptography;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace RedFilter.Tests;

[TestClass]
public class BrandingAssetTests
{
    private static string Root => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));

    [TestMethod]
    public void LumosPng_HasValidPngSignature()
    {
        var path = Path.Combine(Root, "RedFilter", "Assets", "Lumos.png");
        Assert.IsTrue(File.Exists(path), $"Missing branding asset: {path}");
        var bytes = File.ReadAllBytes(path);
        byte[] signature = [137, 80, 78, 71, 13, 10, 26, 10];
        CollectionAssert.AreEqual(signature, bytes.Take(8).ToArray());
    }

    [TestMethod]
    public void LumosIco_HasValidDirectoryAndExpectedSizes()
    {
        var path = Path.Combine(Root, "RedFilter", "Assets", "Lumos.ico");
        Assert.IsTrue(File.Exists(path), $"Missing branding asset: {path}");
        using var stream = File.OpenRead(path);
        using var reader = new BinaryReader(stream);
        Assert.AreEqual((ushort)0, reader.ReadUInt16());
        Assert.AreEqual((ushort)1, reader.ReadUInt16());
        var count = reader.ReadUInt16();
        Assert.AreEqual((ushort)9, count);

        var sizes = new List<int>();
        for (var i = 0; i < count; i++)
        {
            var width = reader.ReadByte();
            var height = reader.ReadByte();
            reader.ReadBytes(14);
            var w = width == 0 ? 256 : width;
            var h = height == 0 ? 256 : height;
            Assert.AreEqual(w, h);
            sizes.Add(w);
        }

        CollectionAssert.AreEqual(
            new[] { 16, 20, 24, 32, 40, 48, 64, 128, 256 },
            sizes);
    }

    [TestMethod]
    public void LockedAlgorithmV1_FilesRemainByteForByteUnchanged()
    {
        AssertSha256(
            Path.Combine(Root, "RedFilter", "Core", "ColorReferenceEngine.cs"),
            "96d61193f5d51719c60b489b23779687ec52771cdca38a86af295e34d20f57ac");
        AssertSha256(
            Path.Combine(Root, "RedFilter", "Core", "ColorMatrix.cs"),
            "fcc7196c5dd3672b3eb67dd355249521989a850f2ba3fa7e1f9b3a800460d579");
    }

    private static void AssertSha256(string path, string expected)
    {
        Assert.IsTrue(File.Exists(path), $"Missing locked file: {path}");
        using var stream = File.OpenRead(path);
        var actual = Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
        Assert.AreEqual(expected, actual, $"Locked Algorithm V1 file changed: {path}");
    }
}
