using System.Buffers.Binary;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;

namespace Insta360.AutoEdit.Desktop.ViewModels;

public sealed partial class MainViewModel
{
    // Each synchronous FineShots stage consumes this callback sequentially.
    // Record fresh entropy without fixing choices or consuming additional seeds.
    private sealed class FineEntropyAudit
    {
        private readonly JArray _events = [];

        public uint Next(string stage)
        {
            Span<byte> bytes = stackalloc byte[4];
            RandomNumberGenerator.Fill(bytes);
            uint seed = BinaryPrimitives.ReadUInt32LittleEndian(bytes);
            _events.Add(new JObject
            {
                ["ordinal"] = _events.Count,
                ["stage"] = stage,
                ["seed"] = seed
            });
            return seed;
        }

        public JObject Manifest(string recordingKey) => new()
        {
            ["schemaVersion"] = 1,
            ["recordingKey"] = recordingKey,
            ["scope"] = "FineCore selection and FineCompletion expansion/speedup entropy only; not model inputs, music selection or phone RNG state",
            ["fixedChoices"] = false,
            ["events"] = _events.DeepClone()
        };
    }
}
