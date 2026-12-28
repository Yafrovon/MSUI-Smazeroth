using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Arpg.Client;

public sealed class PackManifest
{
    [JsonPropertyName("schemaVersion")] public int SchemaVersion { get; init; }
    [JsonPropertyName("packVersion")] public string PackVersion { get; init; } = string.Empty;
    [JsonPropertyName("generator")] public string Generator { get; init; } = string.Empty;
    [JsonPropertyName("source")] public PackSource Source { get; init; } = new();
    [JsonPropertyName("contentId")] public string ContentId { get; init; } = string.Empty;
    [JsonPropertyName("assets")] public List<PackAsset> Assets { get; init; } = [];
}

public sealed class PackSource
{
    [JsonPropertyName("client")] public string Client { get; init; } = string.Empty;
    [JsonPropertyName("era")] public string Era { get; init; } = string.Empty;
    [JsonPropertyName("build")] public string Build { get; init; } = string.Empty;
    [JsonPropertyName("locale")] public string? Locale { get; init; }
    [JsonPropertyName("fingerprint")] public string? Fingerprint { get; init; }
}

public sealed class PackAsset
{
    [JsonPropertyName("id")] public string Id { get; init; } = string.Empty;
    [JsonPropertyName("kind")] public string Kind { get; init; } = string.Empty;
    [JsonPropertyName("mediaType")] public string MediaType { get; init; } = string.Empty;
    [JsonPropertyName("objectPath")] public string ObjectPath { get; init; } = string.Empty;
    [JsonPropertyName("sha256")] public string Sha256 { get; init; } = string.Empty;
    [JsonPropertyName("size")] public long Size { get; init; }
    [JsonPropertyName("dependsOn")] public List<string> DependsOn { get; init; } = [];
    [JsonPropertyName("metadata")] public JsonObject? Metadata { get; init; }
}

public sealed record PackValidationResult(
    string PackRoot,
    PackManifest? Manifest,
    PackAsset? SelectedAsset,
    string? SelectedAssetPath,
    IReadOnlyList<string> Errors,
    string? ObjectRoot = null)
{
    public bool IsValid => Errors.Count == 0 && Manifest is not null && SelectedAsset is not null && SelectedAssetPath is not null;
}

