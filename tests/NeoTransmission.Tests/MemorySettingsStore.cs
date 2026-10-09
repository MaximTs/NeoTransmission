using Jayrock.Json;
using NeoTransmission.Settings;

namespace NeoTransmission.Tests
{
    internal class MemorySettingsStore : ILocalSettingsStore
    {
        public override JsonObject Load() => null;

        public override bool Save(JsonObject settings) => true;
    }
}