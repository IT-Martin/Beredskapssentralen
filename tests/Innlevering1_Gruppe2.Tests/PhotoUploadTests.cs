using System.Buffers.Binary;
using Reachout.Services;
using Microsoft.AspNetCore.Http;

namespace Reachout.Tests;

public class PhotoUploadTests
{
    // Test 1–2:
    // Tomme filer og filer over 2 MB skal avvises.
    [Theory]
    [InlineData(0)]
    [InlineData(2097153)]
    public async Task ReadAsync_RejectsInvalidFileSize(int size)
    {
        // Arrange
        var data = new byte[size];

        using var stream = new MemoryStream(data);

        var file = CreateFile(stream, "test.png", "image/png");

        // Act og Assert
        await Assert.ThrowsAsync<ArgumentException>(
            () => PhotoUpload.ReadAsync(file));
    }

    // Test 3:
    // En tekstfil skal ikke godtas bare fordi
    // filnavnet slutter på .png.
    [Fact]
    public async Task ReadAsync_RejectsFakeImage()
    {
        // Arrange
        var data = System.Text.Encoding.UTF8.GetBytes(
            "Dette er en tekstfil, ikke et bilde.");

        using var stream = new MemoryStream(data);

        var file = CreateFile(stream, "fake.png", "image/png");

        // Act og Assert
        await Assert.ThrowsAsync<ArgumentException>(
            () => PhotoUpload.ReadAsync(file));
    }

    // Test 4:
    // Kontrollerer at et lite PNG-bilde godtas.
    [Fact]
    public async Task ReadAsync_AcceptsPng()
    {
        // Arrange
        var data = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwC" +
            "AAAAC0lEQVR42mP8/x8AAwMCAO+jf2cAAAAASUVORK5CYII=");

        using var stream = new MemoryStream(data);

        var file = CreateFile(stream, "test.png", "image/png");

        // Act
        var result = await PhotoUpload.ReadAsync(file);

        // Assert
        Assert.Equal("image/png", result.Type);
        Assert.Equal(data, result.Data);
    }

    // Test 5:
    // Kontrollerer tjenestens gjenkjenning
    // av JPEG-markører og dimensjoner.
    [Fact]
    public async Task ReadAsync_RecognizesJpegHeader()
    {
        // Arrange
        // Forenklet JPEG-struktur for testing av parseren.
        // Dette er ikke et fullstendig dekodbart fotografi.
        byte[] data =
        {
            0xFF, 0xD8,
            0xFF, 0xC0,
            0x00, 0x0B,
            0x08,
            0x00, 0x01,
            0x00, 0x01,
            0x01, 0x01, 0x11, 0x00,
            0xFF, 0xD9
        };

        using var stream = new MemoryStream(data);

        var file = CreateFile(stream, "test.jpg", "image/jpeg");

        // Act
        var result = await PhotoUpload.ReadAsync(file);

        // Assert
        Assert.Equal("image/jpeg", result.Type);
        Assert.Equal(data, result.Data);
    }

    // Test 6–8:
    // Ugyldige dimensjoner skal avvises.
    [Theory]
    [InlineData(0, 100)]
    [InlineData(6001, 100)]
    [InlineData(5000, 5000)]
    public async Task ReadAsync_RejectsInvalidDimensions(
        int width,
        int height)
    {
        // Arrange
        var data = CreatePngHeader((uint)width, (uint)height);

        using var stream = new MemoryStream(data);

        var file = CreateFile(stream, "large.png", "image/png");

        // Act
        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => PhotoUpload.ReadAsync(file));

        // Assert
        Assert.Contains("Bildet er for stort", exception.Message);
    }

    // Simulerer en fil lastet opp gjennom et HTTP-skjema.
    private static FormFile CreateFile(
        Stream stream,
        string fileName,
        string contentType)
    {
        return new FormFile(
            stream,
            0,
            stream.Length,
            "photo",
            fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
    }

    // Lager testdata med PNG-signatur og dimensjoner.
    // Brukes for å teste grensene i bildeparseren.
    private static byte[] CreatePngHeader(uint width, uint height)
    {
        var data = new byte[45];

        byte[] signature =
        {
            137, 80, 78, 71, 13, 10, 26, 10
        };

        signature.CopyTo(data, 0);

        "IHDR"u8.CopyTo(data.AsSpan(12, 4));

        BinaryPrimitives.WriteUInt32BigEndian(
            data.AsSpan(16, 4), width);

        BinaryPrimitives.WriteUInt32BigEndian(
            data.AsSpan(20, 4), height);

        "IEND"u8.CopyTo(data.AsSpan(data.Length - 8, 4));

        return data;
    }
}