public static class PackValidator
{
    public const int SupportedSchemaVersion = 1;
    public const string ManifestFileName = "manifest.json";
    public const string ModelKind = "model";
    public const string GltfBinaryMediaType = "model/gltf-binary";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = false,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Disallow,
        AllowTrailingCommas = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>
    /// Validate a pack. <paramref name="objectRoot"/> is where
    /// <c>objects/sha256/...</c> paths resolve; it defaults to the pack root,
    /// and is the world root for a tile whose objects have been consolidated
    /// into a shared store.
    /// </summary>
    public static PackValidationResult Validate(
        string packRoot,
        string? assetId = null,
        bool verifyHashes = true,
        bool requireModel = true,
        string? objectRoot = null,
        bool deferFileChecks = false)
    {
        if(deferFileChecks&&(requireModel||assetId!=null))
            throw new ArgumentException("A selected model requires full validation.",nameof(deferFileChecks));
        var errors = new List<string>();
        string root;
        string objects;
        try
        {
            root = Path.GetFullPath(packRoot);
            objects = objectRoot is null ? root : Path.GetFullPath(objectRoot);
        }
        catch (Exception exception)
        {
            return new(packRoot, null, null, null, [$"Pack path is invalid: {exception.Message}"]);
        }

        if (!Directory.Exists(root)) return new(root, null, null, null, [$"Pack directory does not exist: {root}"]);
        var manifestPath = Path.Combine(root, ManifestFileName);
        if (!File.Exists(manifestPath)) return new(root, null, null, null, [$"Missing {ManifestFileName} in pack root."]);
        if (!TryEnsureNoReparsePoints(root, manifestPath, out var manifestPathError))
            return new(root, null, null, null, [$"Unsafe {ManifestFileName} path: {manifestPathError}"]);

        PackManifest? manifest;
        try
        {
            using var input = File.OpenRead(manifestPath);
            int first = input.ReadByte();
            input.Position = 0;
            // Keep the text reader's BOM handling for legacy UTF-16/32 packs.
            manifest = first is 0xff or 0xfe or 0
                ? JsonSerializer.Deserialize<PackManifest>(File.ReadAllText(manifestPath), JsonOptions)
                : JsonSerializer.Deserialize<PackManifest>(input, JsonOptions);
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            return new(root, null, null, null, [$"Could not read {ManifestFileName}: {exception.Message}"]);
        }

        if (manifest is null) return new(root, null, null, null, [$"{ManifestFileName} is empty."]);

        if (manifest.SchemaVersion != SupportedSchemaVersion)
            errors.Add($"Unsupported schemaVersion {manifest.SchemaVersion}; expected {SupportedSchemaVersion}.");
        RequireValue(manifest.PackVersion, "packVersion", errors);
        RequireValue(manifest.Generator, "generator", errors);
        RequireValue(manifest.Source.Client, "source.client", errors);
        // Pocket: our own packs come from the 2.4.3 client.
        bool ours = manifest.Source is { Era: "tbc", Build: "2.4.3" };
        if (!ours && !string.Equals(manifest.Source.Era, "vanilla", StringComparison.OrdinalIgnoreCase))
            errors.Add($"Unsupported source.era '{manifest.Source.Era}'; the vanilla spike requires vanilla.");
        if (!ours && !manifest.Source.Build.StartsWith("1.12.1", StringComparison.OrdinalIgnoreCase))
            errors.Add($"Unsupported source.build '{manifest.Source.Build}'; the vanilla spike requires a 1.12.1 build.");

        if (!IsContentId(manifest.ContentId))
            errors.Add("contentId must be 'sha256:' followed by 64 hexadecimal characters.");
        else
        {
            try
            {
                if (!string.Equals(ComputeContentId(manifest), manifest.ContentId, StringComparison.OrdinalIgnoreCase))
                    errors.Add("contentId does not match the canonical manifest payload.");
            }
            catch (Exception exception) when (exception is JsonException or InvalidDataException or ArgumentException)
            {
                errors.Add($"Could not compute contentId: {exception.Message}");
            }
        }

        PackAsset[] manifestAssets = manifest.Assets.OfType<PackAsset>().ToArray();
        if (manifestAssets.Length != manifest.Assets.Count)
            errors.Add("assets must not contain null entries.");
        if (manifestAssets.Length == 0) errors.Add("assets must contain at least one asset.");
        var assetIds = new HashSet<string>(StringComparer.Ordinal);
        var verifiedObjects = new Dictionary<string,long>(StringComparer.Ordinal);
        // A tile has hundreds of objects under the same SHA-256 directories.
        // Inspect each parent once per manifest. Never share the result with
        // another open or deferred read, and check every leaf independently.
        var checkedDirectories = new HashSet<string>(StringComparer.Ordinal);
        foreach (var asset in manifestAssets)
        {
            RequireValue(asset.Id, "assets[].id", errors);
            RequireValue(asset.Kind, $"assets[{asset.Id}].kind", errors);
            RequireValue(asset.MediaType, $"assets[{asset.Id}].mediaType", errors);
            if (!string.IsNullOrWhiteSpace(asset.Id) && !assetIds.Add(asset.Id)) errors.Add($"Duplicate asset id: {asset.Id}");

            if (!TryResolveContainedPath(objects, asset.ObjectPath, out var normalized, out var fullPath, out var pathError))
            {
                errors.Add($"Invalid objectPath for '{asset.Id}': {pathError}");
                continue;
            }
            if (!IsSha256(asset.Sha256))
            {
                errors.Add($"Invalid SHA-256 for '{asset.Id}'; expected 64 hexadecimal characters.");
                continue;
            }
            if (!TryGetExtension(asset.MediaType, out var extension))
            {
                errors.Add($"Unsupported mediaType '{asset.MediaType}' for '{asset.Id}'.");
                continue;
            }
            var expectedObjectPath = $"objects/sha256/{asset.Sha256[..2]}/{asset.Sha256}{extension}";
            if (!string.Equals(normalized, expectedObjectPath, StringComparison.Ordinal))
            {
                errors.Add($"Asset '{asset.Id}' objectPath does not match its hash and mediaType.");
                continue;
            }
            if (asset.Size < 0) errors.Add($"Invalid negative size for '{asset.Id}'.");
            // Gear aliases share a content-addressed object. Validate the file once per
            // manifest, still checking every alias's declared length and path above.
            if (verifiedObjects.TryGetValue(fullPath, out long knownLength))
            {
                if (knownLength != asset.Size)
                    errors.Add($"Size mismatch for '{asset.Id}': manifest {asset.Size}, shared object declaration {knownLength}.");
                continue;
            }
            verifiedObjects.Add(fullPath,asset.Size);
            if (!deferFileChecks)
                CheckObject(objects,asset,fullPath,verifyHashes,errors,checkedDirectories);
        }

        foreach (var asset in manifestAssets)
        {
            string? previous = null;
            bool blank = false, unordered = false;
            foreach (var dependency in asset.DependsOn)
            {
                if (string.IsNullOrWhiteSpace(dependency)) { blank = true; continue; }
                if (previous != null && string.CompareOrdinal(previous, dependency) >= 0) unordered = true;
                previous = dependency;
                if (!assetIds.Contains(dependency)) errors.Add($"Asset '{asset.Id}' depends on missing asset '{dependency}'.");
            }
            if (blank) errors.Add($"Asset '{asset.Id}' dependencies must not contain null or empty entries.");
            if (unordered) errors.Add($"Asset '{asset.Id}' dependencies must be sorted and unique.");
        }

        var selected = string.IsNullOrWhiteSpace(assetId)
            ? manifestAssets.FirstOrDefault(IsGltfModel)
            : manifestAssets.FirstOrDefault(asset => string.Equals(asset.Id, assetId, StringComparison.Ordinal));
        string? selectedPath = null;
        if (selected is null)
        {
            // Data-only packs (world maps, content indexes) have nothing to
            // select; callers that only need the verified manifest say so.
            if (requireModel || !string.IsNullOrWhiteSpace(assetId))
            {
                errors.Add(string.IsNullOrWhiteSpace(assetId)
                    ? $"No asset has kind '{ModelKind}' and mediaType '{GltfBinaryMediaType}'."
                    : $"No asset has id '{assetId}'.");
            }
        }
        else if (!IsGltfModel(selected))
        {
            errors.Add($"Selected asset '{selected.Id}' is not a {ModelKind} / {GltfBinaryMediaType} asset.");
        }
        else if (!TryResolveContainedPath(objects, selected.ObjectPath, out var normalized, out var resolved, out var selectedError))
        {
            errors.Add($"Invalid selected asset path: {selectedError}");
        }
        else if (!string.Equals(Path.GetExtension(normalized), ".glb", StringComparison.OrdinalIgnoreCase))
        {
            errors.Add($"Selected asset '{selected.Id}' must reference a .glb file.");
        }
        else if (!deferFileChecks&&File.Exists(resolved)) selectedPath = resolved;

        return new(root, manifest, selected, selectedPath, errors, objects);
    }

    // Hash the same canonical payload as the builder. Order the typed
    // properties once, then stream directly into SHA-256 instead of building
    // a second JSON tree and several full copies for every terrain tile.
    private static readonly JsonSerializerOptions HashOptions = CreateHashOptions();

    private static JsonSerializerOptions CreateHashOptions()
    {
        var resolver = new DefaultJsonTypeInfoResolver();
        resolver.Modifiers.Add(type =>
        {
            if (type.Kind != JsonTypeInfoKind.Object) return;
            int order = 0;
            foreach (var property in type.Properties.OrderBy(p => p.Name, StringComparer.Ordinal))
            {
                property.Order = order++;
                if (type.Type == typeof(PackManifest) && property.Name == "contentId")
                    property.ShouldSerialize = static (_, _) => false;
            }
        });
        var options = new JsonSerializerOptions(JsonOptions) { TypeInfoResolver = resolver };
        options.Converters.Add(new CanonicalMetadata());
        return options;
    }

    private sealed class CanonicalMetadata : JsonConverter<JsonObject>
    {
        public override JsonObject Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
            => throw new NotSupportedException();
        public override void Write(Utf8JsonWriter writer, JsonObject value, JsonSerializerOptions options)
            => WriteCanonical(writer, value);
    }

    public static string ComputeContentId(PackManifest manifest)
    {
        using var hash = SHA256.Create();
        using var stream = new CryptoStream(Stream.Null, hash, CryptoStreamMode.Write);
        JsonSerializer.Serialize(stream, manifest, HashOptions);
        stream.FlushFinalBlock();
        return "sha256:" + Convert.ToHexStringLower(hash.Hash!);
    }

    private static bool IsGltfModel(PackAsset asset) =>
        string.Equals(asset.Kind, ModelKind, StringComparison.Ordinal) &&
        string.Equals(asset.MediaType, GltfBinaryMediaType, StringComparison.Ordinal);

    private static void WriteCanonical(Utf8JsonWriter writer, JsonNode? node)
    {
        switch (node)
        {
            case null: writer.WriteNullValue(); break;
            case JsonObject jsonObject:
                writer.WriteStartObject();
                foreach (var property in jsonObject.OrderBy(item => item.Key, StringComparer.Ordinal))
                {
                    writer.WritePropertyName(property.Key);
                    WriteCanonical(writer, property.Value);
                }
                writer.WriteEndObject();
                break;
            case JsonArray jsonArray:
                writer.WriteStartArray();
                foreach (var item in jsonArray) WriteCanonical(writer, item);
                writer.WriteEndArray();
                break;
            case JsonValue value: value.WriteTo(writer, JsonOptions); break;
            default: throw new InvalidDataException($"Unsupported JSON node type {node.GetType().Name}.");
        }
    }

    private static void RequireValue(string value, string property, ICollection<string> errors)
    {
        if (string.IsNullOrWhiteSpace(value)) errors.Add($"{property} is required.");
    }

    private static bool TryResolveContainedPath(string root, string candidate, out string normalized, out string fullPath, out string error)
    {
        normalized = candidate;
        fullPath = string.Empty;
        error = string.Empty;
        try
        {
            if (string.IsNullOrWhiteSpace(normalized)) { error = "path is empty"; return false; }
            if (normalized.Contains('\\')) { error = "backslashes are not allowed"; return false; }
            if (Path.IsPathRooted(normalized) || normalized.StartsWith("/", StringComparison.Ordinal) || normalized.Contains(':'))
            { error = "absolute paths are not allowed"; return false; }
            var segments = normalized.Split('/', StringSplitOptions.None);
            if (segments.Length == 0 || segments.Any(segment => segment.Length == 0 || segment is "." or ".."))
            { error = "empty and dot segments are not allowed"; return false; }
            fullPath = Path.GetFullPath(Path.Combine(root, normalized.Replace('/', Path.DirectorySeparatorChar)));
            var rootPrefix = root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            if (!fullPath.StartsWith(rootPrefix, comparison)) { error = "path escapes the pack root"; return false; }
            return true;
        }
        catch (Exception exception) when (IsAssetAccessException(exception))
        {
            error = $"path could not be resolved: {exception.Message}";
            return false;
        }
    }

    internal static void CheckObject(string objects,PackAsset asset,string fullPath,bool verifyHashes,List<string> errors)
        => CheckObject(objects,asset,fullPath,verifyHashes,errors,null);

    private static void CheckObject(string objects,PackAsset asset,string fullPath,bool verifyHashes,List<string> errors,HashSet<string>? checkedDirectories)
    {
        string normalized=asset.ObjectPath;
        var file=new FileInfo(fullPath);
        if (!file.Exists)
        {
            errors.Add($"Asset file is missing: {normalized}");
            return;
        }
        try
        {
            var directory=file.DirectoryName!;
            if (checkedDirectories?.Contains(directory)!=true)
            {
                if (!TryEnsureNoReparsePoints(objects, directory, out var reparseError))
                {
                    errors.Add($"Unsafe objectPath for '{asset.Id}': {reparseError}");
                    return;
                }
                checkedDirectories?.Add(directory);
            }
            if ((file.Attributes & FileAttributes.ReparsePoint)!=0)
            {
                errors.Add($"Unsafe objectPath for '{asset.Id}': path component is a reparse point: {file.Name}");
                return;
            }

            var fileLength = file.Length;
            if (fileLength != asset.Size)
                errors.Add($"Size mismatch for '{asset.Id}': manifest {asset.Size}, file {fileLength}.");

            if (verifyHashes)
            {
                using var stream = File.OpenRead(fullPath);
                var actual = Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
                if (!string.Equals(actual, asset.Sha256, StringComparison.OrdinalIgnoreCase))
                    errors.Add($"SHA-256 mismatch for '{asset.Id}'.");
            }

            if (IsGltfModel(asset) && !TryValidateSelfContainedGlb(fullPath, out var glbError))
                errors.Add($"Invalid GLB for '{asset.Id}': {glbError}");
        }
        catch (Exception exception) when (IsAssetAccessException(exception))
        {
            errors.Add($"Could not validate asset '{asset.Id}': {exception.Message}");
        }
    }

    private static bool TryEnsureNoReparsePoints(string root, string fullPath, out string error)
    {
        error = string.Empty;
        try
        {
            var relative = Path.GetRelativePath(root, fullPath);
            var current = root;
            if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
            {
                error = "pack root is a reparse point";
                return false;
            }

            foreach (var segment in relative.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
            {
                if (string.IsNullOrEmpty(segment) || segment == ".") continue;
                current = Path.Combine(current, segment);
                if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) == 0) continue;
                error = $"path component is a reparse point: {segment}";
                return false;
            }

            return true;
        }
        catch (Exception exception) when (IsAssetAccessException(exception))
        {
            error = $"path attributes could not be inspected: {exception.Message}";
            return false;
        }
    }

    private static bool TryValidateSelfContainedGlb(string path, out string error)
    {
        error = string.Empty;
        try
        {
            using var stream = File.OpenRead(path);
            if (stream.Length < 20) { error = "file is too short to contain a GLB JSON chunk"; return false; }
            Span<byte> header = stackalloc byte[20];
            stream.ReadExactly(header);
            if (BinaryPrimitives.ReadUInt32LittleEndian(header) != 0x46546C67)
            { error = "magic is not glTF"; return false; }
            if (BinaryPrimitives.ReadUInt32LittleEndian(header[4..]) != 2)
            { error = "only GLB version 2 is supported"; return false; }
            if (BinaryPrimitives.ReadUInt32LittleEndian(header[8..]) != stream.Length)
            { error = "declared GLB length does not match the file length"; return false; }

            var jsonLength = BinaryPrimitives.ReadUInt32LittleEndian(header[12..]);
            if (BinaryPrimitives.ReadUInt32LittleEndian(header[16..]) != 0x4E4F534A)
            { error = "first GLB chunk is not JSON"; return false; }
            if (jsonLength == 0 || jsonLength > stream.Length - 20 || jsonLength > int.MaxValue)
            { error = "JSON chunk length is invalid"; return false; }

            var json = new byte[(int)jsonLength];
            stream.ReadExactly(json);
            using var document = JsonDocument.Parse(json);
            if (TryFindExternalUri(document.RootElement, "$", out var location))
            {
                error = $"external URI is not allowed at {location}; spike GLBs must be self-contained";
                return false;
            }

            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or ArgumentException or NotSupportedException)
        {
            error = exception.Message;
            return false;
        }
    }

    private static bool TryFindExternalUri(JsonElement element, string location, out string uriLocation)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (property.NameEquals("uri") &&
                    property.Value.ValueKind == JsonValueKind.String &&
                    !string.IsNullOrWhiteSpace(property.Value.GetString()))
                {
                    uriLocation = $"{location}.{property.Name}";
                    return true;
                }
                // Valid models contain millions of numeric animation values.
                // Construct diagnostic paths only when an offending URI exists.
                if (TryFindExternalUri(property.Value, "", out var child))
                {uriLocation=$"{location}.{property.Name}{child}";return true;}
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            var index = 0;
            foreach (var item in element.EnumerateArray())
            {
                if (TryFindExternalUri(item, "", out var child))
                {uriLocation=$"{location}[{index}]{child}";return true;}
                index++;
            }
        }

        uriLocation = string.Empty;
        return false;
    }

    private static bool IsAssetAccessException(Exception exception) =>
        exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or System.Security.SecurityException;

    private static bool IsContentId(string value) => value.StartsWith("sha256:", StringComparison.Ordinal) && IsSha256(value[7..]);
    private static bool IsSha256(string value) => value.Length == 64 && value.All(character =>
        character is >= '0' and <= '9' or >= 'a' and <= 'f');

    private static bool TryGetExtension(string mediaType, out string extension)
    {
        extension = mediaType switch
        {
            "model/gltf-binary" => ".glb",
            "image/png" => ".png",
            "application/json" => ".json",
            "audio/wav" => ".wav",
            "audio/mpeg" => ".mp3",
            "audio/ogg" => ".ogg",
            "font/ttf" => ".ttf",
            _ => string.Empty
        };
        return extension.Length > 0;
    }
}
